using UnityEngine;

public class Health : MonoBehaviour
{
    public int maxHp = 3000;
    public int currentHp;
    public bool respawnOnDeath = true;

    private Vector3 _spawnPos;
    private Transform _hpBarFill;
    private Transform _hpBarRoot;
    private Camera _cam;

    void Start()
    {
        currentHp = maxHp;
        _spawnPos = transform.position;
        _cam = Camera.main;
        CreateHealthBar();
    }

    void LateUpdate()
    {
        if (_hpBarRoot != null && _cam != null)
        {
            _hpBarRoot.rotation = _cam.transform.rotation;
            bool visible = GetComponentInChildren<Renderer>().enabled;
            _hpBarRoot.gameObject.SetActive(visible);
        }
    }

    public void TakeDamage(int damage)
    {
        currentHp -= damage;

        if (TryGetComponent(out BushStealth stealth))
            stealth.RevealTemporarily(1.5f);

        UpdateBar();

        if (currentHp <= 0)
        {
            if (respawnOnDeath)
            {
                currentHp = maxHp;
                transform.position = _spawnPos;
                UpdateBar();
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }

    void CreateHealthBar()
    {
        _hpBarRoot = new GameObject("HPBar").transform;
        _hpBarRoot.SetParent(transform);
        _hpBarRoot.localPosition = new Vector3(0f, 2.3f, 0f);

        GameObject bg = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(bg.GetComponent<Collider>());
        bg.transform.SetParent(_hpBarRoot);
        bg.transform.localPosition = Vector3.zero;
        bg.transform.localScale = new Vector3(1.2f, 0.14f, 0.05f);
        bg.GetComponent<Renderer>().material.color = Color.black;

        GameObject fill = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(fill.GetComponent<Collider>());
        fill.transform.SetParent(_hpBarRoot);
        fill.transform.localPosition = new Vector3(0f, 0f, -0.02f);
        fill.transform.localScale = new Vector3(1.14f, 0.1f, 0.05f);
        fill.GetComponent<Renderer>().material.color = new Color(0.9f, 0.2f, 0.2f);
        _hpBarFill = fill.transform;
    }

    void UpdateBar()
    {
        if (_hpBarFill == null) return;
        float ratio = Mathf.Clamp01((float)currentHp / maxHp);
        _hpBarFill.localScale = new Vector3(1.14f * ratio, 0.1f, 0.05f);
        _hpBarFill.localPosition = new Vector3(-(1.14f * (1f - ratio)) * 0.5f, 0f, -0.02f);
    }
}
