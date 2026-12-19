using UnityEngine;

public enum HeroPassiveKind
{
    FrontGuard,
    ChargedShot,
    BloodFury,
    Backstab,
    GrassSprint,
    LongShot,
    SoulHarvest
}

[CreateAssetMenu(fileName = "HeroPassive", menuName = "Boomer/Passive Ability")]
public sealed class HeroPassiveDefinition : ScriptableObject
{
    public string abilityName;
    [TextArea] public string description;
    public HeroPassiveKind kind;
    [Range(0f, 1f)] public float damageMultiplier = 0.75f;
    [Range(0f, 180f)] public float guardAngle = 110f;
    [Min(1)] public int shotInterval = 3;
    [Min(0.1f)] public float radius = 1.5f;
    [Range(0f, 1f)] public float maxDamageBonus = 0.3f;
    [Range(0f, 180f)] public float rearAngle = 100f;
    [Min(0f)] public float moveSpeedBonus = 0.25f;
    [Min(0f)] public float moveSpeedBonusSeconds = 1f;
    [Min(1)] public int killHeal = 350;
}
