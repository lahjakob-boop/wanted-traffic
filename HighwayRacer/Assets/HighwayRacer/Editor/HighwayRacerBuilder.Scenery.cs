using System.Collections.Generic;
using UnityEngine;

namespace HighwayRacer.EditorTools
{
    /// <summary>
    /// Scenery for the districts (houses, trees, industry, hills, wind turbines) and the jump sections
    /// (ramp + canal gap). All low-poly, procedural, original.
    /// </summary>
    public static partial class HighwayRacerBuilder
    {
        private static GameObject pHouse, pTree, pWarehouse, pHill, pTurbine, pJumpRamp, pJumpGap;
        private static Material mHouseWall, mHouseRoof, mWindowDark, mWindowLit, mDoor, mFoliage, mTrunk, mHall, mHill, mTurbine,
            mWater, mChevronYellow, mChevronBlack, mTank, mHedge;

        private static void CreateSceneryMaterials()
        {
            mHouseWall = Lit("House_Wall", Color.white, 0.15f);
            mHouseRoof = Lit("House_Roof", C(90, 40, 34), 0.25f);
            mWindowDark = Lit("Window_Dark", C(16, 20, 30), 0.8f);
            mWindowLit = Unlit("Window_Lit", C(255, 196, 120), 1.5f, 0f, 0.7f);
            mDoor = Lit("House_Door", C(60, 38, 26), 0.3f);
            mFoliage = Lit("Tree_Foliage", Color.white, 0.05f);
            mTrunk = Lit("Tree_Trunk", C(58, 40, 28), 0.1f);
            mHall = Lit("Industrial_Hall", Color.white, 0.25f, 0.2f);
            mHill = Lit("Hill", C(18, 30, 22), 0.05f);
            mTurbine = Lit("Turbine_White", C(205, 210, 215), 0.4f);
            mWater = Unlit("Canal_Water", C(10, 40, 70), 0.9f, 0f, 0.8f);
            mChevronYellow = Unlit("Ramp_Chevron_Yellow", C(255, 190, 20), 1.1f);
            mChevronBlack = Unlit("Ramp_Chevron_Black", C(20, 20, 22), 1f);
            mHedge = Lit("House_Hedge", C(26, 60, 30), 0.05f);
            mTank = Lit("Industrial_Tank", C(170, 175, 180), 0.5f, 0.3f);
        }

        private static void BuildSceneryPrefabs()
        {
            CreateSceneryMaterials();
            pHouse = BuildHouse();
            pTree = BuildTree();
            pWarehouse = BuildWarehouse();
            pHill = BuildHill();
            pTurbine = BuildTurbine();
            pJumpRamp = BuildJumpRamp();
            pJumpGap = BuildJumpGap();
        }

        // ------------------------------------------------------------------ houses

