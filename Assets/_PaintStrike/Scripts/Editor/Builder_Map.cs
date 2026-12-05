#if UNITY_EDITOR
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds the map: Container Port (west) + Construction Site (middle) + Brick Town (east).
/// Bright daytime theme. Everything is made from textured boxes and primitives.
/// </summary>
public static partial class PaintStrikeBuilder
{
    // Mission level routes (start -> destination). Kept free of buildings.
    public static readonly Vector3[] LevelStarts = {
        new Vector3(-60, 0, -88), new Vector3(-18, 0, -88), new Vector3(42, 0, -88), new Vector3(-88, 0, -22), new Vector3(0, 0, -88) };
    public static readonly Vector3[] LevelDestinations = {
        new Vector3(-60, 0, 86), new Vector3(4, 0, 74), new Vector3(70, 0, 84), new Vector3(88, 0, 22), new Vector3(62, 0, 44) };
    public static readonly Vector3 FreeStyleSpawn = new Vector3(0, 0, -4);
    public static readonly Vector3[] BotSpawnPoints = {
        new Vector3(-85,0,-85), new Vector3(-85,0,85), new Vector3(85,0,-85), new Vector3(85,0,85),
        new Vector3(0,0,88), new Vector3(0,0,-88), new Vector3(-88,0,4), new Vector3(88,0,-4),
        new Vector3(-45,0,40), new Vector3(-45,0,-40), new Vector3(45,0,40), new Vector3(45,0,-40),
        new Vector3(-20,0,60), new Vector3(20,0,-60) };

    static readonly List<Vector3> clearZones = new List<Vector3>();
    static System.Random rnd;

    static float R(float a, float b) => (float)(a + rnd.NextDouble() * (b - a));
    static int RI(int a, int b) => rnd.Next(a, b);

    static bool IsClear(Vector3 p, float extra)
    {
        foreach (var z in clearZones)
            if (new Vector2(p.x - z.x, p.z - z.z).magnitude < 8f + extra) return false;
        // keep main roads open
        if (Mathf.Abs(p.z) < 6f + extra * 0.5f) return false;
        return true;
    }

    /// Builds the complete map under a new root object and returns it.
    public static GameObject BuildMap(bool withNavMesh)
    {
        rnd = new System.Random(2026);
        clearZones.Clear();
        clearZones.AddRange(LevelStarts);
        clearZones.AddRange(LevelDestinations);
        clearZones.Add(FreeStyleSpawn);

        var root = new GameObject("Map");
        var walk = new GameObject("Walkable").transform; walk.SetParent(root.transform);
        var obst = new GameObject("Obstacles").transform; obst.SetParent(root.transform);
        var deco = new GameObject("Decoration (no collision)").transform; deco.SetParent(root.transform);

        // obstacles are NOT walkable for bots (they walk around them, not on top)
        var mod = obst.gameObject.AddComponent<NavMeshModifier>();
        mod.overrideArea = true;
        mod.area = 1; // Not Walkable

        // ---------------- ground + roads ----------------
        Box("Ground", walk, new Vector3(0, -1f, 0), new Vector3(210, 1f, 210), "Ground_Concrete");
        Box("Road_EastWest", deco, new Vector3(0, 0.0f, 0), new Vector3(12, 0.03f, 200), "Road", 90f, false);
        Box("Road_NS_Port", deco, new Vector3(-30, 0.0f, 0), new Vector3(10, 0.03f, 200), "Road", 0f, false);
        Box("Road_NS_Town", deco, new Vector3(25, 0.0f, 0), new Vector3(10, 0.03f, 200), "Road", 0f, false);
        Box("Grass_Town_N", deco, new Vector3(62, 0.0f, 52), new Vector3(66, 0.02f, 88), "Grass", 0f, false);
        Box("Grass_Town_S", deco, new Vector3(62, 0.0f, -52), new Vector3(66, 0.02f, 88), "Grass", 0f, false);
        Box("Sand_Site", deco, new Vector3(-2, 0.0f, 40), new Vector3(46, 0.02f, 70), "Sand", 0f, false);

        // sea (west) + quay wall + boundary walls
        Box("Sea", deco, new Vector3(-170, -1.2f, 0), new Vector3(130, 0.1f, 400), "Water", 0f, false);
        Box("Quay_Wall", obst, new Vector3(-102, 0, 0), new Vector3(2, 1.4f, 206), "Concrete");
        Box("Wall_East", obst, new Vector3(102, 0, 0), new Vector3(2, 3.5f, 206), "Brick");
        Box("Wall_North", obst, new Vector3(0, 0, 102), new Vector3(206, 3.5f, 2), "Concrete");
        Box("Wall_South", obst, new Vector3(0, 0, -102), new Vector3(206, 3.5f, 2), "Concrete");
        // invisible tall blockers so the player cannot jump out
        foreach (var w in new[] { new Vector3(-103, 0, 0), new Vector3(103, 0, 0) })
        { var b = new GameObject("Blocker"); b.transform.SetParent(obst); b.transform.localPosition = w + Vector3.up * 5; b.transform.localScale = new Vector3(2, 10, 210); b.AddComponent<BoxCollider>(); }
        foreach (var w in new[] { new Vector3(0, 0, -103), new Vector3(0, 0, 103) })
        { var b = new GameObject("Blocker"); b.transform.SetParent(obst); b.transform.localPosition = w + Vector3.up * 5; b.transform.localScale = new Vector3(210, 10, 2); b.AddComponent<BoxCollider>(); }

        BuildPort(obst, deco);
        BuildConstruction(walk, obst, deco);
        BuildTown(obst, deco);
        BuildCommonProps(obst, deco);

        // mark everything static (better performance: static batching)
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ContributeGI);

