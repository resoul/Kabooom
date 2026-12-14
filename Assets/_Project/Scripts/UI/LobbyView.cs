using System;
using UnityEngine;
using UnityEngine.UIElements;

public class LobbyView
{
    readonly VisualElement root;
    readonly Button heroesBtn;
    readonly VisualElement heroAvatar;
    readonly VisualElement heroCapsule;
    readonly Label heroRole;
    readonly Label heroName;
    readonly Label heroDesc;
    readonly Label modeBadge;
    readonly Label mapName;
    readonly Label mapMeta;

    public event Action OpenHeroesClicked;
    public event Action OpenMapsClicked;
    public event Action OpenSettingsClicked;
    public event Action PlayClicked;

    public LobbyView(VisualElement container)
    {
        root = container.Q<VisualElement>("root");
        heroesBtn = container.Q<Button>("heroes-btn");
        heroAvatar = container.Q<VisualElement>("hero-avatar");
        heroCapsule = container.Q<VisualElement>("hero-capsule");
        heroRole = container.Q<Label>("hero-role");
        heroName = container.Q<Label>("hero-name");
        heroDesc = container.Q<Label>("hero-desc");
        modeBadge = container.Q<Label>("mode-badge");
        mapName = container.Q<Label>("map-name");
        mapMeta = container.Q<Label>("map-meta");

        heroesBtn.clicked += () => OpenHeroesClicked?.Invoke();
        container.Q<Button>("settings-btn").clicked += () => OpenSettingsClicked?.Invoke();
        container.Q<Button>("change-hero-btn").clicked += () => OpenHeroesClicked?.Invoke();
        container.Q<Button>("map-btn").clicked += () => OpenMapsClicked?.Invoke();
        container.Q<Button>("play-btn").clicked += () => PlayClicked?.Invoke();
    }

    public void SetVisible(bool visible)
    {
        root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }

    public void SetHeroCount(int count)
    {
        if (heroesBtn != null)
            heroesBtn.text = "HEROES (" + count + ")";
    }

    public void SetPreviewTexture(RenderTexture rt)
    {
        if (heroAvatar == null) return;
        if (rt != null)
        {
            UiModels.SetContainBackground(heroAvatar, new StyleBackground(Background.FromRenderTexture(rt)));
            heroCapsule.style.display = DisplayStyle.None;
        }
        else
        {
            heroAvatar.style.backgroundImage = StyleKeyword.None;
            heroCapsule.style.display = DisplayStyle.Flex;
        }
    }

    public void SetSelection(UiModels.HeroOption hero, UiModels.MapOption map)
    {
        if (hero != null)
        {
            heroRole.text = hero.combatType + " \u2022 " + hero.role;
            heroName.text = hero.name;
            heroDesc.text = hero.description;
            heroCapsule.style.backgroundColor = hero.color;
            Color border = hero.color;
            border.a = 0.5f;
            heroAvatar.style.borderTopColor = border;
            heroAvatar.style.borderRightColor = border;
            heroAvatar.style.borderBottomColor = border;
            heroAvatar.style.borderLeftColor = border;
        }

        if (map != null)
        {
            modeBadge.text = map.modeTag;
            mapName.text = map.name;
            mapMeta.text = map.modeLabel + " \u2022 " + map.players + " Players";
        }
    }
}
