using System;
using UnityEngine;
using UnityEngine.UIElements;

public class BattleHudView
{
    const int MaxKillFeedItems = 4;
    const long KillFeedDurationMs = 4000;
    const int ZoneWarningSeconds = 5;

    sealed class VirtualStick
    {
        const float MaxRadius = 56f;
        const float DeadZone = 0.16f;
        const float QuickTapTime = 0.18f;

        readonly VisualElement area;
        readonly VisualElement knob;
        readonly Action<Vector2> onMove;
        readonly Action<Vector2, bool, bool> onRelease;

        int activePointer = -1;
        float downTime;
        Vector2 currentVector;

        public VirtualStick(VisualElement area, VisualElement knob,
            Action<Vector2> onMove, Action<Vector2, bool, bool> onRelease)
        {
            this.area = area;
            this.knob = knob;
            this.onMove = onMove;
            this.onRelease = onRelease;

            area.RegisterCallback<PointerDownEvent>(OnDown);
            area.RegisterCallback<PointerMoveEvent>(OnMove);
            area.RegisterCallback<PointerUpEvent>(OnUp);
            area.RegisterCallback<PointerCancelEvent>(OnCancel);
        }

        void OnDown(PointerDownEvent evt)
        {
            if (activePointer != -1) return;
            activePointer = evt.pointerId;
            downTime = Time.unscaledTime;
            area.CapturePointer(activePointer);
            UpdateFromLocal(evt.localPosition);
            evt.StopPropagation();
        }

        void OnMove(PointerMoveEvent evt)
        {
            if (evt.pointerId != activePointer) return;
            UpdateFromLocal(evt.localPosition);
            evt.StopPropagation();
        }

        void OnUp(PointerUpEvent evt)
        {
            if (evt.pointerId != activePointer) return;
            Finish(false);
            evt.StopPropagation();
        }

        void OnCancel(PointerCancelEvent evt)
        {
            if (evt.pointerId != activePointer) return;
            Finish(true);
        }

        void UpdateFromLocal(Vector2 localPos)
        {
            Vector2 center = area.layout.size * 0.5f;
            Vector2 delta = localPos - center;
            float dist = delta.magnitude;
            Vector2 clamped = dist > MaxRadius ? delta / dist * MaxRadius : delta;

            if (knob != null)
                knob.style.translate = new Translate(clamped.x, clamped.y);

            Vector2 norm = clamped / MaxRadius;
            currentVector = new Vector2(norm.x, -norm.y);
            onMove?.Invoke(currentVector);
        }

        void Finish(bool forceCancel)
        {
            if (activePointer != -1 && area.HasPointerCapture(activePointer))
                area.ReleasePointer(activePointer);
            activePointer = -1;

            if (knob != null)
                knob.style.translate = new Translate(0f, 0f);

            float held = Time.unscaledTime - downTime;
            float mag = currentVector.magnitude;
            bool quickTap = !forceCancel && held < QuickTapTime && mag < 0.28f;
            bool cancelled = forceCancel || (!quickTap && mag < DeadZone);

            Vector2 released = currentVector;
            currentVector = Vector2.zero;
            onRelease?.Invoke(released, quickTap, cancelled);
        }

        public void Reset()
        {
            Finish(true);
        }
    }

    readonly VisualElement root;
    readonly VisualElement teamScoreboard;
    readonly VisualElement survivalStatus;
    readonly VisualElement survivalZone;
    readonly Label survivalAlive;
    readonly Label zonePhaseLabel;
    readonly Label zoneTimer;
    readonly Label zoneOutside;
    readonly Label scoreBlue;
    readonly Label scoreRed;
    readonly Label timerLabel;
    readonly Label goalLabel;
    readonly Label bannerLabel;
    readonly VisualElement killFeed;
    readonly VisualElement spectateBar;
    readonly Label spectateName;
    readonly Label spectatePlace;
    readonly VisualElement touchControls;
    readonly VisualElement moveArea;
    readonly VisualElement atkArea;
    readonly VisualElement heroPill;
    readonly VisualElement heroDot;
    readonly Label heroName;
    readonly Label heroHp;
    readonly Label coinCount;
    readonly Label coinBonus;
    readonly Button superBtn;
    readonly Label superTimer;
    readonly VisualElement superFill;

