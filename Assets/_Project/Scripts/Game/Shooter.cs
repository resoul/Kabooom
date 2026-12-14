using UnityEngine;

[RequireComponent(typeof(PlayerIdentity))]
public class Shooter : MonoBehaviour
{
    static readonly RaycastHit[] LineBuffer = new RaycastHit[16];

    public int damage = 600;
    public float fireCooldown = 0.9f;
    public float bulletSpeed = 18f;
    public float range = 10f;
    public float muzzleHeight = 0.5f;
    public float muzzleForward = 0.45f;
    public Color bulletColor = Color.yellow;

    PlayerIdentity identity;
    Health health;
    GrassStealth stealth;
    float cooldownTimer;

    public bool Ready
    {
        get { return cooldownTimer <= 0f; }
    }

    void Awake()
    {
        identity = GetComponent<PlayerIdentity>();
    }

    void Start()
    {
        health = GetComponent<Health>();
        stealth = GetComponent<GrassStealth>();
    }

    void Update()
    {
        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;
    }

    public bool TryShoot(Vector3 direction)
    {
        if (Time.timeScale <= 0f) return false;
        if (cooldownTimer > 0f) return false;
        if (health != null && health.IsDead) return false;

        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) return false;
        direction.Normalize();

        transform.rotation = Quaternion.LookRotation(direction);
        Vector3 origin = transform.position + Vector3.up * muzzleHeight + direction * muzzleForward;
        Bullet.Fire(origin, direction, gameObject, identity.teamId, damage, bulletSpeed, range, bulletColor);

        cooldownTimer = fireCooldown;
        if (stealth != null) stealth.RevealAfterAction();
        return true;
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
