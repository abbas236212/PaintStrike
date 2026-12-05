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

    InputAction move, look, fire, aim, reload, jump, sprint, switchView, pause, switchWeapon, w1, w2, w3, crouch;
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
        if (Time.timeScale == 0f || Health.IsDead || (gm != null && gm.IsOver)) { anim?.SetMove(Vector3.zero); return; }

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
        float speed = crouching ? crouchSpeed : (aiming ? aimWalkSpeed : (sprinting ? sprintSpeed : walkSpeed));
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
            aimHoldTimer = 1.2f;
        }
        if (reload.WasPressedThisFrame()) gun.StartReload();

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
    public void AddAmmo() => gun.AddAmmo();

    // ---- Power-up: Paint Rage (double damage + faster fire for some seconds) ----
    public float PowerTimeLeft { get; private set; }
    public void ActivatePower(float seconds)
    {
        PowerTimeLeft = Mathf.Max(PowerTimeLeft, 0f) + seconds;   // picking more adds time
        gun.damageMultiplier = 2f;
        gun.fireRateMultiplier = 1.5f;
        if (HUD.Instance != null) HUD.Instance.ShowBanner("PAINT RAGE!");
    }

    void UpdatePower()
    {
        if (PowerTimeLeft <= 0f) return;
        PowerTimeLeft -= Time.deltaTime;
        if (PowerTimeLeft <= 0f)
        {
            PowerTimeLeft = 0f;
            gun.damageMultiplier = 1f;
            gun.fireRateMultiplier = 1f;
            if (HUD.Instance != null) HUD.Instance.ShowToast("PAINT RAGE ENDED");
        }
    }
}
