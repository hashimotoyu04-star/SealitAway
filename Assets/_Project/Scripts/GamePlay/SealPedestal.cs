using UnityEngine;
using UnityEngine.Events;

public class SealPedestal : MonoBehaviour
{
    [Header("封印パラメータ")]
    [SerializeField] private float sealDuration = 10f;
    [SerializeField] private bool decayWhenReleased = true;
    [SerializeField] private float decaySpeed = 0.25f;

    [Header("スキルチェック設定")]
    [SerializeField] private bool enableSkillCheck = true;
    [SerializeField] private float checkIntervalMin = 1.5f;
    [SerializeField] private float checkIntervalMax = 2.5f;
    [SerializeField] private float needleSpeed = 1.35f;
    [SerializeField] private float zoneStart = 0.60f;
    [SerializeField] private float zoneWidth = 0.20f;
    [SerializeField] private float failPenaltyRatio = 0.25f;

    [Header("演出・サウンド設定")]
    [SerializeField] private AudioSource channelingAudio;      // 詠唱中のループ音用AudioSource
    [SerializeField] private AudioSource seAudioSource;        // スキルチェックSE再生用のスピーカー（未設定なら自動追加）
    [SerializeField] private AudioClip skillCheckStartClip;    // 開始音（音声ファイルを直接入れる）
    [SerializeField] private AudioClip skillCheckSuccessClip;  // 成功音（音声ファイルを直接入れる）
    [SerializeField] private AudioClip skillCheckFailClip;     // 失敗音（音声ファイルを直接入れる）
    [SerializeField] private UnityEvent onSealCompleted;

    private float currentSealTime;
    private float nextSkillCheckTimer;
    private bool isChannelingThisFrame;
    private bool isSkillCheckActive;
    private float needlePosition;
    private bool isCompleted;
    private bool eventInvoked;

    public int SkillCheckMissCount { get; private set; }

    private void Awake()
    {

        ApplyDifficultySettings();
        zoneWidth = Mathf.Clamp(zoneWidth, 0.05f, 0.5f);
        if (seAudioSource == null)
        {
            seAudioSource = GetComponent<AudioSource>() ?? gameObject.AddComponent<AudioSource>();
        }

        
        ResetSkillCheckTimer();
        SyncStateToManager();
    }

    private void ApplyDifficultySettings()
    {
        if (GameSettingsManager.Instance == null) return;

        switch (GameSettingsManager.Instance.Difficulty)
        {
            case GameDifficulty.Easy:
                sealDuration = 8f;
                needleSpeed = 1.05f;                    zoneWidth = 0.28f;
                failPenaltyRatio = 0.15f;
                break;
            case GameDifficulty.Normal:
                sealDuration = 10f;
                needleSpeed = 1.35f;
                zoneWidth = 0.20f;
                failPenaltyRatio = 0.25f;
                break;
            case GameDifficulty.Hard:
                sealDuration = 13f;
                needleSpeed = 1.65f;
                zoneWidth = 0.14f;
                failPenaltyRatio = 0.35f;
                break;
        }
    }

    private void Update()
    {
        if (isCompleted) return;

        UpdateSkillCheckNeedle();
        UpdateReleaseDecay();
        SyncStateToManager();

        isChannelingThisFrame = false;
    }

    private void UpdateSkillCheckNeedle()
    {
        if (!isSkillCheckActive) return;

        needlePosition += Time.deltaTime * needleSpeed;
        if (needlePosition > 1f)
        {
            ResolveSkillCheck(isSuccess: false);
        }
    }

    private void UpdateReleaseDecay()
    {
        if (isChannelingThisFrame) return;

        if (decayWhenReleased && currentSealTime > 0f)
        {
            currentSealTime = Mathf.Max(0f, currentSealTime - Time.deltaTime * decaySpeed);
        }
        StopChannelingSound();
    }

    public void AdvanceSeal()
    {
        if (isCompleted) return;

        isChannelingThisFrame = true;
        currentSealTime = Mathf.Min(sealDuration, currentSealTime + Time.deltaTime);
        PlayChannelingSound();

        if (enableSkillCheck && !isSkillCheckActive)
        {
            nextSkillCheckTimer -= Time.deltaTime;
            if (nextSkillCheckTimer <= 0f) StartSkillCheck();
        }

        if (currentSealTime >= sealDuration) CompleteSeal();
        SyncStateToManager();
    }

    public void TriggerSkillCheckInput()
    {
        if (!isSkillCheckActive || isCompleted) return;

        float zoneEnd = Mathf.Clamp01(zoneStart + zoneWidth);
        bool hitSuccessZone = needlePosition >= zoneStart && needlePosition <= zoneEnd;
        ResolveSkillCheck(hitSuccessZone);
        SyncStateToManager();
    }

    private void StartSkillCheck()
    {
        isSkillCheckActive = true;
        needlePosition = 0f;
        float maxStart = Mathf.Max(0.25f, 0.85f - zoneWidth);
        zoneStart = Random.Range(0.25f, maxStart);
        PlayOneShotClip(skillCheckStartClip);
    }

    private void ResolveSkillCheck(bool isSuccess)
    {
        ClearSkillCheckState();
        ResetSkillCheckTimer();

        // リザルト画面側のスクリプトへ成功・失敗を通知する
        var uiGuide = FindFirstObjectByType<GameUIGuideAndResult>();
        if (uiGuide != null)
        {
            uiGuide.RecordSkillCheckResult(isSuccess);
        }

        if (isSuccess)
        {
            PlayOneShotClip(skillCheckSuccessClip);
            return;
        }

        currentSealTime = Mathf.Max(0f, currentSealTime - sealDuration * failPenaltyRatio);
        SkillCheckMissCount++;
        PlayOneShotClip(skillCheckFailClip);
    }

    private void ClearSkillCheckState()
    {
        isSkillCheckActive = false;
        needlePosition = 0f;
    }

    private void ResetSkillCheckTimer() => nextSkillCheckTimer = Random.Range(checkIntervalMin, checkIntervalMax);

    private void CompleteSeal()
    {
        ClearSkillCheckState();
        isCompleted = true;
        StopChannelingSound();

        if (!eventInvoked)
        {
            eventInvoked = true;
            onSealCompleted?.Invoke();
        }
    }

    private void SyncStateToManager()
    {
        GameStateManager state = GameStateManager.Instance;
        if (state == null) return;

        float progress = sealDuration > 0f ? Mathf.Clamp01(currentSealTime / sealDuration) : 1f;
        float zoneEnd = Mathf.Clamp01(zoneStart + zoneWidth);

        state.UpdateSealState(progress, isCompleted);
        state.UpdateSkillCheckState(isSkillCheckActive, needlePosition, zoneStart, zoneEnd);
    }

    private void PlayChannelingSound()
    {
        if (channelingAudio != null && !channelingAudio.isPlaying) channelingAudio.Play();
    }

    private void StopChannelingSound()
    {
        if (channelingAudio != null && channelingAudio.isPlaying) channelingAudio.Stop();
    }

    private void PlayOneShotClip(AudioClip clip)
    {
        if (seAudioSource != null && clip != null) seAudioSource.PlayOneShot(clip);
    }
}