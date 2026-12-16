using System.Collections.Generic;
using UnityEngine;

namespace HighwayRacer.EditorTools
{
    public static partial class HighwayRacerBuilder
    {
        public const float SegmentLength = 40f;
        public const float LaneWidth = 3.6f;
        public const int Lanes = 6;
        public const float RoadHalf = Lanes * LaneWidth * 0.5f + 1.5f; // asphalt incl. shoulders = 12.3

        private static GameObject pMoney, pHealth, pNitro;
        private static GameObject pRoad, pTunnel, pPortal, pOverpass, pLamp, pBuilding, pBillboard;

        // ------------------------------------------------------------------ pickups

        private static void BuildPickupPrefabs()
        {
            // coin
            var mb = new MeshBuilder(1);
            mb.Cylinder(0, 0, Vector3.zero, 0.5f, 0.14f, 2, 20);
            mb.Cylinder(0, 0, Vector3.zero, 0.36f, 0.2f, 2, 20);
            var coin = SaveMesh(mb.ToMesh("Pickup_Coin"), "Pickup_Coin");
            // health cross
            mb = new MeshBuilder(2);
            mb.Box(0, Vector3.zero, new Vector3(0.34f, 0.95f, 0.3f));
            mb.Box(0, Vector3.zero, new Vector3(0.95f, 0.34f, 0.3f));
            mb.Box(1, Vector3.zero, new Vector3(0.75f, 0.75f, 0.2f));
            var cross = SaveMesh(mb.ToMesh("Pickup_Health"), "Pickup_Health");
            // nitro canister
            mb = new MeshBuilder(2);
            mb.Cylinder(0, 0, Vector3.zero, 0.3f, 0.95f, 1, 16);
            mb.Cylinder(1, 1, new Vector3(0f, 0.55f, 0f), 0.16f, 0.18f, 1, 12);
            mb.Cylinder(1, 1, new Vector3(0f, 0.68f, 0f), 0.09f, 0.1f, 1, 10);
            mb.Box(1, new Vector3(0f, 0.12f, 0f), new Vector3(0.64f, 0.12f, 0.64f));
            var can = SaveMesh(mb.ToMesh("Pickup_Nitro"), "Pickup_Nitro");

            pMoney = BuildPickup("Pickup_Money", PickupType.Money, 50f, new Color(1f, 0.78f, 0.2f), coin, new[] { mGold }, gGold, 0.9f);
            pHealth = BuildPickup("Pickup_Health", PickupType.Health, 25f, new Color(1f, 0.3f, 0.35f), cross, new[] { mHealth, mHealthWhite }, gHealth, 1f);
            pNitro = BuildPickup("Pickup_Nitro", PickupType.Nitro, 0.35f, new Color(0.3f, 0.6f, 1f), can, new[] { mNitro, mNitroCap }, gNitro, 1f);
        }

        private static GameObject BuildPickup(string name, PickupType type, float value, Color color, Mesh mesh, Material[] mats, Material glow, float scale)
        {
            var root = new GameObject(name);
            var visual = Node("Visual", root.transform, new Vector3(0f, 1.1f, 0f));
            Part("Model", visual.transform, mesh, mats, Vector3.zero, Vector3.one * scale);
            var halo = Glow("Halo", root.transform, glow, new Vector3(0f, 1.1f, 0.3f), new Vector2(2.4f, 2.4f), false);
            Glow("GroundGlow", root.transform, glow, new Vector3(0f, 0.04f, 0f), new Vector2(3.2f, 3.2f), true);
            var col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 1f, 0f);
            col.radius = 1.4f;
            var p = root.AddComponent<Pickup>();
            p.type = type;
            p.value = value;
            p.color = color;
            p.visual = visual.transform;
            p.glow = halo.transform;
            return SavePrefab(root, name);
        }

        // ------------------------------------------------------------------ world pieces

        private static void BuildWorldPrefabs()
        {
            pRoad = BuildRoadSegment();
            pLamp = BuildStreetLight();
            pBuilding = BuildBuilding();
            pTunnel = BuildTunnelSegment();
            pPortal = BuildTunnelPortal();
            pOverpass = BuildOverpass();
            pBillboard = BuildBillboard();
        }

