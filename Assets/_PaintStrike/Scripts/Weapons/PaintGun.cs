using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Paintball gun used by the player AND the bots.
/// The player has 3 weapons (Marker, Shotgun, Sniper) and switches with the mouse wheel or 1/2/3.
/// Bots use only the first weapon slot.
/// </summary>
public class PaintGun : MonoBehaviour
{
    [Serializable]
    public class Weapon
    {
        public string name = "MARKER";
        public float damage = 34f;
        public float fireRate = 7f;        // shots per second
        public float spread = 0.6f;        // degrees
        public float muzzleSpeed = 48f;
        public int pellets = 1;            // shotgun fires many balls at once
        public bool automatic = true;      // hold to fire
        public int magSize = 30;
        public int reserveAmmo = 120;
        public float reloadTime = 1.4f;
        public float zoomFov = 40f;        // field of view when aiming (right click)
        public float recoil = 0.6f;        // camera kick (degrees)
        public GameObject model;           // third-person model
        public Transform muzzle;           // third-person muzzle
        [HideInInspector] public int ammoInMag = -1;
    }

    [Header("Setup")]
    public Paintball paintballPrefab;
    public Transform muzzle;               // current muzzle (changes with view / weapon)
    public Team team = Team.Player;
    public Color paintColor = new Color(0.1f, 0.6f, 1f);
    public GameObject muzzleFxPrefab;
    public bool infiniteAmmo = false;      // bots never run out

    [Header("Power-up (Paint Rage)")]
    public float damageMultiplier = 1f;
    public float fireRateMultiplier = 1f;
    public float rangeMultiplier = 1f;     // Long Range power: faster balls fly further
    public Color powerColor = new Color(1f, 0.8f, 0.1f);

    [Header("Weapons (slot 0 is the default)")]
    public Weapon[] weapons = { new Weapon() };

    public int CurrentIndex { get; private set; }
    public Weapon Current => weapons[CurrentIndex];
    public int AmmoInMag => Current.ammoInMag;
    public int ReserveAmmo => Current.reserveAmmo;
    public bool IsReloading { get; private set; }
    public event Action OnAmmoChanged;
    public event Action<int> OnWeaponChanged;

    float nextFireTime;
    Collider[] ownerColliders;

    void Awake()
    {
        foreach (var w in weapons) w.ammoInMag = w.magSize;
        ownerColliders = GetComponentsInParent<Collider>();
        SelectWeapon(0, false);
    }

    public void SetOwnerColliders(Collider[] cols) { ownerColliders = cols; }

    /// Change weapon. Shows the right model and cancels a reload.
    public void SelectWeapon(int index, bool playSound = true)
    {
        if (weapons.Length == 0) return;
        index = (index % weapons.Length + weapons.Length) % weapons.Length;
        StopAllCoroutines();
        IsReloading = false;
        CurrentIndex = index;
        for (int i = 0; i < weapons.Length; i++)
            if (weapons[i].model != null) weapons[i].model.SetActive(i == index);
        if (weapons[index].muzzle != null) muzzle = weapons[index].muzzle;
        nextFireTime = Time.time + 0.25f;
        if (playSound && AudioManager.Instance != null) AudioManager.Play(AudioManager.Instance.switchWeapon, 0.7f);
        OnWeaponChanged?.Invoke(index);
        OnAmmoChanged?.Invoke();
    }

    public void NextWeapon(int direction) => SelectWeapon(CurrentIndex + direction);

    /// Try to shoot towards a world point. Returns true if it fired.
    public bool TryFire(Vector3 targetPoint)
    {
        var w = Current;
        if (IsReloading || Time.time < nextFireTime || muzzle == null) return false;
        if (w.ammoInMag <= 0) { StartReload(); return false; }

        nextFireTime = Time.time + 1f / (w.fireRate * fireRateMultiplier);
        w.ammoInMag--;

        Vector3 baseDir = (targetPoint - muzzle.position).normalized;
        for (int p = 0; p < w.pellets; p++)
        {
            // random spread so it feels like real paintball (shotgun = wide spread)
            Vector3 dir = Quaternion.Euler(UnityEngine.Random.Range(-w.spread, w.spread), UnityEngine.Random.Range(-w.spread, w.spread), 0) * baseDir;
            Paintball ball = Instantiate(paintballPrefab, muzzle.position, Quaternion.LookRotation(dir));
            Collider ballCol = ball.GetComponent<Collider>();
            if (ballCol != null && ownerColliders != null)
                foreach (var c in ownerColliders) if (c != null) Physics.IgnoreCollision(ballCol, c);
            bool powered = damageMultiplier > 1f;
            powered = powered || rangeMultiplier > 1f;
            ball.Launch(dir * w.muzzleSpeed * rangeMultiplier + Vector3.up * 0.6f, team, w.damage * damageMultiplier, powered ? powerColor : paintColor);
        }

        if (team == Team.Player) StartCoroutine(MuzzleFlash());
        if (muzzleFxPrefab != null)
        {
            GameObject fx = Instantiate(muzzleFxPrefab, muzzle.position, muzzle.rotation);
            var ps = fx.GetComponent<ParticleSystem>();
            if (ps != null) { var main = ps.main; main.startColor = paintColor; }
            Destroy(fx, 0.6f);
        }
        if (AudioManager.Instance != null)
        {
            if (team == Team.Player) AudioManager.Play(AudioManager.Instance.shoot, w.pellets > 1 ? 0.8f : 0.5f);
            else AudioManager.PlayAt(AudioManager.Instance.shoot, muzzle.position, 0.7f);
        }

        OnAmmoChanged?.Invoke();
        if (w.ammoInMag <= 0) StartReload();
        return true;
    }

    public void StartReload()
    {
        var w = Current;
        if (IsReloading || w.ammoInMag == w.magSize) return;
        if (!infiniteAmmo && w.reserveAmmo <= 0) return;
        StartCoroutine(ReloadRoutine(w));
    }

    IEnumerator ReloadRoutine(Weapon w)
    {
        IsReloading = true;
        if (team == Team.Player && AudioManager.Instance != null) AudioManager.Play(AudioManager.Instance.reload, 0.8f);
        OnAmmoChanged?.Invoke();
        yield return new WaitForSeconds(w.reloadTime);

        int needed = w.magSize - w.ammoInMag;
        if (infiniteAmmo) w.ammoInMag = w.magSize;
        else
        {
            int taken = Mathf.Min(needed, w.reserveAmmo);
            w.ammoInMag += taken;
            w.reserveAmmo -= taken;
        }
        IsReloading = false;
        OnAmmoChanged?.Invoke();
    }

    /// Ammo box: every weapon gets two extra magazines.
    public void AddAmmo()
    {
        foreach (var w in weapons) w.reserveAmmo += w.magSize * 2;
        OnAmmoChanged?.Invoke();
    }

    // short light flash at the muzzle (makes shooting feel real)
    Light flashLight;
    IEnumerator MuzzleFlash()
    {
        if (flashLight == null)
        {
            flashLight = new GameObject("Muzzle_Flash").AddComponent<Light>();
            flashLight.type = LightType.Point; flashLight.range = 5f; flashLight.intensity = 3f;
        }
        flashLight.color = Color.Lerp(paintColor, Color.white, 0.5f);
        flashLight.transform.position = muzzle.position;
        flashLight.enabled = true;
        yield return new WaitForSeconds(0.04f);
        flashLight.enabled = false;
    }

    void OnDisable() { IsReloading = false; }
}
