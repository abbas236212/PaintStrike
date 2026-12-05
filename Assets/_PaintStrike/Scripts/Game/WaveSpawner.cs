using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// FREE STYLE mode: endless waves.
/// - Every wave has MORE bots, and they are faster, more accurate and hit harder.
/// - Bots come in groups from 2-3 different directions at the same time.
/// - Bots always know where the player is (they hunt you).
/// No timer - the game only ends when the player is eliminated.
/// </summary>
public class WaveSpawner : MonoBehaviour
{
    public Transform[] spawnPoints;          // fallback points on the edges of the map
    public float timeBetweenWaves = 4f;
    public int maxAliveCap = 16;             // performance limit (CCPC 1)
    public Pickup[] pickupPrefabs;
    public float pickupInterval = 15f;

    public int Wave { get; private set; }
    public int AliveBots => alive.Count;
    public int WaveTotal { get; private set; }
    public int WaveLeft { get; private set; }

    readonly List<BotAI> alive = new List<BotAI>();
    GameManager gm;

    public void Begin()
    {
        gm = GameManager.Instance;
        StartCoroutine(WaveLoop());
        StartCoroutine(PickupLoop());
    }

    IEnumerator WaveLoop()
    {
        yield return new WaitForSeconds(2f);
        while (!gm.IsOver)
        {
            Wave++;
            if (HUD.Instance != null) HUD.Instance.ShowBanner("WAVE " + Wave);
            if (AudioManager.Instance != null) AudioManager.Play(AudioManager.Instance.waveStart, 0.7f);

            // ---- difficulty grows every wave (with caps so it stays fair) ----
            int count = 4 + Wave * 3;                                   // 7, 10, 13, 16 ...
            int maxAlive = Mathf.Min(4 + Wave * 2, maxAliveCap);        // more at the same time
            float speed = Mathf.Min(3.4f + Wave * 0.3f, 6.2f);
            float fireRate = Mathf.Min(0.6f + Wave * 0.25f, 4f);
            float damage = Mathf.Min(3f + Wave * 0.8f, 12f);
            float health = Mathf.Min(60f + Wave * 12f, 200f);
            float accuracy = Mathf.Max(8f - Wave * 0.6f, 1.5f);
            WaveTotal = count;
            WaveLeft = count;

            int spawned = 0;
            while (spawned < count && !gm.IsOver)
            {
                // spawn a GROUP from 2-3 random directions at once
                int directions = Random.Range(2, 4);
                for (int d = 0; d < directions && spawned < count; d++)
                {
                    float angle = Random.Range(0f, 360f);
                    int groupSize = Random.Range(1, 3 + Wave / 3);
                    for (int g = 0; g < groupSize && spawned < count; g++)
                    {
                        while (alive.Count >= maxAlive && !gm.IsOver) yield return new WaitForSeconds(0.4f);
                        if (!SpawnOne(angle, speed, fireRate, damage, health, accuracy)) WaveLeft--;   // no spot found: skip it
                        spawned++;
                    }
                }
                yield return new WaitForSeconds(Mathf.Max(3f - Wave * 0.2f, 1f));
            }

            // wait until this wave is cleared
            while (alive.Count > 0 && !gm.IsOver) yield return new WaitForSeconds(0.5f);
            gm.AddScore(Wave * 100);   // wave clear bonus
            if (HUD.Instance != null && !gm.IsOver) HUD.Instance.ShowBanner("WAVE " + Wave + " CLEARED!");
            yield return new WaitForSeconds(timeBetweenWaves);
        }
    }

    /// Spawn a bot in a direction around the player, 28-48 m away, on the NavMesh.
    bool SpawnOne(float angle, float speed, float fireRate, float damage, float health, float accuracy)
    {
        Vector3 playerPos = gm.Player != null ? gm.Player.transform.position : Vector3.zero;
        Vector3 pos = Vector3.zero;
        bool found = false;
        for (int tries = 0; tries < 10 && !found; tries++)
        {
            float a = (angle + Random.Range(-25f, 25f)) * Mathf.Deg2Rad;
            float dist = Random.Range(28f, 48f);
            Vector3 p = playerPos + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * dist;
            if (Mathf.Abs(p.x) < 95f && Mathf.Abs(p.z) < 95f && NavMesh.SamplePosition(p, out NavMeshHit hit, 5f, NavMesh.AllAreas))
            { pos = hit.position; found = true; }
        }
        if (!found && spawnPoints.Length > 0) { pos = spawnPoints[Random.Range(0, spawnPoints.Length)].position; found = true; }
        if (!found) return false;

        BotAI bot = gm.SpawnBot(gm.botPrefab, pos);
        if (bot == null) return false;
        bot.Configure(speed, fireRate, damage, health, accuracy);
        bot.huntPlayer = true;
        bot.statueLifeTime = 20f;   // statues sink after 20 s in Free Style
        bot.sightRange = 120f;
        bot.OnBotDied += b => { alive.Remove(b); WaveLeft--; };
        alive.Add(bot);
        return true;
    }

    IEnumerator PickupLoop()
    {
        while (!gm.IsOver)
        {
            yield return new WaitForSeconds(pickupInterval);
            if (pickupPrefabs.Length == 0 || gm.Player == null) continue;
            Vector3 p = gm.Player.transform.position + new Vector3(Random.Range(-15f, 15f), 0, Random.Range(-15f, 15f));
            if (NavMesh.SamplePosition(p, out var hit, 8f, NavMesh.AllAreas))
                Instantiate(pickupPrefabs[Random.Range(0, pickupPrefabs.Length)], hit.position + Vector3.up * 0.1f, Quaternion.identity);
        }
    }
}