        private static GameObject BuildRoadSegment()
        {
            var root = new GameObject("RoadSegment");
            float L = SegmentLength;
            float zc = L * 0.5f;
            var asphalt = Box("Asphalt", root.transform, mRoad, new Vector3(0f, -0.1f, zc), new Vector3(RoadHalf * 2f + 1.6f, 0.2f, L + 0.02f));
            asphalt.GetComponent<MeshRenderer>().receiveShadows = true;
            var groundRenderers = new System.Collections.Generic.List<Renderer>();
            for (int sx = -1; sx <= 1; sx += 2)
                groundRenderers.Add(Box("Ground", root.transform, mGround, new Vector3(sx * (RoadHalf + 0.8f + 40f), -0.15f, zc), new Vector3(80f, 0.2f, L + 0.02f)).GetComponent<Renderer>());
            root.AddComponent<RoadSegmentInfo>().ground = groundRenderers.ToArray();

            // lane markings: dashed lines between lanes, solid edge lines
            var mb = new MeshBuilder(2);
            const float dash = 4f, gap = 6f, w = 0.15f, y = 0.012f;
            for (int i = 1; i < Lanes; i++)
            {
                float x = (i - Lanes * 0.5f) * LaneWidth;
                for (float z = 1f; z < L; z += dash + gap)
                    mb.QuadFacing(0, new Vector3(x - w * 0.5f, y, z), new Vector3(x + w * 0.5f, y, z),
                        new Vector3(x + w * 0.5f, y, z + dash), new Vector3(x - w * 0.5f, y, z + dash), Vector3.up);
            }
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float x = sx * Lanes * LaneWidth * 0.5f;
                mb.QuadFacing(1, new Vector3(x - 0.1f, y, 0f), new Vector3(x + 0.1f, y, 0f),
                    new Vector3(x + 0.1f, y, L), new Vector3(x - 0.1f, y, L), Vector3.up);
            }
            var marks = SaveMesh(mb.ToMesh("Road_Markings"), "Road_Markings");
            Part("Markings", root.transform, marks, new[] { mMarking, mMarkingEdge }, Vector3.zero, Vector3.one);

