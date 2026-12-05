using UnityEngine;

/// <summary>
/// Procedural crouch (our model has no crouch animation):
/// after the Animator runs, it lowers the hips, keeps the feet where the walk animation
/// put them using Two-Bone IK on each leg (so the knees bend), and leans the spine forward.
/// Runs before ArmIK so the hands still end up on the gun.
/// </summary>
[DefaultExecutionOrder(90)]
public class CrouchPose : MonoBehaviour
{
    public float crouchDrop = 0.55f;     // how much the hips go down (metres)
    public float leanAngle = 18f;        // forward lean of the chest
    public float Amount { get; private set; }   // 0 = standing, 1 = crouched
    public bool crouching;

    Transform hips, spine, lThigh, lShin, lFoot, rThigh, rShin, rFoot;

    void Awake()
    {
        hips = Find("Hips"); spine = Find("Spine1") ?? Find("Spine");
        lThigh = Find("LeftUpLeg"); lShin = Find("LeftLeg"); lFoot = Find("LeftFoot");
        rThigh = Find("RightUpLeg"); rShin = Find("RightLeg"); rFoot = Find("RightFoot");
    }

    Transform Find(string boneEnd)
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            if (t.name.EndsWith(boneEnd)) return t;
        return null;
    }

    void LateUpdate()
    {
        Amount = Mathf.MoveTowards(Amount, crouching ? 1f : 0f, 5f * Time.deltaTime);
        if (Amount <= 0.001f || hips == null || lFoot == null || rFoot == null) return;

        // remember where the animation placed the feet
        Vector3 lTarget = lFoot.position, rTarget = rFoot.position;

        // 1) lower the hips
        hips.position -= Vector3.up * crouchDrop * Amount;

        // 2) bend the legs so the feet stay on the ground (knees point forward)
        Vector3 fwd = transform.forward;
        ArmIK.SolveTwoBone(lThigh, lShin, lFoot, lTarget, lShin.position + fwd * 1f);
        ArmIK.SolveTwoBone(rThigh, rShin, rFoot, rTarget, rShin.position + fwd * 1f);

        // 3) lean the chest forward a little
        if (spine != null) spine.rotation = Quaternion.AngleAxis(leanAngle * Amount, transform.right) * spine.rotation;
    }
}
