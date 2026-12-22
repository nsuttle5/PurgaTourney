using UnityEngine;

public class TargetDummy : MonoBehaviour, IDamageable
{
    public float health = 100f;

    public void TakeDamage(float amount, Vector3 hitDirection, float knockback)
    {
        health -= amount;
        hitDirection.y = 0f;
        transform.position += hitDirection.normalized * knockback * 0.1f;
        Debug.Log($"{name} took {amount} damage ({health} left)");
        if (health <= 0f) Destroy(gameObject);
    }
}
