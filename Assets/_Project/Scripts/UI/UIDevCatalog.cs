using UnityEngine;

public static class UIDevCatalog
{
    public sealed class HeroOption
    {
        public string id;
        public string name;
        public string role;
        public string combatType;
        public string description;
        public string weaponSummary;
        public Color color;
        public int health;
        public float walkSpeed;
        public int damage;
        public float range;
        public int staminaValue;
        public string staminaLabel;
    }

    public sealed class MapOption
    {
        public string id;
        public string modeTag;
        public string modeLabel;
        public string name;
        public int players;
        public string description;
    }

    public static readonly HeroOption[] Heroes =
    {
        new HeroOption
        {
            id = "knight",
            name = "KNIGHT",
            role = "TANK",
            combatType = "MELEE",
            description = "Armored frontline defender with high health and wide sword sweeps.",
            weaponSummary = "Sword & Shield • Wide arc • Medium fatigue",
            color = new Color(0.55f, 0.62f, 0.72f),
            health = 5200,
            walkSpeed = 3.3f,
            damage = 680,
            range = 2.2f,
            staminaValue = 65,
            staminaLabel = "3 strikes • Medium regen"
        },
        new HeroOption
        {
            id = "barbarian",
            name = "BARBARIAN",
            role = "BRUISER",
            combatType = "MELEE",
            description = "Heavy two-handed axe fighter who punishes anyone getting close.",
            weaponSummary = "Great Axe • Heavy cleave • High fatigue",
            color = new Color(0.84f, 0.42f, 0.30f),
            health = 4600,
            walkSpeed = 3.5f,
            damage = 1150,
            range = 2.4f,
            staminaValue = 40,
            staminaLabel = "2 heavy • Slow regen"
        },
        new HeroOption
        {
            id = "rogue",
            name = "ROGUE",
            role = "DUELIST",
            combatType = "MELEE",
            description = "Fastest walker on the field with quick, low-fatigue dagger strikes.",
            weaponSummary = "Dagger • Rapid slashes • Very low fatigue",
            color = new Color(0.28f, 0.68f, 0.46f),
            health = 2900,
            walkSpeed = 4.6f,
            damage = 480,
            range = 1.8f,
            staminaValue = 95,
            staminaLabel = "5 strikes • Fast regen"
        },
        new HeroOption
        {
            id = "rogue_hooded",
            name = "ROGUE HOODED",
            role = "SKIRMISHER",
            combatType = "RANGED",
            description = "Stealthy ambush shooter built for grass lanes and mid-range duels.",
            weaponSummary = "Crossbow • Fast bolts • Low fatigue",
            color = new Color(0.22f, 0.56f, 0.36f),
            health = 3100,
            walkSpeed = 4.3f,
            damage = 620,
            range = 8.5f,
            staminaValue = 80,
            staminaLabel = "4 bolts • Fast regen"
        },
        new HeroOption
        {
            id = "mage",
            name = "MAGE",
            role = "CONTROL",
            combatType = "RANGED",
            description = "Arcane caster firing heavy high-damage orbs that drain stamina quickly.",
            weaponSummary = "Staff Orb • Large projectile • High fatigue",
            color = new Color(0.56f, 0.45f, 0.88f),
            health = 2500,
            walkSpeed = 3.7f,
            damage = 1050,
            range = 11.0f,
            staminaValue = 45,
            staminaLabel = "2 casts • Slow regen"
        },
        new HeroOption
        {
            id = "ranger",
            name = "RANGER",
            role = "SNIPER",
            combatType = "RANGED",
            description = "Long-range archer with high-velocity arrows and steady pacing.",
            weaponSummary = "Longbow • Precision arrow • Medium fatigue",
            color = new Color(0.76f, 0.62f, 0.34f),
            health = 2400,
            walkSpeed = 3.8f,
            damage = 980,
            range = 14.5f,
            staminaValue = 60,
            staminaLabel = "3 arrows • Medium regen"
        }
    };

    public static readonly MapOption[] Maps =
    {
        new MapOption
        {
            id = "gen3v3",
            modeTag = "3v3",
            modeLabel = "Team Match",
            name = "Gen3v3",
            players = 6,
            description = "Symmetrical generated arena with grass lanes and crates."
        },
        new MapOption
        {
            id = "boomer3v3",
            modeTag = "3v3",
            modeLabel = "Team Match",
            name = "Boomer3v3_Layout",
            players = 6,
            description = "Hand-crafted 3v3 layout with central objective and cover."
        },
        new MapOption
        {
            id = "ffa_maze",
            modeTag = "FFA",
            modeLabel = "Free For All",
            name = "FFA_Maze",
            players = 10,
            description = "Tight corridors and grass pockets with shrinking gas zone."
        },
        new MapOption
        {
            id = "ffa_canyon",
            modeTag = "FFA",
            modeLabel = "Free For All",
            name = "FFA_Canyon",
            players = 10,
            description = "Open central canyon flanked by water and steel walls."
        },
        new MapOption
        {
            id = "ffa_symmetric",
            modeTag = "FFA",
            modeLabel = "Free For All",
            name = "FFA_Symmetric",
            players = 10,
            description = "4-way mirrored survival map for 10 fighters."
        }
    };
}
