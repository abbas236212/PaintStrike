using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Enemy paintball bot. Simple state machine:
///   Patrol -> (sees player) -> Chase -> (in range) -> Attack
/// Uses a NavMeshAgent for path finding and a raycast for line of sight.
/// The Boss uses the same script with bigger numbers (isBoss = true).
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Health))]
public class BotAI : MonoBehaviour
{
    public enum State { Patrol, Chase, Attack, Dead }

    [Header("Senses")]
    public float sightRange = 40f;
    public float attackRange = 22f;
    public float fieldOfView = 150f;
    public LayerMask sightMask = ~0;

    [Header("Combat")]
    public float aimError = 2.5f;       // degrees; lower = more accurate
    public bool isBoss = false;
    public int scoreValue = 100;
    public bool huntPlayer = false;     // Free Style: always knows where the player is

    [Header("References")]
    public PaintGun gun;
    public ArmIK arms;
    public CharacterAnimator anim;
    public Transform eyes;
    public GameObject minimapIcon;

    [Header("When eliminated: turn into a statue")]
    public Material statueMaterial;      // marble for bots, gold for the boss
    public GameObject pedestalPrefab;
    public GameObject eliminateFx;
    public Pickup[] lootPrefabs;         // health / ammo dropped next to the statue
    public float statueLifeTime = 0f;    // 0 = stays forever (Mission), Free Style removes it

    [Header("Smart combat")]
    public PaintGrenade grenadePrefab;   // bots throw paint grenades sometimes
    public float grenadeDamage = 40f;
    public Color hitPaintColor = new Color(0.1f, 0.55f, 1f);   // player's paint covers the bot when hit

    public State CurrentState { get; private set; } = State.Patrol;
    public event Action<BotAI> OnBotDied;

