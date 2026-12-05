#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

/// <summary>
/// Builds the characters (Player, Bot, Boss): realistic soldier model, team colours,
/// Animator (walk/run forwards and backwards), two-hand gun holding (ArmIK),
/// weapons (Marker, Shotgun, Sniper) and minimap icons.
/// </summary>
public static partial class PaintStrikeBuilder
{
    // If the character models face the wrong way, change these (0 or 180).
    public const float PlayerModelYaw = 180f;
    public const float BotModelYaw = 180f;
    const string CharacterModel = "Soldier.glb";
    const float GunScale = 1.3f;

    static readonly Color BotTint = new Color(1f, 0.52f, 0.28f);
    static readonly Color BossTint = new Color(0.85f, 0.22f, 0.22f);

    // ------------------------------------------------------------------ MODEL
    /// Adds the 3D character model, scaled to 'height' metres with feet at y = 0.
    static GameObject AddModel(Transform parent, string file, float height, float yaw)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Models/" + file);
        GameObject body;
        if (asset != null)
        {
            body = (GameObject)Object.Instantiate(asset);
            body.name = "Body";
            body.transform.SetParent(parent, false);
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            Bounds b = GetBounds(body);
            if (b.size.y > 0.05f) body.transform.localScale *= height / b.size.y;
            b = GetBounds(body);
            body.transform.localPosition += Vector3.up * (parent.position.y - b.min.y);

            // Animator with Idle / Walk / Run (forwards and backwards) blend tree
            foreach (var legacy in body.GetComponentsInChildren<Animation>()) Object.DestroyImmediate(legacy);
            var animator = body.GetComponent<Animator>();
            if (animator == null) animator = body.AddComponent<Animator>();
            animator.runtimeAnimatorController = LocomotionController(file);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }
        else
        {
            Debug.LogWarning("[Paint Strike] Model " + file + " not found (is glTFast installed?). Using a capsule.");
            body = new GameObject("Body");
            body.transform.SetParent(parent, false);
            Prim(PrimitiveType.Capsule, "Torso", body.transform, Vector3.up * 0.9f, new Vector3(0.6f, 0.9f, 0.6f), "Blue_Paint");
            Prim(PrimitiveType.Sphere, "Head", body.transform, Vector3.up * 1.62f, Vector3.one * 0.32f, "White_Plastic");
        }
        foreach (var c in body.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        return body;
    }

