using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public enum DamageKind
{
    Direct,
    Secondary
}

public sealed class HeroAbilities : MonoBehaviour
{
    static readonly Color WarningColor = new Color(1f, 0.37f, 0.12f);
    readonly HashSet<System.Guid> dashHits = new HashSet<System.Guid>();

    PlayerIdentity identity;
    CharacterController controller;
    NavMeshAgent agent;
    Shooter shooter;
    Health health;
    GrassStealth stealth;
    MapManager map;
    HeroAbilityDefinition active;
    HeroPassiveDefinition passive;
    Coroutine cast;
    LineRenderer marker;
    Material markerMaterial;
    int shots;
    bool windingUp;
    bool matchEnded;
    bool wasInGrass;
    double sprintEndsAt;
    AreaSuperBarrage arrowRain;
    GameObject firstSkeleton;
    GameObject secondSkeleton;

    public bool IsCasting => cast != null;
    public bool LocksMovement => IsCasting && !active.AimsAtGround
        && ((!active.ReleasesSmoke && !active.SummonsSkeletons) || windingUp);
    public bool LocksActions => LocksMovement || windingUp;
    public float MoveSpeedMultiplier => Time.timeAsDouble < sprintEndsAt ? 1f + passive.moveSpeedBonus : 1f;
    internal float ProjectileDistanceBonus => passive != null && passive.kind == HeroPassiveKind.LongShot
        ? Mathf.Clamp01(passive.maxDamageBonus) : 0f;
    internal bool HasLivingSummons => firstSkeleton != null || secondSkeleton != null;

    internal void Configure(PlayerIdentity owner, HeroDefinition hero)
    {
        identity = owner;
        active = hero.activeAbility;
        passive = hero.passiveAbility;
        controller = GetComponent<CharacterController>();
        agent = GetComponent<NavMeshAgent>();
        shooter = GetComponent<Shooter>();
        health = GetComponent<Health>();
        stealth = GetComponent<GrassStealth>();
        if (active != null && active.ReleasesSmoke && stealth == null)
            stealth = gameObject.AddComponent<GrassStealth>();
        wasInGrass = MapQuery.IsGrass(transform.position);
        map = FindAnyObjectByType<MapManager>();
        if (passive != null && passive.kind == HeroPassiveKind.SoulHarvest)
            Health.Killed += HealOnKill;
    }

    void Update()
    {
        if (!matchEnded && map != null && (map.Result != null || !map.isActiveAndEnabled))
        {
            matchEnded = true;
            ResetLife();
        }

        if (!matchEnded && Time.timeScale > 0f && (health == null || !health.IsDead)
            && passive != null && passive.kind == HeroPassiveKind.GrassSprint)
        {
            bool inGrass = MapQuery.IsGrass(transform.position);
            if (wasInGrass && !inGrass && Time.timeAsDouble >= sprintEndsAt)
                sprintEndsAt = Time.timeAsDouble + passive.moveSpeedBonusSeconds;
            wasInGrass = inGrass;
        }
    }

    void OnEnable()
    {
        if (passive == null || passive.kind != HeroPassiveKind.SoulHarvest) return;
        Health.Killed -= HealOnKill;
        Health.Killed += HealOnKill;
    }

    void OnDisable()
    {
        Health.Killed -= HealOnKill;
        ResetLife();
    }

    void HealOnKill(PlayerIdentity victim, PlayerIdentity killer)
    {
        if (killer == identity && identity.IsEnemyOf(victim) && !victim.IsSummoned
            && health != null && !health.IsDead && !matchEnded)
            health.Heal(passive.killHeal);
    }

    internal void ResetLife()
    {
        if (cast != null) StopCoroutine(cast);
        cast = null;
        windingUp = false;
        ClearMarker();
        if (arrowRain != null) Destroy(arrowRain.gameObject);
        arrowRain = null;
        ClearSkeletons();
        if (active != null && active.ReleasesSmoke && stealth != null) stealth.ClearSmoke();
        shots = 0;
        sprintEndsAt = 0d;
        wasInGrass = MapQuery.IsGrass(transform.position);
    }

    internal HeroPassiveDefinition CountNormalShot()
    {
        if (passive == null || passive.kind != HeroPassiveKind.ChargedShot) return null;

        if (++shots < Mathf.Max(1, passive.shotInterval)) return null;
        shots = 0;
        return passive;
    }

