using System.Collections;
using UnityEngine;

public class WeaponSystem : MonoBehaviour
{
    [Header("Data")]
    public PlayerData playerData;
    [Tooltip("Only used when no Player Data is assigned. Otherwise the slot count is the length of Player Data's Weapon Slots array.")]
    [Min(1)] public int slotCount = 6;

    [Header("Ring Layout")]
    public float ringRadius = 1.5f;
    public float ringHeight = 1f;
    [Tooltip("Ring grows if needed so neighbouring slots are never closer than this. 0 = off.")]
    public float minSlotSpacing = 0.6f;

    [Header("Combat")]
    public LayerMask enemyLayers;
    [Tooltip("Global multiplier on every weapon's fire rate.")]
    public float attackSpeedMultiplier = 1f;

    [Header("Animation")]
    public Animator animator;
    public string attackTrigger = "Attack";
    [Tooltip("Plays the attack animation whenever this slot fires. -1 = never.")]
    public int animationSlot = 0;

    class Slot
    {
        public WeaponData weapon;
        public Transform anchor;
        public GameObject model;
        public float timer;
        public int volleyIndex;
    }

    Slot[] slots;
    readonly Collider[] buffer = new Collider[32];

    void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        ResizeSlots(DesiredSlotCount());
    }

    int DesiredSlotCount()
    {
        if (playerData != null && playerData.weaponSlots != null && playerData.weaponSlots.Length > 0)
            return playerData.weaponSlots.Length;
        return Mathf.Max(1, slotCount);
    }

    void ResizeSlots(int count)
    {
        Slot[] old = slots ?? new Slot[0];
        Slot[] next = new Slot[count];

        for (int i = 0; i < count; i++)
        {
            if (i < old.Length) { next[i] = old[i]; continue; }
            var anchor = new GameObject($"WeaponSlot_{i}").transform;
            anchor.SetParent(transform, false);
            next[i] = new Slot { anchor = anchor };
        }

        for (int i = count; i < old.Length; i++)
        {
            // Cancel old bursts and remove slots that are no longer active.
            old[i].weapon = null;
            if (old[i].anchor != null) Destroy(old[i].anchor.gameObject);
        }

        slots = next;

        for (int i = old.Length; i < count; i++)
            if (playerData != null && i < playerData.weaponSlots.Length)
                EquipWeapon(i, playerData.weaponSlots[i]);
    }

    void Update()
    {
        int desired = DesiredSlotCount();
        if (desired != slots.Length) ResizeSlots(desired);

        for (int i = 0; i < slots.Length; i++)
        {
            Slot s = slots[i];
            PositionAnchor(s.anchor, i, slots.Length);

            if (s.weapon == null) continue;

            s.timer += Time.deltaTime * attackSpeedMultiplier;
            if (s.timer >= s.weapon.fireInterval)
            {
                s.timer -= s.weapon.fireInterval;
                StartCoroutine(FireVolley(s, i));
            }
        }
    }

    void PositionAnchor(Transform anchor, int index, int count)
    {
        Quaternion rot = Quaternion.Euler(0f, 360f / count * index, 0f);
        anchor.localRotation = rot;
        anchor.localPosition = rot * Vector3.forward * EffectiveRadius(count) + Vector3.up * ringHeight;
    }

    float EffectiveRadius(int count)
    {
        if (minSlotSpacing <= 0f || count < 2) return ringRadius;
        float needed = minSlotSpacing / (2f * Mathf.Sin(Mathf.PI / count));
        return Mathf.Max(ringRadius, needed);
    }

    public void EquipWeapon(int index, WeaponData weapon)
    {
        if (slots == null || index < 0 || index >= slots.Length) return;

        Slot s = slots[index];
        s.weapon = weapon;
        s.volleyIndex = 0;
        s.timer = weapon != null ? weapon.fireInterval : 0f;

        if (s.model != null) Destroy(s.model);
        s.model = null;
        if (weapon == null) return;

        if (weapon.weaponModelPrefab != null)
        {
            s.model = Instantiate(weapon.weaponModelPrefab, s.anchor);
        }
        else
        {
            s.model = GameObject.CreatePrimitive(PrimitiveType.Cube);
            s.model.transform.SetParent(s.anchor, false);
            s.model.transform.localScale = Vector3.one * 0.3f;
            s.model.GetComponent<Renderer>().material.color = WeaponTypeInfo.GetColor(weapon.weaponType);
        }
        s.model.transform.localPosition = Vector3.zero;
        s.model.transform.localRotation = Quaternion.identity;

        foreach (var c in s.model.GetComponentsInChildren<Collider>()) Destroy(c);
    }

    IEnumerator FireVolley(Slot s, int index)
    {
        WeaponData w = s.weapon;
        if (animator != null && index == animationSlot && !string.IsNullOrEmpty(attackTrigger))
            animator.SetTrigger(attackTrigger);

        // Preserve weapon state while coroutine bursts are in progress.
        float volleyOffset = w.volleyAngleOffset + s.volleyIndex * w.rotationPerVolley;
        s.volleyIndex++;

        int bursts = Mathf.Max(1, w.burstCount);
        for (int b = 0; b < bursts; b++)
        {
            if (s.weapon != w) yield break;
            FireShots(s, w, volleyOffset);
            if (b < bursts - 1 && w.burstDelay > 0f)
                yield return new WaitForSeconds(w.burstDelay);
        }
    }

    void FireShots(Slot s, WeaponData w, float volleyOffset)
    {
        Vector3 baseDir = GetBaseDirection(s, w);
        Vector3 side = Vector3.Cross(Vector3.up, baseDir);
        int n = Mathf.Max(1, w.projectilesPerVolley);

        if (w.muzzleEffectPrefab != null)
            Instantiate(w.muzzleEffectPrefab, s.anchor.position, Quaternion.LookRotation(baseDir));

        for (int i = 0; i < n; i++)
        {
            float angle = 0f;
            // 360 degrees creates a ring; smaller angles create a fan.
            if (n > 1)
            {
                angle = w.arcAngle >= 360f
                    ? 360f / n * i
                    : -w.arcAngle * 0.5f + w.arcAngle * i / (n - 1);
            }
            angle += volleyOffset + Random.Range(-w.angleJitter, w.angleJitter);

            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * baseDir;
            float lateral = n > 1 ? (i - (n - 1) * 0.5f) * w.lateralSpacing : 0f;
            Vector3 pos = s.anchor.position + baseDir * w.spawnForwardOffset + side * lateral;

            SpawnProjectile(w, pos, dir);
        }
    }

    void SpawnProjectile(WeaponData w, Vector3 pos, Vector3 dir)
    {
        GameObject go;
        if (w.projectilePrefab != null)
        {
            go = Instantiate(w.projectilePrefab, pos, Quaternion.LookRotation(dir));
        }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.4f;
            go.GetComponent<Renderer>().material.color = WeaponTypeInfo.GetColor(w.weaponType);
        }

        var p = go.GetComponent<Projectile>();
        if (p == null) p = go.AddComponent<Projectile>();
        p.Initialize(w, dir, transform, enemyLayers);
    }

    Vector3 GetBaseDirection(Slot s, WeaponData w)
    {
        switch (w.aimMode)
        {
            case AimMode.PlayerForward:
                return Flat(transform.forward);

            case AimMode.NearestEnemy:
            {
                int n = Physics.OverlapSphereNonAlloc(s.anchor.position, w.targetRange, buffer, enemyLayers);
                float best = float.MaxValue;
                Vector3 bestDir = Flat(s.anchor.forward);
                for (int i = 0; i < n; i++)
                {
                    Vector3 to = buffer[i].transform.position - s.anchor.position;
                    to.y = 0f;
                    float d = to.sqrMagnitude;
                    if (d > 0.0001f && d < best) { best = d; bestDir = to.normalized; }
                }
                return bestDir;
            }

            default:
                return Flat(s.anchor.forward);
        }
    }

    static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
    }

    void OnDrawGizmosSelected()
    {
        int count = Application.isPlaying && slots != null ? slots.Length : DesiredSlotCount();
        for (int i = 0; i < count; i++)
        {
            Quaternion rot = Quaternion.Euler(0f, 360f / count * i, 0f);
            Vector3 local = rot * Vector3.forward * EffectiveRadius(count) + Vector3.up * ringHeight;
            Gizmos.color = i == 0 ? Color.green : Color.cyan;
            Gizmos.DrawWireSphere(transform.TransformPoint(local), 0.2f);
        }
    }
}