using UnityEngine;

public enum AimMode { Outward, PlayerForward, NearestEnemy }
public enum MovementType { Straight, Homing, Sine, Boomerang, Orbit, Stationary }

/// <summary>
/// Everything that defines one weapon. Create via Assets > Create > Rumble > Weapon Data.
/// Values are read live, so you can tweak them in the Inspector during Play mode.
/// </summary>
[CreateAssetMenu(menuName = "Rumble/Weapon Data", fileName = "NewWeapon")]
public class WeaponData : ScriptableObject
{
    public string displayName = "New Weapon";
    public Sprite icon;
    [Tooltip("What kind of weapon this is. Use the menu (three dots) at the top-right of this asset's Inspector > 'Apply Type Preset' to fill in typical settings for the chosen type.")]
    public WeaponType weaponType = WeaponType.Projectile;
    public WeaponElement element = WeaponElement.Physical;
    [Tooltip("Model shown in the weapon's ring slot. Leave empty for a placeholder cube.")]
    public GameObject weaponModelPrefab;

    [Min(0.05f)] public float fireInterval = 1f;

    public AimMode aimMode = AimMode.Outward;
    [Tooltip("Only used by NearestEnemy.")]
    public float targetRange = 12f;

    [Min(1)] public int projectilesPerVolley = 1;
    [Tooltip("Total spread in degrees. 0 = all parallel, 40 = fan, 360 = full ring.")]
    [Range(0f, 360f)] public float arcAngle = 0f;
    [Tooltip("Sideways gap between projectiles (useful with arc 0 for parallel lines).")]
    public float lateralSpacing = 0.5f;
    [Tooltip("Rotates the whole pattern by this many degrees.")]
    public float volleyAngleOffset = 0f;
    [Tooltip("Extra rotation added every volley. Creates spirals / sweeping patterns.")]
    public float rotationPerVolley = 0f;
    [Tooltip("Random +/- degrees applied to each projectile.")]
    public float angleJitter = 0f;
    [Tooltip("Repeats the volley this many times in quick succession.")]
    [Min(1)] public int burstCount = 1;
    public float burstDelay = 0.1f;
    public float spawnForwardOffset = 0.5f;

    [Tooltip("Any 3D prefab / particle effect. Leave empty for a placeholder sphere.")]
    public GameObject projectilePrefab;
    public GameObject muzzleEffectPrefab;
    public GameObject hitEffectPrefab;
    public bool tintProjectile = false;
    public Gradient colorOverLifetime = new Gradient();

    public float damage = 10f;
    public float knockback = 3f;
    public float speed = 10f;
    [Tooltip("Multiplier on speed across the projectile's life (x: 0-1 life, y: multiplier).")]
    public AnimationCurve speedOverLifetime = AnimationCurve.Linear(0f, 1f, 1f, 1f);
    public float size = 1f;
    [Tooltip("Multiplier on size across the projectile's life.")]
    public AnimationCurve sizeOverLifetime = AnimationCurve.Linear(0f, 1f, 1f, 1f);
    [Min(0.05f)] public float lifetime = 2f;
    [Tooltip("Degrees per second.")]
    public float spinSpeed = 0f;
    public Vector3 spinAxis = Vector3.forward;

    [Tooltip("Extra enemies passed through before disappearing. -1 = infinite.")]
    public int pierce = 0;
    [Tooltip("0 = hits each enemy once. >0 = can hit the same enemy again after this many seconds (zones, orbiters).")]
    public float rehitInterval = 0f;

    public MovementType movement = MovementType.Straight;
    [Tooltip("Homing: degrees per second it can turn.")]
    public float homingTurnRate = 180f;
    public float homingRange = 8f;
    [Tooltip("Sine: sideways wobble size and speed (cycles per second).")]
    public float sineAmplitude = 1f;
    public float sineFrequency = 2f;
    [Tooltip("Boomerang: fraction of lifetime (0-1) when it turns back toward the player.")]
    [Range(0.1f, 0.9f)] public float boomerangTurnPoint = 0.5f;
    [Tooltip("Orbit: distance from the player and rotation speed in degrees per second.")]
    public float orbitRadius = 2.5f;
    public float orbitAngularSpeed = 180f;

