using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    [Tooltip("Degrees per second. Rumble feels snappy, so keep this high.")]
    public float turnSpeed = 720f;
    public float gravity = -20f;
    [Tooltip("Player always faces the mouse cursor. Turn off to face movement direction instead.")]
    public bool faceMouse = true;

    [Header("Animation")]
    public Animator animator;
    public string moveBoolParam = "IsMoving";
    public bool animationSpeedMatchesInput = false;

    [Header("References")]
    public Transform cameraTransform;

    [Tooltip("Cursor must be at least this far (world units) from the player to turn the player.")]
    public float aimDeadZone = 1f;

    CharacterController controller;
    float verticalVelocity;
    Vector3 lastAimPoint;

    void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawSphere(transform.position, 0.15f);
        Gizmos.color = Color.blue;
        Gizmos.DrawLine(transform.position, transform.position + transform.forward * 2f);
        if (Application.isPlaying)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(lastAimPoint, 0.2f);
        }
    }

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
    }

    void Update()
    {
        Vector2 input = ReadInput();
        Vector3 moveDir = GetCameraRelativeDirection(input);

        Vector3 velocity = moveDir * moveSpeed;

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;
        velocity.y = verticalVelocity;

        controller.Move(velocity * Time.deltaTime);

        bool isMoving = moveDir.sqrMagnitude > 0.001f;

        Vector3 faceDir = Vector3.zero;
        if (faceMouse && TryGetMouseGroundPoint(out Vector3 mousePoint))
        {
            lastAimPoint = mousePoint;
            faceDir = mousePoint - transform.position;
            faceDir.y = 0f;

            // Ignore near-center cursor positions to prevent rapid oscillation.
            if (faceDir.sqrMagnitude < aimDeadZone * aimDeadZone) faceDir = Vector3.zero;
        }
        else if (isMoving)
        {
            faceDir = moveDir;
        }

        if (faceDir.sqrMagnitude > 0.001f)
        {
            Quaternion target = Quaternion.LookRotation(faceDir, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
        }

        if (animator != null)
        {
            if (!string.IsNullOrEmpty(moveBoolParam)) animator.SetBool(moveBoolParam, isMoving);
            animator.speed = (isMoving && animationSpeedMatchesInput) ? Mathf.Max(0.5f, input.magnitude) : 1f;
        }
    }

    bool TryGetMouseGroundPoint(out Vector3 point)
    {
        point = Vector3.zero;
        Camera cam = Camera.main;
        if (cam == null) return false;

#if ENABLE_INPUT_SYSTEM
        if (Mouse.current == null) return false;
        Vector2 mousePos = Mouse.current.position.ReadValue();
#else
        Vector2 mousePos = Input.mousePosition;
#endif

        // Test against the player's ground plane rather than the full 3D scene.
        Ray ray = cam.ScreenPointToRay(mousePos);
        Plane plane = new Plane(Vector3.up, transform.position);
        if (plane.Raycast(ray, out float enter))
        {
            point = ray.GetPoint(enter);
            return true;
        }
        return false;
    }

    Vector2 ReadInput()
    {
        Vector2 v;
#if ENABLE_INPUT_SYSTEM
        v = Vector2.zero;
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v.y += 1;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v.y -= 1;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x += 1;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) v.x -= 1;
        }
        var pad = Gamepad.current;
        if (pad != null && pad.leftStick.ReadValue().sqrMagnitude > 0.04f)
            v = pad.leftStick.ReadValue();
#else
        v = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
        return Vector2.ClampMagnitude(v, 1f);
    }

    Vector3 GetCameraRelativeDirection(Vector2 input)
    {
        if (cameraTransform == null) return new Vector3(input.x, 0, input.y);

        Vector3 forward = cameraTransform.forward; forward.y = 0; forward.Normalize();
        Vector3 right = cameraTransform.right;     right.y = 0;   right.Normalize();
        return forward * input.y + right * input.x;
    }
}