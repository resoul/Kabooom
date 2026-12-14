using System;
using UnityEngine;
using UnityEngine.UIElements;

public class BattleHudView
{
    const int MaxKillFeedItems = 4;
    const long KillFeedDurationMs = 4000;

    readonly VisualElement root;
    readonly Label scoreBlue;
    readonly Label scoreRed;
    readonly Label timerLabel;
    readonly Label goalLabel;
    readonly Label bannerLabel;
    readonly VisualElement killFeed;
    readonly VisualElement spectateBar;
    readonly Label spectateName;
    readonly VisualElement heroPill;
    readonly VisualElement heroDot;
    readonly Label heroName;
    readonly Label heroHp;
    readonly Button superBtn;
    readonly Label superTimer;
    readonly VisualElement superFill;

    public event Action SuperClicked;
    public event Action EndMatchClicked;
    public event Action LeaveSpectateClicked;

    public BattleHudView(VisualElement container)
    {
        root = container.Q<VisualElement>("root");
        scoreBlue = container.Q<Label>("score-blue");
        scoreRed = container.Q<Label>("score-red");
        timerLabel = container.Q<Label>("timer");
        goalLabel = container.Q<Label>("goal");
        bannerLabel = container.Q<Label>("banner");
        killFeed = container.Q<VisualElement>("kill-feed");
        spectateBar = container.Q<VisualElement>("spectate-bar");
        spectateName = container.Q<Label>("spectate-name");
        heroPill = container.Q<VisualElement>("hero-pill");
        heroDot = container.Q<VisualElement>("hero-dot");
        heroName = container.Q<Label>("hero-name");
        heroHp = container.Q<Label>("hero-hp");
        superBtn = container.Q<Button>("super-btn");
        superTimer = container.Q<Label>("super-timer");
        superFill = container.Q<VisualElement>("super-fill");

        superBtn.clicked += () => SuperClicked?.Invoke();
        container.Q<Button>("finish-btn").clicked += () => EndMatchClicked?.Invoke();
        container.Q<Button>("spectate-leave-btn").clicked += () => LeaveSpectateClicked?.Invoke();

        SetSpectating(false, null);
        SetVisible(false);
    }

    public void SetVisible(bool visible)
    {
        root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }

    public void SetSpectating(bool active, string targetName)
    {
        spectateBar.style.display = active ? DisplayStyle.Flex : DisplayStyle.None;
        heroPill.style.display = active ? DisplayStyle.None : DisplayStyle.Flex;
        superBtn.style.display = active ? DisplayStyle.None : DisplayStyle.Flex;
        if (active && !string.IsNullOrEmpty(targetName))
            spectateName.text = targetName;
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
            heroDot.style.backgroundImage = new StyleBackground(hero.portrait);
            heroDot.style.unityBackgroundScaleMode = ScaleMode.ScaleToFit;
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

    public void SetScore(int blue, int red, int goal, float secondsLeft)
    {
        scoreBlue.text = blue.ToString();
        scoreRed.text = red.ToString();
        goalLabel.text = "FIRST TO " + goal;

        int total = Mathf.Max(0, Mathf.CeilToInt(secondsLeft));
        int min = total / 60;
        int sec = total % 60;
        timerLabel.text = min.ToString("00") + ":" + sec.ToString("00");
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
