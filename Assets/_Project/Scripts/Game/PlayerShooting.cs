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
    Animator anim;
    Camera cam;

    GameObject aimObject;
    Mesh aimMesh;
    Material aimMaterial;

    bool aiming;
    bool aimCancelled;
    float aimHoldTime;
    Vector3 aimDirection;

    bool superAiming;
    bool superAimCancelled;
    float superHoldTime;
    Vector3 superTargetPoint;

    void Awake()
    {
        shooter = GetComponent<Shooter>();
        identity = GetComponent<PlayerIdentity>();
        health = GetComponent<Health>();
        anim = GetComponentInChildren<Animator>();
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

        if (keyboard != null)
        {
            Key superKey = GameSettings.KeySuper;
            if (keyboard[superKey].wasPressedThisFrame && shooter.SuperReady)
            {
                if (!shooter.isAreaSuper)
                {
                    TriggerSuper(mouse);
                    return;
                }

                superAiming = true;
                superAimCancelled = false;
                superHoldTime = 0f;
                aiming = false;
            }

            bool cancelPressed = (mouse != null && mouse.rightButton.wasPressedThisFrame)
                || keyboard.escapeKey.wasPressedThisFrame;

            if (superAiming && cancelPressed)
                superAimCancelled = true;

            if (superAiming && keyboard[superKey].isPressed)
            {
                superHoldTime += Time.deltaTime;
                superTargetPoint = GetClampedMousePoint(mouse);

                if (!superAimCancelled && superHoldTime >= QuickTapThreshold)
                {
                    SetSuperAimAnim(true);
                    FacePoint(superTargetPoint);
                    ShowAreaAimIndicator(superTargetPoint, shooter.superAreaRadius);
                }
                else
                {
                    SetSuperAimAnim(false);
                    HideAimIndicator();
                }
            }

            if (superAiming && keyboard[superKey].wasReleasedThisFrame)
            {
                bool cancelled = superAimCancelled;
                bool quickTap = superHoldTime < QuickTapThreshold;
                superAiming = false;
                superAimCancelled = false;
                SetSuperAimAnim(false);
                HideAimIndicator();

                if (!cancelled && shooter.SuperReady)
                {
                    if (quickTap) TriggerAreaSuperQuick();
                    else shooter.TryUseSuperAt(superTargetPoint);
                }
                return;
            }
        }

        if (superAiming) return;

        if (!PlayerInput.UseTouch && mouse != null)
        {
            if (mouse.leftButton.wasPressedThisFrame && !IsPointerOverUi())
            {
                aiming = true;
                aimCancelled = false;
                aimHoldTime = 0f;
            }

            bool cancelAim = mouse.rightButton.wasPressedThisFrame
                || (keyboard != null && keyboard.escapeKey.wasPressedThisFrame);
            if (aiming && cancelAim)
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

        if (keyboard != null && keyboard[GameSettings.KeyFire].wasPressedThisFrame)
            QuickFire();
    }

    public void TriggerSuperFromUi()
    {
        if (Time.timeScale <= 0f || !shooter.SuperReady) return;
        TriggerSuper(Mouse.current);
    }

    public void SetTouchAim(Vector2 stick)
    {
        if (Time.timeScale <= 0f || (health != null && health.IsDead)) return;
        if (stick.magnitude < 0.16f)
        {
            HideAimIndicator();
            return;
        }

        Vector3 dir = StickToWorldDirection(stick);
        if (dir.sqrMagnitude > 0.001f)
            ShowAimIndicator(dir.normalized, false);
    }

    public void ReleaseTouchAim(Vector2 stick, bool quickTap, bool cancelled)
    {
        HideAimIndicator();
        if (cancelled || Time.timeScale <= 0f || (health != null && health.IsDead)) return;

        if (quickTap)
        {
            QuickFire();
            return;
        }

        Vector3 dir = StickToWorldDirection(stick);
        if (dir.sqrMagnitude > 0.001f)
            shooter.TryShoot(dir.normalized);
    }

    public void SetTouchSuperAim(Vector2 stick)
    {
        if (Time.timeScale <= 0f || !shooter.SuperReady || (health != null && health.IsDead)) return;
        if (stick.magnitude < 0.16f)
        {
            SetSuperAimAnim(false);
            HideAimIndicator();
            return;
        }

        Vector3 dir = StickToWorldDirection(stick);
        if (dir.sqrMagnitude < 0.001f) return;
        Vector3 norm = dir.normalized;

        if (shooter.isAreaSuper)
        {
            Vector3 target = transform.position + norm * (Mathf.Clamp01(stick.magnitude) * shooter.superCastRange);
            SetSuperAimAnim(true);
            FacePoint(target);
            ShowAreaAimIndicator(target, shooter.superAreaRadius);
        }
        else
        {
            ShowAimIndicator(norm, true);
        }
    }

    public void ReleaseTouchSuperAim(Vector2 stick, bool quickTap, bool cancelled)
    {
        SetSuperAimAnim(false);
        HideAimIndicator();
        if (cancelled || Time.timeScale <= 0f || !shooter.SuperReady || (health != null && health.IsDead)) return;

        if (quickTap)
        {
            TriggerSuper(null);
            return;
        }

        Vector3 dir = StickToWorldDirection(stick);
        if (dir.sqrMagnitude < 0.001f) return;
        Vector3 norm = dir.normalized;

        if (shooter.isAreaSuper)
        {
            Vector3 target = transform.position + norm * (Mathf.Clamp01(stick.magnitude) * shooter.superCastRange);
            shooter.TryUseSuperAt(target);
        }
        else
        {
            shooter.TryUseSuper(norm);
        }
    }

    Vector3 StickToWorldDirection(Vector2 stick)
    {
        Vector3 dir = new Vector3(stick.x, 0f, stick.y);
        if (cam == null) cam = Camera.main;
        if (cam != null)
            dir = Quaternion.Euler(0f, cam.transform.eulerAngles.y, 0f) * dir;
        return dir;
    }

    void TriggerSuper(Mouse mouse)
    {
        if (shooter.isAreaSuper)
        {
            TriggerAreaSuperQuick();
            return;
        }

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

    void TriggerAreaSuperQuick()
    {
        PlayerIdentity enemy = FindNearestEnemy(shooter.superCastRange);
        Vector3 target = enemy != null
            ? enemy.transform.position
            : transform.position + transform.forward * (shooter.superCastRange * 0.65f);
        shooter.TryUseSuperAt(target);
    }

    Vector3 GetClampedMousePoint(Mouse mouse)
    {
        Vector3 fallback = transform.position + transform.forward * (shooter.superCastRange * 0.65f);
        if (mouse == null) return fallback;
        if (cam == null) cam = Camera.main;
        if (cam == null) return fallback;

        Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
        var plane = new Plane(Vector3.up, Vector3.zero);
        if (!plane.Raycast(ray, out float enter)) return fallback;

        Vector3 hit = ray.GetPoint(enter);
        Vector3 offset = hit - transform.position;
        offset.y = 0f;
        float maxDist = Mathf.Max(1f, shooter.superCastRange);
        if (offset.magnitude > maxDist)
            offset = offset.normalized * maxDist;

        return transform.position + offset;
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
        superAiming = false;
        superAimCancelled = false;
        SetSuperAimAnim(false);
        HideAimIndicator();
    }

    void SetSuperAimAnim(bool active)
    {
        if (anim != null && anim.isInitialized && anim.runtimeAnimatorController != null)
            anim.SetBool("IsAimingSuper", active);
    }

    void FacePoint(Vector3 point)
    {
        Vector3 dir = point - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(dir);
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

    PlayerIdentity FindNearestEnemy(float maxRange = -1f)
    {
        PlayerIdentity best = null;
        float r = maxRange > 0f ? maxRange : shooter.range;
        float bestSqr = r * r;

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
        aimMaterial = MapBuilder.CreateMaterial(MapManager.SharedBaseMaterial, new Color(1f, 1f, 1f, 0.32f), "AimIndicator");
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
        aimObject.transform.localPosition = new Vector3(0f, 0.05f, 0f);
        aimObject.transform.rotation = Quaternion.LookRotation(direction);

        Color c = isSuper ? new Color(0.98f, 0.80f, 0.25f, 0.42f) : new Color(1f, 1f, 1f, 0.30f);
        aimMaterial.color = c;

        if (shooter.combatType == CombatType.Melee)
            BuildSectorMesh(shooter.range, 115f);
        else
            BuildBeamMesh(ClipRange(direction, shooter.range));
    }

    void ShowAreaAimIndicator(Vector3 worldCenter, float radius)
    {
        if (aimObject == null) return;

        aimObject.SetActive(true);
        aimObject.transform.position = new Vector3(worldCenter.x, 0.06f, worldCenter.z);
        aimObject.transform.rotation = Quaternion.identity;
        aimMaterial.color = new Color(0.98f, 0.80f, 0.25f, 0.38f);
        BuildCircleMesh(radius);
    }

    void BuildCircleMesh(float radius)
    {
        int segments = 28;
        var verts = new Vector3[segments + 2];
        var tris = new int[segments * 3];
        verts[0] = Vector3.zero;
        for (int i = 0; i <= segments; i++)
        {
            float angle = (float)i / segments * Mathf.PI * 2f;
            verts[i + 1] = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            if (i < segments)
            {
                tris[i * 3] = 0;
                tris[i * 3 + 1] = i + 2;
                tris[i * 3 + 2] = i + 1;
            }
        }
        aimMesh.Clear();
        aimMesh.vertices = verts;
        aimMesh.triangles = tris;
        aimMesh.RecalculateNormals();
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
