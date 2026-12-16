using UnityEditor;
using UnityEngine;

namespace HighwayRacer.EditorTools
{
    public static partial class HighwayRacerBuilder
    {
        // world
        private static Material mRoad, mGround, mConcrete, mTunnelWall, mTunnelPanel, mMetal, mMarking, mMarkingEdge, mYellowStrip;
        private static Material mLampHead, mBuilding, mSkyline, mMoon, mWarmStrip;
        private static Material[] mNeon;
        // vehicles
        private static Material mPaint, mGlass, mTrim, mHeadlight, mTaillight, mCargo, mWhite, mPoliceBody, mTire, mRim, mPoliceRed, mPoliceBlue, mPoliceDim, mIndicator;
        // glows
        private static Material gWarm, gRed, gRedBright, gWhite, gOrange, gPoliceRed, gPoliceBlue, gGold, gHealth, gNitro, gUnder, gNeonPink, gNeonCyan, gLampHalo;
        // pickups
        private static Material mGold, mHealth, mHealthWhite, mNitro, mNitroCap;
        // player
        private static Material pGlass, pChrome, pTrim, pBlack, pTire, pHub, pDisc, pHead, pTail, pIndic;
        // fx
        private static Material fxSmoke, fxSpark, fxFlame, fxGlowParticle, fxSpeedLine, fxSkid;