    readonly VirtualStick moveStick;
    readonly VirtualStick attackStick;
    readonly VirtualStick superStick;

    bool touchEnabled;

    public event Action SuperClicked;
    public event Action EndMatchClicked;
    public event Action LeaveSpectateClicked;
    public event Action<bool> CycleSpectateClicked;
    public event Action SpectateResultClicked;
    public event Action<Vector2> MoveStickChanged;
    public event Action<Vector2> AttackStickAiming;
    public event Action<Vector2, bool, bool> AttackStickReleased;
    public event Action<Vector2> SuperStickAiming;
    public event Action<Vector2, bool, bool> SuperStickReleased;

    public BattleHudView(VisualElement container)
    {
        root = container.Q<VisualElement>("root");
        teamScoreboard = container.Q<VisualElement>("team-scoreboard");
        survivalStatus = container.Q<VisualElement>("survival-status");
        survivalZone = container.Q<VisualElement>("survival-zone");
        survivalAlive = container.Q<Label>("survival-alive");
        zonePhaseLabel = container.Q<Label>("zone-phase");
        zoneTimer = container.Q<Label>("zone-timer");
        zoneOutside = container.Q<Label>("zone-outside");
        scoreBlue = container.Q<Label>("score-blue");
        scoreRed = container.Q<Label>("score-red");
        timerLabel = container.Q<Label>("timer");
        goalLabel = container.Q<Label>("goal");
        bannerLabel = container.Q<Label>("banner");
        killFeed = container.Q<VisualElement>("kill-feed");
        spectateBar = container.Q<VisualElement>("spectate-bar");
        spectateName = container.Q<Label>("spectate-name");
        spectatePlace = container.Q<Label>("spectate-place");
        touchControls = container.Q<VisualElement>("touch-controls");
        heroPill = container.Q<VisualElement>("hero-pill");
        heroDot = container.Q<VisualElement>("hero-dot");
        heroName = container.Q<Label>("hero-name");
        heroHp = container.Q<Label>("hero-hp");
        coinCount = container.Q<Label>("coin-count");
        coinBonus = container.Q<Label>("coin-bonus");
        superBtn = container.Q<Button>("super-btn");
        superTimer = container.Q<Label>("super-timer");
        superFill = container.Q<VisualElement>("super-fill");

        var bottomBar = container.Q<VisualElement>(className: "hud__bottom");
        if (bottomBar != null) bottomBar.pickingMode = PickingMode.Ignore;
        if (touchControls != null) touchControls.pickingMode = PickingMode.Ignore;

        superBtn.clicked += () =>
        {
            if (!touchEnabled) SuperClicked?.Invoke();
        };
        container.Q<Button>("finish-btn").clicked += () => EndMatchClicked?.Invoke();
        container.Q<Button>("spectate-leave-btn").clicked += () => LeaveSpectateClicked?.Invoke();
        container.Q<Button>("spectate-previous-btn").clicked += () => CycleSpectateClicked?.Invoke(false);
        container.Q<Button>("spectate-next-btn").clicked += () => CycleSpectateClicked?.Invoke(true);
        container.Q<Button>("spectate-result-btn").clicked += () => SpectateResultClicked?.Invoke();

        moveArea = container.Q<VisualElement>("move-stick");
        VisualElement moveKnob = container.Q<VisualElement>("move-knob");
        if (moveArea != null)
        {
            moveStick = new VirtualStick(moveArea, moveKnob,
                v => MoveStickChanged?.Invoke(v),
                (_, __, ___) => MoveStickChanged?.Invoke(Vector2.zero));
        }

        atkArea = container.Q<VisualElement>("attack-stick");
        VisualElement atkKnob = container.Q<VisualElement>("attack-knob");
        if (atkArea != null)
        {
            attackStick = new VirtualStick(atkArea, atkKnob,
                v => AttackStickAiming?.Invoke(v),
                (v, tap, cancel) => AttackStickReleased?.Invoke(v, tap, cancel));
        }

        superStick = new VirtualStick(superBtn, null,
            v => { if (touchEnabled) SuperStickAiming?.Invoke(v); },
            (v, tap, cancel) => { if (touchEnabled) SuperStickReleased?.Invoke(v, tap, cancel); });

        SetTouchControlsVisible(false);
        SetSpectating(false, null);
        SetCoins(0);
        SetVisible(false);
    }

