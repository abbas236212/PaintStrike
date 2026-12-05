using UnityEngine;

/// <summary>
/// Top-down orthographic camera that follows the player and renders into a
/// RenderTexture shown on the HUD (minimap). Only it can see the "Minimap" layer
/// icons (blue arrow = you, red dots = enemies, green flag = destination).
/// </summary>
[RequireComponent(typeof(Camera))]
public class MinimapCamera : MonoBehaviour
{
    public float height = 120f;
    public int renderEveryNFrames = 2;   // performance: update the minimap every 2nd frame
    Camera cam;

    void Awake() { cam = GetComponent<Camera>(); }

    void LateUpdate()
    {
        var p = PlayerController.Instance;
        if (p != null)
        {
            Vector3 pos = p.transform.position;
            transform.position = new Vector3(pos.x, height, pos.z);
            transform.rotation = Quaternion.Euler(90f, 0f, 0f);   // north-up map
        }
        cam.enabled = Time.frameCount % renderEveryNFrames == 0;
    }
}
