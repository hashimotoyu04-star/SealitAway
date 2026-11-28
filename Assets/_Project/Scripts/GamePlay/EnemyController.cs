using System.Collections;
using UnityEngine;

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

    private MaterialPropertyBlock eyePropertyBlock;
    private int emissionColorId;
    private float baseEyeLightIntensity;

    private Vector3 directionVector;
    private float currentDistance;
    private float lookedTimer;
    private bool isAttacking;
    private bool isInitialized;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        eyePropertyBlock = new MaterialPropertyBlock();
        emissionColorId = Shader.PropertyToID(emissionColorProperty);

        if (eyeLight != null)
        {
            baseEyeLightIntensity = eyeLight.intensity;
            eyeLight.intensity = 0f;
        }
        SetEyeGlow(0f);
    }

    public void Initialize(int dirIndex, PlayerController player, EnemySpawner enemySpawner, float spawnDistance, EnemyTypeData assignedTypeData = null)
    {
        typeData = assignedTypeData != null ? assignedTypeData : defaultTypeData;
        if (typeData == null) return;

        enemyDirectionIndex = GameStateManager.NormalizeDirection(dirIndex);
        playerController = player;
        spawner = enemySpawner;
        currentDistance = Mathf.Max(spawnDistance, typeData.attackDistance);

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

        if (state.IsGameplayPaused)
        {
            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Pause();
            }
            return;
        }

        if (audioSource != null && typeData.footStepSound != null && !audioSource.isPlaying)
        {
            audioSource.UnPause();
        }

        currentDistance = Mathf.Max(0f, currentDistance - typeData.moveSpeed * Time.deltaTime);
        UpdateApproachAndVisuals();

        if (UpdateRepelProgress(state)) return;

        if (currentDistance <= typeData.attackDistance)
        {
            isAttacking = true;
            StartCoroutine(JumpscareRoutine(state));
        }
    }

    private void StartFootstepLoop()
    {
        if (audioSource == null || typeData.footStepSound == null) return;

        audioSource.clip = typeData.footStepSound;
        audioSource.volume = typeData.footStepVolume;
        audioSource.loop = true;
        audioSource.Play();
    }

    private void StopFootstepLoop()
    {
        if (audioSource == null) return;

        audioSource.Stop();
        audioSource.loop = false;
        audioSource.clip = null;
    }

    private bool UpdateRepelProgress(GameStateManager state)
    {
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

    private void UpdateApproachAndVisuals()
    {
        Vector3 pos = directionVector * currentDistance;
        pos.y = typeData.groundHeight;
        transform.position = pos;

        FacePlayerHorizontal();
        UpdateEyeGlowByDistance();
    }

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

    private void FacePlayerHorizontal()
    {
        if (playerController == null) return;
        Vector3 lookTarget = new Vector3(playerController.transform.position.x, transform.position.y, playerController.transform.position.z);
        transform.LookAt(lookTarget);
    }

    private IEnumerator JumpscareRoutine(GameStateManager state)
    {
        StopFootstepLoop();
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

    private void RemoveEnemy()
    {
        StopFootstepLoop();
        spawner?.ReleaseDirection(enemyDirectionIndex);
        Destroy(gameObject);
    }
}