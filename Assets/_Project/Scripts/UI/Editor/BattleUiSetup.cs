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

        battleUi.heroes = LoadHeroes();
        battleUi.maps = LoadMaps();

        EditorUtility.SetDirty(uiObject);
        EditorSceneManager.MarkSceneDirty(uiObject.scene);
        Debug.Log("BattleUiSetup: configured BattleUI with " + battleUi.heroes.Length + " heroes and "
            + battleUi.maps.Length + " maps. Save the scene (Cmd+S) and press Play.");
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
