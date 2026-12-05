#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// EDITOR TOOL: builds the whole game (materials, prefabs, map, UI and the 3 scenes)
/// from code, so everything is consistent and can be rebuilt with one click.
/// Menu: Paint Strike > Build Everything
/// This file = setup + materials + helper functions.
/// </summary>
public static partial class PaintStrikeBuilder
{
    public const string Root = "Assets/_PaintStrike";
    static Shader lit;
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

    [MenuItem("Paint Strike/Build Everything", priority = 0)]
    public static void BuildEverything()
    {
        if (!EditorUtility.DisplayDialog("Paint Strike", "Build materials, prefabs and all 3 scenes?\n(Scenes in _PaintStrike/Scenes will be replaced.)", "Build", "Cancel"))
            return;
        BuildAll();
    }

    /// Same as Build Everything but without the confirm dialog.
    [MenuItem("Paint Strike/Build Everything (no dialog)", priority = 1)]
    public static void BuildAll()
    {
        try
        {
            EditorUtility.DisplayProgressBar("Paint Strike", "Project setup...", 0.05f);
            SetupProject();
            EditorUtility.DisplayProgressBar("Paint Strike", "Materials...", 0.15f);
            BuildMaterials();
            EditorUtility.DisplayProgressBar("Paint Strike", "Animations...", 0.25f);
            BuildAnimations();
            EditorUtility.DisplayProgressBar("Paint Strike", "Prefabs...", 0.35f);
            BuildPrefabs();
            EditorUtility.DisplayProgressBar("Paint Strike", "Scenes...", 0.55f);
            BuildScenes();
            Debug.Log("<color=#3c3>[Paint Strike] Build complete!</color> Open Scenes/MainMenu and press Play.");
        }
        finally { EditorUtility.ClearProgressBar(); }
    }

    // ------------------------------------------------------------------ SETUP
    static void SetupProject()
    {
        lit = Shader.Find("Universal Render Pipeline/Lit");
        EnsureFolder(Root + "/Materials");
        EnsureFolder(Root + "/Prefabs");
        EnsureFolder(Root + "/Scenes");
        EnsureFolder(Root + "/Animations");
        EnsureFolder(Root + "/Models/Generated");

        EnsureLayer("Player");
        EnsureLayer("Enemy");
        EnsureLayer("Paintball");
        EnsureLayer("Minimap");

        PlayerSettings.companyName = "Riphah GP Team";
        PlayerSettings.productName = "Paint Strike";

        // UI sprites
        foreach (string file in Directory.GetFiles(Root + "/UI/Sprites", "*.png"))
        {
            string p = file.Replace("\\", "/");
            var ti = (TextureImporter)AssetImporter.GetAtPath(p);
            if (ti == null) continue;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            if (p.Contains("panel_round")) ti.spriteBorder = new Vector4(22, 22, 22, 22);
            if (p.Contains("button_round") || p.Contains("outline_round")) ti.spriteBorder = new Vector4(16, 16, 16, 16);
            ti.SaveAndReimport();
        }
        // world textures
        foreach (string file in Directory.GetFiles(Root + "/Materials/Textures", "*.png"))
        {
            string p = file.Replace("\\", "/");
            var ti = (TextureImporter)AssetImporter.GetAtPath(p);
            if (ti == null) continue;
            bool splat = p.Contains("splat");
            ti.textureType = TextureImporterType.Default;
            ti.wrapMode = splat ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            ti.alphaIsTransparency = splat;
            ti.anisoLevel = 4;
            ti.SaveAndReimport();
        }
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace("\\", "/");
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static void EnsureLayer(string name)
    {
        if (LayerMask.NameToLayer(name) >= 0) return;
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tagManager.FindProperty("layers");
        for (int i = 8; i < 32; i++)
        {
            var p = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(p.stringValue)) { p.stringValue = name; break; }
        }
        tagManager.ApplyModifiedProperties();
    }

    public static void SetLayer(GameObject go, string layer)
    {
        int l = LayerMask.NameToLayer(layer);
        if (l < 0) return;
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = l;
    }

    // ------------------------------------------------------------------ MATERIALS
    static Texture2D Tex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Materials/Textures/" + name + ".png");
    public static Sprite Spr(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/UI/Sprites/" + name + ".png");
    public static Font FontAsset(string name) => AssetDatabase.LoadAssetAtPath<Font>(Root + "/UI/Fonts/" + name + ".ttf");

    /// Create (or update) a URP Lit material asset.
    static Material Mat(string name, Color color, string tex = null, float smooth = 0.25f, float metal = 0f)
    {
        string path = Root + "/Materials/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, path); }
        m.shader = lit;
        m.SetColor("_BaseColor", color);
        m.SetTexture("_BaseMap", tex != null ? Tex(tex) : null);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metal);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        mats[name] = m;
        return m;
    }

