using UnityEngine;

// Which game mode the player picked in the main menu.
public enum GameMode { FreeStyle, Mission }

// Which side a character / paintball belongs to (stops friendly fire).
public enum Team { Player, Enemy, Neutral }

/// <summary>
/// GameSession keeps data that must survive scene changes
/// (selected mode, level, last result) and saves progress with PlayerPrefs.
/// It is a static class, so no GameObject is needed.
/// </summary>
public static class GameSession
{
    // Scene names (must match the scenes in Build Profiles)
    public const string MainMenuScene = "MainMenu";
    public const string GameplayScene = "Gameplay";
    public const string GameOverScene = "GameOver";
    public const int MaxLevel = 5;

    // Selected by the main menu
    public static GameMode Mode = GameMode.FreeStyle;
    public static int Level = 1;

    // Filled by GameManager when a match ends (shown on the GameOver scene)
    public static bool LastWin;
    public static string LastReason = "";
    public static int LastScore;
    public static int LastKills;
    public static int LastWave;
    public static float LastTime;
    public static bool NewHighScore;

    // ----- Saved data (PlayerPrefs) -----
    public static int UnlockedLevel
    {
        get => PlayerPrefs.GetInt("PS_UnlockedLevel", 1);
        set { PlayerPrefs.SetInt("PS_UnlockedLevel", Mathf.Clamp(value, 1, MaxLevel)); PlayerPrefs.Save(); }
    }

    public static int HighScore
    {
        get => PlayerPrefs.GetInt("PS_HighScore", 0);
        set { PlayerPrefs.SetInt("PS_HighScore", value); PlayerPrefs.Save(); }
    }

    public static float Volume
    {
        get => PlayerPrefs.GetFloat("PS_Volume", 0.8f);
        set { PlayerPrefs.SetFloat("PS_Volume", value); AudioListener.volume = value; }
    }

    public static float Sensitivity
    {
        get => PlayerPrefs.GetFloat("PS_Sensitivity", 1f);
        set => PlayerPrefs.SetFloat("PS_Sensitivity", value);
    }

    public static int LastStars;

    // 0 = Easy, 1 = Normal, 2 = Hard  (changes enemy damage and health)
    public static int Difficulty
    {
        get => PlayerPrefs.GetInt("PS_Difficulty", 1);
        set => PlayerPrefs.SetInt("PS_Difficulty", Mathf.Clamp(value, 0, 2));
    }
    public static float EnemyDamageMultiplier => Difficulty == 0 ? 0.6f : (Difficulty == 1 ? 1f : 1.4f);
    public static float EnemyHealthMultiplier => Difficulty == 0 ? 0.8f : (Difficulty == 1 ? 1f : 1.25f);

    public static string PlayerName
    {
        get => PlayerPrefs.GetString("PS_PlayerName", "PLAYER");
        set => PlayerPrefs.SetString("PS_PlayerName", string.IsNullOrWhiteSpace(value) ? "PLAYER" : value.Trim().ToUpper());
    }

    // best stars (0-3) for each mission level
    public static int GetStars(int level) => PlayerPrefs.GetInt("PS_Stars_" + level, 0);
    public static void SaveStars(int level, int stars)
    {
        if (stars > GetStars(level)) { PlayerPrefs.SetInt("PS_Stars_" + level, stars); PlayerPrefs.Save(); }
    }

    // 0 = Low, 1 = Medium, 2 = High  (performance vs graphics, CCPC 1)
    public static int Graphics
    {
        get => PlayerPrefs.GetInt("PS_Graphics", 2);
        set { PlayerPrefs.SetInt("PS_Graphics", value); ApplyGraphics(); }
    }

    /// Applies the saved graphics level: quality preset + shadow distance.
    public static void ApplyGraphics()
    {
        int g = PlayerPrefs.GetInt("PS_Graphics", 2);
        int count = QualitySettings.names.Length;
        // map Low/Medium/High onto the available quality presets
        int q = g == 0 ? 0 : (g == 1 ? count / 2 : count - 1);
        QualitySettings.SetQualityLevel(q, true);
        QualitySettings.shadowDistance = g == 0 ? 25f : (g == 1 ? 60f : 110f);
        AudioListener.volume = Volume;
    }
}
