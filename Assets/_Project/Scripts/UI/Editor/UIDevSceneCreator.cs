using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

public static class UIDevSceneCreator
{
    const string UiFolder = "Assets/_Project/UI";
    const string ScenePath = "Assets/_Project/Scenes/UIDev.unity";

    [MenuItem("Tools/UI/Create UI Dev Scene")]
    static void Create()
    {
        string treePath = UiFolder + "/Loading/LoadingView.uxml";
        string stylePath = UiFolder + "/Loading/LoadingView.uss";
        string themePath = UiFolder + "/UnityDefaultRuntimeTheme.tss";
        string settingsPath = UiFolder + "/PanelSettings.asset";

        var lobbyTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UiFolder + "/Lobby/LobbyView.uxml");
        var lobbyStyle = AssetDatabase.LoadAssetAtPath<StyleSheet>(UiFolder + "/Lobby/LobbyView.uss");
        var heroTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UiFolder + "/HeroSelect/HeroSelectView.uxml");
        var heroStyle = AssetDatabase.LoadAssetAtPath<StyleSheet>(UiFolder + "/HeroSelect/HeroSelectView.uss");
        var mapTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UiFolder + "/MapSelect/MapSelectView.uxml");
        var mapStyle = AssetDatabase.LoadAssetAtPath<StyleSheet>(UiFolder + "/MapSelect/MapSelectView.uss");
        var hudTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UiFolder + "/BattleHud/BattleHudView.uxml");
        var hudStyle = AssetDatabase.LoadAssetAtPath<StyleSheet>(UiFolder + "/BattleHud/BattleHudView.uss");
        var resultTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UiFolder + "/MatchResult/MatchResultView.uxml");
        var resultStyle = AssetDatabase.LoadAssetAtPath<StyleSheet>(UiFolder + "/MatchResult/MatchResultView.uss");
        var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(treePath);
        var style = AssetDatabase.LoadAssetAtPath<StyleSheet>(stylePath);
        if (tree == null || style == null)
        {
            Debug.LogError("UIDevSceneCreator: LoadingView.uxml / LoadingView.uss not found in " + UiFolder + "/Loading");
            return;
        }

        if (!File.Exists(themePath))
            File.WriteAllText(themePath, "@import url(\"unity-theme://default\");");

        AssetDatabase.ImportAsset(themePath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        AssetDatabase.Refresh();

        var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(themePath);
        if (theme == null)
        {
            string[] guids = AssetDatabase.FindAssets("t:ThemeStyleSheet");
            if (guids.Length > 0)
                theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        if (theme == null)
            Debug.LogError("UIDevSceneCreator: no ThemeStyleSheet found. Create one via Assets > Create > UI Toolkit > Panel Settings Asset and assign its theme to PanelSettings.");

        var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(settingsPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<PanelSettings>();
            AssetDatabase.CreateAsset(settings, settingsPath);
        }
        UIDevController.Configure(settings);
        settings.themeStyleSheet = theme;
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        var camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.07f, 0.08f, 0.11f);

        var uiObject = new GameObject("UIDev");
        var document = uiObject.AddComponent<UIDocument>();
        document.panelSettings = settings;
        var controller = uiObject.AddComponent<UIDevController>();
        controller.lobbyTree = lobbyTree;
        controller.lobbyStyle = lobbyStyle;
        controller.heroSelectTree = heroTree;
        controller.heroSelectStyle = heroStyle;
        controller.mapSelectTree = mapTree;
        controller.mapSelectStyle = mapStyle;
        controller.battleHudTree = hudTree;
        controller.battleHudStyle = hudStyle;
        controller.matchResultTree = resultTree;
        controller.matchResultStyle = resultStyle;
        controller.loadingTree = tree;
        controller.loadingStyle = style;

        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("UIDevSceneCreator: scene created at " + ScenePath + ". Press Play.");
    }
}
