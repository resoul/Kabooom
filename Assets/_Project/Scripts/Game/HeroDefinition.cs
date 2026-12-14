using UnityEngine;

public enum CombatType
{
    Melee,
    Ranged
}

[CreateAssetMenu(fileName = "HeroDefinition", menuName = "Boomer/Hero Definition")]
public class HeroDefinition : ScriptableObject
{
    [Header("Identity")]
    public string heroName = "Knight";
    public string role = "Tank";
    public CombatType combatType = CombatType.Melee;
    [TextArea(2, 4)]
    public string description;
    public Color accentColor = new Color(0.55f, 0.62f, 0.72f);

    [Header("Visual")]
    [Tooltip("Optional character prefab (e.g. KayKit model). Uses default capsule when empty.")]
    public GameObject visualPrefab;
    [Tooltip("Optional portrait texture for hero cards and HUD.")]
    public Texture2D portrait;

    [Header("Movement & Health")]
    public int maxHp = 3500;
    public float walkSpeed = 3.8f;
    public float playerHeight = 0.85f;
    public float playerRadius = 0.3f;

    [Header("Combat")]
    public int damage = 650;
    public float range = 10f;
    public float fireCooldown = 0.5f;
    public float bulletSpeed = 18f;

    [Header("Stamina & Super")]
    [Range(1, 6)]
    public int staminaSlots = 3;
    public float staminaRegenSeconds = 1.6f;
    public float superCooldown = 15f;
}