        private static Material SaveMat(Material m)
        {
            string path = MatDir + "/" + m.name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                existing.shader = m.shader;
                existing.CopyPropertiesFromMaterial(m);
                existing.shaderKeywords = m.shaderKeywords;
                existing.renderQueue = m.renderQueue;
                existing.globalIlluminationFlags = m.globalIlluminationFlags;
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static Color C(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);

        private static Material Lit(string name, Color c, float smooth = 0.4f, float metal = 0f, Color? emission = null)
        {
            var m = new Material(litShader) { name = name };
            m.SetColor("_Color", c);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Glossiness", smooth);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            m.enableInstancing = true;
            return SaveMat(m);
        }

        private static Material Unlit(string name, Color c, float intensity = 1f, float shade = 0f, float fog = 1f)
        {
            var m = new Material(unlitFog) { name = name };
            m.SetColor("_Color", c);
            m.SetFloat("_Intensity", intensity);
            m.SetFloat("_Shade", shade);
            m.SetFloat("_FogInfluence", fog);
            m.enableInstancing = true;
            return SaveMat(m);
        }

        private static Material GlowMat(string name, Color c, float intensity, float falloff = 2f)
        {
            var m = new Material(glowShader) { name = name };
            m.SetColor("_Color", c);
            m.SetFloat("_Intensity", intensity);
            m.SetFloat("_Falloff", falloff);
            return SaveMat(m);
        }

        private static Material BuildingMat(string name, Color facade, float lit, float intensity, float fog)
        {
            var m = new Material(buildingShader) { name = name };
            m.SetColor("_BaseColor", facade);
            m.SetFloat("_LitRatio", lit);
            m.SetFloat("_WindowIntensity", intensity);
            m.SetFloat("_FogInfluence", fog);
            return SaveMat(m);
        }

        private static Material ParticleMat(string name, Shader s, Color tint, float intensity, float softness)
        {
            var m = new Material(s) { name = name };
            m.SetColor("_Color", tint);
            m.SetFloat("_Intensity", intensity);
            m.SetFloat("_Softness", softness);
            return SaveMat(m);
        }

        private static void CreateMaterials()
        {
            // ---- world ----
            mRoad = Lit("Road_Asphalt", C(26, 27, 31), 0.62f);
            mGround = Lit("Ground", C(12, 13, 16), 0.1f);
            mConcrete = Lit("Concrete", C(88, 90, 96), 0.25f);
            mTunnelWall = Lit("Tunnel_Wall", C(60, 62, 68), 0.3f);
            mTunnelPanel = Lit("Tunnel_Panel", C(150, 152, 158), 0.45f);
            mMetal = Lit("Metal_Dark", C(40, 42, 46), 0.5f, 0.6f);
            mMarking = Unlit("Road_Marking", C(200, 200, 195), 0.75f);
            mMarkingEdge = Unlit("Road_Marking_Edge", C(230, 225, 210), 0.85f);
            mYellowStrip = Unlit("Barrier_Strip", C(255, 170, 30), 0.9f);
            mWarmStrip = Unlit("Light_Strip_Warm", C(255, 196, 120), 2.2f);
            mLampHead = Unlit("Lamp_Head", C(255, 210, 150), 2.6f);
            mBuilding = BuildingMat("Building_Windows", C(15, 16, 21), 0.33f, 1.35f, 1f);
            mSkyline = BuildingMat("Skyline_Windows", C(12, 13, 20), 0.22f, 1.1f, 0.4f);
            mMoon = Unlit("Moon", C(225, 230, 255), 1.3f, 0f, 0.15f);
            mNeon = new[]
            {
                Unlit("Neon_Pink", C(255, 60, 170), 2.2f, 0f, 0.6f),
                Unlit("Neon_Cyan", C(40, 220, 255), 2.2f, 0f, 0.6f),
                Unlit("Neon_Purple", C(160, 80, 255), 2.2f, 0f, 0.6f),
                Unlit("Neon_Orange", C(255, 140, 40), 2.2f, 0f, 0.6f),
            };

            // ---- traffic vehicles ----
            mPaint = Lit("Vehicle_Paint", Color.white, 0.55f, 0.1f);
            mGlass = Lit("Vehicle_Glass", C(18, 22, 30), 0.85f);
            mTrim = Lit("Vehicle_Trim", C(22, 22, 24), 0.3f);
            mHeadlight = Unlit("Vehicle_Headlight", C(255, 245, 225), 2.2f);
            mTaillight = Unlit("Vehicle_Taillight", C(255, 30, 20), 1.8f);
            mIndicator = Unlit("Vehicle_Indicator", C(255, 150, 20), 2.5f);
            mCargo = Lit("Vehicle_Cargo", C(200, 202, 206), 0.3f);
            mWhite = Lit("Vehicle_White", C(235, 235, 235), 0.5f);
            mPoliceBody = Lit("Police_Body", C(16, 20, 38), 0.6f, 0.1f);
            mTire = Lit("Vehicle_Tire", C(14, 14, 15), 0.15f);
            mRim = Lit("Vehicle_Rim", C(170, 172, 178), 0.6f, 0.7f);
            mPoliceRed = Unlit("Police_Light_Red", C(255, 30, 40), 3f);
            mPoliceBlue = Unlit("Police_Light_Blue", C(30, 90, 255), 3f);
            mPoliceDim = Unlit("Police_Light_Off", C(50, 40, 60), 1f);

            // ---- glows ----
            gWarm = GlowMat("Glow_LampPool", C(255, 190, 120), 0.32f, 1.6f);
            gLampHalo = GlowMat("Glow_LampHalo", C(255, 200, 140), 0.55f, 2.5f);
            gRed = GlowMat("Glow_Tail", C(255, 30, 20), 0.9f, 2.2f);
            gRedBright = GlowMat("Glow_Brake", C(255, 40, 25), 2.2f, 2f);
            gWhite = GlowMat("Glow_Headbeam", C(255, 240, 210), 0.22f, 1.4f);
            gOrange = GlowMat("Glow_Indicator", C(255, 150, 20), 1.6f, 2f);
            gPoliceRed = GlowMat("Glow_Police_Red", C(255, 30, 40), 1.8f, 1.6f);
            gPoliceBlue = GlowMat("Glow_Police_Blue", C(40, 90, 255), 1.8f, 1.6f);
            gGold = GlowMat("Glow_Money", C(255, 200, 60), 0.9f, 2f);
            gHealth = GlowMat("Glow_Health", C(255, 60, 70), 0.9f, 2f);
            gNitro = GlowMat("Glow_Nitro", C(60, 150, 255), 0.9f, 2f);
            gUnder = GlowMat("Glow_Underglow", C(255, 110, 20), 0.6f, 1.5f);
            gNeonPink = GlowMat("Glow_Neon_Pink", C(255, 60, 170), 0.5f, 2f);
            gNeonCyan = GlowMat("Glow_Neon_Cyan", C(40, 220, 255), 0.5f, 2f);

            // ---- pickups ----
            mGold = Unlit("Pickup_Money", C(255, 196, 40), 1.35f, 1f);
            mHealth = Unlit("Pickup_Health", C(255, 50, 65), 1.35f, 1f);
            mHealthWhite = Unlit("Pickup_Health_White", C(255, 245, 245), 1.2f, 1f);
            mNitro = Unlit("Pickup_Nitro", C(40, 140, 255), 1.35f, 1f);
            mNitroCap = Unlit("Pickup_Nitro_Cap", C(220, 230, 240), 1.2f, 1f);

            // ---- player car (names keep the FBX material names so damage/brake lights find them) ----
            pGlass = Lit("Car_Glass", C(40, 44, 50), 0.9f);
            pChrome = Lit("Car_Chrome", C(205, 208, 212), 0.8f, 1f);
            pTrim = Lit("Car_Trim", C(40, 42, 45), 0.4f);
            pBlack = Lit("Car_Black", C(12, 12, 13), 0.3f);
            pTire = Lit("Car_Tire", C(22, 22, 23), 0.15f);
            pHub = Lit("Car_Hub", C(140, 142, 146), 0.6f, 0.8f);
            pDisc = Lit("Car_BrakeDisc", C(90, 90, 92), 0.5f, 0.9f);
            pHead = Unlit("Car_Headlight", C(255, 250, 235), 2.4f);
            pTail = Unlit("Car_Taillight", C(255, 20, 10), 1.3f);
            pIndic = Unlit("Car_Indicator", C(255, 120, 10), 1.6f);

            // ---- effects ----
            fxSmoke = ParticleMat("FX_Smoke", particleAlpha, Color.white, 1f, 1.4f);
            fxSpark = ParticleMat("FX_Spark", particleAdd, Color.white, 2f, 1f);
            fxFlame = ParticleMat("FX_NitroFlame", particleAdd, Color.white, 2.2f, 1.2f);
            fxGlowParticle = ParticleMat("FX_GlowParticle", particleAdd, Color.white, 1.6f, 1.6f);
            fxSpeedLine = ParticleMat("FX_SpeedLine", particleAdd, Color.white, 1f, 0.8f);
            var skid = new Material(skidShader) { name = "FX_SkidMarks" };
            skid.SetColor("_Color", Color.white);
            fxSkid = SaveMat(skid);
        }
    }
}
