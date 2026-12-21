using UnityEngine;

/// <summary>
/// Rumble-style camera: fixed angle looking down at the player from behind/above,
/// smoothly following without rotating. Attach to the Main Camera.
/// </summary>
public class FollowCamera : MonoBehaviour
{
    public Transform target;

    [Header("Framing")]
    public float distance = 12f;
    [Range(20f, 80f)] public float pitch = 50f;   // Angle looking down
    public float yaw = 0f;                        // Compass direction the camera faces
    public Vector3 targetOffset = new Vector3(0, 1f, 0); // Aim at chest, not feet

    [Header("Smoothing")]
    public float smoothTime = 0.15f;

    Vector3 velocity;

    void Start()
    {
        if (target == null)
        {
            var player = FindFirstObjectByType<PlayerController>();
            if (player != null) target = player.transform;
        }
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    void LateUpdate()
    {
        if (target == null) return;

        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 focus = target.position + targetOffset;
        Vector3 desiredPos = focus - rot * Vector3.forward * distance;

        transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref velocity, smoothTime);
        transform.rotation = rot;
    }
}
