using System.Collections.Generic;
using UnityEngine;

public class AsteroidManager : MonoBehaviour
{
    public static AsteroidManager Instance { get; private set; }

    [Header("Asteroid Prefab")]
    public GameObject asteroidPrefab;

    [Header("Spawning")]
    public int openingCount = 2;           // spawned at once when a level starts
    public int maxActiveAsteroids = 12;
    public float spawnInterval = 3f;       // seconds between spawns on level 1
    public float minSpawnRadius = 18f;
    public float maxSpawnRadius = 38f;
    public float minHeight = 2f;
    public float maxHeight = 16f;
    public float minScale = 1.5f;
    public float maxScale = 4.5f;

    [Header("Movement")]
    public float minSpeed = 1.5f;
    public float maxSpeed = 5f;
    public float rotationSpeed = 35f;

    [Header("Health")]
    public int minHealth = 1;
    public int maxHealth = 7;

    [Header("Levels")]
    public int firstWaveSize = 6;
    public int extraPerLevel = 3;
    public int hardestLevel = 10;          // speed and health stop climbing here
    public float intervalDropPerLevel = 0.2f;
    public float minSpawnInterval = 1.2f;
    public float levelBreak = 4f;          // seconds between levels

    // average random roll (0 = slowest/weakest, 1 = fastest/toughest)
    const float EasiestAverageRoll = 0.25f;
    const float HardestAverageRoll = 0.7f;

    [Header("Score Display")]
    [SerializeField] private int scoreFontSize = 20;

    private GUIStyle scoreStyle;

    public int AsteroidsDestroyed { get; private set; }
    public int Level { get; private set; }
    public IReadOnlyList<GameObject> ActiveAsteroids => activeAsteroids;

    readonly List<GameObject> activeAsteroids = new List<GameObject>();
    float nextSpawnTime;
    float nextLevelTime;
    int leftToSpawn;
    bool betweenLevels;
    GUIStyle bannerStyle;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (!TryGetComponent<OffscreenWarnings>(out _)) gameObject.AddComponent<OffscreenWarnings>();
    }

    void Start()
    {
        StartLevel(1);
    }

    void Update()
    {
        if (PauseMenu.IsPaused) return;

        activeAsteroids.RemoveAll(a => a == null);

        if (betweenLevels)
        {
            if (Time.time >= nextLevelTime) StartLevel(Level + 1);
        }
        else if (leftToSpawn > 0)
        {
            if (Time.time >= nextSpawnTime && activeAsteroids.Count < maxActiveAsteroids)
            {
                nextSpawnTime = Time.time + CurrentSpawnInterval;
                SpawnAsteroid();
            }
        }
        else if (activeAsteroids.Count == 0)
        {
            // every asteroid in the wave was shot or hit the base
            betweenLevels = true;
            nextLevelTime = Time.time + levelBreak;
        }
    }

    float CurrentSpawnInterval =>
        Mathf.Max(minSpawnInterval, spawnInterval - intervalDropPerLevel * (Level - 1));

    // 0 on level 1, 1 from the hardest level on
    float Difficulty => Mathf.InverseLerp(1f, hardestLevel, Level);

    // a 0..1 roll that leans higher as the levels get harder
    float BiasedRoll()
    {
        float average = Mathf.Lerp(EasiestAverageRoll, HardestAverageRoll, Difficulty);
        // Random.value raised to this power averages out to the value above
        return Mathf.Pow(Random.value, 1f / average - 1f);
    }

    void StartLevel(int level)
    {
        Level = level;
        betweenLevels = false;
        leftToSpawn = firstWaveSize + extraPerLevel * (level - 1);

        int opening = Mathf.Min(openingCount, leftToSpawn);
        for (int i = 0; i < opening; i++)
        {
            SpawnAsteroid();
        }

        nextSpawnTime = Time.time + CurrentSpawnInterval;
    }

    public void RegisterAsteroidDestroyed()
    {
        AsteroidsDestroyed++;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void SpawnAsteroid()
    {
        if (asteroidPrefab == null)
        {
            Debug.LogWarning("AsteroidManager: Assign an asteroidPrefab in the Inspector.");
            return;
        }

        leftToSpawn--;

        Vector3 spawnPos = GetRandomSpawnPosition();
        GameObject go = Instantiate(asteroidPrefab, spawnPos, Random.rotation, transform);
        go.transform.localScale = Vector3.one * Random.Range(minScale, maxScale);

        if (go.TryGetComponent<AsteroidController>(out var controller))
        {
            Vector3 targetPoint = new Vector3(
            Random.Range(-2f, 2f),
            0.5f,
            Random.Range(-2f, 2f)
    );
            Vector3 driftDir = (targetPoint - spawnPos).normalized;
            float speed = Mathf.Lerp(minSpeed, maxSpeed, BiasedRoll());
            float health = Mathf.Round(Mathf.Lerp(minHealth, maxHealth, BiasedRoll()));
            controller.Initialize(driftDir * speed, rotationSpeed, health);
        }

        activeAsteroids.Add(go);
    }

    Vector3 GetRandomSpawnPosition()
    {
        float angle = Random.Range(-110f, 110f) * Mathf.Deg2Rad;
        float radius = Random.Range(minSpawnRadius, maxSpawnRadius);
        float y = Random.Range(minHeight, maxHeight);
        return new Vector3(Mathf.Sin(angle) * radius, y, Mathf.Cos(angle) * radius);
    }

    void OnGUI()
    {
        if (scoreStyle == null)
        {
            scoreStyle = new GUIStyle(GUI.skin.label);
        }

        scoreStyle.fontSize = scoreFontSize;
        scoreStyle.normal.textColor = Color.white;

        GUI.Label(new Rect(16f, 16f, 360f, scoreFontSize + 16f), $"Asteroids Destroyed: {AsteroidsDestroyed}", scoreStyle);
        GUI.Label(new Rect(16f, 76f, 360f, scoreFontSize + 16f), $"Level: {Level}", scoreStyle);

        if (betweenLevels && !PauseMenu.IsPaused) DrawLevelBanner();
    }

    void DrawLevelBanner()
    {
        if (bannerStyle == null)
        {
            bannerStyle = new GUIStyle(GUI.skin.label) { fontSize = 34, alignment = TextAnchor.MiddleCenter };
            bannerStyle.normal.textColor = Color.white;
        }

        int seconds = Mathf.CeilToInt(nextLevelTime - Time.time);
        GUI.Label(new Rect(0f, Screen.height * 0.22f, Screen.width, 100f),
            $"Level {Level} cleared\nLevel {Level + 1} in {seconds}", bannerStyle);
    }
}
