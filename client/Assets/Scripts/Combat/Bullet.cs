using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float speed = 18f;
    public float maxRange = 10f;
    public int damage = 600;
    [HideInInspector] public GameObject owner;

    private Vector3 _startPos;

    void Start() => _startPos = transform.position;

    void Update()
    {
        transform.position += transform.forward * (speed * Time.deltaTime);
        if (Vector3.Distance(_startPos, transform.position) >= maxRange)
            Destroy(gameObject);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.isTrigger || other.gameObject == owner)
            return;

        if (other.TryGetComponent(out Health targetHealth))
            targetHealth.TakeDamage(damage);

        Destroy(gameObject);
    }
}