        private static GameObject BuildHouse()
        {
            // front (door) faces local -Z; RoadGenerator turns the house to face the road
            var root = new GameObject("House");
            var walls = new List<Renderer>();
            var roofs = new List<Renderer>();
            var lights = new List<GameObject>();
            var variants = new List<GameObject>();
            var extras = new List<GameObject>();

            // --- A: gable-roof bungalow ---
            {
                var v = Node("Bungalow", root.transform, Vector3.zero);
                var mb = new MeshBuilder(1);
                mb.Box(0, new Vector3(0f, 1.6f, 0f), new Vector3(10f, 3.2f, 8f));
                mb.Box(0, new Vector3(5.6f, 1.3f, 0.5f), new Vector3(3.4f, 2.6f, 6f)); // garage
                walls.Add(Part("Walls", v.transform, SaveMesh(mb.ToMesh("House_A_Walls"), "House_A_Walls"), new[] { mHouseWall }, Vector3.zero, Vector3.one).GetComponent<Renderer>());
                mb = new MeshBuilder(1);
                mb.Prism(0, new[] { new Vector2(-4.6f, 3.1f), new Vector2(0f, 5.6f), new Vector2(4.6f, 3.1f) }, -5.5f, 5.5f);
                mb.Box(0, new Vector3(2.8f, 5.2f, 1.6f), new Vector3(0.7f, 1.6f, 0.7f)); // chimney
                mb.Prism(0, new[] { new Vector2(-2.6f, 2.55f), new Vector2(0.5f, 3.3f), new Vector2(3.6f, 2.55f) }, 3.9f, 7.4f);
                roofs.Add(Part("Roof", v.transform, SaveMesh(mb.ToMesh("House_A_Roof"), "House_A_Roof"), new[] { mHouseRoof }, Vector3.zero, Vector3.one).GetComponent<Renderer>());
                mb = new MeshBuilder(2);
                mb.Box(0, new Vector3(-2.6f, 1.6f, -4.02f), new Vector3(1.6f, 1.2f, 0.06f));
                mb.Box(0, new Vector3(2.0f, 1.6f, -4.02f), new Vector3(1.6f, 1.2f, 0.06f));
                mb.Box(0, new Vector3(-5.02f, 1.6f, 1f), new Vector3(0.06f, 1.2f, 1.6f));
                mb.Box(1, new Vector3(-0.3f, 1.05f, -4.03f), new Vector3(1.1f, 2.1f, 0.06f));
                mb.Box(1, new Vector3(5.6f, 1.1f, -2.52f), new Vector3(2.6f, 2.2f, 0.06f)); // garage door
                Part("Openings", v.transform, SaveMesh(mb.ToMesh("House_A_Open"), "House_A_Open"), new[] { mWindowDark, mDoor }, Vector3.zero, Vector3.one);
                lights.Add(Box("LitL", v.transform, mWindowLit, new Vector3(-2.6f, 1.6f, -4.06f), new Vector3(1.4f, 1.0f, 0.02f)));
                lights.Add(Box("LitR", v.transform, mWindowLit, new Vector3(2.0f, 1.6f, -4.06f), new Vector3(1.4f, 1.0f, 0.02f)));
                variants.Add(v);
            }
            // --- B: two-storey house with hip roof ---
            {
                var v = Node("TwoStorey", root.transform, Vector3.zero);
                var mb = new MeshBuilder(1);
                mb.Box(0, new Vector3(0f, 3f, 0f), new Vector3(8f, 6f, 8f));
                mb.Box(0, new Vector3(0f, 1.4f, -4.6f), new Vector3(3f, 0.25f, 1.4f)); // porch roof
                walls.Add(Part("Walls", v.transform, SaveMesh(mb.ToMesh("House_B_Walls"), "House_B_Walls"), new[] { mHouseWall }, Vector3.zero, Vector3.one).GetComponent<Renderer>());
                mb = new MeshBuilder(1);
                mb.TaperedBox(0, 5.9f, 8.4f, 0f, 0f, 9f, 9f, 1.2f, 3.5f, 0f);
                roofs.Add(Part("Roof", v.transform, SaveMesh(mb.ToMesh("House_B_Roof"), "House_B_Roof"), new[] { mHouseRoof }, Vector3.zero, Vector3.one).GetComponent<Renderer>());
                mb = new MeshBuilder(2);
                foreach (float y in new[] { 1.7f, 4.4f })
                    foreach (float x in new[] { -2.4f, 2.4f })
                        mb.Box(0, new Vector3(x, y, -4.02f), new Vector3(1.4f, 1.3f, 0.06f));
                mb.Box(0, new Vector3(0f, 4.4f, -4.02f), new Vector3(1.0f, 1.3f, 0.06f));
                mb.Box(1, new Vector3(0f, 1.05f, -4.03f), new Vector3(1.1f, 2.1f, 0.06f));
                Part("Openings", v.transform, SaveMesh(mb.ToMesh("House_B_Open"), "House_B_Open"), new[] { mWindowDark, mDoor }, Vector3.zero, Vector3.one);
                lights.Add(Box("LitDown", v.transform, mWindowLit, new Vector3(-2.4f, 1.7f, -4.06f), new Vector3(1.2f, 1.1f, 0.02f)));
                lights.Add(Box("LitUp", v.transform, mWindowLit, new Vector3(2.4f, 4.4f, -4.06f), new Vector3(1.2f, 1.1f, 0.02f)));
                lights.Add(Box("LitUp2", v.transform, mWindowLit, new Vector3(0f, 4.4f, -4.06f), new Vector3(0.85f, 1.1f, 0.02f)));
                variants.Add(v);
            }
            // --- C: modern flat-roof villa with a big glass front ---
            {
                var v = Node("Villa", root.transform, Vector3.zero);
                var mb = new MeshBuilder(1);
                mb.Box(0, new Vector3(0f, 1.75f, 0f), new Vector3(12f, 3.5f, 9f));
                mb.Box(0, new Vector3(-1.8f, 4.9f, 0.8f), new Vector3(7f, 2.8f, 7f));
                walls.Add(Part("Walls", v.transform, SaveMesh(mb.ToMesh("House_C_Walls"), "House_C_Walls"), new[] { mHouseWall }, Vector3.zero, Vector3.one).GetComponent<Renderer>());
                mb = new MeshBuilder(1);
                mb.Box(0, new Vector3(0f, 3.58f, -0.3f), new Vector3(12.8f, 0.16f, 10f));
                mb.Box(0, new Vector3(-1.8f, 6.38f, 0.8f), new Vector3(7.6f, 0.16f, 7.6f));
                roofs.Add(Part("Roof", v.transform, SaveMesh(mb.ToMesh("House_C_Roof"), "House_C_Roof"), new[] { mHouseRoof }, Vector3.zero, Vector3.one).GetComponent<Renderer>());
                mb = new MeshBuilder(1);
                mb.Box(0, new Vector3(1.5f, 1.6f, -4.52f), new Vector3(6f, 2.4f, 0.06f));
                mb.Box(0, new Vector3(-1.8f, 4.9f, -2.72f), new Vector3(4f, 1.6f, 0.06f));
                Part("Glass", v.transform, SaveMesh(mb.ToMesh("House_C_Glass"), "House_C_Glass"), new[] { mWindowDark }, Vector3.zero, Vector3.one);
                lights.Add(Box("LitGlass", v.transform, mWindowLit, new Vector3(1.5f, 1.6f, -4.56f), new Vector3(5.8f, 2.2f, 0.02f)));
                lights.Add(Box("LitUpper", v.transform, mWindowLit, new Vector3(-1.8f, 4.9f, -2.76f), new Vector3(3.8f, 1.4f, 0.02f)));
                variants.Add(v);
            }
            // --- extras shared by all: fence, garden lamp, hedge ---
            {
                var fence = Node("Fence", root.transform, Vector3.zero);
                var mb = new MeshBuilder(1);
                mb.Box(0, new Vector3(0f, 0.55f, -7.5f), new Vector3(13f, 0.08f, 0.08f));
                mb.Box(0, new Vector3(0f, 0.95f, -7.5f), new Vector3(13f, 0.08f, 0.08f));
                for (int i = 0; i <= 13; i++) mb.Box(0, new Vector3(-6.5f + i, 0.6f, -7.5f), new Vector3(0.1f, 1.2f, 0.1f));
                Part("Planks", fence.transform, SaveMesh(mb.ToMesh("House_Fence"), "House_Fence"), new[] { mHouseWall }, Vector3.zero, Vector3.one);
                extras.Add(fence);
                var lamp = Node("GardenLamp", root.transform, new Vector3(-5.5f, 0f, -6.8f));
                Box("Post", lamp.transform, mMetal, new Vector3(0f, 1.1f, 0f), new Vector3(0.12f, 2.2f, 0.12f));
                Box("Bulb", lamp.transform, mLampHead, new Vector3(0f, 2.3f, 0f), new Vector3(0.35f, 0.35f, 0.35f));
                Glow("Halo", lamp.transform, gLampHalo, new Vector3(0f, 2.3f, -0.2f), new Vector2(1.6f, 1.6f), false);
                Glow("Pool", lamp.transform, gWarm, new Vector3(0f, 0.03f, 0f), new Vector2(5f, 5f), true);
                extras.Add(lamp);
                var hedge = Box("Hedge", root.transform, mHedge, new Vector3(6f, 0.6f, -7f), new Vector3(5f, 1.2f, 1.2f));
                extras.Add(hedge);
            }

            var hp = root.AddComponent<HouseProp>();
            hp.variants = variants.ToArray();
            hp.wallRenderers = walls.ToArray();
            hp.roofRenderers = roofs.ToArray();
            hp.windowLights = lights.ToArray();
            hp.extras = extras.ToArray();
            return SavePrefab(root, "House");
        }

