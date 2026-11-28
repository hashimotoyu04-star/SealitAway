using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DifficultySelectorUI : MonoBehaviour
{
    [Header("難易度ボタン")]
    [SerializeField] private Button easyButton;
    [SerializeField] private Button normalButton;
    [SerializeField] private Button hardButton;

    [Header("選択中の難易度表示テキスト（任意）")]
    [SerializeField] private TMP_Text currentDifficultyLabel;

    [Header("ボタンの強調色")]
    [SerializeField] private Color selectedColor = new Color(1f, 0.8f, 0.2f, 1f);
    [SerializeField] private Color normalColor = Color.white;

    private void Start()
    {
        if (easyButton != null) easyButton.onClick.AddListener(() => SelectDifficulty(GameDifficulty.Easy));
        if (normalButton != null) normalButton.onClick.AddListener(() => SelectDifficulty(GameDifficulty.Normal));
        if (hardButton != null) hardButton.onClick.AddListener(() => SelectDifficulty(GameDifficulty.Hard));

        RefreshUI();
    }

    private void SelectDifficulty(GameDifficulty difficulty)
    {
        GameSettingsManager.Instance?.SetDifficulty(difficulty);
        RefreshUI();
    }

    private void RefreshUI()
    {
        GameDifficulty current = GameSettingsManager.Instance != null
            ? GameSettingsManager.Instance.Difficulty
            : GameDifficulty.Normal;

        UpdateButtonVisual(easyButton, current == GameDifficulty.Easy);
        UpdateButtonVisual(normalButton, current == GameDifficulty.Normal);
        UpdateButtonVisual(hardButton, current == GameDifficulty.Hard);

        if (currentDifficultyLabel != null)
        {
            currentDifficultyLabel.text = current switch
            {
                GameDifficulty.Easy => "EASY",
                GameDifficulty.Normal => "NORMAL",
                GameDifficulty.Hard => "HARD",
                _ => "NORMAL"
            };
        }
    }

    private void UpdateButtonVisual(Button btn, bool isSelected)
    {
        if (btn == null) return;
        if (btn.targetGraphic != null)
        {
            btn.targetGraphic.color = isSelected ? selectedColor : normalColor;
        }
    }
}