        if (withNavMesh)
        {
            var surface = root.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~(LayerMask.GetMask("Player", "Enemy", "Paintball"));
            surface.BuildNavMesh();
            string navPath = Root + "/Scenes/Gameplay_NavMesh.asset";
            AssetDatabase.DeleteAsset(navPath);
            AssetDatabase.CreateAsset(surface.navMeshData, navPath);
        }
        return root;
    }

    // ================================================================== CONTAINER PORT (west)
    static void BuildPort(Transform obst, Transform deco)
    {
        var port = new GameObject("Container_Port").transform; port.SetParent(obst);
        float[] cols = { -92, -80, -68, -56, -44 };
        for (int c = 0; c < cols.Length; c++)
        {
            for (float z = -86; z <= 86; z += 9f)
            {
                Vector3 p = new Vector3(cols[c], 0, z);
                if (!IsClear(p, 2f) || rnd.NextDouble() < 0.22) continue;
                int stack = RI(1, c == 0 ? 4 : 3);   // stacks near the sea are taller
                bool longOne = rnd.NextDouble() < 0.5;
                for (int s = 0; s < stack; s++)
                    Container(port, p + Vector3.up * (s * 2.6f), longOne ? 9f : 6f, RI(0, 8), R(-2f, 2f));
            }
        }
        // a few loose containers at angles (cover)
        for (int i = 0; i < 10; i++)
        {
            Vector3 p = new Vector3(R(-95, -36), 0, R(-90, 90));
            if (!IsClear(p, 3f)) continue;
            Container(port, p, 6f, RI(0, 8), R(0, 180));
        }

        // two big gantry cranes on the quay
        foreach (float z in new[] { -45f, 35f }) GantryCrane(deco, obst, new Vector3(-97, 0, z));
    }

    static void Container(Transform parent, Vector3 pos, float length, int colour, float rotY)
    {
        // 2.6 high, 2.4 wide; body + darker frame posts for detail
        var c = Box("Container", parent, pos, new Vector3(length, 2.6f, 2.4f), "Container_" + colour, rotY);
        Box("Frame", c.transform.parent, pos, new Vector3(length + 0.06f, 0.18f, 2.46f), "Metal_Dark", rotY, false)
            .transform.localPosition = pos + Vector3.up * 2.55f;
    }

    static void GantryCrane(Transform deco, Transform obst, Vector3 p)
    {
        var crane = new GameObject("Gantry_Crane").transform; crane.SetParent(deco); crane.localPosition = p;
        float h = 24f;
        foreach (var leg in new[] { new Vector3(-6, 0, -7), new Vector3(-6, 0, 7), new Vector3(6, 0, -7), new Vector3(6, 0, 7) })
            Box("Leg", obst, p + leg, new Vector3(1.2f, h, 1.2f), "Crane_Red");
        Box("Beam_A", crane, new Vector3(0, h, -7), new Vector3(46, 1.6f, 1.4f), "Crane_Red", 0, false).transform.localPosition = new Vector3(-10, h, -7);
        Box("Beam_B", crane, new Vector3(0, h, 7), new Vector3(46, 1.6f, 1.4f), "Crane_Red", 0, false).transform.localPosition = new Vector3(-10, h, 7);
        Box("Top", crane, new Vector3(0, h + 1.6f, 0), new Vector3(10, 1.2f, 15.4f), "Crane_Red", 0, false);
        Box("Cabin", crane, new Vector3(-8, h - 3f, 0), new Vector3(3, 2.6f, 3), "White_Plastic", 0, false);
        Box("Cross_Low", crane, new Vector3(0, 8f, -7), new Vector3(12.4f, 0.9f, 0.9f), "Crane_Red", 0, false);
        Box("Cross_Low2", crane, new Vector3(0, 8f, 7), new Vector3(12.4f, 0.9f, 0.9f), "Crane_Red", 0, false);
    }

    // ================================================================== CONSTRUCTION SITE (middle)
    static void BuildConstruction(Transform walk, Transform obst, Transform deco)
    {
        var site = new GameObject("Construction_Site").transform; site.SetParent(obst);

        // unfinished concrete building (3 floors of slabs + columns + scaffolding)
        Vector3 b = new Vector3(-6, 0, 38);
        Box("Slab_Ground", walk, b, new Vector3(24, 0.25f, 16), "Concrete");
        for (int floor = 1; floor <= 3; floor++)
        {
            float y = floor * 4f;
            // a hole in the top floor makes it look unfinished
            Box("Slab_" + floor, site, b + new Vector3(floor == 3 ? -4 : 0, y, 0), new Vector3(floor == 3 ? 16 : 24, 0.35f, 16), "Concrete");
        }
        for (int x = -1; x <= 1; x++)
            for (int z = -1; z <= 1; z += 2)
                Box("Column", site, b + new Vector3(x * 11, 0.25f, z * 7.4f), new Vector3(0.7f, 12f, 0.7f), "Concrete");
        // half-built brick wall inside
        Box("Brick_Wall", site, b + new Vector3(4, 0.25f, 0), new Vector3(8, 2f, 0.4f), "Brick");
        Box("Brick_Wall2", site, b + new Vector3(-6, 0.25f, 3), new Vector3(0.4f, 1.4f, 6), "Brick");
        // scaffolding along the front (thin yellow poles, decoration only + one solid base)
        for (int i = 0; i <= 8; i++)
        {
            float x = -12 + i * 3;
            Box("Scaffold_Pole", deco, b + new Vector3(x, 0, -9.2f), new Vector3(0.12f, 13f, 0.12f), "YellowMetal", 0, false);
            Box("Scaffold_Pole", deco, b + new Vector3(x, 0, -10.6f), new Vector3(0.12f, 13f, 0.12f), "YellowMetal", 0, false);
        }
        for (int lvl = 1; lvl <= 3; lvl++)
        {
            Box("Scaffold_Plank", deco, b + new Vector3(0, lvl * 4f, -9.9f), new Vector3(24.5f, 0.12f, 1.6f), "Wood", 0, false);
            Box("Scaffold_Rail", deco, b + new Vector3(0, lvl * 4f + 1f, -10.6f), new Vector3(24.5f, 0.08f, 0.08f), "YellowMetal", 0, false);
        }

        // tower crane
        Vector3 t = new Vector3(14, 0, 18);
        Box("Crane_Base", site, t, new Vector3(3, 1f, 3), "Concrete");
        Box("Crane_Tower", site, t + Vector3.up, new Vector3(1.6f, 34f, 1.6f), "Crane_Yellow");
        Box("Crane_Jib", deco, t + new Vector3(-12, 35f, 0), new Vector3(44, 1.2f, 1.2f), "Crane_Yellow", 0, false);
        Box("Crane_Cabin", deco, t + new Vector3(0, 33.5f, 1.6f), new Vector3(2.2f, 2.2f, 2f), "White_Plastic", 0, false);
        Box("Crane_Weight", deco, t + new Vector3(8, 33.2f, 0), new Vector3(3, 2f, 2f), "Concrete", 0, false);
        Box("Crane_Cable", deco, t + new Vector3(-26, 18f, 0), new Vector3(0.06f, 17f, 0.06f), "Metal_Dark", 0, false);
        Box("Crane_Load", deco, t + new Vector3(-26, 16f, 0), new Vector3(4, 1.2f, 1.2f), "Wood", 0, false);

        // site office (portacabin) + toilets
        Box("Site_Office", site, new Vector3(-22, 0, 66), new Vector3(8, 3f, 3f), "Blue_Paint");
        Box("Site_Office2", site, new Vector3(-22, 3f, 66), new Vector3(8, 3f, 3f), "White_Plastic");
        Box("Toilet", site, new Vector3(-12, 0, 70), new Vector3(1.4f, 2.4f, 1.4f), "Blue_Paint");
        Box("Toilet", site, new Vector3(-10, 0, 70), new Vector3(1.4f, 2.4f, 1.4f), "Blue_Paint");

        // sand piles, pipes, concrete barriers, cones, crates
        foreach (var sp in new[] { new Vector3(12, 0, 52), new Vector3(-20, 0, 18), new Vector3(16, 0, 70) })
        {
            if (!IsClear(sp, 2)) continue;
            var pile = Prim(PrimitiveType.Sphere, "Sand_Pile", site, sp, new Vector3(9, 4, 9), "Sand", default, true);
        }
        for (int i = 0; i < 4; i++)
        {
            Vector3 p = new Vector3(R(-22, 18), 0, R(10, 80));
            if (!IsClear(p, 2)) continue;
            for (int k = 0; k < 3; k++)
                Prim(PrimitiveType.Cylinder, "Pipe", site, p + new Vector3(0, 0.6f + (k == 2 ? 1.05f : 0), k == 2 ? 0.6f : k * 1.2f), new Vector3(1.2f, 3f, 1.2f), "Concrete", new Vector3(0, 0, 90), true);
        }
        Barriers(site, new Vector3(-24, 0, 8), 6, 0f);
        Barriers(site, new Vector3(20, 0, 8), 5, 0f);
        Barriers(site, new Vector3(-10, 0, -20), 6, 90f);
        Barriers(site, new Vector3(10, 0, -40), 6, 90f);
        for (int i = 0; i < 22; i++) Cone(deco, new Vector3(R(-26, 22), 0, R(-90, 90)));
        CrateGroups(site, new Vector3(-28, 0, -88), new Vector3(22, 0, 90), 10);
    }

    static void Barriers(Transform parent, Vector3 start, int count, float rotY)
    {
        Vector3 dir = Quaternion.Euler(0, rotY, 0) * Vector3.right;
        for (int i = 0; i < count; i++)
        {
            Vector3 p = start + dir * i * 3.1f;
            if (!IsClear(p, 0)) continue;
            Box("Barrier", parent, p, new Vector3(3f, 1.1f, 0.7f), i % 2 == 0 ? "Concrete" : "Orange_Plastic", rotY);
        }
    }

    static void Cone(Transform parent, Vector3 p)
    {
        if (!IsClear(p, -4)) return;
        var c = Prim(PrimitiveType.Cylinder, "Cone", parent, p + Vector3.up * 0.35f, new Vector3(0.35f, 0.35f, 0.35f), "Orange_Plastic");
        Prim(PrimitiveType.Cylinder, "Cone_Base", parent, p + Vector3.up * 0.03f, new Vector3(0.55f, 0.03f, 0.55f), "Orange_Plastic");
        Prim(PrimitiveType.Cylinder, "Cone_Stripe", parent, p + Vector3.up * 0.45f, new Vector3(0.37f, 0.06f, 0.37f), "White_Plastic");
    }

    static void CrateGroups(Transform parent, Vector3 min, Vector3 max, int groups)
    {
        for (int g = 0; g < groups; g++)
        {
            Vector3 p = new Vector3(R(min.x, max.x), 0, R(min.z, max.z));
            if (!IsClear(p, 1)) continue;
            int n = RI(2, 5);
            for (int i = 0; i < n; i++)
            {
                Vector3 off = new Vector3((i % 2) * 1.45f, i >= 2 ? 1.4f : 0f, 0);
                if (i == 4) off = new Vector3(0.7f, 2.8f, 0);
                Box("Crate", parent, p + off, new Vector3(1.4f, 1.4f, 1.4f), "Crate", R(-8, 8));
            }
        }
    }

    // ================================================================== BRICK TOWN (east, Georgopol style)
    static void BuildTown(Transform obst, Transform deco)
    {
        var town = new GameObject("Brick_Town").transform; town.SetParent(obst);
        float[] xs = { 38, 56, 76, 92 };
        float[] zs = { -84, -64, -44, -22, 22, 44, 64, 84 };
        int i = 0;
        foreach (float x in xs)
            foreach (float z in zs)
            {
                i++;
                Vector3 p = new Vector3(x + R(-2, 2), 0, z + R(-2, 2));
                if (!IsClear(p, 4) || rnd.NextDouble() < 0.18) continue;
                if (i % 7 == 3) ApartmentBlock(town, p);
                else if (i % 3 == 0) Warehouse(town, p);
                else House(town, p, R(0, 1) > 0.5f ? 0 : 90);
            }
        // trees and low walls
        for (int t = 0; t < 40; t++)
        {
            Vector3 p = new Vector3(R(32, 98), 0, R(-96, 96));
            if (!IsClear(p, 0)) continue;
            Tree(obst, p);
        }
        for (int w = 0; w < 10; w++)
        {
            Vector3 p = new Vector3(R(34, 96), 0, R(-90, 90));
            if (!IsClear(p, 1)) continue;
            Box("Low_Wall", town, p, new Vector3(R(4, 9), 1.2f, 0.5f), "Brick", rnd.NextDouble() < 0.5 ? 0 : 90);
        }
        // parked cars along the town road
        string[] cars = { "Car_Red", "Car_Blue", "Car_White", "Car_Yellow" };
        for (int c = 0; c < 9; c++)
        {
            Vector3 p = new Vector3(rnd.NextDouble() < 0.5 ? 31 : 19, 0, R(-90, 90));
            if (!IsClear(p, 0)) continue;
            Car(obst, p, cars[c % 4], 0);
        }
        for (int c = 0; c < 6; c++)
        {
            Vector3 p = new Vector3(R(-90, 90), 0, rnd.NextDouble() < 0.5 ? 7.5f : -7.5f);
            if (Mathf.Abs(p.x) < 10 || IsNear(p)) continue;
            Car(obst, p, cars[(c + 1) % 4], 90);
        }
    }

    static bool IsNear(Vector3 p)
    {
        foreach (var z in clearZones) if (new Vector2(p.x - z.x, p.z - z.z).magnitude < 9f) return true;
        return false;
    }

    static void House(Transform parent, Vector3 p, float rot)
    {
        float w = R(7, 9), d = R(6, 8), h = R(3.5f, 6.5f);
        var house = new GameObject("House").transform; house.SetParent(parent); house.localPosition = p; house.localRotation = Quaternion.Euler(0, rot, 0);
        Box("Walls", house, Vector3.zero, new Vector3(w, h, d), "Brick");
        // gable roof = two tilted boxes
        float roofW = d * 0.5f / Mathf.Cos(35 * Mathf.Deg2Rad) + 0.4f;
        var r1 = Box("Roof_L", house, Vector3.zero, new Vector3(w + 0.6f, 0.25f, roofW), "Roof", 0, false);
        r1.transform.localPosition = new Vector3(0, h + Mathf.Tan(35 * Mathf.Deg2Rad) * d * 0.25f, -d * 0.25f);
        r1.transform.localRotation = Quaternion.Euler(-35, 0, 0);
        var r2 = Box("Roof_R", house, Vector3.zero, new Vector3(w + 0.6f, 0.25f, roofW), "Roof", 0, false);
        r2.transform.localPosition = new Vector3(0, h + Mathf.Tan(35 * Mathf.Deg2Rad) * d * 0.25f, d * 0.25f);
        r2.transform.localRotation = Quaternion.Euler(35, 0, 0);
        // gable ends fill
        Box("Gable", house, new Vector3(0, h, 0), new Vector3(w - 0.1f, Mathf.Tan(35 * Mathf.Deg2Rad) * d * 0.5f * 0.9f, d * 0.45f), "Brick", 0, false);
        // door and windows (thin boxes on the front)
        Box("Door", house, new Vector3(0, 0, -d * 0.5f - 0.03f), new Vector3(1.2f, 2.2f, 0.08f), "Wood", 0, false);
        for (int k = -1; k <= 1; k += 2)
            Box("Window", house, new Vector3(k * w * 0.3f, 1.3f, -d * 0.5f - 0.03f), new Vector3(1.2f, 1.1f, 0.08f), "Glass", 0, false);
        if (h > 5f)
            for (int k = -1; k <= 1; k++)
                Box("Window_Up", house, new Vector3(k * w * 0.3f, h - 1.9f, -d * 0.5f - 0.03f), new Vector3(1.1f, 1f, 0.08f), "Glass", 0, false);
    }

    static void ApartmentBlock(Transform parent, Vector3 p)
    {
        float h = R(10, 15);
        Box("Apartment", parent, p, new Vector3(12, h, 10), "Apartment");
        Box("Apartment_Roof", parent, p + Vector3.up * h, new Vector3(12.4f, 0.5f, 10.4f), "Concrete", 0, false);
        Box("Water_Tank", parent, p + new Vector3(3, h + 0.5f, 2), new Vector3(2, 1.6f, 2), "Metal_Grey", 0, false);
    }

    static void Warehouse(Transform parent, Vector3 p)
    {
        Box("Warehouse", parent, p, new Vector3(12, 6, 9), "Brick");
        var roof = Box("Tin_Roof", parent, p + Vector3.up * 6f, new Vector3(12.6f, 0.3f, 9.6f), "Metal_Grey", 0, false);
        Box("Shutter", parent, p + new Vector3(0, 0, -4.53f), new Vector3(4.5f, 4f, 0.08f), "Metal_Grey", 0, false);
    }

    static void Tree(Transform parent, Vector3 p)
    {
        float s = R(0.8f, 1.3f);
        Prim(PrimitiveType.Cylinder, "Trunk", parent, p + Vector3.up * 1.5f * s, new Vector3(0.35f, 1.5f, 0.35f) * s, "Wood", default, true);
        Prim(PrimitiveType.Sphere, "Leaves", parent.parent.Find("Decoration (no collision)"), p + Vector3.up * 3.8f * s, new Vector3(3.2f, 2.8f, 3.2f) * s, "Leaves");
        Prim(PrimitiveType.Sphere, "Leaves2", parent.parent.Find("Decoration (no collision)"), p + new Vector3(0.6f, 4.8f, 0.3f) * s, new Vector3(2.2f, 2f, 2.2f) * s, "Leaves_Dark");
    }

    static void Car(Transform parent, Vector3 p, string mat, float rot)
    {
        var car = new GameObject("Car").transform; car.SetParent(parent); car.localPosition = p; car.localRotation = Quaternion.Euler(0, rot, 0);
        Box("Body", car, new Vector3(0, 0.35f, 0), new Vector3(1.9f, 0.8f, 4.3f), mat);
        Box("Cabin", car, new Vector3(0, 1.15f, -0.2f), new Vector3(1.7f, 0.7f, 2.2f), "Glass", 0, false);
        foreach (var wpos in new[] { new Vector3(-0.9f, 0.35f, 1.3f), new Vector3(0.9f, 0.35f, 1.3f), new Vector3(-0.9f, 0.35f, -1.3f), new Vector3(0.9f, 0.35f, -1.3f) })
            Prim(PrimitiveType.Cylinder, "Wheel", car, wpos, new Vector3(0.7f, 0.12f, 0.7f), "Tyre", new Vector3(0, 0, 90));
    }

    // ================================================================== PROPS EVERYWHERE
    static void BuildCommonProps(Transform obst, Transform deco)
    {
        // street lamps along the main road
        for (float x = -90; x <= 90; x += 22)
        {
            if (Mathf.Abs(x - FreeStyleSpawn.x) < 4) continue;
            Prim(PrimitiveType.Cylinder, "Lamp_Post", obst, new Vector3(x, 3f, 6.6f), new Vector3(0.18f, 3f, 0.18f), "Metal_Grey", default, true);
            Box("Lamp_Head", deco, new Vector3(x, 6f, 5.9f), new Vector3(0.4f, 0.2f, 1.4f), "Metal_Grey", 0, false);
        }
        // crate groups in the port
        CrateGroups(obst, new Vector3(-95, 0, -90), new Vector3(-35, 0, 90), 8);
        // concrete blocks for cover near the start points
        for (int i = 0; i < 25; i++)
        {
            Vector3 p = new Vector3(R(-95, 95), 0, R(-95, 95));
            if (!IsClear(p, 1)) continue;
            Box("Concrete_Block", obst, p, new Vector3(R(1.5f, 2.5f), R(1f, 1.5f), R(1.5f, 2.5f)), "Concrete", R(0, 90));
        }
    }

    /// Positions for exploding paint barrels (placed by the scene builder, not static).
    public static List<Vector3> BarrelSpots()
    {
        var rr = new System.Random(77);
        var list = new List<Vector3>();
        for (int i = 0; i < 40 && list.Count < 16; i++)
        {
            Vector3 p = new Vector3((float)(rr.NextDouble() * 180 - 90), 0, (float)(rr.NextDouble() * 180 - 90));
            if (Mathf.Abs(p.z) < 7 || Mathf.Abs(p.x + 30) < 6 || Mathf.Abs(p.x - 25) < 6) list.Add(p + new Vector3(0, 0, Mathf.Sign(p.z + 0.01f) * 7f));
        }
        return list;
    }
}
#endif
