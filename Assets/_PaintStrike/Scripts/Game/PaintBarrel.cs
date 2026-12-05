using UnityEngine;

/// <summary>
/// Paint barrel that explodes when shot: damages everything nearby
/// (bots AND the player) and sprays paint around.
/// </summary>
[RequireComponent(typeof(Health))]
public class PaintBarrel : MonoBehaviour
{
    public float radius = 5f;
    public float damage = 70f;
    public GameObject explosionPrefab;
    public SplatDecal splatPrefab;
    public Color paintColor = new Color(1f, 0.85f, 0.1f);

    void Start() { GetComponent<Health>().OnDied += Explode; }

    void Explode()
    {
        Vector3 c = transform.position + Vector3.up * 0.5f;

        // damage every Health inside the radius (more damage when closer)
        foreach (Collider col in Physics.OverlapSphere(c, radius))
        {
            Health h = col.GetComponentInParent<Health>();
            if (h == null || h.gameObject == gameObject) continue;
            float d = Vector3.Distance(c, col.transform.position);
            h.TakeDamage(damage * Mathf.Clamp01(1f - d / radius + 0.3f));
        }

        // paint splats on the ground around the barrel
        if (splatPrefab != null)
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = transform.position + new Vector3(Random.Range(-radius, radius) * 0.7f, 2f, Random.Range(-radius, radius) * 0.7f);
                if (Physics.Raycast(p, Vector3.down, out RaycastHit hit, 5f) && hit.rigidbody == null)
                    SplatDecal.Spawn(splatPrefab, hit.point, hit.normal, paintColor, null);
            }

        if (explosionPrefab != null)
        {
            GameObject fx = Instantiate(explosionPrefab, c, Quaternion.identity);
            var ps = fx.GetComponent<ParticleSystem>();
            if (ps != null) { var main = ps.main; main.startColor = paintColor; }
            Destroy(fx, 3f);
        }
        if (AudioManager.Instance != null) AudioManager.PlayAt(AudioManager.Instance.explode, c, 1f);
        CameraRig.ShakeAt(c, 0.8f);
        if (GameManager.Instance != null) GameManager.Instance.AddScore(20);
        Destroy(gameObject);
    }
}
