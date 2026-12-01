using System;
using System.Collections.Generic;
using UnityEngine;

// プレイ中のリアルタイムの状態を集約する共有状態管理クラス
public class GameStateManager : MonoBehaviour
{
    public static GameStateManager Instance { get; private set; }
    public const int DirectionCount = 8;        // 360度を45度刻みで分割する方位数

    [Header("プレイヤー状態")]
    [SerializeField] private int currentDirectionIndex = 0;     // 現在向いている方位
    [SerializeField] private bool isLookingAtPedestal = false;  // 台座を見ているかフラグ
    [SerializeField] private bool isJumpscaring = false;        // 襲撃演出中フラグ
    [SerializeField] private bool isSettingsMenuOpen = false;   // 設定メニューを開いているかフラグ

    [Header("台座・スキルチェック状態")]
    [Range(0f, 1f)] [SerializeField] private float sealProgress = 0f;               // 封印達成率
    [SerializeField] private bool isSealCompleted = false;                          // 封印完了フラグ
    [SerializeField] private bool isSkillCheckActive = false;                       // スキルチェック発生中フラグ
    [Range(0f, 1f)] [SerializeField] private float skillCheckNeedlePosition = 0f;   // スキルチェックの針の位置
    [Range(0f, 1f)] [SerializeField] private float skillCheckZoneStart = 0.6f;      // 成功ゾーンの開始位置
    [Range(0f, 1f)] [SerializeField] private float skillCheckZoneEnd = 0.8f;        // 成功ゾーンの終了位置

    [Header("難易度・敵管理状態")]
    [SerializeField] private float elapsedGameplayTime = 0f;                        // プレイ経過時間
    [Range(0f, 1f)] [SerializeField] private float difficultyProgress = 0f;         // 時間経過による難易度上昇
    [SerializeField] private List<int> activeEnemyDirections = new List<int>();     // 現在敵が接近中の方位リスト

    // 外部読み取り用プロパティ
    public int CurrentDirectionIndex => currentDirectionIndex;
    public bool IsLookingAtPedestal => isLookingAtPedestal;
    public bool IsJumpscaring => isJumpscaring;
    public bool IsSettingsMenuOpen => isSettingsMenuOpen;

    // 一時停止を判定するプロパティ
    public bool IsGameplayPaused => isSettingsMenuOpen || isJumpscaring || isSealCompleted || (GameFlowManager.Instance != null && GameFlowManager.Instance.CurrentPhase != GameFlowManager.FlowPhase.Playing);

    public float SealProgress => sealProgress;
    public bool IsSealCompleted => isSealCompleted;
    public bool IsSkillCheckActive => isSkillCheckActive;
    public float SkillCheckNeedlePosition => skillCheckNeedlePosition;
    public float SkillCheckZoneStart => skillCheckZoneStart;
    public float SkillCheckZoneEnd => skillCheckZoneEnd;

    public float ElapsedGameplayTime => elapsedGameplayTime;
    public float DifficultyProgress => difficultyProgress;
    public IReadOnlyList<int> ActiveEnemyDirections => activeEnemyDirections;

    public event Action OnJumpscareStarted;     // 敵の襲撃を通知するイベント
    public event Action OnSealCompleted;        // 封印ゲージが100％へ到達を通知するイベント

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    // 任意の方位インデックスを0~7に循環正規化
    public static int NormalizeDirection(int index)
    {
        return ((index % DirectionCount) + DirectionCount) % DirectionCount;
    }

    // ゲーム開始・リトライ時にすべての状態を初期値へリセット
    public void ResetState()
    {
        currentDirectionIndex = 0;
        isLookingAtPedestal = false;
        isJumpscaring = false;
        isSettingsMenuOpen = false;
        sealProgress = 0f;
        isSealCompleted = false;
        isSkillCheckActive = false;
        skillCheckNeedlePosition = 0f;
        elapsedGameplayTime = 0f;
        difficultyProgress = 0f;
        activeEnemyDirections.Clear();
    }

    public void SetDirectionIndex(int index) => currentDirectionIndex = NormalizeDirection(index);
    public void SetLookingAtPedestal(bool looking) => isLookingAtPedestal = looking;
    public void SetSettingsMenuOpen(bool isOpen) => isSettingsMenuOpen = isOpen;

    // 襲撃状態へ移行しプレイヤーの視点を固定
    public void StartJumpscare()
    {
        if (isJumpscaring) return;
        isJumpscaring = true;
        isLookingAtPedestal = false;
        OnJumpscareStarted?.Invoke();
    }

    // 台座の封印進行度を更新
    public void UpdateSealState(float progress, bool completed)
    {
        sealProgress = Mathf.Clamp01(progress);
        if (completed && !isSealCompleted)
        {
            isSealCompleted = true;
            isSkillCheckActive = false;
            skillCheckNeedlePosition = 0f;
            OnSealCompleted?.Invoke();
        }
        else
        {
            isSealCompleted = completed;
        }
    }

    // スキルチェックを同期
    public void UpdateSkillCheckState(bool active, float needlePos, float zoneStart, float zoneEnd)
    {
        isSkillCheckActive = active;
        skillCheckNeedlePosition = Mathf.Clamp01(needlePos);
        skillCheckZoneStart = Mathf.Clamp01(zoneStart);
        skillCheckZoneEnd = Mathf.Clamp01(zoneEnd);
    }

    // 経過時間と難易度進行度を同期
    public void UpdateDifficultyState(float elapsedTime, float progress)
    {
        elapsedGameplayTime = Mathf.Max(0f, elapsedTime);
        difficultyProgress = Mathf.Clamp01(progress);
    }

    // 指定の方向に敵が出現しているかを確認
    public bool IsDirectionOccupied(int directionIndex) => activeEnemyDirections.Contains(NormalizeDirection(directionIndex));

    // 敵の出現させる方位を予約
    public bool TryReserveDirection(int directionIndex)
    {
        int normalized = NormalizeDirection(directionIndex);
        if (activeEnemyDirections.Contains(normalized)) return false;
        activeEnemyDirections.Add(normalized);
        return true;
    }

    // 撃退時に予約していた方位を解放
    public bool ReleaseDirection(int directionIndex) => activeEnemyDirections.Remove(NormalizeDirection(directionIndex));
}