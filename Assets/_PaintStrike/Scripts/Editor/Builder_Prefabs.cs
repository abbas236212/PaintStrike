#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

/// <summary>
/// Builds all prefabs: Player, Bot, Boss, Paintball, Splat, particle effects,
/// Health/Ammo pickups, Paint Barrel and the mission Destination.
/// Also creates the Animator controllers (pickup float, banner pop).
/// </summary>
public static partial class PaintStrikeBuilder
{
    // If the character models face the wrong way, change these (0 or 180).
    public const float PlayerModelYaw = 180f;
    public const float BotModelYaw = 180f;

    static string P(string name) => Root + "/Prefabs/" + name + ".prefab";
    public static T LoadPrefab<T>(string name) where T : Component => AssetDatabase.LoadAssetAtPath<GameObject>(P(name))?.GetComponent<T>();
    public static GameObject LoadPrefabGO(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(P(name));

    static GameObject Save(GameObject go, string name)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, P(name));
        Object.DestroyImmediate(go);
        return prefab;
    }

    // ------------------------------------------------------------------ ANIMATIONS (Animator)
    static RuntimeAnimatorController pickupController, bannerController, titleController;

    static void BuildAnimations()
    {
        // 1) Pickup: floats up/down and spins (loops)
        var floatClip = new AnimationClip { name = "PickupFloat" };
        AnimationUtility.SetEditorCurve(floatClip, EditorCurveBinding.FloatCurve("", typeof(Transform), "m_LocalPosition.y"),
            new AnimationCurve(new Keyframe(0, 0.35f), new Keyframe(1, 0.6f), new Keyframe(2, 0.35f)));
        AnimationUtility.SetEditorCurve(floatClip, EditorCurveBinding.FloatCurve("", typeof(Transform), "localEulerAnglesRaw.y"),
            AnimationCurve.Linear(0, 0, 2, 360));
        var s = AnimationUtility.GetAnimationClipSettings(floatClip); s.loopTime = true; AnimationUtility.SetAnimationClipSettings(floatClip, s);
        pickupController = SaveController(floatClip, "PickupFloat");

        // 2) Banner: pops in (scale 0.3 -> 1.15 -> 1)
        var pop = new AnimationClip { name = "BannerPop" };
        var curve = new AnimationCurve(new Keyframe(0, 0.3f), new Keyframe(0.18f, 1.15f), new Keyframe(0.3f, 1f));
        AnimationUtility.SetEditorCurve(pop, EditorCurveBinding.FloatCurve("", typeof(RectTransform), "m_LocalScale.x"), curve);
        AnimationUtility.SetEditorCurve(pop, EditorCurveBinding.FloatCurve("", typeof(RectTransform), "m_LocalScale.y"), curve);
        bannerController = SaveController(pop, "BannerPop");

        // 3) Menu title: gentle breathing scale (loops)
        var title = new AnimationClip { name = "TitleFloat" };
        var tc = new AnimationCurve(new Keyframe(0, 1f), new Keyframe(1.5f, 1.04f), new Keyframe(3f, 1f));
        AnimationUtility.SetEditorCurve(title, EditorCurveBinding.FloatCurve("", typeof(RectTransform), "m_LocalScale.x"), tc);
        AnimationUtility.SetEditorCurve(title, EditorCurveBinding.FloatCurve("", typeof(RectTransform), "m_LocalScale.y"), tc);
        var ts = AnimationUtility.GetAnimationClipSettings(title); ts.loopTime = true; AnimationUtility.SetAnimationClipSettings(title, ts);
        titleController = SaveController(title, "TitleFloat");
    }

    static RuntimeAnimatorController SaveController(AnimationClip clip, string name)
    {
        string clipPath = Root + "/Animations/" + name + ".anim";
        string ctrlPath = Root + "/Animations/" + name + ".controller";
        AssetDatabase.DeleteAsset(clipPath);
        AssetDatabase.DeleteAsset(ctrlPath);
        AssetDatabase.CreateAsset(clip, clipPath);
        return AnimatorController.CreateAnimatorControllerAtPathWithClip(ctrlPath, clip);
    }

    // ------------------------------------------------------------------ PREFABS
    static GameObject muzzlePuff;

    static void BuildPrefabs()
    {
        locoCache.Clear();
        var particle = BuildParticles();
        var splat = BuildSplat();
        var ball = BuildPaintball(splat, particle.Item1);
        BuildPickups();
        BuildBarrel(splat, particle.Item2);
        BuildDestination();
        BuildPlayer(ball);
        BuildBot(ball, false);
        BuildBot(ball, true);
        AssetDatabase.SaveAssets();
    }

    static (GameObject, GameObject) BuildParticles()
    {
        GameObject Make(string name, int count, float speedMax, float sizeMax, float life, float radius)
        {
            var go = new GameObject(name);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.4f; main.loop = false; main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMax * 0.3f, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMax * 0.4f, sizeMax);
            main.gravityModifier = 1.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Hemisphere; shape.radius = radius;
            var col = ps.sizeOverLifetime; col.enabled = true; col.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.2f));
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = M("Particle_Paint"); r.shadowCastingMode = ShadowCastingMode.Off;
            return Save(go, name);
        }
        // muzzle puff: few particles, no gravity, short life
        var puff = Make("FX_MuzzlePuff", 7, 1.8f, 0.07f, 0.18f, 0.01f);
        var tmp = (GameObject)PrefabUtility.InstantiatePrefab(puff);
        var pm = tmp.GetComponent<ParticleSystem>().main; pm.gravityModifier = 0f;
        var sh = tmp.GetComponent<ParticleSystem>().shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 18f;
        PrefabUtility.ApplyPrefabInstance(tmp, InteractionMode.AutomatedAction);
        Object.DestroyImmediate(tmp);
        muzzlePuff = puff;
        return (Make("FX_PaintBurst", 14, 4f, 0.12f, 0.5f, 0.05f), Make("FX_PaintExplosion", 90, 11f, 0.35f, 1.1f, 0.6f));
    }

    static SplatDecal BuildSplat()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "Splat";
        Object.DestroyImmediate(go.GetComponent<Collider>());
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = M("Splat_1");
        r.shadowCastingMode = ShadowCastingMode.Off;
        var sd = go.AddComponent<SplatDecal>();
        sd.variants = new[] { M("Splat_1"), M("Splat_2"), M("Splat_3"), M("Splat_4") };
        return Save(go, "Splat").GetComponent<SplatDecal>();
    }

    static Paintball BuildPaintball(SplatDecal splat, GameObject burst)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Paintball";
        go.transform.localScale = Vector3.one * 0.08f;
        go.GetComponent<Renderer>().sharedMaterial = M("Paintball");
        go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        var rb = go.AddComponent<Rigidbody>();
        rb.mass = 0.02f;
        rb.linearDamping = 0.05f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var trail = go.AddComponent<TrailRenderer>();
        trail.time = 0.07f; trail.startWidth = 0.06f; trail.endWidth = 0f;
        trail.sharedMaterial = M("Particle_Paint"); trail.shadowCastingMode = ShadowCastingMode.Off;
        var pb = go.AddComponent<Paintball>();
        pb.splatPrefab = splat;
        pb.burstPrefab = burst;
        SetLayer(go, "Paintball");
        return Save(go, "Paintball").GetComponent<Paintball>();
    }

    static void BuildPickups()
    {
        GameObject Base(string name, Pickup.Kind kind)
        {
            var root = new GameObject(name);
            var col = root.AddComponent<SphereCollider>(); col.isTrigger = true; col.radius = 0.9f; col.center = Vector3.up * 0.6f;
            var p = root.AddComponent<Pickup>(); p.kind = kind;
            var ring = Prim(PrimitiveType.Cylinder, "Glow_Ring", root.transform, Vector3.up * 0.02f, new Vector3(1.3f, 0.02f, 1.3f), "Pickup_Ring");
            ring.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return root;
        }
        // Health: white box with red cross
        var h = Base("Pickup_Health", Pickup.Kind.Health);
        var hv = new GameObject("Visual"); hv.transform.SetParent(h.transform, false); hv.transform.localPosition = Vector3.up * 0.4f;
        Prim(PrimitiveType.Cube, "Box", hv.transform, Vector3.zero, new Vector3(0.55f, 0.55f, 0.55f), "Pickup_Health");
        Prim(PrimitiveType.Cube, "Cross_V", hv.transform, Vector3.zero, new Vector3(0.14f, 0.42f, 0.57f), "Pickup_Red");
        Prim(PrimitiveType.Cube, "Cross_H", hv.transform, Vector3.zero, new Vector3(0.42f, 0.14f, 0.57f), "Pickup_Red");
        Prim(PrimitiveType.Cube, "Cross_V2", hv.transform, Vector3.zero, new Vector3(0.57f, 0.42f, 0.14f), "Pickup_Red");
        Prim(PrimitiveType.Cube, "Cross_H2", hv.transform, Vector3.zero, new Vector3(0.57f, 0.14f, 0.42f), "Pickup_Red");
        hv.AddComponent<Animator>().runtimeAnimatorController = pickupController;
        Save(h, "Pickup_Health");

        // Ammo: green box with paintballs on top
        var a = Base("Pickup_Ammo", Pickup.Kind.Ammo);
        var av = new GameObject("Visual"); av.transform.SetParent(a.transform, false); av.transform.localPosition = Vector3.up * 0.4f;
        Prim(PrimitiveType.Cube, "Box", av.transform, Vector3.zero, new Vector3(0.7f, 0.35f, 0.45f), "Pickup_Ammo");
        string[] cols = { "Gun_Blue", "Gun_Orange", "Barrel", "Pickup_Red" };
        for (int i = 0; i < 4; i++)
            Prim(PrimitiveType.Sphere, "Ball", av.transform, new Vector3(-0.24f + i * 0.16f, 0.25f, 0), Vector3.one * 0.15f, cols[i]);
        av.AddComponent<Animator>().runtimeAnimatorController = pickupController;
        Save(a, "Pickup_Ammo");
    }

    static void BuildBarrel(SplatDecal splat, GameObject explosion)
    {
        var go = new GameObject("Paint_Barrel");
        var col = go.AddComponent<CapsuleCollider>(); col.height = 1.1f; col.radius = 0.38f; col.center = Vector3.up * 0.55f;
        Prim(PrimitiveType.Cylinder, "Body", go.transform, Vector3.up * 0.55f, new Vector3(0.75f, 0.55f, 0.75f), "Barrel");
        Prim(PrimitiveType.Cylinder, "Ring_Top", go.transform, Vector3.up * 0.9f, new Vector3(0.78f, 0.03f, 0.78f), "Metal_Dark");
        Prim(PrimitiveType.Cylinder, "Ring_Bottom", go.transform, Vector3.up * 0.2f, new Vector3(0.78f, 0.03f, 0.78f), "Metal_Dark");
        Prim(PrimitiveType.Sphere, "Paint_Drip", go.transform, new Vector3(0.2f, 1.08f, 0.1f), new Vector3(0.3f, 0.08f, 0.3f), "Gun_Orange");
        var h = go.AddComponent<Health>(); h.team = Team.Neutral; h.maxHealth = 30f;
        var b = go.AddComponent<PaintBarrel>(); b.splatPrefab = splat; b.explosionPrefab = explosion;
        Save(go, "Paint_Barrel");
    }

    static void BuildDestination()
    {
        var go = new GameObject("Destination");
        var col = go.AddComponent<BoxCollider>(); col.isTrigger = true; col.size = new Vector3(4.5f, 4f, 4.5f); col.center = Vector3.up * 2f;
        var ring = Prim(PrimitiveType.Cylinder, "Ring", go.transform, Vector3.up * 0.05f, new Vector3(4.5f, 0.05f, 4.5f), "Destination_Glow");
        var beam = Prim(PrimitiveType.Cylinder, "Beam", go.transform, Vector3.up * 15f, new Vector3(2.2f, 15f, 2.2f), "Destination_Glow");
        beam.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        ring.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        Prim(PrimitiveType.Cylinder, "Pole", go.transform, Vector3.up * 2f, new Vector3(0.08f, 2f, 0.08f), "Flag_Pole");
        var flag = Prim(PrimitiveType.Cube, "Flag", go.transform, new Vector3(0.6f, 3.5f, 0), new Vector3(1.1f, 0.7f, 0.04f), "Flag");
        var d = go.AddComponent<Destination>();
        d.glowRenderers = new[] { ring.GetComponent<Renderer>(), beam.GetComponent<Renderer>(), flag.GetComponent<Renderer>() };
        Save(go, "Destination");
    }

    // ------------------------------------------------------------------ CHARACTERS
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

            // Animator with Idle/Walk/Run blend tree
            foreach (var legacy in body.GetComponentsInChildren<Animation>()) Object.DestroyImmediate(legacy);
            var animator = body.GetComponent<Animator>();
            if (animator == null) animator = body.AddComponent<Animator>();
            animator.runtimeAnimatorController = LocomotionController(file);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }
        else
        {
            // fallback if the model could not be imported: simple capsule soldier
            Debug.LogWarning("[Paint Strike] Model " + file + " not found / not imported (is glTFast installed?). Using a capsule.");
            body = new GameObject("Body");
            body.transform.SetParent(parent, false);
            Prim(PrimitiveType.Capsule, "Torso", body.transform, Vector3.up * 0.9f, new Vector3(0.6f, 0.9f, 0.6f), "Blue_Paint");
            Prim(PrimitiveType.Sphere, "Head", body.transform, Vector3.up * 1.62f, Vector3.one * 0.32f, "White_Plastic");
            Prim(PrimitiveType.Cube, "Visor", body.transform, new Vector3(0, 1.64f, 0.14f), new Vector3(0.26f, 0.1f, 0.08f), "Metal_Dark");
        }
        foreach (var c in body.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        return body;
    }

    static readonly System.Collections.Generic.Dictionary<string, RuntimeAnimatorController> locoCache = new System.Collections.Generic.Dictionary<string, RuntimeAnimatorController>();

    /// Builds an Animator Controller with a 1D Blend Tree (Speed: 0 idle, 2 walk, 6 run)
    /// from the animation clips inside the imported model.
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
        tree.AddChild(idle, 0f);
        tree.AddChild(walk, 2f);
        tree.AddChild(run, 6f);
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

    static Bounds GetBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    /// Paintball marker made from primitives. Returns the Muzzle transform.
    static Transform GunModel(Transform parent, string accent, float scale)
    {
        var g = new GameObject("GunModel");
        g.transform.SetParent(parent, false);
        g.transform.localScale = Vector3.one * scale;
        Prim(PrimitiveType.Cube, "Body", g.transform, new Vector3(0, 0, 0.05f), new Vector3(0.07f, 0.11f, 0.34f), "Gun_Body");
        Prim(PrimitiveType.Cylinder, "Barrel", g.transform, new Vector3(0, 0.02f, 0.38f), new Vector3(0.035f, 0.17f, 0.035f), "Gun_Body", new Vector3(90, 0, 0));
        Prim(PrimitiveType.Sphere, "Hopper", g.transform, new Vector3(0, 0.13f, 0.08f), new Vector3(0.13f, 0.12f, 0.17f), accent);
        Prim(PrimitiveType.Cube, "Grip", g.transform, new Vector3(0, -0.09f, -0.02f), new Vector3(0.05f, 0.12f, 0.06f), "Gun_Body", new Vector3(15, 0, 0));
        Prim(PrimitiveType.Cube, "Fore_Grip", g.transform, new Vector3(0, -0.07f, 0.17f), new Vector3(0.04f, 0.08f, 0.05f), "Gun_Body");
        Prim(PrimitiveType.Cylinder, "Air_Tank", g.transform, new Vector3(0, -0.01f, -0.22f), new Vector3(0.07f, 0.11f, 0.07f), "Metal_Grey", new Vector3(90, 0, 0));
        Prim(PrimitiveType.Cube, "Stripe", g.transform, new Vector3(0, 0.056f, 0.05f), new Vector3(0.072f, 0.012f, 0.3f), accent);
        foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
        var muzzle = new GameObject("Muzzle").transform;
        muzzle.SetParent(g.transform, false);
        muzzle.localPosition = new Vector3(0, 0.02f, 0.58f);
        return muzzle;
    }

    static void BuildPlayer(Paintball ball)
    {
        var root = new GameObject("Player");
        var cc = root.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0, 0.92f, 0); cc.stepOffset = 0.4f; cc.skinWidth = 0.05f;
        var h = root.AddComponent<Health>(); h.team = Team.Player; h.maxHealth = 100f;

        var body = AddModel(root.transform, "Soldier.glb", 1.8f, PlayerModelYaw);
        var anim = root.AddComponent<CharacterAnimator>();

        var holderGO = new GameObject("Gun_ThirdPerson");
        holderGO.transform.SetParent(root.transform, false);
        holderGO.transform.localPosition = new Vector3(0.25f, 1.25f, 0.35f);
        Transform muzzle = GunModel(holderGO.transform, "Gun_Blue", 1.35f);
        var holder = holderGO.AddComponent<HandAttach>();
        holder.hand = HandAttach.FindRightHand(body.transform);

        var gun = root.AddComponent<PaintGun>();
        gun.paintballPrefab = ball; gun.muzzle = muzzle; gun.team = Team.Player;
        gun.paintColor = new Color(0.1f, 0.55f, 1f);
        gun.damage = 34f; gun.fireRate = 7f; gun.magSize = 30; gun.reserveAmmo = 150; gun.spread = 0.5f;
        gun.muzzleFxPrefab = muzzlePuff;

        var pc = root.AddComponent<PlayerController>();
        pc.controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(Root + "/PaintStrikeControls.inputactions");
        pc.bodyRoot = body.transform; pc.gun = gun; pc.tpGunHolder = holder; pc.tpMuzzle = muzzle; pc.anim = anim;

        SetLayer(root, "Player");
        Save(root, "Player");
    }

    static void BuildBot(Paintball ball, bool boss)
    {
        float scale = boss ? 1.45f : 1f;
        var root = new GameObject(boss ? "Boss" : "Bot");
        var col = root.AddComponent<CapsuleCollider>(); col.height = 1.8f * scale; col.radius = 0.38f * scale; col.center = Vector3.up * 0.9f * scale;
        var rb = root.AddComponent<Rigidbody>(); rb.isKinematic = true;
        var agent = root.AddComponent<NavMeshAgent>();
        agent.radius = 0.4f * scale; agent.height = 1.8f * scale; agent.speed = boss ? 3.2f : 3.5f;
        agent.angularSpeed = 540f; agent.acceleration = 14f; agent.stoppingDistance = 0.5f;
        var h = root.AddComponent<Health>(); h.team = Team.Enemy; h.maxHealth = boss ? 650f : 100f;

        var body = AddModel(root.transform, "Xbot.glb", 1.8f * scale, BotModelYaw);
        // team colours: orange bots, red boss
        foreach (var r in body.GetComponentsInChildren<Renderer>())
        {
            bool joints = r.name.ToLower().Contains("joint");
            var m = M(boss ? (joints ? "Boss_Joints" : "Boss_Body") : (joints ? "Bot_Joints" : "Bot_Body"));
            var arr = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < arr.Length; i++) arr[i] = m;
            r.sharedMaterials = arr;
        }
        if (boss)
        {
            // glowing crown so the boss is easy to spot
            Prim(PrimitiveType.Cylinder, "Boss_Crown", root.transform, Vector3.up * (1.8f * scale + 0.25f), new Vector3(0.5f, 0.06f, 0.5f), "Boss_Glow");
        }
        var anim = root.AddComponent<CharacterAnimator>();

        var eyes = new GameObject("Eyes").transform; eyes.SetParent(root.transform, false); eyes.localPosition = Vector3.up * 1.6f * scale;

        var holderGO = new GameObject("Gun_ThirdPerson");
        holderGO.transform.SetParent(root.transform, false);
        holderGO.transform.localPosition = new Vector3(0.25f, 1.25f, 0.35f) * scale;
        Transform muzzle = GunModel(holderGO.transform, boss ? "Boss_Glow" : "Gun_Orange", 1.35f * scale);
        var holder = holderGO.AddComponent<HandAttach>();
        holder.hand = HandAttach.FindRightHand(body.transform);

        var gun = root.AddComponent<PaintGun>();
        gun.paintballPrefab = ball; gun.muzzle = muzzle; gun.team = Team.Enemy; gun.infiniteAmmo = true;
        gun.paintColor = boss ? new Color(0.9f, 0.1f, 0.6f) : new Color(1f, 0.45f, 0.05f);
        gun.damage = boss ? 12f : 10f; gun.fireRate = boss ? 6f : 1.8f; gun.magSize = boss ? 40 : 12; gun.reloadTime = boss ? 2.5f : 2f;
        gun.muzzleSpeed = 40f; gun.spread = boss ? 3.5f : 1.2f;
        gun.muzzleFxPrefab = muzzlePuff;

        var ai = root.AddComponent<BotAI>();
        ai.gun = gun; ai.gunHolder = holder; ai.anim = anim; ai.eyes = eyes; ai.isBoss = boss;
        ai.scoreValue = boss ? 1500 : 100;
        ai.sightRange = boss ? 70f : 40f; ai.attackRange = boss ? 30f : 22f;
        ai.sightMask = ~LayerMask.GetMask("Enemy", "Paintball", "Ignore Raycast");

        SetLayer(root, "Enemy");
        Save(root, boss ? "Boss" : "Bot");
    }
}
#endif