        // ------------------------------------------------------------------ trees

        private static Mesh ConeMesh(string name, int seg, float r, float h, float y0)
        {
            var mb = new MeshBuilder(1);
            AddCone(mb, 0, new Vector3(0f, y0, 0f), r, h, seg);
            return SaveMesh(mb.ToMesh(name), name);
        }

        private static void AddCone(MeshBuilder mb, int sub, Vector3 baseCenter, float r, float h, int seg)
        {
            Vector3 apex = baseCenter + Vector3.up * h;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                Vector3 p0 = baseCenter + new Vector3(Mathf.Cos(a0) * r, 0f, Mathf.Sin(a0) * r);
                Vector3 p1 = baseCenter + new Vector3(Mathf.Cos(a1) * r, 0f, Mathf.Sin(a1) * r);
                mb.Quad(sub, p0, p1, apex, apex, baseCenter + Vector3.up * h * 0.3f);
                mb.Quad(sub, p1, p0, baseCenter, baseCenter, baseCenter + Vector3.up);
            }
        }

        private static GameObject BuildTree()
        {
            var root = new GameObject("Tree");
            var variants = new List<GameObject>();
            var foliage = new List<Renderer>();
            var mb = new MeshBuilder(1);
            mb.Cylinder(0, 0, new Vector3(0f, 1.2f, 0f), 0.28f, 2.4f, 1, 6);
            var trunk = SaveMesh(mb.ToMesh("Tree_Trunk"), "Tree_Trunk");

            // pine: three stacked cones
            {
                var v = Node("Pine", root.transform, Vector3.zero);
                Part("Trunk", v.transform, trunk, new[] { mTrunk }, Vector3.zero, Vector3.one);
                var f = new MeshBuilder(1);
                AddCone(f, 0, new Vector3(0f, 1.6f, 0f), 2.6f, 3.6f, 7);
                AddCone(f, 0, new Vector3(0f, 3.4f, 0f), 2.1f, 3.2f, 7);
                AddCone(f, 0, new Vector3(0f, 5.1f, 0f), 1.5f, 2.9f, 7);
                foliage.Add(Part("Needles", v.transform, SaveMesh(f.ToMesh("Tree_Pine"), "Tree_Pine"), new[] { mFoliage }, Vector3.zero, Vector3.one).GetComponent<Renderer>());
                variants.Add(v);
            }
            // tall slim pine
            {
                var v = Node("TallPine", root.transform, Vector3.zero);
                Part("Trunk", v.transform, trunk, new[] { mTrunk }, Vector3.zero, new Vector3(0.8f, 1.2f, 0.8f));
                var f = new MeshBuilder(1);
                AddCone(f, 0, new Vector3(0f, 2.2f, 0f), 1.8f, 4.5f, 6);
                AddCone(f, 0, new Vector3(0f, 4.6f, 0f), 1.4f, 4.4f, 6);
                AddCone(f, 0, new Vector3(0f, 7.2f, 0f), 0.9f, 3.4f, 6);
                foliage.Add(Part("Needles", v.transform, SaveMesh(f.ToMesh("Tree_TallPine"), "Tree_TallPine"), new[] { mFoliage }, Vector3.zero, Vector3.one).GetComponent<Renderer>());
                variants.Add(v);
            }
            // round broadleaf tree
            {
                var v = Node("Round", root.transform, Vector3.zero);
                Part("Trunk", v.transform, trunk, new[] { mTrunk }, Vector3.zero, new Vector3(1f, 1.3f, 1f));
                foliage.Add(Part("Crown", v.transform, SphereMesh, new[] { mFoliage }, new Vector3(0f, 4.4f, 0f), new Vector3(4.4f, 3.8f, 4.4f)).GetComponent<Renderer>());
                foliage.Add(Part("Crown2", v.transform, SphereMesh, new[] { mFoliage }, new Vector3(0.9f, 3.6f, 0.6f), new Vector3(2.8f, 2.4f, 2.8f)).GetComponent<Renderer>());
                variants.Add(v);
            }
            // bush
            {
                var v = Node("Bush", root.transform, Vector3.zero);
                foliage.Add(Part("Leaves", v.transform, SphereMesh, new[] { mFoliage }, new Vector3(0f, 0.8f, 0f), new Vector3(2.8f, 1.8f, 2.4f)).GetComponent<Renderer>());
                variants.Add(v);
            }
            var tp = root.AddComponent<TreeProp>();
            tp.variants = variants.ToArray();
            tp.foliage = foliage.ToArray();
            return SavePrefab(root, "Tree");
        }

