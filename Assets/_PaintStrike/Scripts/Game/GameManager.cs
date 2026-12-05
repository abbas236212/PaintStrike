using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>
/// The "brain" of the Gameplay scene:
/// spawns the player, starts Free Style or Mission, keeps score/time,
/// handles pause, and ends the match (win / lose) -> loads the GameOver scene.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Prefabs & scene objects")]
    public PlayerController playerPrefab;
    public CameraRig cameraRig;
    public Transform freeStyleSpawn;
    public WaveSpawner waveSpawner;
    public MissionDirector missionDirector;

    [Header("Bots")]
    public BotAI botPrefab;
    public BotAI bossPrefab;

    [Header("Victory")]
    public GameObject confettiPrefab;     // paint fireworks when a mission is won

    public int Score { get; private set; }
    public int Kills { get; private set; }
    public float ElapsedTime { get; private set; }
    public bool IsPaused { get; private set; }
    public bool IsOver { get; private set; }
    int streak;
    float lastKillTime = -10f;
    public PlayerController Player { get; private set; }

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        // paintballs should not hit other paintballs
        int pb = LayerMask.NameToLayer("Paintball");
        if (pb >= 0) Physics.IgnoreLayerCollision(pb, pb, true);
        SplatDecal.MaxSplats = GameSession.Graphics == 0 ? 40 : (GameSession.Graphics == 1 ? 80 : 150);
    }

    void Start()
    {
        // choose where the player starts
        Vector3 spawnPos = freeStyleSpawn.position;
        Quaternion spawnRot = freeStyleSpawn.rotation;
        if (GameSession.Mode == GameMode.Mission)
        {
            var lvl = missionDirector.GetLevel(GameSession.Level);
            spawnPos = lvl.start;
            spawnRot = Quaternion.LookRotation(Flat(lvl.destination - lvl.start));
        }

        Player = Instantiate(playerPrefab, spawnPos, spawnRot);
        Player.cameraRig = cameraRig;
        cameraRig.Attach(Player);

        LockCursor(true);

        if (GameSession.Mode == GameMode.FreeStyle) waveSpawner.Begin();
        else StartCoroutine(MissionIntro());
    }

    void Update()
    {
        if (!IsOver && !IsPaused) ElapsedTime += Time.deltaTime;
    }

    /// Mission start: 3-second camera fly-over from the flag down to the player.
    IEnumerator MissionIntro()
    {
        var lvl = missionDirector.GetLevel(GameSession.Level);
        if (HUD.Instance != null) HUD.Instance.ShowBanner(lvl.name.ToUpper());
        yield return cameraRig.PlayIntro(lvl.destination, 3f);
        missionDirector.Begin(GameSession.Level);
    }

    static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude < 0.01f ? Vector3.forward : v; }

    // ---------------- Bots ----------------
    /// Spawns a bot on the NavMesh close to the given position.
    public BotAI SpawnBot(BotAI prefab, Vector3 nearPosition)
    {
        if (!NavMesh.SamplePosition(nearPosition, out NavMeshHit hit, 10f, NavMesh.AllAreas)) return null;
        Vector3 look = Flat(Player != null ? Player.transform.position - hit.position : Vector3.forward);
        return Instantiate(prefab, hit.position, Quaternion.LookRotation(look));
    }

    public void OnBotKilled(BotAI bot)
    {
        Kills++;
        AddScore(bot.scoreValue);
        Player.OnKill(Kills);

        // kill streak: kills less than 4 seconds apart
        streak = Time.time - lastKillTime < 4f ? streak + 1 : 1;
        lastKillTime = Time.time;
        string[] names = { "", "", "DOUBLE KILL!", "TRIPLE KILL!", "MULTI KILL!", "RAMPAGE!", "UNSTOPPABLE!" };
        if (streak >= 2)
        {
            if (HUD.Instance != null) HUD.Instance.ShowStreak(names[Mathf.Min(streak, names.Length - 1)]);
            if (AudioManager.Instance != null) AudioManager.Play(AudioManager.Instance.streak, 0.8f);
            AddScore(50 * streak);
        }
        if (HUD.Instance != null) HUD.Instance.ShowToast(bot.isBoss ? "BOSS ELIMINATED  +" + bot.scoreValue : "ELIMINATED  +" + bot.scoreValue);
    }

    public void AddScore(int amount) { if (!IsOver) Score += amount; }

    // ---------------- Pause ----------------
    public void TogglePause()
    {
        if (IsOver) return;
        IsPaused = !IsPaused;
        Time.timeScale = IsPaused ? 0f : 1f;
        LockCursor(!IsPaused);
        if (PauseMenu.Instance != null) PauseMenu.Instance.Show(IsPaused);
    }

    public static void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    // ---------------- End of match ----------------
    public void EndGame(bool win, string reason)
    {
        if (IsOver) return;
        IsOver = true;

        GameSession.LastWin = win;
        GameSession.LastReason = reason;
        GameSession.LastScore = Score;
        GameSession.LastKills = Kills;
        GameSession.LastTime = ElapsedTime;
        GameSession.LastWave = waveSpawner != null ? waveSpawner.Wave : 0;
        GameSession.NewHighScore = false;

        if (GameSession.Mode == GameMode.FreeStyle && Score > GameSession.HighScore)
        {
            GameSession.HighScore = Score;
            GameSession.NewHighScore = true;
        }
        if (GameSession.Mode == GameMode.Mission && win && GameSession.Level >= GameSession.UnlockedLevel)
            GameSession.UnlockedLevel = GameSession.Level + 1;
        if (GameSession.Mode == GameMode.FreeStyle && Score > 0)
            Leaderboard.Add(GameSession.PlayerName, Score, GameSession.LastWave);

        // mission stars: fast + healthy = 3 stars
        GameSession.LastStars = 0;
        if (GameSession.Mode == GameMode.Mission && win)
        {
            float timeLeft = missionDirector.TimeLeft / missionDirector.Current.timeLimit;
            float hp = Player.Health.Percent;
            GameSession.LastStars = 1 + (timeLeft > 0.35f ? 1 : 0) + (hp > 0.5f ? 1 : 0);
            GameSession.SaveStars(GameSession.Level, GameSession.LastStars);
        }

        if (win) { StartCoroutine(VictorySequence()); return; }
        if (AudioManager.Instance != null) AudioManager.Play(AudioManager.Instance.lose);
        if (HUD.Instance != null) HUD.Instance.ShowBanner(GameSession.Mode == GameMode.FreeStyle ? "GAME OVER" : "MISSION FAILED");
        StartCoroutine(GoToGameOver());
    }

    /// Win celebration: slow motion, camera circles the player, paint fireworks, "PAINT CHAMPION!"
    IEnumerator VictorySequence()
    {
        Time.timeScale = 0.6f;
        cameraRig.StartVictoryOrbit();
        if (AudioManager.Instance != null) AudioManager.Play(AudioManager.Instance.victory);
        if (HUD.Instance != null) HUD.Instance.ShowVictory("PAINT CHAMPION!", "MISSION " + GameSession.Level + " COMPLETE", GameSession.LastStars);
        Color[] colors = { new Color(1f, 0.3f, 0.3f), new Color(0.2f, 0.6f, 1f), new Color(1f, 0.85f, 0.1f), new Color(0.3f, 1f, 0.4f), new Color(1f, 0.4f, 0.9f) };
        for (int i = 0; i < 10 && confettiPrefab != null; i++)
        {
            Vector3 p = Player.transform.position + new Vector3(Random.Range(-5f, 5f), Random.Range(3f, 7f), Random.Range(-5f, 5f));
            var fx = Instantiate(confettiPrefab, p, Quaternion.identity);
            var ps = fx.GetComponent<ParticleSystem>();
            if (ps != null) { var main = ps.main; main.startColor = colors[i % colors.Length]; }
            Destroy(fx, 3f);
            yield return new WaitForSecondsRealtime(0.35f);
        }
        yield return new WaitForSecondsRealtime(1.5f);
        Time.timeScale = 1f;
        LockCursor(false);
        SceneLoader.Load(GameSession.GameOverScene);
    }

    IEnumerator GoToGameOver()
    {
        Time.timeScale = 0.4f;                     // slow motion finish
        yield return new WaitForSecondsRealtime(2.5f);
        Time.timeScale = 1f;
        LockCursor(false);
        SceneLoader.Load(GameSession.GameOverScene);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneLoader.Load(GameSession.GameplayScene);
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        LockCursor(false);
        SceneLoader.Load(GameSession.MainMenuScene);
    }
}
