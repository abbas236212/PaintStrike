using UnityEngine;

/// <summary>
/// Keeps the third-person gun in the character's right hand
/// and points it at the current aim point every frame.
/// </summary>
public class HandAttach : MonoBehaviour
{
    public Transform hand;                       // right hand bone (found automatically)
    public Vector3 handOffset = new Vector3(0f, 0.02f, 0.05f);
    public Vector3 AimPoint { get; set; }        // set by PlayerController / BotAI
    public bool hasAim;
    public Transform owner;                      // character root (empty = parent)

    void LateUpdate()
    {
        Transform o = owner != null ? owner : transform.parent;
        if (hand != null)
            transform.position = hand.position + o.rotation * handOffset;

        Vector3 dir = hasAim ? AimPoint - transform.position : o.forward;
        if (dir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(dir);
    }

    /// Search the model for a bone whose name contains "RightHand".
    public static Transform FindRightHand(Transform root)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            string n = t.name.ToLower();
            if (n.Contains("righthand") && !n.Contains("index") && !n.Contains("thumb") && !n.Contains("middle")
                && !n.Contains("ring") && !n.Contains("pinky")) return t;
        }
        return null;
    }
}