    public void SetCoins(int count)
    {
        if (coinCount != null)
            coinCount.text = Mathf.Max(0, count).ToString();
    }

    public void ShowCoinBonus(int healAmount)
    {
        if (coinBonus == null) return;
        coinBonus.text = "+" + healAmount + " HP";
        coinBonus.schedule.Execute(() => coinBonus.text = "").ExecuteLater(1400);
    }

    public void SetVisible(bool visible)
    {
        root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        if (!visible)
        {
            moveStick?.Reset();
            attackStick?.Reset();
            superStick?.Reset();
        }
    }

    public void SetTouchControlsVisible(bool visible)
    {
        touchEnabled = visible;
        if (touchControls != null)
            touchControls.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

        if (visible) root.AddToClassList("hud--touch");
        else root.RemoveFromClassList("hud--touch");
    }

    public void ApplyTouchLayout(Vector2 moveOffset, Vector2 atkOffset, Vector2 superOffset, float scale)
    {
        float s = Mathf.Clamp(scale, 0.7f, 1.4f);
        if (moveArea != null)
        {
            moveArea.style.translate = new Translate(moveOffset.x, moveOffset.y);
            moveArea.style.scale = new Scale(new Vector3(s, s, 1f));
        }
        if (atkArea != null)
        {
            atkArea.style.translate = new Translate(atkOffset.x, atkOffset.y);
            atkArea.style.scale = new Scale(new Vector3(s, s, 1f));
        }
        if (superBtn != null)
        {
            if (touchEnabled)
            {
                superBtn.style.translate = new Translate(superOffset.x, superOffset.y);
                superBtn.style.scale = new Scale(new Vector3(s, s, 1f));
            }
            else
            {
                superBtn.style.translate = new Translate(0f, 0f);
                superBtn.style.scale = new Scale(Vector3.one);
            }
        }
    }

    public void ApplySafeArea(Rect safeArea)
    {
        if (Screen.width <= 0 || Screen.height <= 0) return;
        float left = safeArea.xMin / Screen.width * 100f;
        float right = (Screen.width - safeArea.xMax) / Screen.width * 100f;
        root.style.paddingLeft = Mathf.Max(48f, left * 12f);
        root.style.paddingRight = Mathf.Max(48f, right * 12f);
    }

    public void SetSpectating(bool active, string targetName, int? place = null, int participants = 0)
    {
        spectateBar.style.display = active ? DisplayStyle.Flex : DisplayStyle.None;
        heroPill.style.display = active ? DisplayStyle.None : DisplayStyle.Flex;
        superBtn.style.display = active ? DisplayStyle.None : DisplayStyle.Flex;
        if (touchControls != null)
            touchControls.style.display = !active && touchEnabled ? DisplayStyle.Flex : DisplayStyle.None;
        spectateName.text = active ? targetName : "";
        spectatePlace.text = active && place.HasValue ? $"PLACE {place.Value}/{participants}" : "";
        spectatePlace.style.display = active && place.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
    }

    public void AddKill(string killerText, Color killerColor, string victimText, Color victimColor)
    {
        if (killFeed == null) return;

        var row = new VisualElement();
        row.AddToClassList("kill-feed__item");
        row.pickingMode = PickingMode.Ignore;

        var killerLabel = new Label(killerText);
        killerLabel.AddToClassList("kill-feed__name");
        killerLabel.style.color = killerColor;

        var arrow = new Label("\u2192");
        arrow.AddToClassList("kill-feed__arrow");

        var victimLabel = new Label(victimText);
        victimLabel.AddToClassList("kill-feed__name");
        victimLabel.style.color = victimColor;

        row.Add(killerLabel);
        row.Add(arrow);
        row.Add(victimLabel);

        killFeed.Insert(0, row);
        while (killFeed.childCount > MaxKillFeedItems)
            killFeed.RemoveAt(killFeed.childCount - 1);

        root.schedule.Execute(() =>
        {
            if (row.parent == killFeed)
                killFeed.Remove(row);
        }).StartingIn(KillFeedDurationMs);
    }

