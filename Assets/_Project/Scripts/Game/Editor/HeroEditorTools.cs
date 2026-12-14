using System.IO;
using UnityEditor;
using UnityEngine;

public static class HeroEditorTools
{
    const string HeroesFolder = "Assets/_Project/Configs/Heroes";
    const string ConfigsFolder = "Assets/_Project/Configs";

    [MenuItem("Tools/Boomer/Create Default Heroes")]
    public static void CreateDefaultHeroes()
    {
        if (!AssetDatabase.IsValidFolder(HeroesFolder))
            Directory.CreateDirectory(HeroesFolder);

        HeroDefinition[] created =
        {
            CreateOrUpdate("Hero_Knight", "Knight", "Tank", CombatType.Melee,
                "Armored frontline defender with high health and wide sword sweeps.",
                new Color(0.55f, 0.62f, 0.72f), 5200, 1.65f, 0.95f, 0.34f, 680, 2.2f, 0.75f, 16f, 3, 1.6f),

            CreateOrUpdate("Hero_Barbarian", "Barbarian", "Bruiser", CombatType.Melee,
                "Heavy two-handed axe fighter who punishes anyone getting close.",
                new Color(0.84f, 0.42f, 0.30f), 4600, 1.75f, 1.05f, 0.36f, 1150, 2.4f, 1.15f, 16f, 2, 2.1f),

            CreateOrUpdate("Hero_Rogue", "Rogue", "Duelist", CombatType.Melee,
                "Fastest walker on the field with quick, low-fatigue dagger strikes.",
                new Color(0.28f, 0.68f, 0.46f), 2900, 2.3f, 0.80f, 0.28f, 480, 1.8f, 0.40f, 18f, 5, 1.0f),

            CreateOrUpdate("Hero_RogueHooded", "Rogue Hooded", "Skirmisher", CombatType.Ranged,
                "Stealthy ambush shooter built for grass lanes and mid-range duels.",
                new Color(0.22f, 0.56f, 0.36f), 3100, 2.15f, 0.82f, 0.28f, 620, 8.5f, 0.55f, 20f, 4, 1.2f),

            CreateOrUpdate("Hero_Mage", "Mage", "Control", CombatType.Ranged,
                "Arcane caster firing heavy high-damage orbs that drain stamina quickly.",
                new Color(0.56f, 0.45f, 0.88f), 2500, 1.85f, 0.85f, 0.30f, 1050, 11.0f, 1.05f, 15f, 2, 2.0f),

            CreateOrUpdate("Hero_Ranger", "Ranger", "Sniper", CombatType.Ranged,
                "Long-range archer with high-velocity arrows and steady pacing.",
                new Color(0.76f, 0.62f, 0.34f), 2400, 1.9f, 0.85f, 0.28f, 980, 14.5f, 0.90f, 24f, 3, 1.6f),

            CreateOrUpdate("Hero_SkeletonMage", "Skeleton Mage", "Control", CombatType.Ranged,
                "Undead necromancer firing dark bolts with fast stamina recovery.",
                new Color(0.68f, 0.42f, 0.82f), 2300, 1.95f, 0.85f, 0.28f, 820, 11.5f, 0.80f, 17f, 3, 1.4f)
        };

        AssignToMode("Mode_3v3.asset", created);
        AssignToMode("Mode_FFA10.asset", created);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("HeroEditorTools: created " + created.Length + " default heroes in " + HeroesFolder + " and assigned them to mode configs.");
    }

    static HeroDefinition CreateOrUpdate(string fileName, string heroName, string role, CombatType combatType,
        string description, Color color, int maxHp, float walkSpeed, float height, float radius,
        int damage, float range, float cooldown, float bulletSpeed, int staminaSlots, float regenSeconds)
    {
        string path = HeroesFolder + "/" + fileName + ".asset";
        var hero = AssetDatabase.LoadAssetAtPath<HeroDefinition>(path);
        if (hero == null)
        {
            hero = ScriptableObject.CreateInstance<HeroDefinition>();
            AssetDatabase.CreateAsset(hero, path);
        }

        hero.heroName = heroName;
        hero.role = role;
        hero.combatType = combatType;
        hero.description = description;
        hero.accentColor = color;
        hero.maxHp = maxHp;
        hero.walkSpeed = walkSpeed;
        hero.playerHeight = height;
        hero.playerRadius = radius;
        hero.damage = damage;
        hero.range = range;
        hero.fireCooldown = cooldown;
        hero.bulletSpeed = bulletSpeed;
        hero.staminaSlots = staminaSlots;
        hero.staminaRegenSeconds = regenSeconds;
        hero.superCooldown = 15f;

        EditorUtility.SetDirty(hero);
        return hero;
    }

    static void AssignToMode(string fileName, HeroDefinition[] heroes)
    {
        var config = AssetDatabase.LoadAssetAtPath<GameModeConfig>(ConfigsFolder + "/" + fileName);
        if (config == null) return;

        config.heroes = heroes;
        if (config.humanHero == null && heroes.Length > 0)
            config.humanHero = heroes[0];
        EditorUtility.SetDirty(config);
    }
}
