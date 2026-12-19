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

    bool touchAiming;
    float touchAimHoldTime;
    Vector2 touchAimStick;

    bool touchSuperAiming;
    float touchSuperHoldTime;
    Vector2 touchSuperStick;

    public bool MouseAimMode => !PlayerInput.UseTouch && GameSettings.MouseAim;
    public bool ControlsFacing => MouseAimMode && Mouse.current != null;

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
        if (Time.timeScale <= 0f || shooter.AbilityLocksActions || (health != null && health.IsDead))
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
                if (!shooter.UsesGroundSuper && shooter.ActiveAbility == null)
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
                    PreviewAimedSuper(superTargetPoint);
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
                    if (quickTap) TriggerSuper(mouse);
                    else CommitAimedSuper(superTargetPoint);
                }
                return;
            }
        }

        if (superAiming) return;

        if (MouseAimMode && mouse != null)
        {
            bool overUi = IsPointerOverUi();
            if (!overUi) UpdateMouseAim(mouse);

            bool fire = mouse.leftButton.wasPressedThisFrame
                || (mouse.leftButton.isPressed && shooter.Ready);
            if (fire && !overUi && aimDirection.sqrMagnitude > 0.01f)
                shooter.TryShoot(aimDirection);
        }
        else if (!PlayerInput.UseTouch && mouse != null)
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

        if (touchSuperAiming)
        {
            if (!shooter.SuperReady)
            {
                touchSuperAiming = false;
                touchSuperHoldTime = 0f;
                SetSuperAimAnim(false);
                HideAimIndicator();
            }
            else
            {
                touchSuperHoldTime += Time.deltaTime;
                UpdateTouchSuperAimIndicator();
            }
        }
        else if (touchAiming)
        {
            touchAimHoldTime += Time.deltaTime;
            UpdateTouchAimIndicator();
        }
    }

    public void TriggerSuperFromUi()
    {
        if (Time.timeScale <= 0f || !shooter.SuperReady) return;
        TriggerSuper(Mouse.current);
    }

    public void SetTouchAim(Vector2 stick)
    {
        if (Time.timeScale <= 0f || (health != null && health.IsDead)) return;
        if (!touchAiming)
        {
            touchAiming = true;
            touchAimHoldTime = 0f;
        }
        touchAimStick = stick;
        if (!touchSuperAiming)
            UpdateTouchAimIndicator();
    }

    public void ReleaseTouchAim(Vector2 stick, bool quickTap, bool cancelled)
    {
        touchAiming = false;
        touchAimHoldTime = 0f;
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
        if (!touchSuperAiming)
        {
            touchSuperAiming = true;
            touchSuperHoldTime = 0f;
        }
        touchSuperStick = stick;
        UpdateTouchSuperAimIndicator();
    }

    public void ReleaseTouchSuperAim(Vector2 stick, bool quickTap, bool cancelled)
    {
        touchSuperAiming = false;
        touchSuperHoldTime = 0f;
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

        CommitAimedSuper(transform.position + norm * (Mathf.Clamp01(stick.magnitude) * shooter.SuperAimDistance));
    }

    void UpdateTouchAimIndicator()
    {
        if (touchAimHoldTime < QuickTapThreshold || touchAimStick.magnitude < 0.16f)
        {
            HideAimIndicator();
            return;
        }

        Vector3 dir = StickToWorldDirection(touchAimStick);
        if (dir.sqrMagnitude > 0.001f)
            ShowAimIndicator(dir.normalized, false);
        else
            HideAimIndicator();
    }

    void UpdateTouchSuperAimIndicator()
    {
        if (touchSuperHoldTime < QuickTapThreshold || touchSuperStick.magnitude < 0.16f)
        {
            SetSuperAimAnim(false);
            HideAimIndicator();
            return;
        }

        Vector3 dir = StickToWorldDirection(touchSuperStick);
        if (dir.sqrMagnitude < 0.001f) return;
        Vector3 norm = dir.normalized;

        PreviewAimedSuper(transform.position + norm *
            (Mathf.Clamp01(touchSuperStick.magnitude) * shooter.SuperAimDistance));
    }

    void CommitAimedSuper(Vector3 target)
    {
        if (shooter.UsesGroundSuper) shooter.TryUseSuperAt(target);
        else shooter.TryUseSuper(target - transform.position);
    }

    void PreviewAimedSuper(Vector3 requestedPoint)
    {
        if (shooter.UsesTargetedSuper)
        {
            PlayerIdentity target = shooter.Abilities.FindLeapTarget(requestedPoint - transform.position);
            bool canLand = shooter.Abilities.TryGetLeapLanding(target, out Vector3 landing);
            ShowAreaAimIndicator(canLand ? landing : requestedPoint, shooter.SuperAimRadius);
            if (!canLand) aimMaterial.color = new Color(1f, 0.2f, 0.2f, 0.45f);
            return;
        }

        Vector3 point = requestedPoint;
        bool valid = shooter.ActiveAbility == null || shooter.Abilities.TryResolveAim(requestedPoint, out point);
        Vector3 direction = point - transform.position;
        direction.y = 0f;

        SetSuperAimAnim(shooter.UsesGroundSuper);
        if (shooter.UsesGroundSuper || (shooter.ActiveAbility != null && shooter.ActiveAbility.CentersOnCaster))
        {
            if (shooter.UsesGroundSuper) FacePoint(point);
            ShowAreaAimIndicator(point, shooter.SuperAimRadius);
        }
        else if (shooter.ActiveAbility != null)
        {
            Vector3 requestedDirection = requestedPoint - transform.position;
            requestedDirection.y = 0f;
            if (requestedDirection.sqrMagnitude < 0.0001f)
            {
                HideAimIndicator();
                return;
            }
            ShowAimIndicator(requestedDirection.normalized, true);
            BuildBeamMesh(Mathf.Max(0.2f, direction.magnitude), shooter.SuperAimRadius, 0f);
        }
        else
        {
            ShowAimIndicator(direction.normalized, true);
        }

        if (!valid) aimMaterial.color = new Color(1f, 0.2f, 0.2f, 0.45f);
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
        if (shooter.UsesTargetedSuper)
        {
            if (mouse != null && TryGetMouseDirection(mouse, out Vector3 targetDirection))
                shooter.TryUseSuper(targetDirection);
            else
                shooter.TryUseSuperOn(FindNearestEnemy(shooter.SuperReach));
            return;
        }

        if (shooter.UsesGroundSuper)
        {
            TriggerAreaSuperQuick();
            return;
        }

        Vector3 dir;
        if (shooter.ActiveAbility != null && mouse == null)
        {
            PlayerIdentity target = FindNearestEnemy(shooter.SuperReach);
            shooter.TryUseSuper(target != null ? target.transform.position - transform.position : transform.forward);
            return;
        }

        if (MouseAimMode)
        {
            if (shooter.ActiveAbility == null || mouse == null || !TryGetMouseDirection(mouse, out dir))
                dir = aimDirection.sqrMagnitude > 0.01f ? aimDirection : transform.forward;
            shooter.TryUseSuper(dir);
            return;
        }

        PlayerIdentity enemy = FindBestTarget(transform.forward);
        if (enemy != null)
            dir = LeadDirection(enemy);
        else if (mouse != null && TryGetMouseDirection(mouse, out dir))
            { }
        else
            dir = transform.forward;

        shooter.TryUseSuper(dir);
    }

    void TriggerAreaSuperQuick()
    {
        if (MouseAimMode && Mouse.current != null)
        {
            shooter.TryUseSuperAt(GetClampedMousePoint(Mouse.current));
            return;
        }

        PlayerIdentity enemy = FindNearestEnemy(shooter.SuperAimDistance);
        Vector3 target = enemy != null
            ? enemy.transform.position
            : transform.position + transform.forward * (shooter.SuperAimDistance * 0.65f);
        shooter.TryUseSuperAt(target);
    }

    Vector3 GetClampedMousePoint(Mouse mouse)
    {
        Vector3 fallback = transform.position + transform.forward * (shooter.SuperAimDistance * 0.65f);
        if (mouse == null) return fallback;
        if (cam == null) cam = Camera.main;
        if (cam == null) return fallback;

        Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
        var plane = new Plane(Vector3.up, Vector3.zero);
        if (!plane.Raycast(ray, out float enter)) return fallback;

        Vector3 hit = ray.GetPoint(enter);
        Vector3 offset = hit - transform.position;
        offset.y = 0f;
        float maxDist = shooter.SuperAimDistance;
        if (offset.magnitude > maxDist)
            offset = offset.normalized * maxDist;

        return transform.position + offset;
    }

    void QuickFire()
    {
        if (MouseAimMode)
        {
            shooter.TryShoot(aimDirection.sqrMagnitude > 0.01f ? aimDirection : transform.forward);
            return;
        }

        PlayerIdentity enemy = FindBestTarget(transform.forward);
        Vector3 dir = enemy != null ? LeadDirection(enemy) : transform.forward;
        shooter.TryShoot(dir);
    }

    void UpdateMouseAim(Mouse mouse)
    {
        if (!TryGetMouseDirection(mouse, out Vector3 d)) return;

        aimDirection = d.normalized;
        transform.rotation = Quaternion.Slerp(transform.rotation,
            Quaternion.LookRotation(aimDirection), 25f * Time.deltaTime);
    }

    PlayerIdentity FindBestTarget(Vector3 intended, float coneHalfDeg = 55f)
    {
        intended.y = 0f;
        if (intended.sqrMagnitude < 0.0001f) intended = transform.forward;
        intended.Normalize();

        PlayerIdentity best = null;
        float bestScore = float.MaxValue;

        foreach (PlayerIdentity other in PlayerIdentity.All)
        {
            if (other == identity || !identity.IsEnemyOf(other)) continue;

            Health otherHealth;
            if (other.TryGetComponent(out otherHealth) && otherHealth.IsDead) continue;

            GrassStealth stealth;
            if (other.TryGetComponent(out stealth) && !stealth.IsVisibleTo(identity)) continue;

            Vector3 d = other.transform.position - transform.position;
            d.y = 0f;
            float dist = d.magnitude;
            if (dist > shooter.range) continue;

            float angle = dist > 0.01f ? Vector3.Angle(intended, d) : 0f;
            if (angle > coneHalfDeg) continue;
            if (!shooter.HasLineOfFire(other)) continue;

            float score = dist * (1f + angle / coneHalfDeg);
            if (score < bestScore)
            {
                bestScore = score;
                best = other;
            }
        }
        return best;
    }

    Vector3 LeadDirection(PlayerIdentity target)
    {
        Vector3 to = target.transform.position - transform.position;
        to.y = 0f;

        Vector3 vel = Vector3.zero;
        CharacterController cc;
        if (target.TryGetComponent(out cc)) vel = cc.velocity;
        vel.y = 0f;

        float speed = Mathf.Max(1f, shooter.bulletSpeed);
        float t = to.magnitude / speed;
        Vector3 lead = to + vel * t;

        return lead.sqrMagnitude > 0.0001f ? lead : to;
    }

    void CancelAim()
    {
        aiming = false;
        aimCancelled = false;
        superAiming = false;
        superAimCancelled = false;
        touchAiming = false;
        touchAimHoldTime = 0f;
        touchSuperAiming = false;
        touchSuperHoldTime = 0f;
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

    void BuildBeamMesh(float length, float halfWidth = BeamHalfWidth, float start = 0.35f)
    {
        aimMesh.Clear();
        aimMesh.vertices = new[]
        {
            new Vector3(-halfWidth, 0f, start),
            new Vector3(halfWidth, 0f, start),
            new Vector3(halfWidth, 0f, length),
            new Vector3(-halfWidth, 0f, length)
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
