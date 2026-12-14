using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class BattleUI : MonoBehaviour
{
    public static bool IsActive { get; private set; }

    [Serializable]
    public struct MapEntry
    {
        public MapDefinition map;
        public GameModeConfig mode;
    }

    [Header("Data")]
    public HeroDefinition[] heroes;
    public MapEntry[] maps;

    [Header("UI Assets")]
    public VisualTreeAsset lobbyTree;
    public StyleSheet lobbyStyle;
    public VisualTreeAsset heroSelectTree;
    public StyleSheet heroSelectStyle;
    public VisualTreeAsset mapSelectTree;
    public StyleSheet mapSelectStyle;
    public VisualTreeAsset battleHudTree;
    public StyleSheet battleHudStyle;
    public VisualTreeAsset matchResultTree;
    public StyleSheet matchResultStyle;
    public VisualTreeAsset loadingTree;
    public StyleSheet loadingStyle;

    LobbyView lobby;
    HeroSelectView heroSelect;
    MapSelectView mapSelect;
    BattleHudView hud;
    MatchResultView result;
    LoadingView loading;

    UiModels.HeroOption[] heroOptions;
    UiModels.MapOption[] mapOptions;

    MapManager mapManager;
    MatchController match;
    PlayerSpawner spawner;
    HeroPreviewStage previewStage;

    int selectedHeroIndex;
    int selectedMapIndex;
    bool inBattle;
    bool resultShown;
    bool spectating;
    bool humanEliminated;
    PlayerIdentity spectateTarget;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        IsActive = false;
    }

    public static void Configure(PanelSettings settings)
    {
        settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        settings.referenceResolution = new Vector2Int(1920, 1080);
        settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
        settings.match = 0.5f;
    }

    void OnEnable()
    {
        IsActive = true;
        MapManager.LoadingStarted += OnLoadingStarted;
        MapManager.LoadingProgress += OnLoadingProgress;
        MapManager.LoadingFinished += OnLoadingFinished;
        Health.Killed += OnFighterKilled;
    }

    void OnDisable()
    {
        IsActive = false;
        MapManager.LoadingStarted -= OnLoadingStarted;
        MapManager.LoadingProgress -= OnLoadingProgress;
        MapManager.LoadingFinished -= OnLoadingFinished;
        Health.Killed -= OnFighterKilled;
    }

    void Start()
    {
        var doc = GetComponent<UIDocument>();
        if (doc.panelSettings == null)
        {
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            Configure(settings);
            doc.panelSettings = settings;
        }

        mapManager = FindAnyObjectByType<MapManager>();
        spawner = FindAnyObjectByType<PlayerSpawner>();
        previewStage = gameObject.AddComponent<HeroPreviewStage>();

        BuildOptions();

        VisualElement root = doc.rootVisualElement;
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
            lobby = new LobbyView(InstantiateFull(root, lobbyTree, true));
            lobby.SetHeroCount(heroOptions != null ? heroOptions.Length : 0);
            lobby.OpenHeroesClicked += ShowHeroes;
            lobby.OpenMapsClicked += ShowMaps;
            lobby.PlayClicked += StartMatch;
        }

        if (heroSelectTree != null)
        {
            heroSelect = new HeroSelectView(InstantiateFull(root, heroSelectTree, true), heroOptions);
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
            mapSelect = new MapSelectView(InstantiateFull(root, mapSelectTree, true), mapOptions);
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
            hud = new BattleHudView(InstantiateFull(root, battleHudTree, true));
            hud.SuperClicked += OnSuperClicked;
            hud.EndMatchClicked += ReturnToLobby;
            hud.LeaveSpectateClicked += ReturnToLobby;
        }

        if (matchResultTree != null)
        {
            result = new MatchResultView(InstantiateFull(root, matchResultTree, true));
            result.ReplayClicked += StartMatch;
            result.LobbyClicked += ReturnToLobby;
        }

        if (loadingTree != null)
            loading = new LoadingView(InstantiateFull(root, loadingTree, true));

        RefreshLobby();
        ShowLobby();
    }

    void BuildOptions()
    {
        var hList = new List<UiModels.HeroOption>();
        if (heroes != null)
        {
            foreach (HeroDefinition h in heroes)
            {
                var opt = UiModels.HeroOption.From(h);
                if (opt != null) hList.Add(opt);
            }
        }
        heroOptions = hList.ToArray();

        var mList = new List<UiModels.MapOption>();
        if (maps != null)
        {
            foreach (MapEntry m in maps)
            {
                var opt = UiModels.MapOption.From(m.map, m.mode);
                if (opt != null) mList.Add(opt);
            }
        }
        mapOptions = mList.ToArray();
    }

    static void AddStyle(VisualElement root, StyleSheet sheet)
    {
        if (sheet != null) root.styleSheets.Add(sheet);
    }

    static TemplateContainer InstantiateFull(VisualElement root, VisualTreeAsset tree, bool ignorePicking)
    {
        TemplateContainer el = tree.Instantiate();
        el.StretchToParentSize();
        if (ignorePicking) el.pickingMode = PickingMode.Ignore;
        root.Add(el);
        return el;
    }

    void HideAllScreens()
    {
        previewStage?.SetActive(false);
        lobby?.SetVisible(false);
        heroSelect?.SetVisible(false);
        mapSelect?.SetVisible(false);
        hud?.SetVisible(false);
        result?.SetVisible(false);
    }

    void RefreshLobby()
    {
        if (lobby == null) return;
        UiModels.HeroOption hero = heroOptions != null && selectedHeroIndex < heroOptions.Length ? heroOptions[selectedHeroIndex] : null;
        UiModels.MapOption map = mapOptions != null && selectedMapIndex < mapOptions.Length ? mapOptions[selectedMapIndex] : null;
        lobby.SetSelection(hero, map);

        HeroDefinition heroAsset = heroes != null && selectedHeroIndex < heroes.Length ? heroes[selectedHeroIndex] : null;
        if (previewStage != null && heroAsset != null && heroAsset.visualPrefab != null)
        {
            previewStage.Show(heroAsset.visualPrefab, heroAsset.animatorController);
            lobby.SetPreviewTexture(previewStage.Texture);
        }
        else
        {
            lobby.SetPreviewTexture(null);
        }
    }

    void ShowLobby()
    {
        inBattle = false;
        resultShown = false;
        Time.timeScale = 1f;
        HideAllScreens();
        lobby?.SetVisible(true);
        previewStage?.SetActive(true);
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

    void StartMatch()
    {
        if (mapManager == null) return;

        ApplySelectionToConfigs();
        HideAllScreens();
        ResetBattleState();
        inBattle = true;
        Time.timeScale = 1f;
        mapManager.NewMatch(mapManager.seed);
    }

    void ReturnToLobby()
    {
        if (mapManager != null) mapManager.ClearMatch();
        ResetBattleState();
        ShowLobby();
    }

    void ResetBattleState()
    {
        resultShown = false;
        spectating = false;
        humanEliminated = false;
        spectateTarget = null;
        hud?.ClearKillFeed();
        hud?.SetSpectating(false, null);

        var camFollow = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : FindAnyObjectByType<CameraFollow>();
        if (camFollow != null) camFollow.ClearSpectate();
    }

    void ApplySelectionToConfigs()
    {
        HeroDefinition chosenHero = heroes != null && selectedHeroIndex < heroes.Length ? heroes[selectedHeroIndex] : null;
        GameSession.SelectedHeroId = chosenHero != null ? chosenHero.heroName : null;

        if (maps != null && selectedMapIndex < maps.Length)
        {
            MapEntry entry = maps[selectedMapIndex];
            if (entry.mode != null)
            {
                if (entry.map != null) entry.mode.map = entry.map;
                if (chosenHero != null) entry.mode.humanHero = chosenHero;
                if (heroes != null && heroes.Length > 0) entry.mode.heroes = heroes;

                mapManager.config = entry.mode;
                if (spawner != null) spawner.config = entry.mode;
            }
        }
    }

    void OnLoadingStarted(string message)
    {
        loading?.Show(message);
    }

    void OnLoadingProgress(float progress, string message)
    {
        loading?.SetProgress(progress, message);
    }

    void OnLoadingFinished()
    {
        loading?.Hide();
        if (inBattle) hud?.SetVisible(true);
    }

    void Update()
    {
        if (!inBattle || MapManager.Loading || hud == null) return;

        if (match == null) match = FindAnyObjectByType<MatchController>();
        if (spawner == null) spawner = FindAnyObjectByType<PlayerSpawner>();

        GameModeConfig cfg = mapManager != null ? mapManager.config : null;
        if (cfg != null && cfg.modeType == GameModeType.TeamMatch && match != null && match.enabled)
            UpdateTeamMatch(cfg);
        else
            UpdateFreeForAll(cfg);
    }

    void UpdateTeamMatch(GameModeConfig cfg)
    {
        if (match.Current == MatchController.State.Finished)
        {
            hud.SetVisible(false);
            if (!resultShown)
            {
                resultShown = true;
                ShowTeamResult();
            }
            return;
        }

        int humanTeam = GetHumanTeam();
        int myTeam = humanTeam >= 0 ? humanTeam : 0;
        int enemyTeam = myTeam == 0 ? 1 : 0;

        hud.SetVisible(true);
        hud.SetScore(match.Kills(myTeam), match.Kills(enemyTeam), cfg.killsToWin, match.TimeLeft);

        if (match.Current == MatchController.State.Countdown)
            hud.SetBanner(match.CountdownNumber.ToString());
        else if (match.FightBannerActive)
            hud.SetBanner("FIGHT!");
        else
            hud.SetBanner("");

        UpdateHumanStatus();
    }

    void UpdateFreeForAll(GameModeConfig cfg)
    {
        int alive = 0;
        bool humanAlive = false;
        PlayerIdentity fallbackAlive = null;

        foreach (PlayerIdentity id in PlayerIdentity.All)
        {
            if (id.TryGetComponent(out Health h) && h.IsDead) continue;
            alive++;
            if (!id.isBot) humanAlive = true;
            else if (fallbackAlive == null) fallbackAlive = id;
        }

        if (humanEliminated && alive > 1)
        {
            if (spectateTarget == null || (spectateTarget.TryGetComponent(out Health sh) && sh.IsDead))
                StartSpectating(fallbackAlive);

            hud.SetVisible(true);
            hud.SetBanner("");
            hud.SetSpectating(true, FormatFighterName(spectateTarget));
            hud.SetScore(alive, cfg != null ? cfg.freeForAllPlayers : 10, cfg != null ? cfg.freeForAllPlayers : 10, 0f);
            return;
        }

        if ((!humanAlive && !spectating) || alive <= 1)
        {
            hud.SetVisible(false);
            if (!resultShown)
            {
                resultShown = true;
                Time.timeScale = 0f;
                string outcome = humanAlive ? "VICTORY" : "DEFEAT";
                string reason = humanAlive ? "Last fighter standing" : "Eliminated";
                ShowGenericResult(outcome, reason, alive, cfg != null ? cfg.freeForAllPlayers : 10);
            }
            return;
        }

        hud.SetVisible(true);
        hud.SetSpectating(false, null);
        hud.SetBanner("");
        hud.SetScore(alive, cfg != null ? cfg.freeForAllPlayers : 10, cfg != null ? cfg.freeForAllPlayers : 10, 0f);
        UpdateHumanStatus();
    }

    void OnFighterKilled(PlayerIdentity victim, PlayerIdentity killer)
    {
        if (!inBattle || hud == null || victim == null) return;

        string killerText = FormatFighterName(killer);
        string victimText = FormatFighterName(victim);
        Color killerColor = ResolveFeedColor(killer);
        Color victimColor = ResolveFeedColor(victim);
        hud.AddKill(killerText, killerColor, victimText, victimColor);

        GameModeConfig cfg = mapManager != null ? mapManager.config : null;
        if (cfg == null || cfg.modeType != GameModeType.FreeForAll) return;

        if (!victim.isBot)
        {
            humanEliminated = true;
            PlayerIdentity next = PickSpectateTarget(killer, victim);
            if (next != null) StartSpectating(next);
        }
        else if (spectating && victim == spectateTarget)
        {
            PlayerIdentity next = PickSpectateTarget(killer, victim);
            if (next != null) StartSpectating(next);
        }
    }

    PlayerIdentity PickSpectateTarget(PlayerIdentity preferred, PlayerIdentity excluded)
    {
        if (preferred != null && preferred != excluded &&
            (!preferred.TryGetComponent(out Health ph) || !ph.IsDead))
        {
            return preferred;
        }

        foreach (PlayerIdentity id in PlayerIdentity.All)
        {
            if (id == excluded) continue;
            if (id.TryGetComponent(out Health h) && h.IsDead) continue;
            return id;
        }
        return null;
    }

    void StartSpectating(PlayerIdentity target)
    {
        if (target == null) return;
        spectating = true;
        spectateTarget = target;
        hud?.SetSpectating(true, FormatFighterName(target));

        var camFollow = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : FindAnyObjectByType<CameraFollow>();
        if (camFollow != null) camFollow.SetSpectateTarget(target.transform);
    }

    static string FormatFighterName(PlayerIdentity id)
    {
        if (id == null) return "GAS ZONE";
        string hero = id.hero != null ? id.hero.heroName.ToUpperInvariant() : "FIGHTER";
        return id.isBot ? hero : "YOU (" + hero + ")";
    }

    Color ResolveFeedColor(PlayerIdentity id)
    {
        if (id == null) return new Color(0.65f, 0.72f, 0.78f);
        if (!id.isBot) return new Color(0.35f, 0.90f, 0.50f);

        if (spawner != null && spawner.Human != null &&
            spawner.Human.TryGetComponent(out PlayerIdentity humanId) &&
            !humanId.IsEnemyOf(id))
        {
            return new Color(0.38f, 0.66f, 1f);
        }

        return new Color(0.96f, 0.36f, 0.40f);
    }

    void UpdateHumanStatus()
    {
        if (spawner == null || spawner.Human == null) return;

        Transform human = spawner.Human;
        if (human.TryGetComponent(out PlayerIdentity id) && id.hero != null && human.TryGetComponent(out Health hp))
        {
            var opt = UiModels.HeroOption.From(id.hero);
            hud.SetHero(opt, hp.currentHp);
        }

        if (human.TryGetComponent(out Shooter shooter))
            hud.SetSuperProgress(shooter.SuperProgress, shooter.SuperSecondsLeft);
    }

    void OnSuperClicked()
    {
        if (spawner != null && spawner.Human != null &&
            spawner.Human.TryGetComponent(out PlayerShooting shooting))
        {
            shooting.TriggerSuperFromUi();
        }
    }

    int GetHumanTeam()
    {
        if (spawner != null && spawner.Human != null && spawner.Human.TryGetComponent(out PlayerIdentity id))
            return id.teamId;
        return -1;
    }

    void ShowTeamResult()
    {
        if (result == null) return;

        int humanTeam = GetHumanTeam();
        int myTeam = humanTeam >= 0 ? humanTeam : 0;
        int enemyTeam = myTeam == 0 ? 1 : 0;

        string outcome;
        if (match.WinnerTeam == MatchController.Draw) outcome = "DRAW";
        else if (humanTeam >= 0) outcome = match.WinnerTeam == humanTeam ? "VICTORY" : "DEFEAT";
        else outcome = "TEAM " + (match.WinnerTeam + 1) + " WINS";

        string reasonText = match.Reason == MatchController.EndReason.TimeUp ? "Time is up" : "Kill limit reached";
        ShowGenericResult(outcome, reasonText, match.Kills(myTeam), match.Kills(enemyTeam));
    }

    void ShowGenericResult(string outcome, string reasonText, int leftScore, int rightScore)
    {
        if (result == null) return;
        UiModels.HeroOption heroOpt = heroOptions != null && selectedHeroIndex < heroOptions.Length ? heroOptions[selectedHeroIndex] : null;
        UiModels.MapOption mapOpt = mapOptions != null && selectedMapIndex < mapOptions.Length ? mapOptions[selectedMapIndex] : null;
        result.ShowResult(outcome, reasonText, leftScore, rightScore, mapOpt, heroOpt);
    }
}
