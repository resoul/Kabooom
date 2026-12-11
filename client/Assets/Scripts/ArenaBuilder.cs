using UnityEngine;

public class ArenaBuilder : MonoBehaviour
{
    public GameObject wallPrefab;
    public GameObject bushPrefab;

    private readonly int[,] _map = new int[15, 21]
    {
        {1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1},
        {1,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,1},
        {1,0,0,0,1,1,0,0,2,2,2,2,2,0,0,1,1,0,0,0,1},
        {1,0,0,0,1,0,0,0,2,0,0,0,2,0,0,0,1,0,0,0,1},
        {1,0,0,0,0,0,0,0,0,0,1,0,0,0,0,0,0,0,0,0,1},
        {1,0,2,2,0,0,1,1,0,0,1,0,0,1,1,0,0,2,2,0,1},
        {1,0,2,2,0,0,0,0,0,0,0,0,0,0,0,0,0,2,2,0,1},
        {1,0,0,0,0,1,0,0,2,2,0,2,2,0,0,1,0,0,0,0,1},
        {1,0,2,2,0,0,0,0,0,0,0,0,0,0,0,0,0,2,2,0,1},
        {1,0,2,2,0,0,1,1,0,0,1,0,0,1,1,0,0,2,2,0,1},
        {1,0,0,0,0,0,0,0,0,0,1,0,0,0,0,0,0,0,0,0,1},
        {1,0,0,0,1,0,0,0,2,0,0,0,2,0,0,0,1,0,0,0,1},
        {1,0,0,0,1,1,0,0,2,2,2,2,2,0,0,1,1,0,0,0,1},
        {1,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,1},
        {1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1}
    };

    void Start()
    {
        int rows = _map.GetLength(0);
        int cols = _map.GetLength(1);
        Vector3 offset = new Vector3(-cols / 2f + 0.5f, 0f, -rows / 2f + 0.5f);

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                Vector3 pos = new Vector3(c, 0f, r) + offset;
                if (_map[r, c] == 1)
                    Instantiate(wallPrefab, pos + Vector3.up * 0.75f, Quaternion.identity, transform);
                else if (_map[r, c] == 2)
                    Instantiate(bushPrefab, pos + Vector3.up * 0.5f, Quaternion.identity, transform);
            }
        }
    }
}
