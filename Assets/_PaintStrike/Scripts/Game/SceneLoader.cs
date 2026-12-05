using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Loads scenes with a loading screen (progress bar + random tip).
/// The loading screen prefab lives in a Resources folder so it can be loaded from any scene.
/// Usage: SceneLoader.Load("Gameplay");
/// </summary>
public class SceneLoader : MonoBehaviour
{
    public Image progressFill;
    public Text tipText;
    public Text titleText;

    static readonly string[] tips =
    {
        "Press V to switch between first and third person.",
        "Hold RIGHT CLICK to aim. The sniper has a real scope!",
        "Press C to crouch behind low walls and containers.",
        "Press G to throw a paint grenade. Ammo boxes refill grenades.",
        "Shoot yellow paint barrels to splash groups of enemies.",
        "Headshots do double damage.",
        "Kill many enemies to unlock powers: Long Range, Speed and the rare Mega Damage.",
        "In Mission mode the flag only unlocks after every enemy is down.",
        "Use the minimap (top right) to find hidden enemies.",
        "Finish missions fast and with high health to earn 3 stars.",
    };

    public static void Load(string sceneName)
    {
        Time.timeScale = 1f;
        var prefab = Resources.Load<GameObject>("LoadingScreen");
        if (prefab == null) { SceneManager.LoadScene(sceneName); return; }
        var go = Instantiate(prefab);
        DontDestroyOnLoad(go);
        go.GetComponent<SceneLoader>().StartCoroutine(go.GetComponent<SceneLoader>().LoadRoutine(sceneName));
    }

    IEnumerator LoadRoutine(string sceneName)
    {
        if (tipText) tipText.text = "TIP: " + tips[Random.Range(0, tips.Length)];
        if (titleText) titleText.text = sceneName == GameSession.GameplayScene
            ? (GameSession.Mode == GameMode.FreeStyle ? "FREE STYLE" : "MISSION " + GameSession.Level)
            : "LOADING";
        if (progressFill) progressFill.fillAmount = 0f;
        yield return null;

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        op.allowSceneActivation = false;
        float shown = 0f;
        // show the screen for at least 1.2 s so the tip can be read
        while (op.progress < 0.9f || shown < 1f)
        {
            shown = Mathf.MoveTowards(shown, Mathf.Clamp01(op.progress / 0.9f), Time.unscaledDeltaTime / 1.2f);
            if (progressFill) progressFill.fillAmount = shown;
            yield return null;
        }
        op.allowSceneActivation = true;
        while (!op.isDone) yield return null;
        yield return new WaitForSecondsRealtime(0.15f);
        Destroy(gameObject);
    }
}
