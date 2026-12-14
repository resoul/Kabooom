using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Shooter))]
public class PlayerShooting : MonoBehaviour
{
    Shooter shooter;
    PlayerIdentity identity;
    Camera cam;

    void Awake()
    {
        shooter = GetComponent<Shooter>();
        identity = GetComponent<PlayerIdentity>();
    }

    void Update()
    {
        Mouse mouse = Mouse.current;
        Keyboard keyboard = Keyboard.current;

        if (mouse != null && mouse.leftButton.isPressed)
        {
            Vector3 direction;
            if (TryGetMouseDirection(mouse, out direction)) shooter.TryShoot(direction);
        }
        else if (keyboard != null && keyboard.spaceKey.isPressed)
        {
            PlayerIdentity enemy = FindNearestEnemy();
            if (enemy != null) shooter.TryShoot(enemy.transform.position - transform.position);
        }
    }

    bool TryGetMouseDirection(Mouse mouse, out Vector3 direction)
    {
        direction = Vector3.zero;
        if (cam == null) cam = Camera.main;
        if (cam == null) return false;

        Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
        var plane = new Plane(Vector3.up, new Vector3(0f, shooter.muzzleHeight, 0f));
        float enter;
        if (!plane.Raycast(ray, out enter)) return false;

        direction = ray.GetPoint(enter) - transform.position;
        direction.y = 0f;
        return direction.sqrMagnitude > 0.01f;
    }

    PlayerIdentity FindNearestEnemy()
    {
        PlayerIdentity best = null;
        float bestSqr = shooter.range * shooter.range;

        foreach (PlayerIdentity other in PlayerIdentity.All)
        {
            if (other == identity || !identity.IsEnemyOf(other)) continue;

            Health health;
            if (other.TryGetComponent(out health) && health.IsDead) continue;

            float sqr = (other.transform.position - transform.position).sqrMagnitude;
            if (sqr >= bestSqr) continue;
            GrassStealth stealth;
            if (other.TryGetComponent(out stealth) && !stealth.IsVisibleTo(identity)) continue;

            if (!shooter.HasLineOfFire(other)) continue;

            bestSqr = sqr;
            best = other;
        }
        return best;
    }
}
