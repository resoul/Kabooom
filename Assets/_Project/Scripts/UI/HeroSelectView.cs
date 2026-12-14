using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class HeroSelectView
{
    const float MaxHealth = 6000f;
    const float MaxWalkSpeed = 2.8f;
    const float MaxDamage = 1300f;
    const float MaxRange = 16f;
    const float MaxStamina = 100f;

    readonly VisualElement root;
    readonly VisualElement grid;
    readonly VisualElement detailAvatar;
    readonly VisualElement detailCapsule;
    readonly Label detailRole;
    readonly Label detailName;
    readonly Label detailDesc;
    readonly Label detailWeapon;
    readonly Label hpVal;
    readonly Label spdVal;
    readonly Label dmgVal;
    readonly Label rngVal;
    readonly Label stmVal;
    readonly VisualElement hpFill;
    readonly VisualElement spdFill;
    readonly VisualElement dmgFill;
    readonly VisualElement rngFill;
    readonly VisualElement stmFill;
    readonly Button selectBtn;

    readonly List<VisualElement> cards = new List<VisualElement>();

    UiModels.HeroOption[] heroes;
    int selectedIndex;
    int previewIndex;

    public event Action BackClicked;
    public event Action<int> HeroSelected;

    public HeroSelectView(VisualElement container, UiModels.HeroOption[] heroList)
    {
        heroes = heroList;
        root = container.Q<VisualElement>("root");
        grid = container.Q<VisualElement>("grid");
        detailAvatar = container.Q<VisualElement>("detail-avatar");
        detailCapsule = container.Q<VisualElement>("detail-capsule");
        detailRole = container.Q<Label>("detail-role");
        detailName = container.Q<Label>("detail-name");
        detailDesc = container.Q<Label>("detail-desc");
        detailWeapon = container.Q<Label>("detail-weapon");
        hpVal = container.Q<Label>("stat-hp-val");
        spdVal = container.Q<Label>("stat-spd-val");
        dmgVal = container.Q<Label>("stat-dmg-val");
        rngVal = container.Q<Label>("stat-rng-val");
        stmVal = container.Q<Label>("stat-stm-val");
        hpFill = container.Q<VisualElement>("stat-hp-fill");
        spdFill = container.Q<VisualElement>("stat-spd-fill");
        dmgFill = container.Q<VisualElement>("stat-dmg-fill");
        rngFill = container.Q<VisualElement>("stat-rng-fill");
        stmFill = container.Q<VisualElement>("stat-stm-fill");
        selectBtn = container.Q<Button>("select-btn");

        container.Q<Label>("count-label").text = heroes.Length + " HEROES";
        container.Q<Button>("back-btn").clicked += () => BackClicked?.Invoke();
        selectBtn.clicked += ConfirmSelection;

        BuildGrid();
        SetVisible(false);
    }

    public void SetVisible(bool visible)
    {
        root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }

    public void Open(int currentHeroIndex)
    {
        selectedIndex = Mathf.Clamp(currentHeroIndex, 0, heroes.Length - 1);
        Preview(selectedIndex);
        SetVisible(true);
    }

    void BuildGrid()
    {
        grid.Clear();
        cards.Clear();

        for (int i = 0; i < heroes.Length; i++)
        {
            int index = i;
            UiModels.HeroOption hero = heroes[i];

            var card = new Button(() => Preview(index));
            card.AddToClassList("hero-card");

            if (hero.portrait != null)
            {
                var portrait = new VisualElement();
                portrait.AddToClassList("hero-card__portrait");
                portrait.style.backgroundImage = new StyleBackground(hero.portrait);
                portrait.style.unityBackgroundScaleMode = ScaleMode.ScaleToFit;
                card.Add(portrait);
            }
            else
            {
                var capsule = new VisualElement();
                capsule.AddToClassList("hero-card__capsule");
                capsule.style.backgroundColor = hero.color;
                card.Add(capsule);
            }

            var nameLabel = new Label(hero.name);
            nameLabel.AddToClassList("hero-card__name");

            var roleLabel = new Label(hero.combatType + " \u2022 " + hero.role);
            roleLabel.AddToClassList("hero-card__role");

            card.Add(nameLabel);
            card.Add(roleLabel);
            grid.Add(card);
            cards.Add(card);
        }
    }

    void Preview(int index)
    {
        previewIndex = index;
        UiModels.HeroOption hero = heroes[index];

        for (int i = 0; i < cards.Count; i++)
        {
            if (i == index) cards[i].AddToClassList("hero-card--selected");
            else cards[i].RemoveFromClassList("hero-card--selected");
        }

        if (hero.portrait != null)
        {
            detailAvatar.style.backgroundImage = new StyleBackground(hero.portrait);
            detailAvatar.style.unityBackgroundScaleMode = ScaleMode.ScaleToFit;
            detailCapsule.style.display = DisplayStyle.None;
        }
        else
        {
            detailAvatar.style.backgroundImage = StyleKeyword.None;
            detailCapsule.style.display = DisplayStyle.Flex;
            detailCapsule.style.backgroundColor = hero.color;
        }
        detailRole.text = hero.combatType + " \u2022 " + hero.role;
        detailName.text = hero.name;
        detailDesc.text = hero.description;
        detailWeapon.text = hero.weaponSummary;

        SetBar(hpVal, hpFill, hero.health.ToString(), hero.health / MaxHealth);
        SetBar(spdVal, spdFill, hero.walkSpeed.ToString("0.0"), hero.walkSpeed / MaxWalkSpeed);
        SetBar(dmgVal, dmgFill, hero.damage.ToString(), hero.damage / MaxDamage);
        SetBar(rngVal, rngFill, hero.range.ToString("0.0"), hero.range / MaxRange);
        SetBar(stmVal, stmFill, hero.staminaLabel, hero.staminaValue / MaxStamina);

        bool isCurrent = previewIndex == selectedIndex;
        selectBtn.text = isCurrent ? "SELECTED" : "SELECT HERO";
        if (isCurrent) selectBtn.AddToClassList("hero-detail__select--active");
        else selectBtn.RemoveFromClassList("hero-detail__select--active");
    }

    void ConfirmSelection()
    {
        selectedIndex = previewIndex;
        Preview(selectedIndex);
        HeroSelected?.Invoke(selectedIndex);
    }

    static void SetBar(Label label, VisualElement fill, string text, float ratio)
    {
        label.text = text;
        fill.style.width = new Length(Mathf.Clamp01(ratio) * 100f, LengthUnit.Percent);
    }
}
