using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;


public class GameFlowManager : MonoBehaviour
{
    // どこからでもアクセス可能
    public static GameFlowManager Instance { get; private set; }

    // ゲームの進行状態を表すフェーズ
    public enum FlowPhase
    {
        Title,      // タイトル画面待機
        Intro,      // 導入ストーリー中
        Playing,    // ゲームプレイ中
        Clearing,   // ゲームクリア直後の演出
        GameOver,   // ゲームオーバー
        StageClear  // リザルト画面表示中
    }

    [Header("演出時間")]
    [SerializeField] private float clearEffectDuration = 2.5f;      // クリア演出時間

    public FlowPhase CurrentPhase { get; private set; } = FlowPhase.Playing;        // 現在の進行フェーズ
    public event Action<FlowPhase> OnPhaseChanged;      // フェーズの切り替わりを通知するイベント

    private void Awake()
    {
        // インスタンスの重複防止
        if (Instance != null && Instance != this)   
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;        // 自身をInstanceに登録
        Time.timeScale = 1f;    // 時間が止まっていた場合に通常速度へ初期化
    }

    // ゲーム開始時の初期状態を設定
    private void Start()
    {
        CurrentPhase = FlowPhase.Title;     // 初期フェーズをタイトルに設定
        // プレイ用状態管理クラスをリセットし，封印完了イベントを取得
        if (GameStateManager.Instance != null)
        {
            GameStateManager.Instance.ResetState();
            GameStateManager.Instance.OnSealCompleted += HandleSealCompleted;
        }
        // 初期フェーズを通知
        OnPhaseChanged?.Invoke(CurrentPhase);
    }

    // タイトル画面のスタートボタンが押下時，導入演出フェーズへ移行
    public void StartGame()
    {
        Debug.Log($"StartGameが呼ばれました{CurrentPhase}");
        if (CurrentPhase != FlowPhase.Title) return;
        CurrentPhase = FlowPhase.Intro;
        OnPhaseChanged?.Invoke(CurrentPhase);
    }

    // ストーリー導入が終わったらプレイフェーズへ移行
    public void FinishIntroAndStartPlay()
    {
        if (CurrentPhase != FlowPhase.Intro) return;
        CurrentPhase = FlowPhase.Playing;
        OnPhaseChanged?.Invoke(CurrentPhase);
    }

    private void OnDestroy()
    {
        // オブジェクトは生地にイベントを解除
        if (GameStateManager.Instance != null)
        {
            GameStateManager.Instance.OnSealCompleted -= HandleSealCompleted;
        }
    }

    // 封印完了の確認するとクリア演出を呼び出す
    private void HandleSealCompleted()
    {
        if (CurrentPhase != FlowPhase.Playing) return;
        StartCoroutine(ClearSequenceRoutine());
    }

    // クリア演出後，リザルト画面へ移行
    private IEnumerator ClearSequenceRoutine()
    {
        CurrentPhase = FlowPhase.Clearing;
        OnPhaseChanged?.Invoke(CurrentPhase);

        yield return new WaitForSeconds(clearEffectDuration);

        CurrentPhase = FlowPhase.StageClear;
        OnPhaseChanged?.Invoke(CurrentPhase);
    }

    // プレイ時に敵の攻撃を受けた時ゲームオーバーフェーズへ移行
    public void TriggerGameOver()
    {
        if (CurrentPhase != FlowPhase.Playing) return;
        CurrentPhase = FlowPhase.GameOver;
        OnPhaseChanged?.Invoke(CurrentPhase);
    }

    // 現在のシーンを最初からリトライ
    public void RestartCurrentScene()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // 指定した名前のシーンへ遷移
    public void LoadSceneByName(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }
}