    internal int NormalAttackDamage(int baseDamage, Health health)
    {
        if (passive == null || passive.kind != HeroPassiveKind.BloodFury || health == null || health.maxHp <= 0)
            return baseDamage;

        float missingHealth = 1f - Mathf.Clamp01((float)health.currentHp / health.maxHp);
        return Mathf.RoundToInt(baseDamage * (1f + missingHealth * Mathf.Clamp01(passive.maxDamageBonus)));
    }

    internal int ReduceDamage(int damage, PlayerIdentity attacker, DamageKind kind, Vector3? sourcePoint)
    {
        if (passive == null || passive.kind != HeroPassiveKind.FrontGuard || kind != DamageKind.Direct
            || ReferenceEquals(attacker, null) || identity.teamId == attacker.teamId
            || (attacker == null && !sourcePoint.HasValue))
            return damage;

        Vector3 offset = FlatOffset(transform.position, sourcePoint ?? attacker.transform.position);
        if (offset.sqrMagnitude <= 0.0001f) return damage;

        float minimumDot = Mathf.Cos(passive.guardAngle * 0.5f * Mathf.Deg2Rad);
        return Vector3.Dot(transform.forward, offset.normalized) >= minimumDot
            ? Mathf.Max(1, Mathf.RoundToInt(damage * Mathf.Clamp01(passive.damageMultiplier)))
            : damage;
    }

    internal int MeleeDamageAgainst(int damage, PlayerIdentity target)
    {
        if (passive == null || passive.kind != HeroPassiveKind.Backstab) return damage;

        Vector3 towardAttacker = FlatOffset(target.transform.position, transform.position);
        if (towardAttacker.sqrMagnitude <= 0.0001f) return damage;

        float rearDot = Mathf.Cos(passive.rearAngle * 0.5f * Mathf.Deg2Rad);
        return Vector3.Dot(-target.transform.forward, towardAttacker.normalized) >= rearDot
            ? Mathf.RoundToInt(damage * (1f + passive.maxDamageBonus))
            : damage;
    }

    internal PlayerIdentity FindLeapTarget(Vector3 direction)
    {
        direction.y = 0f;
        Vector3 aim = direction.normalized;
        PlayerIdentity best = null;
        float bestDot = 0.7071f;
        float bestDistance = float.MaxValue;
        foreach (PlayerIdentity other in PlayerIdentity.All)
        {
            if (!CanTargetLeap(other)) continue;

            Vector3 offset = FlatOffset(transform.position, other.transform.position);
            float alignment = Vector3.Dot(aim, offset.normalized);
            if (alignment < bestDot || (alignment == bestDot && offset.sqrMagnitude >= bestDistance)) continue;

            best = other;
            bestDot = alignment;
            bestDistance = offset.sqrMagnitude;
        }
        return best;
    }

    bool CanTargetLeap(PlayerIdentity target)
    {
        return identity.IsEnemyOf(target)
            && FlatOffset(transform.position, target.transform.position).sqrMagnitude <= active.range * active.range
            && target.TryGetComponent(out Health health) && !health.IsDead
            && (!target.TryGetComponent(out GrassStealth stealth) || stealth.IsVisibleTo(identity))
            && !CoverBetween(transform.position, target.transform.position)
            && shooter.HasLineOfFire(target);
    }

    internal bool TryGetLeapLanding(PlayerIdentity target, out Vector3 landing)
    {
        landing = transform.position;
        if (controller == null || !controller.enabled || !CanTargetLeap(target)) return false;

        Vector3 targetPoint = target.transform.position;
        landing = targetPoint - target.transform.forward * active.landingOffset;
        if (!Physics.Raycast(landing + Vector3.up * 0.5f, Vector3.down, out RaycastHit floor,
                1f, ~0, QueryTriggerInteraction.Ignore) || floor.normal.y < 0.7f
            || floor.collider.GetComponentInParent<PlayerIdentity>() != null) return false;
        landing.y = floor.point.y;

        bool needsNavMesh = MapNavMesh.Ready || (agent != null && agent.isActiveAndEnabled);
        if (needsNavMesh && (!NavMesh.SamplePosition(landing, out NavMeshHit navPoint, 0.12f, NavMesh.AllAreas)
                || FlatOffset(landing, navPoint.position).sqrMagnitude > 0.0025f)) return false;

        if (MapQuery.Grid != null && (!MapQuery.TryGetCell(landing, out int x, out int y)
            || MapGrid.BlocksMovement(MapQuery.Grid.Get(x, y)))) return false;
        if (CoverBetween(targetPoint, landing)) return false;

        float radius = controller.radius;
        float segment = Mathf.Max(0f, controller.height * 0.5f - radius);
        Vector3 center = landing + transform.TransformVector(controller.center) + Vector3.up * 0.03f;
        foreach (Collider overlap in Physics.OverlapCapsule(center - Vector3.up * segment,
            center + Vector3.up * segment, radius, ~0, QueryTriggerInteraction.Ignore))
        {
            if (overlap == floor.collider || overlap.transform.IsChildOf(transform)) continue;
            return false;
        }
        return true;
    }

