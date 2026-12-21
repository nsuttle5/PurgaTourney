using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Fires an attack on a repeating interval and plays the attack animation each time.
/// Attach to the same object as PlayerController.
/// </summary>
public class PlayerAutoAttack : MonoBehaviour
{
    [Header("Timing")]
    public bool autoAttack = true;
    [Tooltip("Seconds between attacks. Change live in the Inspector.")]
    [Min(0.05f)] public float attackInterval = 1.0f;

    [Header("Animation")]
    public Animator animator;                         // Auto-found in children if empty
    public string attackTrigger = "Attack";           // Trigger parameter in the Animator
    [Tooltip("Speed up / slow down the attack clip so it always fits inside the interval.")]
    public bool fitAnimationToInterval = true;
    public string attackSpeedParam = "AttackSpeed";   // Float parameter used as the Speed Multiplier on the Attack state
    public string attackClipName = "Attack";          // Name of the attack clip (to read its length)

    [Header("Gameplay Hook")]
    [Tooltip("Invoked every time an attack fires. Hook up damage, projectiles, sounds, etc.")]
    public UnityEvent onAttack;

    float timer;
    float clipLength;

    void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        timer = attackInterval; // first attack fires immediately

        if (animator != null && animator.runtimeAnimatorController != null)
        {
            foreach (var clip in animator.runtimeAnimatorController.animationClips)
                if (clip.name == attackClipName) { clipLength = clip.length; break; }
        }
    }

    void Update()
    {
        if (!autoAttack) return;

        timer += Time.deltaTime;
        if (timer >= attackInterval)
        {
            timer -= attackInterval;      // keeps the rhythm steady even if frames hitch
            Attack();
        }
    }

    void Attack()
    {
        if (animator != null)
        {
            if (fitAnimationToInterval && clipLength > 0f && !string.IsNullOrEmpty(attackSpeedParam))
            {
                // Only speed the clip up (never slow it below normal) so slow intervals don't look sluggish
                float speed = Mathf.Max(1f, clipLength / attackInterval);
                animator.SetFloat(attackSpeedParam, speed);
            }
            animator.SetTrigger(attackTrigger);
        }

        onAttack?.Invoke();
    }
}
