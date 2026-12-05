using UnityEngine;

/// Pause panel (Esc). Resume, Restart or go to Main Menu.
public class PauseMenu : MonoBehaviour
{
    public static PauseMenu Instance;
    public GameObject panel;

    void Awake() { Instance = this; if (panel) panel.SetActive(false); }

    public void Show(bool show) { if (panel) panel.SetActive(show); }

    public void Resume() { Click(); GameManager.Instance.TogglePause(); }
    public void Restart() { Click(); GameManager.Instance.Restart(); }
    public void MainMenu() { Click(); GameManager.Instance.GoToMainMenu(); }

    void Click() { if (AudioManager.Instance) AudioManager.Play(AudioManager.Instance.click); }
}
