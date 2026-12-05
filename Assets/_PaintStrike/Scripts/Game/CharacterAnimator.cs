using UnityEngine;

/// <summary>
/// Sends the movement speed to the Animator.
/// The Animator Controller has a Blend Tree on "Speed":
///   0 = Idle,  2 = Walk,  6 = Run   (blends smoothly between them)
/// Shared by the player, bots and boss.
/// </summary>
public class CharacterAnimator : MonoBehaviour
{
    static readonly int SpeedHash = Animator.StringToHash("Speed");
    Animator animator;

    void Awake()
    {
        animator = GetComponentInChildren<Animator>();
    }

    /// speed = metres per second the character is moving
    public void SetSpeed(float speed)
    {
        if (animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
            animator.SetFloat(SpeedHash, speed, 0.1f, Time.deltaTime);   // 0.1s smoothing
    }

    /// Freeze the animation (used when a character is eliminated).
    public void StopAll()
    {
        if (animator != null) animator.enabled = false;
    }
}
