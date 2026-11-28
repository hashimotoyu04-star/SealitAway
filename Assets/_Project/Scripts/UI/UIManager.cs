using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [Header("台座進捗UI")]
    [SerializeField] private CanvasGroup pedestalPanelGroup;
    [SerializeField] private Slider progressSlider;
    [SerializeField] private Image progressFillImage;

    [Header("スキルチェックUI")]
    [SerializeField] private GameObject skillCheckRoot;
    [SerializeField] private RectTransform skillCheckTrack;
    [SerializeField] private RectTransform successZoneRect;
    [SerializeField] private RectTransform needleRect;

    [Header("設定画面UI")]
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Key toggleMenuKey = Key.Escape;
    [SerializeField] private bool pauseGameWhenOpen = true;
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private Slider bgmVolumeSlider;
    [SerializeField] private Slider seVolumeSlider;

    [Header("キー設定ボタン＆ラベル")]
    [SerializeField] private Button turnLeftButton;
    [SerializeField] private TMP_Text turnLeftLabel;
    [SerializeField] private Button lookUpButton;
    [SerializeField] private TMP_Text lookUpLabel;
    [SerializeField] private Button turnRightButton;
    [SerializeField] private TMP_Text turnRightLabel;
    [SerializeField] private Button pedestalViewButton;
    [SerializeField] private TMP_Text pedestalViewLabel;
    [SerializeField] private Button skillCheckButton;
    [SerializeField] private TMP_Text skillCheckLabel;
    [SerializeField] private Button resetDefaultButton;
    [SerializeField] private Button closeSettingsButton;

    [Header("リザルトUI（任意）")]
    [SerializeField] private GameObject titlePanel;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject stageClearPanel;

    private GameAction? currentRebindAction = null;
    private float savedTimeScale = 1f;
    private bool isSyncingUI;

    public bool IsSettingsOpen => settingsPanel != null && settingsPanel.activeSelf;

    private void Awake()
    {
        RegisterUIEvents();
        SetPedestalPanelVisible(false);
        SetSkillCheckVisible(false);

        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (stageClearPanel != null) stageClearPanel.SetActive(false);
    }

    private void OnEnable()
    {
        if (GameSettingsManager.Instance != null) GameSettingsManager.Instance.OnSettingsChanged += RefreshSettingsUI;
        if (GameFlowManager.Instance != null) GameFlowManager.Instance.OnPhaseChanged += HandlePhaseChanged;
        RefreshSettingsUI();
    }

    private void OnDisable()
    {
        if (GameSettingsManager.Instance != null) GameSettingsManager.Instance.OnSettingsChanged -= RefreshSettingsUI;
        if (GameFlowManager.Instance != null) GameFlowManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
    }

    private void Start()
    {
        if (GameFlowManager.Instance != null){
            GameFlowManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
            GameFlowManager.Instance.OnPhaseChanged += HandlePhaseChanged;
            HandlePhaseChanged(GameFlowManager.Instance.CurrentPhase);
        }
        else
        {
            Debug.LogError("シーン内にGameFlowManagerが見つかりません");
        }
    }

    private void Update()
    {
        HandleSettingsInput();
        UpdatePedestalHUD();
    }

    private void HandleSettingsInput()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (currentRebindAction.HasValue)
        {
            ListenForKeyPress(keyboard);
            return;
        }

        GameStateManager state = GameStateManager.Instance;
        if (state != null && (state.IsJumpscaring || state.IsSealCompleted)) return;

        KeyControl toggleControl = keyboard[toggleMenuKey];
        if (toggleControl != null && toggleControl.wasPressedThisFrame)
        {
            SetSettingsOpen(!IsSettingsOpen);
        }
    }

    private void UpdatePedestalHUD()
    {
        GameStateManager state = GameStateManager.Instance;
        bool shouldShow = state != null && state.IsLookingAtPedestal && !state.IsGameplayPaused;

        SetPedestalPanelVisible(shouldShow);
        if (!shouldShow)
        {
            SetSkillCheckVisible(false);
            return;
        }

        if (progressSlider != null) progressSlider.value = state.SealProgress;
        if (progressFillImage != null) progressFillImage.fillAmount = state.SealProgress;

        bool showSkillCheck = state.IsSkillCheckActive;
        SetSkillCheckVisible(showSkillCheck);

        if (!showSkillCheck || skillCheckTrack == null) return;

        float trackWidth = skillCheckTrack.rect.width;
        if (successZoneRect != null)
        {
            float zoneStartX = state.SkillCheckZoneStart * trackWidth;
            float zoneWidthPx = Mathf.Max(0f, (state.SkillCheckZoneEnd - state.SkillCheckZoneStart) * trackWidth);
            successZoneRect.anchoredPosition = new Vector2(zoneStartX, successZoneRect.anchoredPosition.y);
            successZoneRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, zoneWidthPx);
        }

        if (needleRect != null)
        {
            needleRect.anchoredPosition = new Vector2(state.SkillCheckNeedlePosition * trackWidth, needleRect.anchoredPosition.y);
        }
    }

    private void HandlePhaseChanged(GameFlowManager.FlowPhase phase)
    {
        SetSettingsOpen(false);
        if (titlePanel != null) titlePanel.SetActive(phase == GameFlowManager.FlowPhase.Title);
        if (gameOverPanel != null) gameOverPanel.SetActive(phase == GameFlowManager.FlowPhase.GameOver);
        if (stageClearPanel != null) stageClearPanel.SetActive(phase == GameFlowManager.FlowPhase.StageClear);
    }

    public void SetSettingsOpen(bool open)
    {
        if (settingsPanel == null) return;
        currentRebindAction = null;
        settingsPanel.SetActive(open);
        GameStateManager.Instance?.SetSettingsMenuOpen(open);

        if (pauseGameWhenOpen)
        {
            if (open)
            {
                savedTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
                Time.timeScale = 0f;
            }
            else
            {
                Time.timeScale = savedTimeScale;
            }
        }

        if (open) RefreshSettingsUI();
    }

    private void RegisterUIEvents()
    {
        turnLeftButton?.onClick.AddListener(() => BeginRebind(GameAction.TurnLeft));
        lookUpButton?.onClick.AddListener(() => BeginRebind(GameAction.LookUp));
        turnRightButton?.onClick.AddListener(() => BeginRebind(GameAction.TurnRight));
        pedestalViewButton?.onClick.AddListener(() => BeginRebind(GameAction.PedestalView));
        skillCheckButton?.onClick.AddListener(() => BeginRebind(GameAction.SkillCheck));

        resetDefaultButton?.onClick.AddListener(() =>
        {
            currentRebindAction = null;
            GameSettingsManager.Instance?.ResetToDefaults();
            RefreshSettingsUI();
        });
        closeSettingsButton?.onClick.AddListener(() => SetSettingsOpen(false));

        SetupVolumeSlider(masterVolumeSlider, val => GameSettingsManager.Instance?.SetMasterVolume(val));
        SetupVolumeSlider(bgmVolumeSlider, val => GameSettingsManager.Instance?.SetBgmVolume(val));
        SetupVolumeSlider(seVolumeSlider, val => GameSettingsManager.Instance?.SetSeVolume(val));
    }

    private void SetupVolumeSlider(Slider slider, Action<float> onChanged)
    {
        if (slider == null) return;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.onValueChanged.AddListener(val =>
        {
            if (!isSyncingUI) onChanged?.Invoke(val);
        });
    }

    private void BeginRebind(GameAction action)
    {
        currentRebindAction = action;
        RefreshSettingsUI();
    }

    private void ListenForKeyPress(Keyboard keyboard)
    {
        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            currentRebindAction = null;
            RefreshSettingsUI();
            return;
        }

        foreach (Key key in Enum.GetValues(typeof(Key)))
        {
            if (key == Key.None) continue;
            KeyControl control = keyboard[key];
            if (control != null && control.wasPressedThisFrame)
            {
                GameSettingsManager.Instance?.SetKey(currentRebindAction.Value, key);
                currentRebindAction = null;
                RefreshSettingsUI();
                return;
            }
        }
    }

    public void RefreshSettingsUI()
    {
        var settings = GameSettingsManager.Instance;
        if (settings == null) return;

        isSyncingUI = true;
        if (masterVolumeSlider != null) masterVolumeSlider.value = settings.MasterVolume;
        if (bgmVolumeSlider != null) bgmVolumeSlider.value = settings.BgmVolume;
        if (seVolumeSlider != null) seVolumeSlider.value = settings.SeVolume;
        isSyncingUI = false;

        UpdateKeyLabel(turnLeftLabel, settings.TurnLeftKey, currentRebindAction == GameAction.TurnLeft);
        UpdateKeyLabel(lookUpLabel, settings.LookUpKey, currentRebindAction == GameAction.LookUp);
        UpdateKeyLabel(turnRightLabel, settings.TurnRightKey, currentRebindAction == GameAction.TurnRight);
        UpdateKeyLabel(pedestalViewLabel, settings.PedestalViewKey, currentRebindAction == GameAction.PedestalView);
        UpdateKeyLabel(skillCheckLabel, settings.SkillCheckKey, currentRebindAction == GameAction.SkillCheck);
    }

    private void UpdateKeyLabel(TMP_Text label, Key assignedKey, bool isWaiting)
    {
        if (label != null) label.text = isWaiting ? "キーを押してください" : assignedKey.ToString();
    }

    private void SetPedestalPanelVisible(bool visible)
    {
        if (pedestalPanelGroup == null) return;
        float targetAlpha = visible ? 1f : 0f;
        if (!Mathf.Approximately(pedestalPanelGroup.alpha, targetAlpha))
        {
            pedestalPanelGroup.alpha = targetAlpha;
            pedestalPanelGroup.blocksRaycasts = false;
            pedestalPanelGroup.interactable = false;
        }
    }

    private void SetSkillCheckVisible(bool visible)
    {
        if (skillCheckRoot != null && skillCheckRoot.activeSelf != visible)
        {
            skillCheckRoot.SetActive(visible);
        }
    }
}