        // ------------------------------------------------------------------ industry

        private static GameObject BuildWarehouse()
        {
            var root = new GameObject("Warehouse");
            var mb = new MeshBuilder(1);
            mb.Box(0, new Vector3(0f, 0.5f, 0f), Vector3.one);
            var unit = SaveMesh(mb.ToMesh("Unit_Block_Bottom"), "Unit_Block_Bottom");
            var hall = Part("Hall", root.transform, unit, new[] { mHall }, Vector3.zero, new Vector3(24f, 10f, 30f));

            // roof light strips (unit size, scaled by IndustrialProp)
            var roof = Node("RoofLights", root.transform, new Vector3(0f, 10.05f, 0f));
            mb = new MeshBuilder(1);
            for (int i = -1; i <= 1; i++) mb.Box(0, new Vector3(i * 0.33f, 0f, 0f), new Vector3(0.03f, 0.06f, 1f));
            Part("Strips", roof.transform, SaveMesh(mb.ToMesh("Warehouse_RoofLights"), "Warehouse_RoofLights"), new[] { mWarmStrip }, Vector3.zero, Vector3.one);

            // loading docks on the road side (-X)
            var docks = Node("Docks", root.transform, new Vector3(-12.05f, 0f, 0f));
            for (int i = -1; i <= 1; i++)
            {
                Box("Door", docks.transform, mWindowDark, new Vector3(-0.03f, 2f, i * 7f), new Vector3(0.06f, 4f, 4.2f));
                Box("Lamp", docks.transform, mLampHead, new Vector3(-0.2f, 4.6f, i * 7f), new Vector3(0.3f, 0.2f, 0.8f));
                Glow("Pool", docks.transform, gWarm, new Vector3(-3f, 0.03f, i * 7f), new Vector2(7f, 6f), true);
            }
            Box("Sign", docks.transform, mNeon[3], new Vector3(-0.1f, 7.2f, 0f), new Vector3(0.05f, 1f, 9f));

            // chimney with a red aircraft light
            var chimney = Node("Chimney", root.transform, Vector3.zero);
            mb = new MeshBuilder(1);
            mb.Cylinder(0, 0, new Vector3(0f, 15f, 0f), 1.4f, 30f, 1, 10);
            mb.Cylinder(0, 0, new Vector3(0f, 29f, 0f), 1.6f, 1.2f, 1, 10);
            Part("Stack", chimney.transform, SaveMesh(mb.ToMesh("Chimney"), "Chimney"), new[] { mConcrete }, Vector3.zero, Vector3.one);
            Box("Band", chimney.transform, mPoliceRed, new Vector3(0f, 25f, 0f), new Vector3(2.9f, 0.5f, 2.9f));
            var beacon = Node("Beacon", chimney.transform, new Vector3(0f, 30.2f, 0f));
            Box("Lamp", beacon.transform, mPoliceRed, Vector3.zero, new Vector3(0.6f, 0.6f, 0.6f));
            Glow("Halo", beacon.transform, gPoliceRed, new Vector3(0f, 0f, -0.5f), new Vector2(5f, 5f), false);

            // storage tanks
            var tanks = Node("Tanks", root.transform, Vector3.zero);
            mb = new MeshBuilder(1);
            mb.Cylinder(0, 0, new Vector3(0f, 5f, -5f), 4f, 10f, 1, 14);
            mb.Cylinder(0, 0, new Vector3(0f, 4f, 5f), 3.4f, 8f, 1, 14);
            Part("Tanks", tanks.transform, SaveMesh(mb.ToMesh("Tanks"), "Tanks"), new[] { mTank }, Vector3.zero, Vector3.one);
            Box("Light", tanks.transform, mWarmStrip, new Vector3(0f, 10.1f, -5f), new Vector3(0.4f, 0.1f, 0.4f));

            var ip = root.AddComponent<IndustrialProp>();
            ip.hall = hall.transform;
            ip.hallRenderer = hall.GetComponent<Renderer>();
            ip.roofLights = roof.transform;
            ip.dockLights = docks.transform;
            ip.chimney = chimney;
            ip.tanks = tanks;
            return SavePrefab(root, "Warehouse");
        }

