using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ZoneController : MonoBehaviour
{
    public static ZoneController Instance { get; private set; }
    internal bool ApplyingDamageTick { get; private set; }
    internal event System.Action DamageTickFinished;

    [Header("Timing (seconds)")]
    public float firstDelay = 20f;
    public float shrinkTime = 25f;
    public float pauseTime = 12f;
    public int stages = 5;

    [Header("Final Zone (half side)")]
    public float finalHalfSize = 4f;

    [Header("Gas Damage")]
    public int baseDamage = 300;
    public int damagePerStage = 150;
    public float tickInterval = 1f;

    [Header("Gas Look")]
    public Color gasColor = new Color(0.45f, 0.85f, 0.2f);
    public float puffSpacing = 1.4f;
    public float outsideExtent = 40f;

    [Header("HUD")]
    public bool showHud = true;

    public enum Phase
    {
        Waiting,
        Shrinking,
        Final
    }

    struct Puff
    {
        public Transform t;
        public int side;
        public float u;
        public float size;
        public float phase;
    }

    Vector2 mapHalf;
    Vector2 center;
    Vector2 half;
    Vector2 finalCenter;
    Phase phase;
    float timer;
    int stage;
    bool active;
    const float NoticeDuration = 2f;

    bool playerOutside;
    Phase lastNoticePhase;
    float noticeTimer;
    Material baseMaterial;
    Transform player;
    Transform[] slabs;
    GameObject boundaryOutline;
    Vector4 lastOutlineBounds;
    bool hasOutlineBounds;
    Puff[] puffs;
    GUIStyle style;

    public bool IsActive
    {
        get { return active; }
    }

    public Phase CurrentPhase => phase;
    public float SecondsUntilShrink => phase == Phase.Waiting ? timer : 0f;
    public int Stage => stage;

    public Vector3 Center3D
    {
        get { return new Vector3(center.x, 0f, center.y); }
    }

    public bool IsInside(Vector3 p, float margin = 0f)
    {
        return Mathf.Abs(p.x - center.x) <= half.x - margin &&
               Mathf.Abs(p.z - center.y) <= half.y - margin;
    }

    public Vector3 RandomPointInside(float margin)
    {
        float hx = Mathf.Max(0.1f, half.x - margin);
        float hy = Mathf.Max(0.1f, half.y - margin);
        return new Vector3(center.x + Random.Range(-hx, hx), 0f, center.y + Random.Range(-hy, hy));
    }

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Begin(Vector2 mapSize, Material material = null)
    {
        Stop();

        baseMaterial = material;
        mapHalf = mapSize * 0.5f;
        center = Vector2.zero;
        half = mapHalf;
        stage = 0;

        BuildVisual();
        active = true;
        phase = Phase.Waiting;
        lastNoticePhase = Phase.Waiting;
        noticeTimer = NoticeDuration;

        StartCoroutine(Run());
        StartCoroutine(DamageLoop());
    }

    public void Stop()
    {
        StopAllCoroutines();
        active = false;
        playerOutside = false;
        slabs = null;
        puffs = null;
        boundaryOutline = null;
        hasOutlineBounds = false;

        Transform old = transform.Find("GasVisual");
        if (old != null)
        {
            old.name = "GasVisual_old";
            old.gameObject.SetActive(false);
            Destroy(old.gameObject);
        }
    }

    IEnumerator Run()
    {
        float rx = Mathf.Max(0f, mapHalf.x - finalHalfSize - 3f);
        float ry = Mathf.Max(0f, mapHalf.y - finalHalfSize - 3f);
        finalCenter = new Vector2(Random.Range(-rx, rx), Random.Range(-ry, ry));

        for (int s = 1; s <= stages; s++)
        {
            phase = Phase.Waiting;
            float wait = s == 1 ? firstDelay : pauseTime;
            for (float t = wait; t > 0f; t -= Time.deltaTime)
            {
                timer = t;
                yield return null;
            }

            stage = s;
            phase = Phase.Shrinking;

            float k = (float)s / stages;
            Vector2 c0 = center;
            Vector2 h0 = half;
            Vector2 c1 = Vector2.Lerp(Vector2.zero, finalCenter, k);
            Vector2 h1 = Vector2.Lerp(mapHalf, Vector2.one * finalHalfSize, k);

            for (float t = 0f; t < shrinkTime; t += Time.deltaTime)
            {
                float u = t / shrinkTime;
                center = Vector2.Lerp(c0, c1, u);
                half = Vector2.Lerp(h0, h1, u);
                yield return null;
            }

            center = c1;
            half = h1;
        }

        phase = Phase.Final;
    }

    IEnumerator DamageLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(tickInterval);

            ApplyDamageTick();
        }
    }

    void ApplyDamageTick()
    {
        int damage = baseDamage + damagePerStage * Mathf.Max(0, stage - 1);
        ApplyingDamageTick = true;
        try
        {
            foreach (Health health in FindObjectsByType<Health>())
            {
                if (health.IsDead) continue;
                if (!IsInside(health.transform.position))
                    health.TakeDamage(damage, false);
            }
        }
        finally
        {
            ApplyingDamageTick = false;
            DamageTickFinished?.Invoke();
        }
    }

    void Update()
    {
        if (!active) return;

        UpdateVisual();
        if (!showHud || BattleUI.IsActive) return;

        if (phase != lastNoticePhase)
        {
            lastNoticePhase = phase;
            noticeTimer = NoticeDuration;
        }
        else if (noticeTimer > 0f)
        {
            noticeTimer -= Time.deltaTime;
        }

        if (player == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found != null) player = found.transform;
        }
        playerOutside = player != null && !IsInside(player.position);
    }

    void BuildVisual()
    {
        Transform root = new GameObject("GasVisual").transform;
        root.SetParent(transform, false);
        boundaryOutline = BattleAreaOutline.Create(root, new Color(0.76f, 1f, 0.16f), 0.14f);

        Material slabMaterial = MapBuilder.CreateMaterial(baseMaterial, gasColor * 0.8f, "GasSlab");
        Material puffMaterial = MapBuilder.CreateMaterial(baseMaterial, gasColor, "GasPuff");

        slabs = new Transform[4];
        for (int i = 0; i < 4; i++)
            slabs[i] = MakePrimitive(PrimitiveType.Cube, root, slabMaterial);

        int countSides = Mathf.CeilToInt(mapHalf.y * 2f / puffSpacing);
        int countEnds = Mathf.CeilToInt(mapHalf.x * 2f / puffSpacing);

        var list = new List<Puff>();
        var rng = new System.Random(7);
        for (int side = 0; side < 4; side++)
        {
            int n = side < 2 ? countSides : countEnds;
            for (int i = 0; i < n; i++)
            {
                list.Add(new Puff
                {
                    t = MakePrimitive(PrimitiveType.Sphere, root, puffMaterial),
                    side = side,
                    u = (i + 0.5f) / n,
                    size = 1.6f + (float)rng.NextDouble() * 1.2f,
                    phase = (float)rng.NextDouble() * 6.28f
                });
            }
        }
        puffs = list.ToArray();
    }

    Transform MakePrimitive(PrimitiveType type, Transform parent, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);

        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go.transform;
    }

    void UpdateVisual()
    {
        if (slabs == null || puffs == null) return;

        float bx = mapHalf.x + outsideExtent;
        float bz = mapHalf.y + outsideExtent;
        float xMin = center.x - half.x;
        float xMax = center.x + half.x;
        float zMin = center.y - half.y;
        float zMax = center.y + half.y;

        var bounds = new Vector4(xMin, xMax, zMin, zMax);
        if (!hasOutlineBounds || bounds != lastOutlineBounds)
        {
            const float y = 0.11f;
            BattleAreaOutline.SetPoints(boundaryOutline, new[]
            {
                new Vector3(xMin, y, zMin), new Vector3(xMax, y, zMin),
                new Vector3(xMax, y, zMax), new Vector3(xMin, y, zMax)
            });
            lastOutlineBounds = bounds;
            hasOutlineBounds = true;
        }

        SetSlab(slabs[0], -bx, xMin, -bz, bz);
        SetSlab(slabs[1], xMax, bx, -bz, bz);
        SetSlab(slabs[2], xMin, xMax, -bz, zMin);
        SetSlab(slabs[3], xMin, xMax, zMax, bz);

        foreach (Puff p in puffs)
        {
            if (p.t == null) continue;

            Vector3 pos;
            switch (p.side)
            {
                case 0: pos = new Vector3(xMin, 0f, Mathf.Lerp(zMin, zMax, p.u)); break;
                case 1: pos = new Vector3(xMax, 0f, Mathf.Lerp(zMin, zMax, p.u)); break;
                case 2: pos = new Vector3(Mathf.Lerp(xMin, xMax, p.u), 0f, zMin); break;
                default: pos = new Vector3(Mathf.Lerp(xMin, xMax, p.u), 0f, zMax); break;
            }

            float bob = Mathf.Sin(Time.time * 1.5f + p.phase);
            pos.y = 0.6f + bob * 0.1f;
            p.t.position = pos;
            p.t.localScale = new Vector3(p.size, p.size * 0.8f * (1f + bob * 0.08f), p.size);
        }
    }

    void SetSlab(Transform t, float x0, float x1, float z0, float z1)
    {
        t.position = new Vector3((x0 + x1) * 0.5f, 0.011f, (z0 + z1) * 0.5f);
        t.localScale = new Vector3(Mathf.Max(0.001f, x1 - x0), 0.02f, Mathf.Max(0.001f, z1 - z0));
    }

    void OnGUI()
    {
        if (!active || !showHud || BattleUI.IsActive || Time.timeScale == 0f) return;

        if (style == null)
            style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold
            };
        style.fontSize = Mathf.RoundToInt(Screen.height * 0.04f);

        if (playerOutside)
        {
            float pulse = 0.12f + 0.08f * Mathf.Sin(Time.unscaledTime * 8f);
            GUI.color = new Color(1f, 0.1f, 0.1f, pulse);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        float h = Screen.height * 0.06f;
        float topY = Screen.height * 0.13f;

        if (noticeTimer > 0f)
        {
            string text;
            switch (phase)
            {
                case Phase.Waiting: text = "Zone closes in " + Mathf.CeilToInt(timer) + "s"; break;
                case Phase.Shrinking: text = "Zone is closing!"; break;
                default: text = "Final zone"; break;
            }
            DrawLabel(new Rect(0, topY, Screen.width, h), text, Color.white);
        }

        if (playerOutside)
            DrawLabel(new Rect(0, topY + h, Screen.width, h),
                "Get back into the zone!", new Color(1f, 0.4f, 0.4f));
    }

    void DrawLabel(Rect rect, string text, Color color)
    {
        style.normal.textColor = Color.black;
        GUI.Label(new Rect(rect.x + 2, rect.y + 2, rect.width, rect.height), text, style);
        style.normal.textColor = color;
        GUI.Label(rect, text, style);
    }
}
