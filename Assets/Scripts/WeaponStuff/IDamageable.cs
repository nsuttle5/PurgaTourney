using UnityEngine;

public interface IDamageable
{
    void TakeDamage(float amount, Vector3 hitDirection, float knockback);
}