        private static GameObject BuildHill()
        {
            var root = new GameObject("Hill");
            // unit sized, RoadGenerator scales it; a low-poly mound made of a squashed sphere + a second lump
            Part("Mound", root.transform, SphereMesh, new[] { mHill }, Vector3.zero, new Vector3(1f, 1f, 1f));
            Part("Lump", root.transform, SphereMesh, new[] { mHill }, new Vector3(0.25f, 0.1f, 0.2f), new Vector3(0.6f, 0.75f, 0.5f));
            return SavePrefab(root, "Hill");
        }

        private static GameObject BuildTurbine()
        {
            var root = new GameObject("WindTurbine");
            var mb = new MeshBuilder(1);
            mb.TaperedBox(0, 0f, 42f, 0f, 0f, 2.2f, 2.2f, 1f, 1f, 0f);
            mb.Box(0, new Vector3(0f, 42.6f, 0.6f), new Vector3(1.6f, 1.6f, 4.2f));
            Part("Tower", root.transform, SaveMesh(mb.ToMesh("Turbine_Tower"), "Turbine_Tower"), new[] { mTurbine }, Vector3.zero, Vector3.one);
            var rotor = Node("Rotor", root.transform, new Vector3(0f, 42.6f, -1.6f));
            mb = new MeshBuilder(1);
            mb.Box(0, Vector3.zero, new Vector3(1f, 1f, 0.8f));
            Part("Hub", rotor.transform, SaveMesh(mb.ToMesh("Turbine_Hub"), "Turbine_Hub"), new[] { mTurbine }, Vector3.zero, Vector3.one);
            var bladeMesh = new MeshBuilder(1);
            bladeMesh.TaperedBox(0, 0.4f, 17f, 0f, 0f, 1.3f, 0.25f, 0.35f, 0.12f, 0f);
            var blade = SaveMesh(bladeMesh.ToMesh("Turbine_Blade"), "Turbine_Blade");
            for (int i = 0; i < 3; i++)
                Part("Blade" + i, rotor.transform, blade, new[] { mTurbine }, Vector3.zero, Vector3.one, Quaternion.Euler(0f, 0f, i * 120f));
            var rot = rotor.AddComponent<Rotator>();
            rot.axis = Vector3.forward;
            rot.degreesPerSecond = 55f;
            var beacon = Node("Beacon", root.transform, new Vector3(0f, 43.6f, 1.6f));
            Box("Lamp", beacon.transform, mPoliceRed, Vector3.zero, new Vector3(0.4f, 0.4f, 0.4f));
            Glow("Halo", beacon.transform, gPoliceRed, new Vector3(0f, 0f, -0.4f), new Vector2(4f, 4f), false);
            return SavePrefab(root, "WindTurbine");
        }

