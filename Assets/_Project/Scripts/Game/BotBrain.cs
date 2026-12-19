using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(PlayerIdentity))]
public class BotBrain : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 4.5f;
    public float turnSpeed = 10f;
    public float arriveDistance = 0.8f;
    public float chaseRepathInterval = 0.3f;
    public float roamRepathInterval = 6f;

    [Header("Combat")]
    public float detectRange = 12f;
    public float stopDistance = 5f;
    public float chaseResumeBuffer = 1.5f;
    public float aimErrorDegrees = 6f;
    public Vector2 strafeInterval = new Vector2(0.6f, 1.6f);

    [Header("Dodging")]
    [Range(0f, 1f)] public float dodgeChance = 0.6f;
    public float dodgeLookAhead = 7f;
    public float dodgeDuration = 0.3f;

    CharacterController controller;
    NavMeshAgent agent;
    PlayerIdentity identity;
    Health health;
    Shooter shooter;
    Animator anim;
    PlayerIdentity target;
    Vector3 lastPos;
    float repathTimer;
    bool wasDead;
    bool strafing;
    float strafeSign = 1f;
    float strafeTimer;
    Vector3 dodgeDirection;
    float dodgeTimer;
    int reactSeed;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        agent = GetComponent<NavMeshAgent>();
        identity = GetComponent<PlayerIdentity>();
        reactSeed = Random.Range(1, int.MaxValue);

        agent.updatePosition = false;
        agent.updateRotation = false;
        agent.speed = moveSpeed;
        agent.acceleration = 40f;
        agent.radius = controller.radius;
        agent.height = controller.height;
    }

    void Start()
    {
        agent.speed = moveSpeed;
        health = GetComponent<Health>();
        shooter = GetComponent<Shooter>();
        anim = GetComponentInChildren<Animator>();
        lastPos = transform.position;
    }

    void LateUpdate()
    {
        if (anim == null || !anim.isInitialized || anim.runtimeAnimatorController == null) return;
        float dt = Time.deltaTime;
        float moved = dt > 0f ? new Vector3(transform.position.x - lastPos.x, 0f, transform.position.z - lastPos.z).magnitude / dt : 0f;
        lastPos = transform.position;
        bool dead = health != null && health.IsDead;
        anim.SetFloat("Speed", !dead && moveSpeed > 0f ? Mathf.Clamp01(moved / moveSpeed) : 0f);
    }

    void Update()
    {
        if (Time.timeScale <= 0f) return;
        if (identity.IsSummoned && (identity.Summoner == null
            || (identity.Summoner.TryGetComponent(out Health summoner) && summoner.IsDead))) return;
        if (health != null && health.IsDead)
        {
            wasDead = true;
            return;
        }

        if (!MapNavMesh.Ready) return;
        if (!EnsureAgent()) return;
        agent.speed = CurrentMoveSpeed;
        if (shooter != null && shooter.AbilityLocksMovement) return;

        if (wasDead)
        {
            wasDead = false;
            strafing = false;
            dodgeTimer = 0f;
            agent.Warp(transform.position);
            agent.ResetPath();
        }

        repathTimer -= Time.deltaTime;

        ZoneController zone = ZoneController.Instance;
        bool zoneActive = zone != null && zone.IsActive;

        if (zoneActive && !zone.IsInside(transform.position, 1f))
        {
            strafing = false;
            ReturnToZone(zone);
            Move(true);
            return;
        }

        Vector3 dodge = GetDodgeDirection();
        target = FindTarget(zoneActive ? zone : null);

        if (target == null)
        {
            strafing = false;
            if (dodge != Vector3.zero)
            {
                MoveDirect(dodge);
            }
            else
            {
                Roam();
                Move(true);
            }
            return;
        }

        Vector3 toTarget = target.transform.position - transform.position;
        toTarget.y = 0f;
        float distance = toTarget.magnitude;

        if (distance > 0.01f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(toTarget), turnSpeed * Time.deltaTime);
        }

        UpdateStrafeState(distance);

        if (dodge != Vector3.zero)
        {
            MoveDirect(dodge);
        }
        else if (strafing)
        {
            Strafe(toTarget, distance);
        }
        else
        {
            Chase();
            Move(false);
        }

        TryAttack();
    }

    void UpdateStrafeState(float distance)
    {
        if (strafing)
        {
            if (distance > stopDistance + chaseResumeBuffer) strafing = false;
        }
        else if (distance <= stopDistance)
        {
            strafing = true;
            strafeTimer = 0f;
            agent.ResetPath();
        }
    }

    void Chase()
    {
        if (repathTimer > 0f) return;

        agent.SetDestination(target.transform.position);
        repathTimer = chaseRepathInterval;
    }

    void Strafe(Vector3 toTarget, float distance)
    {
        strafeTimer -= Time.deltaTime;
        if (strafeTimer <= 0f)
        {
            strafeSign = Random.value < 0.5f ? -1f : 1f;
            strafeTimer = Random.Range(strafeInterval.x, strafeInterval.y);
        }

        Vector3 forward = toTarget.normalized;
        Vector3 side = Vector3.Cross(Vector3.up, forward) * strafeSign;

        Vector3 radial = Vector3.zero;
        if (distance < stopDistance * 0.7f) radial = -forward;
        else if (distance > stopDistance) radial = forward * 0.5f;

        float step = CurrentMoveSpeed * Time.deltaTime;
        float moved = MoveDirect(side + radial);

        if (moved < step * 0.3f)
        {
            strafeSign = -strafeSign;
            strafeTimer = Random.Range(strafeInterval.x, strafeInterval.y);
        }
    }

    Vector3 GetDodgeDirection()
    {
        if (dodgeTimer > 0f) dodgeTimer -= Time.deltaTime;

        float width = controller.radius + 0.25f;

        foreach (Bullet bullet in Bullet.Active)
        {
            if (bullet.TeamId == identity.teamId) continue;

            Vector3 forward = bullet.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f) continue;
            forward.Normalize();

            Vector3 relative = transform.position - bullet.transform.position;
            relative.y = 0f;

            float along = Vector3.Dot(relative, forward);
            if (along < 0f || along > dodgeLookAhead || along > bullet.Remaining) continue;

            Vector3 lateral = relative - forward * along;
            if (lateral.magnitude > width + bullet.radius) continue;
            if (!WillReactTo(bullet)) continue;

            Vector3 side = Vector3.Cross(Vector3.up, forward);
            float sign = Vector3.Dot(lateral, side) >= 0f ? 1f : -1f;
            dodgeDirection = side * sign;
            dodgeTimer = dodgeDuration;
        }

        return dodgeTimer > 0f ? dodgeDirection : Vector3.zero;
    }

    bool WillReactTo(Bullet bullet)
    {
        int hash = bullet.Serial * 73856093 ^ reactSeed * 19349663;
        return (hash & 0x7FFFFFFF) % 100 < (int)(dodgeChance * 100f);
    }

    float MoveDirect(Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.0001f) return 0f;

        Vector3 before = transform.position;
        controller.Move(direction.normalized * (CurrentMoveSpeed * Time.deltaTime));
        agent.nextPosition = transform.position;
        return (transform.position - before).magnitude;
    }

    float CurrentMoveSpeed => moveSpeed * (shooter != null ? shooter.MoveSpeedMultiplier : 1f);

    void TryAttack()
    {
        if (shooter == null || target == null) return;

        Vector3 toTarget = target.transform.position - transform.position;
        toTarget.y = 0f;
        float distance = toTarget.magnitude;
        bool canUseSuper = shooter.SuperReady && distance <= shooter.SuperReach;
        bool canShoot = shooter.Ready && distance <= shooter.range;
        if (!canUseSuper && !canShoot) return;
        if (!shooter.HasLineOfFire(target)) return;

        Quaternion error = Quaternion.Euler(0f, Random.Range(-aimErrorDegrees, aimErrorDegrees), 0f);
        if (canUseSuper)
        {
            bool usedSuper = shooter.UsesTargetedSuper ? shooter.TryUseSuperOn(target)
                : shooter.UsesGroundSuper
                ? shooter.TryUseSuperAt(target.transform.position)
                : shooter.TryUseSuper(error * toTarget);
            if (usedSuper) return;
        }

        if (canShoot) shooter.TryShoot(error * toTarget);
    }

    bool EnsureAgent()
    {
        if (!agent.enabled) agent.enabled = true;
        if (agent.isOnNavMesh) return true;

        NavMeshHit hit;
        if (NavMesh.SamplePosition(transform.position, out hit, 3f, NavMesh.AllAreas))
            agent.Warp(hit.position);

        return agent.isOnNavMesh;
    }

    void Roam()
    {
        if (agent.pathPending) return;

        bool arrived = agent.hasPath && agent.remainingDistance < arriveDistance;
        if (!agent.hasPath || arrived || repathTimer <= 0f)
        {
            Vector3 point;
            if (TryPickRoamPoint(out point)) agent.SetDestination(point);
            repathTimer = roamRepathInterval;
        }
    }

    bool TryPickRoamPoint(out Vector3 point)
    {
        ZoneController zone = ZoneController.Instance;
        if (zone != null && zone.IsActive)
        {
            for (int i = 0; i < 8; i++)
            {
                NavMeshHit hit;
                if (NavMesh.SamplePosition(zone.RandomPointInside(2f), out hit, 4f, NavMesh.AllAreas))
                {
                    point = hit.position;
                    return true;
                }
            }
        }
        return MapNavMesh.TryRandomPoint(out point);
    }

    void ReturnToZone(ZoneController zone)
    {
        if (repathTimer > 0f) return;

        NavMeshHit hit;
        if (NavMesh.SamplePosition(zone.Center3D, out hit, 6f, NavMesh.AllAreas))
            agent.SetDestination(hit.position);
        repathTimer = 1f;
    }

    void Move(bool faceMoveDirection)
    {
        Vector3 velocity = agent.desiredVelocity;
        velocity.y = 0f;

        if (velocity.sqrMagnitude > 0.05f)
        {
            Vector3 direction = velocity.normalized;
            controller.Move(direction * (CurrentMoveSpeed * Time.deltaTime));

            if (faceMoveDirection)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);
        }

        agent.nextPosition = transform.position;
    }

    PlayerIdentity FindTarget(ZoneController zone)
    {
        PlayerIdentity best = null;
        float bestSqr = detectRange * detectRange;

        foreach (PlayerIdentity other in PlayerIdentity.All)
        {
            if (other == identity || !identity.IsEnemyOf(other)) continue;

            Health otherHealth;
            if (other.TryGetComponent(out otherHealth) && otherHealth.IsDead) continue;

            GrassStealth otherStealth;
            if (other.TryGetComponent(out otherStealth) && !otherStealth.IsVisibleTo(identity)) continue;

            if (zone != null && !zone.IsInside(other.transform.position)) continue;

            float sqr = (other.transform.position - transform.position).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                best = other;
            }
        }
        return best;
    }
}
