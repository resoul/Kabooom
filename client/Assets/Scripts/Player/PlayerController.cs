using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 6f;
    public GameObject bulletPrefab;
    public LayerMask groundLayer;

    private CharacterController _controller;
    private Camera _cam;

    void Start()
    {
        _controller = GetComponent<CharacterController>();
        _cam = Camera.main;
    }

    void Update()
    {
        Move();
        Aim();

        if (Input.GetMouseButtonDown(0))
            Shoot();
    }

    void Move()
    {
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector3 dir = new Vector3(h, 0f, v).normalized;
        _controller.Move(dir * (moveSpeed * Time.deltaTime));
    }

    void Aim()
    {
        Ray ray = _cam.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit, 100f, groundLayer))
        {
            Vector3 lookTarget = new Vector3(hit.point.x, transform.position.y, hit.point.z);
            transform.LookAt(lookTarget);
        }
    }

    void Shoot()
    {
        Vector3 spawnPos = transform.position + Vector3.up * 0.9f + transform.forward * 0.7f;
        GameObject b = Instantiate(bulletPrefab, spawnPos, transform.rotation);
        if (b.TryGetComponent(out Bullet bullet))
            bullet.owner = gameObject;

        if (TryGetComponent(out BushStealth stealth))
            stealth.RevealTemporarily(1.5f);
    }
}