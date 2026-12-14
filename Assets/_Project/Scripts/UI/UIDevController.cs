using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class UIDevController : MonoBehaviour
{
    const float SuperCooldownSeconds = 15f;

    [Header("Lobby")]
    public VisualTreeAsset lobbyTree;
    public StyleSheet lobbyStyle;

    [Header("Hero Select")]
    public VisualTreeAsset heroSelectTree;
    public StyleSheet heroSelectStyle;

    [Header("Map Select")]
    public VisualTreeAsset mapSelectTree;
    public StyleSheet mapSelectStyle;

    [Header("Battle HUD")]
    public VisualTreeAsset battleHudTree;
    public StyleSheet battleHudStyle;

    [Header("Match Result")]
    public VisualTreeAsset matchResultTree;
    public StyleSheet matchResultStyle;

    [Header("Loading")]
    public VisualTreeAsset loadingTree;
    public StyleSheet loadingStyle;

    LobbyView lobby;
    HeroSelectView heroSelect;
    MapSelectView mapSelect;
    BattleHudView battleHud;
    MatchResultView matchResult;
    LoadingView loading;

    Coroutine simulation;
    Coroutine hudRoutine;

    int selectedHeroIndex;
    int selectedMapIndex;
    float superElapsed;
    bool hudActive;

    public static void Configure(PanelSettings settings)
    {
        settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        settings.referenceResolution = new Vector2Int(1920, 1080);
        settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
        settings.match = 0.5f;
    }

    void Start()
    {
        var document = GetComponent<UIDocument>();
        if (document.panelSettings == null)
        {
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            Configure(settings);
            document.panelSettings = settings;
        }

        VisualElement root = document.rootVisualElement;
        root.StretchToParentSize();
        root.style.flexGrow = 1;

        AddStyle(root, lobbyStyle);
        AddStyle(root, heroSelectStyle);
        AddStyle(root, mapSelectStyle);
        AddStyle(root, battleHudStyle);
        AddStyle(root, matchResultStyle);
        AddStyle(root, loadingStyle);

        if (lobbyTree != null)
        {
            TemplateContainer el = InstantiateFull(root, lobbyTree);
            lobby = new LobbyView(el);
            lobby.OpenHeroesClicked += ShowHeroes;
            lobby.OpenMapsClicked += ShowMaps;
            lobby.PlayClicked += StartMatchFlow;
        }

        if (heroSelectTree != null)
        {
            TemplateContainer el = InstantiateFull(root, heroSelectTree);
            heroSelect = new HeroSelectView(el, UIDevCatalog.Heroes);
            heroSelect.BackClicked += ShowLobby;
            heroSelect.HeroSelected += index =>
            {
                selectedHeroIndex = index;
                RefreshLobby();
                ShowLobby();
            };
        }

        if (mapSelectTree != null)
        {
            TemplateContainer el = InstantiateFull(root, mapSelectTree);
            mapSelect = new MapSelectView(el, UIDevCatalog.Maps);
            mapSelect.BackClicked += ShowLobby;
            mapSelect.MapSelected += index =>
            {
                selectedMapIndex = index;
                RefreshLobby();
                ShowLobby();
            };
        }

        if (battleHudTree != null)
        {
            TemplateContainer el = InstantiateFull(root, battleHudTree);
            battleHud = new BattleHudView(el);
            battleHud.SuperClicked += TriggerSuper;
            battleHud.EndMatchClicked += ShowResult;
        }

        if (matchResultTree != null)
        {
            TemplateContainer el = InstantiateFull(root, matchResultTree);
            matchResult = new MatchResultView(el);
            matchResult.LobbyClicked += ShowLobby;
            matchResult.ReplayClicked += StartMatchFlow;
        }

        if (loadingTree != null)
        {
            TemplateContainer el = InstantiateFull(root, loadingTree);
            el.pickingMode = PickingMode.Ignore;
            loading = new LoadingView(el);
        }

        root.Add(BuildDevPanel());
        RefreshLobby();
        ShowLobby();
    }

    static void AddStyle(VisualElement root, StyleSheet sheet)
    {
        if (sheet != null) root.styleSheets.Add(sheet);
    }

    static TemplateContainer InstantiateFull(VisualElement root, VisualTreeAsset tree)
    {
        TemplateContainer element = tree.Instantiate();
        element.StretchToParentSize();
        root.Add(element);
        return element;
    }

    void HideAllScreens()
    {
        hudActive = false;
        if (hudRoutine != null)
        {
            StopCoroutine(hudRoutine);
            hudRoutine = null;
        }

        lobby?.SetVisible(false);
        heroSelect?.SetVisible(false);
        mapSelect?.SetVisible(false);
        battleHud?.SetVisible(false);
        matchResult?.SetVisible(false);
    }

    void RefreshLobby()
    {
        if (lobby == null) return;
        lobby.SetSelection(UIDevCatalog.Heroes[selectedHeroIndex], UIDevCatalog.Maps[selectedMapIndex]);
    }

    void ShowLobby()
    {
        HideAllScreens();
        lobby?.SetVisible(true);
    }

    void ShowHeroes()
    {
        HideAllScreens();
        heroSelect?.Open(selectedHeroIndex);
    }

    void ShowMaps()
    {
        HideAllScreens();
        mapSelect?.Open(selectedMapIndex);
    }

    void ShowHud()
    {
        HideAllScreens();
        if (battleHud == null) return;

        UIDevCatalog.HeroOption hero = UIDevCatalog.Heroes[selectedHeroIndex];
        battleHud.SetHero(hero, hero.health);
        battleHud.SetScore(12, 9, 20, 135f);
        battleHud.SetSuperProgress(0f, SuperCooldownSeconds);
        battleHud.SetVisible(true);

        hudActive = true;
        superElapsed = 0f;
        hudRoutine = StartCoroutine(HudSimulationRoutine());
    }

    void ShowResult()
    {
        HideAllScreens();
        matchResult?.ShowResult(
            "VICTORY",
            "Kill limit reached",
            20,
            14,
            UIDevCatalog.Maps[selectedMapIndex],
            UIDevCatalog.Heroes[selectedHeroIndex]
        );
    }

    void TriggerSuper()
    {
        if (!hudActive || superElapsed < SuperCooldownSeconds) return;
        superElapsed = 0f;
        battleHud?.SetSuperProgress(0f, SuperCooldownSeconds);
        Debug.Log("UIDev: Super activated for " + UIDevCatalog.Heroes[selectedHeroIndex].name);
    }

    void StartMatchFlow()
    {
        if (loading == null)
        {
            ShowHud();
            return;
        }

        if (simulation != null) StopCoroutine(simulation);
        simulation = StartCoroutine(SimulateRoutine(openHudAfter: true));
    }

    void SimulateLoadingOnly()
    {
        if (loading == null) return;
        if (simulation != null) StopCoroutine(simulation);
        simulation = StartCoroutine(SimulateRoutine(openHudAfter: false));
    }

    IEnumerator SimulateRoutine(bool openHudAfter)
    {
        string mapName = UIDevCatalog.Maps[selectedMapIndex].name;
        loading.Show("Preparing " + mapName);
        yield return new WaitForSecondsRealtime(0.45f);

        loading.SetProgress(0.15f, "Generating map");
        yield return new WaitForSecondsRealtime(0.5f);
        loading.SetProgress(0.4f, "Building level");
        yield return new WaitForSecondsRealtime(0.5f);
        loading.SetProgress(0.7f, "Preparing navigation");
        yield return new WaitForSecondsRealtime(0.5f);
        loading.SetProgress(0.9f, "Spawning fighters");
        yield return new WaitForSecondsRealtime(0.4f);
        loading.SetProgress(1f, "Ready");
        yield return new WaitForSecondsRealtime(0.35f);

        if (openHudAfter) ShowHud();
        loading.Hide();
        simulation = null;
    }

    IEnumerator HudSimulationRoutine()
    {
        for (int c = 3; c >= 1; c--)
        {
            battleHud.SetBanner(c.ToString());
            yield return new WaitForSecondsRealtime(0.75f);
        }

        battleHud.SetBanner("FIGHT!");
        yield return new WaitForSecondsRealtime(0.7f);
        battleHud.SetBanner("");

        float matchTime = 135f;
        while (hudActive && matchTime > 0f)
        {
            float dt = Time.unscaledDeltaTime;
            matchTime = Mathf.Max(0f, matchTime - dt);
            superElapsed = Mathf.Min(SuperCooldownSeconds, superElapsed + dt);

            battleHud.SetScore(12, 9, 20, matchTime);
            battleHud.SetSuperProgress(superElapsed / SuperCooldownSeconds, SuperCooldownSeconds - superElapsed);
            yield return null;
        }
    }

    VisualElement BuildDevPanel()
    {
        var panel = new VisualElement();
        panel.style.position = Position.Absolute;
        panel.style.left = 16;
        panel.style.bottom = 16;
        panel.style.flexDirection = FlexDirection.Row;
        panel.style.paddingLeft = 8;
        panel.style.paddingRight = 8;
        panel.style.paddingTop = 8;
        panel.style.paddingBottom = 8;
        panel.style.backgroundColor = new Color(0f, 0f, 0f, 0.6f);
        panel.style.borderTopLeftRadius = 8;
        panel.style.borderTopRightRadius = 8;
        panel.style.borderBottomLeftRadius = 8;
        panel.style.borderBottomRightRadius = 8;

        panel.Add(MakeButton("Lobby", ShowLobby));
        panel.Add(MakeButton("Heroes", ShowHeroes));
        panel.Add(MakeButton("Maps", ShowMaps));
        panel.Add(MakeButton("HUD", ShowHud));
        panel.Add(MakeButton("Result", ShowResult));
        panel.Add(MakeButton("Loading", SimulateLoadingOnly));
        return panel;
    }

    static Button MakeButton(string text, System.Action onClick)
    {
        var button = new Button(onClick) { text = text };
        button.style.fontSize = 15;
        button.style.marginLeft = 4;
        button.style.marginRight = 4;
        return button;
    }
}
