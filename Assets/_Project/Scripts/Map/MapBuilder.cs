using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class MapBuilder
{
    public const string RootName = "BoomMap";
    public const float Cell = 1f;
    public const float WallHeight = 1f;
    public const float DefaultGrassHeight = 0.9f;
    public const float GrassHeightMargin = 0.15f;

    static readonly Color FloorColor = new Color(0.98f, 0.69f, 0.50f);
    static readonly Color GrassColor = new Color(0.27f, 0.66f, 0.18f);
    static readonly Color CrateColor = new Color(0.78f, 0.48f, 0.27f);
    static readonly Color BarrelColor = new Color(0.72f, 0.42f, 0.28f);
    static readonly Color OrangeColor = new Color(0.96f, 0.60f, 0.16f);
    static readonly Color RedBlockColor = new Color(0.72f, 0.34f, 0.27f);
    static readonly Color SteelColor = new Color(0.45f, 0.50f, 0.62f);
    static readonly Color WagonColor = new Color(0.58f, 0.28f, 0.14f);
    static readonly Color StemColor = new Color(0.20f, 0.55f, 0.15f);
    static readonly Color FlowerColor = new Color(0.90f, 0.18f, 0.28f);
    static readonly Color WaterColor = new Color(0.20f, 0.55f, 0.90f);
    static readonly Color JumpPadColor = new Color(0.98f, 0.80f, 0.15f);
    static readonly Color ObjectiveColor = new Color(1.00f, 0.85f, 0.20f);

    sealed class Batch
    {
        public Mesh mesh;
        public Color color;
        public readonly List<CombineInstance> items = new List<CombineInstance>();
    }

    struct Style
    {
        public Color color;
        public bool cylinder;
        public Vector3 size;
        public float bottom;
    }

    public static Vector3 CellCenter(MapGrid g, float col, float row)
    {
        return new Vector3((col - g.Cols / 2f) * Cell, 0f, (g.Rows / 2f - row) * Cell);
    }

    public static GameObject Build(MapGrid grid, Material baseMaterial = null, bool setupCamera = true, Material grassFadeMaterial = null, float grassHeight = DefaultGrassHeight, Texture2D floorTexture = null)
    {
        DestroyOld();

        var root = new GameObject(RootName);
        Transform visual = Group(root.transform, "Visual");
        Transform colliders = Group(root.transform, "Colliders");
        Transform spawns = Group(root.transform, "SpawnPoints");
        Transform bounds = Group(root.transform, "Bounds");

        Mesh cube = Prim(PrimitiveType.Cube);
        Mesh cylinder = Prim(PrimitiveType.Cylinder);
        Mesh sphere = Prim(PrimitiveType.Sphere);

        var batches = new Dictionary<string, Batch>();
        var grassCells = new List<Vector2Int>();
        float W = grid.Cols * Cell, H = grid.Rows * Cell;

        Add(batches, "Floor", cube, FloorColor,
            Matrix4x4.TRS(new Vector3(0, -0.05f, 0), Quaternion.identity, new Vector3(W, 0.1f, H)));

        var floorCol = new GameObject("FloorCollider");
        floorCol.transform.SetParent(colliders, false);
        var fc = floorCol.AddComponent<BoxCollider>();
        fc.center = new Vector3(0, -0.05f, 0);
        fc.size = new Vector3(W, 0.1f, H);

        for (int y = 0; y < grid.Rows; y++)
        {
            for (int x = 0; x < grid.Cols; x++)
            {
                Tile t = grid.Get(x, y);
                if (t == Tile.Empty) continue;
                Vector3 c = CellCenter(grid, x + 0.5f, y + 0.5f);

                if (t == Tile.Grass)
                {
                    grassCells.Add(new Vector2Int(x, y));
                    continue;
                }

                if (t == Tile.Flower)
                {
                    Add(batches, "FlowerStem", cylinder, StemColor,
                        Matrix4x4.TRS(c + Vector3.up * 0.2f, Quaternion.identity, new Vector3(0.12f, 0.2f, 0.12f)));
                    Add(batches, "FlowerBloom", sphere, FlowerColor,
                        Matrix4x4.TRS(c + Vector3.up * 0.5f, Quaternion.identity, Vector3.one * 0.45f));
                    continue;
                }

                Style st;
                if (!TryGetStyle(t, out st)) continue;

                Vector3 scale = st.cylinder ? new Vector3(st.size.x, st.size.y / 2f, st.size.z) : st.size;
                Vector3 pos = c + Vector3.up * (st.bottom + st.size.y / 2f);
                Add(batches, t.ToString(), st.cylinder ? cylinder : cube, st.color,
                    Matrix4x4.TRS(pos, Quaternion.identity, scale));
            }
        }

        foreach (var kv in batches)
        {
            GameObject obj = CreateBatchObject(kv.Key, kv.Value, visual, baseMaterial);
            if (kv.Key == "Floor" && floorTexture != null && obj.TryGetComponent(out Renderer floorRend))
            {
                Material floorMat = CreateMaterial(baseMaterial, Color.white, "FloorTextured");
                floorMat.mainTexture = floorTexture;
                floorMat.mainTextureScale = new Vector2(W / 5f, H / 5f);
                if (floorMat.HasProperty("_BaseMap"))
                {
                    floorMat.SetTexture("_BaseMap", floorTexture);
                    floorMat.SetTextureScale("_BaseMap", new Vector2(W / 5f, H / 5f));
                }
                floorRend.sharedMaterial = floorMat;
            }
        }

        if (grassCells.Count > 0)
        {
            var grassRoot = Group(visual, "Grass");
            grassRoot.gameObject.AddComponent<GrassFader>()
                .Init(grid, grassCells, grassHeight, GrassColor, baseMaterial, grassFadeMaterial);
        }

        BuildColliders(grid, colliders);
        BuildSpawns(grid, spawns);
        BuildBounds(W, H, bounds);

        if (setupCamera) SetupCamera();
        return root;
    }

    static bool TryGetStyle(Tile t, out Style s)
    {
        s = default(Style);
        switch (t)
        {
            case Tile.Crate: s.color = CrateColor; s.size = new Vector3(0.94f, 1f, 0.94f); return true;
            case Tile.PowerCrate: s.color = OrangeColor; s.size = new Vector3(0.94f, 1f, 0.94f); return true;
            case Tile.Barrel: s.color = BarrelColor; s.cylinder = true; s.size = new Vector3(0.85f, 1f, 0.85f); return true;
            case Tile.RedBlock: s.color = RedBlockColor; s.size = new Vector3(1f, 1f, 1f); return true;
            case Tile.Steel: s.color = SteelColor; s.size = new Vector3(1f, 1f, 1f); return true;
            case Tile.Water: s.color = WaterColor; s.size = new Vector3(1f, 0.1f, 1f); s.bottom = -0.05f; return true;
            case Tile.Wagon: s.color = WagonColor; s.size = new Vector3(1f, 0.8f, 1f); return true;
            case Tile.JumpPad: s.color = JumpPadColor; s.size = new Vector3(0.9f, 0.06f, 0.9f); return true;
            case Tile.Objective: s.color = ObjectiveColor; s.cylinder = true; s.size = new Vector3(0.8f, 0.06f, 0.8f); return true;
            default: return false;
        }
    }

    static bool ColliderInfo(Tile t, out bool trigger, out float height)
    {
        trigger = false;
        height = WallHeight;
        if (MapGrid.BlocksMovement(t)) return true;
        switch (t)
        {
            case Tile.Grass: trigger = true; return true;
            case Tile.JumpPad:
            case Tile.Objective: trigger = true; height = 0.5f; return true;
            default: return false;
        }
    }

    static void BuildColliders(MapGrid g, Transform parent)
    {
        var used = new bool[g.Cols * g.Rows];
        var holders = new Dictionary<Tile, GameObject>();

        for (int y = 0; y < g.Rows; y++)
        {
            for (int x = 0; x < g.Cols; x++)
            {
                if (used[y * g.Cols + x]) continue;
                Tile t = g.Get(x, y);
                bool trigger; float height;
                if (!ColliderInfo(t, out trigger, out height)) continue;

                int w = 1;
                while (x + w < g.Cols && !used[y * g.Cols + x + w] && g.Get(x + w, y) == t) w++;

                int h = 1;
                bool ok = true;
                while (y + h < g.Rows && ok)
                {
                    for (int i = 0; i < w; i++)
                    {
                        if (used[(y + h) * g.Cols + x + i] || g.Get(x + i, y + h) != t) { ok = false; break; }
                    }
                    if (ok) h++;
                }

                for (int dy = 0; dy < h; dy++)
                    for (int dx = 0; dx < w; dx++)
                        used[(y + dy) * g.Cols + x + dx] = true;

                GameObject holder;
                if (!holders.TryGetValue(t, out holder))
                {
                    holder = new GameObject("Col_" + t);
                    holder.transform.SetParent(parent, false);
                    holder.AddComponent<TileZone>().type = t;
                    holders[t] = holder;
                }

                var bc = holder.AddComponent<BoxCollider>();
                bc.isTrigger = trigger;
                bc.center = CellCenter(g, x + w / 2f, y + h / 2f) + Vector3.up * (height / 2f);
                bc.size = new Vector3(w * Cell, height, h * Cell);
            }
        }
    }

    static void BuildSpawns(MapGrid g, Transform parent)
    {
        foreach (SpawnCell s in g.Spawns)
        {
            string name = s.teamId == SpawnPoint.NoTeam
                ? "Spawn_FFA_S" + s.slot
                : "Spawn_T" + s.teamId + "_S" + s.slot;

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = CellCenter(g, s.x + 0.5f, s.y + 0.5f);

            var point = go.AddComponent<SpawnPoint>();
            point.teamId = s.teamId;
            point.slot = s.slot;
        }
    }

    static void BuildBounds(float W, float H, Transform parent)
    {
        const float t = 2f, h = 6f;
        AddWall(parent, new Vector3(-W / 2f - t / 2f, h / 2f, 0), new Vector3(t, h, H + 2 * t));
        AddWall(parent, new Vector3(W / 2f + t / 2f, h / 2f, 0), new Vector3(t, h, H + 2 * t));
        AddWall(parent, new Vector3(0, h / 2f, H / 2f + t / 2f), new Vector3(W + 2 * t, h, t));
        AddWall(parent, new Vector3(0, h / 2f, -H / 2f - t / 2f), new Vector3(W + 2 * t, h, t));
    }

    static void AddWall(Transform parent, Vector3 center, Vector3 size)
    {
        var go = new GameObject("BoundWall");
        go.transform.SetParent(parent, false);
        var bc = go.AddComponent<BoxCollider>();
        bc.center = center;
        bc.size = size;
    }

    static void SetupCamera()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
        }

        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.12f, 0.13f, 0.16f);

        if (cam.GetComponent<CameraFollow>() == null)
            cam.gameObject.AddComponent<CameraFollow>();
    }

    static void Add(Dictionary<string, Batch> batches, string key, Mesh mesh, Color color, Matrix4x4 m)
    {
        Batch b;
        if (!batches.TryGetValue(key, out b))
        {
            b = new Batch { mesh = mesh, color = color };
            batches[key] = b;
        }
        b.items.Add(new CombineInstance { mesh = mesh, subMeshIndex = 0, transform = m });
    }

    static GameObject CreateBatchObject(string name, Batch b, Transform parent, Material baseMaterial)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);

        var mesh = new Mesh { name = "Map_" + name, indexFormat = IndexFormat.UInt32 };
        mesh.CombineMeshes(b.items.ToArray(), true, true);

        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = CreateMaterial(baseMaterial, b.color, name);
        return go;
    }

    public static Material CreateMaterial(Material baseMaterial, Color color, string name)
    {
        Material m;
        if (baseMaterial != null)
        {
            m = new Material(baseMaterial);
        }
        else
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh);
        }

        m.name = "Map_" + name;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.1f);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        return m;
    }

    static Transform Group(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    static Mesh Prim(PrimitiveType type)
    {
        var go = GameObject.CreatePrimitive(type);
        Mesh m = go.GetComponent<MeshFilter>().sharedMesh;
        Kill(go);
        return m;
    }

    static void DestroyOld()
    {
        GameObject old;
        while ((old = GameObject.Find(RootName)) != null)
        {

            old.name = RootName + "_Old";
            Kill(old);
        }
    }

    static void Kill(Object o)
    {
        var go = o as GameObject;
        if (go != null) go.SetActive(false);
        if (Application.isPlaying) Object.Destroy(o);
        else Object.DestroyImmediate(o);
    }
}
