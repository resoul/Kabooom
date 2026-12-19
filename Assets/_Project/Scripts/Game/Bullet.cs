using System.Collections.Generic;
using UnityEngine;

public class Bullet : MonoBehaviour
{
    public enum HitKind
    {
        Ignore,
        Block,
        Enemy
    }

    sealed class HitDistanceComparer : IComparer<RaycastHit>
    {
        public int Compare(RaycastHit a, RaycastHit b)
        {
            return a.distance.CompareTo(b.distance);
        }
    }

    public static readonly IComparer<RaycastHit> DistanceOrder = new HitDistanceComparer();
    public static readonly List<Bullet> Active = new List<Bullet>();

    static readonly RaycastHit[] Buffer = new RaycastHit[16];
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");

    public float speed = 18f;
    public float range = 10f;
    public int damage = 600;
    public float radius = 0.12f;
    Color accentColor = Color.white;

    static int nextSerial;

    int teamId;
    GameObject owner;
    PlayerIdentity attacker; // Captured at launch and retained through impact.
    Shooter shooter;
    int burstDamage;
    float burstRadius;
    float travelled;
    float distanceBonus;
    bool summonedSource;

    public int Serial { get; private set; }

    public int TeamId
    {
        get { return teamId; }
    }

    public float Remaining
    {
        get { return range - travelled; }
    }

    void OnEnable()
    {
        Active.Add(this);
    }

    void OnDisable()
    {
        Active.Remove(this);
    }

    public static Bullet Fire(Vector3 origin, Vector3 direction, GameObject owner, int teamId,
        int damage, float speed, float range, Color color, float scale = 0.25f, GameObject visualPrefab = null,
        int burstDamage = 0, float burstRadius = 0f, float distanceBonus = 0f)
    {
        var go = new GameObject("Bullet");
        go.transform.position = origin;
        go.transform.rotation = Quaternion.LookRotation(direction);

        if (visualPrefab != null)
        {
            GameObject visual = Instantiate(visualPrefab, go.transform);
            visual.name = "Visual";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one * 0.65f;
            foreach (Collider col in visual.GetComponentsInChildren<Collider>(true))
                Destroy(col);
            foreach (Renderer rend in visual.GetComponentsInChildren<Renderer>(true))
            {
                Material src = rend.sharedMaterial;
                if (src == null || src.shader == null || !src.shader.name.Contains("Universal Render Pipeline"))
                {
                    Material mat = MapBuilder.CreateMaterial(MapManager.SharedBaseMaterial, color, "BulletProp");
                    if (src != null && src.mainTexture != null) mat.SetTexture("_BaseMap", src.mainTexture);
                    rend.sharedMaterial = mat;
                }
            }
        }
        else
        {
            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(visual.GetComponent<Collider>());
            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = Vector3.one * scale;

            var rend = visual.GetComponent<Renderer>();
            if (MapManager.SharedBaseMaterial != null)
                rend.sharedMaterial = MapManager.SharedBaseMaterial;

            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, color);
            block.SetColor(ColorId, color);
            rend.SetPropertyBlock(block);
        }

        var bullet = go.AddComponent<Bullet>();
        bullet.Serial = ++nextSerial;
        bullet.owner = owner;
        if (owner != null && owner.TryGetComponent(out PlayerIdentity fighter))
        {
            bullet.attacker = fighter.DamageOwner;
            bullet.summonedSource = fighter.IsSummoned;
        }
        bullet.shooter = owner != null ? owner.GetComponent<Shooter>() : null;
        bullet.teamId = teamId;
        bullet.damage = damage;
        bullet.burstDamage = burstDamage;
        bullet.burstRadius = burstRadius;
        bullet.distanceBonus = distanceBonus;
        bullet.speed = speed;
        bullet.range = range;
        bullet.accentColor = color;
        return bullet;
    }

    public static HitKind Classify(Collider col, int teamId, GameObject owner)
    {
        if (col.isTrigger) return HitKind.Ignore;

        TileZone zone;
        if (col.TryGetComponent(out zone))
            return zone.type == Tile.Water ? HitKind.Ignore : HitKind.Block;

        LootCrate crate = col.GetComponentInParent<LootCrate>();
        if (crate != null && !crate.IsBroken) return HitKind.Enemy;

        PlayerIdentity victim = col.GetComponentInParent<PlayerIdentity>();
        if (victim == null) return HitKind.Block;
        if (victim.gameObject == owner || victim.teamId == teamId) return HitKind.Ignore;

        Health health;
        if (victim.TryGetComponent(out health) && health.IsDead) return HitKind.Ignore;
        return HitKind.Enemy;
    }

    void Update()
    {
        if (Time.timeScale <= 0f) return;
        if (summonedSource && (owner == null || !owner.activeInHierarchy || attacker == null
            || (attacker.TryGetComponent(out Health ownerHealth) && ownerHealth.IsDead)))
        {
            Destroy(gameObject);
            return;
        }

        float step = Mathf.Min(speed * Time.deltaTime, Remaining);
        Vector3 direction = transform.forward;

        int count = Physics.SphereCastNonAlloc(transform.position, radius, direction, Buffer, step,
            ~0, QueryTriggerInteraction.Ignore);
        if (count > 1) System.Array.Sort(Buffer, 0, count, DistanceOrder);

        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = Buffer[i];
            HitKind kind = Classify(hit.collider, teamId, owner);
            if (kind == HitKind.Ignore) continue;

            if (kind == HitKind.Enemy)
            {
                int hitDamage = DamageAtDistance(damage, distanceBonus, travelled + hit.distance, range);
                Health health = hit.collider.GetComponentInParent<Health>();
                if (health != null)
                {
                    Vector3 attackOrigin = health.transform.position - direction;
                    int hpLost = health.TakeDamage(hitDamage, true, attacker, DamageKind.Direct, attackOrigin);
                    if (shooter != null && (!health.TryGetComponent(out PlayerIdentity victim) || !victim.IsSummoned))
                        shooter.NotifyEnemyHit();
                    if (hpLost > 0 && burstDamage > 0)
                        HeroAbilities.Burst(hit.point, burstRadius, burstDamage, attacker, teamId, health);
                }
                else
                {
                    LootCrate crate = hit.collider.GetComponentInParent<LootCrate>();
                    if (crate != null) crate.TakeDamage(hitDamage, attacker);
                }
            }

            BattleVfx.BulletHit(hit.point, accentColor);
            Destroy(gameObject);
            return;
        }

        transform.position += direction * step;
        travelled += step;
        if (travelled >= range) Destroy(gameObject);
    }

    internal static int DamageAtDistance(int damage, float bonus, float distance, float maxRange)
    {
        if (bonus <= 0f || maxRange <= 0f) return damage;
        return Mathf.RoundToInt(damage * (1f + bonus * Mathf.Clamp01(distance / maxRange)));
    }

}
