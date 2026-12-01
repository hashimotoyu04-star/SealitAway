using System;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;

// キーバインド変更に対応したゲーム内アクション一覧
public enum GameAction
{
    TurnLeft,       // 左へ45度回転
    LookUp,         // 正面へ顔を上げる
    TurnRight,      // 右へ45度回転
    PedestalView,   // 台座へ視点移動
    SkillCheck      // スキルチェック入力
}

// ゲームの難易度設定
public enum GameDifficulty
{
    Easy,
    Normal,
    Hard
}

// 音量・難易度・操作キーのカスタマイズ管理とPlayerPrefsへの保存を行うクラス
public class GameSettingsManager : MonoBehaviour
{
    public static GameSettingsManager Instance { get; private set; }

    // PlayerPrefs保存用のキー定数
    private const string PrefMasterVol = "Settings_MasterVol";
    private const string PrefBgmVol = "Settings_BgmVol";
    private const string PrefSeVol = "Settings_SeVol";
    private const string PrefDifficulty = "Settings_Difficulty";

    private const string PrefKeyTurnLeft = "Settings_Key_TurnLeft";
    private const string PrefKeyLookUp = "Settings_Key_LookUp";
    private const string PrefKeyTurnRight = "Settings_Key_TurnRight";
    private const string PrefKeyPedestalView = "Settings_Key_PedestalView";
    private const string PrefKeySkillCheck = "Settings_Key_SkillCheck";

    [Header("AudioMixer 連携（任意）")]
    [SerializeField] private AudioMixer audioMixer;
    [SerializeField] private string masterVolumeParam = "MasterVolume";
    [SerializeField] private string bgmVolumeParam = "BGMVolume";
    [SerializeField] private string seVolumeParam = "SEVolume";

    [Header("デフォルト音量（0.0〜1.0）")]
    [Range(0f, 1f)] [SerializeField] private float defaultMasterVolume = 0.8f;
    [Range(0f, 1f)] [SerializeField] private float defaultBgmVolume = 0.3f;
    [Range(0f, 1f)] [SerializeField] private float defaultSeVolume = 0.8f;

    [Header("デフォルト難易度")]
    [SerializeField] private GameDifficulty defaultDifficulty = GameDifficulty.Normal;

    [Header("デフォルト操作キー")]
    [SerializeField] private Key defaultTurnLeftKey = Key.A;
    [SerializeField] private Key defaultLookUpKey = Key.W;
    [SerializeField] private Key defaultTurnRightKey = Key.D;
    [SerializeField] private Key defaultPedestalViewKey = Key.S;
    [SerializeField] private Key defaultSkillCheckKey = Key.Space;

    // 現在の設定値
    public float MasterVolume { get; private set; }
    public float BgmVolume { get; private set; }
    public float SeVolume { get; private set; }
    public GameDifficulty Difficulty { get; private set; }

    public Key TurnLeftKey { get; private set; }
    public Key LookUpKey { get; private set; }
    public Key TurnRightKey { get; private set; }
    public Key PedestalViewKey { get; private set; }
    public Key SkillCheckKey { get; private set; }

