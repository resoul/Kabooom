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

    static readonly Dictionary<GameObject, Bounds> prefabBounds = new();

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

    public struct PerimeterPrefabs
    {
        public GameObject barrier;
        public GameObject barrierColumn;
        public GameObject barrierHalf;
        public GameObject barrierColumnHalf;
        public GameObject barrierCorner;
    }

    public struct DecorPrefabs
    {
        public GameObject barrel;
        public GameObject boxSmall;
        public GameObject boxStacked;
        public GameObject cratesStacked;
        public GameObject lootCrate;
        public GameObject coin;
        public int lootCrateHp;
        public GameObject[] waterDecor;
        public GameObject[] steel;
        public GameObject[] walls;
        public GameObject[] flowerDecor;
        public GameObject jumpPad;
        public GameObject objective;
        public GameObject[] hills;
        public GameObject[] mountains;
        public GameObject[] clouds;
    }

    public static GameObject Build(MapGrid grid, Material baseMaterial = null, bool setupCamera = true, Material grassFadeMaterial = null, float grassHeight = DefaultGrassHeight, Texture2D floorTexture = null, GameObject grassPrefab = null, PerimeterPrefabs perimeter = default, DecorPrefabs decor = default)
    {
        DestroyOld();
        prefabBounds.Clear();

        var root = new GameObject(RootName);
        var resources = root.AddComponent<MapRenderResources>();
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
        bool denseCrates = decor.boxSmall != null && HasDenseCrates(grid);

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

                if (t == Tile.PowerCrate)
                {
                    SpawnLootCrate(c, root.transform, visual, decor, baseMaterial, resources);
                    continue;
                }

                if (t == Tile.Barrel && decor.barrel != null)
                {
                    SpawnDecorProp(decor.barrel, c, x, y, visual, 0.92f, "Barrel");
                    continue;
                }

                if (t == Tile.Crate)
                {
                    GameObject crateModel = PickCrateDecor(x, y, decor, denseCrates);
                    if (crateModel != null)
                    {
                        SpawnDecorProp(crateModel, c, x, y, visual, 0.96f, "Crate");
                        continue;
                    }
                }

                if (t == Tile.Water && decor.waterDecor != null && decor.waterDecor.Length > 0)
                    TrySpawnWaterDecor(c, x, y, visual, decor.waterDecor);

                if (t == Tile.RedBlock && decor.walls != null && decor.walls.Length > 0)
                {
                    GameObject wallModel = PickFromArray(x, y, decor.walls);
                    if (wallModel != null)
                    {
                        SpawnWallProp(wallModel, grid, c, x, y, visual);
                        continue;
                    }
                }

                if (t == Tile.JumpPad && decor.jumpPad != null)
                {
                    SpawnDecorProp(decor.jumpPad, c + Vector3.up * 0.01f, x, y, visual, 0.92f, "JumpPad");
                    continue;
                }

                if (t == Tile.Objective && decor.objective != null)
                {
                    SpawnDecorProp(decor.objective, c + Vector3.up * 0.01f, x, y, visual, 0.96f, "Objective");
                    continue;
                }

                if (t == Tile.Steel && decor.steel != null && decor.steel.Length > 0)
                {
                    GameObject steelModel = PickFromArray(x, y, decor.steel);
                    if (steelModel != null)
                    {
                        SpawnDecorProp(steelModel, c, x, y, visual, 0.95f, "Steel");
                        continue;
                    }
                }

                if (t == Tile.Flower)
                {
                    if (decor.flowerDecor != null && decor.flowerDecor.Length > 0)
                    {
                        GameObject flowerModel = PickFromArray(x, y, decor.flowerDecor);
                        if (flowerModel != null)
                        {
                            SpawnDecorProp(flowerModel, c, x, y, visual, 0.72f, "Decor");
                            continue;
                        }
                    }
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
            string key = kv.Key;
            bool texturedFloor = key == "Floor" && floorTexture != null;
            bool water = key == "Water";
            Color color = texturedFloor ? Color.white : water ? new Color(0.14f, 0.56f, 0.85f) : kv.Value.color;
            string materialName = texturedFloor ? "FloorTextured" : water ? "WaterSurface" : key;
            Material material = resources.Own(CreateMaterial(baseMaterial, color, materialName));
            if (texturedFloor)
                SetTiledTexture(material, floorTexture, W, H);
            else if (water)
            {
                if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.85f);
                if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.85f);
            }

            CreateBatchObject(key, kv.Value, visual, material, resources);
        }

        if (grassCells.Count > 0)
        {
            var grassRoot = Group(visual, "Grass");
            grassRoot.gameObject.AddComponent<GrassFader>()
                .Init(grid, grassCells, grassHeight, GrassColor, baseMaterial, grassFadeMaterial, grassPrefab);
        }

        BuildColliders(grid, colliders);
        BuildSpawns(grid, spawns);
        BuildBounds(W, H, bounds, visual, perimeter);
        BuildSurrounding(W, H, visual, baseMaterial, floorTexture, decor, resources);
        prefabBounds.Clear();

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
        if (t == Tile.PowerCrate) return false;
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

    static void BuildSurrounding(float W, float H, Transform visualParent, Material baseMaterial, Texture2D floorTexture, DecorPrefabs decor, MapRenderResources resources)
    {
        Transform root = Group(visualParent, "OutsideBackground");

        float outerW = W + 48f;
        float outerH = H + 48f;
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "OuterGround";
        Object.Destroy(ground.GetComponent<Collider>());
        ground.transform.SetParent(root, false);
        ground.transform.position = new Vector3(0f, -0.14f, 0f);
        ground.transform.localScale = new Vector3(outerW, 0.1f, outerH);

        if (ground.TryGetComponent(out Renderer rend))
        {
            Color tint = floorTexture != null ? new Color(0.8f, 0.76f, 0.7f) : new Color(0.48f, 0.44f, 0.38f);
            Material mat = resources.Own(CreateMaterial(baseMaterial, tint, "OuterFloor"));
            if (floorTexture != null) SetTiledTexture(mat, floorTexture, outerW, outerH);
            rend.sharedMaterial = mat;
        }

        SpawnOutsideRing(root, W, H, 3.8f, 4.5f, 3.8f, -0.09f, decor.hills, "Hill");
        SpawnOutsideRing(root, W, H, 8.5f, 6.5f, 6.5f, -0.09f, decor.mountains, "Mountain");
        SpawnOutsideRing(root, W, H, 6.0f, 12.0f, 4.5f, 7.2f, decor.clouds, "Cloud");
    }

    static void SetTiledTexture(Material material, Texture2D texture, float width, float height)
    {
        var scale = new Vector2(width / 5f, height / 5f);
        material.mainTexture = texture;
        material.mainTextureScale = scale;
        if (!material.HasProperty("_BaseMap")) return;
        material.SetTexture("_BaseMap", texture);
        material.SetTextureScale("_BaseMap", scale);
    }

    static void SpawnOutsideRing(Transform root, float W, float H, float offset, float spacing, float targetWidth, float baseY, GameObject[] prefabs, string prefix)
    {
        if (prefabs == null || prefabs.Length == 0) return;

        float halfW = W * 0.5f + offset;
        float halfH = H * 0.5f + offset;

        int idx = 0;
        for (float x = -halfW; x <= halfW; x += spacing)
        {
            SpawnOutsideProp(prefabs, idx++, new Vector3(x, baseY, halfH), targetWidth, root, prefix);
            SpawnOutsideProp(prefabs, idx++, new Vector3(x, baseY, -halfH), targetWidth, root, prefix);
        }
        for (float z = -halfH + spacing; z <= halfH - spacing; z += spacing)
        {
            SpawnOutsideProp(prefabs, idx++, new Vector3(halfW, baseY, z), targetWidth, root, prefix);
            SpawnOutsideProp(prefabs, idx++, new Vector3(-halfW, baseY, z), targetWidth, root, prefix);
        }
    }

    static void SpawnOutsideProp(GameObject[] prefabs, int seedIndex, Vector3 pos, float targetWidth, Transform root, string prefix)
    {
        GameObject prefab = prefabs[seedIndex % prefabs.Length];
        if (prefab == null) return;

        int hash = Mathf.Abs((seedIndex + 1) * 73856093);
        float jitterX = ((hash % 100) / 100f - 0.5f) * 1.1f;
        float jitterZ = (((hash / 100) % 100) / 100f - 0.5f) * 1.1f;
        float yaw = ((hash >> 4) & 7) * 45f;

        Bounds b = MeasurePrefabBounds(prefab);
        float maxXZ = Mathf.Max(b.size.x, b.size.z);
        float scale = maxXZ > 0.01f ? targetWidth / maxXZ : 1f;
        float yOffset = pos.y - b.min.y * scale;

        GameObject go = Object.Instantiate(prefab, new Vector3(pos.x + jitterX, yOffset, pos.z + jitterZ), Quaternion.Euler(0f, yaw, 0f), root);
        go.name = prefix + "_" + seedIndex;
        go.transform.localScale = Vector3.one * scale;
        StripColliders(go);
    }

    static void BuildBounds(float W, float H, Transform parent, Transform visualParent, PerimeterPrefabs perimeter)
    {
        const float t = 2f, h = 6f;
        AddWall(parent, new Vector3(-W / 2f - t / 2f, h / 2f, 0), new Vector3(t, h, H + 2 * t));
        AddWall(parent, new Vector3(W / 2f + t / 2f, h / 2f, 0), new Vector3(t, h, H + 2 * t));
        AddWall(parent, new Vector3(0, h / 2f, H / 2f + t / 2f), new Vector3(W + 2 * t, h, t));
        AddWall(parent, new Vector3(0, h / 2f, -H / 2f - t / 2f), new Vector3(W + 2 * t, h, t));

        BuildPerimeter(W, H, visualParent, perimeter);
    }

    static void BuildPerimeter(float W, float H, Transform visualParent, PerimeterPrefabs p)
    {
        GameObject mainSeg = p.barrier != null ? p.barrier : p.barrierColumn;
        if (mainSeg == null) return;

        Bounds mainBounds = MeasurePrefabBounds(mainSeg);
        float targetHeight = 1.25f;
        float baseScale = mainBounds.size.y > 0.01f ? targetHeight / mainBounds.size.y : 0.5f;
        bool lengthAlongX = mainBounds.size.x >= mainBounds.size.z;
        float rawLen = lengthAlongX ? mainBounds.size.x : mainBounds.size.z;
        float rawThick = lengthAlongX ? mainBounds.size.z : mainBounds.size.x;
        if (rawLen < 0.01f) return;

        float segLen = rawLen * baseScale;
        float edgeOffset = rawThick * baseScale * 0.5f;
        float yOffset = -mainBounds.min.y * baseScale;

        Transform root = Group(visualParent, "Perimeter");

        float cornerArm = 0f;
        if (p.barrierCorner != null)
        {
            Bounds cb = MeasurePrefabBounds(p.barrierCorner);
            cornerArm = Mathf.Max(cb.size.x, cb.size.z) * baseScale * 0.5f;
            float cy = -cb.min.y * baseScale;
            PlaceCorner(p.barrierCorner, root, cb, new Vector3(-W / 2f - edgeOffset, cy, H / 2f + edgeOffset), +1f, -1f, baseScale);
            PlaceCorner(p.barrierCorner, root, cb, new Vector3(W / 2f + edgeOffset, cy, H / 2f + edgeOffset), -1f, -1f, baseScale);
            PlaceCorner(p.barrierCorner, root, cb, new Vector3(W / 2f + edgeOffset, cy, -H / 2f - edgeOffset), -1f, +1f, baseScale);
            PlaceCorner(p.barrierCorner, root, cb, new Vector3(-W / 2f - edgeOffset, cy, -H / 2f - edgeOffset), +1f, +1f, baseScale);
        }

        float spanW = Mathf.Max(segLen, W - cornerArm * 2f);
        float spanH = Mathf.Max(segLen, H - cornerArm * 2f);

        PlaceSide(root, p, lengthAlongX, baseScale, segLen, yOffset, spanW,
            new Vector3(-spanW * 0.5f, 0f, H / 2f + edgeOffset), Vector3.right, 0f);
        PlaceSide(root, p, lengthAlongX, baseScale, segLen, yOffset, spanW,
            new Vector3(-spanW * 0.5f, 0f, -H / 2f - edgeOffset), Vector3.right, 180f);
        PlaceSide(root, p, lengthAlongX, baseScale, segLen, yOffset, spanH,
            new Vector3(W / 2f + edgeOffset, 0f, -spanH * 0.5f), Vector3.forward, 90f);
        PlaceSide(root, p, lengthAlongX, baseScale, segLen, yOffset, spanH,
            new Vector3(-W / 2f - edgeOffset, 0f, -spanH * 0.5f), Vector3.forward, -90f);
    }

    static void PlaceSide(Transform root, PerimeterPrefabs p, bool lengthAlongX, float baseScale,
                          float segLen, float yOffset, float span, Vector3 start, Vector3 dir, float yaw)
    {
        int count = Mathf.Max(1, Mathf.RoundToInt(span / segLen));
        float step = span / count;
        float lenMult = step / segLen;
        float baseYaw = (lengthAlongX ? 0f : 90f) + yaw;

        for (int i = 0; i < count; i++)
        {
            GameObject prefab = (i % 2 == 1 && p.barrierColumn != null)
                ? p.barrierColumn
                : (p.barrier != null ? p.barrier : p.barrierColumn);
            if (i == 0 && p.barrierColumnHalf != null && count > 2 && lenMult < 0.7f)
                prefab = p.barrierColumnHalf;

            Vector3 pos = start + dir * ((i + 0.5f) * step);
            pos.y = yOffset;

            GameObject go = Object.Instantiate(prefab, pos, Quaternion.Euler(0f, baseYaw, 0f), root);
            go.transform.localScale = lengthAlongX
                ? new Vector3(baseScale * lenMult, baseScale, baseScale)
                : new Vector3(baseScale, baseScale, baseScale * lenMult);
            StripColliders(go);
        }
    }

    static void PlaceCorner(GameObject prefab, Transform root, Bounds cb, Vector3 pos,
                            float wantXDir, float wantZDir, float scale)
    {
        float localX = cb.center.x >= 0f ? 1f : -1f;
        float localZ = cb.center.z >= 0f ? 1f : -1f;
        float bestYaw = 0f;
        float bestScore = -999f;
        for (int k = 0; k < 4; k++)
        {
            float yaw = k * 90f;
            Vector3 rotated = Quaternion.Euler(0f, yaw, 0f) * new Vector3(localX, 0f, localZ);
            float score = rotated.x * wantXDir + rotated.z * wantZDir;
            if (score > bestScore)
            {
                bestScore = score;
                bestYaw = yaw;
            }
        }

        GameObject go = Object.Instantiate(prefab, pos, Quaternion.Euler(0f, bestYaw, 0f), root);
        go.transform.localScale = Vector3.one * scale;
        StripColliders(go);
    }

    static Bounds MeasurePrefabBounds(GameObject prefab)
    {
        if (prefabBounds.TryGetValue(prefab, out Bounds cached)) return cached;
        GameObject temp = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
        Renderer[] renderers = temp.GetComponentsInChildren<Renderer>(true);
        Bounds b = renderers.Length > 0 ? renderers[0].bounds : new Bounds(Vector3.zero, Vector3.one);
        for (int i = 1; i < renderers.Length; i++)
            b.Encapsulate(renderers[i].bounds);
        Object.DestroyImmediate(temp);
        prefabBounds.Add(prefab, b);
        return b;
    }

    static void TrySpawnWaterDecor(Vector3 center, int x, int y, Transform parent, GameObject[] prefabs)
    {
        int hash = Mathf.Abs((x * 73856093) ^ (y * 19349663));
        if ((hash % 10) >= 4) return;

        GameObject prefab = prefabs[(hash / 10) % prefabs.Length];
        if (prefab == null) return;

        Bounds b = MeasurePrefabBounds(prefab);
        float maxXZ = Mathf.Max(b.size.x, b.size.z);
        float scale = maxXZ > 0.01f ? (Cell * 0.65f) / maxXZ : 1f;
        float yOffset = -b.min.y * scale + 0.01f;
        float yaw = ((hash >> 3) & 7) * 45f;

        GameObject go = Object.Instantiate(prefab, center + Vector3.up * yOffset, Quaternion.Euler(0f, yaw, 0f), parent);
        go.name = "WaterDecor_" + x + "_" + y;
        go.transform.localScale = Vector3.one * scale;
        StripColliders(go);
    }

    static void SpawnWallProp(GameObject prefab, MapGrid grid, Vector3 center, int x, int y, Transform parent)
    {
        Bounds b = MeasurePrefabBounds(prefab);
        bool lengthAlongX = b.size.x >= b.size.z;
        float rawLen = lengthAlongX ? b.size.x : b.size.z;
        float rawThick = lengthAlongX ? b.size.z : b.size.x;
        float lenScale = rawLen > 0.01f ? Cell / rawLen : 1f;
        float thickScale = rawThick > 0.01f ? Mathf.Min(lenScale, (Cell * 0.95f) / rawThick) : lenScale;
        float heightScale = b.size.y > 0.01f ? Mathf.Max(lenScale, 1.25f / b.size.y) : lenScale;

        bool hasH = (grid.InBounds(x - 1, y) && grid.Get(x - 1, y) == Tile.RedBlock) ||
                    (grid.InBounds(x + 1, y) && grid.Get(x + 1, y) == Tile.RedBlock);
        bool hasV = (grid.InBounds(x, y - 1) && grid.Get(x, y - 1) == Tile.RedBlock) ||
                    (grid.InBounds(x, y + 1) && grid.Get(x, y + 1) == Tile.RedBlock);

        float yaw = lengthAlongX ? 0f : 90f;
        if (hasV && !hasH) yaw += 90f;

        float yOffset = -b.min.y * heightScale;
        GameObject go = Object.Instantiate(prefab, center + Vector3.up * yOffset, Quaternion.Euler(0f, yaw, 0f), parent);
        go.name = "Wall_" + x + "_" + y;
        go.transform.localScale = lengthAlongX
            ? new Vector3(lenScale, heightScale, thickScale)
            : new Vector3(thickScale, heightScale, lenScale);
        StripColliders(go);
    }

    static GameObject PickFromArray(int x, int y, GameObject[] items)
    {
        if (items == null || items.Length == 0) return null;
        int hash = Mathf.Abs((x * 73856093) ^ (y * 19349663));
        return items[hash % items.Length];
    }

    static bool HasDenseCrates(MapGrid grid)
    {
        const int detailedCrateThreshold = 200;
        int count = 0;
        for (int y = 0; y < grid.Rows; y++)
            for (int x = 0; x < grid.Cols; x++)
                if (grid.Get(x, y) == Tile.Crate && ++count >= detailedCrateThreshold)
                    return true;

        return false;
    }

    static GameObject PickCrateDecor(int x, int y, DecorPrefabs d, bool denseCrates)
    {
        int hash = (x * 73856093) ^ (y * 19349663);
        // Keep a deterministic mix of stacks on dense maps without changing crate cells.
        if (denseCrates && ((hash >> 11) & 3) != 0) return d.boxSmall;

        int count = 0;
        if (d.boxSmall != null) count++;
        if (d.boxStacked != null) count++;
        if (d.cratesStacked != null) count++;
        if (count == 0) return null;

        int h = Mathf.Abs(hash) % count;
        if (d.boxSmall != null && h-- == 0) return d.boxSmall;
        if (d.boxStacked != null && h-- == 0) return d.boxStacked;
        return d.cratesStacked != null ? d.cratesStacked : (d.boxStacked != null ? d.boxStacked : d.boxSmall);
    }

    static void SpawnDecorProp(GameObject prefab, Vector3 center, int x, int y, Transform parent, float cellFit, string prefix)
    {
        Bounds b = MeasurePrefabBounds(prefab);
        float maxXZ = Mathf.Max(b.size.x, b.size.z);
        float scale = maxXZ > 0.01f ? (Cell * cellFit) / maxXZ : 1f;
        float yOffset = -b.min.y * scale;
        float yaw = (((x * 73856093) ^ (y * 19349663)) & 3) * 90f;

        GameObject go = Object.Instantiate(prefab, center + Vector3.up * yOffset, Quaternion.Euler(0f, yaw, 0f), parent);
        go.name = prefix + "_" + x + "_" + y;
        go.transform.localScale = Vector3.one * scale;
        StripColliders(go);
    }

    static void SpawnLootCrate(Vector3 center, Transform root, Transform visualParent, DecorPrefabs decor, Material baseMaterial, MapRenderResources resources)
    {
        var go = new GameObject("LootCrate");
        go.transform.SetParent(visualParent, false);
        go.transform.position = center;

        var col = go.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.5f, 0f);
        col.size = new Vector3(0.94f, 1f, 0.94f);

        GameObject model = decor.lootCrate != null ? decor.lootCrate : decor.boxSmall;
        if (model != null)
        {
            Bounds b = MeasurePrefabBounds(model);
            float maxXZ = Mathf.Max(b.size.x, b.size.z);
            float scale = maxXZ > 0.01f ? (Cell * 0.94f) / maxXZ : 1f;
            GameObject visual = Object.Instantiate(model, go.transform);
            visual.name = "Visual";
            visual.transform.localPosition = new Vector3(0f, -b.min.y * scale, 0f);
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one * scale;
            StripColliders(visual);
        }
        else
        {
            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(visual.GetComponent<Collider>());
            visual.transform.SetParent(go.transform, false);
            visual.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            visual.transform.localScale = new Vector3(0.94f, 1f, 0.94f);
            if (visual.TryGetComponent(out Renderer rend))
                rend.sharedMaterial = resources.Own(CreateMaterial(baseMaterial, OrangeColor, "PowerCrate"));
        }

        var crate = go.AddComponent<LootCrate>();
        crate.Init(decor.lootCrateHp > 0 ? decor.lootCrateHp : 5000, decor.coin, root);
    }

    static void StripColliders(GameObject go)
    {
        foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
            Object.Destroy(c);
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

        if (Application.isPlaying && !cam.TryGetComponent<BattleGraphics>(out _))
            cam.gameObject.AddComponent<BattleGraphics>();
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

    static void CreateBatchObject(string name, Batch b, Transform parent, Material material, MapRenderResources resources)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);

        var mesh = resources.Own(new Mesh { name = "Map_" + name });
        if ((long)b.mesh.vertexCount * b.items.Count >= ushort.MaxValue)
            mesh.indexFormat = IndexFormat.UInt32;
        mesh.CombineMeshes(b.items.ToArray(), true, true);
        if (Application.isPlaying) mesh.UploadMeshData(true);

        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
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

    public static void DestroyOld()
    {
        GameObject old;
        while ((old = GameObject.Find(RootName)) != null)
        {

            old.name = RootName + "_Old";
            if (old.TryGetComponent(out MapRenderResources resources)) resources.Release();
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
