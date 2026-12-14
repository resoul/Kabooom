using System;
using UnityEngine;
using UnityEngine.UIElements;

public class BattleHudView
{
    readonly VisualElement root;
    readonly Label scoreBlue;
    readonly Label scoreRed;
    readonly Label timerLabel;
    readonly Label goalLabel;
    readonly Label bannerLabel;
    readonly VisualElement heroDot;
    readonly Label heroName;
    readonly Label heroHp;
    readonly Button superBtn;
    readonly Label superTimer;
    readonly VisualElement superFill;

    public event Action SuperClicked;
    public event Action EndMatchClicked;

    public BattleHudView(VisualElement container)
    {
        root = container.Q<VisualElement>("root");
        scoreBlue = container.Q<Label>("score-blue");
        scoreRed = container.Q<Label>("score-red");
        timerLabel = container.Q<Label>("timer");
        goalLabel = container.Q<Label>("goal");
        bannerLabel = container.Q<Label>("banner");
        heroDot = container.Q<VisualElement>("hero-dot");
        heroName = container.Q<Label>("hero-name");
        heroHp = container.Q<Label>("hero-hp");
        superBtn = container.Q<Button>("super-btn");
        superTimer = container.Q<Label>("super-timer");
        superFill = container.Q<VisualElement>("super-fill");

        superBtn.clicked += () => SuperClicked?.Invoke();
        container.Q<Button>("finish-btn").clicked += () => EndMatchClicked?.Invoke();
        SetVisible(false);
    }

    public void SetVisible(bool visible)
    {
        root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }

    public void SetHero(UIDevCatalog.HeroOption hero, int currentHp)
    {
        if (hero == null) return;
        heroDot.style.backgroundColor = hero.color;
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
