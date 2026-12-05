using UnityEngine;

/// <summary>
/// Health or Ammo pickup. Player walks into the trigger collider to collect it.
/// The floating/spinning is done by an Animator (PickupFloat animation).
/// </summary>
[RequireComponent(typeof(Collider))]
public class Pickup : MonoBehaviour
{
    public enum Kind { Health, Ammo, PowerUp }
    public Kind kind = Kind.Health;
    public float healthAmount = 25f;
    public float powerDuration = 30f;
    public int ammoAmount = 60;
    public float lifeTime = 40f;          // 0 = never disappears
    public float respawnTime = 0f;        // > 0: map pickups come back after this many seconds

    void Start() { if (lifeTime > 0f) Destroy(gameObject, lifeTime); }

    void OnTriggerEnter(Collider other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        if (kind == Kind.Health)
        {
            if (player.Health.Current >= player.Health.maxHealth) return;   // already full
            player.AddHealth(healthAmount);
        }
        else if (kind == Kind.Ammo) player.AddAmmo();
        else player.ActivatePower(PlayerController.Power.MegaDamage);

        if (AudioManager.Instance != null) AudioManager.Play(AudioManager.Instance.pickup);
        if (HUD.Instance != null) HUD.Instance.ShowToast(kind == Kind.Health ? "+" + healthAmount + " HEALTH" : (kind == Kind.Ammo ? "+ AMMO (ALL WEAPONS)" : "PAINT RAGE!  DOUBLE DAMAGE " + powerDuration + "s"));
        if (GameManager.Instance != null) GameManager.Instance.AddScore(25);
        if (respawnTime > 0f) StartCoroutine(Respawn());
        else Destroy(gameObject);
    }

    // hide the box, wait, then show it again (fixed health/ammo spots on the map)
    System.Collections.IEnumerator Respawn()
    {
        GetComponent<Collider>().enabled = false;
        foreach (Transform child in transform) child.gameObject.SetActive(false);
        yield return new WaitForSeconds(respawnTime);
        foreach (Transform child in transform) child.gameObject.SetActive(true);
        GetComponent<Collider>().enabled = true;
    }
}
