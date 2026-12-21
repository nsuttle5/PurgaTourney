using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public enum LieDownMode { None, OnBack, FaceDown }

/// <summary>
/// Enemy health + goat-simulator style death: the enemy is launched away from the hit,
/// tumbles, settles, lies there for a moment, then shrinks away and despawns.
/// Put on the enemy root. The enemy needs a normal (non-trigger) collider.
/// </summary>
public class EnemyHealth : MonoBehaviour, IDamageable
{
    [Header("Health")]
    public float maxHealth = 30f;

    [Header("Launch")]
    [Tooltip("Horizontal speed away from the hit.")]
    public float launchSpeed = 12f;
    [Tooltip("Upward speed. Higher = bigger hop.")]
    public float launchUp = 6f;
    [Tooltip("Extra launch speed per point of weapon knockback.")]
    public float knockbackBonus = 1f;
    [Tooltip("Tumble strength (backflip) and random wobble on top of it.")]
    public float tumbleSpin = 12f;
    public float randomSpin = 6f;
    public float mass = 1f;

    [Header("After Landing")]
    public float minTumbleTime = 0.4f;
    public float maxTumbleTime = 3f;
    [Tooltip("Speed below which the body counts as settled.")]
    public float settleSpeed = 0.5f;
    public LieDownMode lieDown = LieDownMode.OnBack;
    public float lieDownDuration = 0.25f;
    [Tooltip("Extra rotation if your model's 'forward' isn't the way it faces. Tweak until it lies flat.")]
    public Vector3 lyingOffsetEuler = Vector3.zero;
    public float lieTime = 1.5f;
    public float shrinkDuration = 0.4f;

    [Header("Setup")]
    [Tooltip("Layer applied on death so projectiles ignore the corpse. Create it in Layers.")]
    public string deadLayerName = "Debris";
    [Tooltip("Extra components to switch off on death (AI, movement, etc.). Animator and CharacterController are handled automatically.")]
    public Behaviour[] disableOnDeath;

    [Header("Events")]
    public UnityEvent onDeath;

    float health;
    bool dead;
    Rigidbody rb;

    void Awake() => health = maxHealth;

    public void TakeDamage(float amount, Vector3 hitDirection, float knockback)
    {
        if (dead) return;
        health -= amount;
        if (health <= 0f) Die(hitDirection, knockback);
    }

    public void Die(Vector3 hitDirection, float knockback = 0f)
    {
        if (dead) return;
        dead = true;
        onDeath?.Invoke();

        hitDirection.y = 0f;
        hitDirection = hitDirection.sqrMagnitude > 0.0001f ? hitDirection.normalized : -transform.forward;

        // Switch off anything that would fight the physics
        var animator = GetComponentInChildren<Animator>();
        if (animator != null) animator.enabled = false;
        foreach (var b in disableOnDeath) if (b != null) b.enabled = false;

        var cc = GetComponent<CharacterController>();
        bool hasSolid = false;
        foreach (var c in GetComponentsInChildren<Collider>())
            if (c.enabled && !c.isTrigger && !(c is CharacterController)) hasSolid = true;

        if (!hasSolid)
        {
            var cap = gameObject.AddComponent<CapsuleCollider>();
            cap.height = cc != null ? cc.height : 2f;
            cap.radius = cc != null ? cc.radius : 0.5f;
            cap.center = cc != null ? cc.center : new Vector3(0f, 1f, 0f);
        }
        if (cc != null) cc.enabled = false;

        // Make the corpse invisible to projectiles
        int deadLayer = LayerMask.NameToLayer(deadLayerName);
        if (deadLayer >= 0) SetLayerRecursive(gameObject, deadLayer);

        // Physics body
        rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.useGravity = true;
        rb.mass = mass;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        // Fling away from the hit, with a backflip tumble plus a bit of chaos
        Vector3 launch = hitDirection * (launchSpeed + knockback * knockbackBonus) + Vector3.up * launchUp;
        rb.AddForce(launch, ForceMode.VelocityChange);

        Vector3 tumbleAxis = Vector3.Cross(Vector3.up, hitDirection);
        rb.AddTorque(tumbleAxis * tumbleSpin + Random.insideUnitSphere * randomSpin, ForceMode.VelocityChange);

        StartCoroutine(DeathRoutine(hitDirection));
    }

    IEnumerator DeathRoutine(Vector3 hitDir)
    {
        yield return new WaitForSeconds(minTumbleTime);

        // Wait until it stops moving (or give up after maxTumbleTime)
        float elapsed = minTumbleTime;
        Vector3 last = transform.position;
        while (elapsed < maxTumbleTime)
        {
            yield return new WaitForSeconds(0.1f);
            elapsed += 0.1f;
            float speed = (transform.position - last).magnitude / 0.1f;
            last = transform.position;
            if (speed < settleSpeed) break;
        }

        // Flop flat
        if (lieDown != LieDownMode.None)
        {
            Quaternion start = rb.rotation;
            Vector3 facing = lieDown == LieDownMode.OnBack ? Vector3.up : Vector3.down;
            Quaternion target = Quaternion.LookRotation(facing, hitDir) * Quaternion.Euler(lyingOffsetEuler);

            float e = 0f;
            while (e < lieDownDuration)
            {
                yield return new WaitForFixedUpdate();
                e += Time.fixedDeltaTime;
                rb.angularVelocity = Vector3.zero;
                rb.MoveRotation(Quaternion.Slerp(start, target, Mathf.SmoothStep(0f, 1f, e / lieDownDuration)));
            }
        }

        yield return new WaitForSeconds(lieTime);

        // Shrink away
        rb.isKinematic = true;
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;

        Vector3 startScale = transform.localScale;
        float t = 0f;
        while (t < shrinkDuration)
        {
            t += Time.deltaTime;
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t / shrinkDuration);
            yield return null;
        }
        Destroy(gameObject);
    }

    static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform) SetLayerRecursive(child.gameObject, layer);
    }
}
