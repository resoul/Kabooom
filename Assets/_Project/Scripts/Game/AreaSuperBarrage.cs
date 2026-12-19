using System.Collections.Generic;
using UnityEngine;

public class AreaSuperBarrage : MonoBehaviour
{
    sealed class FallingProjectile
    {
        public Transform transform;
        public Vector3 start;
        public Vector3 end;
        public float elapsed;
        public float flightTime;
        public bool isArrow;
        public bool landed;
    }

    const float ImpactRadius = 1.15f;
    const float FlightDuration = 0.28f;

    readonly List<FallingProjectile> activeProjectiles = new List<FallingProjectile>();
    readonly List<PlayerIdentity> impactTargets = new();

    PlayerIdentity attacker;
    int? attackerTeam;
    GameObject projectilePrefab;
    Color accentColor;
    Vector3 center;
    float areaRadius;
    float duration;
    int totalCount;
    int damagePerHit;
    bool respectMarkedArea;

    int spawnedCount;
    float elapsed;
    Material zoneMat;

    static Material fallbackLitMaterial;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        fallbackLitMaterial = null;
    }

    static Material GetUrpMaterial(Material source)
    {
        Material baseMat = MapManager.SharedBaseMaterial;
        if (baseMat == null)
        {
            if (fallbackLitMaterial == null)
                fallbackLitMaterial = MapBuilder.CreateMaterial(null, Color.white, "BarrageLit");
            baseMat = fallbackLitMaterial;
        }

        if (source != null && source.shader != null &&
            source.shader.name.Contains("Universal Render Pipeline"))
            return source;

        var mat = new Material(baseMat);
        if (source != null)
        {
            if (source.mainTexture != null) mat.SetTexture("_BaseMap", source.mainTexture);
            mat.SetColor("_BaseColor", source.HasProperty("_Color") ? source.color : new Color(0.22f, 0.22f, 0.26f));
        }
        return mat;
    }

    public static AreaSuperBarrage Spawn(Vector3 targetCenter, float radius, float duration, int volleyCount,
        int totalDamage, PlayerIdentity attacker, GameObject projectilePrefab, Color color, bool respectMarkedArea = false)
    {
        var go = new GameObject("AreaSuperBarrage");
        targetCenter.y = 0.04f;
        go.transform.position = targetCenter;

        var barrage = go.AddComponent<AreaSuperBarrage>();
        barrage.center = targetCenter;
        barrage.areaRadius = Mathf.Max(0.8f, radius);
        barrage.duration = Mathf.Max(0.3f, duration);
        barrage.totalCount = Mathf.Max(1, volleyCount);
        barrage.damagePerHit = Mathf.Max(50, Mathf.RoundToInt((float)totalDamage / Mathf.Max(1, volleyCount / 3)));
        barrage.attacker = attacker;
        barrage.attackerTeam = attacker != null ? attacker.teamId : (int?)null;
        barrage.projectilePrefab = projectilePrefab;
        barrage.accentColor = color;
        barrage.respectMarkedArea = respectMarkedArea;
        barrage.CreateZoneDisc();
        return barrage;
    }

    void OnDestroy()
    {
        if (zoneMat != null) Destroy(zoneMat);
        for (int i = 0; i < activeProjectiles.Count; i++)
        {
            if (activeProjectiles[i].transform != null)
                Destroy(activeProjectiles[i].transform.gameObject);
        }
    }

    void Update()
    {
        elapsed += Time.deltaTime;

        while (spawnedCount < totalCount && elapsed >= (duration * spawnedCount) / totalCount)
        {
            SpawnOne();
            spawnedCount++;
        }

        for (int i = activeProjectiles.Count - 1; i >= 0; i--)
        {
            FallingProjectile p = activeProjectiles[i];
            if (p.landed) continue;

            p.elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(p.elapsed / p.flightTime);

            Vector3 pos = Vector3.Lerp(p.start, p.end, t);
            float arc = Mathf.Sin(t * Mathf.PI) * 1.6f;
            pos.y += arc;

            if (p.transform != null)
            {
                Vector3 prev = p.transform.position;
                p.transform.position = pos;
                Vector3 delta = pos - prev;
                if (p.isArrow && delta.sqrMagnitude > 0.0001f)
                    p.transform.rotation = Quaternion.LookRotation(delta);
                else if (!p.isArrow)
                    p.transform.Rotate(240f * Time.deltaTime, 180f * Time.deltaTime, 0f);
            }

            if (t >= 1f)
            {
                p.landed = true;
                OnImpact(p.end, p.isArrow);
                if (p.transform != null)
                {
                    if (p.isArrow)
                    {
                        p.transform.SetParent(null, true);
                        Destroy(p.transform.gameObject, 0.35f);
                    }
                    else
                        Destroy(p.transform.gameObject);
                }
                activeProjectiles.RemoveAt(i);
            }
        }

        if (spawnedCount >= totalCount && activeProjectiles.Count == 0)
            Destroy(gameObject);
    }

    void SpawnOne()
    {
        Vector2 offset = Random.insideUnitCircle * (areaRadius * 0.85f);
        Vector3 end = new Vector3(center.x + offset.x, 0.1f, center.z + offset.y);
        Vector3 start = end + new Vector3(Random.Range(-1.2f, 1.2f), 6.5f, Random.Range(-1.2f, 1.2f));

        GameObject visual;
        if (projectilePrefab != null)
        {
            visual = Instantiate(projectilePrefab, start, Quaternion.identity, transform);
            visual.transform.localScale = Vector3.one * 0.7f;
            foreach (Collider col in visual.GetComponentsInChildren<Collider>(true))
                Destroy(col);
            foreach (Renderer r in visual.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterial = GetUrpMaterial(r.sharedMaterial);
        }
        else
        {
            visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(visual.GetComponent<Collider>());
            visual.transform.SetParent(transform, false);
            visual.transform.position = start;
            visual.transform.localScale = Vector3.one * 0.35f;
            if (MapManager.SharedBaseMaterial != null)
                visual.GetComponent<Renderer>().sharedMaterial = MapManager.SharedBaseMaterial;
        }

        bool isArrow = projectilePrefab != null &&
            projectilePrefab.name.IndexOf("arrow", System.StringComparison.OrdinalIgnoreCase) >= 0;

        if (projectilePrefab != null)
            visual.transform.localScale = Vector3.one * (isArrow ? 0.85f : 0.95f);

        activeProjectiles.Add(new FallingProjectile
        {
            transform = visual.transform,
            start = start,
            end = end,
            elapsed = 0f,
            flightTime = FlightDuration + Random.Range(-0.04f, 0.05f),
            isArrow = isArrow
        });
    }

    void OnImpact(Vector3 point, bool isArrow)
    {
        float maxSqr = ImpactRadius * ImpactRadius;
        // Applying damage can remove summons from the global fighter list.
        impactTargets.Clear();
        impactTargets.AddRange(PlayerIdentity.All);
        foreach (PlayerIdentity other in impactTargets)
        {
            if (other == null || !other.isActiveAndEnabled || other.teamId == attackerTeam) continue;
            if (!other.TryGetComponent(out Health health) || health.IsDead) continue;

            Vector3 d = other.transform.position - point;
            d.y = 0f;
            if (d.sqrMagnitude > maxSqr) continue;
            if (respectMarkedArea)
            {
                Vector3 fromCenter = other.transform.position - center;
                fromCenter.y = 0f;
                if (fromCenter.sqrMagnitude > areaRadius * areaRadius
                    || HeroAbilities.CoverBetween(point, other.transform.position)) continue;
            }
            health.TakeDamage(damagePerHit, true, attacker, DamageKind.Secondary);
        }

        impactTargets.Clear();

        Collider[] nearby = Physics.OverlapSphere(point, ImpactRadius, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < nearby.Length; i++)
        {
            LootCrate crate = nearby[i].GetComponentInParent<LootCrate>();
            if (crate != null && !crate.IsBroken)
                crate.TakeDamage(damagePerHit, attacker);
        }

        if (!isArrow)
            SpawnBlastRing(point);

        CameraShake.AddAt(point, isArrow ? 0.3f : 0.6f);
        BattleVfx.Explosion(point, accentColor, isArrow ? 0.65f : 1.05f);
    }

    void SpawnBlastRing(Vector3 point)
    {
        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(ring.GetComponent<Collider>());
        ring.transform.position = new Vector3(point.x, 0.06f, point.z);
        ring.transform.localScale = new Vector3(1.1f, 0.02f, 1.1f);
        var mr = ring.GetComponent<Renderer>();
        if (MapManager.SharedBaseMaterial != null)
            mr.sharedMaterial = MapManager.SharedBaseMaterial;
        var block = new MaterialPropertyBlock();
        Color ringColor = new Color(0.22f, 0.22f, 0.25f, 0.6f);
        block.SetColor("_BaseColor", ringColor);
        block.SetColor("_Color", ringColor);
        mr.SetPropertyBlock(block);
        Destroy(ring, 0.16f);
    }

    void CreateZoneDisc()
    {
        var disc = new GameObject("ZoneDisc");
        disc.transform.SetParent(transform, false);

        int segs = 28;
        var verts = new Vector3[segs + 2];
        var tris = new int[segs * 3];
        verts[0] = Vector3.zero;
        for (int i = 0; i <= segs; i++)
        {
            float a = (float)i / segs * Mathf.PI * 2f;
            verts[i + 1] = new Vector3(Mathf.Cos(a) * areaRadius, 0f, Mathf.Sin(a) * areaRadius);
            if (i < segs)
            {
                tris[i * 3] = 0;
                tris[i * 3 + 1] = i + 2;
                tris[i * 3 + 2] = i + 1;
            }
        }

        var mesh = new Mesh { vertices = verts, triangles = tris };
        mesh.RecalculateNormals();
        disc.AddComponent<MeshFilter>().sharedMesh = mesh;

        var mr = disc.AddComponent<MeshRenderer>();
        zoneMat = MapBuilder.CreateMaterial(MapManager.SharedBaseMaterial, new Color(accentColor.r, accentColor.g, accentColor.b, 0.28f), "SuperZone");
        zoneMat.SetFloat("_Surface", 1f);
        zoneMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        zoneMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        zoneMat.SetInt("_ZWrite", 0);
        zoneMat.renderQueue = 3000;
        mr.sharedMaterial = zoneMat;
        var outline = BattleAreaOutline.Create(transform, accentColor, 0.10f);
        Vector3 outlineCenter = transform.position;
        outlineCenter.y = 0.10f;
        BattleAreaOutline.Circle(outline, outlineCenter, areaRadius);
    }
}
