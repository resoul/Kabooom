using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

public static class BattleUiSetup
{
    const string UiFolder = "Assets/_Project/UI";
    const string HeroesFolder = "Assets/_Project/Configs/Heroes";
    const string ConfigsFolder = "Assets/_Project/Configs";
    const string MapsFolder = "Assets/Maps";
    const string MaterialsFolder = "Assets/_Project/Materials";
    const string AudioFolder = "Assets/_Project/Audio";

    [MenuItem("Tools/UI/Setup Battle UI")]
    public static void SetupBattleUi()
    {
        PanelSettings settings = EnsurePanelSettings();

        var existing = Object.FindAnyObjectByType<BattleUI>();
        GameObject uiObject = existing != null ? existing.gameObject : new GameObject("BattleUI");
        var doc = uiObject.GetComponent<UIDocument>();
        if (doc == null) doc = uiObject.AddComponent<UIDocument>();
        doc.panelSettings = settings;

        var battleUi = existing != null ? existing : uiObject.AddComponent<BattleUI>();
        battleUi.lobbyTree = LoadTree("Lobby/LobbyView.uxml");
        battleUi.lobbyStyle = LoadStyle("Lobby/LobbyView.uss");
        battleUi.heroSelectTree = LoadTree("HeroSelect/HeroSelectView.uxml");
        battleUi.heroSelectStyle = LoadStyle("HeroSelect/HeroSelectView.uss");
        battleUi.mapSelectTree = LoadTree("MapSelect/MapSelectView.uxml");
        battleUi.mapSelectStyle = LoadStyle("MapSelect/MapSelectView.uss");
        battleUi.battleHudTree = LoadTree("BattleHud/BattleHudView.uxml");
        battleUi.battleHudStyle = LoadStyle("BattleHud/BattleHudView.uss");
        battleUi.matchResultTree = LoadTree("MatchResult/MatchResultView.uxml");
        battleUi.matchResultStyle = LoadStyle("MatchResult/MatchResultView.uss");
        battleUi.loadingTree = LoadTree("Loading/LoadingView.uxml");
        battleUi.loadingStyle = LoadStyle("Loading/LoadingView.uss");
        battleUi.settingsTree = LoadTree("Settings/SettingsView.uxml");
        battleUi.settingsStyle = LoadStyle("Settings/SettingsView.uss");
        battleUi.leaderboardTree = LoadTree("Leaderboard/LeaderboardView.uxml");
        battleUi.leaderboardStyle = LoadStyle("Leaderboard/LeaderboardView.uss");

        battleUi.heroes = LoadHeroes();
        battleUi.maps = LoadMaps();
        battleUi.menuMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder + "/lobby.mp3");
        battleUi.finalDuelMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder + "/final-duel.wav");
        battleUi.zoneShrinkCue = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder + "/zone-shrink.wav");

        EnsureMapMaterials();

        EditorUtility.SetDirty(uiObject);
        EditorSceneManager.MarkSceneDirty(uiObject.scene);
        Debug.Log("BattleUiSetup: configured BattleUI with " + battleUi.heroes.Length + " heroes and "
            + battleUi.maps.Length + " maps. Save the scene (Cmd+S) and press Play.");
    }

    static void EnsureMapMaterials()
    {
        var mapManager = Object.FindAnyObjectByType<MapManager>();
        if (mapManager == null) return;

        Directory.CreateDirectory(MaterialsFolder);
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) lit = Shader.Find("Standard");
        if (lit == null) return;

        if (mapManager.baseMaterial == null)
        {
            string path = MaterialsFolder + "/BaseLit.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(lit) { name = "BaseLit" };
                AssetDatabase.CreateAsset(mat, path);
            }
            mapManager.baseMaterial = mat;
        }

        if (mapManager.grassFadeMaterial == null)
        {
            string path = MaterialsFolder + "/GrassFade.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(lit) { name = "GrassFade" };
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.renderQueue = 3000;
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                AssetDatabase.CreateAsset(mat, path);
            }
            mapManager.grassFadeMaterial = mat;
        }

        if (mapManager.floorTexture == null)
        {
            var groundTex = AssetDatabase.LoadAssetAtPath<Texture2D>(MaterialsFolder + "/ground.jpeg");
            if (groundTex != null) mapManager.floorTexture = groundTex;
        }

        if (mapManager.grassPrefab == null)
        {
            var treePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/KayKit/Resource/trees_A_large.fbx");
            if (treePrefab != null) mapManager.grassPrefab = treePrefab;
        }

        const string dungeonFolder = "Assets/KayKit/Resource/Dungeon";
        if (mapManager.barrierPrefab == null)
            mapManager.barrierPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(dungeonFolder + "/barrier.fbx");
        if (mapManager.barrierColumnPrefab == null)
            mapManager.barrierColumnPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(dungeonFolder + "/barrier_column.fbx");
        if (mapManager.barrierHalfPrefab == null)
            mapManager.barrierHalfPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(dungeonFolder + "/barrier_half.fbx");
        if (mapManager.barrierColumnHalfPrefab == null)
            mapManager.barrierColumnHalfPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(dungeonFolder + "/barrier_colum_half.fbx");
        if (mapManager.barrierCornerPrefab == null)
            mapManager.barrierCornerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(dungeonFolder + "/barrier_corner.fbx");

        if (mapManager.barrelPrefab == null)
            mapManager.barrelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(dungeonFolder + "/barrel_large_decorated.fbx");
        if (mapManager.boxSmallPrefab == null)
            mapManager.boxSmallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(dungeonFolder + "/box_small.fbx");
        if (mapManager.boxStackedPrefab == null)
            mapManager.boxStackedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(dungeonFolder + "/box_stacked.fbx");
        if (mapManager.cratesStackedPrefab == null)
            mapManager.cratesStackedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(dungeonFolder + "/crates_stacked.fbx");
        if (mapManager.lootCratePrefab == null)
            mapManager.lootCratePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(dungeonFolder + "/box_small_decorated.fbx");
        if (mapManager.coinPrefab == null)
            mapManager.coinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(dungeonFolder + "/coin_stack_medium.fbx");

        if (mapManager.waterDecorPrefabs == null || mapManager.waterDecorPrefabs.Length == 0)
        {
            const string resFolder = "Assets/KayKit/Resource";
            mapManager.waterDecorPrefabs = new[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>(resFolder + "/waterlily_A.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>(resFolder + "/waterlily_B.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>(resFolder + "/waterplant_A.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>(resFolder + "/waterplant_B.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>(resFolder + "/waterplant_C.fbx")
            };
        }

        if (mapManager.steelPrefabs == null || mapManager.steelPrefabs.Length == 0)
        {
            mapManager.steelPrefabs = new[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>(dungeonFolder + "/pillar.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>(dungeonFolder + "/column.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>(dungeonFolder + "/pillar_decorated.fbx")
            };
        }

        if (mapManager.wallPrefabs == null || mapManager.wallPrefabs.Length == 0)
        {
            mapManager.wallPrefabs = new[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>(dungeonFolder + "/wall.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>(dungeonFolder + "/wall_cracked.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>(dungeonFolder + "/wall_pillar.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>(dungeonFolder + "/wall_broken.fbx")
            };
        }
        if (mapManager.jumpPadPrefab == null)
            mapManager.jumpPadPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(dungeonFolder + "/floor_tile_big_grate.fbx");
        if (mapManager.objectivePrefab == null)
            mapManager.objectivePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(dungeonFolder + "/floor_tile_big_grate.fbx");

        if (mapManager.flowerDecorPrefabs == null || mapManager.flowerDecorPrefabs.Length == 0)
        {
            const string resFolder = "Assets/KayKit/Resource";
            mapManager.flowerDecorPrefabs = new[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>(resFolder + "/tree_single_A_cut.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>(resFolder + "/tree_single_B_cut.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>(resFolder + "/rock_single_A.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>(resFolder + "/rock_single_B.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>(resFolder + "/rock_single_C.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>(resFolder + "/rock_single_D.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>(resFolder + "/rock_single_E.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>(dungeonFolder + "/rubble_half.fbx")
            };
        }

        const string envFolder = "Assets/KayKit/Resource";
        if (mapManager.hillPrefabs == null || mapManager.hillPrefabs.Length == 0)
        {
            mapManager.hillPrefabs = new[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>(envFolder + "/hills_A_trees.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>(envFolder + "/hills_B_trees.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>(envFolder + "/hills_C_trees.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>(envFolder + "/tree_single_A.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>(envFolder + "/tree_single_B.fbx")
            };
        }
        if (mapManager.mountainPrefabs == null || mapManager.mountainPrefabs.Length == 0)
        {
            mapManager.mountainPrefabs = new[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>(envFolder + "/mountain_A_grass_trees.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>(envFolder + "/mountain_B_grass_trees.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>(envFolder + "/mountain_C_grass_trees.fbx")
            };
        }
        if (mapManager.cloudPrefabs == null || mapManager.cloudPrefabs.Length == 0)
        {
            mapManager.cloudPrefabs = new[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>(envFolder + "/cloud_big.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>(envFolder + "/cloud_small.fbx")
            };
        }

        EditorUtility.SetDirty(mapManager);
    }

    static PanelSettings EnsurePanelSettings()
    {
        string themePath = UiFolder + "/UnityDefaultRuntimeTheme.tss";
        string settingsPath = UiFolder + "/PanelSettings.asset";

        if (!File.Exists(themePath))
            File.WriteAllText(themePath, "@import url(\"unity-theme://default\");");

        AssetDatabase.ImportAsset(themePath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(themePath);
        if (theme == null)
        {
            string[] guids = AssetDatabase.FindAssets("t:ThemeStyleSheet");
            if (guids.Length > 0)
                theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(settingsPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<PanelSettings>();
            AssetDatabase.CreateAsset(settings, settingsPath);
        }

        BattleUI.Configure(settings);
        settings.themeStyleSheet = theme;
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
        return settings;
    }

    static VisualTreeAsset LoadTree(string relativePath)
    {
        return AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UiFolder + "/" + relativePath);
    }

    static StyleSheet LoadStyle(string relativePath)
    {
        return AssetDatabase.LoadAssetAtPath<StyleSheet>(UiFolder + "/" + relativePath);
    }

    static HeroDefinition[] LoadHeroes()
    {
        string[] names =
        {
            "Hero_Knight",
            "Hero_Barbarian",
            "Hero_Rogue",
            "Hero_RogueHooded",
            "Hero_Mage",
            "Hero_Ranger",
            "Hero_SkeletonMage"
        };

        var list = new List<HeroDefinition>();
        foreach (string n in names)
        {
            var hero = AssetDatabase.LoadAssetAtPath<HeroDefinition>(HeroesFolder + "/" + n + ".asset");
            if (hero != null) list.Add(hero);
        }
        return list.ToArray();
    }

    static BattleUI.MapEntry[] LoadMaps()
    {
        var mode3v3 = AssetDatabase.LoadAssetAtPath<GameModeConfig>(ConfigsFolder + "/Mode_3v3.asset");
        var modeFfa = AssetDatabase.LoadAssetAtPath<GameModeConfig>(ConfigsFolder + "/Mode_FFA10.asset");

        var list = new List<BattleUI.MapEntry>();
        TryAddMap(list, "Gen3v3", mode3v3);
        TryAddMap(list, "Boomer3v3_Layout", mode3v3);
        TryAddMap(list, "FFA_Maze", modeFfa);
        TryAddMap(list, "FFA_Canyon", modeFfa);
        TryAddMap(list, "FFA_Symmetric", modeFfa);
        return list.ToArray();
    }

    static void TryAddMap(List<BattleUI.MapEntry> list, string mapName, GameModeConfig mode)
    {
        var map = AssetDatabase.LoadAssetAtPath<MapDefinition>(MapsFolder + "/" + mapName + ".asset");
        if (map != null && mode != null)
            list.Add(new BattleUI.MapEntry { map = map, mode = mode });
    }
}
