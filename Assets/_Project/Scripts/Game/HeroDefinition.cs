using UnityEngine;

public enum CombatType
{
    Melee,
    Ranged
}

[CreateAssetMenu(fileName = "HeroDefinition", menuName = "Boomer/Hero Definition")]
public class HeroDefinition : ScriptableObject
{
    public const float DefaultFireCooldown = 0.18f;
    public const float MinFireCooldown = 0.01f;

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
    [Tooltip("Animator controller assigned to the hero model.")]
    public RuntimeAnimatorController animatorController;
    [Tooltip("Optional portrait texture for hero cards and HUD.")]
    public Texture2D portrait;
    [Tooltip("Optional 3D projectile model for ranged attacks (e.g. arrow_bow).")]
    public GameObject projectilePrefab;

    [Header("AoE Super (Archer / Mage)")]
    public bool isAreaSuper;
    public GameObject superProjectilePrefab;
    public float superCastRange = 7f;
    public float superAreaRadius = 2.6f;
    public int superVolleyCount = 14;
    public float superDuration = 1.2f;

    [Header("Movement & Health")]
    public int maxHp = 3500;
    public float walkSpeed = 3.8f;
    public float playerHeight = 0.85f;
    public float playerRadius = 0.3f;

    [Header("Combat")]
    public int damage = 650;
    public float range = 10f;
    [Min(MinFireCooldown)]
    [Tooltip("Seconds between normal attacks.")]
    public float fireCooldown = DefaultFireCooldown;
    public float bulletSpeed = 18f;

    public float AttackInterval => ValidateFireCooldown(fireCooldown);

    [Header("Stamina & Super")]
    [Range(1, 6)]
    public int staminaSlots = 3;
    public float staminaRegenSeconds = 1.6f;
    public float superCooldown = 15f;

    [Header("Ability prototypes")]
    public HeroAbilityDefinition activeAbility;
    public HeroPassiveDefinition passiveAbility;

    public static float ValidateFireCooldown(float seconds)
    {
        return float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds <= 0f
            ? DefaultFireCooldown
            : Mathf.Max(MinFireCooldown, seconds);
    }
}
