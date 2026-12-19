using System.Collections;
using UnityEngine;

public class MapManager : MonoBehaviour
{
    public GameModeConfig config;

    [Tooltip("Optional base material (for example URP Lit). Use it if the shader is not found in a build.")]
    public Material baseMaterial;

    [Tooltip("Optional transparent material for faded grass (URP Lit, Surface = Transparent). Assign it if the fade does not work in a build.")]
    public Material grassFadeMaterial;

    [Tooltip("Optional ground texture tiled across the arena floor.")]
    public Texture2D floorTexture;

    [Tooltip("Optional prefab used to render Grass tiles (e.g. trees_A_large).")]
    public GameObject grassPrefab;

    [Header("Perimeter Barriers")]
    public GameObject barrierPrefab;
    public GameObject barrierColumnPrefab;
    public GameObject barrierHalfPrefab;
    public GameObject barrierColumnHalfPrefab;
    public GameObject barrierCornerPrefab;

    [Header("Decor & Loot")]
    public GameObject barrelPrefab;
    public GameObject boxSmallPrefab;
    public GameObject boxStackedPrefab;
    public GameObject cratesStackedPrefab;
    public GameObject lootCratePrefab;
    public GameObject coinPrefab;
    public int lootCrateHp = 5000;
    public GameObject[] waterDecorPrefabs;
    public GameObject[] steelPrefabs;
    public GameObject[] wallPrefabs;
    public GameObject[] flowerDecorPrefabs;
    public GameObject jumpPadPrefab;
    public GameObject objectivePrefab;

    [Header("Outside Background")]
    public GameObject[] hillPrefabs;
    public GameObject[] mountainPrefabs;
    public GameObject[] cloudPrefabs;

    [Tooltip("Show the loading screen while the map is built.")]
    public bool showLoadingScreen = true;

    [Tooltip("Minimum time the loading screen stays visible, in seconds.")]
    public float minLoadingTime = 0.6f;

    public bool buildOnAwake = true;
    public bool setupCamera = true;
    public bool buildNavMesh = true;

    [Tooltip("Gas zone in free for all mode. It is added to this object automatically.")]
    public bool useZone = true;

    [Tooltip("0 = random map every time. Any other number = always the same map.")]
    public int seed;

    [Tooltip("Read-only info: seed of the last built map. Copy it into Seed to repeat the map.")]
    public int lastSeed;

    public MapGrid CurrentGrid { get; private set; }
    public MatchStats Stats { get; private set; }
    public FreeForAllController FreeForAll { get; private set; }
    public MatchResult Result => Stats?.Result;

    Coroutine loadRoutine;
    bool loadingScreenVisible;
    bool externalLoadingScreen;

