using System.Collections;
using UnityEngine;

// 出現した敵個体の行動を制御するクラス
[RequireComponent(typeof(AudioSource))]
public class EnemyController : MonoBehaviour
{
    [Header("フォールバック設定")]
    [SerializeField] private EnemyTypeData defaultTypeData;

    [Header("目の発光設定（左右両方など複数指定可能）")]
    [SerializeField] private Renderer[] eyeRenderers;
    [SerializeField] private Light eyeLight;
    [SerializeField] private string emissionColorProperty = "_EmissionColor";

    private EnemyTypeData typeData;
    private int enemyDirectionIndex;
    private PlayerController playerController;
    private EnemySpawner spawner;
    private AudioSource audioSource;

    // マテリアルを複製せず個別に発行の強さを変えるためのプロパティブロック
    private MaterialPropertyBlock eyePropertyBlock;
    private int emissionColorId;
    private float baseEyeLightIntensity;

    private Vector3 directionVector;        // 出現方位への水平ベクトル
    private float currentDistance;          // プレイヤーまでの現在距離
    private float lookedTimer;              // プレイヤーに見つめられている累積時間
    private bool isAttacking;               // 襲撃したかフラグ
    private bool isInitialized;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        eyePropertyBlock = new MaterialPropertyBlock();
        emissionColorId = Shader.PropertyToID(emissionColorProperty);

