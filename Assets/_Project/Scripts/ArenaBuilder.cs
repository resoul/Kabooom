using UnityEngine;

public class ArenaBuilder : MonoBehaviour
{
    [Header("Block Prefabs")]
    public GameObject wallPrefab;
    public GameObject metalPrefab;
    public GameObject bushPrefab;
    public GameObject waterPrefab;
    public GameObject safePrefab;

    [Header("Grid Settings")]
    public float tileSize = 1f;

    private readonly string[] _map = new string[]
    {
        ".....................", // 0  (top edge - red spawns)
        "#####...........####.", // 1
        "BBBBBB....S.....BBBB#", // 2  (S = top safe 2x2)
        "BBBBBB..........BBBB#", // 3
        "..MM..BBBBBBBBBB.BBB#", // 4
        "..MM..BBBBBBBBBB.BBB#", // 5
        ".................##..", // 6
        ".....................", // 7
        ".....................", // 8
        "MMM.WWWW.....WWWW.#BB", // 9
        "MMM.WWWW.....WWWW.##B", // 10
        ".......#.........#...", // 11
        ".......#.............", // 12
        ".....................", // 13
        ".....................", // 14
        "............#........", // 15
        "............#........", // 16 (center)
        ".....................", // 17
        ".....................", // 18
        "........#............", // 19
        "........#............", // 20
        ".....................", // 21
        "...#.........#.......", // 22
        "B##.WWWW.....WWWW.MMM", // 23
        "BB#.WWWW.....WWWW.MMM", // 24
        ".....................", // 25
        ".....................", // 26
        "..##.................", // 27
        "#BBB.BBBBBBBBBB..MM..", // 28
        "#BBB.BBBBBBBBBB..MM..", // 29
        "#BBBB..........BBBBBB", // 30
        "#BBBB.....S....BBBBBB", // 31 (S = bottom safe 2x2)
        ".####...........#####"  // 32 (bottom edge - blue spawns)
    };

    [ContextMenu("Build Arena")]
    public void BuildArena()
    {
        ClearArena();

        int height = _map.Length;
        int width = _map[0].Length;

        float offsetX = (width - 1) * 0.5f * tileSize;
        float offsetZ = (height - 1) * 0.5f * tileSize;

        for (int row = 0; row < height; row++)
        {
            string line = _map[row];
            for (int col = 0; col < line.Length; col++)
            {
                char cell = line[col];
                if (cell == '.') continue;

                float x = col * tileSize - offsetX;
                float z = (height - 1 - row) * tileSize - offsetZ;

                GameObject prefab = GetPrefab(cell);
                if (prefab == null) continue;

                Vector3 pos = new Vector3(x, prefab.transform.localScale.y * 0.5f, z);
                if (cell == 'S')
                    pos += new Vector3(tileSize * 0.5f, 0f, -tileSize * 0.5f);

                GameObject obj = Instantiate(prefab, pos, Quaternion.identity, transform);
                obj.name = $"{prefab.name}_{row}_{col}";
            }
        }
    }

    [ContextMenu("Clear Arena")]
    public void ClearArena()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(transform.GetChild(i).gameObject);
        }
    }

    private GameObject GetPrefab(char symbol)
    {
        switch (symbol)
        {
            case '#': return wallPrefab;
            case 'M': return metalPrefab;
            case 'B': return bushPrefab;
            case 'W': return waterPrefab;
            case 'S': return safePrefab;
            default: return null;
        }
    }
}
