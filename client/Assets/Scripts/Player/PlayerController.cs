using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 6f;
    public GameObject bulletPrefab;
    public LayerMask groundLayer;

    private CharacterController _controller;
    private Camera _cam;
    private Animator _anim;
    private Transform _model;
    private Health _health;

    void Start()
    {
        _controller = GetComponent<CharacterController>();
        _cam = Camera.main;
        _anim = GetComponentInChildren<Animator>();
        _health = GetComponent<Health>();
        if (transform.childCount > 0)
            _model = transform.GetChild(0);
    }

    void Update()
    {
        if (_health != null && _health.IsDead) return;

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector3 moveDir = new Vector3(h, 0f, v).normalized;
        bool isMoving = moveDir.sqrMagnitude > 0.01f;

        if (isMoving)
            _controller.Move(moveDir * (moveSpeed * Time.deltaTime));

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

        Ray ray = _cam.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit, 100f, groundLayer))
        {
            Vector3 lookPos = new Vector3(hit.point.x, transform.position.y, hit.point.z);
            transform.LookAt(lookPos);
        }

        if (Input.GetMouseButtonDown(0))
            Shoot();

        if (Input.GetKeyDown(KeyCode.E) && _anim != null)
            _anim.SetTrigger("emote");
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
