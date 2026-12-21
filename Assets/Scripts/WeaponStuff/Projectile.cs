using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runtime behaviour for anything a weapon emits. Added automatically by WeaponSystem,
/// so projectile prefabs only need to be visuals (mesh, particles, a collider).
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Projectile : MonoBehaviour
{
    WeaponData data;
    Transform owner;
    LayerMask enemyMask;

    Vector3 dir, centerPos, baseScale, startFlatDir;
    float age, spinAngle, orbitAngle, yOffsetFromOwner, homingTimer;
    int pierceLeft;
    Transform homingTarget;
    Renderer[] renderers;
    MaterialPropertyBlock mpb;
    bool initialized;

    readonly Dictionary<Collider, float> lastHit = new Dictionary<Collider, float>();
    static readonly Collider[] buffer = new Collider[32];

    void Awake()
    {
        var rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        foreach (var c in GetComponentsInChildren<Collider>()) c.isTrigger = true;
        renderers = GetComponentsInChildren<Renderer>();
        baseScale = transform.localScale;
    }

    public void Initialize(WeaponData weapon, Vector3 direction, Transform ownerTransform, LayerMask enemies)
    {
        data = weapon;
        owner = ownerTransform;
        enemyMask = enemies;

        dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
        startFlatDir = new Vector3(dir.x, 0f, dir.z);
        startFlatDir = startFlatDir.sqrMagnitude > 0.0001f ? startFlatDir.normalized : Vector3.forward;

        centerPos = transform.position;
        yOffsetFromOwner = centerPos.y - owner.position.y;
        pierceLeft = weapon.pierce;
        mpb = new MaterialPropertyBlock();
        initialized = true;

        transform.rotation = Quaternion.LookRotation(dir);
        ApplyVisuals(0f);
    }

    void Update()
    {
        if (!initialized) return;

        float dt = Time.deltaTime;
        age += dt;
        if (age >= data.lifetime) { Destroy(gameObject); return; }

        float t = age / data.lifetime;
        float speed = data.speed * data.speedOverLifetime.Evaluate(t);
        Vector3 pos = centerPos;

        switch (data.movement)
        {
            case MovementType.Straight:
                centerPos += dir * speed * dt;
                pos = centerPos;
                break;

            case MovementType.Sine:
            {
                centerPos += dir * speed * dt;
                Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;
                pos = centerPos + side * Mathf.Sin(age * data.sineFrequency * Mathf.PI * 2f) * data.sineAmplitude;
                break;
            }

            case MovementType.Homing:
            {
                homingTimer -= dt;
                if (homingTimer <= 0f) { homingTarget = FindNearestEnemy(); homingTimer = 0.15f; }
                if (homingTarget != null)
                {
                    Vector3 to = homingTarget.position - centerPos;
                    to.y = 0f;
                    if (to.sqrMagnitude > 0.0001f)
                        dir = Vector3.RotateTowards(dir, to.normalized, data.homingTurnRate * Mathf.Deg2Rad * dt, 0f);
                }
                centerPos += dir * speed * dt;
                pos = centerPos;
                break;
            }

            case MovementType.Boomerang:
            {
                if (t >= data.boomerangTurnPoint)
                {
                    Vector3 home = owner.position + Vector3.up * yOffsetFromOwner;
                    Vector3 to = home - centerPos;
                    if (to.magnitude < 0.5f) { Destroy(gameObject); return; }
                    dir = to.normalized;
                }
                centerPos += dir * speed * dt;
                pos = centerPos;
                break;
            }

            case MovementType.Orbit:
            {
                orbitAngle += data.orbitAngularSpeed * data.speedOverLifetime.Evaluate(t) * dt;
                Vector3 offset = Quaternion.Euler(0f, orbitAngle, 0f) * startFlatDir * data.orbitRadius;
                pos = owner.position + Vector3.up * yOffsetFromOwner + offset;
                break;
            }

            case MovementType.Stationary:
                pos = centerPos;
                break;
        }

        transform.position = pos;
        spinAngle += data.spinSpeed * dt;
        transform.rotation = Quaternion.LookRotation(dir) * Quaternion.AngleAxis(spinAngle, data.spinAxis);
        ApplyVisuals(t);
    }

    void ApplyVisuals(float t)
    {
        transform.localScale = baseScale * data.size * data.sizeOverLifetime.Evaluate(t);

        if (data.tintProjectile)
        {
            Color c = data.colorOverLifetime.Evaluate(t);
            mpb.SetColor("_Color", c);      // Built-in pipeline
            mpb.SetColor("_BaseColor", c);  // URP / HDRP
            foreach (var r in renderers) if (r != null) r.SetPropertyBlock(mpb);
        }
    }

    Transform FindNearestEnemy()
    {
        int n = Physics.OverlapSphereNonAlloc(centerPos, data.homingRange, buffer, enemyMask);
        float best = float.MaxValue;
        Transform bestT = null;
        for (int i = 0; i < n; i++)
        {
            float d = (buffer[i].transform.position - centerPos).sqrMagnitude;
            if (d < best) { best = d; bestT = buffer[i].transform; }
        }
        return bestT;
    }

    void OnTriggerEnter(Collider other) => TryHit(other);

    void OnTriggerStay(Collider other)
    {
        if (initialized && data.rehitInterval > 0f) TryHit(other);
    }

    void TryHit(Collider other)
    {
        if (!initialized) return;
        if ((enemyMask.value & (1 << other.gameObject.layer)) == 0) return;

        if (lastHit.TryGetValue(other, out float last))
        {
            if (data.rehitInterval <= 0f || Time.time - last < data.rehitInterval) return;
        }
        lastHit[other] = Time.time;

        // Orbiters and zones have no meaningful travel direction, so push enemies away from them instead
        Vector3 hitDir = dir;
        if (data.movement == MovementType.Orbit || data.movement == MovementType.Stationary)
        {
            hitDir = other.transform.position - transform.position;
            hitDir.y = 0f;
            if (hitDir.sqrMagnitude < 0.0001f) hitDir = dir;
        }

        var target = other.GetComponentInParent<IDamageable>();
        if (target != null) target.TakeDamage(data.damage, hitDir.normalized, data.knockback);

        if (data.hitEffectPrefab != null)
            Instantiate(data.hitEffectPrefab, transform.position, Quaternion.identity);

        if (data.pierce >= 0)
        {
            if (pierceLeft <= 0) Destroy(gameObject);
            else pierceLeft--;
        }
    }
}