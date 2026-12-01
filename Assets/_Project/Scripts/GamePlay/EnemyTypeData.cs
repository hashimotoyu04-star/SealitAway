using UnityEngine;

// 敵の種類ごとのステータス
[CreateAssetMenu(fileName = "EnemyTypeData", menuName = "HorrorGame/Enemy Type Data")]
public class EnemyTypeData : ScriptableObject
{
    [Header("基本情報")]
    public string enemyTypeName = "Stalker";        // 敵の識別名
    public EnemyController enemyPrefab;             // 生成する敵のプレハブ

    [Header("出現・難易度設定")]
    [Min(0.01f)] public float spawnWeight = 1f;             // 抽選時の出現しやすさ
    [Range(0f, 1f)] public float minDifficultyToSpawn = 0f; // 出現解禁となる難易度

    [Header("移動・撃退・攻撃設定")]
    public float moveSpeed = 1.2f;          // 接近速度
    public float repelDuration = 1.5f;      // 撃退に必要な視認時間
    public float attackDistance = 2.0f;     // 襲撃発動距離
    public float groundHeight = 0f;         // 高さ補正

    [Header("目の発光設定")]
    public Color eyeGlowColor = Color.red;      // 目の発光カラー
    public float eyeGlowStartDistance = 10f;    // 目が光り始める距離
    public float maxGlowIntensity = 3f;         // 最大接近時の発光強度

    [Header("ジャンプスケア演出設定")]
    public float jumpscareDistance = 1.5f;              // プレイヤーの目の前に出現する距離
    public bool matchPlayerYInJumpscare = true;         // プレイヤーの目線に合わせる
    public float jumpscareHeightOffset = 0f;            // 高さ微調整
    public float jumpscareDuration = 1.2f;              // 襲撃演出時間
    public float jumpscareShakeMagnitude = 0.08f;       // 振動の激しさ
    public AudioClip[] jumpscareSounds;                 // 襲撃時音声
    public bool pauseTimeScaleOnJumpscareEnd = false;   // 演出終了フラグ

    [Header("足音設定")]
    public AudioClip footStepSound;                     // 接近中サウンド
    [Range(0f, 1f)] public float footStepVolume = 1f;   // 足音の基準音量
}