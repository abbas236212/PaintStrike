using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Player movement and actions using the NEW Input System.
/// Actions (PaintStrikeControls.inputactions):
///   Move, Look, Fire, Aim (right click), Reload, Jump, Sprint, SwitchView (V),
///   SwitchWeapon (mouse wheel), Weapon1/2/3, Pause.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public static PlayerController Instance;

    [Header("Input")]
    public InputActionAsset controls;

    [Header("Movement")]
    public float walkSpeed = 3.4f;
    public float sprintSpeed = 6.2f;
    public float aimWalkSpeed = 2.2f;      // slower while aiming
    public float crouchSpeed = 1.8f;
    public float crouchHeight = 1.2f;
    public float jumpHeight = 1.1f;
    public float gravity = -20f;

    [Header("References")]
    public Transform bodyRoot;          // the 3D model (hidden in first person)
    public PaintGun gun;
    public ArmIK arms;
    public CharacterAnimator anim;
    public CrouchPose crouchPose;

    [HideInInspector] public CameraRig cameraRig;

    public Health Health { get; private set; }

    InputAction move, look, fire, aim, reload, jump, sprint, switchView, pause, switchWeapon, w1, w2, w3, crouch, grenadeAction;
    bool crouching;
    float standHeight;
    CharacterController cc;
    float verticalVelocity;
    float aimHoldTimer;                 // keeps the gun raised for a moment after shooting
    float lastHitTime = -100f;

    void Awake()
    {
        Instance = this;
        cc = GetComponent<CharacterController>();
        Health = GetComponent<Health>();

        InputActionMap map = controls.FindActionMap("Player", true);
        move = map.FindAction("Move");
        look = map.FindAction("Look");
        fire = map.FindAction("Fire");
        aim = map.FindAction("Aim");
        reload = map.FindAction("Reload");
        jump = map.FindAction("Jump");
        sprint = map.FindAction("Sprint");
        switchView = map.FindAction("SwitchView");
        pause = map.FindAction("Pause");
        switchWeapon = map.FindAction("SwitchWeapon");
        w1 = map.FindAction("Weapon1"); w2 = map.FindAction("Weapon2"); w3 = map.FindAction("Weapon3");
        crouch = map.FindAction("Crouch");
        grenadeAction = map.FindAction("Grenade");
        standHeight = cc.height;
    }

    void OnEnable() { controls.FindActionMap("Player").Enable(); }
    void OnDisable() { controls.FindActionMap("Player").Disable(); }

    void Start()
    {
        Health.OnDamaged += OnHurt;
        Health.OnDied += OnDeath;
        gun.OnWeaponChanged += i => { cameraRig.ShowFpWeapon(i); OnViewChanged(cameraRig.firstPerson); };
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (pause.WasPressedThisFrame() && gm != null) gm.TogglePause();
        bool locked = cameraRig.IntroPlaying || (gm != null && gm.IsOver);
        if (Time.timeScale == 0f || Health.IsDead || locked) { anim?.SetMove(Vector3.zero); return; }

        UpdatePower();

        // ---- Look ----
        cameraRig.AddLook(look.ReadValue<Vector2>());
        if (switchView.WasPressedThisFrame()) cameraRig.ToggleView();
        transform.rotation = Quaternion.Euler(0f, cameraRig.Yaw, 0f);   // body faces where the camera looks

        // ---- Weapon switch (mouse wheel or 1/2/3) ----
        float scroll = switchWeapon.ReadValue<float>();
        if (scroll > 0.1f) gun.NextWeapon(-1);
        else if (scroll < -0.1f) gun.NextWeapon(1);
        if (w1.WasPressedThisFrame()) gun.SelectWeapon(0);
        if (w2.WasPressedThisFrame()) gun.SelectWeapon(1);
        if (w3.WasPressedThisFrame()) gun.SelectWeapon(2);

        // ---- Aim (right click) ----
        bool aiming = aim.IsPressed();
        cameraRig.Aiming = aiming;
        cameraRig.AimZoomFov = gun.Current.zoomFov;

        // ---- Crouch (C toggles, sprint or jump stands up) ----
        Vector2 input = move.ReadValue<Vector2>();
        if (crouch.WasPressedThisFrame()) SetCrouch(!crouching);
        bool sprinting = sprint.IsPressed() && input.y > 0.1f && !aiming;
        if (crouching && (sprinting || jump.WasPressedThisFrame())) SetCrouch(false);

        // ---- Move ----
        float speed = (crouching ? crouchSpeed : (aiming ? aimWalkSpeed : (sprinting ? sprintSpeed : walkSpeed))) * speedMultiplier;
        Vector3 wish = transform.right * input.x + transform.forward * input.y;
        if (wish.sqrMagnitude > 1f) wish.Normalize();

        if (cc.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        if (jump.WasPressedThisFrame() && cc.isGrounded && !crouching)
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);   // v = sqrt(2gh)
        verticalVelocity += gravity * Time.deltaTime;

        cc.Move((wish * speed + Vector3.up * verticalVelocity) * Time.deltaTime);
        anim?.SetMove(wish * speed);

        // ---- Shoot / Reload ----
        Vector3 aimPoint = cameraRig.GetAimPoint();
        bool wantFire = gun.Current.automatic ? fire.IsPressed() || fire.WasPressedThisFrame() : fire.WasPressedThisFrame();
        if (wantFire && !sprinting && gun.TryFire(aimPoint))
        {
            cameraRig.AddRecoil(gun.Current.recoil);
            cameraRig.Shake(gun.Current.recoil * 0.15f, 0.08f);
            aimHoldTimer = 1.2f;
        }
        if (reload.WasPressedThisFrame()) gun.StartReload();
        if (grenadeAction.WasPressedThisFrame()) ThrowGrenade(aimPoint);

        // raise the gun when aiming or shooting, lower it when running around
        aimHoldTimer -= Time.deltaTime;
        if (arms != null)
        {
            arms.aiming = (aiming || aimHoldTimer > 0f || wantFire) && !sprinting;
            arms.aimPoint = aimPoint;
        }
    }

    /// Crouch: smaller collider so we fit behind low cover, lower camera, crouch pose.
    void SetCrouch(bool value)
    {
        crouching = value;
        cc.height = crouching ? crouchHeight : standHeight;
        cc.center = new Vector3(0f, cc.height * 0.5f + 0.02f, 0f);
        if (crouchPose != null) crouchPose.crouching = crouching;
        cameraRig.Crouched = crouching;
    }

    /// Called when switching 1st/3rd person or weapon: pick the right muzzle.
    public void OnViewChanged(bool firstPerson)
    {
        int i = gun.CurrentIndex;
        if (gun.Current.model != null) gun.Current.model.transform.parent.gameObject.SetActive(!firstPerson);
        Transform fpMuzzle = cameraRig != null ? cameraRig.FpMuzzle(i) : null;
        gun.muzzle = firstPerson && fpMuzzle != null ? fpMuzzle : gun.Current.muzzle;
        cameraRig?.ShowFpWeapon(i);
    }

    void OnHurt(float amount)
    {
        lastHitTime = Time.time;
        if (AudioManager.Instance != null) AudioManager.Play(AudioManager.Instance.hurt, 0.8f);
        if (HUD.Instance != null) HUD.Instance.DamageFlash();
    }

    void OnDeath()
    {
        anim?.StopAll();
        if (GameManager.Instance != null) GameManager.Instance.EndGame(false, "You were eliminated!");
    }

    // pickups call these
    public void AddHealth(float amount) => Health.Heal(amount);
    public void AddAmmo() { gun.AddAmmo(); grenades = Mathf.Min(grenades + 2, maxGrenades); }

    // ---- POWERS (earned by kills) ----
    //  Long Range : balls fly 1.8x faster/further      (after ~15 kills)
    //  Speed      : run 1.5x faster                    (after ~15 kills)
    //  Mega Damage: 3x damage, rare                    (after ~40 kills)
    public enum Power { None, LongRange, Speed, MegaDamage }
    public Power ActivePower { get; private set; }
    public float PowerTimeLeft { get; private set; }
    public float powerDuration = 35f;
    int nextPowerAt = 15;          // kills needed for the next power
    bool megaGiven;
    float speedMultiplier = 1f;

    public string PowerName => ActivePower == Power.LongRange ? "LONG RANGE" : ActivePower == Power.Speed ? "SPEED BOOST" : ActivePower == Power.MegaDamage ? "MEGA DAMAGE" : "";

    /// GameManager calls this after every kill.
    public void OnKill(int totalKills)
    {
        if (!megaGiven && totalKills >= 40) { megaGiven = true; ActivatePower(Power.MegaDamage); return; }
        if (totalKills >= nextPowerAt)
        {
            nextPowerAt = totalKills + Random.Range(15, 21);
            ActivatePower(Random.value < 0.5f ? Power.LongRange : Power.Speed);
        }
    }

    public void ActivatePower(Power p)
    {
        ResetPower();
        ActivePower = p;
        PowerTimeLeft = p == Power.MegaDamage ? 30f : powerDuration;
        if (p == Power.LongRange) gun.rangeMultiplier = 1.8f;
        if (p == Power.Speed) speedMultiplier = 1.5f;
        if (p == Power.MegaDamage) gun.damageMultiplier = 3f;
        if (HUD.Instance != null) HUD.Instance.ShowBanner("POWER: " + PowerName + "!");
        if (AudioManager.Instance != null) AudioManager.Play(AudioManager.Instance.streak, 0.9f);
    }

    void ResetPower()
    {
        gun.rangeMultiplier = 1f;
        gun.damageMultiplier = 1f;
        speedMultiplier = 1f;
        ActivePower = Power.None;
    }

    void UpdatePower()
    {
        if (ActivePower == Power.None) return;
        PowerTimeLeft -= Time.deltaTime;
        if (PowerTimeLeft <= 0f)
        {
            PowerTimeLeft = 0f;
            if (HUD.Instance != null) HUD.Instance.ShowToast(PowerName + " ENDED");
            ResetPower();
        }
    }

    // ---- PAINT GRENADES (G) ----
    [Header("Grenades")]
    public PaintGrenade grenadePrefab;
    public int grenades = 3;
    public int maxGrenades = 5;
    float nextGrenade;

    void ThrowGrenade(Vector3 aimPoint)
    {
        if (grenades <= 0 || grenadePrefab == null || Time.time < nextGrenade) return;
        grenades--;
        nextGrenade = Time.time + 0.8f;
        Vector3 from = transform.position + Vector3.up * 1.6f + transform.forward * 0.6f;
        Vector3 dir = (aimPoint - from).normalized;
        var g = Instantiate(grenadePrefab, from, Quaternion.identity);
        g.Throw(dir * 16f + Vector3.up * 4f, Team.Player, gun.paintColor, GetComponentsInChildren<Collider>());
    }
}
