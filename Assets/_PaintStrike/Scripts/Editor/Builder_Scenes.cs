#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Builds the 3 scenes: MainMenu, Gameplay, GameOver (+ adds them to Build Profiles).
/// </summary>
public static partial class PaintStrikeBuilder
{
    static RenderTexture minimapTexture;
    static string ScenePath(string n) => Root + "/Scenes/" + n + ".unity";

    static void BuildScenes()
    {
        LoadFonts();
        BuildLoadingScreen();
        BeginMeshes();
        EditorUtility.DisplayProgressBar("Paint Strike", "Gameplay scene (map + NavMesh)...", 0.6f);
        BuildGameplayScene();
        EditorUtility.DisplayProgressBar("Paint Strike", "Main Menu scene...", 0.8f);
        BuildMainMenuScene();
        EditorUtility.DisplayProgressBar("Paint Strike", "Game Over scene...", 0.9f);
        BuildGameOverScene();
        AssetDatabase.SaveAssets();

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath("MainMenu"), true),
            new EditorBuildSettingsScene(ScenePath("Gameplay"), true),
            new EditorBuildSettingsScene(ScenePath("GameOver"), true),
        };
        EditorSceneManager.OpenScene(ScenePath("MainMenu"));
    }

    // ------------------------------------------------------------------ LOADING SCREEN (Resources)
    static void BuildLoadingScreen()
    {
        EnsureFolder(Root + "/Resources");
        var canvas = MakeCanvas("LoadingScreen", 100);
        var loader = canvas.gameObject.AddComponent<SceneLoader>();
        Transform c = canvas.transform;
        var bg = Stretch("Background", c).gameObject.AddComponent<Image>();
        bg.color = new Color(0.1f, 0.13f, 0.19f); bg.raycastTarget = true;
        Img("Splat1", c, new Vector2(0.15f, 0.75f), Vector2.zero, new Vector2(420, 420), new Color(1f, 0.48f, 0.1f, 0.85f), "splat_big");
        Img("Splat2", c, new Vector2(0.85f, 0.3f), Vector2.zero, new Vector2(380, 380), new Color(0.12f, 0.6f, 1f, 0.85f), "splat_big");
        Img("Splat3", c, new Vector2(0.75f, 0.85f), Vector2.zero, new Vector2(220, 220), new Color(0.2f, 0.85f, 0.4f, 0.8f), "splat_big");
        Txt("Logo", c, "PAINT STRIKE", FontKind.Title, 110, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(1600, 150), true);
        loader.titleText = Txt("Title", c, "LOADING", FontKind.Title, 46, new Color(1f, 0.6f, 0.2f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200, 70), true);
        Img("Bar_BG", c, new Vector2(0.5f, 0.38f), Vector2.zero, new Vector2(900, 26), new Color(1, 1, 1, 0.15f), "button_round");
        var fill = Img("Bar_Fill", c, new Vector2(0.5f, 0.38f), Vector2.zero, new Vector2(900, 26), new Color(1f, 0.55f, 0.15f), "white");
        fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillAmount = 0f;
        loader.progressFill = fill;
        loader.tipText = Txt("Tip", c, "", FontKind.Bold, 30, new Color(1, 1, 1, 0.85f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.28f), Vector2.zero, new Vector2(1400, 90));
        PrefabUtility.SaveAsPrefabAsset(canvas.gameObject, Root + "/Resources/LoadingScreen.prefab");
        Object.DestroyImmediate(canvas.gameObject);
    }

    // ------------------------------------------------------------------ COMMON
    static void MakeLighting()
    {
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.55f;
        sun.color = new Color(1f, 0.95f, 0.86f);
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.7f;
        sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);

        RenderSettings.skybox = M("Sky");
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.78f, 0.85f, 0.97f);
        RenderSettings.ambientEquatorColor = new Color(0.7f, 0.72f, 0.74f);
        RenderSettings.ambientGroundColor = new Color(0.52f, 0.49f, 0.44f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.8f, 0.87f, 0.95f);
        RenderSettings.fogStartDistance = 90f;
        RenderSettings.fogEndDistance = 330f;
    }

    static VolumeProfile postProfile;
    static void MakeVolume()
    {
        string p = Root + "/Materials/PostFX.asset";
        if (postProfile == null) postProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(p);
        if (postProfile == null)
        {
            postProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(postProfile, p);
            var bloom = postProfile.Add<Bloom>(true); bloom.intensity.Override(0.35f); bloom.threshold.Override(1.05f);
            var ca = postProfile.Add<ColorAdjustments>(true); ca.saturation.Override(14f); ca.contrast.Override(8f); ca.postExposure.Override(0.1f);
            var tm = postProfile.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.Neutral);
            var vg = postProfile.Add<Vignette>(true); vg.intensity.Override(0.16f);
            foreach (var c in postProfile.components) AssetDatabase.AddObjectToAsset(c, postProfile);
            AssetDatabase.SaveAssets();
        }
        var v = new GameObject("PostProcess Volume").AddComponent<Volume>();
        v.isGlobal = true;
        v.sharedProfile = postProfile;
    }

    static Camera MakeCamera(Vector3 pos, Quaternion rot)
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        go.transform.SetPositionAndRotation(pos, rot);
        var cam = go.AddComponent<Camera>();
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 450f;
        cam.fieldOfView = 60f;
        go.AddComponent<AudioListener>();
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        return cam;
    }

    static AudioClip Clip(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/" + n + ".wav");

    static void MakeAudio(bool music)
    {
        var a = new GameObject("Audio Manager").AddComponent<AudioManager>();
        a.shoot = Clip("shoot"); a.splat = Clip("splat"); a.hurt = Clip("hurt"); a.pickup = Clip("pickup");
        a.reload = Clip("reload"); a.click = Clip("click"); a.explode = Clip("explode"); a.waveStart = Clip("wave");
        a.win = Clip("win"); a.lose = Clip("lose");
        a.footstep = Clip("footstep"); a.switchWeapon = Clip("switch");
        a.hitConfirm = Clip("hit"); a.headshot = Clip("headshot"); a.streak = Clip("streak");
        a.grenadeThrow = Clip("throw"); a.victory = Clip("victory");
        a.ambient = Clip("ambient");
        a.music = music ? Clip("music") : null;
        a.musicVolume = 0.22f;
    }

    // ------------------------------------------------------------------ GAMEPLAY
    static void BuildGameplayScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        MakeLighting();
        MakeVolume();
        BuildMap(true);

        // exploding paint barrels (interactive objects)
        var barrelPrefab = LoadPrefabGO("Paint_Barrel");
        var barrels = new GameObject("Paint_Barrels").transform;
        foreach (var p in BarrelSpots())
        {
            var b = (GameObject)PrefabUtility.InstantiatePrefab(barrelPrefab, barrels);
            b.transform.position = p;
        }

        // fixed health / ammo boxes around the map (respawn 30 s after being taken)
        var boxes = new GameObject("Map_Pickups").transform;
        var healthPrefab = LoadPrefabGO("Pickup_Health");
        var ammoPrefab = LoadPrefabGO("Pickup_Ammo");
        var rr = new System.Random(55);
        int placed = 0;
        for (int i = 0; i < 200 && placed < 10; i++)
        {
            Vector3 p = new Vector3((float)rr.NextDouble() * 180f - 90f, 0f, (float)rr.NextDouble() * 180f - 90f);
            if (!UnityEngine.AI.NavMesh.SamplePosition(p, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas) || hit.position.y > 0.5f) continue;
            bool isHealth = placed % 3 != 2;   // 2 health : 1 ammo
            var box = (GameObject)PrefabUtility.InstantiatePrefab(isHealth ? healthPrefab : ammoPrefab, boxes);
            box.transform.position = hit.position + Vector3.up * 0.05f;
            var pk = box.GetComponent<Pickup>();
            pk.lifeTime = 0f; pk.respawnTime = 45f;
            placed++;
        }

        // camera with third/first person rig
        var cam = MakeCamera(new Vector3(0, 3, -10), Quaternion.identity);
        var rig = cam.gameObject.AddComponent<CameraRig>();
        rig.collisionMask = ~LayerMask.GetMask("Player", "Enemy", "Paintball", "Ignore Raycast");
        rig.aimMask = ~LayerMask.GetMask("Player", "Paintball", "Ignore Raycast");
        cam.cullingMask = ~LayerMask.GetMask("Minimap");
        // first-person models: one per weapon (Marker, Shotgun, Sniper)
        var fp = new GameObject("FP_Guns");
        fp.transform.SetParent(cam.transform, false);
        fp.transform.localPosition = new Vector3(0.17f, -0.16f, 0.36f);
        string[] fpAccents = { "Gun_Blue", "Gun_Orange", "Barrel" };
        rig.fpWeaponModels = new GameObject[3];
        rig.fpMuzzles = new Transform[3];
        for (int i = 0; i < 3; i++)
        {
            var g = GunModel(fp.transform, fpAccents[i], 0.55f, i);
            rig.fpWeaponModels[i] = g.model;
            rig.fpMuzzles[i] = g.muzzle;
            g.model.SetActive(false);
        }
        foreach (var r in fp.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;

        // minimap: top-down camera rendering into a texture shown on the HUD
        var rtPath = Root + "/Materials/MinimapRT.renderTexture";
        var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(rtPath);
        if (rt == null) { rt = new RenderTexture(320, 320, 16); AssetDatabase.CreateAsset(rt, rtPath); }
        var mmGO = new GameObject("Minimap Camera");
        mmGO.transform.SetPositionAndRotation(new Vector3(0, 120, 0), Quaternion.Euler(90, 0, 0));
        var mm = mmGO.AddComponent<Camera>();
        mm.orthographic = true; mm.orthographicSize = 55f;
        mm.nearClipPlane = 1f; mm.farClipPlane = 200f;
        mm.clearFlags = CameraClearFlags.SolidColor; mm.backgroundColor = new Color(0.55f, 0.62f, 0.68f);
        mm.cullingMask = ~LayerMask.GetMask("Player", "Enemy", "Paintball");
        mm.targetTexture = rt;
        var mmData = mm.GetUniversalAdditionalCameraData(); mmData.renderPostProcessing = false; mmData.renderShadows = false;
        mmGO.AddComponent<MinimapCamera>();
        minimapTexture = rt;

        // spawn markers
        var fs = new GameObject("FreeStyle_Spawn").transform;
        fs.position = FreeStyleSpawn;
        var spRoot = new GameObject("Bot_SpawnPoints").transform;
        var spawns = new List<Transform>();
        foreach (var p in BotSpawnPoints)
        {
            var t = new GameObject("SpawnPoint").transform; t.SetParent(spRoot); t.position = p; spawns.Add(t);
        }

        // game systems
        var sys = new GameObject("Game Systems");
        var gm = sys.AddComponent<GameManager>();
        var ws = sys.AddComponent<WaveSpawner>();
        var md = sys.AddComponent<MissionDirector>();
        gm.playerPrefab = LoadPrefab<PlayerController>("Player");
        gm.botPrefab = LoadPrefab<BotAI>("Bot");
        gm.bossPrefab = LoadPrefab<BotAI>("Boss");
        gm.confettiPrefab = LoadPrefabGO("FX_Confetti");
        gm.cameraRig = rig; gm.freeStyleSpawn = fs; gm.waveSpawner = ws; gm.missionDirector = md;
        var pickups = new[] { LoadPrefab<Pickup>("Pickup_Health"), LoadPrefab<Pickup>("Pickup_Ammo") };
        ws.spawnPoints = spawns.ToArray();
        ws.pickupPrefabs = new[] { LoadPrefab<Pickup>("Pickup_Ammo") };
        ws.pickupInterval = 25f;
        md.destinationPrefab = LoadPrefab<Destination>("Destination");
        md.pickupPrefabs = pickups;

        string[] names = { "Level 1 - Container Yard", "Level 2 - Construction Site", "Level 3 - Brick Town", "Level 4 - Port To Town", "Level 5 - Boss Fight" };
        float[] times = { 120, 150, 170, 200, 240 };
        int[] bots = { 5, 7, 9, 11, 12 };
        int[] guards = { 1, 2, 2, 3, 3 };
        md.levels = new MissionDirector.LevelData[5];
        for (int i = 0; i < 5; i++)
            md.levels[i] = new MissionDirector.LevelData
            {
                name = names[i], start = LevelStarts[i], destination = LevelDestinations[i], timeLimit = times[i],
                botCount = bots[i], guards = guards[i], botSpeed = 3.2f + i * 0.2f, botFireRate = 1.4f + i * 0.2f, hasBoss = i == 4
            };

        MakeAudio(true);
        BuildHUD();
        BuildPauseMenu();
        MakeEventSystem();
        EditorSceneManager.SaveScene(scene, ScenePath("Gameplay"));
    }

    static Image Pill(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        => Img(name, parent, anchor, pos, size, DarkGlass, "panel_round");

    static void BuildHUD()
    {
        var canvas = MakeCanvas("HUD Canvas", 0);
        var hud = canvas.gameObject.AddComponent<HUD>();
        Transform c = canvas.transform;

        // damage vignette (full screen)
        var vig = Stretch("Damage_Vignette", c).gameObject.AddComponent<Image>();
        vig.sprite = Spr("vignette"); vig.color = new Color(1, 0.1f, 0.1f, 0); vig.raycastTarget = false;
        hud.damageVignette = vig;

        // crosshair + hit marker
        hud.crosshair = Img("Crosshair", c, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46, 46), Color.white, "crosshair");
        hud.hitMarker = Img("HitMarker", c, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56, 56), new Color(1f, 0.35f, 0.3f), "hitmarker");

        // top-left: mode + info
        var tl = Pill("Mode_Panel", c, new Vector2(0, 1), new Vector2(260, -62), new Vector2(480, 92));
        hud.modeText = Txt("Mode", tl.transform, "FREE STYLE", FontKind.Title, 30, Orange, TextAnchor.UpperLeft, new Vector2(0.5f, 0.5f), new Vector2(0, -6), new Vector2(440, 80));
        hud.infoText = Txt("Info", tl.transform, "", FontKind.Bold, 24, Color.white, TextAnchor.LowerLeft, new Vector2(0.5f, 0.5f), new Vector2(0, -4), new Vector2(440, 76));

        // top-centre: timer + objective arrow
        var tc = Pill("Timer_Panel", c, new Vector2(0.5f, 1), new Vector2(0, -56), new Vector2(240, 82));
        Img("Clock_Icon", tc.transform, new Vector2(0, 0.5f), new Vector2(42, 0), new Vector2(40, 40), Color.white, "icon_clock");
        hud.timerText = Txt("Timer", tc.transform, "0:00", FontKind.Title, 44, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(22, 0), new Vector2(170, 80));
        var arrow = Img("Objective_Arrow", c, new Vector2(0.5f, 1), new Vector2(0, -132), new Vector2(46, 46), Green, "icon_arrow");
        hud.objectiveArrow = arrow.rectTransform;
        hud.objectiveDistance = Txt("Objective_Distance", c, "", FontKind.Bold, 26, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -176), new Vector2(200, 40), true);

        // top-right: score
        var tr = Pill("Score_Panel", c, new Vector2(1, 1), new Vector2(-200, -62), new Vector2(340, 92));
        Img("Target_Icon", tr.transform, new Vector2(0, 0.5f), new Vector2(48, 0), new Vector2(48, 48), Blue, "icon_target");
        Txt("Score_Label", tr.transform, "SCORE", FontKind.Bold, 22, new Color(1, 1, 1, 0.7f), TextAnchor.UpperLeft, new Vector2(0.5f, 0.5f), new Vector2(40, -8), new Vector2(220, 80));
        hud.scoreText = Txt("Score", tr.transform, "0", FontKind.Title, 40, Color.white, TextAnchor.LowerLeft, new Vector2(0.5f, 0.5f), new Vector2(40, -4), new Vector2(220, 76));

        // bottom-left: health bar
        var bl = Pill("Health_Panel", c, new Vector2(0, 0), new Vector2(270, 72), new Vector2(480, 92));
        Img("Heart_Icon", bl.transform, new Vector2(0, 0.5f), new Vector2(46, 0), new Vector2(46, 46), Pink, "icon_heart");
        Img("Health_BG", bl.transform, new Vector2(0.5f, 0.5f), new Vector2(-4, 0), new Vector2(270, 26), new Color(1, 1, 1, 0.15f), "button_round");
        var fill = Img("Health_Fill", bl.transform, new Vector2(0.5f, 0.5f), new Vector2(-4, 0), new Vector2(270, 26), Green, "white");
        fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillOrigin = 0; fill.fillAmount = 1f;
        hud.healthFill = fill;
        hud.healthText = Txt("Health_Value", bl.transform, "100", FontKind.Title, 36, Color.white, TextAnchor.MiddleRight, new Vector2(1, 0.5f), new Vector2(-55, 0), new Vector2(90, 60));

        // bottom-right: ammo
        var br = Pill("Ammo_Panel", c, new Vector2(1, 0), new Vector2(-200, 76), new Vector2(340, 100));
        Img("Ammo_Icon", br.transform, new Vector2(0, 0.5f), new Vector2(48, 0), new Vector2(50, 50), Orange, "icon_ammo");
        hud.ammoText = Txt("Ammo", br.transform, "30", FontKind.Title, 58, Color.white, TextAnchor.MiddleRight, new Vector2(0.5f, 0.5f), new Vector2(-10, 0), new Vector2(120, 90));
        hud.reserveText = Txt("Reserve", br.transform, "/ 150", FontKind.Bold, 26, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleLeft, new Vector2(0.5f, 0.5f), new Vector2(110, -4), new Vector2(160, 60));

        // grenade count (above the weapon name)
        hud.grenadeText = Txt("Grenades", c, "G  GRENADES x3", FontKind.Bold, 22, Color.white, TextAnchor.MiddleRight, new Vector2(1, 0), new Vector2(-200, 228), new Vector2(330, 30), true);

        // kill streak banner
        hud.streakText = Txt("Streak", c, "", FontKind.Title, 64, new Color(1f, 0.85f, 0.2f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(1200, 100));
        var sol = hud.streakText.gameObject.AddComponent<Outline>(); sol.effectColor = new Color(0.6f, 0.1f, 0.1f); sol.effectDistance = new Vector2(4, -4);
        var sa = hud.streakText.gameObject.AddComponent<Animator>(); sa.runtimeAnimatorController = bannerController; sa.updateMode = AnimatorUpdateMode.UnscaledTime;
        hud.streakAnimator = sa;

        // victory overlay ("PAINT CHAMPION!")
        var vic = Stretch("Victory_Panel", c).gameObject;
        var vbg = vic.AddComponent<Image>(); vbg.color = new Color(0f, 0f, 0f, 0.25f); vbg.raycastTarget = false;
        hud.victoryTitle = Txt("Victory_Title", vic.transform, "PAINT CHAMPION!", FontKind.Title, 120, new Color(1f, 0.82f, 0.15f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.68f), Vector2.zero, new Vector2(1800, 170));
        var vo = hud.victoryTitle.gameObject.AddComponent<Outline>(); vo.effectColor = new Color(0.7f, 0.2f, 0f); vo.effectDistance = new Vector2(6, -6);
        var vsh = hud.victoryTitle.gameObject.AddComponent<Shadow>(); vsh.effectColor = new Color(0, 0, 0, 0.5f); vsh.effectDistance = new Vector2(10, -10);
        var va = hud.victoryTitle.gameObject.AddComponent<Animator>(); va.runtimeAnimatorController = bannerController; va.updateMode = AnimatorUpdateMode.UnscaledTime;
        hud.victorySubtitle = Txt("Victory_Sub", vic.transform, "", FontKind.Title, 44, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.56f), Vector2.zero, new Vector2(1400, 70), true);
        hud.victoryStars = Txt("Victory_Stars", vic.transform, "", FontKind.Bold, 90, new Color(1f, 0.8f, 0.1f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.45f), Vector2.zero, new Vector2(600, 110), true);
        hud.victoryStars.supportRichText = true;
        hud.victoryPanel = vic;
        vic.SetActive(false);

        // power timer
        hud.powerText = Txt("Power_Timer", c, "", FontKind.Title, 34, new Color(1f, 0.82f, 0.15f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.3f), Vector2.zero, new Vector2(900, 60));
        var pol = hud.powerText.gameObject.AddComponent<Outline>(); pol.effectColor = new Color(0.4f, 0.2f, 0f, 0.9f); pol.effectDistance = new Vector2(3, -3);

        // boss health bar (top centre, only visible in Level 5)
        var bossPanel = Pill("Boss_Panel", c, new Vector2(0.5f, 1), new Vector2(0, -230), new Vector2(620, 70));
        Txt("Boss_Label", bossPanel.transform, "BOSS", FontKind.Title, 30, new Color(1f, 0.85f, 0.2f), TextAnchor.MiddleLeft, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(580, 60));
        Img("Boss_BG", bossPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(50, 0), new Vector2(440, 24), new Color(1, 1, 1, 0.15f), "button_round");
        var bossFill = Img("Boss_Fill", bossPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(50, 0), new Vector2(440, 24), new Color(0.9f, 0.15f, 0.2f), "white");
        bossFill.type = Image.Type.Filled; bossFill.fillMethod = Image.FillMethod.Horizontal; bossFill.fillAmount = 1f;
        hud.bossPanel = bossPanel.gameObject; hud.bossFill = bossFill;
        bossPanel.gameObject.SetActive(false);

        // weapon name + slots (above the ammo panel)
        hud.weaponText = Txt("Weapon_Name", c, "MARKER", FontKind.Title, 30, Orange, TextAnchor.MiddleRight, new Vector2(1, 0), new Vector2(-200, 160), new Vector2(330, 40), true);
        hud.weaponSlotsText = Txt("Weapon_Slots", c, "", FontKind.Bold, 20, Color.white, TextAnchor.MiddleRight, new Vector2(1, 0), new Vector2(-300, 196), new Vector2(520, 30), true);
        hud.weaponSlotsText.supportRichText = true;

        // minimap (top-right, under the score) + enemy counter
        var mmPanel = Pill("Minimap_Panel", c, new Vector2(1, 1), new Vector2(-170, -278), new Vector2(290, 290));
        var raw = Rect("Minimap", mmPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(266, 266)).gameObject.AddComponent<RawImage>();
        raw.texture = minimapTexture; raw.raycastTarget = false;
        Img("Minimap_Frame", mmPanel.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(274, 274), new Color(1, 1, 1, 0.9f), "frame_round");
        Txt("N", mmPanel.transform, "N", FontKind.Title, 22, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(40, 30), true);
        hud.minimapPanel = mmPanel.gameObject;
        var enemyPill = Pill("Enemies_Panel", c, new Vector2(1, 1), new Vector2(-250, -458), new Vector2(450, 46));
        hud.enemiesText = Txt("Enemies", enemyPill.transform, "", FontKind.Bold, 22, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(440, 44));
        hud.enemiesText.supportRichText = true;

        // sniper scope overlay (square scope + black sides)
        var scope = Img("Scope_Overlay", c, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100, 1100), Color.white, "scope");
        Img("Scope_Left", scope.transform, new Vector2(0, 0.5f), new Vector2(-750, 0), new Vector2(1500, 1200), Color.black, "white");
        Img("Scope_Right", scope.transform, new Vector2(1, 0.5f), new Vector2(750, 0), new Vector2(1500, 1200), Color.black, "white");
        hud.scopeOverlay = scope;
        scope.gameObject.SetActive(false);

        // view hint + controls
        hud.viewHint = Txt("View_Hint", c, "[V] FIRST PERSON", FontKind.Bold, 20, new Color(1, 1, 1, 0.85f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(500, 40), true);

        // banner (animated with Animator) + toast
        var banner = Txt("Banner", c, "", FontKind.Title, 96, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.7f), Vector2.zero, new Vector2(1700, 170));
        var ol = banner.gameObject.AddComponent<Outline>(); ol.effectColor = Orange; ol.effectDistance = new Vector2(5, -5);
        var sh = banner.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.4f); sh.effectDistance = new Vector2(8, -8);
        var anim = banner.gameObject.AddComponent<Animator>();
        anim.runtimeAnimatorController = bannerController;
        anim.updateMode = AnimatorUpdateMode.UnscaledTime;
        hud.bannerText = banner; hud.bannerAnimator = anim;
        hud.toastText = Txt("Toast", c, "", FontKind.Bold, 36, Green, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.4f), Vector2.zero, new Vector2(700, 60), true);
    }

    static void BuildPauseMenu()
    {
        var canvas = MakeCanvas("Pause Canvas", 10);
        var pm = canvas.gameObject.AddComponent<PauseMenu>();
        var dim = Stretch("Pause_Panel", canvas.transform).gameObject.AddComponent<Image>();
        dim.color = new Color(0.05f, 0.08f, 0.12f, 0.55f); dim.raycastTarget = true;
        pm.panel = dim.gameObject;
        var card = Img("Card", dim.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620, 640), PanelWhite, "panel_round");
        Txt("Title", card.transform, "PAUSED", FontKind.Title, 72, Ink, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -90), new Vector2(560, 110));
        Btn("Resume", card.transform, "RESUME", new Vector2(0.5f, 0.5f), new Vector2(0, 70), new Vector2(440, 92), Green, pm.Resume);
        Btn("Restart", card.transform, "RESTART", new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(440, 92), Blue, pm.Restart);
        Btn("MainMenu", card.transform, "MAIN MENU", new Vector2(0.5f, 0.5f), new Vector2(0, -150), new Vector2(440, 92), Orange, pm.MainMenu);
        Txt("Hint", card.transform, "ESC  resume   •   V  switch camera   •   R  reload", FontKind.Body, 20, new Color(Ink.r, Ink.g, Ink.b, 0.7f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(580, 40));
        dim.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------ MAIN MENU
    static void BuildMainMenuScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        MakeLighting();
        MakeVolume();
        BuildMap(false);

        // character showcase on the right side of the screen
        Vector3 c = FreeStyleSpawn;
        Vector3 camPos = c + new Vector3(-1.4f, 1.45f, 4.4f);
        var cam = MakeCamera(camPos, Quaternion.LookRotation((c + new Vector3(2.4f, 1.05f, -1.4f)) - camPos));
        var show = new GameObject("Character_Showcase").transform;
        void Show(string key, Vector3 offset, float h, Color? tint, string accent, int style)
        {
            var holder = new GameObject(key);
            holder.transform.SetParent(show); holder.transform.position = c + offset;
            Vector3 look = camPos - holder.transform.position; look.y = 0;
            holder.transform.rotation = Quaternion.LookRotation(look);
            var ch = BuildCharacter(holder, h, tint, key, key == "MenuPlayer" ? PlayerModelYaw : BotModelYaw);
            GunModel(ch.holder, accent, GunScale * h / 1.8f, style);
        }
        Show("MenuPlayer", new Vector3(1.2f, 0, 0), 1.8f, null, "Gun_Blue", 0);
        Show("MenuBot1", new Vector3(3.0f, 0, -1.6f), 1.8f, BotTint, "Gun_Orange", 0);
        Show("MenuBot2", new Vector3(-0.4f, 0, -2.4f), 1.8f, BotTint, "Gun_Orange", 0);
        Show("MenuBoss", new Vector3(4.6f, 0, -4.2f), 2.34f, BossTint, "Boss_Glow", 1);

        MakeAudio(true);
        BuildMainMenuUI();
        MakeEventSystem();
        EditorSceneManager.SaveScene(scene, ScenePath("MainMenu"));
    }

    static void BuildMainMenuUI()
    {
        var canvas = MakeCanvas("Menu Canvas");
        var ui = canvas.gameObject.AddComponent<MainMenuUI>();
        Transform c = canvas.transform;

        // left white card
        var card = Img("Left_Card", c, new Vector2(0, 0.5f), new Vector2(400, 0), new Vector2(660, 960), PanelWhite, "panel_round");
        var cardSh = card.gameObject.AddComponent<Shadow>(); cardSh.effectColor = new Color(0, 0, 0, 0.25f); cardSh.effectDistance = new Vector2(0, -10);
        Img("Splat_Deco", card.transform, new Vector2(1, 1), new Vector2(-40, -40), new Vector2(190, 190), new Color(1f, 0.48f, 0.1f, 0.9f), "splat_big");
        Img("Splat_Deco2", card.transform, new Vector2(0, 0), new Vector2(40, 60), new Vector2(150, 150), new Color(0.12f, 0.6f, 1f, 0.85f), "splat_big");

        // animated title
        var titleRT = Rect("Title", card.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(600, 200));
        titleRT.gameObject.AddComponent<Animator>().runtimeAnimatorController = titleController;
        Txt("Paint", titleRT, "PAINT", FontKind.Title, 104, Orange, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 45), new Vector2(600, 120), true);
        Txt("Strike", titleRT, "STRIKE", FontKind.Title, 104, Blue, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(600, 120), true);
        Txt("Subtitle", card.transform, "3D PAINTBALL SHOOTER", FontKind.Bold, 30, Ink, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -250), new Vector2(600, 50));

        Vector2 mid = new Vector2(0.5f, 0.5f);
        Vector2 bsize = new Vector2(480, 92);

        // ---- main panel ----
        var main = Rect("Main_Panel", card.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
        Btn("Play", main.transform, "PLAY", mid, new Vector2(0, 120), new Vector2(480, 104), Orange, ui.OpenPlay, 52);
        Btn("Settings", main.transform, "SETTINGS", mid, new Vector2(0, 18), new Vector2(480, 84), Blue, ui.OpenSettings, 38);
        Btn("Leaderboard", main.transform, "LEADERBOARD", mid, new Vector2(0, -76), new Vector2(480, 84), new Color(0.6f, 0.35f, 0.95f), ui.OpenLeaderboard, 38);
        Btn("HowTo", main.transform, "HOW TO PLAY", mid, new Vector2(0, -170), new Vector2(480, 84), Green, ui.OpenHowTo, 38);
        Btn("Quit", main.transform, "QUIT", mid, new Vector2(0, -264), new Vector2(480, 84), Pink, ui.Quit, 38);
        ui.highScoreText = Txt("HighScore", main.transform, "HIGH SCORE: 0", FontKind.Bold, 28, Ink, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(560, 50));
        ui.mainPanel = main;

        // ---- mode panel ----
        var mode = Rect("Mode_Panel", card.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
        Txt("Choose", mode.transform, "CHOOSE MODE", FontKind.Title, 40, Ink, TextAnchor.MiddleCenter, mid, new Vector2(0, 168), new Vector2(560, 60));
        Btn("FreeStyle", mode.transform, "FREE STYLE", mid, new Vector2(0, 70), new Vector2(500, 100), Orange, ui.PlayFreeStyle, 46);
        Txt("FreeStyle_Desc", mode.transform, "Endless waves that get faster. No timer. Survive and beat your high score!", FontKind.Body, 21, Ink, TextAnchor.MiddleCenter, mid, new Vector2(0, -6), new Vector2(520, 60));
        Btn("Mission", mode.transform, "MISSION", mid, new Vector2(0, -100), new Vector2(500, 100), Blue, ui.OpenLevels, 46);
        Txt("Mission_Desc", mode.transform, "5 levels. Reach the flag before time runs out. Boss in Level 5!", FontKind.Body, 21, Ink, TextAnchor.MiddleCenter, mid, new Vector2(0, -176), new Vector2(520, 60));
        Btn("Back", mode.transform, "BACK", new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(300, 80), new Color(0.45f, 0.5f, 0.58f), ui.Back, 34);
        ui.modePanel = mode;

        // ---- level select ----
        var lvl = Rect("Level_Panel", card.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
        Txt("Select", lvl.transform, "SELECT LEVEL", FontKind.Title, 40, Ink, TextAnchor.MiddleCenter, mid, new Vector2(0, 168), new Vector2(560, 60));
        string[] lnames = { "1  CONTAINER YARD", "2  CONSTRUCTION SITE", "3  BRICK TOWN", "4  PORT TO TOWN", "5  BOSS FIGHT" };
        Color[] lcols = { Green, Blue, Orange, Pink, new Color(0.75f, 0.12f, 0.2f) };
        ui.levelButtons = new Button[5];
        ui.levelLocks = new GameObject[5];
        ui.levelStars = new Text[5];
        for (int i = 0; i < 5; i++)
        {
            var b = BtnInt("Level_" + (i + 1), lvl.transform, lnames[i], mid, new Vector2(0, 92 - i * 90), new Vector2(500, 78), lcols[i], ui.PlayLevel, i + 1, 32);
            ui.levelButtons[i] = b;
            ui.levelLocks[i] = Img("Lock", b.transform, new Vector2(1, 0.5f), new Vector2(-40, 0), new Vector2(36, 36), Color.white, "icon_lock").gameObject;
            ui.levelStars[i] = Txt("Stars", b.transform, "", FontKind.Bold, 24, new Color(1f, 0.9f, 0.3f), TextAnchor.MiddleRight, new Vector2(1, 0.5f), new Vector2(-70, 0), new Vector2(110, 40), true);
            ui.levelStars[i].supportRichText = true;
        }
        Btn("Back", lvl.transform, "BACK", new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(300, 80), new Color(0.45f, 0.5f, 0.58f), ui.OpenPlay, 34);
        ui.levelPanel = lvl;

        // ---- settings ----
        var set = Rect("Settings_Panel", card.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
        Txt("SettingsTitle", set.transform, "SETTINGS", FontKind.Title, 40, Ink, TextAnchor.MiddleCenter, mid, new Vector2(0, 168), new Vector2(560, 60));
        Txt("NameLabel", set.transform, "PLAYER NAME", FontKind.Bold, 26, Ink, TextAnchor.MiddleLeft, mid, new Vector2(0, 122), new Vector2(480, 36));
        ui.nameInput = MakeInput("NameInput", set.transform, mid, new Vector2(0, 82), new Vector2(480, 54));
        Txt("VolLabel", set.transform, "VOLUME", FontKind.Bold, 26, Ink, TextAnchor.MiddleLeft, mid, new Vector2(0, 32), new Vector2(480, 36));
        ui.volumeSlider = MakeSlider("Volume", set.transform, mid, new Vector2(0, -2), new Vector2(480, 40), 0f, 1f, Orange);
        Txt("SensLabel", set.transform, "MOUSE SENSITIVITY", FontKind.Bold, 26, Ink, TextAnchor.MiddleLeft, mid, new Vector2(0, -46), new Vector2(480, 36));
        ui.sensitivitySlider = MakeSlider("Sensitivity", set.transform, mid, new Vector2(0, -80), new Vector2(480, 40), 0.2f, 3f, Blue);
        var gfx = Btn("Graphics", set.transform, "GRAPHICS: HIGH", mid, new Vector2(0, -145), new Vector2(480, 66), Green, ui.CycleGraphics, 30);
        ui.graphicsText = gfx.GetComponentInChildren<Text>();
        var diff = Btn("Difficulty", set.transform, "DIFFICULTY: NORMAL", mid, new Vector2(0, -222), new Vector2(480, 66), Orange, ui.CycleDifficulty, 30);
        ui.difficultyText = diff.GetComponentInChildren<Text>();
        Btn("Reset", set.transform, "RESET PROGRESS", mid, new Vector2(0, -296), new Vector2(480, 54), Pink, ui.ResetProgress, 24);
        Btn("Back", set.transform, "BACK", new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(300, 80), new Color(0.45f, 0.5f, 0.58f), ui.Back, 34);
        ui.settingsPanel = set;

        // ---- how to play ----
        var how = Rect("HowTo_Panel", card.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
        Txt("HowTitle", how.transform, "HOW TO PLAY", FontKind.Title, 40, Ink, TextAnchor.MiddleCenter, mid, new Vector2(0, 168), new Vector2(560, 60));
        Txt("HowText", how.transform,
            "<b>WASD</b> move   <b>MOUSE</b> aim   <b>LEFT CLICK</b> shoot   <b>RIGHT CLICK</b> zoom\n<b>R</b> reload   <b>SHIFT</b> sprint   <b>SPACE</b> jump   <b>C</b> crouch\n<b>G</b> grenade   <b>WHEEL / 1-2-3</b> weapon   <b>V</b> camera   <b>ESC</b> pause\n\n" +
            "<b>FREE STYLE</b> – endless waves from every side. Survive!\n\n" +
            "<b>MISSION</b> – eliminate ALL enemies, then reach the green flag before time ends. Boss in Level 5.\n\n" +
            "Kill streaks and headshots give bonus points. Many kills unlock powers: <b>Long Range</b>, <b>Speed</b> and rare <b>Mega Damage</b>.",
            FontKind.Body, 21, Ink, TextAnchor.UpperLeft, mid, new Vector2(0, -78), new Vector2(560, 440));
        Btn("Back", how.transform, "BACK", new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(300, 80), new Color(0.45f, 0.5f, 0.58f), ui.Back, 34);
        ui.howToPanel = how;

        // ---- leaderboard ----
        var lb = Rect("Leaderboard_Panel", card.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
        Txt("LbTitle", lb.transform, "LEADERBOARD", FontKind.Title, 40, Ink, TextAnchor.MiddleCenter, mid, new Vector2(0, 168), new Vector2(560, 60));
        Txt("LbSub", lb.transform, "TOP 5 FREE STYLE SCORES", FontKind.Bold, 22, new Color(Ink.r, Ink.g, Ink.b, 0.6f), TextAnchor.MiddleCenter, mid, new Vector2(0, 125), new Vector2(560, 34));
        ui.leaderboardText = Txt("LbText", lb.transform, "", FontKind.Bold, 28, Ink, TextAnchor.UpperLeft, mid, new Vector2(0, -60), new Vector2(520, 320));
        ui.leaderboardText.supportRichText = true;
        Btn("Back", lb.transform, "BACK", new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(300, 80), new Color(0.45f, 0.5f, 0.58f), ui.Back, 34);
        ui.leaderboardPanel = lb;

        // footer (team credits)
        Txt("Credits", c, "Muhammad Abbas  •  Malik Muhammad Danish  •  Syed Hassan Shah\nGame Programming – Riphah International University",
            FontKind.Bold, 22, Color.white, TextAnchor.LowerRight, new Vector2(1, 0), new Vector2(-380, 60), new Vector2(720, 70), true);
    }

    // ------------------------------------------------------------------ GAME OVER / WIN
    static void BuildGameOverScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        MakeLighting();
        MakeVolume();
        BuildMap(false);
        var cam = MakeCamera(new Vector3(0, 18, -40), Quaternion.identity);
        var orbit = cam.gameObject.AddComponent<MenuCameraOrbit>();
        orbit.center = new Vector3(-10, 0, 20); orbit.radius = 55f; orbit.height = 22f; orbit.speed = 5f;

        MakeAudio(false);
        var canvas = MakeCanvas("GameOver Canvas");
        var ui = canvas.gameObject.AddComponent<GameOverUI>();
        Transform c = canvas.transform;
        var card = Img("Card", c, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 820), PanelWhite, "panel_round");
        var sh = card.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.25f); sh.effectDistance = new Vector2(0, -10);
        ui.titleBackground = Img("Title_BG", card.transform, new Vector2(0.5f, 1), new Vector2(0, -80), new Vector2(700, 120), Green, "button_round");
        ui.titleText = Txt("Title", ui.titleBackground.transform, "MISSION COMPLETE", FontKind.Title, 58, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(690, 110), true);
        ui.starsText = Txt("Stars", card.transform, "", FontKind.Bold, 60, new Color(1f, 0.75f, 0.1f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -230), new Vector2(400, 70), true);
        ui.starsText.supportRichText = true;
        ui.reasonText = Txt("Reason", card.transform, "Destination reached!", FontKind.Bold, 34, Ink, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -180), new Vector2(700, 60));
        ui.statsText = Txt("Stats", card.transform, "SCORE 0", FontKind.Bold, 38, Ink, TextAnchor.UpperCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -30), new Vector2(600, 330));
        ui.nextButton = Btn("Next", card.transform, "NEXT LEVEL", new Vector2(0.5f, 0), new Vector2(0, 280), new Vector2(480, 90), Green, ui.NextLevel);
        var retry = Btn("Retry", card.transform, "RETRY", new Vector2(0.5f, 0), new Vector2(0, 175), new Vector2(480, 90), Blue, ui.Retry);
        ui.retryLabel = retry.GetComponentInChildren<Text>();
        Btn("MainMenu", card.transform, "MAIN MENU", new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(480, 90), Orange, ui.MainMenu);
        MakeEventSystem();
        EditorSceneManager.SaveScene(scene, ScenePath("GameOver"));
    }
}
#endif
