using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private PlayerController playerController;

    [Header("出現する敵の種類リスト")]
    [SerializeField] private List<EnemyTypeData> enemyTypes = new List<EnemyTypeData>();

    [Header("難易度・出現設定")]
    [SerializeField] private float spawnDistance = 15f;
    [SerializeField] private float initialSpawnInterval = 6f;
    [SerializeField] private float minSpawnInterval = 2f;
    [SerializeField] private float maxDifficultyTime = 90f;
    [SerializeField] private int minConcurrentEnemies = 1;
    [SerializeField] private int maxConcurrentEnemies = 4;

    private readonly List<int> availableDirections = new List<int>(GameStateManager.DirectionCount);
    private readonly List<EnemyTypeData> eligibleTypes = new List<EnemyTypeData>();

    private float elapsedTime;
    private float spawnTimer = 2f;

    private void Start()
    {
        ApplyDifficultySettings();
    }

    private void ApplyDifficultySettings()
    {
        if (GameSettingsManager.Instance == null) return;

        switch(GameSettingsManager.Instance.Difficulty)
        {
            case GameDifficulty.Easy:
                initialSpawnInterval = 7.5f;
                minSpawnInterval = 3.2f;
                maxConcurrentEnemies = 2;
                break;
            case GameDifficulty.Normal:
                initialSpawnInterval = 6.0f;
                minSpawnInterval = 2.0f;
                maxConcurrentEnemies = 3;
                break;
            case GameDifficulty.Hard:
                initialSpawnInterval = 4.5f;
                minSpawnInterval = 1.4f;
                break;

        }
    }

    private void Update()
    {
        GameStateManager state = GameStateManager.Instance;
        if (state == null || state.IsGameplayPaused) return;

        elapsedTime += Time.deltaTime;
        spawnTimer -= Time.deltaTime;

        float difficultyProgress = maxDifficultyTime > 0f ? Mathf.Clamp01(elapsedTime / maxDifficultyTime) : 1f;
        state.UpdateDifficultyState(elapsedTime, difficultyProgress);

        int allowedEnemies = Mathf.RoundToInt(Mathf.Lerp(minConcurrentEnemies, maxConcurrentEnemies, difficultyProgress));
        if (spawnTimer <= 0f && state.ActiveEnemyDirections.Count < allowedEnemies)
        {
            TrySpawnEnemy(state, difficultyProgress);
            spawnTimer = Mathf.Lerp(initialSpawnInterval, minSpawnInterval, difficultyProgress);
        }
    }

    private void TrySpawnEnemy(GameStateManager state, float difficultyProgress)
    {
        if (playerController == null) return;

        availableDirections.Clear();
        for (int dir = 0; dir < GameStateManager.DirectionCount; dir++)
        {
            if (!state.IsDirectionOccupied(dir)) availableDirections.Add(dir);
        }

        if (availableDirections.Count == 0) return;

        EnemyTypeData chosenType = PickEnemyType(difficultyProgress);
        if (chosenType == null || chosenType.enemyPrefab == null) return;

        int chosenDir = availableDirections[Random.Range(0, availableDirections.Count)];
        if (!state.TryReserveDirection(chosenDir)) return;

        EnemyController spawnedEnemy = Instantiate(chosenType.enemyPrefab);
        spawnedEnemy.Initialize(chosenDir, playerController, this, spawnDistance, chosenType);
    }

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

    public void ReleaseDirection(int directionIndex)
    {
        GameStateManager.Instance?.ReleaseDirection(directionIndex);
    }
}