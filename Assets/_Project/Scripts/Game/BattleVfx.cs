using UnityEngine;

public static class BattleVfx
{
    static Mesh cubeMesh;
    static Mesh sphereMesh;
    static Material baseParticleMat;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        cubeMesh = null;
        sphereMesh = null;
        baseParticleMat = null;
    }

    public static void CrateBreak(Vector3 position)
    {
        SpawnMeshBurst(
            "Vfx_CrateBreak",
            position + Vector3.up * 0.45f,
            GetCubeMesh(),
            new Color(0.62f, 0.36f, 0.18f),
            count: 18,
            minSpeed: 2.8f,
            maxSpeed: 5.5f,
            minSize: 0.14f,
            maxSize: 0.26f,
            lifetime: 0.55f,
            gravity: 1.4f,
            coneAngle: 65f);

        SpawnMeshBurst(
            "Vfx_CrateDust",
            position + Vector3.up * 0.35f,
            GetSphereMesh(),
            new Color(0.92f, 0.84f, 0.7f),
            count: 8,
            minSpeed: 1.2f,
            maxSpeed: 2.6f,
            minSize: 0.22f,
            maxSize: 0.38f,
            lifetime: 0.4f,
            gravity: -0.2f,
            coneAngle: 80f);
    }

    public static void Explosion(Vector3 position, Color accentColor, float scale = 1f)
    {
        Vector3 origin = new Vector3(position.x, 0.2f, position.z);
        Color bright = Color.Lerp(accentColor, Color.white, 0.35f);

        SpawnMeshBurst(
            "Vfx_ExplosionSparks",
            origin,
            GetCubeMesh(),
            bright,
            count: 16,
            minSpeed: 3.2f * scale,
            maxSpeed: 6.4f * scale,
            minSize: 0.12f * scale,
            maxSize: 0.24f * scale,
            lifetime: 0.42f,
            gravity: 0.8f,
            coneAngle: 75f);

        SpawnMeshBurst(
            "Vfx_ExplosionSmoke",
            origin + Vector3.up * 0.15f,
            GetSphereMesh(),
            Color.Lerp(accentColor, new Color(0.25f, 0.22f, 0.28f), 0.55f),
            count: 9,
            minSpeed: 1.0f * scale,
            maxSpeed: 2.5f * scale,
            minSize: 0.32f * scale,
            maxSize: 0.55f * scale,
            lifetime: 0.48f,
            gravity: -0.35f,
            coneAngle: 85f);
    }

    public static void BulletHit(Vector3 position, Color accentColor)
    {
        SpawnMeshBurst(
            "Vfx_BulletHit",
            position,
            GetCubeMesh(),
            Color.Lerp(accentColor, Color.white, 0.4f),
            count: 8,
            minSpeed: 2.2f,
            maxSpeed: 4.5f,
            minSize: 0.08f,
            maxSize: 0.15f,
            lifetime: 0.26f,
            gravity: 0.6f,
            coneAngle: 85f);
    }

    public static void CoinPickupBurst(Vector3 position)
    {
        SpawnMeshBurst(
            "Vfx_CoinBurst",
            position + Vector3.up * 0.4f,
            GetCubeMesh(),
            new Color(1f, 0.84f, 0.2f),
            count: 12,
            minSpeed: 1.8f,
            maxSpeed: 3.8f,
            minSize: 0.08f,
            maxSize: 0.14f,
            lifetime: 0.42f,
            gravity: -0.3f,
            coneAngle: 55f);
    }

    public static GameObject SmokeCloud(Vector3 center, float radius, float duration)
    {
        return SpawnMeshBurst("Vfx_SmokeCloud", center + Vector3.up * 0.45f, GetSphereMesh(),
            new Color(0.48f, 0.51f, 0.59f), count: 28, minSpeed: 0f, maxSpeed: 0.2f,
            minSize: 0.55f, maxSize: 1.1f, lifetime: duration, gravity: -0.02f, coneAngle: 60f,
            spreadRadius: radius * 0.8f);
    }

    static GameObject SpawnMeshBurst(
        string name,
        Vector3 position,
        Mesh mesh,
        Color color,
        int count,
        float minSpeed,
        float maxSpeed,
        float minSize,
        float maxSize,
        float lifetime,
        float gravity,
        float coneAngle,
        float spreadRadius = 0.12f)
    {
        var go = new GameObject(name);
        go.transform.position = position;
        go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);

        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = lifetime;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.65f, lifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
        main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
        main.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, 0.25f));
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = false;
        main.stopAction = ParticleSystemStopAction.Destroy;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = coneAngle;
        shape.radius = spreadRadius;

        var sizeLife = ps.sizeOverLifetime;
        sizeLife.enabled = true;
        var curve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.7f, 0.7f), new Keyframe(1f, 0f));
        sizeLife.size = new ParticleSystem.MinMaxCurve(1f, curve);

        var rotLife = ps.rotationOverLifetime;
        rotLife.enabled = true;
        rotLife.x = new ParticleSystem.MinMaxCurve(-180f, 180f);
        rotLife.y = new ParticleSystem.MinMaxCurve(-180f, 180f);

        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.renderMode = ParticleSystemRenderMode.Mesh;
        rend.mesh = mesh;
        rend.sharedMaterial = GetParticleMaterial();
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;

        ps.Play();
        return go;
    }

    static Material GetParticleMaterial()
    {
        if (baseParticleMat != null) return baseParticleMat;

        if (MapManager.SharedBaseMaterial != null)
        {
            baseParticleMat = new Material(MapManager.SharedBaseMaterial) { name = "BattleVfxMat" };
            if (baseParticleMat.HasProperty("_BaseColor")) baseParticleMat.SetColor("_BaseColor", Color.white);
            if (baseParticleMat.HasProperty("_Color")) baseParticleMat.SetColor("_Color", Color.white);
        }
        else
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            baseParticleMat = new Material(s) { name = "BattleVfxMat", color = Color.white };
        }
        return baseParticleMat;
    }

    static Mesh GetCubeMesh()
    {
        if (cubeMesh != null) return cubeMesh;
        var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cubeMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
        Object.Destroy(tmp);
        return cubeMesh;
    }

    static Mesh GetSphereMesh()
    {
        if (sphereMesh != null) return sphereMesh;
        var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphereMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
        Object.Destroy(tmp);
        return sphereMesh;
    }
}
