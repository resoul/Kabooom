using System.Collections.Generic;
using UnityEngine;

public class PlayerIdentity : MonoBehaviour
{
    public static readonly List<PlayerIdentity> All = new List<PlayerIdentity>();

    public int teamId;
    public int slot;
    public bool isBot;
    public HeroDefinition hero;

    void OnEnable()
    {
        All.Add(this);
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    public bool IsEnemyOf(PlayerIdentity other)
    {
        return other != null && other.teamId != teamId;
    }
}