        // 初期状態では目のライトと発光を消灯
        if (eyeLight != null)
        {
            baseEyeLightIntensity = eyeLight.intensity;
            eyeLight.intensity = 0f;
        }
        SetEyeGlow(0f);
    }

    // スポナーによる生成直後の敵のデータの初期化
    public void Initialize(int dirIndex, PlayerController player, EnemySpawner enemySpawner, float spawnDistance, EnemyTypeData assignedTypeData = null)
    {
        typeData = assignedTypeData != null ? assignedTypeData : defaultTypeData;
        if (typeData == null) return;

        enemyDirectionIndex = GameStateManager.NormalizeDirection(dirIndex);
        playerController = player;
        spawner = enemySpawner;
        currentDistance = Mathf.Max(spawnDistance, typeData.attackDistance);

        // 45度刻みの方位インデックスから3D空間上の方向ベクトル
        float angleRad = enemyDirectionIndex * 45f * Mathf.Deg2Rad;
        directionVector = new Vector3(Mathf.Sin(angleRad), 0f, Mathf.Cos(angleRad));

        if (eyeLight != null)
        {
            eyeLight.color = typeData.eyeGlowColor;
        }

        StartFootstepLoop();
        isInitialized = true;
        UpdateApproachAndVisuals();
    }

    private void Update()
    {
        GameStateManager state = GameStateManager.Instance;
        if (!isInitialized || playerController == null || state == null || isAttacking)
        {
            return;
        }

        // ポーズ中もしくは演出中は接近と足音を一時停止
        if (state.IsGameplayPaused)
        {
            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Pause();
            }
            return;
        }

        // ポーズ解除しに足音ループを再開
        if (audioSource != null && typeData.footStepSound != null && !audioSource.isPlaying)
        {
            audioSource.UnPause();
        }

        // プレイヤーへ向かって一定速度で接近
        currentDistance = Mathf.Max(0f, currentDistance - typeData.moveSpeed * Time.deltaTime);
        UpdateApproachAndVisuals();

        // プレイヤーに見つめられて撃退された場合はスキップ
        if (UpdateRepelProgress(state)) return;

        // 攻撃距離まで到達したら襲撃演出へ移行
        if (currentDistance <= typeData.attackDistance)
        {
            isAttacking = true;
            StartCoroutine(JumpscareRoutine(state));
        }
    }

    // 接近中の足音ループ再生を開始
    private void StartFootstepLoop()
    {
        if (audioSource == null || typeData.footStepSound == null) return;

        audioSource.clip = typeData.footStepSound;
        audioSource.volume = typeData.footStepVolume;
        audioSource.loop = true;
        audioSource.Play();
    }

    // 足音ループ再生を停止
    private void StopFootstepLoop()
    {
        if (audioSource == null) return;

        audioSource.Stop();
        audioSource.loop = false;
        audioSource.clip = null;
    }

    // 敵の撃退
    private bool UpdateRepelProgress(GameStateManager state)
    {   
        // プレイヤーが台座を見ていないときに見ている方向に一定時間敵がいるとき撃退
        bool isPlayerLookingEnemy = !state.IsLookingAtPedestal && state.CurrentDirectionIndex == enemyDirectionIndex;
        if (!isPlayerLookingEnemy)
        {
            lookedTimer = 0f;
            return false;
        }

        lookedTimer += Time.deltaTime;
        if (lookedTimer >= typeData.repelDuration)
        {
            RemoveEnemy();
            return true;
        }
        return false;
    }

    // 現在距離に基づいた座標配置・向き・目の発光強度を更新
    private void UpdateApproachAndVisuals()
    {
        Vector3 pos = directionVector * currentDistance;
        pos.y = typeData.groundHeight;
        transform.position = pos;

        FacePlayerHorizontal();
        UpdateEyeGlowByDistance();
    }

    // プレイヤーに近づくにつれて目の発光強度を強める
    private void UpdateEyeGlowByDistance()
    {
        if (typeData == null || currentDistance > typeData.eyeGlowStartDistance)
        {
            SetEyeGlow(0f);
            return;
        }

        float denom = Mathf.Max(0.01f, typeData.eyeGlowStartDistance - typeData.attackDistance);
        float proximity = Mathf.Clamp01((typeData.eyeGlowStartDistance - currentDistance) / denom);
        SetEyeGlow(Mathf.Lerp(0.25f, typeData.maxGlowIntensity, proximity));
    }

    // マテリアルプロパティとポイントライトに発光強度を適用
    private void SetEyeGlow(float intensity)
    {
        Color glowColor = typeData != null ? typeData.eyeGlowColor : Color.red;

        if (eyeRenderers != null)
        {
            for (int i = 0; i < eyeRenderers.Length; i++)
            {
                Renderer r = eyeRenderers[i];
                if (r == null) continue;

                r.GetPropertyBlock(eyePropertyBlock);
                eyePropertyBlock.SetColor(emissionColorId, glowColor * intensity);
                r.SetPropertyBlock(eyePropertyBlock);
            }
        }

        if (eyeLight != null)
        {
            eyeLight.intensity = baseEyeLightIntensity * intensity;
        }
    }

    // 敵の正面をプレイヤーの方向に向ける
    private void FacePlayerHorizontal()
    {
        if (playerController == null) return;
        Vector3 lookTarget = new Vector3(playerController.transform.position.x, transform.position.y, playerController.transform.position.z);
        transform.LookAt(lookTarget);
    }

    // 襲撃演出
    private IEnumerator JumpscareRoutine(GameStateManager state)
    {
        StopFootstepLoop();

        // プレイヤーのカメラを襲撃する敵のほうへ向ける
        playerController.RegisterJumpscareTarget(transform);
        state.StartJumpscare();

        SetEyeGlow(typeData.maxGlowIntensity * 1.5f);

        Vector3 playerPos = playerController.transform.position;
        Vector3 basePos = playerPos + directionVector * typeData.jumpscareDistance;
        float baseHeight = typeData.matchPlayerYInJumpscare ? playerPos.y : typeData.groundHeight;
        basePos.y = baseHeight + typeData.jumpscareHeightOffset;

        transform.position = basePos;
        FacePlayerHorizontal();
        PlayJumpscareSounds();

        // 実時間ペースで振動
        float elapsed = 0f;
        while (elapsed < typeData.jumpscareDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            transform.position = basePos + Random.insideUnitSphere * typeData.jumpscareShakeMagnitude;
            yield return null;
        }

        transform.position = basePos;
        if (typeData.pauseTimeScaleOnJumpscareEnd)
        {
            Time.timeScale = 0f;
        }

        GameFlowManager.Instance?.TriggerGameOver();
    }

    // 襲撃音声を再生
    private void PlayJumpscareSounds()
    {
        if (audioSource == null || typeData.jumpscareSounds == null) return;
        audioSource.Stop();
        audioSource.volume = 1f;
        foreach (AudioClip clip in typeData.jumpscareSounds)
        {
            if (clip != null) audioSource.PlayOneShot(clip);
        }
    }

    // 撃退成功時に足音を止め，使用中方位角を解放
    private void RemoveEnemy()
    {
        StopFootstepLoop();
        spawner?.ReleaseDirection(enemyDirectionIndex);
        Destroy(gameObject);
    }
}