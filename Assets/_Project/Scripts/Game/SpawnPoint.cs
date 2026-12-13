using UnityEngine;

public class SpawnPoint : MonoBehaviour
{
    public const int NoTeam = -1;

    public int teamId = NoTeam;
    public int slot;

    void OnDrawGizmos()
    {
        Color color = Color.yellow;
        if (teamId == 0) color = Color.red;
        else if (teamId == 1) color = Color.blue;

        Gizmos.color = color;
        Vector3 center = transform.position + Vector3.up * 0.3f;
        Gizmos.DrawWireSphere(center, 0.3f);
        Gizmos.DrawLine(transform.position, center + Vector3.up * 0.3f);
    }
}
