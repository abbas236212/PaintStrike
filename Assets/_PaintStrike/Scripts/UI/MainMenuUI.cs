using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Main Menu: Play (Free Style / Mission), Level Select, Settings, How To Play, Quit.
/// Each "page" is a panel; only one is visible at a time.
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    [Header("Panels")]
    public GameObject mainPanel;
    public GameObject modePanel;
    public GameObject levelPanel;
    public GameObject settingsPanel;
    public GameObject howToPanel;

    [Header("Level select")]
    public Button[] levelButtons;      // 5 buttons
    public GameObject[] levelLocks;    // lock icons
    public Text highScoreText;

    [Header("Settings")]
    public Slider volumeSlider;
    public Slider sensitivitySlider;
    public Text graphicsText;

    static readonly string[] graphicsNames = { "LOW", "MEDIUM", "HIGH" };

    void Start()
    {
        Time.timeScale = 1f;
        GameManager.LockCursor(false);
        ShowPanel(mainPanel);

        if (highScoreText) highScoreText.text = "HIGH SCORE: " + GameSession.HighScore.ToString("N0");
        if (volumeSlider) { volumeSlider.value = GameSession.Volume; volumeSlider.onValueChanged.AddListener(v => GameSession.Volume = v); }
        if (sensitivitySlider) { sensitivitySlider.value = GameSession.Sensitivity; sensitivitySlider.onValueChanged.AddListener(v => GameSession.Sensitivity = v); }
        RefreshGraphics();
        RefreshLevels();
    }

    void ShowPanel(GameObject p)
    {
        foreach (var x in new[] { mainPanel, modePanel, levelPanel, settingsPanel, howToPanel })
            if (x) x.SetActive(x == p);
    }

    void Click() { if (AudioManager.Instance) AudioManager.Play(AudioManager.Instance.click); }

    // ---- button callbacks (wired in the Inspector) ----
    public void OpenPlay() { Click(); ShowPanel(modePanel); }
    public void OpenSettings() { Click(); ShowPanel(settingsPanel); }
    public void OpenHowTo() { Click(); ShowPanel(howToPanel); }
    public void Back() { Click(); ShowPanel(mainPanel); }
    public void OpenLevels() { Click(); RefreshLevels(); ShowPanel(levelPanel); }

    public void PlayFreeStyle()
    {
        Click();
        GameSession.Mode = GameMode.FreeStyle;
        SceneManager.LoadScene(GameSession.GameplayScene);
    }

    public void PlayLevel(int level)
    {
        if (level > GameSession.UnlockedLevel) return;
        Click();
        GameSession.Mode = GameMode.Mission;
        GameSession.Level = level;
        SceneManager.LoadScene(GameSession.GameplayScene);
    }

    void RefreshLevels()
    {
        for (int i = 0; i < levelButtons.Length; i++)
        {
            bool open = i + 1 <= GameSession.UnlockedLevel;
            levelButtons[i].interactable = open;
            if (i < levelLocks.Length && levelLocks[i]) levelLocks[i].SetActive(!open);
        }
    }

    public void CycleGraphics()
    {
        Click();
        GameSession.Graphics = (GameSession.Graphics + 1) % 3;
        RefreshGraphics();
    }

    void RefreshGraphics() { if (graphicsText) graphicsText.text = "GRAPHICS: " + graphicsNames[GameSession.Graphics]; }

    public void ResetProgress()
    {
        Click();
        GameSession.UnlockedLevel = 1;
        GameSession.HighScore = 0;
        if (highScoreText) highScoreText.text = "HIGH SCORE: 0";
        RefreshLevels();
    }

    public void Quit()
    {
        Click();
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