    NavMeshAgent agent;
    Health health;
    Transform player;
    Health playerHealth;
    Vector3 lastSeenPos;
    float lastSeenTime = -100f;
    Vector3 homePos;
    float thinkTimer;
    float strafeTimer;
    int strafeDir = 1;
    bool configured;
    float stunUntil;                      // short flinch after being hit
    float coverUntil, nextCoverTime;      // taking cover when hurt
    Vector3 coverPoint;
    float nextGrenadeTime;
    Color baseColor = Color.white;
    MaterialPropertyBlock paintBlock;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<Health>();
    }

    void Start()
    {
        homePos = transform.position;
        health.OnDied += Die;
        health.OnDamaged += _ =>
        {
            lastSeenTime = Time.time;                       // getting hit makes the bot hunt you
            if (player != null) lastSeenPos = player.position;
            if (CurrentState == State.Dead) return;
            StartCoroutine(HitFlash());
            // flinch: small push back + can't shoot for a moment
            stunUntil = Time.time + 0.2f;
            if (agent.isOnNavMesh) agent.Move(-transform.forward * 0.25f);
        };
        if (gun != null) gun.SetOwnerColliders(GetComponentsInChildren<Collider>());
        if (!configured)
        {
            // bots placed without Configure (the Boss) still follow the difficulty setting
            gun.weapons[0].damage *= GameSession.EnemyDamageMultiplier;
            health.SetMax(health.maxHealth * GameSession.EnemyHealthMultiplier);
        }
        var smr = GetComponentInChildren<SkinnedMeshRenderer>();
        if (smr != null && smr.sharedMaterial != null && smr.sharedMaterial.HasProperty("baseColorFactor"))
            baseColor = smr.sharedMaterial.GetColor("baseColorFactor");
        nextGrenadeTime = Time.time + UnityEngine.Random.Range(6f, 14f);
        PickPatrolPoint();
    }

    /// Spawners call this to make bots harder over time.
    public void Configure(float moveSpeed, float fireRate, float damage, float maxHealth, float accuracy)
    {
        configured = true;
        agent.speed = moveSpeed;
        gun.weapons[0].fireRate = fireRate;
        gun.weapons[0].damage = damage * GameSession.EnemyDamageMultiplier;
        health.SetMax(maxHealth * GameSession.EnemyHealthMultiplier);
        aimError = accuracy;
    }

    void FindPlayer()
    {
        if (PlayerController.Instance == null) return;
        player = PlayerController.Instance.transform;
        playerHealth = PlayerController.Instance.Health;
    }

    void Update()
    {
        if (CurrentState == State.Dead || !agent.isOnNavMesh) return;
        if (player == null) FindPlayer();
        if (player == null || playerHealth.IsDead) { Patrol(); anim?.SetMove(agent.velocity); return; }

        float dist = Vector3.Distance(transform.position, player.position);
        bool canSee = CanSeePlayer(dist);
        if (canSee || huntPlayer) { lastSeenPos = player.position; lastSeenTime = Time.time; }

        // ---- choose state ----
        if (canSee && dist <= attackRange) CurrentState = State.Attack;
        else if (Time.time - lastSeenTime < 6f) CurrentState = State.Chase;
        else CurrentState = State.Patrol;

        switch (CurrentState)
        {
            case State.Patrol: Patrol(); break;
            case State.Chase: Chase(); break;
            case State.Attack: Attack(dist); break;
        }
        anim?.SetMove(agent.velocity);
        if (arms != null)
        {
            arms.aiming = CurrentState == State.Attack;
            arms.aimPoint = player.position + Vector3.up * 1.3f;
        }
    }

    bool CanSeePlayer(float dist)
    {
        if (dist > sightRange) return false;
        Vector3 eye = eyes != null ? eyes.position : transform.position + Vector3.up * 1.6f;
        Vector3 chest = player.position + Vector3.up * 1.3f;
        Vector3 dir = chest - eye;

        // outside field of view? (bots always notice you when very close)
        if (dist > 6f && Vector3.Angle(transform.forward, dir) > fieldOfView * 0.5f && Time.time - lastSeenTime > 3f) return false;

        // line of sight: is a wall in between?
        if (Physics.Raycast(eye, dir.normalized, out RaycastHit hit, dist + 1f, sightMask, QueryTriggerInteraction.Ignore))
            return hit.collider.GetComponentInParent<PlayerController>() != null;
        return false;
    }

    void Patrol()
    {
        agent.updateRotation = true;
        agent.stoppingDistance = 0.5f;
        if (!agent.pathPending && agent.remainingDistance < 1f) PickPatrolPoint();
    }

    void PickPatrolPoint()
    {
        Vector3 random = homePos + new Vector3(UnityEngine.Random.Range(-15f, 15f), 0, UnityEngine.Random.Range(-15f, 15f));
        if (NavMesh.SamplePosition(random, out NavMeshHit hit, 6f, NavMesh.AllAreas) && agent.isOnNavMesh)
            agent.SetDestination(hit.position);
    }

    void Chase()
    {
        agent.updateRotation = true;
        agent.stoppingDistance = 2f;
        if (Time.time < coverUntil) return;   // stay in cover for a moment
        thinkTimer -= Time.deltaTime;
        if (thinkTimer <= 0f) { agent.SetDestination(lastSeenPos); thinkTimer = 0.4f; }
    }

    void Attack(float dist)
    {
        // face the player
        agent.updateRotation = false;
        Vector3 look = player.position - transform.position; look.y = 0;
        if (look.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), 8f * Time.deltaTime);

        // hurt? run to cover (a spot the player cannot see)
        if (health.Percent < 0.45f && Time.time > nextCoverTime && FindCover(out coverPoint))
        {
            coverUntil = Time.time + 3f;
            nextCoverTime = Time.time + 9f;
            agent.SetDestination(coverPoint);
        }

        // sometimes throw a paint grenade
        if (grenadePrefab != null && Time.time > nextGrenadeTime && dist > 8f && dist < 22f)
        {
            ThrowGrenade();
            nextGrenadeTime = Time.time + UnityEngine.Random.Range(isBoss ? 6f : 10f, isBoss ? 10f : 18f);
        }

        // strafe left/right so the bot is harder to hit (not while running to cover)
        strafeTimer -= Time.deltaTime;
        if (strafeTimer <= 0f && Time.time > coverUntil)
        {
            strafeTimer = UnityEngine.Random.Range(1f, 2.5f);
            strafeDir = UnityEngine.Random.value > 0.5f ? 1 : -1;
            Vector3 side = transform.right * strafeDir * UnityEngine.Random.Range(2f, 5f);
            Vector3 toward = dist > attackRange * 0.6f ? look.normalized * 3f : Vector3.zero;
            if (NavMesh.SamplePosition(transform.position + side + toward, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                agent.SetDestination(hit.position);
        }

        // aim at chest with some error, then shoot
        Vector3 target = player.position + Vector3.up * 1.2f;
        Vector3 aimDir = Quaternion.Euler(UnityEngine.Random.Range(-aimError, aimError), UnityEngine.Random.Range(-aimError, aimError), 0) * (target - gun.muzzle.position);
        Vector3 aimPoint = gun.muzzle.position + aimDir;
        if (Time.time > stunUntil) gun.TryFire(aimPoint);
    }

    /// Look for a nearby NavMesh point that a wall hides from the player.
    bool FindCover(out Vector3 point)
    {
        Vector3 eye = player.position + Vector3.up * 1.5f;
        for (int i = 0; i < 12; i++)
        {
            Vector3 p = transform.position + new Vector3(UnityEngine.Random.Range(-10f, 10f), 0, UnityEngine.Random.Range(-10f, 10f));
            if (!NavMesh.SamplePosition(p, out NavMeshHit hit, 3f, NavMesh.AllAreas)) continue;
            Vector3 chest = hit.position + Vector3.up * 1.2f;
            // blocked line from the player to that spot = good cover
            if (Physics.Linecast(eye, chest, out RaycastHit block, sightMask, QueryTriggerInteraction.Ignore)
                && block.collider.GetComponentInParent<BotAI>() == null)
            { point = hit.position; return true; }
        }
        point = transform.position;
        return false;
    }

    /// Throw a grenade in an arc so it lands near the player (projectile motion).
    void ThrowGrenade()
    {
        Vector3 from = transform.position + Vector3.up * 1.6f + transform.forward * 0.5f;
        Vector3 to = player.position + new Vector3(UnityEngine.Random.Range(-2f, 2f), 0, UnityEngine.Random.Range(-2f, 2f));
        float t = 1.1f;                                              // flight time
        Vector3 v = (to - from) / t;
        v.y = (to.y - from.y + 0.5f * 9.81f * t * t) / t;           // y = v*t - g*t^2/2
        var g = Instantiate(grenadePrefab, from, Quaternion.identity);
        g.damage = grenadeDamage * GameSession.EnemyDamageMultiplier;
        g.Throw(v, Team.Enemy, gun.paintColor, GetComponentsInChildren<Collider>());
    }

    void Die()
    {
        CurrentState = State.Dead;
        agent.enabled = false;
        gun.enabled = false;
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        if (minimapIcon != null) minimapIcon.SetActive(false);
        anim?.StopAll();
        OnBotDied?.Invoke(this);
        if (GameManager.Instance != null) GameManager.Instance.OnBotKilled(this);
        StartCoroutine(BecomeStatue());
    }

    // flash white when hit, then the bot stays covered in the player's paint
    // (the more damage, the more blue paint on its body)
    IEnumerator HitFlash()
    {
        if (paintBlock == null) paintBlock = new MaterialPropertyBlock();
        var renderers = GetComponentsInChildren<SkinnedMeshRenderer>();
        paintBlock.SetColor("_BaseColor", Color.white);
        paintBlock.SetColor("baseColorFactor", Color.white);
        foreach (var r in renderers) r.SetPropertyBlock(paintBlock);
        yield return new WaitForSeconds(0.08f);
        Color painted = Color.Lerp(baseColor, hitPaintColor, (1f - health.Percent) * 0.75f);
        paintBlock.SetColor("_BaseColor", painted);
        paintBlock.SetColor("baseColorFactor", painted);
        foreach (var r in renderers) if (r != null) r.SetPropertyBlock(paintBlock);
    }

    /// Smart loot: health only when the player really needs it (below 50%),
    /// otherwise sometimes ammo. The Boss always drops health.
    /// lootPrefabs: [0] = health, [1] = ammo
    Pickup ChooseLoot()
    {
        if (lootPrefabs == null || lootPrefabs.Length < 2) return null;
        var player = PlayerController.Instance;
        if (isBoss || (player != null && player.Health.Percent < 0.5f)) return lootPrefabs[0];   // health
        return UnityEngine.Random.value < 0.4f ? lootPrefabs[1] : null;                          // 40% ammo
        // (powers are earned by kill count, see PlayerController.OnKill)
    }

    /// Eliminated: the bot freezes in its pose and turns into a paint-splashed statue
    /// on a pedestal (gold for the Boss). A health or ammo box drops next to it.
    IEnumerator BecomeStatue()
    {
        if (eliminateFx != null)
        {
            var fx = Instantiate(eliminateFx, transform.position + Vector3.up * 1f, Quaternion.identity);
            var ps = fx.GetComponent<ParticleSystem>();
            if (ps != null) { var main = ps.main; main.startColor = gun.paintColor; }
            Destroy(fx, 3f);
        }
        if (AudioManager.Instance != null) AudioManager.PlayAt(AudioManager.Instance.explode, transform.position, 0.6f);
        yield return new WaitForSeconds(0.15f);

        // swap every material (body + gun) to stone / gold
        if (statueMaterial != null)
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                if (r.gameObject == minimapIcon) continue;
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = statueMaterial;
                r.sharedMaterials = mats;
                r.SetPropertyBlock(null);
            }

        // stand the statue on a pedestal
        if (pedestalPrefab != null)
        {
            Instantiate(pedestalPrefab, transform.position, transform.rotation, transform);
            transform.position += Vector3.up * 0.35f;
        }
        var body = GetComponent<Collider>();
        if (body != null) body.enabled = true;   // the statue is solid (good cover!)

        // loot drop
        Pickup loot = ChooseLoot();
        if (loot != null)
        {
            Vector3 p = transform.position - Vector3.up * 0.35f + transform.forward * 1.3f;
            Instantiate(loot, p, Quaternion.identity);
        }

        // Free Style: remove old statues after a while (keeps FPS high)
        if (statueLifeTime > 0f)
        {
            yield return new WaitForSeconds(statueLifeTime);
            for (float t = 0; t < 1f; t += Time.deltaTime * 0.5f)
            {
                transform.position += Vector3.down * Time.deltaTime * 1.2f;
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