    public static bool Loading { get; private set; }
    public static event System.Action<string> LoadingStarted;
    public static event System.Action<float, string> LoadingProgress;
    public static event System.Action LoadingFinished;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Loading = false;
        SharedBaseMaterial = null;
        LoadingStarted = null;
        LoadingProgress = null;
        LoadingFinished = null;
    }

    public static Material SharedBaseMaterial { get; private set; }

    void Awake()
    {
        SharedBaseMaterial = baseMaterial;
        if (!buildOnAwake || BattleUI.IsActive || FindAnyObjectByType<BattleUI>() != null) return;

        if (Application.isPlaying)
        {
            var spawner = FindAnyObjectByType<PlayerSpawner>();
            loadRoutine = StartCoroutine(LoadRoutine(seed, spawner != null && spawner.spawnOnStart));
        }
        else
        {
            Build();
        }
    }

    void OnDisable()
    {
        CancelLoad();
        StopMatch();
    }

    void OnDestroy()
    {
        MapNavMesh.Clear();
        MapQuery.Grid = null;
    }

    [ContextMenu("Build Map")]
    public void Build()
    {
        RunSync(BuildSteps(seed, false));
    }

    public void NewMatch(int forcedSeed = 0)
    {
        if (!Application.isPlaying)
        {
            RunSync(BuildSteps(forcedSeed, true));
            return;
        }

        if (Loading) return;
        loadRoutine = StartCoroutine(LoadRoutine(forcedSeed, true));
    }

    [ContextMenu("New Match (random map)")]
    void NewMatchRandom()
    {
        NewMatch(0);
    }

    public void ClearMatch()
    {
        CancelLoad();
        ClearMatchContent();
    }

    void StopMatch()
    {
        FreeForAll?.Dispose();
        FreeForAll = null;

        var match = GetComponent<MatchController>();
        if (match != null) match.Stop();

        if (Stats != null)
        {
            Stats.Dispose();
            Stats = null;
            Time.timeScale = 1f;
        }

        var zone = GetComponent<ZoneController>();
        if (zone != null) zone.Stop();
    }

    void ClearMatchContent()
    {
        StopMatch();

        var spawner = FindAnyObjectByType<PlayerSpawner>();
        if (spawner != null) spawner.ClearPlayers();

        foreach (Bullet b in FindObjectsByType<Bullet>())
            if (b != null) Destroy(b.gameObject);

        foreach (AreaSuperBarrage s in FindObjectsByType<AreaSuperBarrage>())
            if (s != null) Destroy(s.gameObject);

        foreach (CoinPickup c in FindObjectsByType<CoinPickup>())
            if (c != null) Destroy(c.gameObject);

        MapBuilder.DestroyOld();
    }

    static void RunSync(IEnumerator steps)
    {
        while (steps.MoveNext()) { }
    }

    IEnumerator LoadRoutine(int requestedSeed, bool respawnPlayers)
    {
        ClearMatchContent();
        Loading = true;
        Time.timeScale = 0f;
        loadingScreenVisible = showLoadingScreen;
        externalLoadingScreen = BattleUI.IsActive;

        try
        {
            if (loadingScreenVisible)
            {
                if (externalLoadingScreen) LoadingStarted?.Invoke("Preparing");
                else LoadingScreen.Show("Preparing");
            }
            yield return null;
            yield return null;

            float started = Time.realtimeSinceStartup;
            IEnumerator steps = BuildSteps(requestedSeed, respawnPlayers);
            while (steps.MoveNext()) yield return null;

            float wait = minLoadingTime - (Time.realtimeSinceStartup - started);
            if (wait > 0f) yield return new WaitForSecondsRealtime(wait);

            if (config != null && config.map != null)
                BeginMatch();
        }
        finally
        {
            FinishLoading();
        }
    }

    void CancelLoad()
    {
        if (loadRoutine == null) return;

        StopCoroutine(loadRoutine);
        FinishLoading();
    }

    void FinishLoading()
    {
        loadRoutine = null;
        if (!Loading) return;

        Loading = false;
        if (Stats == null) Time.timeScale = 1f;
        if (!loadingScreenVisible) return;

        if (externalLoadingScreen) LoadingFinished?.Invoke();
        else LoadingScreen.Hide();
    }

    static void Report(float progress, string message)
    {
        if (!Application.isPlaying) return;
        if (BattleUI.IsActive) LoadingProgress?.Invoke(progress, message);
        else LoadingScreen.SetProgress(progress, message);
    }

    IEnumerator BuildSteps(int requestedSeed, bool respawnPlayers)
    {
        if (config == null || config.map == null)
        {
            Debug.LogError("MapManager: config or config.map is not assigned.");
            yield break;
        }

        Report(0.1f, "Generating map");
        yield return null;

        int s = requestedSeed != 0 ? requestedSeed : Random.Range(1, int.MaxValue);
        lastSeed = s;

        MapGrid grid = config.map.CreateGrid(config, s);
        Validate(grid);
        CurrentGrid = grid;
        MapQuery.Grid = grid;

        Report(0.35f, "Building level");
        yield return null;

        SharedBaseMaterial = baseMaterial;
        var perimeter = new MapBuilder.PerimeterPrefabs
        {
            barrier = barrierPrefab,
            barrierColumn = barrierColumnPrefab,
            barrierHalf = barrierHalfPrefab,
            barrierColumnHalf = barrierColumnHalfPrefab,
            barrierCorner = barrierCornerPrefab
        };
        var decor = new MapBuilder.DecorPrefabs
        {
            barrel = barrelPrefab,
            boxSmall = boxSmallPrefab,
            boxStacked = boxStackedPrefab,
            cratesStacked = cratesStackedPrefab,
            lootCrate = lootCratePrefab,
            coin = coinPrefab,
            lootCrateHp = lootCrateHp,
            waterDecor = waterDecorPrefabs,
            steel = steelPrefabs,
            walls = wallPrefabs,
            flowerDecor = flowerDecorPrefabs,
            jumpPad = jumpPadPrefab,
            objective = objectivePrefab,
            hills = hillPrefabs,
            mountains = mountainPrefabs,
            clouds = cloudPrefabs
        };
        MapBuilder.Build(grid, baseMaterial, setupCamera, grassFadeMaterial, config.playerHeight + MapBuilder.GrassHeightMargin, floorTexture, grassPrefab, perimeter, decor);

        Report(0.65f, "Preparing navigation");
        yield return null;

        if (buildNavMesh) MapNavMesh.Build(grid, config.playerRadius + 0.05f);

        Report(0.85f, "Spawning fighters");
        yield return null;

        Debug.Log("MapManager: built '" + config.map.name + "' " + grid.Cols + "x" + grid.Rows + ", seed " + s);

        if (respawnPlayers && Application.isPlaying)
        {
            var spawner = FindAnyObjectByType<PlayerSpawner>();
            if (spawner != null) spawner.SpawnPlayers();
        }
    }

    ZoneController StartZone(MapGrid grid)
    {
        if (!useZone) return null;

        ZoneController zone = GetComponent<ZoneController>();
        if (zone == null) zone = gameObject.AddComponent<ZoneController>();
        zone.Begin(new Vector2(grid.Cols, grid.Rows) * MapBuilder.Cell, baseMaterial);
        return zone;
    }

    void BeginMatch()
    {
        var spawner = FindAnyObjectByType<PlayerSpawner>();
        PlayerIdentity[] fighters = spawner != null ? spawner.GetMatchFighters() : System.Array.Empty<PlayerIdentity>();
        if (config.modeType == GameModeType.FreeForAll && fighters.Length < 2)
        {
            Debug.LogError($"MapManager: FFA needs at least two fighters. Map '{config.map.name}' with seed {lastSeed} spawned {fighters.Length}.");
            ClearMatchContent();
            return;
        }

        Stats = new MatchStats(config, lastSeed, fighters);

        if (config.modeType == GameModeType.FreeForAll)
        {
            Stats.Start();
            FreeForAll = new FreeForAllController(Stats, fighters, StartZone(CurrentGrid));
            Time.timeScale = 1f;
        }
        else
        {
            MatchController match = GetComponent<MatchController>();
            if (match == null) match = gameObject.AddComponent<MatchController>();
            match.Begin(config, this, Stats);
        }
        Report(1f, "Ready");
    }

    void Validate(MapGrid grid)
    {
        if (config.map.modeType != config.modeType)
            Debug.LogWarning("MapManager: map is made for " + config.map.modeType + " but config mode is " + config.modeType + ".");

        if (config.modeType == GameModeType.TeamMatch)
        {
            for (int team = 0; team < config.teamCount; team++)
            {
                int count = 0;
                foreach (SpawnCell sp in grid.Spawns) if (sp.teamId == team) count++;
                if (count < config.playersPerTeam)
                    Debug.LogWarning("MapManager: team " + team + " has " + count + " spawns, config wants " + config.playersPerTeam + ".");
            }
        }
        else
        {
            int count = 0;
            foreach (SpawnCell sp in grid.Spawns) if (sp.teamId == MapGrid.NoTeam) count++;
            if (count < config.freeForAllPlayers)
                Debug.LogWarning("MapManager: map has " + count + " FFA spawns, config wants " + config.freeForAllPlayers + ".");
        }
    }
}
