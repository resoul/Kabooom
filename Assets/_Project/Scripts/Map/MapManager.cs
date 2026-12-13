using UnityEngine;

public class MapManager : MonoBehaviour
{
    public GameModeConfig config;

    [Tooltip("Optional base material (for example URP Lit). Use it if the shader is not found in a build.")]
    public Material baseMaterial;

    public bool buildOnAwake = true;
    public bool setupCamera = true;
    public bool buildNavMesh = true;

    [Tooltip("0 = random map every time. Any other number = always the same map.")]
    public int seed;

    [Tooltip("Read-only info: seed of the last built map. Copy it into Seed to repeat the map.")]
    public int lastSeed;

    public MapGrid CurrentGrid { get; private set; }

    void Awake()
    {
        if (buildOnAwake) Build();
    }

    void OnDestroy()
    {
        MapNavMesh.Clear();
    }

    [ContextMenu("Build Map")]
    public void Build()
    {
        BuildInternal(seed, false);
    }

    public void NewMatch(int forcedSeed = 0)
    {
        BuildInternal(forcedSeed, true);
    }

    [ContextMenu("New Match (random map)")]
    void NewMatchRandom()
    {
        NewMatch(0);
    }

    void BuildInternal(int requestedSeed, bool respawnPlayers)
    {
        if (config == null || config.map == null)
        {
            Debug.LogError("MapManager: config or config.map is not assigned.");
            return;
        }

        int s = requestedSeed != 0 ? requestedSeed : Random.Range(1, int.MaxValue);
        lastSeed = s;

        MapGrid grid = config.map.CreateGrid(config, s);
        Validate(grid);
        CurrentGrid = grid;

        MapBuilder.Build(grid, baseMaterial, setupCamera);
        if (buildNavMesh) MapNavMesh.Build(grid, config.playerRadius + 0.05f);
        Debug.Log("MapManager: built '" + config.map.name + "' " + grid.Cols + "x" + grid.Rows + ", seed " + s);

        if (respawnPlayers && Application.isPlaying)
        {
            var spawner = FindAnyObjectByType<PlayerSpawner>();
            if (spawner != null) spawner.SpawnPlayers();
        }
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
