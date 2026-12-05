using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// In-game HUD: health bar, ammo, score, timer, wave, crosshair,
/// hit marker, damage flash, banners and the mission objective arrow.
/// </summary>
public class HUD : MonoBehaviour
{
    public static HUD Instance;

    [Header("Health / Ammo")]
    public Image healthFill;
    public Text healthText;
    public Text ammoText;
    public Text reserveText;

    [Header("Top bar")]
    public Text scoreText;
    public Text timerText;
    public Text modeText;
    public Text infoText;          // wave / bots left / objective

    [Header("Feedback")]
    public Image hitMarker;
    public Image damageVignette;
    public Text bannerText;
    public Animator bannerAnimator;
    public Text toastText;
    public Text viewHint;
    public Text powerText;
    public Text grenadeText;
    public Text streakText;
    public Animator streakAnimator;

    [Header("Victory")]
    public GameObject victoryPanel;
    public Text victoryTitle;
    public Text victorySubtitle;
    public Text victoryStars;

    [Header("Weapons / Aim")]
    public Text weaponText;
    public Text weaponSlotsText;
    public Image crosshair;
    public Image scopeOverlay;

    [Header("Minimap / Enemies")]
    public GameObject minimapPanel;
    public Text enemiesText;

    [Header("Boss")]
    public GameObject bossPanel;
    public Image bossFill;

    [Header("Objective")]
    public RectTransform objectiveArrow;
    public Text objectiveDistance;

    float hitTimer, damageTimer, toastTimer;

    void Awake() { Instance = this; }

    void Start()
    {
        if (hitMarker) hitMarker.enabled = false;
        if (toastText) toastText.text = "";
        if (bannerText) bannerText.text = "";
        if (streakText) streakText.text = "";
        if (victoryPanel) victoryPanel.SetActive(false);
        if (modeText) modeText.text = GameSession.Mode == GameMode.FreeStyle ? "FREE STYLE" : "MISSION  " + GameSession.Level + "/5";
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.Player == null) return;
        var player = gm.Player;

        // health
        float hp = player.Health.Current;
        if (healthFill) healthFill.fillAmount = Mathf.Lerp(healthFill.fillAmount, player.Health.Percent, 12f * Time.unscaledDeltaTime);
        if (healthFill) healthFill.color = Color.Lerp(new Color(1f, .25f, .2f), new Color(.25f, .9f, .4f), player.Health.Percent);
        if (healthText) healthText.text = Mathf.CeilToInt(hp).ToString();

        // ammo
        var gun = player.gun;
        if (ammoText) ammoText.text = gun.IsReloading ? "..." : gun.AmmoInMag.ToString();
        if (reserveText) reserveText.text = gun.IsReloading ? "RELOADING" : "/ " + gun.ReserveAmmo;
        if (weaponText) weaponText.text = gun.Current.name;
        if (weaponSlotsText)
        {
            string slots = "";
            for (int i = 0; i < gun.weapons.Length; i++)
                slots += (i == gun.CurrentIndex ? "<color=#FF9A3C>" : "<color=#FFFFFF88>") + (i + 1) + " " + gun.weapons[i].name + "</color>   ";
            weaponSlotsText.text = slots;
        }

        // sniper scope overlay while zoomed
        bool scoped = gm.cameraRig.IsZoomed && gun.Current.zoomFov < 25f;
        if (scopeOverlay) scopeOverlay.gameObject.SetActive(scoped);
        if (crosshair) crosshair.enabled = !scoped;

        // score + timer
        if (scoreText) scoreText.text = gm.Score.ToString("N0");
        if (GameSession.Mode == GameMode.Mission && gm.missionDirector.Current != null)
        {
            float t = gm.missionDirector.TimeLeft;
            if (timerText)
            {
                timerText.text = Mathf.FloorToInt(t / 60f) + ":" + Mathf.FloorToInt(t % 60f).ToString("00");
                timerText.color = t < 15f ? new Color(1f, .3f, .25f) : Color.white;
            }
            UpdateObjective(gm);
            var md = gm.missionDirector;
            if (enemiesText) enemiesText.text = "ENEMIES  " + md.EnemiesKilled + " / " + md.TotalEnemies + "   •   LEFT " + md.EnemiesLeft;
        }
        else
        {
            float t = gm.ElapsedTime;
            if (timerText) timerText.text = Mathf.FloorToInt(t / 60f) + ":" + Mathf.FloorToInt(t % 60f).ToString("00");
            var ws = gm.waveSpawner;
            if (infoText) infoText.text = "WAVE " + ws.Wave + "   •   BEST " + GameSession.HighScore.ToString("N0");
            if (enemiesText) enemiesText.text = "WAVE " + ws.Wave + "  ENEMIES LEFT  " + Mathf.Max(ws.WaveLeft, 0) + " / " + ws.WaveTotal + "   •   KILLS " + gm.Kills;
            if (objectiveArrow) objectiveArrow.gameObject.SetActive(false);
        }

