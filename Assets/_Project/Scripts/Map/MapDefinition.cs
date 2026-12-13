using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[CreateAssetMenu(fileName = "MapDefinition", menuName = "Boomer/Map Definition")]
public class MapDefinition : ScriptableObject
{
    public enum Source
    {
        Layout,
        Generated
    }

    public GameModeType modeType = GameModeType.TeamMatch;
    public Source source = Source.Layout;

    [Header("Source = Layout")]
    [TextArea(10, 40)]
    public string layout;

    [Header("Source = Generated")]
    public MapGenParams generation = new MapGenParams();

    [Tooltip("Used only by Bake. 0 = random.")]
    public int bakeSeed;

    public MapGrid CreateGrid(GameModeConfig cfg, int seed)
    {
        if (source == Source.Layout)
            return MapGrid.Parse(layout);

        MapGenParams p = generation.Clone();
        GameModeType mode = cfg != null ? cfg.modeType : modeType;
        p.teamMatch = mode == GameModeType.TeamMatch;
        if (cfg != null)
        {
            p.playersPerTeam = cfg.playersPerTeam;
            p.ffaPlayers = cfg.freeForAllPlayers;
        }
        return MapGenerator.Generate(p, seed);
    }

    [ContextMenu("Bake generated map into layout")]
    void Bake()
    {
        if (source != Source.Generated)
        {
            Debug.LogWarning("MapDefinition: Bake works only for Source = Generated.");
            return;
        }

        int seed = bakeSeed != 0 ? bakeSeed : System.Environment.TickCount;
        MapGrid grid = CreateGrid(null, seed);
        layout = string.Join("\n", grid.ToLines());
        source = Source.Layout;
        Debug.Log("MapDefinition: baked seed " + seed + " into layout (" + grid.Cols + "x" + grid.Rows + ").");

#if UNITY_EDITOR
        EditorUtility.SetDirty(this);
#endif
    }
}
