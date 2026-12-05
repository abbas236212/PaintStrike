using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Camera that can be Third Person (over the shoulder) or First Person.
/// Press V (handled in PlayerController) to switch.
/// Also finds the aim point in the middle of the screen (crosshair).
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraRig : MonoBehaviour
{
    public Transform target;                      // the player
    public bool firstPerson = false;

    [Header("Third person")]
    public Vector3 tpOffset = new Vector3(0.7f, 1.7f, -3.9f);  // right, up, back
    public LayerMask collisionMask = ~0;          // walls that push the camera closer

    [Header("First person")]
    public float fpHeight = 1.62f;
    public GameObject fpGunVisual;                // gun model shown in first person
    public Transform fpMuzzle;

    [Header("Look")]
    public float minPitch = -55f, maxPitch = 70f;
    public LayerMask aimMask = ~0;

    public float Yaw { get; set; }
    public float Pitch { get; set; }

    Camera cam;
    PlayerController player;
    Renderer[] bodyRenderers;

    void Awake()
    {
        cam = GetComponent<Camera>();
        if (fpGunVisual != null) fpGunVisual.SetActive(false);
    }

    /// Called by GameManager after the player is spawned.
    public void Attach(PlayerController p)
    {
        player = p;
        target = p.transform;
        Yaw = p.transform.eulerAngles.y;
        bodyRenderers = p.bodyRoot != null ? p.bodyRoot.GetComponentsInChildren<Renderer>() : new Renderer[0];
        SetFirstPerson(firstPerson);
    }

    public void AddLook(Vector2 delta)
    {
        float s = 0.08f * GameSession.Sensitivity;
        Yaw += delta.x * s;
        Pitch = Mathf.Clamp(Pitch - delta.y * s, minPitch, maxPitch);
    }

    void LateUpdate()
    {
        if (target == null) return;
        Quaternion rot = Quaternion.Euler(Pitch, Yaw, 0f);

        if (firstPerson)
        {
            transform.position = target.position + Vector3.up * fpHeight + target.forward * 0.12f;
        }
        else
        {
            Vector3 pivot = target.position + Vector3.up * tpOffset.y;
            Vector3 desired = pivot + rot * new Vector3(tpOffset.x, 0f, tpOffset.z);
            // camera collision: move closer if a wall is between player and camera
            Vector3 dir = desired - pivot;
            if (Physics.SphereCast(pivot, 0.25f, dir.normalized, out RaycastHit hit, dir.magnitude, collisionMask, QueryTriggerInteraction.Ignore))
                desired = pivot + dir.normalized * Mathf.Max(0.3f, hit.distance - 0.1f);
            transform.position = desired;
        }
        transform.rotation = rot;
    }

    public void ToggleView() => SetFirstPerson(!firstPerson);

    public void SetFirstPerson(bool fp)
    {
        firstPerson = fp;
        // In first person hide our body (but keep its shadow)
        if (bodyRenderers != null)
            foreach (var r in bodyRenderers)
                if (r != null) r.shadowCastingMode = fp ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;

        if (fpGunVisual != null) fpGunVisual.SetActive(fp);
        if (player != null) player.OnViewChanged(fp, fpMuzzle);
        cam.fieldOfView = fp ? 72f : 60f;
    }

    /// The world point under the crosshair.
    public Vector3 GetAimPoint()
    {
        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (Physics.Raycast(ray, out RaycastHit hit, 300f, aimMask, QueryTriggerInteraction.Ignore))
        {
            // ignore things behind the player in third person
            if (Vector3.Dot(hit.point - target.position, transform.forward) > 0.5f) return hit.point;
        }
        return ray.GetPoint(300f);
    }
}