    internal void BeginLeap(PlayerIdentity target, Vector3 landing, System.Action onLanded)
    {
        CreateMarker(landing);
        windingUp = true;
        cast = StartCoroutine(Leap(target, landing, onLanded));
    }

    IEnumerator Leap(PlayerIdentity target, Vector3 markedLanding, System.Action onLanded)
    {
        yield return new WaitForSeconds(active.windup);

        // Keep the landing within the marked area if the target turns or moves.
        if (TryGetLeapLanding(target, out Vector3 landing)
            && FlatOffset(markedLanding, landing).sqrMagnitude <= active.radius * active.radius)
        {
            if (agent != null && agent.isActiveAndEnabled)
            {
                if (agent.Warp(landing))
                {
                    agent.ResetPath();
                    transform.position = landing;
                    FinishLeap(target, onLanded);
                }
            }
            else
            {
                controller.enabled = false;
                transform.position = landing;
                controller.enabled = true;
                FinishLeap(target, onLanded);
            }
        }

        windingUp = false;
        ClearMarker();
        cast = null;
    }

    void FinishLeap(PlayerIdentity target, System.Action onLanded)
    {
        transform.rotation = Quaternion.LookRotation(FlatOffset(transform.position, target.transform.position));
        Physics.SyncTransforms();
        onLanded();
    }

    internal bool TryResolveAim(Vector3 requestedPoint, out Vector3 point)
    {
        Vector3 origin = transform.position;
        if (active.CentersOnCaster)
        {
            point = origin;
            return true;
        }

        Vector3 offset = FlatOffset(origin, requestedPoint);
        point = origin + Vector3.ClampMagnitude(offset, active.range);
        if (active.AimsAtGround)
            return !CoverBetween(origin, point);

        if (offset.sqrMagnitude < 0.0001f || controller == null || !controller.enabled)
            return false;

        Vector3 direction = offset.normalized;
        float reach = Reach(controller, agent, direction, active.range);
        point = origin + direction * reach;
        return reach >= 0.15f;
    }

    internal void BeginCast(Vector3 point, int weaponDamage)
    {
        CreateMarker(point);
        windingUp = true;
        cast = StartCoroutine(ResolveCast(point, weaponDamage));
    }

    internal bool TryBeginSummon(System.Action onSpawned)
    {
        if (HasLivingSummons || !SkeletonSummon.TryFindPair(transform.position, active.radius, out _, out _))
            return false;

        CreateMarker(transform.position);
        windingUp = true;
        cast = StartCoroutine(Summon(onSpawned));
        return true;
    }

    IEnumerator Summon(System.Action onSpawned)
    {
        yield return new WaitForSeconds(active.windup);
        windingUp = false;
        ClearMarker();

        if (SkeletonSummon.TryFindPair(transform.position, active.radius, out Vector3 first, out Vector3 second))
        {
            int damage = Mathf.RoundToInt(shooter.damage * active.damageMultiplier);
            firstSkeleton = SkeletonSummon.Spawn(first, identity, active, damage, shooter.bulletColor);
            secondSkeleton = SkeletonSummon.Spawn(second, identity, active, damage, shooter.bulletColor);
            onSpawned();
            yield return new WaitForSeconds(active.duration);
            ClearSkeletons();
        }

        cast = null;
    }

    void ClearSkeletons()
    {
        if (firstSkeleton != null) Destroy(firstSkeleton);
        if (secondSkeleton != null) Destroy(secondSkeleton);
        firstSkeleton = secondSkeleton = null;
    }

    IEnumerator ResolveCast(Vector3 point, int weaponDamage)
    {
        yield return new WaitForSeconds(active.windup);
        windingUp = false;
        ClearMarker();

        int impactDamage = Mathf.RoundToInt(weaponDamage * active.damageMultiplier);
        if (active.kind == HeroAbilityKind.ArrowRain)
        {
            arrowRain = AreaSuperBarrage.Spawn(point, active.radius, active.duration, active.volleyCount,
                impactDamage, identity, shooter.superProjectilePrefab, WarningColor, respectMarkedArea: true);
        }
        else if (active.AimsAtGround)
            yield return Meteor(point, impactDamage, weaponDamage);
        else if (active.ReleasesSmoke)
            yield return Smoke(transform.position);
        else if (active.CentersOnCaster)
            yield return Spin(point, impactDamage);
        else
            yield return Dash(point, impactDamage);

        ClearMarker();
        cast = null;
    }

