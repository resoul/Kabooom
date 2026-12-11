using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 12.5f, -7.5f);
    public float smoothSpeed = 8f;
    public float horizontalLimit = 3.5f;

    void LateUpdate()
    {
        if (target == null) return;

        float clampedX = Mathf.Clamp(target.position.x * 0.45f, -horizontalLimit, horizontalLimit);
        Vector3 desiredPos = new Vector3(clampedX, offset.y, target.position.z + offset.z);

        transform.position = Vector3.Lerp(transform.position, desiredPos, smoothSpeed * Time.deltaTime);
    }
}