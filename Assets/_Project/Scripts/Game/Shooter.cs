using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PlayerIdentity))]
public class Shooter : MonoBehaviour
{
    static readonly RaycastHit[] LineBuffer = new RaycastHit[16];
    static readonly List<PlayerIdentity> MeleeTargets = new List<PlayerIdentity>(16);
    static readonly Dictionary<(int, int), Mesh> SlashMeshCache = new Dictionary<(int, int), Mesh>();
    static Material slashMaterial;

    const float MeleeArcDegrees = 115f;
    const float SuperHitBonusSeconds = 1.5f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        SlashMeshCache.Clear();
        slashMaterial = null;
    }

    [Header("Attack")]
    public CombatType combatType = CombatType.Ranged;
    public int damage = 600;
    [Min(HeroDefinition.MinFireCooldown)]
    [Tooltip("Seconds between normal attacks.")]
    public float fireCooldown = HeroDefinition.DefaultFireCooldown;
    public float bulletSpeed = 18f;
    public float range = 10f;
    public float muzzleHeight = 0.5f;
    public float muzzleForward = 0.45f;
    public Color bulletColor = Color.yellow;
    public GameObject projectilePrefab;

    [Header("Stamina & Super")]
    public int staminaSlots = 3;
    public float staminaRegenSeconds = 1.6f;
    public float superCooldown = 15f;
    public bool isAreaSuper;
    public GameObject superProjectilePrefab;
    public float superCastRange = 7f;
    public float superAreaRadius = 2.6f;
    public int superVolleyCount = 14;
    public float superDuration = 1.2f;

    PlayerIdentity identity;
    Health health;
    GrassStealth stealth;
    Animator anim;
    double nextAttackTime;
    float stamina;
    float superTimer;

    public bool Ready => Time.timeScale > 0f
        && (health == null || !health.IsDead)
        && !AbilityLocksActions
        && Time.timeAsDouble >= nextAttackTime
        && stamina >= 1f;
    public float Stamina => stamina;
    public int StaminaSlots => Mathf.Max(1, staminaSlots);
    public bool SuperReady => superCooldown > 0f && superTimer >= superCooldown
        && (Abilities == null || !Abilities.IsCasting);
    public HeroAbilityDefinition ActiveAbility { get; private set; }
    public HeroAbilities Abilities { get; private set; }
    public bool AbilityLocksActions => Abilities != null && Abilities.LocksActions;
    public bool AbilityLocksMovement => Abilities != null && Abilities.LocksMovement;
    public float MoveSpeedMultiplier => Abilities != null ? Abilities.MoveSpeedMultiplier : 1f;
    public bool UsesGroundSuper => ActiveAbility != null ? ActiveAbility.AimsAtGround : isAreaSuper;
    public bool UsesTargetedSuper => ActiveAbility != null && ActiveAbility.TargetsEnemy;
    public float SuperAimDistance => ActiveAbility != null ? ActiveAbility.range : AreaSuperCastRange;
    public float SuperAimRadius => ActiveAbility != null ? ActiveAbility.radius : superAreaRadius;
    public float SuperReach => ActiveAbility != null && ActiveAbility.kind == HeroAbilityKind.AxeSpin ? SuperAimRadius
        : UsesGroundSuper ? SuperAimDistance + SuperAimRadius * 0.5f
        : ActiveAbility != null ? SuperAimDistance : DirectionalSuperRange;
    public float SuperProgress => superCooldown > 0f ? Mathf.Clamp01(superTimer / superCooldown) : 1f;
    public float SuperSecondsLeft => Mathf.Max(0f, superCooldown - superTimer);

    float AreaSuperCastRange => Mathf.Max(1f, superCastRange);
    bool HasSpreadSuper => identity.hero != null && identity.hero.heroName.Contains("Rogue");
    float DirectionalSuperRange => range * (combatType == CombatType.Melee ? 1.35f : HasSpreadSuper ? 1.15f : 1.25f);

    void Awake()
    {
        identity = GetComponent<PlayerIdentity>();
        stamina = Mathf.Max(1, staminaSlots);
    }

    void Start()
    {
        health = GetComponent<Health>();
        stealth = GetComponent<GrassStealth>();
        anim = GetComponentInChildren<Animator>();
        stamina = Mathf.Max(1, staminaSlots);
        HeroDefinition hero = identity.hero;
        if (hero != null && (hero.activeAbility != null || hero.passiveAbility != null))
        {
            ActiveAbility = hero.activeAbility;
            Abilities = gameObject.AddComponent<HeroAbilities>();
            Abilities.Configure(identity, hero);
            if (stealth == null) stealth = GetComponent<GrassStealth>();
        }
        SyncAnimStyle();
    }

    int ResolveAnimStyle()
    {
        if (combatType == CombatType.Melee) return 0;
        string n = identity != null ? identity.DamageOwner?.hero?.heroName ?? "" : "";
        if (n.IndexOf("Mage", System.StringComparison.OrdinalIgnoreCase) >= 0) return 2;
        return 1;
    }

    void SyncAnimStyle()
    {
        if (anim != null && anim.isInitialized && anim.runtimeAnimatorController != null)
            anim.SetInteger("HeroStyle", ResolveAnimStyle());
    }

    void TriggerAnim(string triggerName)
    {
        if (anim != null && anim.isInitialized && anim.runtimeAnimatorController != null)
        {
            anim.SetInteger("HeroStyle", ResolveAnimStyle());
            anim.SetTrigger(triggerName);
        }
    }

    void Update()
    {
        if (health != null && health.IsDead) return;

        int maxSlots = Mathf.Max(1, staminaSlots);
        if (stamina < maxSlots && staminaRegenSeconds > 0f)
            stamina = Mathf.Min(maxSlots, stamina + Time.deltaTime / staminaRegenSeconds);

        if (superTimer < superCooldown)
            superTimer = Mathf.Min(superCooldown, superTimer + Time.deltaTime);
    }

    public void NotifyEnemyHit()
    {
        if (superTimer < superCooldown)
            superTimer = Mathf.Min(superCooldown, superTimer + SuperHitBonusSeconds);
    }

    public void AddSuperCharge(float fraction)
    {
        if (superCooldown <= 0f || fraction <= 0f) return;
        superTimer = Mathf.Min(superCooldown, superTimer + superCooldown * fraction);
    }

    public void ResetOnRespawn()
    {
        stamina = Mathf.Max(1, staminaSlots);
        nextAttackTime = 0d;
        if (Abilities != null) Abilities.ResetLife();
    }

    public bool TryShoot(Vector3 direction)
    {
        if (!Ready) return false;

        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) return false;
        direction.Normalize();

        transform.rotation = Quaternion.LookRotation(direction);
        stamina = Mathf.Max(0f, stamina - 1f);
        nextAttackTime = Time.timeAsDouble + HeroDefinition.ValidateFireCooldown(fireCooldown);

        if (combatType == CombatType.Melee)
            PerformMelee(direction, Abilities != null ? Abilities.NormalAttackDamage(damage, health) : damage,
                range, MeleeArcDegrees, bulletColor, normalAttack: true);
        else
            FireProjectile(direction, damage, bulletSpeed, range, bulletColor, 0.25f,
                Abilities != null ? Abilities.CountNormalShot() : null, Abilities != null ? Abilities.ProjectileDistanceBonus : 0f);

        TriggerAnim("Attack");
        if (stealth != null) stealth.RevealAfterAction();
        return true;
    }

    public bool TryUseSuper(Vector3 direction)
    {
        if (UsesTargetedSuper)
            return SuperReady && TryUseSuperOn(Abilities.FindLeapTarget(direction));

        if (ActiveAbility != null)
            return !UsesGroundSuper && TryUsePrototype(transform.position + direction);

        if (Time.timeScale <= 0f || !SuperReady) return false;
        if (health != null && health.IsDead) return false;

        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) direction = transform.forward;
        direction.Normalize();

        transform.rotation = Quaternion.LookRotation(direction);
        superTimer = 0f;

        Color superColor = new Color(0.98f, 0.80f, 0.25f);
        int superDamage = Mathf.RoundToInt(damage * 1.75f);

        if (combatType == CombatType.Melee)
        {
            PerformMelee(direction, superDamage, DirectionalSuperRange, 175f, superColor);
        }
        else if (HasSpreadSuper)
        {
            FireSpread(direction, superDamage / 2, bulletSpeed * 1.2f, DirectionalSuperRange, superColor, 3, 18f);
        }
        else
        {
            FireProjectile(direction, superDamage, bulletSpeed * 1.3f, DirectionalSuperRange, superColor, 0.42f);
        }

        if (!identity.isBot) CameraShake.Add(combatType == CombatType.Melee ? 0.75f : 0.55f);
        TriggerAnim("SuperAttack");
        if (stealth != null) stealth.RevealAfterAction();
        return true;
    }

    public bool TryUseSuperAt(Vector3 worldPoint)
    {
        if (UsesTargetedSuper) return TryUseSuper(worldPoint - transform.position);
        if (ActiveAbility != null) return TryUsePrototype(worldPoint);

        if (Time.timeScale <= 0f || !SuperReady) return false;
        if (health != null && health.IsDead) return false;

        Vector3 offset = worldPoint - transform.position;
        offset.y = 0f;
        float maxDist = AreaSuperCastRange;
        if (offset.magnitude > maxDist)
            offset = offset.normalized * maxDist;

        Vector3 targetPoint = transform.position + offset;
        if (offset.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(offset.normalized);

        superTimer = 0f;

        Color superColor = new Color(0.98f, 0.80f, 0.25f);
        int superDamage = Mathf.RoundToInt(damage * 2.2f);
        AreaSuperBarrage.Spawn(targetPoint, superAreaRadius, superDuration, superVolleyCount,
            superDamage, identity, superProjectilePrefab != null ? superProjectilePrefab : projectilePrefab, superColor);

        TriggerAnim("SuperAttack");
        if (stealth != null) stealth.RevealAfterAction();
        return true;
    }

    public bool TryUseSuperOn(PlayerIdentity target)
    {
        if (!UsesTargetedSuper || Time.timeScale <= 0f || !SuperReady || (health != null && health.IsDead)
            || !Abilities.TryGetLeapLanding(target, out Vector3 landing)) return false;

        Abilities.BeginLeap(target, landing, SpendSuper);
        TriggerAnim("SuperAttack");
        if (stealth != null) stealth.RevealAfterAction();
        return true;
    }

    void SpendSuper() => superTimer = 0f;

    bool TryUsePrototype(Vector3 requestedPoint)
    {
        if (Time.timeScale <= 0f || !SuperReady || (health != null && health.IsDead)) return false;

        if (ActiveAbility.SummonsSkeletons)
        {
            if (!Abilities.TryBeginSummon(SpendSuper)) return false;
            TriggerAnim("SuperAttack");
            if (stealth != null) stealth.RevealAfterAction();
            return true;
        }

        if (!Abilities.TryResolveAim(requestedPoint, out Vector3 point)) return false;

        Vector3 direction = point - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(direction);

        Abilities.BeginCast(point, damage);
        superTimer = 0f;
        TriggerAnim("SuperAttack");
        if (stealth != null && !ActiveAbility.ReleasesSmoke) stealth.RevealAfterAction();
        return true;
    }

    void FireProjectile(Vector3 direction, int dmg, float spd, float rng, Color color, float scale,
        HeroPassiveDefinition chargedShot = null, float distanceBonus = 0f)
    {
        int burstDamage = chargedShot != null ? Mathf.RoundToInt(dmg * chargedShot.damageMultiplier) : 0;
        float burstRadius = chargedShot != null ? chargedShot.radius : 0f;
        if (burstDamage > 0) color = new Color(0.77f, 0.53f, 1f);
        Vector3 bodyOrigin = transform.position + Vector3.up * muzzleHeight;
        int count = Physics.RaycastNonAlloc(bodyOrigin, direction, LineBuffer, muzzleForward,
            ~0, QueryTriggerInteraction.Ignore);
        if (count > 1) System.Array.Sort(LineBuffer, 0, count, Bullet.DistanceOrder);

        for (int i = 0; i < count; i++)
        {
            Bullet.HitKind kind = Bullet.Classify(LineBuffer[i].collider, identity.teamId, gameObject);
            if (kind == Bullet.HitKind.Ignore) continue;
            if (kind == Bullet.HitKind.Enemy)
            {
                Health targetHealth = LineBuffer[i].collider.GetComponentInParent<Health>();
                if (targetHealth != null)
                {
                    int hpLost = targetHealth.TakeDamage(dmg, true, identity.DamageOwner,
                        DamageKind.Direct, targetHealth.transform.position - direction);
                    if (!targetHealth.TryGetComponent(out PlayerIdentity victim) || !victim.IsSummoned)
                        NotifyEnemyHit();
                    if (hpLost > 0 && burstDamage > 0)
                        HeroAbilities.Burst(LineBuffer[i].point, burstRadius, burstDamage, identity,
                            identity.teamId, targetHealth);
                }
                else
                {
                    LootCrate crate = LineBuffer[i].collider.GetComponentInParent<LootCrate>();
                    if (crate != null) crate.TakeDamage(dmg, identity.DamageOwner);
                }
            }
            return;
        }

        Vector3 origin = bodyOrigin + direction * muzzleForward;
        Bullet.Fire(origin, direction, gameObject, identity.teamId, dmg, spd, rng, color, scale, projectilePrefab,
            burstDamage, burstRadius, distanceBonus);
    }

    void FireSpread(Vector3 direction, int dmgPerBolt, float spd, float rng, Color color, int count, float stepDegrees)
    {
        float start = -stepDegrees * (count - 1) * 0.5f;
        for (int i = 0; i < count; i++)
        {
            Vector3 dir = Quaternion.Euler(0f, start + stepDegrees * i, 0f) * direction;
            FireProjectile(dir, dmgPerBolt, spd, rng, color, 0.28f);
        }
    }

    void PerformMelee(Vector3 direction, int dmg, float meleeRange, float arcDegrees, Color color,
        bool normalAttack = false)
    {
        SpawnSlashVisual(direction, meleeRange, arcDegrees, color);

        float cosHalf = Mathf.Cos(arcDegrees * 0.5f * Mathf.Deg2Rad);
        float maxSqr = meleeRange * meleeRange;
        bool hitAny = false;

        MeleeTargets.Clear();
        MeleeTargets.AddRange(PlayerIdentity.All);
        foreach (PlayerIdentity other in MeleeTargets)
        {
            if (other == null || other == identity || !identity.IsEnemyOf(other)) continue;

            Health targetHealth;
            if (other.TryGetComponent(out targetHealth) && targetHealth.IsDead) continue;

            Vector3 delta = other.transform.position - transform.position;
            delta.y = 0f;
            float sqr = delta.sqrMagnitude;
            if (sqr > maxSqr) continue;

            if (sqr > 0.01f && Vector3.Dot(direction, delta.normalized) < cosHalf) continue;
            if (!HasLineOfFire(other)) continue;

            if (targetHealth == null) continue;
            int hitDamage = normalAttack && Abilities != null
                ? Abilities.MeleeDamageAgainst(dmg, other)
                : dmg;
            targetHealth.TakeDamage(hitDamage, true, identity);
            hitAny = true;
        }
        MeleeTargets.Clear();

        Collider[] nearby = Physics.OverlapSphere(transform.position, meleeRange, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < nearby.Length; i++)
        {
            LootCrate crate = nearby[i].GetComponentInParent<LootCrate>();
            if (crate == null || crate.IsBroken) continue;

            Vector3 delta = crate.transform.position - transform.position;
            delta.y = 0f;
            float sqr = delta.sqrMagnitude;
            if (sqr > maxSqr) continue;
            if (sqr > 0.01f && Vector3.Dot(direction, delta.normalized) < cosHalf) continue;
            crate.TakeDamage(dmg, identity);
        }

        if (hitAny) NotifyEnemyHit();
    }

    void SpawnSlashVisual(Vector3 direction, float radius, float arcDegrees, Color color)
    {
        var go = new GameObject("MeleeSlash");
        go.transform.position = transform.position + Vector3.up * 0.06f;
        go.transform.rotation = Quaternion.LookRotation(direction);

        go.AddComponent<MeshFilter>().sharedMesh = GetOrCreateSlashMesh(radius, arcDegrees);
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = GetSlashMaterial();

        var block = new MaterialPropertyBlock();
        Color c = new Color(color.r, color.g, color.b, 0.45f);
        block.SetColor("_BaseColor", c);
        block.SetColor("_Color", c);
        mr.SetPropertyBlock(block);

        Destroy(go, 0.16f);
    }

    static Mesh GetOrCreateSlashMesh(float radius, float arcDegrees)
    {
        var key = (Mathf.RoundToInt(radius * 100f), Mathf.RoundToInt(arcDegrees));
        if (SlashMeshCache.TryGetValue(key, out Mesh cached) && cached != null)
            return cached;

        int segments = 10;
        var verts = new Vector3[segments + 2];
        var tris = new int[segments * 3];

        float half = arcDegrees * 0.5f * Mathf.Deg2Rad;
        verts[0] = Vector3.zero;
        for (int i = 0; i <= segments; i++)
        {
            float angle = Mathf.Lerp(-half, half, (float)i / segments);
            verts[i + 1] = new Vector3(Mathf.Sin(angle) * radius, 0f, Mathf.Cos(angle) * radius);
            if (i < segments)
            {
                tris[i * 3] = 0;
                tris[i * 3 + 1] = i + 1;
                tris[i * 3 + 2] = i + 2;
            }
        }

        var mesh = new Mesh { name = "MeleeSlash_" + key.Item1 + "_" + key.Item2, vertices = verts, triangles = tris };
        mesh.RecalculateNormals();
        SlashMeshCache[key] = mesh;
        return mesh;
    }

    static Material GetSlashMaterial()
    {
        if (slashMaterial != null) return slashMaterial;

        slashMaterial = MapBuilder.CreateMaterial(MapManager.SharedBaseMaterial, new Color(1f, 1f, 1f, 0.45f), "MeleeSlash");
        slashMaterial.SetFloat("_Surface", 1f);
        slashMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        slashMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        slashMaterial.SetInt("_ZWrite", 0);
        slashMaterial.renderQueue = 3000;
        return slashMaterial;
    }

    public bool HasLineOfFire(PlayerIdentity target)
    {
        Vector3 from = transform.position + Vector3.up * muzzleHeight;
        Vector3 to = target.transform.position + Vector3.up * muzzleHeight;
        Vector3 delta = to - from;
        float distance = delta.magnitude;
        if (distance < 0.01f) return true;

        int count = Physics.RaycastNonAlloc(from, delta / distance, LineBuffer, distance,
            ~0, QueryTriggerInteraction.Ignore);
        if (count > 1) System.Array.Sort(LineBuffer, 0, count, Bullet.DistanceOrder);

        for (int i = 0; i < count; i++)
        {
            Bullet.HitKind kind = Bullet.Classify(LineBuffer[i].collider, identity.teamId, gameObject);
            if (kind == Bullet.HitKind.Ignore) continue;
            return kind == Bullet.HitKind.Enemy;
        }
        return false;
    }
}
