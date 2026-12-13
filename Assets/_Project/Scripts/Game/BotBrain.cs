using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(PlayerIdentity))]
public class BotBrain : MonoBehaviour
{
    public float moveSpeed = 4.5f;
    public float turnSpeed = 10f;
    public float detectRange = 12f;
    public float stopDistance = 5f;
    public float chaseRepathInterval = 0.3f;
    public float roamRepathInterval = 6f;
    public float arriveDistance = 0.8f;

    CharacterController controller;
    NavMeshAgent agent;
    PlayerIdentity identity;
    Health health;
    PlayerIdentity target;
    float repathTimer;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        agent = GetComponent<NavMeshAgent>();
        identity = GetComponent<PlayerIdentity>();

        agent.updatePosition = false;
        agent.updateRotation = false;
        agent.speed = moveSpeed;
        agent.acceleration = 40f;
        agent.radius = controller.radius;
        agent.height = controller.height;
    }

    void Start()
    {
        health = GetComponent<Health>();
    }

    void Update()
    {
        if (health != null && health.IsDead) return;
        if (!MapNavMesh.Ready) return;
        if (!EnsureAgent()) return;

        repathTimer -= Time.deltaTime;
        target = FindTarget();
        bool facingTarget = false;

        if (target != null)
        {
            Vector3 toTarget = target.transform.position - transform.position;
            toTarget.y = 0f;

            if (toTarget.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(toTarget), turnSpeed * Time.deltaTime);
                facingTarget = true;
            }

            if (toTarget.magnitude > stopDistance)
            {
                if (repathTimer <= 0f)
                {
                    agent.SetDestination(target.transform.position);
                    repathTimer = chaseRepathInterval;
                }
            }
            else
            {
                agent.ResetPath();
            }
        }
        else
        {
            Roam();
        }

        Move(!facingTarget);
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
            if (MapNavMesh.TryRandomPoint(out point)) agent.SetDestination(point);
            repathTimer = roamRepathInterval;
        }
    }

    void Move(bool faceMoveDirection)
    {
        Vector3 velocity = agent.desiredVelocity;
        velocity.y = 0f;

        if (velocity.sqrMagnitude > 0.05f)
        {
            Vector3 direction = velocity.normalized;
            controller.Move(direction * (moveSpeed * Time.deltaTime));

            if (faceMoveDirection)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);
        }

        agent.nextPosition = transform.position;
    }

    PlayerIdentity FindTarget()
    {
        PlayerIdentity best = null;
        float bestSqr = detectRange * detectRange;

        foreach (PlayerIdentity other in PlayerIdentity.All)
        {
            if (other == identity || !identity.IsEnemyOf(other)) continue;
            if (other.TryGetComponent(out Health otherHealth) && otherHealth.IsDead) continue;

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