        // ------------------------------------------------------------------ jump sections

        private static void AddRoadDecor(GameObject root, float z0, float z1, bool barriers)
        {
            // lane markings and barriers for a flat stretch from z0 to z1
            var mb = new MeshBuilder(2);
            const float dash = 4f, gap = 6f, w = 0.15f, y = 0.012f;
            for (int i = 1; i < Lanes; i++)
            {
                float x = (i - Lanes * 0.5f) * LaneWidth;
                for (float z = z0 + 1f; z + dash < z1; z += dash + gap)
                    mb.QuadFacing(0, new Vector3(x - w * 0.5f, y, z), new Vector3(x + w * 0.5f, y, z),
                        new Vector3(x + w * 0.5f, y, z + dash), new Vector3(x - w * 0.5f, y, z + dash), Vector3.up);
            }
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float x = sx * Lanes * LaneWidth * 0.5f;
                mb.QuadFacing(1, new Vector3(x - 0.1f, y, z0), new Vector3(x + 0.1f, y, z0),
                    new Vector3(x + 0.1f, y, z1), new Vector3(x - 0.1f, y, z1), Vector3.up);
            }
            string key = root.name + "_" + z0.ToString("0") + "_" + z1.ToString("0");
            Part("Markings", root.transform, SaveMesh(mb.ToMesh(key + "_Marks"), key + "_Marks"), new[] { mMarking, mMarkingEdge }, Vector3.zero, Vector3.one);
            if (!barriers) return;
            mb = new MeshBuilder(2);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float cx = sx * (RoadHalf + 0.4f);
                mb.Slab(0, 0f, 0.32f, 0.8f, 0.6f, z0, z1, z0, z1, cx);
                mb.Slab(0, 0.32f, 1.05f, 0.6f, 0.26f, z0, z1, z0, z1, cx);
                mb.Box(1, new Vector3(cx - sx * 0.405f, 0.16f, (z0 + z1) * 0.5f), new Vector3(0.02f, 0.07f, z1 - z0));
            }
            Part("Barriers", root.transform, SaveMesh(mb.ToMesh(key + "_Barriers"), key + "_Barriers"), new[] { mConcrete, mYellowStrip }, Vector3.zero, Vector3.one);
        }

        private static List<Renderer> AddGround(GameObject root, float z0, float z1)
        {
            var list = new List<Renderer>();
            float len = z1 - z0, zc = (z0 + z1) * 0.5f;
            for (int sx = -1; sx <= 1; sx += 2)
                list.Add(Box("Ground", root.transform, mGround, new Vector3(sx * (RoadHalf + 0.8f + 40f), -0.15f, zc), new Vector3(80f, 0.2f, len + 0.02f)).GetComponent<Renderer>());
            return list;
        }

        private static GameObject BuildJumpRamp()
        {
            // 0..20 flat approach with warnings, 20..40 ramp up to RoadProfile.RampHeight; lip at z = 40
            var root = new GameObject("JumpRamp");
            float L = SegmentLength, rs = L - RoadProfile.RampLength, H = RoadProfile.RampHeight;
            float W = RoadHalf + 0.8f;
            Box("Asphalt", root.transform, mRoad, new Vector3(0f, -0.1f, rs * 0.5f), new Vector3(W * 2f, 0.2f, rs + 0.02f)).GetComponent<MeshRenderer>().receiveShadows = true;
            var ground = AddGround(root, 0f, L);
            AddRoadDecor(root, 0f, rs, true);

            // ramp body (sloped deck with a deep support wall down into the canal at the lip)
            var mb = new MeshBuilder(1);
            mb.Hex(0, new[]
            {
                new Vector3(-W, -0.2f, rs), new Vector3(W, -0.2f, rs), new Vector3(W, -8f, L), new Vector3(-W, -8f, L),
                new Vector3(-W, 0f, rs), new Vector3(W, 0f, rs), new Vector3(W, H, L), new Vector3(-W, H, L)
            });
            Part("RampDeck", root.transform, SaveMesh(mb.ToMesh("Jump_RampDeck"), "Jump_RampDeck"), new[] { mRoad }, Vector3.zero, Vector3.one);

            // chevrons on the ramp + hazard stripes at the lip
            mb = new MeshBuilder(2);
            float slope = H / RoadProfile.RampLength;
            System.Func<float, float> yAt = z => (z - rs) * slope + 0.02f;
            for (int lane = 0; lane < Lanes; lane++)
            {
                float cx = (lane - (Lanes - 1) * 0.5f) * LaneWidth;
                for (int k = 0; k < 3; k++)
                {
                    float z = rs + 3f + k * 4.5f;
                    // a "^" chevron made of two slanted bars
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 a = new Vector3(cx + s * 1.2f, yAt(z), z);
                        Vector3 b = new Vector3(cx + s * 0.0f, yAt(z + 1.6f), z + 1.6f);
                        Vector3 side = new Vector3(0f, 0f, 0.55f);
                        mb.QuadFacing(0, a, a + side, b + side, b, Vector3.up);
                    }
                }
            }
            int stripes = 14;
            for (int i = 0; i < stripes; i++)
            {
                float x0 = -W + i * (2f * W / stripes), x1 = x0 + 2f * W / stripes;
                int sub = i % 2;
                float za = L - 1.6f, zb = L;
                mb.QuadFacing(sub, new Vector3(x0, yAt(za), za), new Vector3(x1, yAt(za), za), new Vector3(x1 + 0.6f, yAt(zb), zb), new Vector3(x0 + 0.6f, yAt(zb), zb), Vector3.up);
            }
            Part("RampMarks", root.transform, SaveMesh(mb.ToMesh("Jump_RampMarks"), "Jump_RampMarks"), new[] { mChevronYellow, mChevronBlack }, Vector3.zero, Vector3.one);

            // barriers rising with the ramp
            mb = new MeshBuilder(2);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float cx = sx * (RoadHalf + 0.4f);
                mb.Hex(0, new[]
                {
                    new Vector3(cx - 0.4f, 0f, rs), new Vector3(cx + 0.4f, 0f, rs), new Vector3(cx + 0.4f, H, L), new Vector3(cx - 0.4f, H, L),
                    new Vector3(cx - 0.15f, 1.05f, rs), new Vector3(cx + 0.15f, 1.05f, rs), new Vector3(cx + 0.15f, H + 1.05f, L), new Vector3(cx - 0.15f, H + 1.05f, L)
                });
                mb.Hex(1, new[]
                {
                    new Vector3(cx - sx * 0.42f, 0.12f, rs), new Vector3(cx - sx * 0.40f, 0.12f, rs), new Vector3(cx - sx * 0.40f, H + 0.12f, L), new Vector3(cx - sx * 0.42f, H + 0.12f, L),
                    new Vector3(cx - sx * 0.42f, 0.22f, rs), new Vector3(cx - sx * 0.40f, 0.22f, rs), new Vector3(cx - sx * 0.40f, H + 0.22f, L), new Vector3(cx - sx * 0.42f, H + 0.22f, L)
                });
            }
            Part("RampBarriers", root.transform, SaveMesh(mb.ToMesh("Jump_RampBarriers"), "Jump_RampBarriers"), new[] { mConcrete, mNeon[1] }, Vector3.zero, Vector3.one);

            // neon edge along the lip + glowing posts
            Box("LipNeon", root.transform, mNeon[1], new Vector3(0f, H + 0.02f, L - 0.08f), new Vector3(W * 2f, 0.08f, 0.16f));
            Glow("LipGlow", root.transform, gNeonCyan, new Vector3(0f, H + 0.6f, L - 0.2f), new Vector2(W * 2.2f, 2.2f), false);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Box("Post", root.transform, mNeon[0], new Vector3(sx * (RoadHalf + 0.9f), H + 2f, L - 0.3f), new Vector3(0.3f, 4f, 0.3f));
                Glow("PostGlow", root.transform, gNeonPink, new Vector3(sx * (RoadHalf + 0.9f), H + 2f, L - 0.6f), new Vector2(2f, 5f), false);
            }

            // warning gantry over the approach
            const float gy = 7.2f;
            for (int sx = -1; sx <= 1; sx += 2)
                Box("GantryPole", root.transform, mMetal, new Vector3(sx * (RoadHalf + 1.2f), gy * 0.5f, 4f), new Vector3(0.4f, gy, 0.4f));
            Box("GantryBeam", root.transform, mMetal, new Vector3(0f, gy, 4f), new Vector3(RoadHalf * 2f + 2.8f, 0.6f, 0.5f));
            var signMb = new MeshBuilder(1);
            for (int i = -3; i <= 3; i++)
            {
                float cx = i * 3.2f;
                // arrows pointing up = "jump ahead"
                signMb.QuadFacing(0, new Vector3(cx - 0.9f, gy - 1.6f, 3.7f), new Vector3(cx + 0.9f, gy - 1.6f, 3.7f), new Vector3(cx + 0.9f, gy - 1.2f, 3.7f), new Vector3(cx - 0.9f, gy - 1.2f, 3.7f), Vector3.back);
                signMb.QuadFacing(0, new Vector3(cx - 0.9f, gy - 1.2f, 3.7f), new Vector3(cx + 0.9f, gy - 1.2f, 3.7f), new Vector3(cx, gy - 0.4f, 3.7f), new Vector3(cx, gy - 0.4f, 3.7f), Vector3.back);
            }
            Part("GantryArrows", root.transform, SaveMesh(signMb.ToMesh("Jump_GantryArrows"), "Jump_GantryArrows"), new[] { mChevronYellow }, Vector3.zero, Vector3.one);
            Glow("GantryGlow", root.transform, gLampHalo, new Vector3(0f, gy - 1f, 3.5f), new Vector2(RoadHalf * 2f, 2.5f), false);

            var info = root.AddComponent<RoadSegmentInfo>();
            info.ground = ground.ToArray();
            return SavePrefab(root, "JumpRamp");
        }

        private static GameObject BuildJumpGap()
        {
            // 0..gap: canal (no road); gap..40: landing and road
            var root = new GameObject("JumpGap");
            float L = SegmentLength, G = RoadProfile.GapLength;
            float W = RoadHalf + 0.8f;
            const float depth = 7.5f;
            Box("Asphalt", root.transform, mRoad, new Vector3(0f, -0.1f, G + (L - G) * 0.5f), new Vector3(W * 2f, 0.2f, L - G + 0.02f)).GetComponent<MeshRenderer>().receiveShadows = true;
            var ground = AddGround(root, G, L);
            AddRoadDecor(root, G, L, true);

            // the canal across the whole world width
            const float span = 260f;
            Box("Water", root.transform, mWater, new Vector3(0f, -depth, G * 0.5f), new Vector3(span, 0.1f, G));
            Box("WallNear", root.transform, mConcrete, new Vector3(0f, -depth * 0.5f, 0.3f), new Vector3(span, depth, 0.6f));
            Box("WallFar", root.transform, mConcrete, new Vector3(0f, -depth * 0.5f, G - 0.3f), new Vector3(span, depth, 0.6f));
            // ground on both sides of the road ends at the canal
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Box("BankLights", root.transform, mWarmStrip, new Vector3(sx * (W + 40f), 0.05f, G + 0.15f), new Vector3(80f, 0.1f, 0.2f));
                Box("BankLightsNear", root.transform, mWarmStrip, new Vector3(sx * (W + 40f), 0.05f, -0.15f), new Vector3(80f, 0.1f, 0.2f));
            }
            // reflections on the water
            for (int i = 0; i < 6; i++)
            {
                float x = -60f + i * 24f;
                Glow("Reflection", root.transform, i % 2 == 0 ? gNeonCyan : gNeonPink, new Vector3(x, -depth + 0.08f, G * 0.5f), new Vector2(6f, G * 0.8f), true);
            }
            // landing pad: neon edge + "landing" lights
            Box("LandingNeon", root.transform, mNeon[1], new Vector3(0f, 0.02f, G + 0.1f), new Vector3(W * 2f, 0.06f, 0.2f));
            Glow("LandingGlow", root.transform, gNeonCyan, new Vector3(0f, 0.6f, G), new Vector2(W * 2.2f, 1.6f), false);
            for (int k = 0; k < 4; k++)
                for (int sx = -1; sx <= 1; sx += 2)
                    Glow("RunwayLight", root.transform, gLampHalo, new Vector3(sx * (Lanes * LaneWidth * 0.5f - 0.3f), 0.15f, G + 2f + k * 5f), new Vector2(0.8f, 0.8f), false);

            var info = root.AddComponent<RoadSegmentInfo>();
            info.ground = ground.ToArray();
            return SavePrefab(root, "JumpGap");
        }
    }
}
