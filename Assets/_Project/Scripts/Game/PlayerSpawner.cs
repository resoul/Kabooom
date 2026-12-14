using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class PlayerSpawner : MonoBehaviour
{
    public GameModeConfig config;
    public bool spawnOnStart = true;

    public Transform Human { get; private set; }

    const string ContainerName = "SpawnedPlayers";
    const string PlayerTag = "Player";
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");

    void Start()
    {
        if (spawnOnStart && !MapManager.Loading) SpawnPlayers();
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
        Human = null;

        Transform existing = transform.Find(ContainerName);
        if (existing == null) return;

        existing.name = ContainerName + "_Old";
        existing.gameObject.SetActive(false);
        Dispose(existing.gameObject);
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
        GameObject player = config.playerPrefab != null
            ? Instantiate(config.playerPrefab, point.transform.position, point.transform.rotation, parent)
            : CreateDefaultPlayer(parent, point.transform.position);

        bool human = index == config.humanIndex;
        player.name = (human ? "Human_T" : "Bot_T") + teamId + "_" + index;

        EnsureController(player);

        var identity = player.GetComponent<PlayerIdentity>();
        if (identity == null) identity = player.AddComponent<PlayerIdentity>();
        identity.teamId = teamId;
        identity.slot = point.slot;
        identity.isBot = !human;

        Health health = player.GetComponent<Health>();
        if (health == null) health = player.AddComponent<Health>();
        health.respawnOnDeath = config.modeType == GameModeType.TeamMatch;

        Color color = config.GetColor(teamId, totalTeams);

        Shooter shooter = player.GetComponent<Shooter>();
        if (shooter == null) shooter = player.AddComponent<Shooter>();
        shooter.bulletColor = color;
        shooter.muzzleHeight = config.playerHeight * 0.6f;

        if (player.GetComponent<GrassStealth>() == null) player.AddComponent<GrassStealth>();

        if (human) SetupHuman(player);
        else SetupBot(player);

        ApplyColor(player, color);
    }

    void SetupHuman(GameObject player)
    {
        var brain = player.GetComponent<BotBrain>();
        if (brain != null) Dispose(brain);

        var agent = player.GetComponent<NavMeshAgent>();
        if (agent != null) Dispose(agent);

        player.tag = PlayerTag;
        if (player.GetComponent<PlayerController>() == null) player.AddComponent<PlayerController>();
        if (player.GetComponent<PlayerShooting>() == null) player.AddComponent<PlayerShooting>();
        Human = player.transform;
    }

    void SetupBot(GameObject player)
    {
        var controller = player.GetComponent<PlayerController>();
        if (controller != null) Dispose(controller);

        var shooting = player.GetComponent<PlayerShooting>();
        if (shooting != null) Dispose(shooting);

        player.tag = "Untagged";
        if (player.GetComponent<BotBrain>() == null) player.AddComponent<BotBrain>();
    }

    void EnsureController(GameObject player)
    {
        if (player.TryGetComponent(out CharacterController _)) return;

        var cc = player.AddComponent<CharacterController>();
        cc.height = config.playerHeight;
        cc.radius = config.playerRadius;
        cc.center = new Vector3(0f, config.playerHeight / 2f, 0f);
    }

    GameObject CreateDefaultPlayer(Transform parent, Vector3 position)
    {
        var root = new GameObject("Fighter");
        root.transform.SetParent(parent, false);
        root.transform.position = position;

        float height = config.playerHeight;
        float radius = config.playerRadius;

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Model";
        Dispose(body.GetComponent<Collider>());
        body.transform.SetParent(root.transform, false);
        body.transform.localPosition = new Vector3(0f, height / 2f, 0f);
        body.transform.localScale = new Vector3(radius * 2f, height / 2f, radius * 2f);
        return root;
    }

    static void ApplyColor(GameObject player, Color color)
    {
        var block = new MaterialPropertyBlock();
        block.SetColor(BaseColorId, color);
        block.SetColor(ColorId, color);

        foreach (Renderer rend in player.GetComponentsInChildren<Renderer>())
            rend.SetPropertyBlock(block);
    }

    static void Dispose(Object target)
    {
        if (Application.isPlaying) Destroy(target);
        else DestroyImmediate(target);
    }
}
