using System;
using System.Collections.Generic;
using UnityEngine;

public class GameStateManager : MonoBehaviour
{
    public static GameStateManager Instance { get; private set; }
    public const int DirectionCount = 8;

    [Header("プレイヤー状態")]
    [SerializeField] private int currentDirectionIndex = 0;
    [SerializeField] private bool isLookingAtPedestal = false;
    [SerializeField] private bool isJumpscaring = false;
    [SerializeField] private bool isSettingsMenuOpen = false;

    [Header("台座・スキルチェック状態")]
    [Range(0f, 1f)] [SerializeField] private float sealProgress = 0f;
    [SerializeField] private bool isSealCompleted = false;
    [SerializeField] private bool isSkillCheckActive = false;
    [Range(0f, 1f)] [SerializeField] private float skillCheckNeedlePosition = 0f;
    [Range(0f, 1f)] [SerializeField] private float skillCheckZoneStart = 0.6f;
    [Range(0f, 1f)] [SerializeField] private float skillCheckZoneEnd = 0.8f;

    [Header("難易度・敵管理状態")]
    [SerializeField] private float elapsedGameplayTime = 0f;
    [Range(0f, 1f)] [SerializeField] private float difficultyProgress = 0f;
    [SerializeField] private List<int> activeEnemyDirections = new List<int>();

    public int CurrentDirectionIndex => currentDirectionIndex;
    public bool IsLookingAtPedestal => isLookingAtPedestal;
    public bool IsJumpscaring => isJumpscaring;
    public bool IsSettingsMenuOpen => isSettingsMenuOpen;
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

    public event Action OnJumpscareStarted;
    public event Action OnSealCompleted;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public static int NormalizeDirection(int index)
    {
        return ((index % DirectionCount) + DirectionCount) % DirectionCount;
    }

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

    public void StartJumpscare()
    {
        if (isJumpscaring) return;
        isJumpscaring = true;
        isLookingAtPedestal = false;
        OnJumpscareStarted?.Invoke();
    }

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

    public void UpdateSkillCheckState(bool active, float needlePos, float zoneStart, float zoneEnd)
    {
        isSkillCheckActive = active;
        skillCheckNeedlePosition = Mathf.Clamp01(needlePos);
        skillCheckZoneStart = Mathf.Clamp01(zoneStart);
        skillCheckZoneEnd = Mathf.Clamp01(zoneEnd);
    }

    public void UpdateDifficultyState(float elapsedTime, float progress)
    {
        elapsedGameplayTime = Mathf.Max(0f, elapsedTime);
        difficultyProgress = Mathf.Clamp01(progress);
    }

    public bool IsDirectionOccupied(int directionIndex) => activeEnemyDirections.Contains(NormalizeDirection(directionIndex));

    public bool TryReserveDirection(int directionIndex)
    {
        int normalized = NormalizeDirection(directionIndex);
        if (activeEnemyDirections.Contains(normalized)) return false;
        activeEnemyDirections.Add(normalized);
        return true;
    }

    public bool ReleaseDirection(int directionIndex) => activeEnemyDirections.Remove(NormalizeDirection(directionIndex));
}