using UnityEngine;

/// <summary>
/// Drives the Animator from the real movement so walking looks natural:
///  - "Speed" parameter (negative = walking backwards) feeds a 1D Blend Tree
///    (-5.5 run back, -1.8 walk back, 0 idle, 1.8 walk, 5.5 run),
///  - when moving sideways the legs/body turn towards the movement (up to 70°)
///    while ArmIK keeps the chest and gun pointing at the target,
///  - plays footstep sounds in time with the steps.
/// Shared by the player, bots and boss.
/// </summary>
public class CharacterAnimator : MonoBehaviour
{
    static readonly int SpeedHash = Animator.StringToHash("Speed");

    public Transform body;               // the 3D model (child of this object)
    public float bodyYawOffset = 180f;   // model's own facing correction
    public bool footsteps = false;       // only the player plays footsteps (performance)

    Animator animator;
    ArmIK arms;
    float yaw;                           // current leg/body turn
    float stepTimer;

    void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        arms = GetComponent<ArmIK>();
    }

    /// worldVelocity = how the character is moving this frame (m/s)
    public void SetMove(Vector3 worldVelocity)
    {
        Vector3 local = transform.InverseTransformDirection(worldVelocity);
        local.y = 0f;
        float speed = local.magnitude;

        float signedSpeed = speed;
        float targetYaw = 0f;
        if (speed > 0.2f)
        {
            bool backwards = local.z < -0.1f;
            if (backwards) { signedSpeed = -speed; targetYaw = Mathf.Atan2(-local.x, -local.z) * Mathf.Rad2Deg; }
            else targetYaw = Mathf.Atan2(local.x, Mathf.Max(local.z, 0f)) * Mathf.Rad2Deg;
            targetYaw = Mathf.Clamp(targetYaw, -70f, 70f);
        }
        yaw = Mathf.LerpAngle(yaw, targetYaw, 10f * Time.deltaTime);

        if (body != null) body.localRotation = Quaternion.Euler(0f, bodyYawOffset + yaw, 0f);
        if (arms != null) arms.spineTwist = -yaw * 0.85f;   // chest keeps facing the target

        if (animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
            animator.SetFloat(SpeedHash, signedSpeed, 0.1f, Time.deltaTime);

        // footsteps: faster steps when running
        if (footsteps && speed > 0.5f)
        {
            stepTimer -= Time.deltaTime * Mathf.Lerp(1.6f, 3.2f, Mathf.InverseLerp(2f, 6f, speed));
            if (stepTimer <= 0f)
            {
                stepTimer = 1f;
                if (AudioManager.Instance != null) AudioManager.Play(AudioManager.Instance.footstep, 0.35f);
            }
        }
    }

    /// Old helper (forward only) kept for the menu showcase.
    public void SetSpeed(float speed) => SetMove(transform.forward * speed);

    /// Freeze the animation (used when a character is eliminated).
    public void StopAll()
    {
        if (animator != null) animator.enabled = false;
        if (arms != null) arms.enabled = false;
    }
}
