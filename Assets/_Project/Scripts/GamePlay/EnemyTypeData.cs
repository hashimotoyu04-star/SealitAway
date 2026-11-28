using UnityEngine;

[CreateAssetMenu(fileName = "EnemyTypeData", menuName = "HorrorGame/Enemy Type Data")]
public class EnemyTypeData : ScriptableObject
{
    [Header("基本情報")]
    public string enemyTypeName = "Stalker";
    public EnemyController enemyPrefab;

    [Header("出現・難易度設定")]
    [Min(0.01f)] public float spawnWeight = 1f;
    [Range(0f, 1f)] public float minDifficultyToSpawn = 0f;

    [Header("移動・撃退・攻撃設定")]
    public float moveSpeed = 1.2f;
    public float repelDuration = 1.5f;
    public float attackDistance = 2.0f;
    public float groundHeight = 0f;

    [Header("目の発光設定")]
    public Color eyeGlowColor = Color.red;
    public float eyeGlowStartDistance = 10f;
    public float maxGlowIntensity = 3f;

    [Header("ジャンプスケア演出設定")]
    public float jumpscareDistance = 1.5f;
    public bool matchPlayerYInJumpscare = true;
    public float jumpscareHeightOffset = 0f;
    public float jumpscareDuration = 1.2f;
    public float jumpscareShakeMagnitude = 0.08f;
    public AudioClip[] jumpscareSounds;
    public bool pauseTimeScaleOnJumpscareEnd = false;

    [Header("足音設定")]
    public AudioClip footStepSound;
    [Range(0f, 1f)] public float footStepVolume = 1f;
}