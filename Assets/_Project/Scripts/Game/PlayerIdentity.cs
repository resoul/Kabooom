using UnityEngine;

public class PlayerIdentity : MonoBehaviour
{
    public int teamId;
    public int slot;

    public bool IsEnemyOf(PlayerIdentity other)
    {
        return other != null && other.teamId != teamId;
    }
}