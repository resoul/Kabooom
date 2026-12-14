using UnityEngine;

public static class MapQuery
{
    public static MapGrid Grid { get; set; }

    public static bool TryGetCell(Vector3 position, out int x, out int y)
    {
        x = 0;
        y = 0;
        MapGrid grid = Grid;
        if (grid == null) return false;

        x = Mathf.FloorToInt(position.x / MapBuilder.Cell + grid.Cols * 0.5f);
        y = Mathf.FloorToInt(grid.Rows * 0.5f - position.z / MapBuilder.Cell);
        return grid.InBounds(x, y);
    }

    public static Tile TileAt(Vector3 position)
    {
        int x, y;
        if (!TryGetCell(position, out x, out y)) return Tile.Empty;
        return Grid.Get(x, y);
    }

    public static bool IsGrass(Vector3 position)
    {
        return TileAt(position) == Tile.Grass;
    }
}
