using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class HeroLineupStage : MonoBehaviour
{
    static readonly Vector3 StageOrigin = new Vector3(120f, -150f, 0f);
    const float PedestalTopY = 0.22f;

    sealed class Slot
    {
        public int index;
        public GameObject model;
        public GameObject ring;
        public Light glowLight;
        public Collider pickCollider;
        public Vector3 basePos;
    }

    readonly List<Slot> slots = new List<Slot>();

    Camera lineupCam;
    RenderTexture targetTexture;
    Transform root;
    int activeIndex;
    float camTargetX;
    float camCurrentX;

    public RenderTexture Texture => targetTexture;

    void Awake()
    {
        targetTexture = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
        targetTexture.Create();

        var camGo = new GameObject("LineupCamera");
        camGo.transform.SetParent(transform, false);
        camGo.transform.position = StageOrigin + new Vector3(0f, 1.85f, -7.2f);
        camGo.transform.LookAt(StageOrigin + new Vector3(0f, 0.85f, 0f));

        lineupCam = camGo.AddComponent<Camera>();
        lineupCam.clearFlags = CameraClearFlags.SolidColor;
        lineupCam.backgroundColor = new Color(0.06f, 0.08f, 0.13f, 1f);
        lineupCam.fieldOfView = 35f;
        lineupCam.nearClipPlane = 0.1f;
        lineupCam.farClipPlane = 35f;
        lineupCam.targetTexture = targetTexture;
        lineupCam.enabled = false;
    }

    void Update()
    {
        if (lineupCam == null || !lineupCam.enabled) return;

        camCurrentX = Mathf.Lerp(camCurrentX, camTargetX, Mathf.Clamp01(Time.unscaledDeltaTime * 7f));
        lineupCam.transform.position = StageOrigin + new Vector3(camCurrentX, 1.85f, -7.2f);
        lineupCam.transform.LookAt(StageOrigin + new Vector3(camCurrentX * 0.7f, 0.82f, 0f));
    }

    void OnDestroy()
    {
        if (lineupCam != null) lineupCam.targetTexture = null;
        if (targetTexture != null)
        {
            targetTexture.Release();
            Destroy(targetTexture);
        }
    }

    public void Build(HeroDefinition[] heroes, MapManager mapManager)
    {
        if (root != null) Destroy(root.gameObject);
        slots.Clear();

        var rootGo = new GameObject("LineupEnvironment");
        rootGo.transform.SetParent(transform, false);
        root = rootGo.transform;

        BuildBackdrop(mapManager);

        if (heroes == null || heroes.Length == 0)
        {
            rootGo.SetActive(false);
            return;
        }

        int count = heroes.Length;
        float spacing = 1.48f;
        for (int i = 0; i < count; i++)
        {
            float offset = i - (count - 1) * 0.5f;
            float x = offset * spacing;
            float z = Mathf.Abs(offset) * 0.28f;
            Vector3 pos = StageOrigin + new Vector3(x, 0f, z);

            CreateCylinder("PedestalBase_" + i, pos + new Vector3(0f, 0.05f, 0f), new Vector3(1.22f, 0.05f, 1.22f),
                new Color(0.2f, 0.24f, 0.32f), root);
            CreateCylinder("PedestalTop_" + i, pos + new Vector3(0f, 0.14f, 0f), new Vector3(1.02f, 0.06f, 1.02f),
                new Color(0.28f, 0.33f, 0.42f), root);

            GameObject ring = CreateCylinder("PedestalGlow_" + i, pos + new Vector3(0f, 0.205f, 0f),
                new Vector3(1.08f, 0.01f, 1.08f), new Color(0.28f, 0.78f, 1f), root);
            ring.SetActive(false);

            var lightGo = new GameObject("GlowLight_" + i);
            lightGo.transform.SetParent(root, false);
            lightGo.transform.position = pos + new Vector3(0f, 0.35f, -0.35f);
            var glow = lightGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(0.32f, 0.8f, 1f);
            glow.intensity = 2.6f;
            glow.range = 2.4f;
            glow.enabled = false;

            GameObject model = null;
            HeroDefinition def = heroes[i];
            if (def != null && def.visualPrefab != null)
            {
                model = Instantiate(def.visualPrefab, pos + Vector3.up * PedestalTopY, Quaternion.Euler(0f, 180f, 0f), root);
                model.name = "LineupHero_" + def.heroName;
                foreach (Animator anim in model.GetComponentsInChildren<Animator>(true))
                {
                    if (anim.runtimeAnimatorController == null && def.animatorController != null)
                        anim.runtimeAnimatorController = def.animatorController;
                    anim.updateMode = AnimatorUpdateMode.UnscaledTime;
                    anim.Rebind();
                    anim.Update(0.1f * i);
                }
            }

            var pickGo = new GameObject("PickBox_" + i);
            pickGo.transform.SetParent(root, false);
            pickGo.transform.position = pos + new Vector3(0f, 0.95f, 0f);
            var box = pickGo.AddComponent<BoxCollider>();
            box.size = new Vector3(1.15f, 1.9f, 1.15f);

            slots.Add(new Slot
            {
                index = i,
                model = model,
                ring = ring,
                glowLight = glow,
                pickCollider = box,
                basePos = pos
            });
        }

        rootGo.SetActive(false);
    }

    public void SelectHero(int index, bool playAnim)
    {
        if (slots.Count == 0) return;
        activeIndex = Mathf.Clamp(index, 0, slots.Count - 1);
        camTargetX = (slots[activeIndex].basePos.x - StageOrigin.x) * 0.42f;

        for (int i = 0; i < slots.Count; i++)
        {
            Slot s = slots[i];
            bool active = i == activeIndex;
            if (s.ring != null) s.ring.SetActive(active);
            if (s.glowLight != null) s.glowLight.enabled = active;
            if (s.model != null)
                s.model.transform.localScale = Vector3.one * (active ? 1.08f : 0.95f);

            if (active && playAnim && s.model != null)
            {
                foreach (Animator anim in s.model.GetComponentsInChildren<Animator>(true))
                    anim.SetTrigger("Attack");
            }
        }
    }

    public int PickHero(Vector2 viewportUv)
    {
        if (lineupCam == null) return -1;
        Ray ray = lineupCam.ViewportPointToRay(new Vector3(viewportUv.x, viewportUv.y, 0f));
        if (Physics.Raycast(ray, out RaycastHit hit, 30f))
        {
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].pickCollider == hit.collider)
                    return i;
            }
        }
        return -1;
    }

    public void SetActive(bool active)
    {
        if (lineupCam != null) lineupCam.enabled = active;
        if (root != null) root.gameObject.SetActive(active);
        if (active)
        {
            camCurrentX = camTargetX;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].model == null) continue;
                foreach (Animator anim in slots[i].model.GetComponentsInChildren<Animator>(true))
                    anim.Update(0f);
            }
        }
    }

    void BuildBackdrop(MapManager mapManager)
    {
        // Floor
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "LineupFloor";
        Destroy(floor.GetComponent<Collider>());
        floor.transform.SetParent(root, false);
        floor.transform.position = StageOrigin + new Vector3(0f, -0.1f, 2f);
        floor.transform.localScale = new Vector3(26f, 0.2f, 18f);
        if (floor.TryGetComponent(out Renderer rend))
            rend.sharedMaterial = CreateMat(new Color(0.14f, 0.17f, 0.24f), "LineupFloorMat");

        // Lights
        CreateLight("LineupKeyLight", StageOrigin + new Vector3(0f, 5f, -5f), new Color(1f, 0.96f, 0.9f), 22f, 22f);
        CreateLight("LineupRimLight", StageOrigin + new Vector3(0f, 3.5f, 4.5f), new Color(0.35f, 0.62f, 1f), 16f, 20f);

        if (mapManager == null) return;

        if (mapManager.mountainPrefabs != null && mapManager.mountainPrefabs.Length > 0)
        {
            for (int i = -2; i <= 2; i++)
            {
                GameObject m = mapManager.mountainPrefabs[Mathf.Abs(i) % mapManager.mountainPrefabs.Length];
                SpawnProp(m, StageOrigin + new Vector3(i * 3.8f, -0.05f, 5.2f), i * 25f, 1.35f);
            }
        }

        if (mapManager.grassPrefab != null)
        {
            for (int i = -4; i <= 4; i++)
            {
                if (Mathf.Abs(i) <= 1) continue;
                SpawnProp(mapManager.grassPrefab, StageOrigin + new Vector3(i * 1.9f, 0f, 3.2f), i * 45f, 1.25f);
            }
        }

        if (mapManager.flowerDecorPrefabs != null && mapManager.flowerDecorPrefabs.Length > 0)
        {
            for (int i = -3; i <= 3; i++)
            {
                GameObject r = mapManager.flowerDecorPrefabs[Mathf.Abs(i + 2) % mapManager.flowerDecorPrefabs.Length];
                SpawnProp(r, StageOrigin + new Vector3(i * 2.1f, 0f, 2.2f), i * 35f, 0.7f);
            }
        }
    }

    void SpawnProp(GameObject prefab, Vector3 pos, float yaw, float scale)
    {
        if (prefab == null) return;
        GameObject go = Instantiate(prefab, pos, Quaternion.Euler(0f, yaw, 0f), root);
        go.transform.localScale = Vector3.one * scale;
        foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
            Destroy(c);
    }

    GameObject CreateCylinder(string name, Vector3 pos, Vector3 scale, Color color, Transform parent)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        if (go.TryGetComponent(out Renderer rend))
            rend.sharedMaterial = CreateMat(color, name + "_Mat");
        return go;
    }

    void CreateLight(string name, Vector3 pos, Color color, float intensity, float range)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root, false);
        go.transform.position = pos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
    }

    static Material CreateMat(Color color, string name)
    {
        if (MapManager.SharedBaseMaterial != null)
        {
            var m = new Material(MapManager.SharedBaseMaterial) { name = name };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            return m;
        }
        Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        return new Material(s) { name = name, color = color };
    }
}
