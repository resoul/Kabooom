using UnityEngine;
using UnityEngine.UIElements;

public static class UiModels
{
    public static string TeamEndDescription(MatchEndReason reason)
    {
        return reason switch
        {
            MatchEndReason.KillLimit => "Kill limit reached",
            MatchEndReason.OvertimeLead => "Lead in overtime",
            MatchEndReason.OvertimeExpired => "Tied after overtime",
            _ => "Time is up"
        };
    }

    public static void SetContainBackground(VisualElement el, StyleBackground bg)
    {
        if (el == null) return;
        el.style.backgroundImage = bg;
        el.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
        el.style.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat);
        el.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
        el.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center);
    }
    public sealed class HeroOption
    {
        public string name;
        public string role;
        public string combatType;
        public string description;
        public string weaponSummary;
        public HeroAbilityDefinition activeAbility;
        public HeroPassiveDefinition passiveAbility;
        public Color color;
        public Texture2D portrait;
        public int health;
        public float walkSpeed;
        public int damage;
        public float range;
        public int staminaValue;
        public string staminaLabel;

        public static HeroOption From(HeroDefinition hero)
        {
            if (hero == null) return null;

            string combat = hero.combatType == CombatType.Melee ? "MELEE" : "RANGED";
            int staminaScore = Mathf.Clamp(hero.staminaSlots * 20, 20, 100);
            string regenTag = hero.staminaRegenSeconds <= 1.2f ? "Fast regen"
                : hero.staminaRegenSeconds <= 1.7f ? "Medium regen"
                : "Slow regen";
            string unit = hero.combatType == CombatType.Melee ? "strikes" : "shots";

            return new HeroOption
            {
                name = hero.heroName.ToUpperInvariant(),
                role = hero.role.ToUpperInvariant(),
                combatType = combat,
                description = hero.description,
                weaponSummary = combat + " \u2022 " + hero.AttackInterval.ToString("0.00") + " s interval",
                activeAbility = hero.activeAbility,
                passiveAbility = hero.passiveAbility,
                color = hero.accentColor,
                portrait = hero.portrait,
                health = hero.maxHp,
                walkSpeed = hero.walkSpeed,
                damage = hero.damage,
                range = hero.range,
                staminaValue = staminaScore,
                staminaLabel = hero.staminaSlots + " " + unit + " \u2022 " + regenTag
            };
        }
    }

    public sealed class MapOption
    {
        GameModeConfig mode;
        public string modeTag;
        public string modeLabel;
        public string name;
        public int players;
        public string teamObjective
        {
            get
            {
                if (mode.modeType != GameModeType.TeamMatch) return null;

                int seconds = Mathf.CeilToInt(mode.TeamRegulationSeconds);
                return $"First to {mode.TeamKillGoal} kills · {seconds / 60}:{seconds % 60:00}";
            }
        }
        public string description => teamObjective ?? "Survival arena with shrinking gas zone";

        public static MapOption From(MapDefinition map, GameModeConfig mode)
        {
            if (map == null || mode == null) return null;

            bool isTeam = mode.modeType == GameModeType.TeamMatch;
            int playerCount = isTeam ? mode.teamCount * mode.playersPerTeam : mode.freeForAllPlayers;

            return new MapOption
            {
                mode = mode,
                modeTag = isTeam ? "3v3" : "FFA",
                modeLabel = isTeam ? "Team Match" : "Free For All",
                name = map.name,
                players = playerCount
            };
        }
    }
}
