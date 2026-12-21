using UnityEngine;

/// <summary>Implement on anything that can be hurt by a projectile (enemies, breakables, dummies).</summary>
public interface IDamageable
{
    void TakeDamage(float amount, Vector3 hitDirection, float knockback);
}
