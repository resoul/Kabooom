using UnityEngine;
using UnityEngine.Rendering;

public class HeroPreviewStage : MonoBehaviour
{
    static readonly Vector3 StageOrigin = new Vector3(0f, -150f, 0f);
    const float PedestalTopY = 0.24f;

    Camera previewCam;
    RenderTexture targetTexture;
    GameObject currentModel;
    Transform environmentRoot;
    bool envBuilt;

    public RenderTexture Texture => targetTexture;

    void Awake()
    {
        targetTexture = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
        targetTexture.Create();

        var camGo = new GameObject("PreviewCamera");
        camGo.transform.SetParent(transform, false);
        camGo.transform.position = StageOrigin + new Vector3(-0.42f, 1.38f, -4.75f);
        camGo.transform.LookAt(StageOrigin + new Vector3(-0.42f, 0.92f, 0f));

        previewCam = camGo.AddComponent<Camera>();
        previewCam.clearFlags = CameraClearFlags.SolidColor;
        previewCam.backgroundColor = new Color(0.06f, 0.08f, 0.12f, 1f);
        previewCam.fieldOfView = 34f;
        previewCam.nearClipPlane = 0.1f;
        previewCam.farClipPlane = 28f;
        previewCam.targetTexture = targetTexture;
        previewCam.depth = -10;

        BuildBaseStage();
    }

    void OnDestroy()
    {
        if (previewCam != null) previewCam.targetTexture = null;
        if (targetTexture != null)
        {
            targetTexture.Release();
            Destroy(targetTexture);
        }
    }

    public void RotateBy(float deltaX)
    {
        if (currentModel == null) return;
        currentModel.transform.Rotate(0f, -deltaX * 0.45f, 0f, Space.World);
    }

    public void Show(GameObject prefab, RuntimeAnimatorController fallbackController = null)
    {
        if (currentModel != null)
        {
            Destroy(currentModel);
            currentModel = null;
        }

        if (prefab == null) return;

        currentModel = Instantiate(prefab, StageOrigin + Vector3.up * PedestalTopY, Quaternion.Euler(0f, 180f, 0f), transform);
        foreach (Animator anim in currentModel.GetComponentsInChildren<Animator>(true))
        {
            if (anim.runtimeAnimatorController == null && fallbackController != null)
                anim.runtimeAnimatorController = fallbackController;
            anim.updateMode = AnimatorUpdateMode.UnscaledTime;
            anim.Rebind();
            anim.Update(0.1f);
        }

        if (previewCam != null)
            currentModel.SetActive(previewCam.enabled);
    }

    public void BuildEnvironment(MapManager mapManager)
    {
        if (envBuilt || mapManager == null) return;
        envBuilt = true;

        Transform env = environmentRoot != null ? environmentRoot : transform;

        if (mapManager.wallPrefabs != null && mapManager.wallPrefabs.Length > 0)
        {
            for (int i = -3; i <= 3; i++)
            {
                GameObject wall = mapManager.wallPrefabs[Mathf.Abs(i) % mapManager.wallPrefabs.Length];
                SpawnProp(wall, StageOrigin + new Vector3(i * 1.45f, 0f, 3.6f), 0f, 0.72f, env);
            }
        }

        if (mapManager.steelPrefabs != null && mapManager.steelPrefabs.Length > 0)
        {
            GameObject pillar = mapManager.steelPrefabs[mapManager.steelPrefabs.Length - 1];
            SpawnProp(pillar, StageOrigin + new Vector3(-2.3f, 0f, 2.5f), 0f, 0.78f, env);
            SpawnProp(pillar, StageOrigin + new Vector3(2.3f, 0f, 2.5f), 0f, 0.78f, env);
        }

        SpawnProp(mapManager.barrelPrefab, StageOrigin + new Vector3(1.85f, 0f, 1.4f), 25f, 0.52f, env);
        SpawnProp(mapManager.boxStackedPrefab, StageOrigin + new Vector3(-2.1f, 0f, 1.3f), -20f, 0.52f, env);
        SpawnProp(mapManager.cratesStackedPrefab, StageOrigin + new Vector3(2.7f, 0f, 0.6f), 40f, 0.55f, env);
        SpawnProp(mapManager.grassPrefab, StageOrigin + new Vector3(-3.1f, 0f, 2.6f), 15f, 0.9f, env);
        SpawnProp(mapManager.grassPrefab, StageOrigin + new Vector3(3.1f, 0f, 2.6f), -15f, 0.9f, env);
    }

    public void SetQualityProbe(bool active)
    {
        previewCam.targetTexture = active ? null : targetTexture;
        previewCam.depth = active ? 1f : -10f;
        SetActive(active);
    }

