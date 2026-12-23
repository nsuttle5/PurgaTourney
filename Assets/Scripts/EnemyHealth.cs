using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public enum LieDownMode { None, OnBack, FaceDown }
public enum DeathStyle { Ragdoll, Dissolve }

public class EnemyHealth : MonoBehaviour, IDamageable
{
    [Header("Health")]
    public float maxHealth = 30f;

    [Header("Death Style")]
    [Tooltip("Dissolve: the soul drains away (cheap, good for hordes). Ragdoll: physics tumble (good for mini-bosses).")]
    public DeathStyle deathStyle = DeathStyle.Dissolve;
    [Tooltip("Dissolve only. How long the soul takes to drain away.")]
    public float dissolveDuration = 1f;
    [Tooltip("Dissolve only. Distance the body is pushed away from the hit while it fades.")]
    public float dissolveDriftBack = 1f;
    [Tooltip("Dissolve only. Distance the soul rises while it fades.")]
    public float dissolveDriftUp = 0.6f;

    [Header("Launch (Ragdoll only)")]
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

    [Header("After Landing (Ragdoll only)")]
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

        // Stop scripted motion before handing control to physics or the dissolve.
        var animator = GetComponentInChildren<Animator>();
        if (animator != null) animator.enabled = false;
        foreach (var b in disableOnDeath) if (b != null) b.enabled = false;

        // Make the corpse invisible to projectiles
        int deadLayer = LayerMask.NameToLayer(deadLayerName);
        if (deadLayer >= 0) SetLayerRecursive(gameObject, deadLayer);

        if (deathStyle == DeathStyle.Dissolve)
        {
            StartDissolveDeath(hitDirection);
            return;
        }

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

        rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.useGravity = true;
        rb.mass = mass;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        Vector3 launch = hitDirection * (launchSpeed + knockback * knockbackBonus) + Vector3.up * launchUp;
        rb.AddForce(launch, ForceMode.VelocityChange);

        Vector3 tumbleAxis = Vector3.Cross(Vector3.up, hitDirection);
        rb.AddTorque(tumbleAxis * tumbleSpin + Random.insideUnitSphere * randomSpin, ForceMode.VelocityChange);

        StartCoroutine(DeathRoutine(hitDirection));
    }

    // ------------------------------------------------------------------ Dissolve death

    void StartDissolveDeath(Vector3 hitDir)
    {
        // No physics for a dissolving soul
        var cc = GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        var body = GetComponent<Rigidbody>();
        if (body != null) body.isKinematic = true;

        if (SupportsDissolve())
        {
            var soul = GetComponent<SoulDissolve>();
            if (soul == null) soul = gameObject.AddComponent<SoulDissolve>();
            soul.duration = dissolveDuration;
            soul.DissolveOut(() => Destroy(gameObject));
        }
        else
        {
            Debug.LogWarning($"{name}: no material with a _Dissolve property found (use the Purga/Memory Lit shader). Shrinking instead.", this);
            StartCoroutine(ShrinkAway(dissolveDuration));
        }

        StartCoroutine(DriftRoutine(hitDir));
    }

    bool SupportsDissolve()
    {
        foreach (var r in GetComponentsInChildren<Renderer>())
            foreach (var m in r.sharedMaterials)
                if (m != null && m.HasProperty("_Dissolve")) return true;
        return false;
    }

    // Pushes the body back from the hit and lifts it a little while it fades
    IEnumerator DriftRoutine(Vector3 dir)
    {
        Vector3 start = transform.position;
        float t = 0f;
        while (t < dissolveDuration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dissolveDuration);
            float easeOut = 1f - (1f - k) * (1f - k);
            transform.position = start + dir * dissolveDriftBack * easeOut + Vector3.up * dissolveDriftUp * k;
            yield return null;
        }
    }

    IEnumerator ShrinkAway(float duration)
    {
        Vector3 startScale = transform.localScale;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t / duration);
            yield return null;
        }
        Destroy(gameObject);
    }

    // ------------------------------------------------------------------ Ragdoll death

    IEnumerator DeathRoutine(Vector3 hitDir)
    {
        yield return new WaitForSeconds(minTumbleTime);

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

        // Rotate the physics body into the selected resting pose.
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

        // Remove physics and then shrink before despawning.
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