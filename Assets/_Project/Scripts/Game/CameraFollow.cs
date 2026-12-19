using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    public Transform target;
    public bool autoFindTarget = true;

    [Header("View")]
    [Range(30f, 85f)] public float pitch = 55f;
    public float distance = 13f;
    public float spectatorDistanceBonus = 4.5f;
    public bool autoFlipYaw;
    public float fieldOfView = 40f;
    public float smoothTime = 0.12f;

    [Header("Map Bounds")]
    public bool clampToMap = true;
    public float margin = 3f;
    public Vector2 fallbackMapHalfSize = new Vector2(10f, 16f);

    [Header("Without Target")]
    public bool overviewWithoutTarget = true;

    Camera cam;
    MapManager mapManager;
    PlayerSpawner spawner;
    Transform lastTarget;
    Vector3 focus;
    Vector3 velocity;
    bool hasFocus;
    float searchTimer;
    float noTargetTime;
    bool warned;
    float activeDistance;
    float distanceVelocity;
    float yaw;
    bool yawLocked;

    public bool Spectating { get; private set; }

    public void SetSpectateTarget(Transform newTarget)
    {
        Spectating = true;
        target = newTarget;
        lastTarget = newTarget;
    }

    public void ClearSpectate()
    {
        Spectating = false;
        target = null;
        lastTarget = null;
        hasFocus = false;
        yawLocked = false;
        yaw = 0f;
    }

    void Awake()
    {
        cam = GetComponent<Camera>();
        autoFlipYaw = GameSettings.AutoFlipCamera;
    }

    void LateUpdate()
    {
        if (target == null && autoFindTarget)
        {
            if (MapManager.Loading) searchTimer = 0f;
            searchTimer -= Time.unscaledDeltaTime;
            if (searchTimer <= 0f)
            {
                target = FindTarget();
                searchTimer = MapManager.Loading ? 0f : 0.25f;
            }
        }

        if (target != lastTarget)
        {
            lastTarget = target;
            if (!Spectating) hasFocus = false;

            if (target != null)
            {
                if (!Spectating && !yawLocked)
                {
                    yaw = autoFlipYaw && target.position.z > 0.5f ? 180f : 0f;
                    yawLocked = true;
                }
                noTargetTime = 0f;
                warned = false;
                Debug.Log("CameraFollow: following " + target.name);
            }
        }

        if (target == null)
        {
            noTargetTime += Time.unscaledDeltaTime;
            if (!warned && noTargetTime > 3f)
            {
                warned = true;
                Debug.LogWarning("CameraFollow: no target found (Human Index is -1 or the human fighter is dead). Showing the whole map.");
            }
        }

        Vector3 desired;
        float currentDistance;

        if (target != null)
        {
            desired = ClampFocus(target.position);
            currentDistance = Spectating ? distance + spectatorDistanceBonus : distance;
        }
        else if (overviewWithoutTarget)
        {
            desired = Vector3.zero;
            currentDistance = OverviewDistance();
        }
        else
        {
            return;
        }

        if (!hasFocus)
        {
            focus = desired;
            velocity = Vector3.zero;
            activeDistance = currentDistance;
            distanceVelocity = 0f;
            hasFocus = true;
        }
        else
        {
            focus = Vector3.SmoothDamp(focus, desired, ref velocity, smoothTime);
            activeDistance = Mathf.SmoothDamp(activeDistance, currentDistance, ref distanceVelocity, smoothTime * 2f);
        }

        Apply(activeDistance);
    }

    void Apply(float currentDistance)
    {
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        cam.orthographic = false;
        cam.fieldOfView = fieldOfView;
        transform.rotation = rotation;
        transform.position = focus - rotation * Vector3.forward * currentDistance + CameraShake.Sample(rotation);
    }

    Transform FindTarget()
    {
        if (spawner == null) spawner = FindAnyObjectByType<PlayerSpawner>();
        if (spawner != null && spawner.Human != null) return spawner.Human;

        GameObject tagged = GameObject.FindGameObjectWithTag("Player");
        return tagged != null ? tagged.transform : null;
    }

    Vector2 MapHalf()
    {
        if (mapManager == null) mapManager = FindAnyObjectByType<MapManager>();
        if (mapManager != null && mapManager.CurrentGrid != null)
        {
            MapGrid grid = mapManager.CurrentGrid;
            return new Vector2(grid.Cols * MapBuilder.Cell * 0.5f, grid.Rows * MapBuilder.Cell * 0.5f);
        }
        return fallbackMapHalfSize;
    }

    Vector3 ClampFocus(Vector3 position)
    {
        position.y = 0f;
        if (!clampToMap) return position;

        Vector2 half = MapHalf();
        float limitX = Mathf.Max(0f, half.x - margin);
        float limitZ = Mathf.Max(0f, half.y - margin);
        position.x = Mathf.Clamp(position.x, -limitX, limitX);
        position.z = Mathf.Clamp(position.z, -limitZ, limitZ);
        return position;
    }

    float OverviewDistance()
    {
        Vector2 half = MapHalf();
        return Mathf.Max(half.x, half.y) * 2f * 1.35f;
    }
}
