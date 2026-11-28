using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;


public class GameFlowManager : MonoBehaviour
{
    public static GameFlowManager Instance { get; private set; }

    public enum FlowPhase
    {
        Title,
        Intro,
        Playing,
        Clearing,
        GameOver,
        StageClear
    }

    [Header("演出時間")]
    [SerializeField] private float clearEffectDuration = 2.5f;

    public FlowPhase CurrentPhase { get; private set; } = FlowPhase.Playing;
    public event Action<FlowPhase> OnPhaseChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Time.timeScale = 1f;
    }

    private void Start()
    {
        CurrentPhase = FlowPhase.Title;
        if (GameStateManager.Instance != null)
        {
            GameStateManager.Instance.ResetState();
            GameStateManager.Instance.OnSealCompleted += HandleSealCompleted;
        }
        OnPhaseChanged?.Invoke(CurrentPhase);
    }

    public void StartGame()
    {
        Debug.Log($"StartGameが呼ばれました{CurrentPhase}");
        if (CurrentPhase != FlowPhase.Title) return;
        CurrentPhase = FlowPhase.Intro;
        OnPhaseChanged?.Invoke(CurrentPhase);
    }

    public void FinishIntroAndStartPlay()
    {
        if (CurrentPhase != FlowPhase.Intro) return;
        CurrentPhase = FlowPhase.Playing;
        OnPhaseChanged?.Invoke(CurrentPhase);
    }

    private void OnDestroy()
    {
        if (GameStateManager.Instance != null)
        {
            GameStateManager.Instance.OnSealCompleted -= HandleSealCompleted;
        }
    }

    private void HandleSealCompleted()
    {
        if (CurrentPhase != FlowPhase.Playing) return;
        StartCoroutine(ClearSequenceRoutine());
    }

    private IEnumerator ClearSequenceRoutine()
    {
        CurrentPhase = FlowPhase.Clearing;
        OnPhaseChanged?.Invoke(CurrentPhase);

        yield return new WaitForSeconds(clearEffectDuration);

        CurrentPhase = FlowPhase.StageClear;
        OnPhaseChanged?.Invoke(CurrentPhase);
    }

    public void TriggerGameOver()
    {
        if (CurrentPhase != FlowPhase.Playing) return;
        CurrentPhase = FlowPhase.GameOver;
        OnPhaseChanged?.Invoke(CurrentPhase);
    }

    public void RestartCurrentScene()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void LoadSceneByName(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }
}