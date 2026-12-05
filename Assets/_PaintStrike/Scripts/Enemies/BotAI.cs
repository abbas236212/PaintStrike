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
            if (CurrentState != State.Dead) StartCoroutine(HitFlash());
        };
        if (gun != null) gun.SetOwnerColliders(GetComponentsInChildren<Collider>());
        PickPatrolPoint();
    }

    /// Spawners call this to make bots harder over time.
    public void Configure(float moveSpeed, float fireRate, float damage, float maxHealth, float accuracy)
    {
        agent.speed = moveSpeed;
        gun.weapons[0].fireRate = fireRate;
        gun.weapons[0].damage = damage;
        health.SetMax(maxHealth);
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

        // strafe left/right so the bot is harder to hit
        strafeTimer -= Time.deltaTime;
        if (strafeTimer <= 0f)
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
        gun.TryFire(aimPoint);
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
        StartCoroutine(FallOver());
    }

    // flash white for a moment when hit (visual feedback)
    IEnumerator HitFlash()
    {
        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", Color.white);
        block.SetColor("baseColorFactor", Color.white);   // glTF material colour
        var renderers = GetComponentsInChildren<SkinnedMeshRenderer>();
        foreach (var r in renderers) r.SetPropertyBlock(block);
        yield return new WaitForSeconds(0.08f);
        foreach (var r in renderers) if (r != null) r.SetPropertyBlock(null);
    }

    // simple death animation: fall backwards and sink into the ground
    IEnumerator FallOver()
    {
        Quaternion start = transform.rotation;
        Quaternion end = start * Quaternion.Euler(-85f, 0, 0);
        for (float t = 0; t < 1f; t += Time.deltaTime * 2.5f)
        {
            transform.rotation = Quaternion.Slerp(start, end, t);
            yield return null;
        }
        yield return new WaitForSeconds(1.2f);
        for (float t = 0; t < 1f; t += Time.deltaTime)
        {
            transform.position += Vector3.down * Time.deltaTime * 1.2f;
            yield return null;
        }
        Destroy(gameObject);
    }
}