    static void MakeEmissive(Material m, Color c, float intensity)
    {
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", c * intensity);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
    }

    static void MakeTransparent(Material m)
    {
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
    }

    static void MakeCutout(Material m)
    {
        m.SetFloat("_AlphaClip", 1f);
        m.SetFloat("_Cutoff", 0.5f);
        m.EnableKeyword("_ALPHATEST_ON");
        m.SetOverrideTag("RenderType", "TransparentCutout");
        m.renderQueue = (int)RenderQueue.AlphaTest;
    }

    public static Material M(string name) => mats.TryGetValue(name, out var m) ? m : null;

    // texture tile size in metres for each material (used for world-scale UVs)
    static readonly Dictionary<string, float> tileSize = new Dictionary<string, float>();

    static void BuildMaterials()
    {
        mats.Clear();
        tileSize.Clear();
        void T(string n, float s) => tileSize[n] = s;

        Mat("Ground_Concrete", Color.white, "concrete", 0.1f); T("Ground_Concrete", 8f);
        Mat("Asphalt", Color.white, "asphalt", 0.15f); T("Asphalt", 8f);
        Mat("Road", Color.white, "road", 0.15f); T("Road", 12f);
        Mat("Grass", Color.white, "grass", 0.05f); T("Grass", 6f);
        Mat("Sand", Color.white, "sand", 0.05f); T("Sand", 4f);
        Mat("Brick", Color.white, "brick", 0.1f); T("Brick", 3f);
        Mat("Apartment", Color.white, "apartment", 0.1f); T("Apartment", 6f);
        Mat("Roof", Color.white, "roof", 0.2f); T("Roof", 3f);
        Mat("Concrete", new Color(0.92f, 0.91f, 0.88f), "concrete", 0.1f); T("Concrete", 4f);
        Mat("Crate", Color.white, "crate", 0.1f); T("Crate", 1.4f);
        Mat("YellowMetal", Color.white, "yellowmetal", 0.4f, 0.2f); T("YellowMetal", 2f);
        var water = Mat("Water", Color.white, "water", 0.9f); T("Water", 20f);

        // shipping container colours (corrugated texture tinted)
        Color[] cont = {
            new Color(0.85f,0.2f,0.18f), new Color(0.15f,0.45f,0.8f), new Color(0.2f,0.62f,0.35f),
            new Color(0.95f,0.55f,0.12f), new Color(0.1f,0.62f,0.65f), new Color(0.93f,0.8f,0.2f),
            new Color(0.92f,0.92f,0.9f), new Color(0.55f,0.16f,0.2f) };
        for (int i = 0; i < cont.Length; i++) { Mat("Container_" + i, cont[i], "container", 0.35f, 0.3f); T("Container_" + i, 6f); }

        Mat("Metal_Dark", new Color(0.22f, 0.24f, 0.27f), null, 0.5f, 0.6f);
        Mat("Metal_Grey", new Color(0.62f, 0.64f, 0.66f), null, 0.45f, 0.5f);
        Mat("Crane_Yellow", new Color(1f, 0.78f, 0.1f), null, 0.4f, 0.3f);
        Mat("Crane_Red", new Color(0.86f, 0.2f, 0.15f), null, 0.4f, 0.3f);
        Mat("Orange_Plastic", new Color(1f, 0.45f, 0.08f), null, 0.5f);
        Mat("White_Plastic", new Color(0.95f, 0.95f, 0.95f), null, 0.5f);
        Mat("Blue_Paint", new Color(0.18f, 0.48f, 0.85f), null, 0.4f);
        Mat("Glass", new Color(0.55f, 0.75f, 0.9f), null, 0.9f, 0.1f);
        Mat("Wood", new Color(0.55f, 0.38f, 0.22f), null, 0.15f);
        Mat("Leaves", new Color(0.3f, 0.62f, 0.25f), null, 0.1f);
        Mat("Leaves_Dark", new Color(0.2f, 0.5f, 0.2f), null, 0.1f);
        Mat("Tyre", new Color(0.08f, 0.08f, 0.09f), null, 0.2f);
        string[] carCols = { "Car_Red", "Car_Blue", "Car_White", "Car_Yellow" };
        Color[] carC = { new Color(0.8f, 0.12f, 0.12f), new Color(0.15f, 0.35f, 0.75f), new Color(0.92f, 0.92f, 0.92f), new Color(0.95f, 0.75f, 0.15f) };
        for (int i = 0; i < 4; i++) Mat(carCols[i], carC[i], null, 0.75f, 0.4f);

        // characters / gameplay
        Mat("Bot_Body", new Color(1f, 0.5f, 0.12f), null, 0.55f, 0.1f);
        Mat("Bot_Joints", new Color(0.16f, 0.17f, 0.2f), null, 0.4f, 0.3f);
        Mat("Boss_Body", new Color(0.82f, 0.08f, 0.15f), null, 0.6f, 0.2f);
        Mat("Boss_Joints", new Color(0.08f, 0.08f, 0.1f), null, 0.5f, 0.5f);
        var bossGlow = Mat("Boss_Glow", new Color(1f, 0.85f, 0.2f), null, 0.6f); MakeEmissive(bossGlow, new Color(1f, 0.7f, 0.1f), 3f);
        Mat("Gun_Body", new Color(0.18f, 0.2f, 0.23f), null, 0.55f, 0.5f);
        Mat("Gun_Blue", new Color(0.15f, 0.6f, 1f), null, 0.6f);
        Mat("Gun_Orange", new Color(1f, 0.45f, 0.1f), null, 0.6f);
        Mat("Paintball", Color.white, null, 0.85f);
        Mat("Statue_Marble", new Color(0.88f, 0.87f, 0.84f), "concrete", 0.55f);
        Mat("Statue_Gold", new Color(1f, 0.76f, 0.22f), null, 0.75f, 0.9f);
        Mat("Pedestal_Stone", new Color(0.35f, 0.36f, 0.4f), "concrete", 0.3f);
        Mat("Barrel", new Color(1f, 0.82f, 0.1f), null, 0.5f, 0.2f);
        Mat("Pickup_Health", new Color(0.97f, 0.97f, 0.97f), null, 0.6f);
        Mat("Pickup_Red", new Color(0.92f, 0.15f, 0.15f), null, 0.5f);
        Mat("Pickup_Ammo", new Color(0.3f, 0.38f, 0.22f), null, 0.4f);
        var ring = Mat("Pickup_Ring", new Color(1f, 1f, 1f, 0.6f), null, 0.5f); MakeEmissive(ring, Color.white, 1.5f); MakeTransparent(ring);
        var glow = Mat("Destination_Glow", new Color(0.2f, 1f, 0.35f, 0.45f), null, 0.5f); MakeEmissive(glow, new Color(0.2f, 1f, 0.35f), 2f); MakeTransparent(glow);
        Mat("Flag_Pole", new Color(0.9f, 0.9f, 0.9f), null, 0.6f, 0.6f);
        var flag = Mat("Flag", new Color(0.2f, 1f, 0.35f), null, 0.3f); MakeEmissive(flag, new Color(0.2f, 1f, 0.35f), 1.2f);

        // minimap icons (unlit, only seen by the minimap camera)
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
        void Icon(string n, Color c, string sprite)
        {
            string path = Root + "/Materials/" + n + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(unlit); AssetDatabase.CreateAsset(m, path); }
            m.shader = unlit;
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/UI/Sprites/" + sprite + ".png"));
            m.SetColor("_BaseColor", c);
            MakeCutout(m);
            EditorUtility.SetDirty(m);
            mats[n] = m;
        }
        Icon("Icon_Player", new Color(0.2f, 0.65f, 1f), "icon_arrow");
        Icon("Icon_Enemy", new Color(1f, 0.25f, 0.15f), "circle");
        Icon("Icon_Boss", new Color(0.75f, 0f, 0.35f), "icon_skull");
        Icon("Icon_Flag", new Color(0.2f, 1f, 0.35f), "icon_flag");

