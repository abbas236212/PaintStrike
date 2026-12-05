using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Paintball marker used by the player AND the bots.
/// Handles fire rate, magazine, reload and spawning Paintball prefabs.
/// </summary>
public class PaintGun : MonoBehaviour
{
    [Header("Setup")]
    public Paintball paintballPrefab;
    public Transform muzzle;               // where balls come out
    public Team team = Team.Player;
    public Color paintColor = new Color(0.1f, 0.6f, 1f);
    public GameObject muzzleFxPrefab;      // small puff when firing

    [Header("Stats")]
    public float damage = 34f;
    public float muzzleSpeed = 48f;
    public float fireRate = 7f;            // shots per second
    public float spread = 0.6f;            // degrees of random spread
    public int magSize = 30;
    public int reserveAmmo = 120;
    public bool infiniteAmmo = false;      // bots never run out
    public float reloadTime = 1.4f;

    public int AmmoInMag { get; private set; }
    public bool IsReloading { get; private set; }
    public event Action OnAmmoChanged;

    float nextFireTime;
    Collider[] ownerColliders;

    void Awake()
    {
        AmmoInMag = magSize;
        // our own colliders must never block our own paintballs
        ownerColliders = GetComponentsInParent<Collider>();
        if (ownerColliders.Length == 0 && transform.root != null)
            ownerColliders = transform.root.GetComponentsInChildren<Collider>();
    }

    public void SetOwnerColliders(Collider[] cols) { ownerColliders = cols; }

    /// Try to shoot towards a world point. Returns true if a ball was fired.
    public bool TryFire(Vector3 targetPoint)
    {
        if (IsReloading || Time.time < nextFireTime || muzzle == null) return false;
        if (AmmoInMag <= 0) { StartReload(); return false; }

        nextFireTime = Time.time + 1f / fireRate;
        AmmoInMag--;

        Vector3 dir = (targetPoint - muzzle.position).normalized;
        // random spread so it feels like real paintball
        dir = Quaternion.Euler(UnityEngine.Random.Range(-spread, spread), UnityEngine.Random.Range(-spread, spread), 0) * dir;

        Paintball ball = Instantiate(paintballPrefab, muzzle.position, Quaternion.LookRotation(dir));
        Collider ballCol = ball.GetComponent<Collider>();
        if (ballCol != null && ownerColliders != null)
            foreach (var c in ownerColliders) if (c != null) Physics.IgnoreCollision(ballCol, c);

        // slight upward boost because gravity pulls the ball down
        ball.Launch(dir * muzzleSpeed + Vector3.up * 0.6f, team, damage, paintColor);

        if (muzzleFxPrefab != null)
        {
            GameObject fx = Instantiate(muzzleFxPrefab, muzzle.position, muzzle.rotation);
            var ps = fx.GetComponent<ParticleSystem>();
            if (ps != null) { var main = ps.main; main.startColor = paintColor; }
            Destroy(fx, 0.6f);
        }

        if (AudioManager.Instance != null)
        {
            if (team == Team.Player) AudioManager.Play(AudioManager.Instance.shoot, 0.5f);
            else AudioManager.PlayAt(AudioManager.Instance.shoot, muzzle.position, 0.7f);
        }

        OnAmmoChanged?.Invoke();
        if (AmmoInMag <= 0) StartReload();
        return true;
    }

    public void StartReload()
    {
        if (IsReloading || AmmoInMag == magSize) return;
        if (!infiniteAmmo && reserveAmmo <= 0) return;
        StartCoroutine(ReloadRoutine());
    }

    IEnumerator ReloadRoutine()
    {
        IsReloading = true;
        if (team == Team.Player && AudioManager.Instance != null) AudioManager.Play(AudioManager.Instance.reload, 0.8f);
        OnAmmoChanged?.Invoke();
        yield return new WaitForSeconds(reloadTime);

        int needed = magSize - AmmoInMag;
        if (infiniteAmmo) AmmoInMag = magSize;
        else
        {
            int taken = Mathf.Min(needed, reserveAmmo);
            AmmoInMag += taken;
            reserveAmmo -= taken;
        }
        IsReloading = false;
        OnAmmoChanged?.Invoke();
    }

    public void AddAmmo(int amount)
    {
        reserveAmmo += amount;
        OnAmmoChanged?.Invoke();
    }

    void OnDisable() { IsReloading = false; }
}
