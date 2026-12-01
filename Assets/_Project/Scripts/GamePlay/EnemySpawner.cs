using System.Collections.Generic;
using UnityEngine;

// 経過時間と難易度設定に応じて敵のスポーン感覚・出撃数を制御
public class EnemySpawner : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private PlayerController playerController;

    [Header("出現する敵の種類リスト")]
    [SerializeField] private List<EnemyTypeData> enemyTypes = new List<EnemyTypeData>();

    [Header("難易度・出現設定")]
    [SerializeField] private float spawnDistance = 15f;         // プレイヤーからの初期出現距離
    [SerializeField] private float initialSpawnInterval = 6f;   // ゲーム開始時の出現間隔
    [SerializeField] private float minSpawnInterval = 2f;       // 最大難易度時の最短出現間隔
    [SerializeField] private float maxDifficultyTime = 80f;     // 最大難易度に到達するまでの経過時間
    [SerializeField] private int minConcurrentEnemies = 1;      // 序盤の同時出現上限
    [SerializeField] private int maxConcurrentEnemies = 4;      // 終盤の同時出現上限

    // 再利用リスト
    private readonly List<int> availableDirections = new List<int>(GameStateManager.DirectionCount);
    private readonly List<EnemyTypeData> eligibleTypes = new List<EnemyTypeData>();

    private float elapsedTime;
    private float spawnTimer = 2f;      // 開始2秒後に出現

    private void Start()
    {
        ApplyDifficultySettings();
    }

    // GameSettingManagerで選択された難易度に応じて調整
    private void ApplyDifficultySettings()
    {
        if (GameSettingsManager.Instance == null) return;

        switch(GameSettingsManager.Instance.Difficulty)
        {
            case GameDifficulty.Easy:
                initialSpawnInterval = 6.0f;
                minSpawnInterval = 3.2f;
                maxConcurrentEnemies = 2;
                break;
            case GameDifficulty.Normal:
                initialSpawnInterval = 4.5f;
                minSpawnInterval = 2.0f;
                maxConcurrentEnemies = 3;
                break;
            case GameDifficulty.Hard:
                initialSpawnInterval = 3.0f;
                minSpawnInterval = 1.5f;
                maxConcurrentEnemies = 4;
                break;

        }
    }

    private void Update()
    {
        GameStateManager state = GameStateManager.Instance;
        if (state == null || state.IsGameplayPaused) return;

        elapsedTime += Time.deltaTime;
        spawnTimer -= Time.deltaTime;

        // 経過時間から難易度進行度を算出
        float difficultyProgress = maxDifficultyTime > 0f ? Mathf.Clamp01(elapsedTime / maxDifficultyTime) : 1f;
        state.UpdateDifficultyState(elapsedTime, difficultyProgress);

        // 進行度に応じた出現数を算出
        int allowedEnemies = Mathf.RoundToInt(Mathf.Lerp(minConcurrentEnemies, maxConcurrentEnemies, difficultyProgress));
        if (spawnTimer <= 0f && state.ActiveEnemyDirections.Count < allowedEnemies)
        {
            TrySpawnEnemy(state, difficultyProgress);
            spawnTimer = Mathf.Lerp(initialSpawnInterval, minSpawnInterval, difficultyProgress);
        }
    }

    // 敵がいない方位を探索し抽選した敵タイプを生成・初期化
    private void TrySpawnEnemy(GameStateManager state, float difficultyProgress)
    {
        if (playerController == null) return;

        // 8方向のうち未使用の方位をリストアップ
        availableDirections.Clear();
        for (int dir = 0; dir < GameStateManager.DirectionCount; dir++)
        {
            if (!state.IsDirectionOccupied(dir)) availableDirections.Add(dir);
        }

        if (availableDirections.Count == 0) return;

        EnemyTypeData chosenType = PickEnemyType(difficultyProgress);
        if (chosenType == null || chosenType.enemyPrefab == null) return;

        // 空いている方位からランダムに1つ抽選し敵をスポーン
        int chosenDir = availableDirections[Random.Range(0, availableDirections.Count)];
        if (!state.TryReserveDirection(chosenDir)) return;

        EnemyController spawnedEnemy = Instantiate(chosenType.enemyPrefab);
        spawnedEnemy.Initialize(chosenDir, playerController, this, spawnDistance, chosenType);
    }

    // 現在の難易度進行度から敵を重みづけ抽選
    private EnemyTypeData PickEnemyType(float difficultyProgress)
    {
        eligibleTypes.Clear();
        float totalWeight = 0f;

        foreach (EnemyTypeData type in enemyTypes)
        {
            if (type == null || type.enemyPrefab == null || difficultyProgress < type.minDifficultyToSpawn) continue;
            float weight = Mathf.Max(0.01f, type.spawnWeight);
            eligibleTypes.Add(type);
            totalWeight += weight;
        }

        if (eligibleTypes.Count == 0) return null;

        float roll = Random.Range(0f, totalWeight);
        float cumulative = 0f;

        foreach (EnemyTypeData type in eligibleTypes)
        {
            cumulative += Mathf.Max(0.01f, type.spawnWeight);
            if (roll <= cumulative) return type;
        }
        return eligibleTypes[eligibleTypes.Count - 1];
    }

    // 撃退時にその方位の使用を解放
    public void ReleaseDirection(int directionIndex)
    {
        GameStateManager.Instance?.ReleaseDirection(directionIndex);
    }
}