    /// <summary>
    /// Fills in movement, pattern, timing, size and hit behaviour typical for this weapon's type.
    /// Does NOT touch damage, prefabs, effects, icon or element.
    /// </summary>
    [ContextMenu("Apply Type Preset (overwrites pattern, movement, timing)")]
    public void ApplyTypePreset()
    {
#if UNITY_EDITOR
        UnityEditor.Undo.RecordObject(this, "Apply Weapon Type Preset");
#endif
        // Shared baseline
        projectilesPerVolley = 1; arcAngle = 0f; lateralSpacing = 0.5f;
        volleyAngleOffset = 0f; rotationPerVolley = 0f; angleJitter = 0f;
        burstCount = 1; burstDelay = 0.1f; spawnForwardOffset = 0.5f;
        aimMode = AimMode.Outward; targetRange = 12f;
        spinSpeed = 0f; spinAxis = Vector3.forward;
        pierce = 0; rehitInterval = 0f; knockback = 3f; size = 1f;
        speedOverLifetime = AnimationCurve.Linear(0f, 1f, 1f, 1f);
        sizeOverLifetime = AnimationCurve.Linear(0f, 1f, 1f, 1f);
        var popIn = new AnimationCurve(new Keyframe(0f, 0.2f), new Keyframe(0.1f, 1f), new Keyframe(1f, 1f));

        switch (weaponType)
        {
            case WeaponType.Projectile:
                movement = MovementType.Straight;
                fireInterval = 1f; speed = 12f; lifetime = 2f;
                break;

            case WeaponType.Melee:
                // A short-lived wide hitbox in front of the slot that sweeps around and hits everything it touches
                movement = MovementType.Stationary;
                fireInterval = 0.8f; speed = 0f; lifetime = 0.25f; size = 2.5f;
                spawnForwardOffset = 1.2f; pierce = -1; knockback = 6f;
                aimMode = AimMode.NearestEnemy; targetRange = 4f;
                spinAxis = Vector3.up; spinSpeed = 720f;
                break;

            case WeaponType.Magic:
                movement = MovementType.Homing;
                fireInterval = 1.4f; speed = 8f; lifetime = 3f;
                homingTurnRate = 240f; homingRange = 10f; pierce = 1; knockback = 2f;
                aimMode = AimMode.NearestEnemy; targetRange = 12f;
                sizeOverLifetime = AnimationCurve.Linear(0f, 0.6f, 1f, 1.2f);
                break;

            case WeaponType.Deployable:
                // Dropped ahead of the player, sits there and keeps damaging whatever touches it
                movement = MovementType.Stationary;
                fireInterval = 5f; speed = 0f; lifetime = 8f; size = 2f;
                spawnForwardOffset = 3f; pierce = -1; rehitInterval = 0.5f; knockback = 1f;
                aimMode = AimMode.NearestEnemy; targetRange = 10f;
                sizeOverLifetime = popIn;
                break;

            case WeaponType.Orbital:
                // Fire interval is close to lifetime so the blades are always out
                movement = MovementType.Orbit;
                fireInterval = 6f; lifetime = 6f; size = 0.8f;
                projectilesPerVolley = 3; arcAngle = 360f;
                orbitRadius = 2.5f; orbitAngularSpeed = 180f;
                pierce = -1; rehitInterval = 0.4f; knockback = 2f;
                break;

            case WeaponType.Aura:
                // Orbit with radius 0 = stays glued to the player
                movement = MovementType.Orbit;
                fireInterval = 8f; lifetime = 8f; size = 4f;
                orbitRadius = 0f; orbitAngularSpeed = 0f;
                pierce = -1; rehitInterval = 0.5f; knockback = 0.5f;
                sizeOverLifetime = popIn;
                break;
        }

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }
}