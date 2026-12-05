using UnityEngine;

/// <summary>
/// Health or Ammo pickup. Player walks into the trigger collider to collect it.
/// The floating/spinning is done by an Animator (PickupFloat animation).
/// </summary>
[RequireComponent(typeof(Collider))]
public class Pickup : MonoBehaviour
{
    public enum Kind { Health, Ammo }
    public Kind kind = Kind.Health;
    public float healthAmount = 35f;
    public int ammoAmount = 60;
    public float lifeTime = 40f;

    void Start() { Destroy(gameObject, lifeTime); }

    void OnTriggerEnter(Collider other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        if (kind == Kind.Health)
        {
            if (player.Health.Current >= player.Health.maxHealth) return;   // already full
            player.AddHealth(healthAmount);
        }
        else player.AddAmmo(ammoAmount);

        if (AudioManager.Instance != null) AudioManager.Play(AudioManager.Instance.pickup);
        if (HUD.Instance != null) HUD.Instance.ShowToast(kind == Kind.Health ? "+" + healthAmount + " HEALTH" : "+" + ammoAmount + " AMMO");
        if (GameManager.Instance != null) GameManager.Instance.AddScore(25);
        Destroy(gameObject);
    }
}
