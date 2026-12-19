using System;
using UnityEngine;
using UnityEngine.UIElements;

public class LobbyView
{
    readonly VisualElement root;
    readonly VisualElement stageBg;
    readonly Button heroesBtn;
    readonly Label heroRole;
    readonly Label heroName;
    readonly Label heroDesc;
    readonly Label modeBadge;
    readonly Label mapName;
    readonly Label mapMeta;

    int dragPointer = -1;
    float lastPointerX;

    public event Action OpenHeroesClicked;
    public event Action OpenMapsClicked;
    public event Action OpenSettingsClicked;
    public event Action OpenRatingClicked;
    public event Action PlayClicked;
    public event Action<float> StageDragged;

    public LobbyView(VisualElement container)
    {
        root = container.Q<VisualElement>("root");
        stageBg = container.Q<VisualElement>("stage-bg");
        heroesBtn = container.Q<Button>("heroes-btn");
        heroRole = container.Q<Label>("hero-role");
        heroName = container.Q<Label>("hero-name");
        heroDesc = container.Q<Label>("hero-desc");
        modeBadge = container.Q<Label>("mode-badge");
        mapName = container.Q<Label>("map-name");
        mapMeta = container.Q<Label>("map-meta");

        heroesBtn.clicked += () => OpenHeroesClicked?.Invoke();
        container.Q<Button>("settings-btn").clicked += () => OpenSettingsClicked?.Invoke();
        Button ratingBtn = container.Q<Button>("rating-btn");
        if (ratingBtn != null) ratingBtn.clicked += () => OpenRatingClicked?.Invoke();
        container.Q<Button>("change-hero-btn").clicked += () => OpenHeroesClicked?.Invoke();
        container.Q<Button>("map-btn").clicked += () => OpenMapsClicked?.Invoke();
        container.Q<Button>("play-btn").clicked += () => PlayClicked?.Invoke();

        VisualElement uiLayer = container.Q<VisualElement>("lobby-ui");
        if (uiLayer != null) uiLayer.pickingMode = PickingMode.Ignore;
        VisualElement center = container.Q<VisualElement>("lobby-center");
        if (center != null) center.pickingMode = PickingMode.Ignore;

        if (stageBg != null)
        {
            stageBg.RegisterCallback<PointerDownEvent>(OnStageDown);
            stageBg.RegisterCallback<PointerMoveEvent>(OnStageMove);
            stageBg.RegisterCallback<PointerUpEvent>(OnStageUp);
            stageBg.RegisterCallback<PointerCancelEvent>(OnStageUp);
        }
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
        if (stageBg == null) return;
        if (rt != null)
        {
            stageBg.style.backgroundImage = new StyleBackground(Background.FromRenderTexture(rt));
            stageBg.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            stageBg.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
            stageBg.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center);
        }
        else
        {
            stageBg.style.backgroundImage = StyleKeyword.None;
        }
    }

    public void SetSelection(UiModels.HeroOption hero, UiModels.MapOption map)
    {
        if (hero != null)
        {
            heroRole.text = hero.role.ToUpperInvariant();
            heroName.text = hero.name.ToUpperInvariant();
            heroDesc.text = hero.description;
        }

        if (map != null)
        {
            modeBadge.text = map.modeTag;
            mapName.text = map.name;
            string objective = map.teamObjective;
            mapMeta.text = map.modeLabel + " • " + map.players + " Players" +
                (objective != null ? " • " + objective : "");
        }
    }

    void OnStageDown(PointerDownEvent evt)
    {
        if (dragPointer != -1) return;
        dragPointer = evt.pointerId;
        lastPointerX = evt.position.x;
        stageBg.CapturePointer(dragPointer);
    }

    void OnStageMove(PointerMoveEvent evt)
    {
        if (evt.pointerId != dragPointer) return;
        float dx = evt.position.x - lastPointerX;
        lastPointerX = evt.position.x;
        StageDragged?.Invoke(dx);
    }

    void OnStageUp(EventBase evt)
    {
        if (dragPointer == -1) return;
        if (stageBg.HasPointerCapture(dragPointer))
            stageBg.ReleasePointer(dragPointer);
        dragPointer = -1;
    }
}