    public void SetActive(bool active)
    {
        if (previewCam != null) previewCam.enabled = active;
        if (environmentRoot != null) environmentRoot.gameObject.SetActive(active);
        if (currentModel != null)
        {
            currentModel.SetActive(active);
            if (active)
            {
                foreach (Animator anim in currentModel.GetComponentsInChildren<Animator>(true))
                    anim.Update(0f);
            }
        }
    }

    void BuildBaseStage()
    {
        var envGo = new GameObject("StageEnvironment");
        envGo.transform.SetParent(transform, false);
        environmentRoot = envGo.transform;

        // Floor
        CreatePrimitive(PrimitiveType.Cube, "StageFloor",
            StageOrigin + new Vector3(0f, -0.1f, 1.5f), new Vector3(16f, 0.2f, 14f),
            new Color(0.11f, 0.13f, 0.18f), environmentRoot);

        // Stone Pedestal
        CreatePrimitive(PrimitiveType.Cylinder, "PedestalBase",
            StageOrigin + new Vector3(0f, 0.06f, 0f), new Vector3(2.25f, 0.06f, 2.25f),
            new Color(0.24f, 0.27f, 0.34f), environmentRoot);

        CreatePrimitive(PrimitiveType.Cylinder, "PedestalTop",
            StageOrigin + new Vector3(0f, 0.17f, 0f), new Vector3(1.8f, 0.07f, 1.8f),
            new Color(0.32f, 0.35f, 0.43f), environmentRoot);

        CreatePrimitive(PrimitiveType.Cylinder, "PedestalRing",
            StageOrigin + new Vector3(0f, 0.235f, 0f), new Vector3(1.84f, 0.008f, 1.84f),
            new Color(0.95f, 0.72f, 0.24f), environmentRoot);

        // Lighting
        CreateLight("StageKeyLight", LightType.Point, StageOrigin + new Vector3(-1.4f, 2.8f, -2.5f),
            new Color(1f, 0.95f, 0.88f), 14f, 12f, environmentRoot);
        CreateLight("StageRimLight", LightType.Point, StageOrigin + new Vector3(1.8f, 2.4f, 2.2f),
            new Color(0.38f, 0.65f, 1f), 11f, 10f, environmentRoot);
        CreateLight("TorchLeftLight", LightType.Point, StageOrigin + new Vector3(-2.3f, 1.6f, 2.1f),
            new Color(1f, 0.56f, 0.18f), 7f, 6f, environmentRoot);
        CreateLight("TorchRightLight", LightType.Point, StageOrigin + new Vector3(2.3f, 1.6f, 2.1f),
            new Color(1f, 0.56f, 0.18f), 7f, 6f, environmentRoot);

        // Atmospheric Particles: Dust, Fire Embers, Fog
        SpawnStageParticles("StageDust", StageOrigin + new Vector3(0f, 1.2f, 0.5f),
            new Vector3(5.5f, 2.2f, 4.5f), new Color(1f, 0.9f, 0.68f), 14, 0.03f, 0.06f, 0.15f, 4.5f, environmentRoot);

        SpawnStageParticles("StageFireLeft", StageOrigin + new Vector3(-2.3f, 1.25f, 2.4f),
            new Vector3(0.25f, 0.2f, 0.25f), new Color(1f, 0.55f, 0.12f), 18, 0.05f, 0.11f, 0.75f, 1.4f, environmentRoot);

        SpawnStageParticles("StageFireRight", StageOrigin + new Vector3(2.3f, 1.25f, 2.4f),
            new Vector3(0.25f, 0.2f, 0.25f), new Color(1f, 0.55f, 0.12f), 18, 0.05f, 0.11f, 0.75f, 1.4f, environmentRoot);
    }

    static void SpawnProp(GameObject prefab, Vector3 pos, float yaw, float scale, Transform parent)
    {
        if (prefab == null) return;
        GameObject go = Instantiate(prefab, pos, Quaternion.Euler(0f, yaw, 0f), parent);
        go.transform.localScale = Vector3.one * scale;
        foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
            Destroy(c);
    }

    static void CreatePrimitive(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Color color, Transform parent)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        if (go.TryGetComponent(out Renderer rend))
            rend.sharedMaterial = CreateMat(color, name);
    }

    static void CreateLight(string name, LightType type, Vector3 pos, Color color, float intensity, float range, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var l = go.AddComponent<Light>();
        l.type = type;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
    }

    static void SpawnStageParticles(string name, Vector3 pos, Vector3 boxSize, Color color,
        int rate, float minSize, float maxSize, float speed, float lifetime, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);

        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = lifetime;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.7f, lifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
        main.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, 0.25f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.useUnscaledTime = true;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = rate;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(boxSize.x, boxSize.z, boxSize.y);

        var sizeLife = ps.sizeOverLifetime;
        sizeLife.enabled = true;
        sizeLife.size = new ParticleSystem.MinMaxCurve(1f,
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f)));

        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.renderMode = ParticleSystemRenderMode.Mesh;
        var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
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
