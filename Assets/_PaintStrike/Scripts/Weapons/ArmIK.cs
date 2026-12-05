using UnityEngine;

/// <summary>
/// Makes the character hold the gun with BOTH hands like a real rifle.
/// Runs after the Animator every frame (LateUpdate) and:
///  1. places the gun in front of the right shoulder,
///  2. "low ready" (pointing down) when relaxed, raised to the shoulder when aiming/firing,
///  3. bends the spine so the chest follows the aim (up/down),
///  4. uses Two-Bone IK (shoulder -> elbow -> hand) to put each hand on the gun.
/// </summary>
[DefaultExecutionOrder(100)]
public class ArmIK : MonoBehaviour
{
    [Header("Bones (found automatically)")]
    public Transform spine;
    public Transform rUpper, rLower, rHand;
    public Transform lUpper, lLower, lHand;

    [Header("Gun")]
    public Transform gun;                      // gun holder (model + muzzle are children)
    public Vector3 gripLocal = new Vector3(0f, -0.07f, -0.02f);   // right hand on the grip
    public Vector3 foregripLocal = new Vector3(0f, -0.06f, 0.2f); // left hand under the barrel

    [Header("Aim")]
    public bool aiming;                        // set by PlayerController / BotAI
    public Vector3 aimPoint;
    public float raiseSpeed = 8f;
    public float spineTwist;                   // counter-rotation when the legs turn (strafe)

    float raise;                               // 0 = low ready, 1 = aiming

    void Awake()
    {
        spine = Find("Spine2") ?? Find("Spine1") ?? Find("Spine");
        rUpper = Find("RightArm"); rLower = Find("RightForeArm"); rHand = Find("RightHand");
        lUpper = Find("LeftArm"); lLower = Find("LeftForeArm"); lHand = Find("LeftHand");
    }

    Transform Find(string boneEnd)
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            if (t.name.EndsWith(boneEnd)) return t;
        return null;
    }

    void LateUpdate()
    {
        if (gun == null || rUpper == null || lUpper == null || spine == null) return;
        raise = Mathf.MoveTowards(raise, aiming ? 1f : 0f, raiseSpeed * Time.deltaTime);

        Vector3 up = Vector3.up;
        Vector3 fwd = transform.forward;
        Vector3 right = transform.right;

        // --- 1. spine: twist back towards the aim and bend up/down with it ---
        Vector3 aimDir = aimPoint - spine.position;
        if (aimDir.sqrMagnitude < 0.01f) aimDir = fwd;
        aimDir.Normalize();
        float pitch = -Mathf.Asin(Mathf.Clamp(aimDir.y, -1f, 1f)) * Mathf.Rad2Deg;   // + = looking down
        spine.rotation = Quaternion.AngleAxis(spineTwist, up) * Quaternion.AngleAxis(pitch * 0.5f * raise, right) * spine.rotation;

        // --- 2. gun direction: blend between low ready and aiming ---
        Vector3 lowDir = (Quaternion.AngleAxis(38f, right) * fwd + right * 0.15f).normalized;
        Vector3 dir = Vector3.Slerp(lowDir, aimDir, raise);

        // gun sits in front of the right shoulder (stock at the shoulder when aiming)
        Vector3 shoulder = rUpper.position;
        gun.position = shoulder + dir * Mathf.Lerp(0.24f, 0.3f, raise) - right * Mathf.Lerp(0.02f, 0.07f, raise) - up * Mathf.Lerp(0.12f, 0.04f, raise);
        gun.rotation = Quaternion.LookRotation(dir, up);

        // --- 3. hands on the gun (two-bone IK) ---
        Vector3 rTarget = gun.TransformPoint(gripLocal);
        Vector3 lTarget = gun.TransformPoint(foregripLocal);
        SolveTwoBone(rUpper, rLower, rHand, rTarget, rUpper.position + right * 0.3f - up * 0.4f - fwd * 0.1f);
        SolveTwoBone(lUpper, lLower, lHand, lTarget, lUpper.position - right * 0.35f - up * 0.4f);
        PointHand(rHand, dir);
        PointHand(lHand, dir);
    }

    /// Classic two-bone IK using the law of cosines.
    public static void SolveTwoBone(Transform a, Transform b, Transform c, Vector3 target, Vector3 pole)
    {
        float l1 = Vector3.Distance(a.position, b.position);
        float l2 = Vector3.Distance(b.position, c.position);
        Vector3 toTarget = target - a.position;
        float d = Mathf.Clamp(toTarget.magnitude, 0.05f, (l1 + l2) * 0.999f);
        Vector3 dirT = toTarget.normalized;

        // angle at the shoulder (law of cosines)
        float cosA = Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2f * l1 * d), -1f, 1f);
        float sinA = Mathf.Sqrt(1f - cosA * cosA);

        // elbow bends towards the pole point
        Vector3 toPole = pole - a.position;
        Vector3 bendDir = (toPole - Vector3.Dot(toPole, dirT) * dirT).normalized;
        Vector3 elbow = a.position + dirT * (cosA * l1) + bendDir * (sinA * l1);

        a.rotation = Quaternion.FromToRotation(b.position - a.position, elbow - a.position) * a.rotation;
        b.rotation = Quaternion.FromToRotation(c.position - b.position, target - b.position) * b.rotation;
    }

    /// Turn the hand so the fingers point along the gun.
    static void PointHand(Transform hand, Vector3 dir)
    {
        if (hand == null || hand.childCount == 0) return;
        Vector3 fingers = hand.GetChild(0).position - hand.position;
        if (fingers.sqrMagnitude < 1e-6f) return;
        hand.rotation = Quaternion.Slerp(hand.rotation, Quaternion.FromToRotation(fingers, dir) * hand.rotation, 0.7f);
    }
}
