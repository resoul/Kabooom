using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public static class MapNavMesh
{
    static NavMeshData data;
    static NavMeshDataInstance instance;
    static Vector2 half;

    public static bool Ready { get; private set; }

    public static bool Build(MapGrid grid, float agentRadius, float agentHeight = 1.8f)
    {
        Clear();

        float w = grid.Cols * MapBuilder.Cell;
        float h = grid.Rows * MapBuilder.Cell;
        half = new Vector2(w * 0.5f, h * 0.5f);

        var sources = new List<NavMeshBuildSource>();
        sources.Add(new NavMeshBuildSource
        {
            shape = NavMeshBuildSourceShape.Box,
            size = new Vector3(w, 0.1f, h),
            transform = Matrix4x4.TRS(new Vector3(0f, -0.05f, 0f), Quaternion.identity, Vector3.one),
            area = 0
        });

        AddBlockers(grid, sources, NavMesh.GetAreaFromName("Not Walkable"));

        NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
        settings.agentRadius = agentRadius;
        settings.agentHeight = agentHeight;

        var bounds = new Bounds(Vector3.zero, new Vector3(w + 2f, 6f, h + 2f));
        data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
        instance = NavMesh.AddNavMeshData(data);

        int triangles = NavMesh.CalculateTriangulation().indices.Length / 3;
        Ready = triangles > 0;
        Debug.Log("MapNavMesh: built, triangles " + triangles);
        return Ready;
    }

    public static void Clear()
    {
        Ready = false;
        if (instance.valid) instance.Remove();
        if (data != null)
        {
            if (Application.isPlaying) Object.Destroy(data);
            else Object.DestroyImmediate(data);
            data = null;
        }
    }

    public static bool TryRandomPoint(out Vector3 point)
    {
        for (int i = 0; i < 12; i++)
        {
            var candidate = new Vector3(Random.Range(-half.x, half.x), 0f, Random.Range(-half.y, half.y));
            NavMeshHit hit;
            if (NavMesh.SamplePosition(candidate, out hit, 2f, NavMesh.AllAreas))
            {
                point = hit.position;
                return true;
            }
        }
        point = Vector3.zero;
        return false;
    }

    static void AddBlockers(MapGrid g, List<NavMeshBuildSource> sources, int area)
    {
        var used = new bool[g.Cols * g.Rows];

        for (int y = 0; y < g.Rows; y++)
        {
            for (int x = 0; x < g.Cols; x++)
            {
                if (used[y * g.Cols + x] || !MapGrid.BlocksMovement(g.Get(x, y))) continue;

                int w = 1;
                while (x + w < g.Cols && !used[y * g.Cols + x + w] && MapGrid.BlocksMovement(g.Get(x + w, y))) w++;

                int h = 1;
                bool ok = true;
                while (y + h < g.Rows && ok)
                {
                    for (int i = 0; i < w; i++)
                    {
                        if (used[(y + h) * g.Cols + x + i] || !MapGrid.BlocksMovement(g.Get(x + i, y + h)))
                        {
                            ok = false;
                            break;
                        }
                    }
                    if (ok) h++;
                }

                for (int dy = 0; dy < h; dy++)
                    for (int dx = 0; dx < w; dx++)
                        used[(y + dy) * g.Cols + x + dx] = true;

                Vector3 center = MapBuilder.CellCenter(g, x + w / 2f, y + h / 2f);
                center.y = 0.5f;

                sources.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.ModifierBox,
                    size = new Vector3(w * MapBuilder.Cell, 3f, h * MapBuilder.Cell),
                    transform = Matrix4x4.TRS(center, Quaternion.identity, Vector3.one),
                    area = area
                });
            }
        }
    }
}