    IEnumerator Smoke(Vector3 center)
    {
        stealth.SetSmoke(center, active.radius);
        CreateMarker(center);
        markerMaterial.color = new Color(0.62f, 0.65f, 0.74f);
        BattleVfx.SmokeCloud(center, active.radius, active.duration).transform.SetParent(marker.transform, true);

        yield return new WaitForSeconds(active.duration);
        stealth.ClearSmoke();
    }

    IEnumerator Spin(Vector3 center, int damage)
    {
        CreateMarker(center);
        markerMaterial.color = new Color(1f, 0.57f, 0.18f);

        // Use scaled deadlines so a slow frame doesn't drop a tick or shift the remaining ones.
        int ticks = Mathf.Max(1, active.spinTicks);
        double start = Time.timeAsDouble;
        double interval = (double)active.duration / ticks;
        for (int tick = 1; tick <= ticks; tick++)
        {
            while (Time.timeScale <= 0f || Time.timeAsDouble < start + tick * interval)
                yield return null;

            Blast(center, active.radius, damage, identity, identity.teamId);
        }
    }

    IEnumerator Meteor(Vector3 point, int impactDamage, int weaponDamage)
    {
        BattleVfx.Explosion(point, WarningColor, 1.4f);
        Blast(point, active.radius, impactDamage, identity, identity.teamId);
        CreateMarker(point);
        markerMaterial.color = new Color(1f, 0.57f, 0.18f);

        int ticks = Mathf.Max(1, active.lingeringTicks);
        int tickDamage = Mathf.RoundToInt(weaponDamage * active.lingeringDamageMultiplier / ticks);
        var wait = new WaitForSeconds(active.duration / ticks);
        for (int i = 0; i < ticks; i++)
        {
            yield return wait;
            Blast(point, active.radius, tickDamage, identity, identity.teamId);
        }
    }

    IEnumerator Dash(Vector3 point, int damage)
    {
        dashHits.Clear();
        Vector3 offset = FlatOffset(transform.position, point);
        float distance = offset.magnitude;
        Vector3 direction = offset.normalized;
        float speed = distance / Mathf.Max(0.05f, active.duration);

        while (distance > 0.01f && controller.enabled)
        {
            Vector3 before = transform.position;
            float step = Mathf.Min(distance, speed * Time.deltaTime);
            if (step <= 0f)
            {
                yield return null;
                continue;
            }

            float allowed = Reach(controller, agent, direction, step);
            if (allowed <= 0.001f) break;

            controller.Move(direction * allowed);
            if (agent != null && agent.isOnNavMesh) agent.nextPosition = transform.position;

            Vector3 travelled = FlatOffset(before, transform.position);
            HitAlongDash(before, travelled, damage);
            if (travelled.sqrMagnitude < allowed * allowed * 0.75f) break;

            distance -= allowed;
            yield return null;
        }
    }

    void HitAlongDash(Vector3 origin, Vector3 travel, int damage)
    {
        float length = travel.magnitude;
        if (length <= 0.001f) return;

        Vector3 direction = travel.normalized;
        foreach (PlayerIdentity other in PlayerIdentity.All)
        {
            if (!identity.IsEnemyOf(other) || dashHits.Contains(other.FighterId)) continue;

            Vector3 offset = FlatOffset(origin, other.transform.position);
            float along = Vector3.Dot(offset, direction);
            if (along < 0f) continue;

            Vector3 nearest = origin + direction * Mathf.Min(along, length);
            if (FlatOffset(nearest, other.transform.position).sqrMagnitude > active.radius * active.radius
                || CoverBetween(nearest, other.transform.position)
                || !other.TryGetComponent(out Health health) || health.IsDead) continue;

            dashHits.Add(other.FighterId);
            int hpLost = health.TakeDamage(damage, true, identity, DamageKind.Direct, origin);
            if (hpLost > 0 && !health.IsDead)
                PushFighter(other, direction);
        }
    }