        // paint splats (cut-out so they look sharp)
        for (int i = 1; i <= 4; i++)
        {
            var s = Mat("Splat_" + i, Color.white, "splat" + i, 0.7f);
            MakeCutout(s);
        }

        // particles
        var pm = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Particle_Paint.mat");
        Shader ps = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (pm == null) { pm = new Material(ps); AssetDatabase.CreateAsset(pm, Root + "/Materials/Particle_Paint.mat"); }
        pm.shader = ps;
        pm.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/UI/Sprites/circle.png"));
        pm.SetFloat("_Surface", 1f);
        MakeTransparent(pm);
        mats["Particle_Paint"] = pm;

        // bright sky
        var sky = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Sky.mat");
        Shader skyShader = Shader.Find("Skybox/Procedural");
        if (sky == null) { sky = new Material(skyShader); AssetDatabase.CreateAsset(sky, Root + "/Materials/Sky.mat"); }
        sky.SetColor("_SkyTint", new Color(0.45f, 0.65f, 0.95f));
        sky.SetColor("_GroundColor", new Color(0.6f, 0.62f, 0.62f));
        sky.SetFloat("_AtmosphereThickness", 0.75f);
        sky.SetFloat("_Exposure", 1.35f);
        sky.SetFloat("_SunSize", 0.05f);
        mats["Sky"] = sky;

        AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------------ MESHES WITH WORLD-SCALE UVs
    // A normal Unity cube stretches its texture when scaled. These cubes get UVs based on their real
    // size, so bricks/containers keep the right size on every wall.
    static readonly Dictionary<string, Mesh> meshCache = new Dictionary<string, Mesh>();
    static Mesh meshContainerAsset;

    static Mesh BoxMesh(Vector3 size, float tile)
    {
        string key = $"{size.x:0.##}_{size.y:0.##}_{size.z:0.##}_{tile:0.##}";
        if (meshCache.TryGetValue(key, out Mesh cached)) return cached;

        var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>(); var normals = new List<Vector3>();
        Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        foreach (Vector3 n in dirs)
        {
            // choose two axes along the face: sides use (horizontal, up), top/bottom use (x, z)
            Vector3 u, v;
            if (Mathf.Abs(n.y) > 0.5f) { u = Vector3.right; v = Vector3.forward; }
            else { u = Vector3.Cross(Vector3.up, n); v = Vector3.up; }
            float su = Mathf.Abs(Vector3.Dot(u, size)), sv = Mathf.Abs(Vector3.Dot(v, size));
            Vector3 c = n * 0.5f;
            int start = verts.Count;
            Vector3[] corners = { c - u * 0.5f - v * 0.5f, c - u * 0.5f + v * 0.5f, c + u * 0.5f + v * 0.5f, c + u * 0.5f - v * 0.5f };
            Vector2[] uvc = { new Vector2(0, 0), new Vector2(0, sv / tile), new Vector2(su / tile, sv / tile), new Vector2(su / tile, 0) };
            for (int i = 0; i < 4; i++) { verts.Add(corners[i]); uvs.Add(uvc[i]); normals.Add(n); }
            // make sure the triangles face outward
            Vector3 faceN = Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]);
            if (Vector3.Dot(faceN, n) > 0) tris.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            else tris.AddRange(new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
        }
        var mesh = new Mesh { name = "Box_" + key };
        mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0); mesh.SetNormals(normals);
        mesh.RecalculateTangents(); mesh.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(mesh, meshContainerAsset);
        meshCache[key] = mesh;
        return mesh;
    }

    static void BeginMeshes()
    {
        meshCache.Clear();
        string path = Root + "/Models/Generated/MapMeshes.asset";
        AssetDatabase.DeleteAsset(path);
        meshContainerAsset = new Mesh { name = "MapMeshes" };
        AssetDatabase.CreateAsset(meshContainerAsset, path);
    }

    // ------------------------------------------------------------------ SHAPE HELPERS
    /// Textured box. 'pos' is the CENTRE of the bottom face (easier for placing on the ground).
    public static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, string mat, float rotY = 0f, bool collider = true)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos + Vector3.up * size.y * 0.5f;
        go.transform.localRotation = Quaternion.Euler(0, rotY, 0);
        go.transform.localScale = size;
        float tile = tileSize.TryGetValue(mat, out float t) ? t : 0f;
        go.AddComponent<MeshFilter>().sharedMesh = tile > 0 ? BoxMesh(size, tile) : PrimitiveMesh(PrimitiveType.Cube);
        go.AddComponent<MeshRenderer>().sharedMaterial = M(mat);
        if (collider) go.AddComponent<BoxCollider>();
        return go;
    }

    static readonly Dictionary<PrimitiveType, Mesh> primMeshes = new Dictionary<PrimitiveType, Mesh>();
    static Mesh PrimitiveMesh(PrimitiveType type)
    {
        if (primMeshes.TryGetValue(type, out Mesh m) && m != null) return m;
        var tmp = GameObject.CreatePrimitive(type);
        m = tmp.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(tmp);
        primMeshes[type] = m;
        return m;
    }

    /// Simple primitive (cylinder, sphere...) with a material. Position = centre.
    public static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, string mat, Vector3 euler = default, bool collider = false)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = M(mat);
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        else if (type == PrimitiveType.Sphere || type == PrimitiveType.Cylinder)
        {
            // Unity's sphere/capsule colliders do not stretch with non-uniform scale
            // (a flat sand pile got a huge round collider). A MeshCollider matches the shape exactly.
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.AddComponent<MeshCollider>();
        }
        return go;
    }
}
#endif
