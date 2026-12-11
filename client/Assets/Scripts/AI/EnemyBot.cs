using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class EnemyBot : MonoBehaviour
{
    public float moveSpeed = 4.5f;
    public float detectRange = 10f;
    public float fireCooldown = 1.4f;
    public GameObject bulletPrefab;

    private CharacterController _controller;
    private Transform _player;
    private Vector3 _patrolTarget;
    private float _fireTimer;
    private float _repathTimer;
    private Animator _anim;
    private Transform _model;
    private Health _health;

    void Start()
    {
        _controller = GetComponent<CharacterController>();
        _anim = GetComponentInChildren<Animator>();
        _health = GetComponent<Health>();
        if (transform.childCount > 0)
            _model = transform.GetChild(0);

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) _player = p.transform;
        PickNewPatrolPoint();
    }

    void Update()
    {
        if (_health != null && _health.IsDead)
        {
            if (_model != null) _model.localRotation = Quaternion.identity;
            return;
        }

        _fireTimer -= Time.deltaTime;
        _repathTimer -= Time.deltaTime;

        bool canSeePlayer = CanSeePlayer();
        bool isMoving = false;

        if (canSeePlayer)
        {
            Vector3 lookPos = new Vector3(_player.position.x, transform.position.y, _player.position.z);
            transform.LookAt(lookPos);

            float dist = Vector3.Distance(transform.position, _player.position);
            if (dist > 6f)
            {
                _controller.Move(transform.forward * (moveSpeed * Time.deltaTime));
                isMoving = true;
            }

            if (_fireTimer <= 0f)
            {
                Shoot();
                _fireTimer = fireCooldown;
            }
        }
        else
        {
            isMoving = Patrol();
        }

        if (_anim != null)
            _anim.SetBool("isMoving", isMoving);

        if (_model != null)
        {
            if (isMoving)
            {
                float tilt = Mathf.Sin(Time.time * 16f) * 8f;
                _model.localRotation = Quaternion.Euler(0f, 0f, tilt);
            }
            else
            {
                _model.localRotation = Quaternion.Lerp(_model.localRotation, Quaternion.identity, 10f * Time.deltaTime);
            }
        }
    }

    bool CanSeePlayer()
    {
        if (_player == null) return false;
        if (_player.TryGetComponent(out Health playerHealth) && playerHealth.IsDead)
            return false;

        float dist = Vector3.Distance(transform.position, _player.position);
        if (dist > detectRange) return false;

        if (_player.TryGetComponent(out BushStealth playerStealth))
        {
            if (playerStealth.IsHidden && dist > playerStealth.revealRadius)
                return false;
        }

        Vector3 origin = transform.position + Vector3.up * 0.9f;
        Vector3 dir = (_player.position - transform.position).normalized;
        if (Physics.Raycast(origin, dir, out RaycastHit hit, dist))
        {
            if (!hit.collider.CompareTag("Player") && !hit.collider.isTrigger)
                return false;
        }

        return true;
    }

    bool Patrol()
    {
        Vector3 dir = (_patrolTarget - transform.position);
        dir.y = 0f;

        if (dir.magnitude < 0.8f || _repathTimer <= 0f)
        {
            PickNewPatrolPoint();
            return false;
        }

        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 8f * Time.deltaTime);
        _controller.Move(dir.normalized * (moveSpeed * Time.deltaTime));
        return true;
    }

    void PickNewPatrolPoint()
    {
        _patrolTarget = new Vector3(Random.Range(-7f, 7f), 0f, Random.Range(-9f, 9f));
        _repathTimer = 3.5f;
    }

    void Shoot()
    {
        Vector3 spawnPos = transform.position + Vector3.up * 0.9f + transform.forward * 0.7f;
        GameObject b = Instantiate(bulletPrefab, spawnPos, transform.rotation);
        if (b.TryGetComponent(out Bullet bullet))
            bullet.owner = gameObject;

        if (_anim != null)
            _anim.SetTrigger("shoot");

        if (TryGetComponent(out BushStealth stealth))
            stealth.RevealTemporarily(1.5f);
    }

    public void OnModelChanged()
    {
        _anim = GetComponentInChildren<Animator>();
        if (transform.childCount > 0) _model = transform.GetChild(transform.childCount - 1);
    }
}
