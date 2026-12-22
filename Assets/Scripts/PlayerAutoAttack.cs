using UnityEngine;
using UnityEngine.Events;

public class PlayerAutoAttack : MonoBehaviour
{
    [Header("Timing")]
    public bool autoAttack = true;
    [Tooltip("Seconds between attacks. Change live in the Inspector.")]
    [Min(0.05f)] public float attackInterval = 1.0f;

    [Header("Animation")]
    public Animator animator;
    public string attackTrigger = "Attack";
    [Tooltip("Speed up / slow down the attack clip so it always fits inside the interval.")]
    public bool fitAnimationToInterval = true;
    public string attackSpeedParam = "AttackSpeed";
    public string attackClipName = "Attack";

    [Header("Gameplay Hook")]
    [Tooltip("Invoked every time an attack fires. Hook up damage, projectiles, sounds, etc.")]
    public UnityEvent onAttack;

    float timer;
    float clipLength;

    void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        timer = attackInterval;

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
            timer -= attackInterval;
            Attack();
        }
    }

    void Attack()
    {
        if (animator != null)
        {
            if (fitAnimationToInterval && clipLength > 0f && !string.IsNullOrEmpty(attackSpeedParam))
            {
                // Speed up the attack clip when needed; never slow it below normal.
                float speed = Mathf.Max(1f, clipLength / attackInterval);
                animator.SetFloat(attackSpeedParam, speed);
            }
            animator.SetTrigger(attackTrigger);
        }

        onAttack?.Invoke();
    }
}
