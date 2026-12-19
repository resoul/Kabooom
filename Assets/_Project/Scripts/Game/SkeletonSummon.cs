using UnityEngine;
using UnityEngine.AI;

static class SkeletonSummon
{
    const float Radius = 0.26f;
    const float Height = 1.1f;
    const float Separation = 0.7f;
    const float ModelScale = 0.45f;

    internal static bool TryFindPair(Vector3 origin, float range, out Vector3 first, out Vector3 second)
    {
        first = second = default;
        if (!MapNavMesh.Ready || !NavMesh.SamplePosition(origin, out NavMeshHit start, 0.5f, NavMesh.AllAreas))
            return false;

        bool foundFirst = false;
        for (int i = 0; i < 12; i++)
        {
            float angle = i * Mathf.PI * 2f / 12;
            var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 candidate = origin + direction * (i % 2 == 0 ? range : range * 0.65f);
            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 0.25f, NavMesh.AllAreas)
                || NavMesh.Raycast(start.position, hit.position, out _, NavMesh.AllAreas)
                || Physics.CheckCapsule(hit.position + Vector3.up * (Radius + 0.04f),
                    hit.position + Vector3.up * (Height - Radius), Radius, ~0, QueryTriggerInteraction.Ignore))
                continue;

            if (!foundFirst)
            {
                first = hit.position;
                foundFirst = true;
            }
            else if ((hit.position - first).sqrMagnitude >= Separation * Separation)
            {
                second = hit.position;
                return true;
            }
        }

        return false;
    }

    internal static GameObject Spawn(Vector3 position, PlayerIdentity summoner, HeroAbilityDefinition ability,
        int damage, Color color)
    {
        var fighter = new GameObject("Summoned Skeleton");
        fighter.SetActive(false);
        fighter.transform.position = position;

        var identity = fighter.AddComponent<PlayerIdentity>();
        identity.teamId = summoner.teamId;
        identity.isBot = true;
        identity.Summoner = summoner;

        if (ability.summonVisual != null)
        {
            var visual = Object.Instantiate(ability.summonVisual, fighter.transform, false);
            // The navigation surface can sit slightly above the arena's floor collider.
            Vector3 visualOffset = Vector3.zero;
            if (Physics.Raycast(position, Vector3.down, out RaycastHit floor, 0.25f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                visualOffset.y = floor.point.y - position.y;
            visual.transform.SetLocalPositionAndRotation(visualOffset, Quaternion.identity);
            visual.transform.localScale = Vector3.one * ModelScale;
            foreach (Collider collider in visual.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;

            // The summon uses the raw KayKit model and needs the same rig as the hero prefab.
            HeroDefinition hero = summoner.hero;
            if (hero != null && hero.animatorController != null)
            {
                if (!visual.TryGetComponent(out Animator animator))
                    animator = visual.AddComponent<Animator>();
                if (hero.visualPrefab != null
                    && hero.visualPrefab.GetComponentInChildren<Animator>(true) is Animator source)
                    animator.avatar = source.avatar;
                animator.runtimeAnimatorController = hero.animatorController;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
        }
        var body = fighter.AddComponent<CharacterController>();
        body.height = Height;
        body.radius = Radius;
        body.center = Vector3.up * (Height * 0.5f);
        var health = fighter.AddComponent<Health>();
        health.maxHp = ability.summonHealth;
        health.respawnOnDeath = false;
        health.respawnDelay = 0.15f;

        var shooter = fighter.AddComponent<Shooter>();
        shooter.damage = damage;
        shooter.range = 5f;
        shooter.muzzleHeight = 0.55f;
        shooter.fireCooldown = 0.8f;
        shooter.superCooldown = 0f;
        shooter.bulletColor = color;

        var brain = fighter.AddComponent<BotBrain>();
        brain.moveSpeed = 2.2f;
        brain.detectRange = 8f;
        brain.stopDistance = 3.5f;
        brain.dodgeChance = 0f;
        fighter.SetActive(true);
        return fighter;
    }
}
