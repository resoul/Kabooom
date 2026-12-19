using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class HeroSelectView
{
    const float MaxHealth = 6000f;
    const float MaxWalkSpeed = 3.5f;
    const float MaxDamage = 1300f;
    const float MaxRange = 16f;

    readonly VisualElement root;
    readonly VisualElement stageBg;
    readonly VisualElement grid;
    readonly Label detailRole;
    readonly Label detailWeapon;
    readonly Label detailName;
    readonly Label detailDesc;
    readonly Label detailActive;
    readonly Label detailPassive;
    readonly Label hpVal;
    readonly Label dmgVal;
    readonly Label rngVal;
    readonly Label spdVal;
    readonly VisualElement hpFill;
    readonly VisualElement dmgFill;
    readonly VisualElement rngFill;
    readonly VisualElement spdFill;
    readonly Button selectBtn;

    readonly List<VisualElement> plates = new List<VisualElement>();

    UiModels.HeroOption[] heroes;
    int selectedIndex;
    int previewIndex;

    public event Action BackClicked;
    public event Action<int> HeroSelected;
    public event Action<int> PreviewChanged;
    public event Action<Vector2> StageClicked;

    public HeroSelectView(VisualElement container, UiModels.HeroOption[] heroList)
    {
        heroes = heroList;
        root = container.Q<VisualElement>("root");
        stageBg = container.Q<VisualElement>("lineup-bg");
        grid = container.Q<VisualElement>("grid");
        detailRole = container.Q<Label>("detail-role");
        detailWeapon = container.Q<Label>("detail-weapon");
        detailName = container.Q<Label>("detail-name");
        detailDesc = container.Q<Label>("detail-desc");
        detailActive = container.Q<Label>("detail-active");
        detailPassive = container.Q<Label>("detail-passive");
        hpVal = container.Q<Label>("stat-hp-val");
        dmgVal = container.Q<Label>("stat-dmg-val");
        rngVal = container.Q<Label>("stat-rng-val");
        spdVal = container.Q<Label>("stat-spd-val");
        hpFill = container.Q<VisualElement>("stat-hp-fill");
        dmgFill = container.Q<VisualElement>("stat-dmg-fill");
        rngFill = container.Q<VisualElement>("stat-rng-fill");
        spdFill = container.Q<VisualElement>("stat-spd-fill");
        selectBtn = container.Q<Button>("select-btn");

        container.Q<Label>("count-label").text = heroes.Length + " HEROES";
        container.Q<Button>("back-btn").clicked += () => BackClicked?.Invoke();
        selectBtn.clicked += () => HeroSelected?.Invoke(previewIndex);

        VisualElement uiLayer = container.Q<VisualElement>("heroes-ui");
        if (uiLayer != null) uiLayer.pickingMode = PickingMode.Ignore;
        VisualElement spacer = container.Q<VisualElement>("heroes-spacer");
        if (spacer != null) spacer.pickingMode = PickingMode.Ignore;

        if (stageBg != null)
        {
            stageBg.RegisterCallback<PointerDownEvent>(evt =>
            {
                Rect r = stageBg.layout;
                if (r.width <= 1f || r.height <= 1f) return;
                float u = Mathf.Clamp01(evt.localPosition.x / r.width);
                float v = Mathf.Clamp01(1f - evt.localPosition.y / r.height);
                StageClicked?.Invoke(new Vector2(u, v));
            });
        }

        BuildNameplates();
        SetVisible(false);
    }

    public void SetStageTexture(RenderTexture rt)
    {
        if (stageBg == null || rt == null) return;
        stageBg.style.backgroundImage = new StyleBackground(Background.FromRenderTexture(rt));
        stageBg.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
        stageBg.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
        stageBg.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center);
    }

    public void SetVisible(bool visible)
    {
        root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }

    public void Open(int currentHeroIndex)
    {
        selectedIndex = Mathf.Clamp(currentHeroIndex, 0, heroes.Length - 1);
        Preview(selectedIndex, false);
        SetVisible(true);
    }

    public void SelectFromStage(int index)
    {
        if (index < 0 || index >= heroes.Length) return;
        Preview(index, true);
    }

    void BuildNameplates()
    {
        grid.Clear();
        plates.Clear();

        for (int i = 0; i < heroes.Length; i++)
        {
            int idx = i;
            UiModels.HeroOption h = heroes[i];

            var plate = new Button(() => Preview(idx, true));
            plate.AddToClassList("hero-plate");

            var nameLbl = new Label(h.name.ToUpperInvariant());
            nameLbl.AddToClassList("hero-plate__name");
            var roleLbl = new Label(h.role.ToUpperInvariant());
            roleLbl.AddToClassList("hero-plate__role");

            plate.Add(nameLbl);
            plate.Add(roleLbl);
            grid.Add(plate);
            plates.Add(plate);
        }
    }

    void Preview(int index, bool notifyStage)
    {
        previewIndex = Mathf.Clamp(index, 0, heroes.Length - 1);
        UiModels.HeroOption h = heroes[previewIndex];

        for (int i = 0; i < plates.Count; i++)
            plates[i].EnableInClassList("hero-plate--active", i == previewIndex);

        detailRole.text = h.role.ToUpperInvariant();
        detailWeapon.text = h.weaponSummary;
        detailName.text = h.name.ToUpperInvariant();
        detailDesc.text = h.description;
        SetAbility(detailActive, h.activeAbility != null ? h.activeAbility.abilityName : null,
            h.activeAbility != null ? h.activeAbility.description : null);
        SetAbility(detailPassive, h.passiveAbility != null ? h.passiveAbility.abilityName : null,
            h.passiveAbility != null ? h.passiveAbility.description : null);

        SetStat(hpVal, hpFill, h.health.ToString(), h.health / MaxHealth);
        SetStat(dmgVal, dmgFill, h.damage.ToString(), h.damage / MaxDamage);
        SetStat(rngVal, rngFill, h.range.ToString("0.0"), h.range / MaxRange);
        SetStat(spdVal, spdFill, h.walkSpeed.ToString("0.0"), h.walkSpeed / MaxWalkSpeed);

        selectBtn.text = previewIndex == selectedIndex ? "SELECTED" : "SELECT";

        if (notifyStage)
            PreviewChanged?.Invoke(previewIndex);
    }

    static void SetStat(Label valLabel, VisualElement fill, string text, float norm)
    {
        valLabel.text = text;
        fill.style.width = Length.Percent(Mathf.Clamp01(norm) * 100f);
    }

    static void SetAbility(Label label, string name, string description)
    {
        label.style.display = name == null ? DisplayStyle.None : DisplayStyle.Flex;
        label.text = name == null ? "" : name + " · " + description;
    }
}