        // boss health bar (Level 5)
        var boss = gm.missionDirector != null ? gm.missionDirector.Boss : null;
        bool showBoss = boss != null && !boss.GetComponent<Health>().IsDead;
        if (bossPanel) bossPanel.SetActive(showBoss);
        if (showBoss && bossFill) bossFill.fillAmount = boss.GetComponent<Health>().Percent;

        if (powerText)
            powerText.text = player.ActivePower != PlayerController.Power.None ? "POWER: " + player.PowerName + "   " + Mathf.CeilToInt(player.PowerTimeLeft) + "s" : "";
        if (grenadeText) grenadeText.text = "G  GRENADES x" + player.grenades;

        if (viewHint) viewHint.text = "[V] " + (gm.cameraRig.firstPerson ? "THIRD PERSON" : "FIRST PERSON");

        // timers for feedback
        hitTimer -= Time.unscaledDeltaTime;
        if (hitMarker) hitMarker.enabled = hitTimer > 0f;
        damageTimer -= Time.unscaledDeltaTime;
        if (damageVignette) damageVignette.color = new Color(1f, 0.1f, 0.1f, Mathf.Clamp01(damageTimer) * 0.7f + (1f - player.Health.Percent) * 0.25f);
        streakTimer -= Time.unscaledDeltaTime;
        if (streakText && streakTimer <= 0f) streakText.text = "";
        toastTimer -= Time.unscaledDeltaTime;
        if (toastText && toastTimer <= 0f) toastText.text = "";
    }

    void UpdateObjective(GameManager gm)
    {
        var md = gm.missionDirector;
        Vector3 dest = md.Current.destination;
        Vector3 toDest = dest - gm.Player.transform.position;
        float dist = new Vector2(toDest.x, toDest.z).magnitude;
        bool locked = md.ActiveDestination != null && md.ActiveDestination.Locked;
        if (infoText) infoText.text = locked ? (md.Boss != null && md.EnemiesLeft == 1 ? "DEFEAT THE BOSS!" : "ELIMINATE ALL ENEMIES") : "REACH THE GREEN FLAG";
        if (objectiveArrow)
        {
            objectiveArrow.gameObject.SetActive(true);
            // rotate arrow: angle between camera forward and the destination
            Vector3 camF = gm.cameraRig.transform.forward; camF.y = 0;
            float angle = Vector3.SignedAngle(camF, new Vector3(toDest.x, 0, toDest.z), Vector3.up);
            objectiveArrow.localEulerAngles = new Vector3(0, 0, -angle);
        }
        if (objectiveDistance) objectiveDistance.text = Mathf.RoundToInt(dist) + " m";
    }

    public void ShowHitMarker() { hitTimer = 0.15f; }

    float streakTimer;
    public void ShowStreak(string msg)
    {
        if (!streakText) return;
        streakText.text = msg;
        streakTimer = 1.6f;
        if (streakAnimator) streakAnimator.Play("BannerPop", 0, 0f);
    }

    public void ShowVictory(string title, string subtitle, int stars)
    {
        if (!victoryPanel) return;
        victoryPanel.SetActive(true);
        victoryTitle.text = title;
        victorySubtitle.text = subtitle;
        victoryStars.text = new string('★', stars) + "<color=#FFFFFF55>" + new string('★', 3 - stars) + "</color>";
        if (bannerText) bannerText.text = "";
    }
    public void DamageFlash() { damageTimer = 0.6f; }

    public void ShowToast(string msg)
    {
        if (!toastText) return;
        toastText.text = msg;
        toastTimer = 1.6f;
    }

    public void ShowBanner(string msg)
    {
        if (!bannerText) return;
        StopAllCoroutines();
        StartCoroutine(BannerRoutine(msg));
    }

    IEnumerator BannerRoutine(string msg)
    {
        bannerText.text = msg;
        if (bannerAnimator) bannerAnimator.Play("BannerPop", 0, 0f);
        yield return new WaitForSecondsRealtime(2.2f);
        bannerText.text = "";
    }
}
