using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// GameOver / Win scene. Shows the result of the last match
/// and buttons for Retry, Next Level and Main Menu.
/// </summary>
public class GameOverUI : MonoBehaviour
{
    public Text titleText;
    public Text reasonText;
    public Text statsText;
    public Image titleBackground;
    public Button nextButton;
    public Text retryLabel;
    public Text starsText;

    void Start()
    {
        Time.timeScale = 1f;
        GameManager.LockCursor(false);

        bool win = GameSession.LastWin;
        bool free = GameSession.Mode == GameMode.FreeStyle;
        bool lastLevel = GameSession.Level >= GameSession.MaxLevel;

        if (free) titleText.text = "GAME OVER";
        else if (win) titleText.text = lastLevel ? "YOU BEAT THE BOSS!" : "MISSION COMPLETE";
        else titleText.text = "MISSION FAILED";

        if (titleBackground) titleBackground.color = win ? new Color(.18f, .78f, .38f) : new Color(.95f, .3f, .25f);
        reasonText.text = GameSession.LastReason;

        int mins = Mathf.FloorToInt(GameSession.LastTime / 60f), secs = Mathf.FloorToInt(GameSession.LastTime % 60f);
        string stats = "SCORE   " + GameSession.LastScore.ToString("N0") + "\n" +
                       "KILLS   " + GameSession.LastKills + "\n" +
                       "TIME    " + mins + ":" + secs.ToString("00");
        if (free)
        {
            stats += "\nWAVE    " + GameSession.LastWave + "\nBEST    " + GameSession.HighScore.ToString("N0");
            if (GameSession.NewHighScore) stats += "\n\nNEW HIGH SCORE!";
        }
        else stats = "LEVEL   " + GameSession.Level + " / 5\n" + stats;
        statsText.text = stats;
        if (starsText)
            starsText.text = (!free && win) ? new string('★', GameSession.LastStars) + "<color=#00000033>" + new string('★', 3 - GameSession.LastStars) + "</color>" : "";

        // "Next Level" only after winning a mission that is not the last one
        if (nextButton) nextButton.gameObject.SetActive(!free && win && !lastLevel);
        if (retryLabel) retryLabel.text = free ? "PLAY AGAIN" : (win ? "REPLAY" : "RETRY");
    }

    void Click() { if (AudioManager.Instance) AudioManager.Play(AudioManager.Instance.click); }

    public void Retry() { Click(); SceneLoader.Load(GameSession.GameplayScene); }

    public void NextLevel()
    {
        Click();
        GameSession.Level = Mathf.Min(GameSession.Level + 1, GameSession.MaxLevel);
        SceneLoader.Load(GameSession.GameplayScene);
    }

    public void MainMenu() { Click(); SceneLoader.Load(GameSession.MainMenuScene); }
}
