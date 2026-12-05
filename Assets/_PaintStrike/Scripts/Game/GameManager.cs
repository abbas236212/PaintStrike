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

    public int Score { get; private set; }
    public int Kills { get; private set; }
    public float ElapsedTime { get; private set; }
    public bool IsPaused { get; private set; }
    public bool IsOver { get; private set; }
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
        else missionDirector.Begin(GameSession.Level);
    }

    void Update()
    {
        if (!IsOver && !IsPaused) ElapsedTime += Time.deltaTime;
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

        if (AudioManager.Instance != null) AudioManager.Play(win ? AudioManager.Instance.win : AudioManager.Instance.lose);
        if (HUD.Instance != null) HUD.Instance.ShowBanner(win ? "MISSION COMPLETE!" : (GameSession.Mode == GameMode.FreeStyle ? "GAME OVER" : "MISSION FAILED"));
        StartCoroutine(GoToGameOver());
    }

    IEnumerator GoToGameOver()
    {
        Time.timeScale = 0.4f;                     // slow motion finish
        yield return new WaitForSecondsRealtime(2.5f);
        Time.timeScale = 1f;
        LockCursor(false);
        SceneManager.LoadScene(GameSession.GameOverScene);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(GameSession.GameplayScene);
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        LockCursor(false);
        SceneManager.LoadScene(GameSession.MainMenuScene);
    }
}
