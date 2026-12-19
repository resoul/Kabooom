using UnityEngine;

public enum HeroAbilityKind
{
    ShieldDash,
    MeteorZone,
    AxeSpin,
    ShadowStep,
    SmokeBomb,
    ArrowRain,
    SummonSkeletons
}

[CreateAssetMenu(fileName = "HeroAbility", menuName = "Boomer/Active Ability")]
public sealed class HeroAbilityDefinition : ScriptableObject
{
    public string abilityName;
    [TextArea] public string description;
    public HeroAbilityKind kind;
    [Min(0.1f)] public float range = 5f;
    [Min(0.1f)] public float radius = 1f;
    [Min(0f)] public float windup = 0.3f;
    [Min(0.05f)] public float duration = 0.25f;
    [Tooltip("Damage relative to a normal attack, per hit for Axe Spin.")]
    [Min(0f)] public float damageMultiplier = 1f;
    [Min(0f)] public float knockbackDistance;
    [Min(0f)] public float lingeringDamageMultiplier;
    [Min(1)] public int lingeringTicks = 3;
    [Min(1)] public int spinTicks = 4;
    [Min(0.1f)] public float landingOffset = 1.1f;
    [Min(1)] public int volleyCount = 14;
    [Min(1)] public int summonHealth = 650;
    public GameObject summonVisual;

    public bool AimsAtGround => kind == HeroAbilityKind.MeteorZone || kind == HeroAbilityKind.ArrowRain;
    public bool CentersOnCaster => kind == HeroAbilityKind.AxeSpin || ReleasesSmoke || SummonsSkeletons;
    public bool TargetsEnemy => kind == HeroAbilityKind.ShadowStep;
    public bool ReleasesSmoke => kind == HeroAbilityKind.SmokeBomb;
    public bool SummonsSkeletons => kind == HeroAbilityKind.SummonSkeletons;
}
