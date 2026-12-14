using System.Collections;
using UnityEngine;

public class Health : MonoBehaviour
{
    public static event System.Action<PlayerIdentity, PlayerIdentity> Killed;

    public int maxHp = 3000;
    public int currentHp;
    public bool respawnOnDeath = true;
    public float respawnDelay = 2.0f;

    public bool IsDead { get; private set; }

    private Vector3 _spawnPos;
    private Transform _hpBarFill;
    private Transform _hpBarRoot;
    private Camera _cam;
    private Animator _anim;
    private CharacterController _controller;

    void Start()
    {
        currentHp = maxHp;
        _spawnPos = transform.position;
        _cam = Camera.main;
        _anim = GetComponentInChildren<Animator>();
        _controller = GetComponent<CharacterController>();
        CreateHealthBar();
    }

    void LateUpdate()
    {
        if (_hpBarRoot != null && _cam != null)
        {
            _hpBarRoot.rotation = _cam.transform.rotation;

            bool hiddenInGrass = false;
            if (TryGetComponent(out GrassStealth stealth))
                hiddenInGrass = !stealth.VisibleToViewer;

            _hpBarRoot.gameObject.SetActive(!IsDead && !hiddenInGrass);
        }
    }

    public void TakeDamage(int damage, bool reveal = true, PlayerIdentity attacker = null)
    {
        if (IsDead) return;

        currentHp -= damage;

        if (reveal && TryGetComponent(out GrassStealth stealth))
            stealth.RevealTemporarily(1.5f);

        UpdateBar();

        if (currentHp <= 0)
        {
            if (Killed != null) Killed(GetComponent<PlayerIdentity>(), attacker);
            StartCoroutine(DieRoutine());
        }
    }

    IEnumerator DieRoutine()
    {
        IsDead = true;
        currentHp = 0;
        _anim = GetComponentInChildren<Animator>();

        if (_controller != null) _controller.enabled = false;
        if (_anim != null)
        {
            _anim.SetBool("isMoving", false);
            _anim.SetBool("isDead", true);
        }

        yield return new WaitForSeconds(respawnDelay);

        if (respawnOnDeath)
        {
            currentHp = maxHp;
            transform.position = _spawnPos;
            UpdateBar();

            if (_anim != null) _anim.SetBool("isDead", false);
            if (_controller != null) _controller.enabled = true;
            IsDead = false;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void CreateHealthBar()
    {
        _hpBarRoot = new GameObject("HPBar").transform;
        _hpBarRoot.SetParent(transform);
        float barHeight = _controller != null ? _controller.height + 0.45f : 2.3f;
        _hpBarRoot.localPosition = new Vector3(0f, barHeight, 0f);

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

    public void OnModelChanged()
    {
        _anim = GetComponentInChildren<Animator>();
    }
    
    public void SetSpawnPoint(Vector3 p) => _spawnPos = p;
}
