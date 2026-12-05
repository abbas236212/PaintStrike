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

    static GameObject paintExplosion;

    // paint grenade: small yellow ball with a dark cap (Rigidbody, thrown in an arc)
    static void BuildGrenade(SplatDecal splat, GameObject explosion)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Paint_Grenade";
        go.transform.localScale = Vector3.one * 0.2f;
        go.GetComponent<Renderer>().sharedMaterial = M("Barrel");
        Prim(PrimitiveType.Cylinder, "Cap", go.transform, new Vector3(0, 0.5f, 0), new Vector3(0.45f, 0.2f, 0.45f), "Metal_Dark");
        var rb = go.AddComponent<Rigidbody>(); rb.mass = 0.4f; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        var g = go.AddComponent<PaintGrenade>(); g.explosionPrefab = explosion; g.splatPrefab = splat;
        Save(go, "Paint_Grenade");
    }

    // statue pedestal: dark stone base + gold ring
    static void BuildPedestal()
    {
        var go = new GameObject("Statue_Pedestal");
        Prim(PrimitiveType.Cylinder, "Base", go.transform, Vector3.up * 0.12f, new Vector3(1.25f, 0.12f, 1.25f), "Pedestal_Stone");
        Prim(PrimitiveType.Cylinder, "Top", go.transform, Vector3.up * 0.29f, new Vector3(1.05f, 0.06f, 1.05f), "Pedestal_Stone");
        Prim(PrimitiveType.Cylinder, "Gold_Ring", go.transform, Vector3.up * 0.235f, new Vector3(1.1f, 0.012f, 1.1f), "Statue_Gold");
        Prim(PrimitiveType.Cube, "Plaque", go.transform, new Vector3(0, 0.12f, 0.62f), new Vector3(0.45f, 0.14f, 0.02f), "Statue_Gold");
        var col = go.AddComponent<BoxCollider>(); col.size = new Vector3(1.2f, 0.35f, 1.2f); col.center = Vector3.up * 0.175f;
        Save(go, "Statue_Pedestal");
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
        paintExplosion = particle.Item2;
        BuildGrenade(splat, particle.Item2);
        BuildDestination();
        BuildPedestal();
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
        // victory paint fireworks
        var conf = Make("FX_Confetti", 140, 9f, 0.16f, 2.2f, 0.2f);
        var ctmp = (GameObject)PrefabUtility.InstantiatePrefab(conf);
        var cm = ctmp.GetComponent<ParticleSystem>().main; cm.gravityModifier = 0.5f; cm.useUnscaledTime = true;
        var csh = ctmp.GetComponent<ParticleSystem>().shape; csh.shapeType = ParticleSystemShapeType.Sphere;
        PrefabUtility.ApplyPrefabInstance(ctmp, InteractionMode.AutomatedAction);
        Object.DestroyImmediate(ctmp);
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

        // Power-up (Paint Rage): glowing golden star
        var pw = Base("Pickup_Power", Pickup.Kind.PowerUp);
        var pv = new GameObject("Visual"); pv.transform.SetParent(pw.transform, false); pv.transform.localPosition = Vector3.up * 0.5f;
        Prim(PrimitiveType.Sphere, "Core", pv.transform, Vector3.zero, Vector3.one * 0.38f, "Boss_Glow");
        for (int i = 0; i < 4; i++)
            Prim(PrimitiveType.Cube, "Spike", pv.transform, Vector3.zero, new Vector3(0.12f, 0.75f, 0.12f), "Boss_Glow", new Vector3(0, 0, i * 45f));
        Prim(PrimitiveType.Cylinder, "Halo", pv.transform, Vector3.zero, new Vector3(0.8f, 0.01f, 0.8f), "Statue_Gold", new Vector3(90, 0, 0));
        pv.AddComponent<Animator>().runtimeAnimatorController = pickupController;
        var light = new GameObject("Glow_Light").AddComponent<Light>();
        light.transform.SetParent(pv.transform, false); light.type = LightType.Point; light.color = new Color(1f, 0.8f, 0.2f); light.range = 4f; light.intensity = 2f;
        Save(pw, "Pickup_Power");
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
        MinimapIcon(go.transform, "Icon_Flag", 14f);
        var d = go.AddComponent<Destination>();
        d.glowRenderers = new[] { ring.GetComponent<Renderer>(), beam.GetComponent<Renderer>(), flag.GetComponent<Renderer>() };
        Save(go, "Destination");
    }
}
#endif
