using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class MapSelectView
{
    readonly VisualElement root;
    readonly VisualElement grid;
    readonly List<VisualElement> cards = new List<VisualElement>();
    readonly UIDevCatalog.MapOption[] maps;

    public event Action BackClicked;
    public event Action<int> MapSelected;

    public MapSelectView(VisualElement container, UIDevCatalog.MapOption[] mapList)
    {
        maps = mapList;
        root = container.Q<VisualElement>("root");
        grid = container.Q<VisualElement>("grid");

        container.Q<Label>("count-label").text = maps.Length + " MAPS";
        container.Q<Button>("back-btn").clicked += () => BackClicked?.Invoke();

        BuildGrid();
        SetVisible(false);
    }

    public void SetVisible(bool visible)
    {
        root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }

    public void Open(int currentMapIndex)
    {
        for (int i = 0; i < cards.Count; i++)
        {
            if (i == currentMapIndex) cards[i].AddToClassList("map-card--selected");
            else cards[i].RemoveFromClassList("map-card--selected");
        }
        SetVisible(true);
    }

    void BuildGrid()
    {
        grid.Clear();
        cards.Clear();

        for (int i = 0; i < maps.Length; i++)
        {
            int index = i;
            UIDevCatalog.MapOption map = maps[i];

            var card = new Button(() => MapSelected?.Invoke(index));
            card.AddToClassList("map-card");

            var top = new VisualElement();
            top.AddToClassList("map-card__top");

            var mode = new Label(map.modeTag);
            mode.AddToClassList("map-card__mode");

            var players = new Label(map.players + " Players");
            players.AddToClassList("map-card__players");

            top.Add(mode);
            top.Add(players);

            var nameLabel = new Label(map.name);
            nameLabel.AddToClassList("map-card__name");

            var descLabel = new Label(map.description);
            descLabel.AddToClassList("map-card__desc");

            card.Add(top);
            card.Add(nameLabel);
            card.Add(descLabel);
            grid.Add(card);
            cards.Add(card);
        }
    }
}
