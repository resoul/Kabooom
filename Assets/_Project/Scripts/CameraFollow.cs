using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 9f, -6f);
    public float smoothSpeed = 8f;

    [Header("Map Bounds (prevent showing void beyond walls)")]
    public bool clampToMap = true;
    public Vector2 mapHalfSize = new Vector2(25f, 25f);
    public float margin = 4f;

    void LateUpdate()
    {
        if (target == null) return;

        transform.position = Vector3.Lerp(transform.position, GetDesired(), smoothSpeed * Time.deltaTime);

        float angle = Mathf.Atan2(offset.y, -offset.z) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(angle, 0f, 0f);
    }

    public void Snap()
    {
        if (target == null) return;
        transform.position = GetDesired();
    }

    Vector3 GetDesired()
    {
        Vector3 desired = target.position + offset;

        if (clampToMap)
        {
            float limX = Mathf.Max(0f, mapHalfSize.x - margin);
            float limZ = Mathf.Max(0f, mapHalfSize.y - margin);
            desired.x = Mathf.Clamp(desired.x, -limX, limX);
            desired.z = Mathf.Clamp(desired.z, -limZ + offset.z, limZ + offset.z);
        }
        return desired;
    }
}
