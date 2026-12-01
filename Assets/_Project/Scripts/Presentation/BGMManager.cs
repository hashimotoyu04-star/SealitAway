using UnityEngine;

public class BGMManager : MonoBehaviour
{
    [Header("BGM再生スピーカー")]
    [SerializeField] private AudioSource bgmSource;

    [Header("シーンごとのBGM")]
    [SerializeField] private AudioClip playBgmClip;    // 導入・プレイ中のホラー環境音
    [SerializeField] private AudioClip clearBgmClip;   // ゲームクリア後の夜明けBGM

    private void Awake()
    {
        if (bgmSource == null)
        {
            bgmSource = GetComponent<AudioSource>() ?? gameObject.AddComponent<AudioSource>();
        }
        bgmSource.loop = true;
        bgmSource.spatialBlend = 0f;        // 2Dサウンドとして再生
    }

    private void Start()
    {
        if (GameFlowManager.Instance != null)
        {
            GameFlowManager.Instance.OnPhaseChanged += HandlePhaseChanged;
            HandlePhaseChanged(GameFlowManager.Instance.CurrentPhase);
        }
        else
        {
            PlayClip(playBgmClip);
        }
    }

    private void OnDestroy()
    {
        if (GameFlowManager.Instance != null)
        {
            GameFlowManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
        }
    }

    // 進行フェーズに応じてBGMの再生・停止・切り替え
    private void HandlePhaseChanged(GameFlowManager.FlowPhase phase)
    {
        if (phase == GameFlowManager.FlowPhase.Intro || phase == GameFlowManager.FlowPhase.Playing)
        {
            PlayClip(playBgmClip);
        }
        else if (phase == GameFlowManager.FlowPhase.Clearing)
        {
            // 白飛び閃光の瞬間にホラーBGMを止めて無音の緊張感を作る
            if (bgmSource != null) bgmSource.Stop();
        }
        else if (phase == GameFlowManager.FlowPhase.StageClear)
        {
            // 夜明けとともにクリアBGMを再生
            PlayClip(clearBgmClip);
        }
    }

    // 指定されたBGMを再生
    private void PlayClip(AudioClip clip)
    {
        if (bgmSource == null || clip == null) return;
        if (bgmSource.clip == clip && bgmSource.isPlaying) return;

        bgmSource.clip = clip;
        bgmSource.Play();
    }
}