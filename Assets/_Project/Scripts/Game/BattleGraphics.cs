using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(Camera))]
public sealed class BattleGraphics : MonoBehaviour
{
    UniversalAdditionalCameraData cameraData;
    UniversalRenderPipelineAsset pipeline;
    Camera battleCamera;
    Light sun;
    LightShadows defaultSunShadows;
    bool useContactShadows;
    Material shadowMaterial;
    Mesh shadowMesh;
    VolumeProfile bloomProfile;

    void Awake()
    {
        battleCamera = GetComponent<Camera>();
        cameraData = battleCamera.GetUniversalAdditionalCameraData();
        sun = RenderSettings.sun;
        if (sun != null) defaultSunShadows = sun.shadows;

        bloomProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        var bloom = bloomProfile.Add<Bloom>();
        bloom.intensity.Override(0.16f);
        bloom.threshold.Override(1.05f);
        bloom.maxIterations.Override(4);

        var volume = gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = bloomProfile;

        gameObject.AddComponent<AdaptiveBattleGraphics>();
    }

    void Update()
    {
        var current = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (current != pipeline)
        {
            pipeline = current;
            cameraData.renderPostProcessing = pipeline != null && pipeline.supportsHDR;
        }

        bool shadowsEnabled = QualitySettings.shadows != UnityEngine.ShadowQuality.Disable;
        useContactShadows = shadowsEnabled && pipeline != null && !pipeline.supportsMainLightShadows;
        if (sun != null)
        {
            var shadows = shadowsEnabled ? defaultSunShadows : LightShadows.None;
            if (sun.shadows != shadows) sun.shadows = shadows;
        }
    }

    public void DrawContactShadow(Vector3 position, float radius)
    {
        if (!useContactShadows) return;
        if (shadowMesh == null)
        {
            var shader = Resources.Load<Shader>("ContactShadow");
            shadowMaterial = new Material(shader);
            shadowMesh = new Mesh
            {
                name = "Contact Shadow",
                vertices = new[] { new Vector3(-1, 0, -1), new Vector3(1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1) },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one },
                triangles = new[] { 0, 2, 1, 1, 2, 3 },
            };
        }

        // Arenas use a flat ground plane. Lift the quad slightly above the floor.
        position.y = 0.012f;
        // Extend past the team ring, whose radius is about 1.55 times the collider radius.
        float size = radius * 2.2f;
        var parameters = new RenderParams(shadowMaterial)
        {
            camera = battleCamera,
            shadowCastingMode = ShadowCastingMode.Off,
            receiveShadows = false,
        };
        Graphics.RenderMesh(parameters, shadowMesh, 0,
            Matrix4x4.TRS(position, Quaternion.identity, new Vector3(size, 1, size)));
    }

    void OnDestroy()
    {
        if (sun != null) sun.shadows = defaultSunShadows;
        if (shadowMaterial != null) Destroy(shadowMaterial);
        if (shadowMesh != null) Destroy(shadowMesh);
        if (bloomProfile != null)
        {
            foreach (var component in bloomProfile.components) Destroy(component);
            Destroy(bloomProfile);
        }
    }
}
