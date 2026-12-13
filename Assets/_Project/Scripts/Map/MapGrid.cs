using System;
using System.Collections.Generic;

public enum Tile : byte
{
    Empty,
    Grass,
    Crate,
    PowerCrate,
    Barrel,
    RedBlock,
    Steel,
    Water,
    Wagon,
    Flower,
    JumpPad,
    Objective
}

[Serializable]
public struct SpawnCell
{
    public int teamId;
    public int slot;
    public int x;
    public int y;
}

public sealed class MapGrid
{
    public const int NoTeam = -1;

    public readonly int Cols;
    public readonly int Rows;
    public readonly List<SpawnCell> Spawns = new List<SpawnCell>();

    readonly Tile[] tiles;

    public MapGrid(int cols, int rows)
    {
        Cols = cols;
        Rows = rows;
        tiles = new Tile[cols * rows];
    }

    public bool InBounds(int x, int y)
    {
        return x >= 0 && y >= 0 && x < Cols && y < Rows;
    }

    public Tile Get(int x, int y)
    {
        return tiles[y * Cols + x];
    }

    public void Set(int x, int y, Tile t)
    {
        tiles[y * Cols + x] = t;
    }

    public static bool BlocksMovement(Tile t)
    {
        switch (t)
        {
            case Tile.Crate:
            case Tile.PowerCrate:
            case Tile.Barrel:
            case Tile.RedBlock:
            case Tile.Steel:
            case Tile.Water:
            case Tile.Wagon:
                return true;
            default:
                return false;
        }
    }

    public static Tile FromChar(char ch)
    {
        switch (ch)
        {
            case 'G': return Tile.Grass;
            case 'C': return Tile.Crate;
            case 'O': return Tile.PowerCrate;
            case 'B': return Tile.Barrel;
            case 'R': return Tile.RedBlock;
            case 'S': return Tile.Steel;
            case 'W': return Tile.Water;
            case 'V': return Tile.Wagon;
            case 'x': return Tile.Flower;
            case 'J': return Tile.JumpPad;
            case '*': return Tile.Objective;
            default: return Tile.Empty;
        }
    }

    public static char ToChar(Tile t)
    {
        switch (t)
        {
            case Tile.Grass: return 'G';
            case Tile.Crate: return 'C';
            case Tile.PowerCrate: return 'O';
            case Tile.Barrel: return 'B';
            case Tile.RedBlock: return 'R';
            case Tile.Steel: return 'S';
            case Tile.Water: return 'W';
            case Tile.Wagon: return 'V';
            case Tile.Flower: return 'x';
            case Tile.JumpPad: return 'J';
            case Tile.Objective: return '*';
            default: return '.';
        }
    }

    static bool TryParseSpawn(char ch, ref int ffaCounter, out SpawnCell cell)
    {
        cell = default(SpawnCell);
        if (ch >= '1' && ch <= '9') { cell.teamId = 0; cell.slot = ch - '1'; return true; }
        if (ch >= 'a' && ch <= 'i') { cell.teamId = 1; cell.slot = ch - 'a'; return true; }
        if (ch == 'P') { cell.teamId = NoTeam; cell.slot = ffaCounter++; return true; }
        return false;
    }

    static char SpawnChar(SpawnCell s)
    {
        if (s.teamId == 0 && s.slot < 9) return (char)('1' + s.slot);
        if (s.teamId == 1 && s.slot < 9) return (char)('a' + s.slot);
        return 'P';
    }

    public static MapGrid Parse(string text)
    {
        var lines = new List<string>();
        foreach (string raw in (text ?? "").Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            if (line.Trim().Length == 0) continue;
            if (line.TrimStart().StartsWith("//")) continue;
            lines.Add(line);
        }

        int cols = 0;
        foreach (string l in lines) cols = Math.Max(cols, l.Length);

        var grid = new MapGrid(Math.Max(1, cols), Math.Max(1, lines.Count));
        int ffa = 0;

        for (int y = 0; y < lines.Count; y++)
        {
            for (int x = 0; x < lines[y].Length; x++)
            {
                char ch = lines[y][x];
                SpawnCell cell;
                if (TryParseSpawn(ch, ref ffa, out cell))
                {
                    cell.x = x;
                    cell.y = y;
                    grid.Spawns.Add(cell);
                    continue;
                }
                grid.Set(x, y, FromChar(ch));
            }
        }
        return grid;
    }

    public string[] ToLines()
    {
        var chars = new char[Rows][];
        for (int y = 0; y < Rows; y++)
        {
            chars[y] = new char[Cols];
            for (int x = 0; x < Cols; x++) chars[y][x] = ToChar(Get(x, y));
        }
        foreach (SpawnCell s in Spawns)
            if (InBounds(s.x, s.y)) chars[s.y][s.x] = SpawnChar(s);

        var result = new string[Rows];
        for (int y = 0; y < Rows; y++) result[y] = new string(chars[y]);
        return result;
    }
}
