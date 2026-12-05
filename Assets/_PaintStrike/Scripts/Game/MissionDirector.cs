using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// MISSION mode: 5 levels.
/// To WIN: eliminate ALL enemies on the route AND then reach the green flag before the timer ends.
/// The flag stays red (locked) while enemies are alive. The minimap shows the flag and the enemies.
/// Bots are placed at RANDOM positions along the route every time the level starts.
/// Level 5 also has a Boss.
/// </summary>
public class MissionDirector : MonoBehaviour
{
    [System.Serializable]
    public class LevelData
    {
        public string name = "Level";
        public Vector3 start;
        public Vector3 destination;
        public float timeLimit = 120f;
        public int botCount = 4;
        public int guards = 2;             // how many of the bots guard the flag
        public float botSpeed = 3.5f;
        public float botFireRate = 1.8f;
        public bool hasBoss = false;
    }

    public LevelData[] levels;
    public Destination destinationPrefab;
    public Pickup[] pickupPrefabs;

    public float TimeLeft { get; private set; }
    public LevelData Current { get; private set; }
    public Destination ActiveDestination { get; private set; }
    public BotAI Boss { get; private set; }
    public int TotalEnemies { get; private set; }
    public int EnemiesLeft => alive.Count;
    public int EnemiesKilled => TotalEnemies - alive.Count;

    readonly List<BotAI> alive = new List<BotAI>();
    bool running;
    GameManager gm;

    public LevelData GetLevel(int level) => levels[Mathf.Clamp(level - 1, 0, levels.Length - 1)];

    public void Begin(int level)
    {
        gm = GameManager.Instance;
        Current = GetLevel(level);
        TimeLeft = Current.timeLimit;

        ActiveDestination = Instantiate(destinationPrefab, Current.destination, Quaternion.identity);
        ActiveDestination.director = this;

        SpawnBotsRandomly();
        if (Current.hasBoss)
        {
            Boss = gm.SpawnBot(gm.bossPrefab, Current.destination + new Vector3(4f, 0, 4f));
            if (Boss != null) Track(Boss);
        }
        TotalEnemies = alive.Count;
        ActiveDestination.SetLocked(alive.Count > 0);
        SpawnPickups();

        if (HUD.Instance != null) HUD.Instance.ShowBanner(Current.name.ToUpper());
        running = true;
    }

    void Track(BotAI bot)
    {
        alive.Add(bot);
        bot.OnBotDied += OnEnemyDied;
    }

    void OnEnemyDied(BotAI bot)
    {
        alive.Remove(bot);
        if (alive.Count == 0 && running)
        {
            ActiveDestination.SetLocked(false);
            if (HUD.Instance != null) HUD.Instance.ShowBanner("ALL ENEMIES DOWN! GO TO THE FLAG");
        }
    }

    void SpawnBotsRandomly()
    {
        Vector3 route = Current.destination - Current.start;
        Vector3 side = Vector3.Cross(Vector3.up, route.normalized);
        var used = new List<Vector3>();

        for (int i = 0; i < Current.botCount; i++)
        {
            bool guard = i < Current.guards;
            for (int tries = 0; tries < 20; tries++)
            {
                Vector3 p;
                if (guard)
                {
                    // guards: random spot in a ring around the flag
                    float a = Random.Range(0f, Mathf.PI * 2f);
                    p = Current.destination + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Random.Range(6f, 14f);
                }
                else
                {
                    // others: random point between 20% and 90% of the route, random distance left/right
                    p = Current.start + route * Random.Range(0.2f, 0.9f) + side * Random.Range(-20f, 20f);
                }
                if (!NavMesh.SamplePosition(p, out NavMeshHit hit, 6f, NavMesh.AllAreas)) continue;
                if (Vector3.Distance(hit.position, Current.start) < 18f) continue;
                bool tooClose = false;
                foreach (var u in used) if (Vector3.Distance(u, hit.position) < 6f) tooClose = true;
                if (tooClose) continue;

                BotAI bot = gm.SpawnBot(gm.botPrefab, hit.position);
                if (bot != null)
                {
                    bot.Configure(Current.botSpeed, Current.botFireRate, 8f, 100f, 4f);
                    Track(bot);
                    used.Add(hit.position);
                }
                break;
            }
        }
    }

    void SpawnPickups()
    {
        if (pickupPrefabs == null || pickupPrefabs.Length == 0) return;
        Vector3 route = Current.destination - Current.start;
        for (int i = 0; i < 2; i++)
        {
            Vector3 p = Current.start + route * Random.Range(0.15f, 0.85f) + new Vector3(Random.Range(-8f, 8f), 0, Random.Range(-8f, 8f));
            if (NavMesh.SamplePosition(p, out NavMeshHit hit, 6f, NavMesh.AllAreas))
                Instantiate(pickupPrefabs[i % pickupPrefabs.Length], hit.position + Vector3.up * 0.1f, Quaternion.identity);
        }
    }

    void Update()
    {
        if (!running || gm.IsOver) return;
        TimeLeft -= Time.deltaTime;
        if (TimeLeft <= 0f)
        {
            TimeLeft = 0f;
            running = false;
            gm.EndGame(false, "Time is up!");
        }
    }

    /// Called by the Destination trigger (only works when all enemies are down).
    public void ReachedDestination()
    {
        if (!running) return;
        if (alive.Count > 0)
        {
            if (HUD.Instance != null) HUD.Instance.ShowToast("ELIMINATE ALL ENEMIES FIRST! (" + alive.Count + " LEFT)");
            return;
        }
        running = false;
        gm.AddScore(500 + Mathf.RoundToInt(TimeLeft) * 10);   // faster = more points
        gm.EndGame(true, "All enemies down and destination reached!");
    }
}
