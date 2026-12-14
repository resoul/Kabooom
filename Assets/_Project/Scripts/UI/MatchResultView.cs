using System;
using UnityEngine.UIElements;

public class MatchResultView
{
    readonly VisualElement root;
    readonly Label title;
    readonly Label reason;
    readonly Label scoreBlue;
    readonly Label scoreRed;
    readonly Label mapInfo;
    readonly Label heroInfo;

    public event Action LobbyClicked;
    public event Action ReplayClicked;

    public MatchResultView(VisualElement container)
    {
        root = container.Q<VisualElement>("root");
        title = container.Q<Label>("title");
        reason = container.Q<Label>("reason");
        scoreBlue = container.Q<Label>("score-blue");
        scoreRed = container.Q<Label>("score-red");
        mapInfo = container.Q<Label>("map-info");
        heroInfo = container.Q<Label>("hero-info");

        container.Q<Button>("lobby-btn").clicked += () => LobbyClicked?.Invoke();
        container.Q<Button>("replay-btn").clicked += () => ReplayClicked?.Invoke();
        SetVisible(false);
    }

    public void SetVisible(bool visible)
    {
        root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }

    public void ShowResult(string outcome, string reasonText, int blue, int red,
        UIDevCatalog.MapOption map, UIDevCatalog.HeroOption hero)
    {
        title.text = outcome;
        title.RemoveFromClassList("result__title--victory");
        title.RemoveFromClassList("result__title--defeat");
        title.RemoveFromClassList("result__title--draw");

        if (outcome == "VICTORY") title.AddToClassList("result__title--victory");
        else if (outcome == "DEFEAT") title.AddToClassList("result__title--defeat");
        else title.AddToClassList("result__title--draw");

        reason.text = reasonText;
        scoreBlue.text = blue.ToString();
        scoreRed.text = red.ToString();

        if (map != null) mapInfo.text = map.modeTag + " \u2022 " + map.name;
        if (hero != null) heroInfo.text = hero.name + " \u2022 " + hero.combatType;

        SetVisible(true);
    }
}
