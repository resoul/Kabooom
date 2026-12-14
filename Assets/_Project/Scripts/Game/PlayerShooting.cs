using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Shooter))]
public class PlayerShooting : MonoBehaviour
{
    const float QuickTapThreshold = 0.14f;
    const float BeamHalfWidth = 0.28f;
    static readonly RaycastHit[] AimBuffer = new RaycastHit[16];

    Shooter shooter;
    PlayerIdentity identity;
    Health health;
    Camera cam;

    GameObject aimObject;
    Mesh aimMesh;
    Material aimMaterial;

    bool aiming;
    bool aimCancelled;
    float aimHoldTime;
    Vector3 aimDirection;

    void Awake()
    {
        shooter = GetComponent<Shooter>();
        identity = GetComponent<PlayerIdentity>();
        health = GetComponent<Health>();
        CreateAimIndicator();
    }

    void OnDestroy()
    {
        if (aimObject != null) Destroy(aimObject);
        if (aimMesh != null) Destroy(aimMesh);
        if (aimMaterial != null) Destroy(aimMaterial);
    }

    void Update()
    {
        if (Time.timeScale <= 0f || (health != null && health.IsDead))
        {
            CancelAim();
            return;
        }

        Mouse mouse = Mouse.current;
        Keyboard keyboard = Keyboard.current;

        if (keyboard != null && keyboard.qKey.wasPressedThisFrame && shooter.SuperReady)
        {
            TriggerSuper(mouse);
            return;
        }

        if (mouse != null)
        {
            if (mouse.leftButton.wasPressedThisFrame && !IsPointerOverUi())
            {
                aiming = true;
                aimCancelled = false;
                aimHoldTime = 0f;
            }

            if (aiming && mouse.rightButton.wasPressedThisFrame)
                aimCancelled = true;

            if (aiming && mouse.leftButton.isPressed)
            {
                aimHoldTime += Time.deltaTime;
                Vector3 dir;
                if (TryGetMouseDirection(mouse, out dir))
                    aimDirection = dir.normalized;
                else if (aimDirection.sqrMagnitude < 0.01f)
                    aimDirection = transform.forward;

                if (!aimCancelled && aimHoldTime >= QuickTapThreshold)
                    ShowAimIndicator(aimDirection, false);
                else
                    HideAimIndicator();
            }

            if (aiming && mouse.leftButton.wasReleasedThisFrame)
            {
                bool wasCancelled = aimCancelled;
                bool quickTap = aimHoldTime < QuickTapThreshold;
                aiming = false;
                aimCancelled = false;
                HideAimIndicator();

                if (!wasCancelled)
                {
                    if (quickTap) QuickFire();
                    else shooter.TryShoot(aimDirection);
                }
            }
        }

        if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            QuickFire();
    }

    public void TriggerSuperFromUi()
    {
        if (Time.timeScale <= 0f || !shooter.SuperReady) return;
        TriggerSuper(Mouse.current);
    }

    void TriggerSuper(Mouse mouse)
    {
        Vector3 dir;
        PlayerIdentity enemy = FindNearestEnemy();
        if (enemy != null)
            dir = enemy.transform.position - transform.position;
        else if (mouse != null && TryGetMouseDirection(mouse, out dir))
            { }
        else
            dir = transform.forward;

        shooter.TryUseSuper(dir);
    }

    void QuickFire()
    {
        PlayerIdentity enemy = FindNearestEnemy();
        Vector3 dir = enemy != null
            ? enemy.transform.position - transform.position
            : (aimDirection.sqrMagnitude > 0.01f ? aimDirection : transform.forward);

        shooter.TryShoot(dir);
    }

    void CancelAim()
    {
        aiming = false;
        aimCancelled = false;
        HideAimIndicator();
    }

    bool IsPointerOverUi()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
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

            Health otherHealth;
            if (other.TryGetComponent(out otherHealth) && otherHealth.IsDead) continue;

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

    void CreateAimIndicator()
    {
        aimObject = new GameObject("AimIndicator");
        aimObject.transform.SetParent(transform, false);
        aimObject.transform.localPosition = new Vector3(0f, 0.05f, 0f);

        aimMesh = new Mesh { name = "AimMesh" };
        aimObject.AddComponent<MeshFilter>().sharedMesh = aimMesh;

        var mr = aimObject.AddComponent<MeshRenderer>();
        aimMaterial = MapBuilder.CreateMaterial(null, new Color(1f, 1f, 1f, 0.32f), "AimIndicator");
        aimMaterial.SetFloat("_Surface", 1f);
        aimMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        aimMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        aimMaterial.SetInt("_ZWrite", 0);
        aimMaterial.renderQueue = 3000;
        mr.sharedMaterial = aimMaterial;

        aimObject.SetActive(false);
    }

    void HideAimIndicator()
    {
        if (aimObject != null && aimObject.activeSelf)
            aimObject.SetActive(false);
    }

    void ShowAimIndicator(Vector3 direction, bool isSuper)
    {
        if (aimObject == null || direction.sqrMagnitude < 0.0001f) return;

        aimObject.SetActive(true);
        aimObject.transform.rotation = Quaternion.LookRotation(direction);

        Color c = isSuper ? new Color(0.98f, 0.80f, 0.25f, 0.42f) : new Color(1f, 1f, 1f, 0.30f);
        aimMaterial.color = c;

        if (shooter.combatType == CombatType.Melee)
            BuildSectorMesh(shooter.range, 115f);
        else
            BuildBeamMesh(ClipRange(direction, shooter.range));
    }

    float ClipRange(Vector3 direction, float maxRange)
    {
        Vector3 origin = transform.position + Vector3.up * shooter.muzzleHeight;
        int count = Physics.RaycastNonAlloc(origin, direction, AimBuffer, maxRange,
            ~0, QueryTriggerInteraction.Ignore);
        if (count > 1) System.Array.Sort(AimBuffer, 0, count, Bullet.DistanceOrder);

        for (int i = 0; i < count; i++)
        {
            Bullet.HitKind kind = Bullet.Classify(AimBuffer[i].collider, identity.teamId, gameObject);
            if (kind == Bullet.HitKind.Block)
                return Mathf.Max(0.4f, AimBuffer[i].distance);
        }
        return maxRange;
    }

    void BuildBeamMesh(float length)
    {
        aimMesh.Clear();
        aimMesh.vertices = new[]
        {
            new Vector3(-BeamHalfWidth, 0f, 0.35f),
            new Vector3(BeamHalfWidth, 0f, 0.35f),
            new Vector3(BeamHalfWidth, 0f, length),
            new Vector3(-BeamHalfWidth, 0f, length)
        };
        aimMesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        aimMesh.RecalculateNormals();
    }

    void BuildSectorMesh(float radius, float arcDegrees)
    {
        int segments = 12;
        var verts = new Vector3[segments + 2];
        var tris = new int[segments * 3];
        float half = arcDegrees * 0.5f * Mathf.Deg2Rad;

        verts[0] = Vector3.zero;
        for (int i = 0; i <= segments; i++)
        {
            float angle = Mathf.Lerp(-half, half, (float)i / segments);
            verts[i + 1] = new Vector3(Mathf.Sin(angle) * radius, 0f, Mathf.Cos(angle) * radius);
            if (i < segments)
            {
                tris[i * 3] = 0;
                tris[i * 3 + 1] = i + 1;
                tris[i * 3 + 2] = i + 2;
            }
        }

        aimMesh.Clear();
        aimMesh.vertices = verts;
        aimMesh.triangles = tris;
        aimMesh.RecalculateNormals();
    }
}
