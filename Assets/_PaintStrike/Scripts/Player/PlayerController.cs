using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Player movement and actions using the NEW Input System.
/// Actions (from PaintStrikeControls.inputactions): Move, Look, Fire, Reload, Jump, Sprint, SwitchView, Pause.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public static PlayerController Instance;

    [Header("Input")]
    public InputActionAsset controls;

    [Header("Movement")]
    public float walkSpeed = 4.5f;
    public float sprintSpeed = 7.5f;
    public float jumpHeight = 1.2f;
    public float gravity = -20f;

    [Header("References")]
    public Transform bodyRoot;          // the 3D model (hidden in first person)
    public PaintGun gun;
    public HandAttach tpGunHolder;      // gun model in the hand (third person)
    public Transform tpMuzzle;
    public CharacterAnimator anim;

    [HideInInspector] public CameraRig cameraRig;

    public Health Health { get; private set; }

    InputAction move, look, fire, reload, jump, sprint, switchView, pause;
    CharacterController cc;
    float verticalVelocity;

    void Awake()
    {
        Instance = this;
        cc = GetComponent<CharacterController>();
        Health = GetComponent<Health>();

        InputActionMap map = controls.FindActionMap("Player", true);
        move = map.FindAction("Move");
        look = map.FindAction("Look");
        fire = map.FindAction("Fire");
        reload = map.FindAction("Reload");
        jump = map.FindAction("Jump");
        sprint = map.FindAction("Sprint");
        switchView = map.FindAction("SwitchView");
        pause = map.FindAction("Pause");
    }

    void OnEnable() { controls.FindActionMap("Player").Enable(); }
    void OnDisable() { controls.FindActionMap("Player").Disable(); }

    void Start()
    {
        Health.OnDamaged += OnHurt;
        Health.OnDied += OnDeath;
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (pause.WasPressedThisFrame() && gm != null) gm.TogglePause();
        if (Time.timeScale == 0f || Health.IsDead || (gm != null && gm.IsOver)) { anim?.SetSpeed(0); return; }

        // ---- Look ----
        cameraRig.AddLook(look.ReadValue<Vector2>());
        if (switchView.WasPressedThisFrame()) cameraRig.ToggleView();
        transform.rotation = Quaternion.Euler(0f, cameraRig.Yaw, 0f);   // body faces where the camera looks

        // ---- Move ----
        Vector2 input = move.ReadValue<Vector2>();
        bool sprinting = sprint.IsPressed() && input.y > 0.1f;
        float speed = sprinting ? sprintSpeed : walkSpeed;
        Vector3 wish = transform.right * input.x + transform.forward * input.y;
        if (wish.sqrMagnitude > 1f) wish.Normalize();

        if (cc.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        if (jump.WasPressedThisFrame() && cc.isGrounded)
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);   // v = sqrt(2gh)
        verticalVelocity += gravity * Time.deltaTime;

        cc.Move((wish * speed + Vector3.up * verticalVelocity) * Time.deltaTime);
        anim?.SetSpeed(wish.magnitude * speed);

        // ---- Shoot / Reload ----
        Vector3 aim = cameraRig.GetAimPoint();
        if (tpGunHolder != null) { tpGunHolder.AimPoint = aim; tpGunHolder.hasAim = true; }
        // WasPressedThisFrame catches quick taps, IsPressed = hold for auto fire
        if (fire.IsPressed() || fire.WasPressedThisFrame()) gun.TryFire(aim);
        if (reload.WasPressedThisFrame()) gun.StartReload();
    }

    /// Called by CameraRig when switching 1st/3rd person.
    public void OnViewChanged(bool firstPerson, Transform fpMuzzle)
    {
        if (tpGunHolder != null) tpGunHolder.gameObject.SetActive(!firstPerson);
        gun.muzzle = firstPerson && fpMuzzle != null ? fpMuzzle : tpMuzzle;
    }

    void OnHurt(float amount)
    {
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
    public void AddAmmo(int amount) => gun.AddAmmo(amount);
}
