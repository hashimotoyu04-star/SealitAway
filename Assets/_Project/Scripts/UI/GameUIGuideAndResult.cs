using TMPro;
using UnityEngine;

public class GameUIGuideAndResult : MonoBehaviour
{
    [Header("タイトル画面の遊び方パネル")]
    [SerializeField] private GameObject howToPlayPanel;

    [Header("プレイ中の常時操作ガイド（HUD）")]
    [SerializeField] private GameObject hudGuidePanel;
    [SerializeField] private TMP_Text objectiveText;       // 現在の目標（例：台座を封印せよ）
    [SerializeField] private TMP_Text controlHintText;     // 操作キーの案内

    [Header("クリア画面のリザルト表示")]
    [SerializeField] private TMP_Text clearTimeText;
    [SerializeField] private TMP_Text skillSuccessCountText;
    [SerializeField] private TMP_Text clearRankText;

    [SerializeField] private SealPedestal SealPedestal;

    private float playElapsedTime;
    private int skillCheckSuccessCount;
    private int skillCheckFailCount;
    private bool isResultUpdated;

    private void Start()
    {
        if (SealPedestal == null) SealPedestal = FindFirstObjectByType<SealPedestal>();
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
        ResetStats();
    }

    private void Update()
    {
        if (GameFlowManager.Instance == null) return;

        var phase = GameFlowManager.Instance.CurrentPhase;

        // プレイ中のみ時間を計測し、操作ガイドを表示
        if (phase == GameFlowManager.FlowPhase.Playing)
        {
            playElapsedTime += Time.deltaTime;
            if (hudGuidePanel != null && !hudGuidePanel.activeSelf) hudGuidePanel.SetActive(true);
            UpdateDynamicGuide();
        }
        else
        {
            if (hudGuidePanel != null && hudGuidePanel.activeSelf) hudGuidePanel.SetActive(false);
        }

        // クリア画面になったらリザルトを1回だけ反映
        if (phase == GameFlowManager.FlowPhase.StageClear && !isResultUpdated)
        {
            isResultUpdated = true;
            UpdateClearResultUI();
        }
        else if (phase == GameFlowManager.FlowPhase.Intro || phase == GameFlowManager.FlowPhase.Title)
        {
            ResetStats();
        }
    }

    private void UpdateDynamicGuide()
    {
        GameStateManager state = GameStateManager.Instance;
        if (state == null) return;

        // スキルチェック発生中かどうかで案内を即座に切り替え
        if (state.IsSkillCheckActive)
        {
            if (objectiveText != null) objectiveText.text = "<color=#FFD700>【スキルチェック発生！】</color>";
            if (controlHintText != null) controlHintText.text = "赤い枠に針が重なる瞬間に <b>[Space / クリック]</b> ！";
        }
        else
        {
            int percent = Mathf.RoundToInt(state.SealProgress * 100f);
            if (objectiveText != null) objectiveText.text = $"目標：呪いの台座を封印せよ（進行度 {percent}%）";
            if (controlHintText != null) controlHintText.text = "<b>[WASD]</b> 移動 / <b>[マウス]</b> 周囲を警戒 / 台座の前で <b>[E / 左クリック長押し]</b> 封印";
        }
    }

    // SealPedestal のスキルチェック成功・失敗時に呼ぶと戦績に記録される
    public void RecordSkillCheckResult(bool isSuccess)
    {
        if (isSuccess) skillCheckSuccessCount++;
        else skillCheckFailCount++;
    }

    private void UpdateClearResultUI()
    {
        int minutes = Mathf.FloorToInt(playElapsedTime / 60f);
        float seconds = playElapsedTime % 60f;

        // 選択中の難易度を取得（EASY / NORMAL / HARD）
        string difficultyLabel = GameSettingsManager.Instance != null
            ? GameSettingsManager.Instance.Difficulty.ToString().ToUpper()
            : "NORMAL";

        if (clearTimeText != null)
            clearTimeText.text = $"難易度：{difficultyLabel}\nクリアタイム：{minutes:00}:{seconds:00.00}";

        if (skillSuccessCountText != null)
            skillSuccessCountText.text = $"スキルチェック成功：{skillCheckSuccessCount} 回（ミス {skillCheckFailCount} 回）";

        if (clearRankText != null)
        {
            string rank = "B";
            float sRankTime = (GameSettingsManager.Instance != null && GameSettingsManager.Instance.Difficulty == GameDifficulty.Hard) ? 110f : 90f;
            float aRankTime = (GameSettingsManager.Instance != null && GameSettingsManager.Instance.Difficulty == GameDifficulty.Hard) ? 150f : 130f;

            if (skillCheckFailCount == 0 && playElapsedTime <= sRankTime) rank = "S";
            else if (skillCheckFailCount <= 1 && playElapsedTime <= aRankTime) rank = "A";
            clearRankText.text = $"評価ランク：<size=140%><color=#FFD700>{rank}</color></size>";
        }
    }

    private void ResetStats()
    {
        playElapsedTime = 0f;
        skillCheckSuccessCount = 0;
        skillCheckFailCount = 0;
        isResultUpdated = false;
    }

    // タイトル画面の「遊び方」ボタン・閉じるボタンから呼び出す
    public void OpenHowToPlay()
    {
        if (howToPlayPanel != null) howToPlayPanel.SetActive(true);
    }

    public void CloseHowToPlay()
    {
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
    }
}