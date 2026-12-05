using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// FREE STYLE mode: endless waves.
/// Every wave has more bots, and they move/shoot faster.
/// No timer - the game only ends when the player is eliminated.
/// </summary>
public class WaveSpawner : MonoBehaviour
{
    public Transform[] spawnPoints;          // edges of the map
    public float timeBetweenWaves = 5f;
    public int maxAliveBots = 12;            // performance limit (CCPC 1)
    public Pickup[] pickupPrefabs;
    public float pickupInterval = 18f;

    public int Wave { get; private set; }
    public int AliveBots => alive.Count;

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

            // ---- difficulty grows every wave ----
            int count = 2 + Mathf.RoundToInt(Wave * 1.5f);
            float speed = Mathf.Min(3.2f + Wave * 0.25f, 6.5f);
            float fireRate = Mathf.Min(1.0f + Wave * 0.25f, 4.5f);
            float damage = Mathf.Min(6f + Wave * 0.6f, 14f);
            float health = 60f + Wave * 10f;
            float accuracy = Mathf.Max(6f - Wave * 0.4f, 1.5f);

            for (int i = 0; i < count && !gm.IsOver; i++)
            {
                while (alive.Count >= maxAliveBots) yield return new WaitForSeconds(0.5f);
                SpawnOne(speed, fireRate, damage, health, accuracy);
                yield return new WaitForSeconds(Mathf.Max(1.2f - Wave * 0.08f, 0.3f));
            }

            // wait until this wave is cleared
            while (alive.Count > 0 && !gm.IsOver) yield return new WaitForSeconds(0.5f);
            gm.AddScore(Wave * 50);   // wave clear bonus
            yield return new WaitForSeconds(timeBetweenWaves);
        }
    }

    void SpawnOne(float speed, float fireRate, float damage, float health, float accuracy)
    {
        // pick a random spawn point that is not too close to the player
        Vector3 playerPos = gm.Player != null ? gm.Player.transform.position : Vector3.zero;
        Transform best = spawnPoints[Random.Range(0, spawnPoints.Length)];
        for (int tries = 0; tries < 8; tries++)
        {
            Transform p = spawnPoints[Random.Range(0, spawnPoints.Length)];
            if (Vector3.Distance(p.position, playerPos) > 25f) { best = p; break; }
        }
        Vector3 pos = best.position + new Vector3(Random.Range(-4f, 4f), 0, Random.Range(-4f, 4f));
        BotAI bot = gm.SpawnBot(gm.botPrefab, pos);
        if (bot == null) return;
        bot.Configure(speed, fireRate, damage, health, accuracy);
        bot.sightRange = 200f;                      // free style bots hunt you
        bot.OnBotDied += b => alive.Remove(b);
        alive.Add(bot);
    }

    IEnumerator PickupLoop()
    {
        while (!gm.IsOver)
        {
            yield return new WaitForSeconds(pickupInterval);
            if (pickupPrefabs.Length == 0 || gm.Player == null) continue;
            Vector3 p = gm.Player.transform.position + new Vector3(Random.Range(-18f, 18f), 0, Random.Range(-18f, 18f));
            if (UnityEngine.AI.NavMesh.SamplePosition(p, out var hit, 8f, UnityEngine.AI.NavMesh.AllAreas))
                Instantiate(pickupPrefabs[Random.Range(0, pickupPrefabs.Length)], hit.position + Vector3.up * 0.1f, Quaternion.identity);
        }
    }
}
