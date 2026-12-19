using System.Collections;
using UnityEngine;

public class Health : MonoBehaviour
{
    public static event System.Action<PlayerIdentity, PlayerIdentity> Killed;
    public static event System.Action<PlayerIdentity, PlayerIdentity, int> DamageApplied;

    public int maxHp = 3000;
    public int currentHp;
    public bool respawnOnDeath = true;
    public float respawnDelay = 2.0f;
    public float spawnShieldSeconds = 1.8f;

    public bool IsDead { get; private set; }
    public bool IsInvulnerable => _invulnerableTimer > 0f;

    private float _invulnerableTimer;

    private Vector3 _spawnPos;
    private Transform _hpBarFill;
    private Transform _hpBarRoot;
    private TextMesh _hpText;
    private Transform[] _staminaFills;
    private Renderer _footRingRenderer;
    private MaterialPropertyBlock _ringBlock;
    private Color _ringBaseColor;
    private Shooter _shooter;
    private PlayerIdentity _identity;
    private Camera _cam;
    private BattleGraphics _battleGraphics;
    private Animator _anim;
    private CharacterController _controller;

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");
    static Material fallbackLitMaterial;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Killed = null;
        DamageApplied = null;
        fallbackLitMaterial = null;
    }

    static Material GetPrimitiveMaterial()
    {
        if (MapManager.SharedBaseMaterial != null) return MapManager.SharedBaseMaterial;
        if (fallbackLitMaterial == null)
            fallbackLitMaterial = MapBuilder.CreateMaterial(null, Color.white, "PrimitiveLit");
        return fallbackLitMaterial;
    }

    void Start()
    {
        currentHp = maxHp;
        _spawnPos = transform.position;
        _cam = Camera.main;
        if (_cam != null) _cam.TryGetComponent(out _battleGraphics);
        _anim = GetComponentInChildren<Animator>();
        _controller = GetComponent<CharacterController>();
        _shooter = GetComponent<Shooter>();
        _identity = GetComponent<PlayerIdentity>();
        CreateHealthBar();
        CreateFootRing();
        UpdateBar();
    }

    void Update()
    {
        if (_invulnerableTimer > 0f)
            _invulnerableTimer = Mathf.Max(0f, _invulnerableTimer - Time.deltaTime);
    }

    void LateUpdate()
    {
        bool hiddenInGrass = false;
        if (TryGetComponent(out GrassStealth stealth))
            hiddenInGrass = !stealth.VisibleToViewer;

        bool visible = !IsDead && !hiddenInGrass;
        if (visible && _battleGraphics != null && _controller != null)
            _battleGraphics.DrawContactShadow(transform.position, _controller.radius);

        if (_hpBarRoot != null && _cam != null)
        {
            _hpBarRoot.rotation = _cam.transform.rotation;
            _hpBarRoot.gameObject.SetActive(visible);
        }

        if (_footRingRenderer != null)
        {
            _footRingRenderer.enabled = visible;
            if (visible)
            {
                Color targetColor = _ringBaseColor;
                if (_invulnerableTimer > 0f)
                    targetColor = new Color(0.55f, 0.92f, 1f, 0.9f);
                else if (_identity != null && !_identity.isBot && _shooter != null && _shooter.SuperReady)
                    targetColor = new Color(0.98f, 0.80f, 0.25f, 0.85f);
                SetRingColor(targetColor);
            }
        }

        if (visible && _staminaFills != null && _shooter != null)
        {
            float stamina = _shooter.Stamina;
            float totalWidth = 1.14f;
            float gap = 0.04f;
            int count = _staminaFills.Length;
            float segWidth = (totalWidth - gap * (count - 1)) / count;
            float startX = -totalWidth * 0.5f;

            for (int i = 0; i < count; i++)
            {
                float fill = Mathf.Clamp01(stamina - i);
                Transform t = _staminaFills[i];
                t.localScale = new Vector3(Mathf.Max(0.001f, segWidth * fill), 0.06f, 0.05f);
                float centerX = startX + i * (segWidth + gap) + segWidth * fill * 0.5f;
                t.localPosition = new Vector3(centerX, -0.13f, -0.02f);
            }
        }
    }

    public int TakeDamage(int damage, bool reveal = true, PlayerIdentity attacker = null,
        DamageKind kind = DamageKind.Direct, Vector3? sourcePoint = null)
    {
        if (Time.timeScale <= 0f || IsDead || _invulnerableTimer > 0f || currentHp <= 0 || damage <= 0) return 0;

        HeroAbilities abilities = _shooter != null ? _shooter.Abilities : null;
        if (abilities != null) damage = abilities.ReduceDamage(damage, attacker, kind, sourcePoint);

        int hpLost = Mathf.Min(currentHp, damage);
        currentHp -= hpLost;
        IsDead = currentHp == 0;
        PlayerIdentity victim = _identity != null ? _identity : GetComponent<PlayerIdentity>();

        if (hpLost > 0 && victim != null && !victim.isBot && !victim.IsSummoned)
            DamageHaptics.OnLocalDamage();

        if (reveal && TryGetComponent(out GrassStealth stealth))
            stealth.RevealTemporarily(1.5f);

        HitFx.Damage(this, damage, attacker);
        DamageApplied?.Invoke(victim, attacker, hpLost);

        UpdateBar();
        if (IsDead)
        {
            if (abilities != null) abilities.ResetLife();
            Killed?.Invoke(victim, attacker);
            StartCoroutine(DieRoutine());
        }
        return hpLost;
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0) return;
        currentHp = Mathf.Min(maxHp, currentHp + amount);
        UpdateBar();
    }

    IEnumerator DieRoutine()
    {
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
            _invulnerableTimer = spawnShieldSeconds;
            if (_shooter != null) _shooter.ResetOnRespawn();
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
        float barHeight = _controller != null ? _controller.height + 0.55f : 2.3f;
        _hpBarRoot.localPosition = new Vector3(0f, barHeight, 0f);

        GameObject bg = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(bg.GetComponent<Collider>());
        bg.transform.SetParent(_hpBarRoot);
        bg.transform.localPosition = Vector3.zero;
        bg.transform.localScale = new Vector3(1.2f, 0.14f, 0.05f);
        SetPrimitiveColor(bg.GetComponent<Renderer>(), Color.black);

        GameObject fill = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(fill.GetComponent<Collider>());
        fill.transform.SetParent(_hpBarRoot);
        fill.transform.localPosition = new Vector3(0f, 0f, -0.02f);
        fill.transform.localScale = new Vector3(1.14f, 0.1f, 0.05f);
        SetPrimitiveColor(fill.GetComponent<Renderer>(), ResolveBarColor());
        _hpBarFill = fill.transform;

        var textObj = new GameObject("HPText");
        textObj.transform.SetParent(_hpBarRoot, false);
        textObj.transform.localPosition = new Vector3(0f, 0.22f, -0.03f);
        textObj.transform.localScale = Vector3.one * 0.08f;
        _hpText = textObj.AddComponent<TextMesh>();
        _hpText.alignment = TextAlignment.Center;
        _hpText.anchor = TextAnchor.MiddleCenter;
        _hpText.fontSize = 36;
        _hpText.fontStyle = FontStyle.Bold;
        _hpText.color = Color.white;

        if (_identity != null && !_identity.isBot && _shooter != null)
            CreateStaminaBars();
    }

    void CreateStaminaBars()
    {
        int count = _shooter.StaminaSlots;
        _staminaFills = new Transform[count];

        GameObject bg = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(bg.GetComponent<Collider>());
        bg.transform.SetParent(_hpBarRoot);
        bg.transform.localPosition = new Vector3(0f, -0.13f, 0f);
        bg.transform.localScale = new Vector3(1.2f, 0.09f, 0.05f);
        SetPrimitiveColor(bg.GetComponent<Renderer>(), Color.black);

        for (int i = 0; i < count; i++)
        {
            GameObject seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(seg.GetComponent<Collider>());
            seg.transform.SetParent(_hpBarRoot);
            SetPrimitiveColor(seg.GetComponent<Renderer>(), new Color(0.98f, 0.65f, 0.20f));
            _staminaFills[i] = seg.transform;
        }
    }

    void CreateFootRing()
    {
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "FootRing";
        Destroy(ring.GetComponent<Collider>());
        ring.transform.SetParent(transform, false);
        float radius = _controller != null ? _controller.radius : 0.3f;
        ring.transform.localPosition = new Vector3(0f, 0.02f, 0f);
        ring.transform.localScale = new Vector3(radius * 3.1f, 0.01f, radius * 3.1f);

        _footRingRenderer = ring.GetComponent<Renderer>();
        _footRingRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _footRingRenderer.sharedMaterial = GetPrimitiveMaterial();
        _ringBlock = new MaterialPropertyBlock();
        _ringBaseColor = ResolveBarColor();
        _ringBaseColor.a = 0.7f;
        SetRingColor(_ringBaseColor);
    }

    static void SetPrimitiveColor(Renderer rend, Color color)
    {
        if (rend == null) return;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.sharedMaterial = GetPrimitiveMaterial();

        var block = new MaterialPropertyBlock();
        block.SetColor(BaseColorId, color);
        block.SetColor(ColorId, color);
        rend.SetPropertyBlock(block);
    }

    void SetRingColor(Color color)
    {
        if (_footRingRenderer == null) return;
        _ringBlock.SetColor(BaseColorId, color);
        _ringBlock.SetColor(ColorId, color);
        _footRingRenderer.SetPropertyBlock(_ringBlock);
    }

    Color ResolveBarColor()
    {
        if (_identity != null && !_identity.isBot)
            return new Color(0.22f, 0.85f, 0.35f);

        var spawner = FindAnyObjectByType<PlayerSpawner>();
        if (spawner != null && spawner.Human != null &&
            spawner.Human.TryGetComponent(out PlayerIdentity humanId) &&
            !humanId.IsEnemyOf(_identity))
        {
            return new Color(0.25f, 0.62f, 0.96f);
        }

        return new Color(0.92f, 0.25f, 0.25f);
    }

    void UpdateBar()
    {
        if (_hpBarFill != null)
        {
            float ratio = Mathf.Clamp01((float)currentHp / maxHp);
            _hpBarFill.localScale = new Vector3(1.14f * ratio, 0.1f, 0.05f);
            _hpBarFill.localPosition = new Vector3(-(1.14f * (1f - ratio)) * 0.5f, 0f, -0.02f);
        }

        if (_hpText != null)
            _hpText.text = Mathf.Max(0, currentHp).ToString();
    }

    public void OnModelChanged()
    {
        _anim = GetComponentInChildren<Animator>();
    }
    
    public void SetSpawnPoint(Vector3 p) => _spawnPos = p;
}