            // concrete barriers (jersey profile) with a reflective strip
            mb = new MeshBuilder(2);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float cx = sx * (RoadHalf + 0.4f);
                mb.Slab(0, 0f, 0.32f, 0.8f, 0.6f, 0f, L, 0f, L, cx);
                mb.Slab(0, 0.32f, 1.05f, 0.6f, 0.26f, 0f, L, 0f, L, cx);
                mb.Box(1, new Vector3(cx - sx * 0.405f, 0.16f, L * 0.5f), new Vector3(0.02f, 0.07f, L));
            }
            var barrier = SaveMesh(mb.ToMesh("Road_Barriers"), "Road_Barriers");
            Part("Barriers", root.transform, barrier, new[] { mConcrete, mYellowStrip }, Vector3.zero, Vector3.one);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                var c = Node(sx < 0 ? "BarrierCollider_L" : "BarrierCollider_R", root.transform, new Vector3(sx * (RoadHalf + 0.45f), 0.6f, zc));
                var bc = c.AddComponent<BoxCollider>();
                bc.size = new Vector3(0.7f, 1.2f, L);
            }
            return SavePrefab(root, "RoadSegment");
        }

        private static GameObject BuildStreetLight()
        {
            // built for the right side of the road (arm reaches towards -X); left side is rotated 180°
            var root = new GameObject("StreetLight");
            Box("Pole", root.transform, mMetal, new Vector3(0f, 4.6f, 0f), new Vector3(0.22f, 9.2f, 0.22f));
            Box("Base", root.transform, mConcrete, new Vector3(0f, 0.3f, 0f), new Vector3(0.5f, 0.6f, 0.5f));
            Box("Arm", root.transform, mMetal, new Vector3(-2.3f, 9.1f, 0f), new Vector3(4.6f, 0.16f, 0.2f));
            Box("LampHead", root.transform, mLampHead, new Vector3(-4.3f, 8.95f, 0f), new Vector3(1.3f, 0.14f, 0.45f));
            Glow("Halo", root.transform, gLampHalo, new Vector3(-4.3f, 8.8f, -0.3f), new Vector2(4f, 3f), false);
            Glow("LightPool", root.transform, gWarm, new Vector3(-5.5f, 0.02f, 0f), new Vector2(15f, 20f), true);
            return SavePrefab(root, "StreetLight");
        }

        private static GameObject BuildBuilding()
        {
            var mb = new MeshBuilder(1);
            mb.Box(0, new Vector3(0f, 0.5f, 0f), Vector3.one); // pivot at the bottom centre
            var unit = SaveMesh(mb.ToMesh("Building_Block"), "Building_Block");

            var root = new GameObject("Building");
            var block = Part("Block", root.transform, unit, new[] { mBuilding }, Vector3.zero, new Vector3(16f, 40f, 16f));
            var strips = new List<Transform>();
            for (int i = 0; i < 4; i++)
                strips.Add(Box("Neon" + i, root.transform, mNeon[i % mNeon.Length], Vector3.zero, Vector3.one).transform);
            var sign = Box("Sign", root.transform, mNeon[(1) % mNeon.Length], Vector3.zero, Vector3.one);
            var beacon = Node("RoofBeacon", root.transform, Vector3.zero);
            Box("Lamp", beacon.transform, mPoliceRed, Vector3.zero, new Vector3(0.6f, 0.6f, 0.6f));
            Glow("Halo", beacon.transform, gPoliceRed, new Vector3(0f, 0f, -0.5f), new Vector2(6f, 6f), false);

            var bp = root.AddComponent<BuildingProp>();
            bp.block = block.transform;
            bp.blockRenderer = block.GetComponent<MeshRenderer>();
            bp.neonStrips = strips.ToArray();
            bp.sign = sign.transform;
            bp.roofBeacon = beacon.transform;
            return SavePrefab(root, "Building");
        }

        private static GameObject BuildTunnelSegment()
        {
            var root = new GameObject("TunnelSegment");
            float L = SegmentLength, zc = L * 0.5f;
            const float h = 7.6f;
            float wallX = RoadHalf + 1.25f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Box("Wall", root.transform, mTunnelWall, new Vector3(sx * (wallX + 0.3f), h * 0.5f, zc), new Vector3(0.6f, h, L + 0.02f));
                Box("Panel", root.transform, mTunnelPanel, new Vector3(sx * (wallX - 0.02f), 1.9f, zc), new Vector3(0.06f, 1.7f, L));
                Box("Stripe", root.transform, mYellowStrip, new Vector3(sx * (wallX - 0.04f), 1.0f, zc), new Vector3(0.04f, 0.08f, L));
                Box("CeilingLights", root.transform, mWarmStrip, new Vector3(sx * 8.5f, h - 0.06f, zc), new Vector3(0.45f, 0.06f, L - 2f));
                for (int k = 0; k < 2; k++)
                    Glow("LightPool", root.transform, gWarm, new Vector3(sx * 7.5f, 0.025f, L * (0.25f + 0.5f * k)), new Vector2(12f, 20f), true);
                Glow("WallGlow", root.transform, gLampHalo, new Vector3(sx * (wallX - 0.1f), h - 1.2f, zc), new Vector2(0.1f, 0.1f), false);
            }
            Box("Ceiling", root.transform, mTunnelWall, new Vector3(0f, h + 0.3f, zc), new Vector3(wallX * 2f + 1.2f, 0.6f, L + 0.02f));
            return SavePrefab(root, "TunnelSegment");
        }

        private static GameObject BuildTunnelPortal()
        {
            // facade facing -Z (towards the approaching player) at local z = 0
            var root = new GameObject("TunnelPortal");
            float open = RoadHalf + 1.55f;
            const float h = 7.6f, top = 22f, width = 70f;
            Box("Left", root.transform, mConcrete, new Vector3(-(open + width * 0.5f), top * 0.5f, -1.2f), new Vector3(width, top, 2.4f));
            Box("Right", root.transform, mConcrete, new Vector3(open + width * 0.5f, top * 0.5f, -1.2f), new Vector3(width, top, 2.4f));
            Box("Lintel", root.transform, mConcrete, new Vector3(0f, (h + top) * 0.5f, -1.2f), new Vector3(open * 2f, top - h, 2.4f));
            Box("Edge", root.transform, mWarmStrip, new Vector3(0f, h + 0.15f, -2.45f), new Vector3(open * 2f, 0.12f, 0.05f));
            for (int sx = -1; sx <= 1; sx += 2)
                Box("Neon", root.transform, mNeon[sx < 0 ? 0 : 1], new Vector3(sx * (open + 3f), h + 3f, -2.45f), new Vector3(0.4f, 5f, 0.05f));
            return SavePrefab(root, "TunnelPortal");
        }

        private static GameObject BuildOverpass()
        {
            var root = new GameObject("Overpass");
            const float y = 8.6f, depth = 12f, span = 140f;
            Box("Deck", root.transform, mConcrete, new Vector3(0f, y, 0f), new Vector3(span, 1.2f, depth));
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Box("Parapet", root.transform, mConcrete, new Vector3(0f, y + 1.05f, sz * (depth * 0.5f - 0.15f)), new Vector3(span, 0.9f, 0.3f));
                Box("Strip", root.transform, mNeon[sz < 0 ? 1 : 2], new Vector3(0f, y - 0.25f, sz * (depth * 0.5f + 0.01f)), new Vector3(span, 0.12f, 0.04f));
            }
            foreach (float x in new[] { -16f, 16f, -48f, 48f })
                Box("Pillar", root.transform, mConcrete, new Vector3(x, (y - 0.6f) * 0.5f, 0f), new Vector3(1.8f, y - 0.6f, 3f));
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Box("UnderLight", root.transform, mWarmStrip, new Vector3(sx * 6f, y - 0.62f, 0f), new Vector3(0.4f, 0.04f, depth - 2f));
                Glow("UnderPool", root.transform, gWarm, new Vector3(sx * 6f, 0.03f, 0f), new Vector2(10f, 14f), true);
            }
            // a few headlight dots of "traffic" crossing above
            for (int i = 0; i < 4; i++)
                Glow("CarLight", root.transform, i % 2 == 0 ? gLampHalo : gRed, new Vector3(-50f + i * 30f, y + 1.1f, -depth * 0.5f - 0.2f), new Vector2(1.2f, 0.6f), false);
            return SavePrefab(root, "Overpass");
        }

        private static GameObject BuildBillboard()
        {
            // right side version; faces the road at an angle
            var root = new GameObject("Billboard");
            for (int sz = -1; sz <= 1; sz += 2)
                Box("Pole", root.transform, mMetal, new Vector3(0f, 5f, sz * 3f), new Vector3(0.3f, 10f, 0.3f));
            var board = Node("Board", root.transform, new Vector3(0f, 11.5f, 0f), Quaternion.Euler(0f, -25f, 0f));
            Box("Frame", board.transform, mTrim, Vector3.zero, new Vector3(0.35f, 4.4f, 10.4f));
            Box("PanelA", board.transform, mNeon[0], new Vector3(-0.2f, 0.9f, 0f), new Vector3(0.05f, 2.2f, 10f));
            Box("PanelB", board.transform, mNeon[2], new Vector3(-0.2f, -1.1f, 0f), new Vector3(0.05f, 1.6f, 10f));
            Box("Stripe", board.transform, mNeon[1], new Vector3(-0.23f, -0.15f, 1.5f), new Vector3(0.05f, 0.3f, 6f));
            Glow("Halo", board.transform, gNeonPink, new Vector3(-0.6f, 0f, 0f), new Vector2(0.1f, 0.1f), false);
            return SavePrefab(root, "Billboard");
        }
    }
}
