using UnityEngine;
using UnityEngine.Rendering;

public class LeaderboardPodiumStage : MonoBehaviour
{
    static readonly Vector3 StageOrigin = new Vector3(240f, -150f, 0f);

    Camera podiumCam;
    RenderTexture targetTexture;
    Transform root;

    public RenderTexture Texture => targetTexture;

    void Awake()
    {
        targetTexture = new RenderTexture(960, 720, 24, RenderTextureFormat.ARGB32);
        targetTexture.Create();

        var camGo = new GameObject("LeaderboardPodiumCamera");
        camGo.transform.SetParent(transform, false);
        camGo.transform.position = StageOrigin + new Vector3(0f, 1.95f, -5.8f);
        camGo.transform.LookAt(StageOrigin + new Vector3(0f, 1.05f, 0f));

        podiumCam = camGo.AddComponent<Camera>();
        podiumCam.clearFlags = CameraClearFlags.SolidColor;
        podiumCam.backgroundColor = new Color(0.06f, 0.08f, 0.13f, 1f);
        podiumCam.fieldOfView = 36f;
        podiumCam.nearClipPlane = 0.1f;
        podiumCam.farClipPlane = 30f;
        podiumCam.targetTexture = targetTexture;
        podiumCam.enabled = false;
    }

    void OnDestroy()
    {
        if (podiumCam != null) podiumCam.targetTexture = null;
        if (targetTexture != null)
        {
            targetTexture.Release();
            Destroy(targetTexture);
        }
    }

    public void Build(HeroDefinition[] heroes, MapManager mapManager, string[] topHeroNames)
    {
        if (root != null) Destroy(root.gameObject);

        var rootGo = new GameObject("PodiumEnvironment");
        rootGo.transform.SetParent(transform, false);
        root = rootGo.transform;

        BuildBackdrop(mapManager);

        // #2 left (silver), #1 center (gold), #3 right (bronze)
        BuildSlot(0, new Vector3(-1.55f, 0f, 0.25f), 0.56f, new Color(0.75f, 0.82f, 0.92f),
            FindHero(heroes, topHeroNames, 1), 0.15f);
        BuildSlot(1, new Vector3(0f, 0f, -0.1f), 0.92f, new Color(1f, 0.8f, 0.22f),
            FindHero(heroes, topHeroNames, 0), 0.0f);
        BuildSlot(2, new Vector3(1.55f, 0f, 0.35f), 0.36f, new Color(0.86f, 0.52f, 0.28f),
            FindHero(heroes, topHeroNames, 2), 0.3f);

        SpawnSparks("CrownSparks", StageOrigin + new Vector3(0f, 1.85f, -0.1f), new Color(1f, 0.84f, 0.28f));

        rootGo.SetActive(false);
    }

    public void SetActive(bool active)
    {
        if (podiumCam != null) podiumCam.enabled = active;
        if (root != null) root.gameObject.SetActive(active);
        if (active && root != null)
        {
            foreach (Animator anim in root.GetComponentsInChildren<Animator>(true))
                anim.Update(0f);
        }
    }

    void BuildSlot(int slotIdx, Vector3 localPos, float height, Color trimColor, HeroDefinition def, float animOffset)
    {
        Vector3 pos = StageOrigin + localPos;

        CreateBlock("PodiumBase_" + slotIdx, pos + new Vector3(0f, height * 0.5f, 0f),
            new Vector3(1.25f, height, 1.25f), new Color(0.24f, 0.27f, 0.35f));
        CreateBlock("PodiumCap_" + slotIdx, pos + new Vector3(0f, height + 0.04f, 0f),
            new Vector3(1.36f, 0.08f, 1.36f), new Color(0.32f, 0.36f, 0.45f));
        CreateBlock("PodiumTrim_" + slotIdx, pos + new Vector3(0f, height + 0.085f, 0f),
            new Vector3(1.38f, 0.02f, 1.38f), trimColor);

        float topY = height + 0.095f;
        if (def != null && def.visualPrefab != null)
        {
            GameObject model = Instantiate(def.visualPrefab, pos + Vector3.up * topY, Quaternion.Euler(0f, 180f, 0f), root);
            model.name = "PodiumHero_" + def.heroName;
            foreach (Animator anim in model.GetComponentsInChildren<Animator>(true))
            {
                if (anim.runtimeAnimatorController == null && def.animatorController != null)
                    anim.runtimeAnimatorController = def.animatorController;
                anim.updateMode = AnimatorUpdateMode.UnscaledTime;
                anim.Rebind();
                anim.Update(animOffset);
            }
        }

        CreateLight("PodiumLight_" + slotIdx, pos + new Vector3(0f, topY + 1.35f, -0.7f), trimColor,
            slotIdx == 1 ? 8f : 4.5f, 4.5f);
    }

