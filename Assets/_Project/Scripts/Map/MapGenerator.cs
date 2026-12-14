using System;
using System.Collections.Generic;

public enum Symmetry
{
    None,
    MirrorX,
    MirrorY,
    Rotate180,
    MirrorXY,
    Rotate90
}

[Serializable]
public class MapGenParams
{
    public int cols = 20;
    public int rows = 32;
    public Symmetry symmetry = Symmetry.Rotate180;
    public bool teamMatch = true;
    public int playersPerTeam = 3;
    public int ffaPlayers = 10;
    public int spawnClearRadius = 2;

    public int grassBlobs = 5;
    public int grassSize = 22;
    public int waterBlobs = 2;
    public int waterSize = 6;
    public int crateRects = 3;
    public int crateMin = 1;
    public int crateMax = 3;
    public int wallRects = 2;
    public int wallMin = 1;
    public int wallMax = 3;
    public int steelLines = 2;
    public int steelLength = 3;
    public int barrels = 2;
    public int powerCrates = 0;
    public int jumpPads = 1;
    public int flowers = 3;

    public bool centerObjective = false;
    public int objectiveRadius = 3;

    public MapGenParams Clone()
    {
        return (MapGenParams)MemberwiseClone();
    }
}

public sealed class MapRng
{
    uint s;

    public MapRng(int seed)
    {
        s = (uint)seed * 2654435761u + 0x9E3779B9u;
        if (s == 0) s = 1;
        Next(); Next(); Next();
    }

    public uint Next()
    {
        s ^= s << 13;
        s ^= s >> 17;
        s ^= s << 5;
        return s;
    }

    public int Range(int min, int max)
    {
        if (max <= min) return min;
        return min + (int)(Next() % (uint)(max - min));
    }

    public bool Chance(float p)
    {
        return (Next() & 0xFFFFFF) / (float)0x1000000 < p;
    }
}

public static class MapGenerator
{
    public static MapGrid Generate(MapGenParams p, int seed)
    {
        return new Gen(p, seed).Run();
    }

    sealed class Gen
    {
        static readonly int[] DX = { 1, -1, 0, 0 };
        static readonly int[] DY = { 0, 0, 1, -1 };

        readonly MapGenParams p;
        readonly MapRng rng;
        readonly MapGrid g;
        readonly bool[] protect;
        readonly int[] ox = new int[4];
        readonly int[] oy = new int[4];

        public Gen(MapGenParams p, int seed)
        {
            this.p = p;
            rng = new MapRng(seed);
            g = new MapGrid(Math.Max(8, p.cols), Math.Max(8, p.rows));
            protect = new bool[g.Cols * g.Rows];
        }

        public MapGrid Run()
        {
            PlaceSpawns();
            if (p.centerObjective) PlaceObjective();

            Blobs(Tile.Water, p.waterBlobs, p.waterSize);
            Rects(Tile.RedBlock, p.wallRects, p.wallMin, p.wallMax, 0.05f);
            Lines(Tile.Steel, p.steelLines, p.steelLength);
            Rects(Tile.Crate, p.crateRects, p.crateMin, p.crateMax, 0.15f);
            Blobs(Tile.Grass, p.grassBlobs, p.grassSize);

            Scatter(Tile.Barrel, p.barrels);
            Scatter(Tile.PowerCrate, p.powerCrates > 0 ? p.powerCrates : 2);
            Scatter(Tile.JumpPad, p.jumpPads);
            Scatter(Tile.Flower, p.flowers);

            EnsureConnected();
            return g;
        }

        int Images(int x, int y)
        {
            int c = g.Cols, r = g.Rows;
            ox[0] = x; oy[0] = y;
            Symmetry s = p.symmetry;
            if (s == Symmetry.Rotate90 && c != r) s = Symmetry.Rotate180;

            switch (s)
            {
                case Symmetry.MirrorX:
                    ox[1] = c - 1 - x; oy[1] = y; return 2;
                case Symmetry.MirrorY:
                    ox[1] = x; oy[1] = r - 1 - y; return 2;
                case Symmetry.Rotate180:
                    ox[1] = c - 1 - x; oy[1] = r - 1 - y; return 2;
                case Symmetry.MirrorXY:
                    ox[1] = c - 1 - x; oy[1] = y;
                    ox[2] = x; oy[2] = r - 1 - y;
                    ox[3] = c - 1 - x; oy[3] = r - 1 - y;
                    return 4;
                case Symmetry.Rotate90:
                    ox[1] = c - 1 - y; oy[1] = x;
                    ox[2] = c - 1 - x; oy[2] = c - 1 - y;
                    ox[3] = y; oy[3] = c - 1 - x;
                    return 4;
                default:
                    return 1;
            }
        }

        bool Paint(int x, int y, Tile tile)
        {
            if (!g.InBounds(x, y)) return false;
            int n = Images(x, y);
            bool primary = false;
            for (int i = 0; i < n; i++)
            {
                int X = ox[i], Y = oy[i];
                if (!g.InBounds(X, Y)) continue;
                if (protect[Y * g.Cols + X]) continue;
                if (g.Get(X, Y) != Tile.Empty) continue;
                g.Set(X, Y, tile);
                if (i == 0) primary = true;
            }
            return primary;
        }

        void ProtectCircle(int cx, int cy, int radius)
        {
            for (int y = cy - radius; y <= cy + radius; y++)
                for (int x = cx - radius; x <= cx + radius; x++)
                {
                    if (!g.InBounds(x, y)) continue;
                    int dx = x - cx, dy = y - cy;
                    if (dx * dx + dy * dy <= radius * radius) protect[y * g.Cols + x] = true;
                }
        }

