using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Camera that can be Third Person (over the shoulder) or First Person (press V).
/// Right mouse button = aim / zoom (the sniper zooms much more, like binoculars).
/// Also adds recoil kick and finds the aim point under the crosshair.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraRig : MonoBehaviour
{
    public Transform target;                      // the player
    public bool firstPerson = false;

    [Header("Third person")]
    public Vector3 tpOffset = new Vector3(0.7f, 1.7f, -3.9f);    // right, up, back
    public Vector3 tpAimOffset = new Vector3(0.6f, 1.65f, -1.9f); // closer when aiming
    public LayerMask collisionMask = ~0;

    [Header("First person")]
    public float fpHeight = 1.62f;
    public GameObject[] fpWeaponModels;           // one first-person model per weapon
    public Transform[] fpMuzzles;

    [Header("Look")]
    public float minPitch = -55f, maxPitch = 70f;
    public LayerMask aimMask = ~0;
    public float baseFovTP = 60f, baseFovFP = 72f;

    public float Yaw { get; set; }
    public float Pitch { get; set; }
    public bool Aiming { get; set; }
    public bool Crouched { get; set; }
    public float crouchCameraDrop = 0.55f;
    float crouchBlend;
    public float AimZoomFov { get; set; } = 40f;
    public bool IsZoomed => Aiming && cam.fieldOfView < BaseFov - 5f;
    float BaseFov => firstPerson ? baseFovFP : baseFovTP;

    Camera cam;
    PlayerController player;
    Renderer[] bodyRenderers;
    float recoil;          // extra pitch from recoil (recovers over time)
    float aimBlend;

    void Awake() { cam = GetComponent<Camera>(); }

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
        // lower sensitivity while zoomed so aiming is easier
        float zoomFactor = cam.fieldOfView / BaseFov;
        float s = 0.08f * GameSession.Sensitivity * zoomFactor;
        Yaw += delta.x * s;
        Pitch = Mathf.Clamp(Pitch - delta.y * s, minPitch, maxPitch);
    }

    public void AddRecoil(float degrees) { recoil += degrees; Yaw += Random.Range(-degrees, degrees) * 0.3f; }

    void LateUpdate()
    {
        if (target == null) return;
        recoil = Mathf.Lerp(recoil, 0f, 10f * Time.deltaTime);
        aimBlend = Mathf.MoveTowards(aimBlend, Aiming ? 1f : 0f, 6f * Time.deltaTime);
        crouchBlend = Mathf.MoveTowards(crouchBlend, Crouched ? 1f : 0f, 5f * Time.deltaTime);
        float drop = crouchCameraDrop * crouchBlend;
        Quaternion rot = Quaternion.Euler(Pitch - recoil, Yaw, 0f);

        if (firstPerson)
        {
            transform.position = target.position + Vector3.up * (fpHeight - drop) + target.forward * 0.12f;
        }
        else
        {
            Vector3 off = Vector3.Lerp(tpOffset, tpAimOffset, aimBlend);
            Vector3 pivot = target.position + Vector3.up * (off.y - drop);
            Vector3 desired = pivot + rot * new Vector3(off.x, 0f, off.z);
            // camera collision: move closer if a wall is between player and camera
            Vector3 dir = desired - pivot;
            if (Physics.SphereCast(pivot, 0.25f, dir.normalized, out RaycastHit hit, dir.magnitude, collisionMask, QueryTriggerInteraction.Ignore))
                desired = pivot + dir.normalized * Mathf.Max(0.3f, hit.distance - 0.1f);
            transform.position = desired;
        }
        transform.rotation = rot;

        // zoom (field of view)
        float targetFov = Mathf.Lerp(BaseFov, AimZoomFov, aimBlend);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, 14f * Time.deltaTime);
    }

    public void ToggleView() => SetFirstPerson(!firstPerson);

    public void SetFirstPerson(bool fp)
    {
        firstPerson = fp;
        // In first person hide our body (but keep its shadow)
        if (bodyRenderers != null)
            foreach (var r in bodyRenderers)
                if (r != null) r.shadowCastingMode = fp ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        if (player != null) player.OnViewChanged(fp);
        cam.fieldOfView = BaseFov;
    }

    /// Show the first-person model of the selected weapon.
    public void ShowFpWeapon(int index)
    {
        if (fpWeaponModels == null) return;
        for (int i = 0; i < fpWeaponModels.Length; i++)
            if (fpWeaponModels[i] != null) fpWeaponModels[i].SetActive(firstPerson && i == index);
    }

    public Transform FpMuzzle(int index) => fpMuzzles != null && index < fpMuzzles.Length ? fpMuzzles[index] : null;

    /// The world point under the crosshair.
    public Vector3 GetAimPoint()
    {
        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (Physics.Raycast(ray, out RaycastHit hit, 400f, aimMask, QueryTriggerInteraction.Ignore))
        {
            // ignore things between the camera and the player in third person
            if (Vector3.Dot(hit.point - target.position, transform.forward) > 0.5f) return hit.point;
        }
        return ray.GetPoint(400f);
    }
}
