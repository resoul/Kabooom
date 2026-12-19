using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class GrassFader : MonoBehaviour
{
    [Tooltip("Chunk size in cells. 1 = fade each cell separately.")]
    public int chunkSize = 1;

    [Tooltip("Grass within this radius around a visible fighter is fully faded.")]
    public float fadeRadius = 1f;

    [Tooltip("Distance over which the grass blends back to opaque.")]
    public float fadeFalloff = 1.5f;

    [Range(0.05f, 1f)]
    public float fadedAlpha = 0.3f;

    [Tooltip("Fade speed in alpha units per second.")]
    public float fadeSpeed = 8f;

    [Tooltip("Vertical scale multiplier when using a grass prefab.")]
    public float prefabHeightMultiplier = 1.75f;

    const float OpaqueThreshold = 0.999f;

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");

    sealed class RendererSlot
    {
        public Renderer renderer;
        public Material opaqueMat;
        public Material fadeMat;
        public Color baseColor;
    }

    sealed class Chunk
    {
        public readonly List<RendererSlot> renderers = new List<RendererSlot>();
        public readonly List<Vector3> cells = new List<Vector3>();
        public float alpha = 1f;
        public bool transparent;
    }

    readonly List<Chunk> chunks = new List<Chunk>();
    readonly List<Vector3> focus = new List<Vector3>();
    readonly Dictionary<Material, Material> transparentCache = new Dictionary<Material, Material>();
    MaterialPropertyBlock block;

    MapRenderResources resources;
    Material opaqueMat;
    Material fadeMat;
    Color color;
    GameObject prefab;
    float prefabScale = 1f;
    float prefabYOffset;

    public void Init(MapGrid grid, List<Vector2Int> cells, float height, Color grassColor,
                     Material baseMaterial, Material fadeMaterial, GameObject grassPrefab = null)
    {
        resources = GetComponentInParent<MapRenderResources>();
        if (resources == null) resources = gameObject.AddComponent<MapRenderResources>();
        color = grassColor;
        prefab = grassPrefab;

        if (prefab != null)
        {
            MeasurePrefab(prefab, out prefabScale, out prefabYOffset);
        }
        else
        {
            opaqueMat = resources.Own(MapBuilder.CreateMaterial(baseMaterial, grassColor, "Grass"));

            if (fadeMaterial != null)
            {
                fadeMat = resources.Own(new Material(fadeMaterial));
            }
            else
            {
                fadeMat = resources.Own(MapBuilder.CreateMaterial(baseMaterial, grassColor, "GrassFade"));
                MakeTransparent(fadeMat);
            }
        }

        int size = Mathf.Max(1, chunkSize);
        var groups = new Dictionary<Vector2Int, List<Vector2Int>>();
        foreach (Vector2Int c in cells)
        {
            var key = new Vector2Int(c.x / size, c.y / size);
            List<Vector2Int> list;
            if (!groups.TryGetValue(key, out list))
            {
                list = new List<Vector2Int>();
                groups[key] = list;
            }
            list.Add(c);
        }

        foreach (var kv in groups)
            chunks.Add(prefab != null ? CreatePrefabChunk(grid, kv.Key, kv.Value) : CreateChunk(grid, kv.Key, kv.Value, height));
    }

    Chunk CreateChunk(MapGrid grid, Vector2Int key, List<Vector2Int> cells, float height)
    {
        var chunk = new Chunk();
        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var tris = new List<int>();

        foreach (Vector2Int c in cells)
        {
            Vector3 center = MapBuilder.CellCenter(grid, c.x + 0.5f, c.y + 0.5f);
            chunk.cells.Add(center);

            float h = MapBuilder.Cell * 0.5f;
            float x0 = center.x - h, x1 = center.x + h;
            float z0 = center.z - h, z1 = center.z + h;


            Quad(verts, norms, tris, new Vector3(x0, height, z0), new Vector3(x0, height, z1),
                 new Vector3(x1, height, z1), new Vector3(x1, height, z0), Vector3.up);

            if (!IsGrass(grid, c.x, c.y + 1))
                Quad(verts, norms, tris, new Vector3(x0, 0f, z0), new Vector3(x1, 0f, z0),
                     new Vector3(x1, height, z0), new Vector3(x0, height, z0), Vector3.back);
            if (!IsGrass(grid, c.x, c.y - 1))
                Quad(verts, norms, tris, new Vector3(x0, 0f, z1), new Vector3(x0, height, z1),
                     new Vector3(x1, height, z1), new Vector3(x1, 0f, z1), Vector3.forward);
            if (!IsGrass(grid, c.x + 1, c.y))
                Quad(verts, norms, tris, new Vector3(x1, 0f, z0), new Vector3(x1, 0f, z1),
                     new Vector3(x1, height, z1), new Vector3(x1, height, z0), Vector3.right);
            if (!IsGrass(grid, c.x - 1, c.y))
                Quad(verts, norms, tris, new Vector3(x0, 0f, z0), new Vector3(x0, height, z0),
                     new Vector3(x0, height, z1), new Vector3(x0, 0f, z1), Vector3.left);
        }

        var go = new GameObject("Grass_" + key.x + "_" + key.y);
        go.transform.SetParent(transform, false);

        var mesh = resources.Own(new Mesh { name = "Map_Grass_" + key.x + "_" + key.y });
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        if (Application.isPlaying) mesh.UploadMeshData(true);

        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = opaqueMat;
        chunk.renderers.Add(new RendererSlot
        {
            renderer = mr,
            opaqueMat = opaqueMat,
            fadeMat = fadeMat,
            baseColor = color
        });
        return chunk;
    }

    Chunk CreatePrefabChunk(MapGrid grid, Vector2Int key, List<Vector2Int> cells)
    {
        var chunk = new Chunk();
        var go = new GameObject("Grass_" + key.x + "_" + key.y);
        go.transform.SetParent(transform, false);

        foreach (Vector2Int c in cells)
        {
            Vector3 center = MapBuilder.CellCenter(grid, c.x + 0.5f, c.y + 0.5f);
            chunk.cells.Add(center);

            int hash = (c.x * 73856093) ^ (c.y * 19349663);
            float angle = (hash & 3) * 90f;
            GameObject instance = Instantiate(prefab, go.transform);
            instance.name = "Tree_" + c.x + "_" + c.y;
            instance.transform.position = center + Vector3.up * (prefabYOffset * prefabHeightMultiplier);
            instance.transform.rotation = Quaternion.Euler(0f, angle, 0f);
            instance.transform.localScale = new Vector3(prefabScale, prefabScale * prefabHeightMultiplier, prefabScale);

            foreach (Collider col in instance.GetComponentsInChildren<Collider>(true))
                Destroy(col);

            foreach (Renderer r in instance.GetComponentsInChildren<Renderer>(true))
            {
                Material srcMat = r.sharedMaterial;
                if (srcMat == null) continue;
                chunk.renderers.Add(new RendererSlot
                {
                    renderer = r,
                    opaqueMat = srcMat,
                    fadeMat = GetOrCreateTransparent(srcMat),
                    baseColor = ReadBaseColor(srcMat)
                });
            }
        }

        return chunk;
    }

    static void MeasurePrefab(GameObject source, out float scale, out float yOffset)
    {
        GameObject temp = Instantiate(source, Vector3.zero, Quaternion.identity);
        Renderer[] renderers = temp.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            DestroyImmediate(temp);
            scale = 1f;
            yOffset = 0f;
            return;
        }

        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            b.Encapsulate(renderers[i].bounds);

        float maxXZ = Mathf.Max(b.size.x, b.size.z);
        scale = maxXZ > 0.01f ? (MapBuilder.Cell / maxXZ) * 1.15f : 1f;
        yOffset = -b.min.y * scale;
        DestroyImmediate(temp);
    }

    Material GetOrCreateTransparent(Material source)
    {
        Material cached;
        if (transparentCache.TryGetValue(source, out cached) && cached != null)
            return cached;

        var copy = resources.Own(new Material(source) { name = source.name + "_Fade" });
        MakeTransparent(copy);
        transparentCache[source] = copy;
        return copy;
    }

    static Color ReadBaseColor(Material m)
    {
        if (m.HasProperty(BaseColorId)) return m.GetColor(BaseColorId);
        if (m.HasProperty(ColorId)) return m.GetColor(ColorId);
        return Color.white;
    }

    static bool IsGrass(MapGrid g, int x, int y)
    {
        return g.InBounds(x, y) && g.Get(x, y) == Tile.Grass;
    }

    static void Quad(List<Vector3> verts, List<Vector3> norms, List<int> tris,
                     Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
    {
        int i = verts.Count;
        verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
        for (int k = 0; k < 4; k++) norms.Add(normal);


        if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) >= 0f)
        {
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
            tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
        }
        else
        {
            tris.Add(i); tris.Add(i + 2); tris.Add(i + 1);
            tris.Add(i); tris.Add(i + 3); tris.Add(i + 2);
        }
    }

    void LateUpdate()
    {
        CollectFocus();

        float step = fadeSpeed * Time.deltaTime;

        foreach (Chunk chunk in chunks)
        {
            float target = TargetAlpha(chunk);
            if (Mathf.Approximately(chunk.alpha, target)) continue;

            chunk.alpha = Mathf.MoveTowards(chunk.alpha, target, step);
            Apply(chunk);
        }
    }


    void CollectFocus()
    {
        focus.Clear();
        foreach (PlayerIdentity p in PlayerIdentity.All)
        {
            if (p == null) continue;

            GrassStealth stealth;
            if (!p.TryGetComponent(out stealth)) continue;
            if (!stealth.InGrass || !stealth.VisibleToViewer) continue;

            Health health;
            if (p.TryGetComponent(out health) && health.IsDead) continue;

            focus.Add(p.transform.position);
        }
    }

    float TargetAlpha(Chunk chunk)
    {
        if (focus.Count == 0) return 1f;

        float minSqr = float.MaxValue;
        for (int f = 0; f < focus.Count; f++)
        {
            Vector3 p = focus[f];
            for (int i = 0; i < chunk.cells.Count; i++)
            {
                float dx = chunk.cells[i].x - p.x;
                float dz = chunk.cells[i].z - p.z;
                float sqr = dx * dx + dz * dz;
                if (sqr < minSqr) minSqr = sqr;
            }
        }

        float t = Mathf.InverseLerp(fadeRadius, fadeRadius + Mathf.Max(0.01f, fadeFalloff), Mathf.Sqrt(minSqr));
        t = t * t * (3f - 2f * t);
        return Mathf.Lerp(fadedAlpha, 1f, t);
    }

    void Apply(Chunk chunk)
    {
        if (chunk.alpha >= OpaqueThreshold)
        {
            chunk.alpha = 1f;
            if (chunk.transparent)
            {
                chunk.transparent = false;
                for (int i = 0; i < chunk.renderers.Count; i++)
                {
                    RendererSlot slot = chunk.renderers[i];
                    if (slot.renderer == null) continue;
                    slot.renderer.sharedMaterial = slot.opaqueMat;
                    slot.renderer.SetPropertyBlock(null);
                }
            }
            return;
        }

        if (!chunk.transparent)
        {
            chunk.transparent = true;
            for (int i = 0; i < chunk.renderers.Count; i++)
            {
                RendererSlot slot = chunk.renderers[i];
                if (slot.renderer == null) continue;
                slot.renderer.sharedMaterial = slot.fadeMat;
            }
        }

        if (block == null) block = new MaterialPropertyBlock();
        for (int i = 0; i < chunk.renderers.Count; i++)
        {
            RendererSlot slot = chunk.renderers[i];
            if (slot.renderer == null) continue;
            Color c = slot.baseColor;
            c.a *= chunk.alpha;
            block.Clear();
            block.SetColor(BaseColorId, c);
            block.SetColor(ColorId, c);
            slot.renderer.SetPropertyBlock(block);
        }
    }

    static void MakeTransparent(Material m)
    {
        if (m.HasProperty("_Surface"))
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetShaderPassEnabled("DepthOnly", false);
        }
        else if (m.HasProperty("_Mode"))
        {
            m.SetFloat("_Mode", 3f);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_ALPHABLEND_ON");
            m.SetOverrideTag("RenderType", "Transparent");
        }
        m.renderQueue = (int)RenderQueue.Transparent;
    }
}
