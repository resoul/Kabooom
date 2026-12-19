using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class BattleUI : MonoBehaviour
{
    const double FinalDuelBannerSeconds = 2d;

    enum SurvivalScreen
    {
        Playing,
        Elimination,
        Spectating
    }

    public static bool IsActive { get; private set; }
    internal bool IsCalibratingGraphics { get; private set; }

    Coroutine graphicsCalibration;
    int previousTargetFrameRate;

    [Serializable]
    public struct MapEntry
    {
        public MapDefinition map;
        public GameModeConfig mode;
    }

    [Header("Data")]
    public HeroDefinition[] heroes;
    public MapEntry[] maps;

    [Header("Audio")]
    public AudioClip menuMusic;
    public AudioClip finalDuelMusic;
    public AudioClip zoneShrinkCue;
    [Range(0f, 1f)] public float menuMusicVolume = 0.55f;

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
    public VisualTreeAsset settingsTree;
    public StyleSheet settingsStyle;
    public VisualTreeAsset leaderboardTree;
    public StyleSheet leaderboardStyle;

    LobbyView lobby;
    HeroSelectView heroSelect;
    MapSelectView mapSelect;
    BattleHudView hud;
    MatchResultView result;
    LoadingView loading;
    SettingsView settings;
    LeaderboardView leaderboard;

    UiModels.HeroOption[] heroOptions;
    UiModels.MapOption[] mapOptions;

    MapManager mapManager;
    MatchController match;
    PlayerSpawner spawner;
    HeroPreviewStage previewStage;
    HeroLineupStage lineupStage;
    LeaderboardPodiumStage podiumStage;
    AudioSource musicAudio;
    AudioSource zoneAudio;

    int selectedHeroIndex;
    int selectedMapIndex;
    int matchCoins;
    bool inBattle;
    bool resultShown;
    SurvivalScreen survivalScreen;
    int lastZoneCueStage;
    PlayerIdentity presentedSpectateTarget;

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
        CoinPickup.Collected += OnCoinCollected;
    }

    void OnDisable()
    {
        if (graphicsCalibration != null) StopCoroutine(graphicsCalibration);
        if (IsCalibratingGraphics) FinishGraphicsCalibration();
        IsActive = false;
        MapManager.LoadingStarted -= OnLoadingStarted;
        MapManager.LoadingProgress -= OnLoadingProgress;
        MapManager.LoadingFinished -= OnLoadingFinished;
        Health.Killed -= OnFighterKilled;
        CoinPickup.Collected -= OnCoinCollected;
        SetMusic(null);
        if (zoneAudio != null) zoneAudio.Stop();
    }

    void OnCoinCollected(PlayerIdentity player, int healAmount, float superBonus)
    {
        if (player == null || spawner == null || player.transform != spawner.Human) return;
        matchCoins++;
        hud?.SetCoins(matchCoins);
        hud?.ShowCoinBonus(healAmount);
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
        previewStage.BuildEnvironment(mapManager);
        lineupStage = gameObject.AddComponent<HeroLineupStage>();
        lineupStage.Build(heroes, mapManager);
        podiumStage = gameObject.AddComponent<LeaderboardPodiumStage>();
        podiumStage.Build(heroes, mapManager, LeaderboardView.TopHeroNames);

        GameSettings.ApplyAll();

        musicAudio = gameObject.AddComponent<AudioSource>();
        musicAudio.loop = true;
        musicAudio.playOnAwake = false;
        musicAudio.ignoreListenerPause = true;

        zoneAudio = gameObject.AddComponent<AudioSource>();
        zoneAudio.playOnAwake = false;
        zoneAudio.clip = zoneShrinkCue;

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
        AddStyle(root, settingsStyle);
        AddStyle(root, leaderboardStyle);

        if (lobbyTree != null)
        {
            lobby = new LobbyView(InstantiateFull(root, lobbyTree, true));
            lobby.SetHeroCount(heroOptions != null ? heroOptions.Length : 0);
            lobby.OpenHeroesClicked += ShowHeroes;
            lobby.OpenMapsClicked += ShowMaps;
            lobby.OpenSettingsClicked += ShowSettings;
            lobby.OpenRatingClicked += ShowLeaderboard;
            lobby.PlayClicked += StartMatch;
            lobby.StageDragged += dx => previewStage?.RotateBy(dx);
        }

        if (heroSelectTree != null)
        {
            heroSelect = new HeroSelectView(InstantiateFull(root, heroSelectTree, true), heroOptions);
            heroSelect.SetStageTexture(lineupStage != null ? lineupStage.Texture : null);
            heroSelect.BackClicked += ShowLobby;
            heroSelect.PreviewChanged += index => lineupStage?.SelectHero(index, true);
            heroSelect.StageClicked += uv =>
            {
                if (lineupStage == null) return;
                int hit = lineupStage.PickHero(uv);
                if (hit >= 0) heroSelect.SelectFromStage(hit);
            };
            heroSelect.HeroSelected += index =>
            {
                selectedHeroIndex = index;
                RefreshLobbyHero();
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
                ShowLobby();
            };
        }

        if (battleHudTree != null)
        {
            hud = new BattleHudView(InstantiateFull(root, battleHudTree, true));
            hud.SuperClicked += OnSuperClicked;
            hud.EndMatchClicked += ReturnToLobby;
            hud.LeaveSpectateClicked += ReturnToLobby;
            hud.CycleSpectateClicked += CycleSpectator;
            hud.SpectateResultClicked += OpenPersonalResult;
            hud.MoveStickChanged += dir => PlayerInput.Move = CanControlHuman() ? dir : Vector2.zero;
            hud.AttackStickAiming += dir => GetHumanShooting()?.SetTouchAim(dir);
            hud.AttackStickReleased += (dir, tap, cancel) => GetHumanShooting()?.ReleaseTouchAim(dir, tap, cancel);
            hud.SuperStickAiming += dir => GetHumanShooting()?.SetTouchSuperAim(dir);
            hud.SuperStickReleased += (dir, tap, cancel) => GetHumanShooting()?.ReleaseTouchSuperAim(dir, tap, cancel);
            ApplyTouchSetting();
        }

        if (matchResultTree != null)
        {
            result = new MatchResultView(InstantiateFull(root, matchResultTree, true));
            result.ReplayClicked += StartMatch;
            result.LobbyClicked += ReturnToLobby;
            result.WatchClicked += StartWatching;
        }

        if (loadingTree != null)
            loading = new LoadingView(InstantiateFull(root, loadingTree, true));

        if (settingsTree != null)
        {
            settings = new SettingsView(InstantiateFull(root, settingsTree, true));
            settings.CloseClicked += ShowLobby;
            settings.GraphicsQualityChanged += ChangeGraphicsQuality;
            settings.ResetGraphicsClicked += ResetGraphics;
            settings.PowerSavingChanged += ChangePowerSaving;
            settings.MusicEnabledChanged += enabled =>
            {
                GameSettings.MusicEnabled = enabled;
                SetMenuMusic(!inBattle);
            };
            settings.MusicVolumeChanged += vol =>
            {
                GameSettings.MusicVolume = vol;
                if (musicAudio != null) musicAudio.volume = vol;
            };
            settings.MasterVolumeChanged += vol => GameSettings.MasterVolume = vol;
            settings.AutoFlipChanged += autoFlip =>
            {
                GameSettings.AutoFlipCamera = autoFlip;
                var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : FindAnyObjectByType<CameraFollow>();
                if (cam != null) cam.autoFlipYaw = autoFlip;
            };
            settings.TouchLayoutChanged += ApplyTouchSetting;
        }

        if (leaderboardTree != null)
        {
            leaderboard = new LeaderboardView(InstantiateFull(root, leaderboardTree, true));
            leaderboard.SetPodiumTexture(podiumStage != null ? podiumStage.Texture : null);
            leaderboard.BackClicked += ShowLobby;
        }

        RefreshLobbyHero();
        InitializeGraphics(ShowLobby);
    }

    void InitializeGraphics(Action showMenu)
    {
        if (GraphicsPreferences.TryApplyManualQuality() || GraphicsAutoQuality.TryRestore())
        {
            GraphicsPreferences.ApplyOptions();
            showMenu();
            return;
        }

        // A fresh calibration requests up to 60 FPS or more, so defer it while power saving is on.
        if (GraphicsPreferences.PowerSavingEnabled)
        {
            GraphicsAutoQuality.Apply(GraphicsAutoQuality.Tier.Low);
            GraphicsPreferences.ApplyOptions();
            showMenu();
            return;
        }

        var ceiling = GraphicsAutoQuality.DetectHardware();
        if (ceiling == GraphicsAutoQuality.Tier.Low || loading == null)
        {
            GraphicsAutoQuality.Save(GraphicsAutoQuality.Tier.Low);
            Debug.Log("Graphics auto: using Low without a scene probe");
            GraphicsPreferences.ApplyOptions();
            showMenu();
            return;
        }

        HideAllScreens();
        loading.Show("Optimizing graphics");
        loading.SetProgress(0.35f, "Optimizing graphics");
        previousTargetFrameRate = Application.targetFrameRate;
        Application.targetFrameRate = GraphicsAutoQuality.ProbeFrameRate();
        previewStage.SetQualityProbe(true);
        IsCalibratingGraphics = true;
        graphicsCalibration = StartCoroutine(CalibrateGraphics(ceiling, showMenu));
    }

    IEnumerator CalibrateGraphics(GraphicsAutoQuality.Tier ceiling, Action showMenu)
    {
        yield return GraphicsAutoQuality.Measure(ceiling, (tier, save) =>
        {
            if (save)
                GraphicsAutoQuality.Save(tier);
            else
                GraphicsAutoQuality.Apply(tier);
            Debug.Log($"Graphics auto: selected {tier} (hardware {ceiling}, saved {save})");
        });

        FinishGraphicsCalibration();
        GraphicsPreferences.ApplyOptions();
        showMenu();
    }

    void FinishGraphicsCalibration()
    {
        Application.targetFrameRate = previousTargetFrameRate;
        previewStage.SetQualityProbe(false);
        loading.Hide();
        IsCalibratingGraphics = false;
        graphicsCalibration = null;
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
        lineupStage?.SetActive(false);
        podiumStage?.SetActive(false);
        lobby?.SetVisible(false);
        heroSelect?.SetVisible(false);
        mapSelect?.SetVisible(false);
        hud?.SetVisible(false);
        result?.SetVisible(false);
        settings?.SetVisible(false);
        leaderboard?.SetVisible(false);
    }

    void RefreshLobbyHero()
    {
        if (lobby == null) return;
        UiModels.HeroOption hero = heroOptions != null && selectedHeroIndex < heroOptions.Length ? heroOptions[selectedHeroIndex] : null;
        lobby.SetSelection(hero, null);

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
        UiModels.MapOption map = mapOptions != null && selectedMapIndex < mapOptions.Length ? mapOptions[selectedMapIndex] : null;
        lobby?.SetSelection(null, map);
        inBattle = false;
        resultShown = false;
        Time.timeScale = 1f;
        HideAllScreens();
        lobby?.SetVisible(true);
        previewStage?.SetActive(true);
        SetMenuMusic(true);
    }

    void ShowHeroes()
    {
        HideAllScreens();
        lineupStage?.SetActive(true);
        lineupStage?.SelectHero(selectedHeroIndex, false);
        heroSelect?.Open(selectedHeroIndex);
        SetMenuMusic(true);
    }

    void ShowMaps()
    {
        HideAllScreens();
        mapSelect?.Open(selectedMapIndex);
        SetMenuMusic(true);
    }

    void StartMatch()
    {
        if (mapManager == null || MapManager.Loading || IsCalibratingGraphics) return;
        if (inBattle && !resultShown && survivalScreen != SurvivalScreen.Elimination) return;

        ApplySelectionToConfigs();
        HideAllScreens();
        ResetBattleState();
        matchCoins = 0;
        hud?.SetCoins(0);
        SetMenuMusic(false);
        inBattle = true;
        Time.timeScale = 1f;
        mapManager.NewMatch(mapManager.seed);
    }

    void ChangeGraphicsQuality(string name)
    {
        if (IsCalibratingGraphics) return;
        if (GraphicsPreferences.SetQuality(name) && string.IsNullOrEmpty(name))
            InitializeGraphics(ShowGraphicsSettings);
        else
        {
            GraphicsPreferences.ApplyOptions();
            settings?.RefreshGraphics();
        }
    }

    void ChangePowerSaving(bool enabled)
    {
        if (IsCalibratingGraphics) return;
        GraphicsPreferences.SetPowerSaving(enabled);
        if (!enabled && string.IsNullOrEmpty(GraphicsPreferences.ManualQuality))
            InitializeGraphics(ShowGraphicsSettings);
        else
            settings?.RefreshGraphics();
    }

    void ResetGraphics()
    {
        if (IsCalibratingGraphics) return;
        GraphicsPreferences.Reset();
        InitializeGraphics(ShowGraphicsSettings);
    }

    void ShowGraphicsSettings()
    {
        ShowSettings();
        settings?.ShowGraphicsTab();
    }

    void ShowSettings()
    {
        HideAllScreens();
        settings?.Open();
        SetMenuMusic(true);
    }

    void ShowLeaderboard()
    {
        HideAllScreens();
        podiumStage?.SetActive(true);
        leaderboard?.SetVisible(true);
        SetMenuMusic(true);
    }

    void ApplyTouchSetting()
    {
        bool touch = Application.isMobilePlatform;
        PlayerInput.UseTouch = touch;
        hud?.SetTouchControlsVisible(touch);
        if (touch)
        {
            hud?.ApplySafeArea(Screen.safeArea);
            hud?.ApplyTouchLayout(GameSettings.MoveStickOffset, GameSettings.AttackStickOffset,
                GameSettings.SuperButtonOffset, GameSettings.StickScale);
        }
    }

    PlayerShooting GetHumanShooting()
    {
        if (CanControlHuman() && spawner != null && spawner.Human != null &&
            spawner.Human.TryGetComponent(out PlayerShooting shooting))
            return shooting;
        return null;
    }

    bool CanControlHuman()
    {
        return inBattle && !MapManager.Loading && !resultShown && survivalScreen == SurvivalScreen.Playing;
    }

    void SetMenuMusic(bool active)
    {
        SetMusic(active ? menuMusic : null);
    }

    void SetMusic(AudioClip clip)
    {
        if (musicAudio == null) return;
        if (clip != null && !GameSettings.MusicEnabled) clip = null;
        if (musicAudio.clip != clip)
        {
            musicAudio.Stop();
            musicAudio.clip = clip;
        }

        if (clip == null) return;
        musicAudio.volume = GameSettings.MusicVolume;
        if (!musicAudio.isPlaying) musicAudio.Play();
    }

    void ReturnToLobby()
    {
        if (!inBattle || MapManager.Loading) return;
        if (mapManager != null) mapManager.ClearMatch();
        ResetBattleState();
        ShowLobby();
    }

    void ResetBattleState()
    {
        resultShown = false;
        survivalScreen = SurvivalScreen.Playing;
        lastZoneCueStage = 0;
        if (zoneAudio != null) zoneAudio.Stop();
        presentedSpectateTarget = null;
        PlayerInput.Move = Vector2.zero;
        hud?.ClearKillFeed();
        hud?.ResetMatchStatus();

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
        if (settings != null && settings.IsWaitingForKey)
            settings.TryPollKeyRebind();

        if (!inBattle || MapManager.Loading) return;
        if (mapManager?.Stats == null)
        {
            ResetBattleState();
            ShowLobby();
            return;
        }
        if (hud == null) return;

        if (match == null) match = FindAnyObjectByType<MatchController>();
        if (spawner == null) spawner = FindAnyObjectByType<PlayerSpawner>();

        GameModeConfig cfg = mapManager != null ? mapManager.config : null;
        if (cfg != null && cfg.modeType == GameModeType.TeamMatch && match != null && match.enabled)
            UpdateTeamMatch();
        else if (mapManager.FreeForAll != null)
            UpdateFreeForAll(mapManager.FreeForAll);
    }

    void UpdateTeamMatch()
    {
        if (match.Current == MatchController.State.Finished)
        {
            hud.SetVisible(false);
            if (!resultShown)
            {
                resultShown = true;
                result?.ShowTeamResult(mapManager.Result);
            }
            return;
        }

        int humanTeam = GetHumanTeam();
        int myTeam = humanTeam >= 0 ? humanTeam : 0;
        int enemyTeam = myTeam == 0 ? 1 : 0;

        hud.SetVisible(true);
        hud.SetTeamScore(match.Kills(myTeam), match.Kills(enemyTeam), match.KillGoal, match.TimeLeft,
            match.Current == MatchController.State.Overtime);

        if (match.Current == MatchController.State.Countdown)
            hud.SetBanner(match.CountdownNumber.ToString());
        else if (match.FightBannerActive)
            hud.SetBanner("FIGHT!");
        else
            hud.SetBanner("");

        UpdateHumanStatus();
    }

    void UpdateFreeForAll(FreeForAllController survival)
    {
        MatchResult outcome = survival.Result;
        if (outcome != null)
        {
            hud.SetVisible(false);
            if (resultShown) return;

            resultShown = true;
            UpdateSpectateCamera(null);
            SetMusic(null);
            if (zoneAudio != null) zoneAudio.Stop();
            result?.ShowSurvivalResult(outcome, survival.HumanElimination);
            return;
        }

        MatchParticipantStats elimination = survival.HumanElimination;
        if (elimination != null && survivalScreen == SurvivalScreen.Playing)
        {
            if (result != null) ShowPersonalResult(survival);
            else survivalScreen = SurvivalScreen.Spectating;
        }

        if (survivalScreen != SurvivalScreen.Elimination)
        {
            hud.SetVisible(true);
            PlayerIdentity target = survivalScreen == SurvivalScreen.Spectating ? survival.SpectateTarget : null;
            UpdateSpectateCamera(target);
            hud.SetSpectating(target != null, target != null ? FormatFighterName(target) : null,
                elimination?.Place, survival.ParticipantCount);
        }

        ZoneController zone = survival.Zone;
        bool zoneActive = zone != null && zone.IsActive;
        Transform human = spawner != null ? spawner.Human : null;
        bool outsideZone = zoneActive && elimination == null && human != null && !zone.IsInside(human.position);
        hud.SetSurvivalStatus(survival.AliveCount, survival.ParticipantCount,
            zoneActive ? zone.CurrentPhase : (ZoneController.Phase?)null,
            zoneActive ? zone.SecondsUntilShrink : 0f, outsideZone);
        if (zoneActive && zone.Stage > lastZoneCueStage)
        {
            lastZoneCueStage = zone.Stage;
            if (zoneAudio != null && zoneAudio.clip != null) zoneAudio.Play();
        }

        double? duelStarted = survival.FinalDuelStartedAt;
        bool showDuel = duelStarted.HasValue && Time.timeAsDouble - duelStarted.Value < FinalDuelBannerSeconds;
        hud.SetBanner(showDuel ? "FINAL DUEL" : "");
        if (duelStarted.HasValue) SetMusic(finalDuelMusic);
        if (elimination == null) UpdateHumanStatus();
    }

    void ShowPersonalResult(FreeForAllController survival)
    {
        survivalScreen = SurvivalScreen.Elimination;
        PlayerInput.Move = Vector2.zero;
        hud.SetVisible(false);
        UpdateSpectateCamera(null);
        result.ShowElimination(survival.HumanElimination, survival.ParticipantCount, mapManager.Stats.MapName);
    }

    void OpenPersonalResult()
    {
        FreeForAllController survival = mapManager?.FreeForAll;
        if (survivalScreen == SurvivalScreen.Spectating && survival?.HumanElimination != null
            && survival.Result == null && result != null)
            ShowPersonalResult(survival);
    }

    void StartWatching()
    {
        FreeForAllController survival = mapManager?.FreeForAll;
        if (survivalScreen != SurvivalScreen.Elimination || survival?.SpectateTarget == null
            || survival.Result != null) return;

        survivalScreen = SurvivalScreen.Spectating;
        result.SetVisible(false);
        UpdateSpectateCamera(survival.SpectateTarget);
    }

    void CycleSpectator(bool forward)
    {
        FreeForAllController survival = mapManager?.FreeForAll;
        if (survivalScreen != SurvivalScreen.Spectating || survival == null || survival.Result != null) return;

        survival.CycleSpectateTarget(forward);
        UpdateSpectateCamera(survival.SpectateTarget);
    }

    void UpdateSpectateCamera(PlayerIdentity target)
    {
        if (ReferenceEquals(presentedSpectateTarget, target)) return;
        presentedSpectateTarget = target;

        var cameraFollow = Camera.main != null
            ? Camera.main.GetComponent<CameraFollow>()
            : FindAnyObjectByType<CameraFollow>();
        if (cameraFollow == null) return;

        if (target != null) cameraFollow.SetSpectateTarget(target.transform);
        else cameraFollow.ClearSpectate();
    }

    void OnFighterKilled(PlayerIdentity victim, PlayerIdentity killer)
    {
        if (!inBattle || hud == null || victim == null || victim.IsSummoned) return;

        string killerText = FormatFighterName(killer);
        string victimText = FormatFighterName(victim);
        Color killerColor = ResolveFeedColor(killer);
        Color victimColor = ResolveFeedColor(victim);
        hud.AddKill(killerText, killerColor, victimText, victimColor);
    }

    static string FormatFighterName(PlayerIdentity id)
    {
        if (ReferenceEquals(id, null)) return "GAS ZONE";
        string hero = id.hero != null ? id.hero.heroName.ToUpperInvariant() : "FIGHTER";
        return id.isBot ? hero : "YOU (" + hero + ")";
    }

    Color ResolveFeedColor(PlayerIdentity id)
    {
        if (ReferenceEquals(id, null)) return new Color(0.65f, 0.72f, 0.78f);
        if (!id.isBot) return new Color(0.35f, 0.90f, 0.50f);

        if (spawner != null && spawner.Human != null &&
            spawner.Human.TryGetComponent(out PlayerIdentity humanId) &&
            humanId.teamId == id.teamId)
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
        GetHumanShooting()?.TriggerSuperFromUi();
    }

    int GetHumanTeam()
    {
        if (spawner != null && spawner.Human != null && spawner.Human.TryGetComponent(out PlayerIdentity id))
            return id.teamId;
        return -1;
    }
}
