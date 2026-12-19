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
    readonly List<PlayerIdentity> matchFighters = new List<PlayerIdentity>();

    void Start()
    {
        if (spawnOnStart && !MapManager.Loading && !BattleUI.IsActive) SpawnPlayers();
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
            int activeHumanIndex = PickHumanIndex();
            int index = 0;
            for (int team = 0; team < config.teamCount; team++)
            {
                List<SpawnPoint> teamPoints = Collect(points, team, config.playersPerTeam);
                foreach (SpawnPoint point in teamPoints)
                {
                    Spawn(container, point, team, config.teamCount, index, index == activeHumanIndex);
                    index++;
                }
            }
        }
        else
        {
            List<SpawnPoint> freePoints = Collect(points, SpawnPoint.NoTeam, config.freeForAllPlayers);
            for (int i = 0; i < freePoints.Count; i++)
                Spawn(container, freePoints[i], i, freePoints.Count, i, i == config.humanIndex);
        }
    }

    [ContextMenu("Clear Players")]
    public void ClearPlayers()
    {
        Human = null;
        matchFighters.Clear();

        Transform existing = transform.Find(ContainerName);
        if (existing == null) return;

        existing.name = ContainerName + "_Old";
        existing.gameObject.SetActive(false);
        Dispose(existing.gameObject);
    }

    internal PlayerIdentity[] GetMatchFighters() => matchFighters.ToArray();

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

    int PickHumanIndex()
    {
        if (config.humanIndex < 0 || config.teamCount < 2) return config.humanIndex;
        int slotInTeam = config.humanIndex % Mathf.Max(1, config.playersPerTeam);
        int randomTeam = Random.Range(0, config.teamCount);
        return randomTeam * config.playersPerTeam + slotInTeam;
    }

    void Spawn(Transform parent, SpawnPoint point, int teamId, int totalTeams, int index, bool human)
    {
        HeroDefinition hero = PickHero(human);
        float height = hero != null ? hero.playerHeight : config.playerHeight;
        float radius = hero != null ? hero.playerRadius : config.playerRadius;

        Vector3 faceDir = new Vector3(-point.transform.position.x, 0f, -point.transform.position.z);
        if (faceDir.sqrMagnitude < 0.01f) faceDir = Vector3.forward;
        Quaternion spawnRot = Quaternion.LookRotation(faceDir);

        GameObject prefab = hero != null && hero.visualPrefab != null ? hero.visualPrefab : config.playerPrefab;
        GameObject player = prefab != null
            ? Instantiate(prefab, point.transform.position, spawnRot, parent)
            : CreateDefaultPlayer(parent, point.transform.position, spawnRot, height, radius);

        string heroTag = hero != null ? hero.heroName + "_" : "";
        player.name = (human ? "Human_" : "Bot_") + heroTag + "T" + teamId + "_" + index;

        EnsureController(player, height, radius);

        var identity = player.GetComponent<PlayerIdentity>();
        if (identity == null) identity = player.AddComponent<PlayerIdentity>();
        identity.teamId = teamId;
        identity.slot = point.slot;
        identity.isBot = !human;
        identity.hero = hero;
        matchFighters.Add(identity);

        Health health = player.GetComponent<Health>();
        if (health == null) health = player.AddComponent<Health>();
        health.respawnOnDeath = config.modeType == GameModeType.TeamMatch;
        if (hero != null) health.maxHp = hero.maxHp;

        Color color = config.GetColor(teamId, totalTeams);

        Shooter shooter = player.GetComponent<Shooter>();
        if (shooter == null) shooter = player.AddComponent<Shooter>();
        shooter.bulletColor = color;
        shooter.muzzleHeight = height * 0.6f;
        if (hero != null)
        {
            shooter.combatType = hero.combatType;
            shooter.damage = hero.damage;
            shooter.range = hero.range;
            shooter.fireCooldown = hero.AttackInterval;
            shooter.bulletSpeed = hero.bulletSpeed;
            shooter.staminaSlots = hero.staminaSlots;
            shooter.staminaRegenSeconds = hero.staminaRegenSeconds;
            shooter.superCooldown = hero.superCooldown;
            shooter.projectilePrefab = hero.projectilePrefab;
            shooter.isAreaSuper = hero.isAreaSuper;
            shooter.superProjectilePrefab = hero.superProjectilePrefab;
            shooter.superCastRange = hero.superCastRange;
            shooter.superAreaRadius = hero.superAreaRadius;
            shooter.superVolleyCount = hero.superVolleyCount;
            shooter.superDuration = hero.superDuration;
        }

        if (player.GetComponent<GrassStealth>() == null) player.AddComponent<GrassStealth>();

        if (human) SetupHuman(player, hero);
        else SetupBot(player, hero);

        if (hero == null || hero.visualPrefab == null)
            ApplyColor(player, color);

        Animator anim = player.GetComponentInChildren<Animator>();
        if (anim != null)
        {
            if (anim.runtimeAnimatorController == null && hero != null && hero.animatorController != null)
                anim.runtimeAnimatorController = hero.animatorController;
            anim.Rebind();
            anim.Update(0f);
        }
    }

    HeroDefinition PickHero(bool human)
    {
        if (human && !string.IsNullOrEmpty(GameSession.SelectedHeroId) && config.heroes != null)
        {
            foreach (HeroDefinition candidate in config.heroes)
            {
                if (candidate != null && candidate.heroName.Equals(GameSession.SelectedHeroId, System.StringComparison.OrdinalIgnoreCase))
                    return candidate;
            }
        }
        if (human && config.humanHero != null) return config.humanHero;
        if (config.heroes == null || config.heroes.Length == 0) return null;
        if (human) return config.heroes[0];
        return config.heroes[Random.Range(0, config.heroes.Length)];
    }

    void SetupHuman(GameObject player, HeroDefinition hero)
    {
        var brain = player.GetComponent<BotBrain>();
        if (brain != null) Dispose(brain);

        var agent = player.GetComponent<NavMeshAgent>();
        if (agent != null) Dispose(agent);

        player.tag = PlayerTag;
        var controller = player.GetComponent<PlayerController>();
        if (controller == null) controller = player.AddComponent<PlayerController>();
        if (hero != null) controller.moveSpeed = hero.walkSpeed;

        if (player.GetComponent<PlayerShooting>() == null) player.AddComponent<PlayerShooting>();
        Human = player.transform;
    }

    void SetupBot(GameObject player, HeroDefinition hero)
    {
        var controller = player.GetComponent<PlayerController>();
        if (controller != null) Dispose(controller);

        var shooting = player.GetComponent<PlayerShooting>();
        if (shooting != null) Dispose(shooting);

        player.tag = "Untagged";
        var brain = player.GetComponent<BotBrain>();
        if (brain == null) brain = player.AddComponent<BotBrain>();
        if (hero != null)
        {
            brain.moveSpeed = hero.walkSpeed;
            brain.detectRange = Mathf.Max(12f, hero.range + 2f);
            brain.stopDistance = hero.combatType == CombatType.Melee
                ? Mathf.Max(1.2f, hero.range * 0.8f)
                : Mathf.Clamp(hero.range * 0.65f, 3f, 8f);
        }
    }

    void EnsureController(GameObject player, float height, float radius)
    {
        if (player.TryGetComponent(out CharacterController _)) return;

        var cc = player.AddComponent<CharacterController>();
        cc.height = height;
        cc.radius = radius;
        cc.center = new Vector3(0f, height / 2f, 0f);
    }

    GameObject CreateDefaultPlayer(Transform parent, Vector3 position, Quaternion rotation, float height, float radius)
    {
        var root = new GameObject("Fighter");
        root.transform.SetParent(parent, false);
        root.transform.position = position;
        root.transform.rotation = rotation;

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Model";
        // Keep the built-in type explicit so IL2CPP WebGL retains it for CreatePrimitive.
        Dispose(body.GetComponent<CapsuleCollider>());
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