    void BuildBackdrop(MapManager mapManager)
    {
        CreateBlock("PodiumFloor", StageOrigin + new Vector3(0f, -0.1f, 2f),
            new Vector3(18f, 0.2f, 14f), new Color(0.11f, 0.13f, 0.19f));

        CreateLight("PodiumKeyLight", StageOrigin + new Vector3(0f, 4.8f, -4.5f), new Color(1f, 0.96f, 0.9f), 20f, 20f);
        CreateLight("PodiumRimLight", StageOrigin + new Vector3(0f, 3.2f, 4.2f), new Color(0.36f, 0.64f, 1f), 14f, 18f);

        if (mapManager == null) return;

        if (mapManager.wallPrefabs != null && mapManager.wallPrefabs.Length > 0)
        {
            for (int i = -2; i <= 2; i++)
            {
                GameObject w = mapManager.wallPrefabs[Mathf.Abs(i) % mapManager.wallPrefabs.Length];
                SpawnProp(w, StageOrigin + new Vector3(i * 1.6f, 0f, 3.5f), 0f, 0.78f);
            }
        }

        if (mapManager.steelPrefabs != null && mapManager.steelPrefabs.Length > 0)
        {
            GameObject p = mapManager.steelPrefabs[mapManager.steelPrefabs.Length - 1];
            SpawnProp(p, StageOrigin + new Vector3(-2.5f, 0f, 2.4f), 0f, 0.85f);
            SpawnProp(p, StageOrigin + new Vector3(2.5f, 0f, 2.4f), 0f, 0.85f);
        }

        SpawnProp(mapManager.grassPrefab, StageOrigin + new Vector3(-3.3f, 0f, 2.8f), 20f, 1.05f);
        SpawnProp(mapManager.grassPrefab, StageOrigin + new Vector3(3.3f, 0f, 2.8f), -20f, 1.05f);
    }

    static HeroDefinition FindHero(HeroDefinition[] heroes, string[] names, int rankIdx)
    {
        if (heroes == null || heroes.Length == 0) return null;
        if (names != null && rankIdx < names.Length)
        {
            string target = names[rankIdx];
            for (int i = 0; i < heroes.Length; i++)
            {
                if (heroes[i] != null && string.Equals(heroes[i].heroName, target, System.StringComparison.OrdinalIgnoreCase))
                    return heroes[i];
            }
        }
        return heroes[rankIdx % heroes.Length];
    }

    void SpawnProp(GameObject prefab, Vector3 pos, float yaw, float scale)
    {
        if (prefab == null) return;
        GameObject go = Instantiate(prefab, pos, Quaternion.Euler(0f, yaw, 0f), root);
        go.transform.localScale = Vector3.one * scale;
        foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
            Destroy(c);
    }

    void CreateBlock(string name, Vector3 pos, Vector3 scale, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(root, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        if (go.TryGetComponent(out Renderer rend))
            rend.sharedMaterial = CreateMat(color, name + "_Mat");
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

    void SpawnSparks(string name, Vector3 pos, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);

        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 2.4f;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.55f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.08f);
        main.startColor = new ParticleSystem.MinMaxGradient(color, Color.white);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.useUnscaledTime = true;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 14f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(3.8f, 1.0f, 1.0f);

        var sizeLife = ps.sizeOverLifetime;
        sizeLife.enabled = true;
        sizeLife.size = new ParticleSystem.MinMaxCurve(1f,
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0f)));

        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.renderMode = ParticleSystemRenderMode.Mesh;
        var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        rend.mesh = tmp.GetComponent<MeshFilter>().sharedMesh;
        Destroy(tmp);
        rend.sharedMaterial = CreateMat(Color.white, name + "_Mat");
        rend.shadowCastingMode = ShadowCastingMode.Off;
        rend.receiveShadows = false;

        ps.Play();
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