        void AddSpawn(int team, int slot, int x, int y)
        {
            x = Math.Max(1, Math.Min(g.Cols - 2, x));
            y = Math.Max(1, Math.Min(g.Rows - 2, y));
            g.Spawns.Add(new SpawnCell { teamId = team, slot = slot, x = x, y = y });
            ProtectCircle(x, y, Math.Max(1, p.spawnClearRadius));
        }

        void PlaceSpawns()
        {
            if (p.teamMatch)
            {
                int n = Math.Max(1, p.playersPerTeam);
                for (int i = 0; i < n; i++)
                {
                    int x = g.Cols / 2 + (i * 2 - (n - 1));
                    int y = 1;
                    AddSpawn(0, i, x, y);

                    int x1 = p.symmetry == Symmetry.MirrorY ? x : g.Cols - 1 - x;
                    AddSpawn(1, i, x1, g.Rows - 1 - y);
                }
            }
            else
            {
                int n = Math.Max(1, p.ffaPlayers);
                float rx = g.Cols / 2f - 3f;
                float ry = g.Rows / 2f - 3f;
                for (int i = 0; i < n; i++)
                {
                    double a = (i + 0.5) / n * Math.PI * 2.0;
                    int x = (int)(g.Cols / 2f + Math.Cos(a) * rx);
                    int y = (int)(g.Rows / 2f + Math.Sin(a) * ry);
                    AddSpawn(MapGrid.NoTeam, i, x, y);
                }
            }
        }

        void PlaceObjective()
        {
            int cx = g.Cols / 2, cy = g.Rows / 2;
            g.Set(cx, cy, Tile.Objective);
            ProtectCircle(cx, cy, Math.Max(1, p.objectiveRadius));
        }

        void Blobs(Tile tile, int count, int size)
        {
            for (int b = 0; b < count; b++)
            {
                int x = rng.Range(0, g.Cols);
                int y = rng.Range(0, g.Rows);
                for (int s = 0; s < size; s++)
                {
                    Paint(x, y, tile);
                    if (rng.Chance(0.5f)) Paint(x + 1, y, tile);
                    if (rng.Chance(0.5f)) Paint(x, y + 1, tile);
                    int d = rng.Range(0, 4);
                    x = Math.Max(0, Math.Min(g.Cols - 1, x + DX[d]));
                    y = Math.Max(0, Math.Min(g.Rows - 1, y + DY[d]));
                }
            }
        }

        void Rects(Tile tile, int count, int min, int max, float hole)
        {
            for (int i = 0; i < count; i++)
            {
                int w = rng.Range(min, max + 1);
                int h = rng.Range(min, max + 1);
                int x = rng.Range(0, g.Cols);
                int y = rng.Range(0, g.Rows);
                for (int dy = 0; dy < h; dy++)
                    for (int dx = 0; dx < w; dx++)
                        if (!rng.Chance(hole)) Paint(x + dx, y + dy, tile);
            }
        }

        void Lines(Tile tile, int count, int length)
        {
            for (int i = 0; i < count; i++)
            {
                bool horizontal = rng.Chance(0.5f);
                int x = rng.Range(0, g.Cols);
                int y = rng.Range(0, g.Rows);
                for (int s = 0; s < length; s++)
                    Paint(horizontal ? x + s : x, horizontal ? y : y + s, tile);
            }
        }

        void Scatter(Tile tile, int count)
        {
            for (int i = 0; i < count; i++)
                for (int attempt = 0; attempt < 20; attempt++)
                    if (Paint(rng.Range(0, g.Cols), rng.Range(0, g.Rows), tile)) break;
        }

        void EnsureConnected()
        {
            var points = new List<int[]>();
            foreach (SpawnCell s in g.Spawns) points.Add(new[] { s.x, s.y });
            if (p.centerObjective) points.Add(new[] { g.Cols / 2, g.Rows / 2 });
            if (points.Count < 2) return;

            for (int i = 1; i < points.Count; i++)
                Carve(points[0][0], points[0][1], points[i][0], points[i][1]);
        }

        void Carve(int sx, int sy, int tx, int ty)
        {
            int cols = g.Cols;
            int n = cols * g.Rows;
            var dist = new int[n];
            var prev = new int[n];
            for (int i = 0; i < n; i++) { dist[i] = int.MaxValue; prev[i] = -1; }

            var dq = new LinkedList<int>();
            int start = sy * cols + sx;
            int goal = ty * cols + tx;
            dist[start] = 0;
            dq.AddFirst(start);

            while (dq.Count > 0)
            {
                int cur = dq.First.Value;
                dq.RemoveFirst();
                int cx = cur % cols, cy = cur / cols;
                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + DX[d], ny = cy + DY[d];
                    if (!g.InBounds(nx, ny)) continue;
                    int w = MapGrid.BlocksMovement(g.Get(nx, ny)) ? 1 : 0;
                    int ni = ny * cols + nx;
                    int nd = dist[cur] + w;
                    if (nd < dist[ni])
                    {
                        dist[ni] = nd;
                        prev[ni] = cur;
                        if (w == 0) dq.AddFirst(ni); else dq.AddLast(ni);
                    }
                }
            }

            int at = goal;
            while (at != -1 && at != start)
            {
                int x = at % cols, y = at / cols;
                if (MapGrid.BlocksMovement(g.Get(x, y))) g.Set(x, y, Tile.Empty);
                at = prev[at];
            }
        }
    }
}
