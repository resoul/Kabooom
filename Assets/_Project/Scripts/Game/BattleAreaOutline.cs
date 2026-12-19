using UnityEngine;

// Visual-only outlines keep important area boundaries readable over foliage.
public static class BattleAreaOutline
{
    static Material shared;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() => shared = null;

    public static Shader OutlineShader => Resources.Load<Shader>("BattleAreaOutline");

    static Material Material
    {
        get
        {
            if (shared == null)
                shared = new Material(OutlineShader) { name = "Battle area outlines", hideFlags = HideFlags.DontSave };
            return shared;
        }
    }

    public static GameObject Create(Transform parent, Color color, float width)
    {
        var root = new GameObject("Area outline");
        root.transform.SetParent(parent, false);
        AddLine(root.transform, new Color(0.055f, 0.045f, 0.035f, 0.95f), width * 1.9f, 100);
        AddLine(root.transform, color, width, 101);
        return root;
    }

    static void AddLine(Transform parent, Color color, float width, int order)
    {
        var go = new GameObject("Outline line");
        go.transform.SetParent(parent, false);
        var line = go.AddComponent<LineRenderer>();
        line.sharedMaterial = Material;
        line.startColor = line.endColor = color;
        line.widthMultiplier = width;
        line.numCornerVertices = 4;
        line.loop = true;
        line.useWorldSpace = true;
        line.sortingOrder = order;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
    }

    public static void SetPoints(GameObject root, Vector3[] points)
    {
        if (root == null) return;
        foreach (var line in root.GetComponentsInChildren<LineRenderer>())
        {
            line.positionCount = points.Length;
            line.SetPositions(points);
        }
    }

    public static void Circle(GameObject root, Vector3 center, float radius)
    {
        const int count = 64;
        var points = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            float angle = i * Mathf.PI * 2f / count;
            points[i] = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
        }
        SetPoints(root, points);
    }
}