    // 設定変更時にUIの表示などを変更するためのイベント
    public event Action OnSettingsChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // 起動時に保存済み設定を復元し，反映
        LoadSettings();
        ApplyVolumes();
    }

    // 指定されたアクションに割り振られているキーを取得
    public Key GetKey(GameAction action)
    {
        return action switch
        {
            GameAction.TurnLeft => TurnLeftKey,
            GameAction.LookUp => LookUpKey,
            GameAction.TurnRight => TurnRightKey,
            GameAction.PedestalView => PedestalViewKey,
            GameAction.SkillCheck => SkillCheckKey,
            _ => Key.None
        };
    }

    // 指定アクションの操作キーを変更し，保存
    public void SetKey(GameAction action, Key key)
    {
        if (key == Key.None) return;

        switch (action)
        {
            case GameAction.TurnLeft:
                TurnLeftKey = key;
                PlayerPrefs.SetString(PrefKeyTurnLeft, key.ToString());
                break;
            case GameAction.LookUp:
                LookUpKey = key;
                PlayerPrefs.SetString(PrefKeyLookUp, key.ToString());
                break;
            case GameAction.TurnRight:
                TurnRightKey = key;
                PlayerPrefs.SetString(PrefKeyTurnRight, key.ToString());
                break;
            case GameAction.PedestalView:
                PedestalViewKey = key;
                PlayerPrefs.SetString(PrefKeyPedestalView, key.ToString());
                break;
            case GameAction.SkillCheck:
                SkillCheckKey = key;
                PlayerPrefs.SetString(PrefKeySkillCheck, key.ToString());
                break;
        }
        PlayerPrefs.Save();
        OnSettingsChanged?.Invoke();
    }

    // 難易度を変更して保存
    public void SetDifficulty(GameDifficulty difficulty)
    {
        Difficulty = difficulty;
        PlayerPrefs.SetInt(PrefDifficulty, (int)Difficulty);
        PlayerPrefs.Save();
        OnSettingsChanged?.Invoke();
    }

    // 各種音量の設定用公開メソッド
    public void SetMasterVolume(float value) => SetVolume(PrefMasterVol, value, v => MasterVolume = v);
    public void SetBgmVolume(float value) => SetVolume(PrefBgmVol, value, v => BgmVolume = v);
    public void SetSeVolume(float value) => SetVolume(PrefSeVol, value, v => SeVolume = v);

    // 音量値を0~1に制限して保存・反映する共通処理
    private void SetVolume(string prefKey, float value, Action<float> setter)
    {
        float clamped = Mathf.Clamp01(value);
        setter(clamped);
        PlayerPrefs.SetFloat(prefKey, clamped);
        PlayerPrefs.Save();
        ApplyVolumes();
        OnSettingsChanged?.Invoke();
    }

    // すべての設定値をデフォルト状態へ初期化し，保存
    public void ResetToDefaults()
    {
        MasterVolume = defaultMasterVolume;
        BgmVolume = defaultBgmVolume;
        SeVolume = defaultSeVolume;
        Difficulty = defaultDifficulty;

        TurnLeftKey = defaultTurnLeftKey;
        LookUpKey = defaultLookUpKey;
        TurnRightKey = defaultTurnRightKey;
        PedestalViewKey = defaultPedestalViewKey;
        SkillCheckKey = defaultSkillCheckKey;

        PlayerPrefs.SetFloat(PrefMasterVol, MasterVolume);
        PlayerPrefs.SetFloat(PrefBgmVol, BgmVolume);
        PlayerPrefs.SetFloat(PrefSeVol, SeVolume);
        PlayerPrefs.SetInt(PrefDifficulty, (int)Difficulty);

        PlayerPrefs.SetString(PrefKeyTurnLeft, TurnLeftKey.ToString());
        PlayerPrefs.SetString(PrefKeyLookUp, LookUpKey.ToString());
        PlayerPrefs.SetString(PrefKeyTurnRight, TurnRightKey.ToString());
        PlayerPrefs.SetString(PrefKeyPedestalView, PedestalViewKey.ToString());
        PlayerPrefs.SetString(PrefKeySkillCheck, SkillCheckKey.ToString());
        PlayerPrefs.Save();

        ApplyVolumes();
        OnSettingsChanged?.Invoke();
    }

    // PlayerPrefsから保存済みの設定を読み込み
    private void LoadSettings()
    {
        MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMasterVol, defaultMasterVolume));
        BgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefBgmVol, defaultBgmVolume));
        SeVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefSeVol, defaultSeVolume));
        Difficulty = (GameDifficulty)PlayerPrefs.GetInt(PrefDifficulty, (int)defaultDifficulty);

        TurnLeftKey = LoadKeyPref(PrefKeyTurnLeft, defaultTurnLeftKey);
        LookUpKey = LoadKeyPref(PrefKeyLookUp, defaultLookUpKey);
        TurnRightKey = LoadKeyPref(PrefKeyTurnRight, defaultTurnRightKey);
        PedestalViewKey = LoadKeyPref(PrefKeyPedestalView, defaultPedestalViewKey);
        SkillCheckKey = LoadKeyPref(PrefKeySkillCheck, defaultSkillCheckKey);
    }

    // 文字列として保存されたキー名をKey列挙型へ変換して読み込み
    private Key LoadKeyPref(string prefKey, Key fallback)
    {
        string saved = PlayerPrefs.GetString(prefKey, string.Empty);
        if (!string.IsNullOrEmpty(saved) && Enum.TryParse(saved, out Key parsed) && parsed != Key.None)
        {
            return parsed;
        }
        return fallback;
    }

    // 現在の音量設定をAudioListenerおよびMixerへ適用
    private void ApplyVolumes()
    {
        AudioListener.volume = MasterVolume;
        if (audioMixer != null)
        {
            SetMixerDecibel(masterVolumeParam, MasterVolume);
            SetMixerDecibel(bgmVolumeParam, BgmVolume);
            SetMixerDecibel(seVolumeParam, SeVolume);
        }
    }

    // 音量を人の聴覚に合わせたデシベル値へ変換
    private void SetMixerDecibel(string paramName, float linearVolume)
    {
        if (string.IsNullOrEmpty(paramName)) return;
        float db = linearVolume > 0.0001f ? Mathf.Log10(linearVolume) * 20f : -80f;
        audioMixer.SetFloat(paramName, db);
    }
}