    public void ClearKillFeed()
    {
        killFeed?.Clear();
    }

    public void SetHero(UiModels.HeroOption hero, int currentHp)
    {
        if (hero == null) return;
        if (hero.portrait != null)
        {
            UiModels.SetContainBackground(heroDot, new StyleBackground(hero.portrait));
            heroDot.style.backgroundColor = Color.clear;
            heroDot.style.borderTopWidth = 0;
            heroDot.style.borderRightWidth = 0;
            heroDot.style.borderBottomWidth = 0;
            heroDot.style.borderLeftWidth = 0;
            heroDot.style.width = 44;
            heroDot.style.height = 44;
        }
        else
        {
            heroDot.style.backgroundImage = StyleKeyword.None;
            heroDot.style.backgroundColor = hero.color;
        }
        heroName.text = hero.name;
        heroHp.text = Mathf.Max(0, currentHp) + " / " + hero.health + " HP";
    }

    public void SetTeamScore(int blue, int red, int goal, float secondsLeft, bool overtime)
    {
        teamScoreboard.style.display = DisplayStyle.Flex;
        survivalStatus.style.display = DisplayStyle.None;

        scoreBlue.text = blue.ToString();
        scoreRed.text = red.ToString();
        goalLabel.text = overtime ? "OVERTIME" : "FIRST TO " + goal;

        int total = Mathf.Max(0, Mathf.CeilToInt(secondsLeft));
        int min = total / 60;
        int sec = total % 60;
        timerLabel.text = min.ToString("00") + ":" + sec.ToString("00");
    }

    public void SetSurvivalStatus(int alive, int participants, ZoneController.Phase? phase,
        float secondsUntilShrink, bool outsideZone)
    {
        teamScoreboard.style.display = DisplayStyle.None;
        survivalStatus.style.display = DisplayStyle.Flex;
        survivalAlive.text = $"ALIVE {alive}/{participants}";
        survivalZone.style.display = phase.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
        zoneOutside.style.display = phase.HasValue && outsideZone ? DisplayStyle.Flex : DisplayStyle.None;

        int seconds = Mathf.Max(0, Mathf.CeilToInt(secondsUntilShrink));
        bool waiting = phase == ZoneController.Phase.Waiting;
        bool urgent = waiting && seconds <= ZoneWarningSeconds;
        zonePhaseLabel.text = phase switch
        {
            ZoneController.Phase.Waiting => urgent ? "SHRINKING SOON" : "ZONE WAITING",
            ZoneController.Phase.Shrinking => "ZONE SHRINKING",
            ZoneController.Phase.Final => "FINAL ZONE",
            _ => ""
        };
        zoneTimer.text = waiting ? $"SHRINK IN {seconds}s" : "";
        zoneTimer.style.display = waiting ? DisplayStyle.Flex : DisplayStyle.None;
        survivalZone.EnableInClassList("survival-status__urgent", urgent || phase == ZoneController.Phase.Shrinking);
    }

    public void ResetMatchStatus()
    {
        teamScoreboard.style.display = DisplayStyle.None;
        survivalStatus.style.display = DisplayStyle.None;
        SetSpectating(false, null);
        SetBanner("");
    }

    public void SetBanner(string text)
    {
        bannerLabel.text = text ?? "";
        bannerLabel.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
    }

    public void SetSuperProgress(float progress, float secondsLeft)
    {
        float clamped = Mathf.Clamp01(progress);
        bool ready = clamped >= 1f;
        superFill.style.width = new Length(clamped * 100f, LengthUnit.Percent);
        superTimer.text = ready ? "READY" : Mathf.CeilToInt(Mathf.Max(0f, secondsLeft)) + "s";

        if (ready) superBtn.AddToClassList("super-btn--ready");
        else superBtn.RemoveFromClassList("super-btn--ready");
    }
}
