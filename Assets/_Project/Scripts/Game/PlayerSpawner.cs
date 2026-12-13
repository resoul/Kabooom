using System.Collections.Generic;
using UnityEngine;

public class PlayerSpawner : MonoBehaviour
{
    public GameModeConfig config;
    public bool spawnOnStart = true;

    const string ContainerName = "SpawnedPlayers";
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");

    void Start()
    {
        if (spawnOnStart) SpawnPlayers();
    }

    [ContextMenu("Spawn Players")]
    public void SpawnPlayers()
    {
        if (config == null)
        {
            Debug.LogError("PlayerSpawner: config is not assigned.");
            return;
        }

        ClearPlayers();

        var container = new GameObject(ContainerName).transform;
        container.SetParent(transform, false);

        SpawnPoint[] points = FindObjectsByType<SpawnPoint>();

        if (config.modeType == GameModeType.TeamMatch)
        {
            int index = 0;
            for (int team = 0; team < config.teamCount; team++)
            {
                List<SpawnPoint> teamPoints = Collect(points, team, config.playersPerTeam);
                foreach (SpawnPoint point in teamPoints)
                {
                    Spawn(container, point, team, config.teamCount, index);
                    index++;
                }
            }
        }
        else
        {
            List<SpawnPoint> freePoints = Collect(points, SpawnPoint.NoTeam, config.freeForAllPlayers);
            for (int i = 0; i < freePoints.Count; i++)
                Spawn(container, freePoints[i], i, freePoints.Count, i);
        }
    }

    [ContextMenu("Clear Players")]
    public void ClearPlayers()
    {
        Transform existing = transform.Find(ContainerName);
        if (existing == null) return;

        existing.name = ContainerName + "_Old";

        if (Application.isPlaying) Destroy(existing.gameObject);
        else DestroyImmediate(existing.gameObject);
    }

    static List<SpawnPoint> Collect(SpawnPoint[] all, int teamId, int count)
    {
        var result = new List<SpawnPoint>();
        foreach (SpawnPoint point in all)
            if (point.teamId == teamId) result.Add(point);

        result.Sort((a, b) => a.slot.CompareTo(b.slot));

        if (result.Count < count)
            Debug.LogWarning("PlayerSpawner: team " + teamId + " needs " + count + " spawn points but only " + result.Count + " found.");
        else if (result.Count > count)
            result.RemoveRange(count, result.Count - count);

        return result;
    }

    void Spawn(Transform parent, SpawnPoint point, int teamId, int totalTeams, int index)
    {
        GameObject player;

        if (config.playerPrefab != null)
        {
            player = Instantiate(config.playerPrefab, point.transform.position, point.transform.rotation, parent);
        }
        else
        {
            player = CreateDefaultPlayer(parent, point.transform.position);
        }

        player.name = "Player_T" + teamId + "_" + index;

        var identity = player.GetComponent<PlayerIdentity>();
        if (identity == null) identity = player.AddComponent<PlayerIdentity>();
        identity.teamId = teamId;
        identity.slot = point.slot;

        ApplyColor(player, config.GetColor(teamId, totalTeams));
    }

    GameObject CreateDefaultPlayer(Transform parent, Vector3 position)
    {
        GameObject capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        capsule.transform.SetParent(parent, false);

        float height = config.playerHeight;
        float radius = config.playerRadius;

        capsule.transform.position = position + Vector3.up * (height / 2f);
        capsule.transform.localScale = new Vector3(radius * 2f, height / 2f, radius * 2f);
        return capsule;
    }

    static void ApplyColor(GameObject player, Color color)
    {
        var block = new MaterialPropertyBlock();
        block.SetColor(BaseColorId, color);
        block.SetColor(ColorId, color);

        foreach (Renderer rend in player.GetComponentsInChildren<Renderer>())
            rend.SetPropertyBlock(block);
    }
}
