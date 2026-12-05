using UnityEngine;

/// <summary>
/// A paintball bullet. It uses a Rigidbody, so gravity gives it a real arc.
/// When it collides with something it damages Health (if enemy team),
/// leaves a paint splat on walls/ground and destroys itself.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Paintball : MonoBehaviour
{
    public SplatDecal splatPrefab;      // paint mark left on surfaces
    public GameObject burstPrefab;      // small paint particle burst
    public float lifeTime = 4f;

    Team team;
    float damage;
    Color color;
    Rigidbody rb;
    bool hasHit;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; // fast bullets don't pass through walls
    }

    /// Called by PaintGun right after spawning.
    public void Launch(Vector3 velocity, Team owner, float dmg, Color paintColor)
    {
        team = owner;
        damage = dmg;
        color = paintColor;
        rb.linearVelocity = velocity;

        // colour the ball
        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", paintColor);
        foreach (var r in GetComponentsInChildren<MeshRenderer>()) r.SetPropertyBlock(block);
        var trail = GetComponent<TrailRenderer>();
        if (trail != null) { trail.startColor = paintColor; trail.endColor = new Color(paintColor.r, paintColor.g, paintColor.b, 0f); }

        Destroy(gameObject, lifeTime);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (hasHit) return;
        hasHit = true;

        ContactPoint contact = collision.GetContact(0);
        Health target = collision.collider.GetComponentInParent<Health>();

        // 1) Damage enemies (no friendly fire)
        if (target != null && target.team != team)
        {
            // HEADSHOT: hit above the head height = double damage
            bool headshot = target.headHeight > 0f && contact.point.y > target.transform.position.y + target.headHeight;
            target.TakeDamage(headshot ? damage * 2f : damage);
            if (team == Team.Player)
            {
                if (HUD.Instance != null) HUD.Instance.ShowHitMarker();
                if (AudioManager.Instance != null) AudioManager.Play(headshot ? AudioManager.Instance.headshot : AudioManager.Instance.hitConfirm, 0.6f);
                if (headshot && HUD.Instance != null) HUD.Instance.ShowToast("HEADSHOT!");
            }
        }

        // 2) Leave a splat on static surfaces (walls, ground, containers)
        bool isCharacter = target != null && target.team != Team.Neutral;
        if (!isCharacter && splatPrefab != null && collision.rigidbody == null)
        {
            SplatDecal.Spawn(splatPrefab, contact.point, contact.normal, color, collision.collider.transform);
        }

        // 3) Small burst + sound
        if (burstPrefab != null)
        {
            GameObject fx = Instantiate(burstPrefab, contact.point, Quaternion.LookRotation(contact.normal));
            var ps = fx.GetComponent<ParticleSystem>();
            if (ps != null) { var main = ps.main; main.startColor = color; }
            Destroy(fx, 1.5f);
        }
        if (AudioManager.Instance != null) AudioManager.PlayAt(AudioManager.Instance.splat, contact.point, 0.6f);

        Destroy(gameObject);
    }
}
