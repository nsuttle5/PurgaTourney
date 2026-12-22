using UnityEngine;

public class FollowCamera : MonoBehaviour
{
    public Transform target;

    [Header("Framing")]
    public float distance = 12f;
    [Range(20f, 80f)] public float pitch = 50f;
    public float yaw = 0f;
    public Vector3 targetOffset = new Vector3(0, 1f, 0);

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

        // Keep the camera at a fixed angle while smoothing only its position.
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 focus = target.position + targetOffset;
        Vector3 desiredPos = focus - rot * Vector3.forward * distance;

        transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref velocity, smoothTime);
        transform.rotation = rot;
    }
}
