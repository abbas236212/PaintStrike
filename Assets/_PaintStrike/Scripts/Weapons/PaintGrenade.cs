using UnityEngine;

/// <summary>
/// Paint grenade: thrown with a Rigidbody arc (G key for the player, bots throw them too).
/// Explodes after a short fuse: damages the other team in a radius, sprays splats, shakes the camera.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PaintGrenade : MonoBehaviour
{
    public float fuse = 1.8f;
    public float radius = 5.5f;
    public float damage = 75f;
    public GameObject explosionPrefab;
    public SplatDecal splatPrefab;

    Team team;
    Color color;
    float timer;
    bool exploded;

    public void Throw(Vector3 velocity, Team owner, Color paint, Collider[] ignore)
    {
        team = owner;
        color = paint;
        var rb = GetComponent<Rigidbody>();
        rb.linearVelocity = velocity;
        rb.angularVelocity = Random.insideUnitSphere * 10f;
        var col = GetComponent<Collider>();
        if (ignore != null) foreach (var c in ignore) if (c != null) Physics.IgnoreCollision(col, c);
        var block = new MaterialPropertyBlock(); block.SetColor("_BaseColor", paint);
        foreach (var r in GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(block);
        if (AudioManager.Instance != null) AudioManager.PlayAt(AudioManager.Instance.grenadeThrow, transform.position, 0.8f);
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (timer >= fuse && !exploded) Explode();
    }

    void Explode()
    {
        exploded = true;
        Vector3 c = transform.position;
        foreach (Collider col in Physics.OverlapSphere(c, radius))
        {
            Health h = col.GetComponentInParent<Health>();
            if (h == null || h.team == team) continue;
            float d = Vector3.Distance(c, col.transform.position);
            h.TakeDamage(damage * Mathf.Clamp01(1f - d / radius + 0.25f));
        }
        if (splatPrefab != null)
            for (int i = 0; i < 10; i++)
            {
                Vector3 p = c + new Vector3(Random.Range(-radius, radius) * 0.7f, 2f, Random.Range(-radius, radius) * 0.7f);
                if (Physics.Raycast(p, Vector3.down, out RaycastHit hit, 5f) && hit.rigidbody == null)
                    SplatDecal.Spawn(splatPrefab, hit.point, hit.normal, color, null);
            }
        if (explosionPrefab != null)
        {
            var fx = Instantiate(explosionPrefab, c, Quaternion.identity);
            var ps = fx.GetComponent<ParticleSystem>();
            if (ps != null) { var main = ps.main; main.startColor = color; }
            Destroy(fx, 3f);
        }
        if (AudioManager.Instance != null) AudioManager.PlayAt(AudioManager.Instance.explode, c, 1f);
        CameraRig.ShakeAt(c, 0.6f);
        Destroy(gameObject);
    }
}
