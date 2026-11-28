using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class StoryAndClearDirector : MonoBehaviour
{
    [Header("導入演出UI")]
    [SerializeField] private GameObject introPanel;
    [SerializeField] private TMP_Text introText;
    [TextArea(4, 10)]
    [SerializeField] private string[] storyLines = new string[]
    {
        "屋敷の地下に眠る『呪いの台座』の封印が解けかけている……。",
        "闇に潜む者たちが近づく気配を音と視線で退け、",
        "夜が明ける前に、台座の封印を完了させなければならない。"
    };
    [SerializeField] private float charInterval = 0.05f;
    [SerializeField] private float lineWaitTime = 1.5f;

    [Header("クリア閃光・発光パーツ")]
    [SerializeField] private Image whiteFlashImage;           // 全画面の白Image（初期Alpha=0, RaycastTarget=オフ）
    [SerializeField] private Renderer[] glowRenderers;        // 台座・石畳目地などクリア時に強く光らせるオブジェクト群
    [SerializeField] private Light pedestalClearLight;        // 台座の上のポイントライト
    [SerializeField] private float maxClearLightIntensity = 60f;
    [SerializeField] private float whiteFadeOutDuration = 2.0f;

    [Header("クリア後の世界変化（霧解除・夜明け演出）")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private Light sunLight;                  // Directional Light
    [SerializeField] private Material clearMorningSkybox;     // クリア後に切り替える青空・朝焼けのSkybox（未設定ならソリッドカラー）
    [SerializeField] private Color clearSkyColor = new Color(0.55f, 0.78f, 0.95f, 1f);
    [SerializeField] private Color clearFogColor = new Color(0.75f, 0.88f, 0.96f, 1f);
    [SerializeField] private float clearFogStart = 15f;
    [SerializeField] private float clearFogEnd = 65f;
    [SerializeField] private float clearSunIntensity = 1.4f;

    [Header("クリアUI（余韻フェードイン）")]
    [SerializeField] private CanvasGroup stageClearCanvasGroup; // StageClearPanelに付けたCanvasGroup

    [Header("サウンド")]
    [SerializeField] private AudioSource effectAudioSource;
    [SerializeField] private AudioClip typeSoundClip;
    [SerializeField] private AudioClip sealCompleteClip;

    private Coroutine currentRoutine;
    private bool skipRequested;

    // プレイ中の暗い環境設定を記憶しておく変数
    private Material darkSkybox;
    private Color darkBgColor;
    private Color darkFogColor;
    private float darkFogStart;
    private float darkFogEnd;
    private float darkSunIntensity;

    private void Awake()
    {
        if (introPanel != null) introPanel.SetActive(false);

        if (whiteFlashImage != null)
        {
            whiteFlashImage.color = new Color(1f, 1f, 1f, 0f);
            whiteFlashImage.raycastTarget = false;
        }
        if (pedestalClearLight != null)
        {
            pedestalClearLight.intensity = 0f;
        }
        if (stageClearCanvasGroup != null)
        {
            stageClearCanvasGroup.alpha = 0f;
        }

        SaveDarkEnvironment();
    }

    private void SaveDarkEnvironment()
    {
        darkSkybox = RenderSettings.skybox;
        darkFogColor = RenderSettings.fogColor;
        darkFogStart = RenderSettings.fogStartDistance;
        darkFogEnd = RenderSettings.fogEndDistance;
        if (mainCamera != null) darkBgColor = mainCamera.backgroundColor;
        if (sunLight != null) darkSunIntensity = sunLight.intensity;
    }

    private void RestoreDarkEnvironment()
    {
        RenderSettings.skybox = darkSkybox;
        RenderSettings.fogColor = darkFogColor;
        RenderSettings.fogStartDistance = darkFogStart;
        RenderSettings.fogEndDistance = darkFogEnd;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        if (mainCamera != null)
        {
            mainCamera.clearFlags = darkSkybox != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            mainCamera.backgroundColor = darkBgColor;
        }
        if (sunLight != null) sunLight.intensity = darkSunIntensity;
    }

    private void ApplyClearMorningEnvironment()
    {
        if (clearMorningSkybox != null)
        {
            RenderSettings.skybox = clearMorningSkybox;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
            if (mainCamera != null) mainCamera.clearFlags = CameraClearFlags.Skybox;
        }
        else if (mainCamera != null)
        {
            mainCamera.clearFlags = CameraClearFlags.SolidColor;
            mainCamera.backgroundColor = clearSkyColor;
        }

        RenderSettings.fogColor = clearFogColor;
        RenderSettings.fogStartDistance = clearFogStart;
        RenderSettings.fogEndDistance = clearFogEnd;

        if (sunLight != null)
        {
            sunLight.intensity = clearSunIntensity;
            sunLight.color = new Color(1f, 0.96f, 0.88f);
        }
        DynamicGI.UpdateEnvironment();
    }

    private void Start()
    {
        if (GameFlowManager.Instance != null)
        {
            GameFlowManager.Instance.OnPhaseChanged += HandlePhaseChanged;
        }
    }

    private void OnDestroy()
    {
        if (GameFlowManager.Instance != null)
        {
            GameFlowManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
        }
    }

    private void Update()
    {
        if (GameFlowManager.Instance != null && GameFlowManager.Instance.CurrentPhase == GameFlowManager.FlowPhase.Intro)
        {
            bool mouseClick = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            bool keyPress = Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame);
            if (mouseClick || keyPress)
            {
                skipRequested = true;
            }
        }
    }

    private void HandlePhaseChanged(GameFlowManager.FlowPhase phase)
    {
        if (currentRoutine != null) StopCoroutine(currentRoutine);

        if (phase == GameFlowManager.FlowPhase.Intro)
        {
            RestoreDarkEnvironment();
            currentRoutine = StartCoroutine(PlayIntroRoutine());
        }
        else if (phase == GameFlowManager.FlowPhase.Playing)
        {
            RestoreDarkEnvironment();
        }
        else if (phase == GameFlowManager.FlowPhase.Clearing)
        {
            if (introPanel != null) introPanel.SetActive(false);
            currentRoutine = StartCoroutine(PlayClearRoutine());
        }
        else if (phase == GameFlowManager.FlowPhase.StageClear)
        {
            currentRoutine = StartCoroutine(RevealClearWorldRoutine());
        }
        else
        {
            if (introPanel != null) introPanel.SetActive(false);
        }
    }

    private IEnumerator PlayIntroRoutine()
    {
        if (introPanel != null) introPanel.SetActive(true);
        if (introText != null) introText.text = "";

        for (int i = 0; i < storyLines.Length; i++)
        {
            skipRequested = false;
            string line = storyLines[i];
            if (introText != null) introText.text = "";

            for (int c = 0; c < line.Length; c++)
            {
                if (skipRequested)
                {
                    if (introText != null) introText.text = line;
                    break;
                }

                if (introText != null) introText.text += line[c];
                if (effectAudioSource != null && typeSoundClip != null && c % 2 == 0)
                {
                    effectAudioSource.PlayOneShot(typeSoundClip, 0.4f);
                }
                yield return new WaitForSeconds(charInterval);
            }

            skipRequested = false;
            float timer = 0f;
            while (timer < lineWaitTime && !skipRequested)
            {
                timer += Time.deltaTime;
                yield return null;
            }
        }

        if (introPanel != null) introPanel.SetActive(false);
        GameFlowManager.Instance?.FinishIntroAndStartPlay();
    }

    // 段階1：封印完了の強い閃光で画面を真っ白にする
    private IEnumerator PlayClearRoutine()
    {
        if (effectAudioSource != null && sealCompleteClip != null)
        {
            effectAudioSource.PlayOneShot(sealCompleteClip);
        }

        float duration = 2.0f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float curve = t * t;

            if (pedestalClearLight != null)
            {
                pedestalClearLight.intensity = Mathf.Lerp(0f, maxClearLightIntensity, curve);
            }

            if (whiteFlashImage != null)
            {
                whiteFlashImage.color = new Color(1f, 1f, 1f, Mathf.Clamp01(curve * 1.15f));
            }

            yield return null;
        }

        if (whiteFlashImage != null)
        {
            whiteFlashImage.color = Color.white;
        }
    }

    // 段階2＆3：真っ白な間に夜明け・霧解除へ切り替え、光が引くとクリアUIが浮かび上がる
    private IEnumerator RevealClearWorldRoutine()
    {
        // 真っ白になっている間に環境を夜明けに切り替え、残っている敵を消す
        ApplyClearMorningEnvironment();
        if (pedestalClearLight != null) pedestalClearLight.intensity = 0f;

        foreach (var enemy in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (enemy.gameObject.CompareTag("Enemy"))
            {
                enemy.gameObject.SetActive(false);
            }
        }

        yield return new WaitForSeconds(0.3f);

        // 白飛びをゆっくり解除して浄化された神殿を見せる
        float elapsed = 0f;
        while (elapsed < whiteFadeOutDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / whiteFadeOutDuration);

            if (whiteFlashImage != null)
            {
                whiteFlashImage.color = new Color(1f, 1f, 1f, 1f - t);
            }
            yield return null;
        }

        if (whiteFlashImage != null)
        {
            whiteFlashImage.color = new Color(1f, 1f, 1f, 0f);
        }

        // クリアUIをゆっくりフェードイン
        if (stageClearCanvasGroup != null)
        {
            float uiElapsed = 0f;
            float uiDuration = 1.0f;
            while (uiElapsed < uiDuration)
            {
                uiElapsed += Time.deltaTime;
                stageClearCanvasGroup.alpha = Mathf.Clamp01(uiElapsed / uiDuration);
                yield return null;
            }
            stageClearCanvasGroup.alpha = 1f;
        }
    }
}