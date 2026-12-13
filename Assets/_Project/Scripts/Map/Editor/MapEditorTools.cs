using UnityEditor;
using UnityEngine;

public static class MapEditorTools
{
    const string Folder = "Assets/Maps";

    static readonly string[] BoomerLayout =
    {
        "BB......1.2.3...GGGO",
        "BB..............GGGO",
        "........GG......GG.O",
        "........GG.........O",
        "GG....xCCC..........",
        "CC..................",
        "....................",
        "....................",
        "...........GGGGG....",
        "...GGG....GGGGGGG...",
        "...GGG...GGGGGGGGG..",
        "...RRx..GGGGCCCGGG..",
        "........GGGGG...GGGG",
        "GGGGG...GSSG....GGGG",
        "GGGGGG........RRGGGG",
        "GGGGGG...VV.....GGGG",
        "GGGGRR...VV...GGGGGG",
        "GGGG..........GGGGGG",
        "GGGG.....GSSG..GGGGG",
        "GGGG.....GGGG.......",
        ".GGGGCCCGGGGG.xRR...",
        "..GGGGGGGGGGG.GGG...",
        "..GGGGGGGGGG..GGG...",
        "...GGGGGGGG...GGG...",
        "....GGGGGG..........",
        "....................",
        "..................CC",
        "..........CCCx....GG",
        "..........GGG.......",
        "O.........GGG.......",
        "OGGG..............BB",
        "OGGG...a.b.c......BB",
    };

    [MenuItem("Tools/Boomer/Create Default Maps")]
    public static void CreateDefaultMaps()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "Maps");

        Create("Boomer3v3_Layout", GameModeType.TeamMatch, def =>
        {
            def.source = MapDefinition.Source.Layout;
            def.layout = string.Join("\n", BoomerLayout);
        });

        Create("Gen3v3", GameModeType.TeamMatch, def =>
        {
            def.source = MapDefinition.Source.Generated;
            def.generation = new MapGenParams
            {
                cols = 20, rows = 32, symmetry = Symmetry.Rotate180,
                spawnClearRadius = 2,
                grassBlobs = 6, grassSize = 24,
                waterBlobs = 2, waterSize = 6,
                crateRects = 3, crateMin = 1, crateMax = 3,
                wallRects = 2, wallMin = 1, wallMax = 3,
                steelLines = 2, steelLength = 3,
                barrels = 2, powerCrates = 0, jumpPads = 1, flowers = 3,
                centerObjective = true, objectiveRadius = 2
            };
        });

        Create("FFA_Maze", GameModeType.FreeForAll, def =>
        {
            def.source = MapDefinition.Source.Generated;
            def.generation = new MapGenParams
            {
                cols = 60, rows = 60, symmetry = Symmetry.MirrorX,
                spawnClearRadius = 3,
                grassBlobs = 0, grassSize = 0,
                waterBlobs = 0, waterSize = 0,
                crateRects = 75, crateMin = 2, crateMax = 5,
                wallRects = 0, wallMin = 1, wallMax = 1,
                steelLines = 0, steelLength = 0,
                barrels = 0, powerCrates = 25, jumpPads = 0, flowers = 0,
                centerObjective = true, objectiveRadius = 4
            };
        });

        Create("FFA_Canyon", GameModeType.FreeForAll, def =>
        {
            def.source = MapDefinition.Source.Generated;
            def.generation = new MapGenParams
            {
                cols = 60, rows = 60, symmetry = Symmetry.None,
                spawnClearRadius = 3,
                grassBlobs = 12, grassSize = 28,
                waterBlobs = 8, waterSize = 40,
                crateRects = 35, crateMin = 2, crateMax = 5,
                wallRects = 8, wallMin = 2, wallMax = 5,
                steelLines = 0, steelLength = 0,
                barrels = 14, powerCrates = 30, jumpPads = 0, flowers = 10,
                centerObjective = false, objectiveRadius = 3
            };
        });

        Create("FFA_Symmetric", GameModeType.FreeForAll, def =>
        {
            def.source = MapDefinition.Source.Generated;
            def.generation = new MapGenParams
            {
                cols = 60, rows = 60, symmetry = Symmetry.Rotate90,
                spawnClearRadius = 3,
                grassBlobs = 5, grassSize = 30,
                waterBlobs = 3, waterSize = 12,
                crateRects = 3, crateMin = 1, crateMax = 3,
                wallRects = 6, wallMin = 1, wallMax = 5,
                steelLines = 0, steelLength = 0,
                barrels = 5, powerCrates = 8, jumpPads = 0, flowers = 0,
                centerObjective = true, objectiveRadius = 4
            };
        });

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Boomer: default maps created in " + Folder);
    }

    static void Create(string name, GameModeType mode, System.Action<MapDefinition> setup)
    {
        string path = Folder + "/" + name + ".asset";
        if (AssetDatabase.LoadAssetAtPath<MapDefinition>(path) != null) return;

        var def = ScriptableObject.CreateInstance<MapDefinition>();
        def.modeType = mode;
        setup(def);
        AssetDatabase.CreateAsset(def, path);
    }
}
