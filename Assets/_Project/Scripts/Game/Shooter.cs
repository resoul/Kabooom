using System.Collections;
using UnityEngine;

[RequireComponent(typeof(PlayerIdentity))]
public class Shooter : MonoBehaviour
{
    static readonly RaycastHit[] LineBuffer = new RaycastHit[16];
    const float MeleeArcDegrees = 115f;
    const float SuperHitBonusSeconds = 1.5f;

    [Header("Attack")]
    public CombatType combatType = CombatType.Ranged;
    public int damage = 600;
    public float fireCooldown = 0.9f;
    public float bulletSpeed = 18f;
    public float range = 10f;
    public float muzzleHeight = 0.5f;
    public float muzzleForward = 0.45f;
    public Color bulletColor = Color.yellow;

    [Header("Stamina & Super")]
    public int staminaSlots = 3;
    public float staminaRegenSeconds = 1.6f;
    public float superCooldown = 15f;

    PlayerIdentity identity;
    Health health;
    GrassStealth stealth;
    Animator anim;
    float cooldownTimer;
    float stamina;
    float superTimer;

    public bool Ready => cooldownTimer <= 0f && stamina >= 1f;
    public float Stamina => stamina;
    public int StaminaSlots => Mathf.Max(1, staminaSlots);
    public bool SuperReady => superCooldown > 0f && superTimer >= superCooldown;
    public float SuperProgress => superCooldown > 0f ? Mathf.Clamp01(superTimer / superCooldown) : 1f;
    public float SuperSecondsLeft => Mathf.Max(0f, superCooldown - superTimer);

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
    }

    void Update()
    {
        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;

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

    public bool TryShoot(Vector3 direction)
    {
        if (Time.timeScale <= 0f) return false;
        if (cooldownTimer > 0f || stamina < 1f) return false;
        if (health != null && health.IsDead) return false;

        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) return false;
        direction.Normalize();

        transform.rotation = Quaternion.LookRotation(direction);
        stamina = Mathf.Max(0f, stamina - 1f);
        cooldownTimer = fireCooldown;

        if (combatType == CombatType.Melee)
            PerformMelee(direction, damage, range, MeleeArcDegrees, bulletColor);
        else
            FireProjectile(direction, damage, bulletSpeed, range, bulletColor, 0.25f);

        if (anim != null) anim.SetTrigger("Attack");
        if (stealth != null) stealth.RevealAfterAction();
        return true;
    }

    public bool TryUseSuper(Vector3 direction)
    {
        if (Time.timeScale <= 0f || !SuperReady) return false;
        if (health != null && health.IsDead) return false;

        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) direction = transform.forward;
        direction.Normalize();

        transform.rotation = Quaternion.LookRotation(direction);
        superTimer = 0f;
        cooldownTimer = Mathf.Min(cooldownTimer, 0.25f);

        Color superColor = new Color(0.98f, 0.80f, 0.25f);
        int superDamage = Mathf.RoundToInt(damage * 1.75f);

        if (combatType == CombatType.Melee)
        {
            PerformMelee(direction, superDamage, range * 1.35f, 175f, superColor);
        }
        else
        {
            string heroName = identity.hero != null ? identity.hero.heroName : "";
            if (heroName.Contains("Rogue"))
            {
                FireSpread(direction, superDamage / 2, bulletSpeed * 1.2f, range * 1.15f, superColor, 3, 18f);
            }
            else
            {
                FireProjectile(direction, superDamage, bulletSpeed * 1.3f, range * 1.25f, superColor, 0.42f);
            }
        }

        if (anim != null) anim.SetTrigger("Attack");
        if (stealth != null) stealth.RevealAfterAction();
        return true;
    }

    void FireProjectile(Vector3 direction, int dmg, float spd, float rng, Color color, float scale)
    {
        Vector3 origin = transform.position + Vector3.up * muzzleHeight + direction * muzzleForward;
        Bullet.Fire(origin, direction, gameObject, identity.teamId, dmg, spd, rng, color, scale);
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

    void PerformMelee(Vector3 direction, int dmg, float meleeRange, float arcDegrees, Color color)
    {
        SpawnSlashVisual(direction, meleeRange, arcDegrees, color);

        float cosHalf = Mathf.Cos(arcDegrees * 0.5f * Mathf.Deg2Rad);
        float maxSqr = meleeRange * meleeRange;
        bool hitAny = false;

        foreach (PlayerIdentity other in PlayerIdentity.All)
        {
            if (other == identity || !identity.IsEnemyOf(other)) continue;

            Health targetHealth;
            if (other.TryGetComponent(out targetHealth) && targetHealth.IsDead) continue;

            Vector3 delta = other.transform.position - transform.position;
            delta.y = 0f;
            float sqr = delta.sqrMagnitude;
            if (sqr > maxSqr) continue;

            if (sqr > 0.01f && Vector3.Dot(direction, delta.normalized) < cosHalf) continue;
            if (!HasLineOfFire(other)) continue;

            targetHealth.TakeDamage(dmg, true, identity);
            hitAny = true;
        }

        if (hitAny) NotifyEnemyHit();
    }

    void SpawnSlashVisual(Vector3 direction, float radius, float arcDegrees, Color color)
    {
        var go = new GameObject("MeleeSlash");
        go.transform.position = transform.position + Vector3.up * 0.06f;
        go.transform.rotation = Quaternion.LookRotation(direction);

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

        var mesh = new Mesh { vertices = verts, triangles = tris };
        mesh.RecalculateNormals();

        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        var mat = MapBuilder.CreateMaterial(null, new Color(color.r, color.g, color.b, 0.45f), "MeleeSlash");
        mat.SetFloat("_Surface", 1f);
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.renderQueue = 3000;
        mr.sharedMaterial = mat;

        Destroy(go, 0.16f);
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
