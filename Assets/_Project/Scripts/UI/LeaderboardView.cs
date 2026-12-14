using System;
using UnityEngine;
using UnityEngine.UIElements;

public class LeaderboardView
{
    readonly struct Entry
    {
        public readonly int rank;
        public readonly string player;
        public readonly string hero;
        public readonly int wins;
        public readonly int trophies;
        public readonly bool isYou;

        public Entry(int rank, string player, string hero, int wins, int trophies, bool isYou = false)
        {
            this.rank = rank;
            this.player = player;
            this.hero = hero;
            this.wins = wins;
            this.trophies = trophies;
            this.isYou = isYou;
        }
    }

    static readonly Entry[] HardcodedEntries =
    {
        new Entry(1, "BRAWL_KING", "Knight", 142, 4850),
        new Entry(2, "SHADOW_ARROW", "Ranger", 129, 4510),
        new Entry(3, "ARCANE_LORD", "Skeleton_Mage", 118, 4290),
        new Entry(4, "IRON_FIST", "Barbarian", 104, 3980),
        new Entry(5, "NIGHT_BLADE", "Rogue", 96, 3740),
        new Entry(6, "EMBER_CAST", "Mage", 88, 3520),
        new Entry(7, "YOU", "Knight", 64, 2890, true),
        new Entry(8, "FROST_HOOD", "Rogue_Hooded", 57, 2610),
        new Entry(9, "STORM_BOW", "Ranger", 49, 2340),
        new Entry(10, "CRATE_HUNTER", "Barbarian", 41, 2080),
        new Entry(11, "COIN_DASH", "Rogue", 33, 1790),
        new Entry(12, "ROOKIE_BOOM", "Knight", 22, 1420)
    };

    public static string[] TopHeroNames => new[]
    {
        HardcodedEntries[0].hero,
        HardcodedEntries[1].hero,
        HardcodedEntries[2].hero
    };

    readonly VisualElement root;
    readonly VisualElement podiumStage;
    readonly ScrollView list;

    public event Action BackClicked;

    public LeaderboardView(VisualElement container)
    {
        root = container.Q<VisualElement>("root");
        podiumStage = container.Q<VisualElement>("podium-stage");
        list = container.Q<ScrollView>("leaderboard-list");

        SetBadge(container, "top1-name", "top1-score", HardcodedEntries[0]);
        SetBadge(container, "top2-name", "top2-score", HardcodedEntries[1]);
        SetBadge(container, "top3-name", "top3-score", HardcodedEntries[2]);

        container.Q<Button>("back-btn").clicked += () => BackClicked?.Invoke();
        Populate();
        SetVisible(false);
    }

    public void SetPodiumTexture(RenderTexture rt)
    {
        if (podiumStage == null || rt == null) return;
        podiumStage.style.backgroundImage = new StyleBackground(Background.FromRenderTexture(rt));
        podiumStage.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
        podiumStage.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
        podiumStage.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center);
    }

    public void SetVisible(bool visible)
    {
        root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }

    static void SetBadge(VisualElement container, string nameId, string scoreId, Entry e)
    {
        Label nameLbl = container.Q<Label>(nameId);
        if (nameLbl != null) nameLbl.text = e.player;
        Label scoreLbl = container.Q<Label>(scoreId);
        if (scoreLbl != null) scoreLbl.text = e.trophies.ToString();
    }

    void Populate()
    {
        if (list == null) return;
        list.Clear();

        for (int i = 3; i < HardcodedEntries.Length; i++)
        {
            Entry e = HardcodedEntries[i];
            var row = new VisualElement();
            row.AddToClassList("lb-row");
            if (e.isYou) row.AddToClassList("lb-row--you");

            var rankLbl = new Label("#" + e.rank);
            rankLbl.AddToClassList("lb__col");
            rankLbl.AddToClassList("lb__col--rank");

            var nameLbl = new Label(e.player);
            nameLbl.AddToClassList("lb__col");
            nameLbl.AddToClassList("lb__col--name");

            var heroLbl = new Label(e.hero.Replace('_', ' ').ToUpperInvariant());
            heroLbl.AddToClassList("lb__col");
            heroLbl.AddToClassList("lb__col--hero");

            var winsLbl = new Label(e.wins.ToString());
            winsLbl.AddToClassList("lb__col");
            winsLbl.AddToClassList("lb__col--wins");

            var trophiesLbl = new Label(e.trophies.ToString());
            trophiesLbl.AddToClassList("lb__col");
            trophiesLbl.AddToClassList("lb__col--trophies");

            row.Add(rankLbl);
            row.Add(nameLbl);
            row.Add(heroLbl);
            row.Add(winsLbl);
            row.Add(trophiesLbl);
            list.Add(row);
        }
    }
}