    void PushFighter(PlayerIdentity target, Vector3 direction)
    {
        if (active.knockbackDistance <= 0f
            || !target.TryGetComponent(out CharacterController body) || !body.enabled) return;

        target.TryGetComponent(out NavMeshAgent navigation);
        float distance = Reach(body, navigation, direction, active.knockbackDistance);
        if (distance <= 0f) return;

        body.Move(direction * distance);
        if (navigation != null && navigation.isOnNavMesh)
            navigation.nextPosition = target.transform.position;
    }

    static float Reach(CharacterController body, NavMeshAgent navigation, Vector3 direction, float distance)
    {
        if (distance <= 0f) return 0f;

        Transform fighter = body.transform;
        float radius = Mathf.Max(0.05f, body.radius - body.skinWidth);
        float halfLine = Mathf.Max(0f, body.height * 0.5f - radius);
        Vector3 center = fighter.TransformPoint(body.center);
        foreach (RaycastHit hit in Physics.CapsuleCastAll(center - Vector3.up * halfLine,
            center + Vector3.up * halfLine, radius, direction, distance, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.transform.IsChildOf(fighter) || hit.collider.GetComponentInParent<PlayerIdentity>() != null
                || Mathf.Abs(hit.normal.y) > 0.7f) continue;

            distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - body.skinWidth));
        }

        Vector3 origin = fighter.position;
        if (navigation != null && navigation.isOnNavMesh
            && navigation.Raycast(origin + direction * distance, out NavMeshHit edge))
            distance = Mathf.Min(distance, Mathf.Max(0f, Vector3.Dot(edge.position - origin, direction) - 0.05f));

        return distance;
    }

    internal static void Burst(Vector3 point, float radius, int damage, PlayerIdentity owner, int team, Health primary)
    {
        BattleVfx.Explosion(point, new Color(0.77f, 0.53f, 1f), 0.65f);
        Blast(point, radius, damage, owner, team, primary);
    }

    static void Blast(Vector3 point, float radius, int damage, PlayerIdentity owner, int team,
        Health primary = null)
    {
        if (damage <= 0) return;
        float radiusSquared = radius * radius;
        foreach (PlayerIdentity other in PlayerIdentity.All)
        {
            if (other.teamId == team || !other.TryGetComponent(out Health health) || health == primary
                || health.IsDead || FlatOffset(point, other.transform.position).sqrMagnitude > radiusSquared
                || CoverBetween(point, other.transform.position)) continue;

            health.TakeDamage(damage, true, owner, DamageKind.Secondary);
        }
    }

    internal static bool CoverBetween(Vector3 from, Vector3 to)
    {
        Vector3 offset = FlatOffset(from, to);
        float length = offset.magnitude;
        if (length <= 0.001f) return false;

        from.y = 0.55f;
        foreach (RaycastHit hit in Physics.RaycastAll(from, offset / length, length, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.GetComponentInParent<PlayerIdentity>() != null) continue;
            if (hit.collider.TryGetComponent(out TileZone zone) && zone.type == Tile.Water) continue;
            return true;
        }
        return false;
    }

    static Vector3 FlatOffset(Vector3 from, Vector3 to)
    {
        Vector3 offset = to - from;
        offset.y = 0f;
        return offset;
    }

    void CreateMarker(Vector3 point)
    {
        marker = new GameObject("Ability warning").AddComponent<LineRenderer>();
        markerMaterial = new Material(BattleAreaOutline.OutlineShader) { color = WarningColor };
        marker.sharedMaterial = markerMaterial;
        marker.startColor = marker.endColor = Color.white;
        marker.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        marker.receiveShadows = false;
        marker.widthMultiplier = 0.12f;

        point.y = 0.09f;
        if (active.AimsAtGround || active.CentersOnCaster || active.TargetsEnemy)
        {
            const int segments = 40;
            marker.loop = true;
            marker.positionCount = segments;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * 2f * Mathf.PI / segments;
                marker.SetPosition(i, point + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * active.radius);
            }
        }
        else
        {
            Vector3 origin = transform.position;
            origin.y = point.y;
            Vector3 side = Vector3.Cross(Vector3.up, (point - origin).normalized) * active.radius;
            marker.loop = true;
            marker.positionCount = 4;
            marker.SetPositions(new[] { origin - side, origin + side, point + side, point - side });
        }
    }

    void ClearMarker()
    {
        if (marker != null)
        {
            marker.enabled = false;
            Destroy(marker.gameObject);
        }
        if (markerMaterial != null) Destroy(markerMaterial);
        marker = null;
        markerMaterial = null;
    }
}