    static Bounds GetBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    /// Team colour: copies the model's own materials (keeps the camo texture) and tints them.
    static void TintModel(GameObject body, Color tint, string key)
    {
        foreach (var r in body.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                string path = Root + "/Materials/" + key + "_" + r.name + "_" + i + ".mat";
                AssetDatabase.DeleteAsset(path);
                var m = new Material(mats[i]);
                if (m.HasProperty("baseColorFactor")) m.SetColor("baseColorFactor", tint);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
                AssetDatabase.CreateAsset(m, path);
                mats[i] = m;
            }
            r.sharedMaterials = mats;
        }
    }

    // ------------------------------------------------------------------ ANIMATOR
    static readonly Dictionary<string, RuntimeAnimatorController> locoCache = new Dictionary<string, RuntimeAnimatorController>();

    /// Animator Controller with a 1D Blend Tree on "Speed":
    /// -5.5 run back, -1.8 walk back, 0 idle, 1.8 walk, 5.5 run (negative = clip played backwards).
    static RuntimeAnimatorController LocomotionController(string file)
    {
        if (locoCache.TryGetValue(file, out var cached) && cached != null) return cached;
        string key = Path.GetFileNameWithoutExtension(file);
        AnimationClip idle = null, walk = null, run = null;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(Root + "/Models/" + file))
        {
            if (!(o is AnimationClip clip) || clip.name.StartsWith("__preview")) continue;
            string n = clip.name.ToLower();
            if (n.Contains("idle")) idle = CopyLooping(clip, key);
            else if (n.Contains("walk")) walk = CopyLooping(clip, key);
            else if (n.Contains("run")) run = CopyLooping(clip, key);
        }
        if (idle == null) { Debug.LogWarning("[Paint Strike] No idle clip found in " + file); return null; }
        if (walk == null) walk = run != null ? run : idle;
        if (run == null) run = walk;

        string ctrlPath = Root + "/Animations/" + key + "_Locomotion.controller";
        AssetDatabase.DeleteAsset(ctrlPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
        tree.blendParameter = "Speed";
        tree.blendType = BlendTreeType.Simple1D;
        tree.useAutomaticThresholds = false;
        tree.AddChild(run, -5.5f);
        tree.AddChild(walk, -1.8f);
        tree.AddChild(idle, 0f);
        tree.AddChild(walk, 1.8f);
        tree.AddChild(run, 5.5f);
        var children = tree.children;
        children[0].timeScale = -1f;   // play backwards
        children[1].timeScale = -1f;
        tree.children = children;
        locoCache[file] = ctrl;
        return ctrl;
    }

    static AnimationClip CopyLooping(AnimationClip src, string key)
    {
        string path = Root + "/Animations/" + key + "_" + src.name + ".anim";
        AssetDatabase.DeleteAsset(path);
        var c = Object.Instantiate(src);
        c.name = key + "_" + src.name;
        var s = AnimationUtility.GetAnimationClipSettings(c);
        s.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(c, s);
        AssetDatabase.CreateAsset(c, path);
        return c;
    }

    // ------------------------------------------------------------------ GUNS
    /// Paintball guns made from primitives. style: 0 = Marker, 1 = Shotgun, 2 = Sniper.
    static (GameObject model, Transform muzzle) GunModel(Transform parent, string accent, float scale, int style = 0)
    {
        string[] names = { "Marker", "Shotgun", "Sniper" };
        var g = new GameObject("Gun_" + names[style]);
        g.transform.SetParent(parent, false);
        g.transform.localScale = Vector3.one * scale;
        Transform t = g.transform;
        float muzzleZ;
        // common parts: grip + air tank
        Prim(PrimitiveType.Cube, "Grip", t, new Vector3(0, -0.09f, -0.02f), new Vector3(0.05f, 0.12f, 0.06f), "Gun_Body", new Vector3(15, 0, 0));
        if (style == 0)
        {
            Prim(PrimitiveType.Cube, "Body", t, new Vector3(0, 0, 0.05f), new Vector3(0.07f, 0.11f, 0.34f), "Gun_Body");
            Prim(PrimitiveType.Cylinder, "Barrel", t, new Vector3(0, 0.02f, 0.38f), new Vector3(0.035f, 0.17f, 0.035f), "Gun_Body", new Vector3(90, 0, 0));
            Prim(PrimitiveType.Sphere, "Hopper", t, new Vector3(0, 0.13f, 0.08f), new Vector3(0.13f, 0.12f, 0.17f), accent);
            Prim(PrimitiveType.Cube, "Fore_Grip", t, new Vector3(0, -0.07f, 0.2f), new Vector3(0.04f, 0.08f, 0.05f), "Gun_Body");
            Prim(PrimitiveType.Cylinder, "Air_Tank", t, new Vector3(0, -0.01f, -0.22f), new Vector3(0.07f, 0.11f, 0.07f), "Metal_Grey", new Vector3(90, 0, 0));
            Prim(PrimitiveType.Cube, "Stripe", t, new Vector3(0, 0.056f, 0.05f), new Vector3(0.072f, 0.012f, 0.3f), accent);
            muzzleZ = 0.58f;
        }
        else if (style == 1)
        {
            Prim(PrimitiveType.Cube, "Body", t, new Vector3(0, 0, 0.08f), new Vector3(0.075f, 0.1f, 0.36f), "Gun_Body");
            Prim(PrimitiveType.Cylinder, "Barrel", t, new Vector3(0, 0.025f, 0.45f), new Vector3(0.055f, 0.24f, 0.055f), "Metal_Dark", new Vector3(90, 0, 0));
            Prim(PrimitiveType.Cylinder, "Pump", t, new Vector3(0, -0.035f, 0.32f), new Vector3(0.06f, 0.1f, 0.06f), accent, new Vector3(90, 0, 0));
            Prim(PrimitiveType.Cube, "Stock", t, new Vector3(0, -0.02f, -0.24f), new Vector3(0.05f, 0.1f, 0.26f), accent);
            Prim(PrimitiveType.Sphere, "Hopper", t, new Vector3(0, 0.12f, 0.06f), new Vector3(0.11f, 0.1f, 0.14f), accent);
            muzzleZ = 0.72f;
        }
        else
        {
            Prim(PrimitiveType.Cube, "Body", t, new Vector3(0, 0, 0.05f), new Vector3(0.065f, 0.09f, 0.42f), "Gun_Body");
            Prim(PrimitiveType.Cylinder, "Barrel", t, new Vector3(0, 0.02f, 0.62f), new Vector3(0.03f, 0.36f, 0.03f), "Metal_Dark", new Vector3(90, 0, 0));
            Prim(PrimitiveType.Cylinder, "Scope", t, new Vector3(0, 0.11f, 0.08f), new Vector3(0.055f, 0.15f, 0.055f), "Metal_Dark", new Vector3(90, 0, 0));
            Prim(PrimitiveType.Cylinder, "Scope_Lens", t, new Vector3(0, 0.11f, 0.235f), new Vector3(0.06f, 0.008f, 0.06f), "Glass", new Vector3(90, 0, 0));
            Prim(PrimitiveType.Cube, "Stock", t, new Vector3(0, -0.03f, -0.26f), new Vector3(0.05f, 0.11f, 0.24f), accent);
            Prim(PrimitiveType.Cube, "Stripe", t, new Vector3(0, 0.046f, 0.05f), new Vector3(0.067f, 0.01f, 0.36f), accent);
            muzzleZ = 0.98f;
        }
        foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
        var muzzle = new GameObject("Muzzle").transform;
        muzzle.SetParent(t, false);
        muzzle.localPosition = new Vector3(0, 0.02f, muzzleZ);
        return (g, muzzle);
    }

    static PaintGun.Weapon[] PlayerWeapons()
    {
        return new[]
        {
            new PaintGun.Weapon { name = "MARKER",  damage = 34f,  fireRate = 7f,   spread = 0.6f, muzzleSpeed = 48f,  pellets = 1, automatic = true,
                                  magSize = 30, reserveAmmo = 150, reloadTime = 1.4f, zoomFov = 40f, recoil = 0.5f },
            new PaintGun.Weapon { name = "SHOTGUN", damage = 16f,  fireRate = 1.4f, spread = 5f,   muzzleSpeed = 40f,  pellets = 7, automatic = false,
                                  magSize = 6,  reserveAmmo = 36,  reloadTime = 2.0f, zoomFov = 48f, recoil = 3f },
            new PaintGun.Weapon { name = "SNIPER",  damage = 110f, fireRate = 0.8f, spread = 0f,   muzzleSpeed = 110f, pellets = 1, automatic = false,
                                  magSize = 5,  reserveAmmo = 25,  reloadTime = 2.2f, zoomFov = 15f, recoil = 4f },
        };
    }

    // ------------------------------------------------------------------ MINIMAP ICON
    /// Flat icon high above the object, only visible to the minimap camera.
    static GameObject MinimapIcon(Transform parent, string mat, float size)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = "MinimapIcon";
        Object.DestroyImmediate(q.GetComponent<Collider>());
        q.transform.SetParent(parent, false);
        q.transform.localPosition = Vector3.up * 60f;
        q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        q.transform.localScale = Vector3.one * size;
        var r = q.GetComponent<Renderer>();
        r.sharedMaterial = M(mat);
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        SetLayer(q, "Minimap");
        return q;
    }

    // ------------------------------------------------------------------ CHARACTER (shared)
    /// Model + gun holder + two-hand IK + animator driver. Used by Player, Bot, Boss and the menu showcase.
    public static (Transform body, Transform holder, ArmIK arms, CharacterAnimator anim) BuildCharacter(GameObject root, float height, Color? tint, string tintKey, float yaw)
    {
        var body = AddModel(root.transform, CharacterModel, height, yaw);
        if (tint.HasValue) TintModel(body, tint.Value, tintKey);

        var holder = new GameObject("Gun_ThirdPerson").transform;
        holder.SetParent(root.transform, false);
        holder.localPosition = new Vector3(0.25f, 1.3f, 0.35f) * (height / 1.8f);

        var arms = root.AddComponent<ArmIK>();
        arms.gun = holder;
        float gs = GunScale * (height / 1.8f);
        arms.gripLocal = new Vector3(0f, -0.07f, -0.02f) * gs;
        arms.foregripLocal = new Vector3(0f, -0.06f, 0.2f) * gs;

        var anim = root.AddComponent<CharacterAnimator>();
        anim.body = body.transform;
        anim.bodyYawOffset = yaw;
        return (body.transform, holder, arms, anim);
    }

    // ------------------------------------------------------------------ PLAYER
    static void BuildPlayer(Paintball ball)
    {
        var root = new GameObject("Player");
        var cc = root.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0, 0.92f, 0); cc.stepOffset = 0.4f; cc.skinWidth = 0.05f;
        var h = root.AddComponent<Health>(); h.team = Team.Player; h.maxHealth = 100f; h.headHeight = 1.5f;

        var ch = BuildCharacter(root, 1.8f, null, "Player", PlayerModelYaw);
        ch.anim.footsteps = true;

        var weapons = PlayerWeapons();
        string[] accents = { "Gun_Blue", "Gun_Orange", "Barrel" };
        for (int i = 0; i < weapons.Length; i++)
        {
            var gm = GunModel(ch.holder, accents[i], GunScale, i);
            weapons[i].model = gm.model;
            weapons[i].muzzle = gm.muzzle;
        }

        var gun = root.AddComponent<PaintGun>();
        gun.paintballPrefab = ball; gun.team = Team.Player;
        gun.paintColor = new Color(0.1f, 0.55f, 1f);
        gun.weapons = weapons;
        gun.muzzle = weapons[0].muzzle;
        gun.muzzleFxPrefab = muzzlePuff;

        var crouch = root.AddComponent<CrouchPose>();
        var pc = root.AddComponent<PlayerController>();
        pc.crouchPose = crouch;
        pc.grenadePrefab = LoadPrefab<PaintGrenade>("Paint_Grenade");
        pc.controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(Root + "/PaintStrikeControls.inputactions");
        pc.bodyRoot = ch.body; pc.gun = gun; pc.arms = ch.arms; pc.anim = ch.anim;

        SetLayer(root, "Player");
        MinimapIcon(root.transform, "Icon_Player", 9f);
        Save(root, "Player");
    }

    // ------------------------------------------------------------------ BOT / BOSS
    static void BuildBot(Paintball ball, bool boss)
    {
        float scale = boss ? 1.3f : 1f;
        var root = new GameObject(boss ? "Boss" : "Bot");
        var col = root.AddComponent<CapsuleCollider>(); col.height = 1.8f * scale; col.radius = 0.38f * scale; col.center = Vector3.up * 0.9f * scale;
        var rb = root.AddComponent<Rigidbody>(); rb.isKinematic = true;
        var agent = root.AddComponent<NavMeshAgent>();
        agent.radius = 0.4f * scale; agent.height = 1.8f * scale; agent.speed = boss ? 3.2f : 3.5f;
        agent.angularSpeed = 540f; agent.acceleration = 14f; agent.stoppingDistance = 0.5f;
        var h = root.AddComponent<Health>(); h.team = Team.Enemy; h.maxHealth = boss ? 650f : 100f; h.headHeight = 1.5f * scale;

        var ch = BuildCharacter(root, 1.8f * scale, boss ? BossTint : BotTint, boss ? "Boss" : "Bot", BotModelYaw);
        if (boss)
            Prim(PrimitiveType.Cylinder, "Boss_Crown", root.transform, Vector3.up * (1.8f * scale + 0.25f), new Vector3(0.5f, 0.06f, 0.5f), "Boss_Glow");

        var eyes = new GameObject("Eyes").transform; eyes.SetParent(root.transform, false); eyes.localPosition = Vector3.up * 1.6f * scale;

        var gm = GunModel(ch.holder, boss ? "Boss_Glow" : "Gun_Orange", GunScale * scale, boss ? 1 : 0);
        var gun = root.AddComponent<PaintGun>();
        gun.paintballPrefab = ball; gun.team = Team.Enemy; gun.infiniteAmmo = true;
        gun.paintColor = boss ? new Color(0.9f, 0.1f, 0.6f) : new Color(1f, 0.45f, 0.05f);
        gun.weapons = new[] { new PaintGun.Weapon {
            name = boss ? "BOSS GUN" : "MARKER", damage = boss ? 12f : 8f, fireRate = boss ? 6f : 1.8f, spread = boss ? 3.5f : 1.2f,
            muzzleSpeed = 40f, pellets = 1, automatic = true, magSize = boss ? 40 : 12, reserveAmmo = 0, reloadTime = boss ? 2.5f : 2f,
            model = gm.model, muzzle = gm.muzzle } };
        gun.muzzle = gm.muzzle;
        gun.muzzleFxPrefab = muzzlePuff;

        var ai = root.AddComponent<BotAI>();
        ai.gun = gun; ai.arms = ch.arms; ai.anim = ch.anim; ai.eyes = eyes; ai.isBoss = boss;
        ai.scoreValue = boss ? 1500 : 100;
        ai.sightRange = boss ? 70f : 40f; ai.attackRange = boss ? 30f : 22f;
        ai.sightMask = ~LayerMask.GetMask("Enemy", "Paintball", "Ignore Raycast", "Minimap");

        ai.statueMaterial = M(boss ? "Statue_Gold" : "Statue_Marble");
        ai.pedestalPrefab = LoadPrefabGO("Statue_Pedestal");
        ai.eliminateFx = paintExplosion;
        ai.grenadePrefab = LoadPrefab<PaintGrenade>("Paint_Grenade");
        ai.grenadeDamage = boss ? 55f : 35f;
        ai.lootPrefabs = new[] { LoadPrefab<Pickup>("Pickup_Health"), LoadPrefab<Pickup>("Pickup_Ammo"), LoadPrefab<Pickup>("Pickup_Power") };

        SetLayer(root, "Enemy");
        ai.minimapIcon = MinimapIcon(root.transform, boss ? "Icon_Boss" : "Icon_Enemy", boss ? 10f : 6f);
        Save(root, boss ? "Boss" : "Bot");
    }
}
#endif
