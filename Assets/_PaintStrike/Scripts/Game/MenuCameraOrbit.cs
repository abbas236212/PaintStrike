using UnityEngine;

/// Slowly circles the camera around a point (used behind the menus).
public class MenuCameraOrbit : MonoBehaviour
{
    public Vector3 center = Vector3.zero;
    public float radius = 38f, height = 16f, speed = 4f;
    float angle;

    void Update()
    {
        angle += speed * Time.unscaledDeltaTime;
        Quaternion r = Quaternion.Euler(0, angle, 0);
        transform.position = center + r * new Vector3(0, height, -radius);
        transform.LookAt(center + Vector3.up * 2f);
    }
}
