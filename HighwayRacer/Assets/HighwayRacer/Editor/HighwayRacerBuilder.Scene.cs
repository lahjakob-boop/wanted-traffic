using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace HighwayRacer.EditorTools
{
    public static partial class HighwayRacerBuilder
    {
        public static readonly Color FogColor = new Color(0.035f, 0.04f, 0.075f);

        private static void BuildScene(GameObject playerPrefab, CarCatalog catalog)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------------- lighting & atmosphere ----------------
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.17f, 0.18f, 0.26f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = FogColor;
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 340f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = 0.4f;
            var moonLight = new GameObject("Moonlight").AddComponent<Light>();
            moonLight.type = LightType.Directional;
            moonLight.color = new Color(0.55f, 0.62f, 0.95f);
            moonLight.intensity = urp ? 0.45f : 0.35f;
            moonLight.shadows = LightShadows.None;
            moonLight.transform.rotation = Quaternion.Euler(38f, -25f, 0f);

            // ---------------- data assets ----------------
            var assets = ScriptableObject.CreateInstance<GameAssets>();
            assets.smokeMaterial = fxSmoke;
            assets.sparkMaterial = fxSpark;
            assets.flameMaterial = fxFlame;
            assets.glowParticleMaterial = fxGlowParticle;
            assets.speedLineMaterial = fxSpeedLine;
            assets.skidMaterial = fxSkid;
            assets.glowMaterial = gWarm;
            assets = SaveAsset(assets, Gen + "/GameAssets.asset");

            var car = catalog != null ? catalog.Default : null;

            // ---------------- managers ----------------
            var gmGO = new GameObject("GameManager");
            var gm = gmGO.AddComponent<GameManager>();
            var score = gmGO.AddComponent<ScoreManager>();
            var mult = gmGO.AddComponent<MultiplierSystem>();
            var currency = gmGO.AddComponent<CurrencyManager>();
            var wanted = gmGO.AddComponent<WantedLevelManager>();

            var pool = new GameObject("ObjectPool").AddComponent<ObjectPoolManager>();
            var road = new GameObject("Road").AddComponent<RoadGenerator>();
            var traffic = new GameObject("Traffic").AddComponent<TrafficManager>();
            var police = new GameObject("Police").AddComponent<PoliceManager>();
            var pickups = new GameObject("Pickups").AddComponent<PickupManager>();
            var audio = new GameObject("Audio").AddComponent<AudioManager>();

            var skidGO = new GameObject("SkidMarks");
            skidGO.AddComponent<MeshFilter>();
            var skidR = skidGO.AddComponent<MeshRenderer>();
            skidR.sharedMaterial = fxSkid;
            var skid = skidGO.AddComponent<SkidMarks>();

            // ---------------- player ----------------
            var playerGO = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            playerGO.transform.position = Vector3.zero;
            var player = playerGO.GetComponent<PlayerCarController>();
            var health = playerGO.GetComponent<HealthSystem>();
            var nitro = playerGO.GetComponent<NitroSystem>();
            var drift = playerGO.GetComponent<DriftSystem>();
            var stunt = playerGO.GetComponent<StuntSystem>();

            // ---------------- camera ----------------
            var camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            var cam = camGO.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = FogColor;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 1200f;
            cam.fieldOfView = 60f;
            cam.allowHDR = true;
            camGO.AddComponent<AudioListener>();
            var camCtrl = camGO.AddComponent<CameraController>();
            camCtrl.target = player;
            camCtrl.nitro = nitro;
            camGO.transform.position = new Vector3(0f, 2.9f, -6.6f);

            // ---------------- distant skyline + moon ----------------
            BuildSkyline(player.transform);

            // ---------------- audio ----------------
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (mixer != null)
            {
                audio.mixer = mixer;
                audio.sfxGroup = mixer.FindMatchingGroups("SFX").FirstOrDefault(g => g.name == "SFX");
                audio.musicGroup = mixer.FindMatchingGroups("Music").FirstOrDefault(g => g.name == "Music");
                if (audio.sfxGroup == null || audio.musicGroup == null)
                    Debug.LogWarning("[Highway Racer] Mixer groups SFX/Music not found; volume falls back to direct AudioSource control.");
            }
            else Debug.LogWarning("[Highway Racer] GameMixer.mixer could not be loaded; volume falls back to direct AudioSource control.");

            audio.engineLoop = Clip("engine_loop.wav");
            audio.driftLoop = Clip("drift_loop.wav");
            audio.nitroLoop = Clip("nitro_loop.wav");
            audio.windLoop = Clip("wind_loop.wav");
            audio.sirenLoop = Clip("siren_loop.wav");
            audio.musicTracks = new[] { Clip("music_neon_drive.ogg"), Clip("music_night_phonk.ogg") }.Where(c => c != null).ToArray();
            audio.crashClips = new[] { Clip("crash_1.wav"), Clip("crash_2.wav"), Clip("crash_3.wav") }.Where(c => c != null).ToArray();
            audio.scrapeClip = Clip("scrape.wav");
            audio.brakeClip = Clip("brake.wav");
            audio.accelerateClip = Clip("accelerate.wav");
            audio.pickupMoneyClip = Clip("pickup_money.wav");
            audio.pickupHealthClip = Clip("pickup_health.wav");
            audio.pickupNitroClip = Clip("pickup_nitro.wav");
            audio.multiplierUpClip = Clip("multiplier_up.wav");
            audio.multiplierDownClip = Clip("multiplier_down.wav");
            audio.spinClip = Clip("spin.wav");
            audio.wantedClip = Clip("wanted.wav");
            audio.gameOverClip = Clip("game_over.wav");
            audio.uiClickClip = Clip("ui_click.wav");
            audio.nitroStartClip = Clip("nitro_start.wav");

            // ---------------- UI ----------------
            var canvasGO = new GameObject("HUD", typeof(RectTransform));
            canvasGO.layer = LayerMask.NameToLayer("UI");
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();
            var ui = canvasGO.AddComponent<UIManager>();
            var font = HUDBuilder.LoadFont();
            HUDBuilder.Build(ui, canvasGO.transform, font);
            var garage = canvasGO.AddComponent<GarageMenu>();
            HUDBuilder.BuildGarage(garage, canvasGO.transform, font);
            CreateEventSystem();

            // ---------------- wiring ----------------
            gm.assets = assets;
            gm.startingCar = car;
            gm.catalog = catalog;
            gm.garage = garage;
            garage.game = gm; garage.catalog = catalog; garage.currency = currency; garage.audioManager = audio;
            gm.player = player; gm.health = health; gm.nitro = nitro; gm.drift = drift; gm.stunt = stunt;
            gm.score = score; gm.multipliers = mult; gm.currency = currency; gm.traffic = traffic; gm.police = police;
            gm.wanted = wanted; gm.pickups = pickups; gm.road = road; gm.pool = pool; gm.ui = ui; gm.audioManager = audio;
            gm.cameraController = camCtrl; gm.skidMarks = skid;

            score.multipliers = mult; score.player = player;
            mult.player = player;

            drift.score = score; drift.multipliers = mult; drift.skidMarks = skid;
            stunt.score = score; stunt.multipliers = mult;
            health.cameraController = camCtrl;

            road.player = player;
            road.segmentLength = SegmentLength;
            road.roadSegmentPrefab = pRoad;
            road.tunnelSegmentPrefab = pTunnel;
            road.tunnelPortalPrefab = pPortal;
            road.overpassPrefab = pOverpass;
            road.streetLightPrefab = pLamp;
            road.buildingPrefab = pBuilding;
            road.billboardPrefab = pBillboard;
            road.lampX = RoadHalf + 1.3f;
            road.housePrefab = pHouse;
            road.treePrefab = pTree;
            road.warehousePrefab = pWarehouse;
            road.hillPrefab = pHill;
            road.turbinePrefab = pTurbine;
            road.jumpRampPrefab = pJumpRamp;
            road.jumpGapPrefab = pJumpGap;

            traffic.player = player; traffic.score = score; traffic.wanted = wanted;
            traffic.laneCount = Lanes; traffic.laneWidth = LaneWidth;
            traffic.vehicles.Clear();
            foreach (var p in TrafficPrefabs)
            {
                var w = vehicleWeights.TryGetValue(p, out var ww) ? ww : Vector2.one;
                traffic.vehicles.Add(new TrafficManager.VehicleEntry { name = p.name, prefab = p, weightEasy = w.x, weightHard = w.y, prewarm = 6 });
            }
            if (PolicePrefabs.TryGetValue("Police_Cruiser", out var cruiser))
            {
                var w = vehicleWeights[cruiser];
                traffic.vehicles.Add(new TrafficManager.VehicleEntry { name = "Police_Cruiser (patrol)", prefab = cruiser, weightEasy = w.x, weightHard = w.y, prewarm = 2 });
            }

            police.traffic = traffic; police.wanted = wanted; police.player = player;
            police.tiers.Clear();
            AddTier(police, "Cruiser", "Police_Cruiser", 1, 200f, 8f, 0.7f, 1f, 1f);
            AddTier(police, "Interceptor", "Police_Interceptor", 2, 245f, 11f, 1.1f, 1f, 1f);
            AddTier(police, "SUV", "Police_SUV", 3, 215f, 9.5f, 1.4f, 1.5f, 1.1f);
            AddTier(police, "Van", "Police_Van", 4, 205f, 8.5f, 1.25f, 1.8f, 0.9f);

            pickups.player = player; pickups.traffic = traffic; pickups.health = health; pickups.nitro = nitro; pickups.currency = currency;
            pickups.moneyPrefab = pMoney; pickups.healthPrefab = pHealth; pickups.nitroPrefab = pNitro;

            audio.player = player; audio.nitro = nitro; audio.drift = drift; audio.stunt = stunt; audio.health = health;
            audio.pickups = pickups; audio.multipliers = mult; audio.wanted = wanted;

            ui.game = gm; ui.player = player; ui.health = health; ui.nitro = nitro; ui.drift = drift; ui.stunt = stunt;
            ui.score = score; ui.multipliers = mult; ui.currency = currency; ui.wanted = wanted; ui.pickups = pickups; ui.audioManager = audio;

            // save prefab-instance overrides on the player
            PrefabUtility.RecordPrefabInstancePropertyModifications(drift);
            PrefabUtility.RecordPrefabInstancePropertyModifications(stunt);
            PrefabUtility.RecordPrefabInstancePropertyModifications(health);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            var list = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        private static void AddTier(PoliceManager pm, string name, string prefabName, int minLevel, float maxKmh, float accel, float aggression, float damage, float weight)
        {
            if (!PolicePrefabs.TryGetValue(prefabName, out var prefab)) return;
            pm.tiers.Add(new PoliceManager.PoliceTier
            {
                name = name, prefab = prefab, minWantedLevel = minLevel, chaseMaxSpeedKmh = maxKmh,
                chaseAcceleration = accel, aggression = aggression, damageMultiplier = damage, spawnWeight = weight
            });
        }

        private static AudioClip Clip(string file)
        {
            var c = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/" + file);
            if (c == null) Debug.LogWarning("[Highway Racer] Missing audio clip " + file);
            return c;
        }

        private static void CreateEventSystem()
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var t = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (t != null) es.AddComponent(t);
            else es.AddComponent<StandaloneInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        private static void BuildSkyline(Transform player)
        {
            var root = new GameObject("DistantCity");
            var follow = root.AddComponent<WorldFollower>();
            follow.target = player;
            follow.followZ = 1f;
            var mb = new MeshBuilder(1);
            mb.Box(0, new Vector3(0f, 0.5f, 0f), Vector3.one);
            var unit = SaveMesh(mb.ToMesh("Skyline_Block"), "Skyline_Block");
            var state = Random.state;
            Random.InitState(4242);
            for (int i = 0; i < 70; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                float x = side * Random.Range(130f, 420f);
                float z = Random.Range(-150f, 900f);
                float w = Random.Range(25f, 60f);
                float h = Random.Range(60f, 280f);
                var go = Part("Tower", root.transform, unit, new[] { mSkyline }, new Vector3(x, 0f, z), new Vector3(w, h, w));
                if (Random.value < 0.35f)
                    Box("Spire", go.transform, mPoliceRed, new Vector3(0f, 1.01f, 0f), new Vector3(0.05f, 0.02f, 0.05f));
            }
            // far horizon towers straight ahead (visible at the end of the road)
            for (int i = 0; i < 16; i++)
            {
                float x = Random.Range(-260f, 260f);
                if (Mathf.Abs(x) < 40f) x += Mathf.Sign(x == 0 ? 1 : x) * 60f;
                Part("HorizonTower", root.transform, unit, new[] { mSkyline }, new Vector3(x, 0f, Random.Range(950f, 1100f)), new Vector3(Random.Range(30f, 70f), Random.Range(120f, 320f), 40f));
            }
            Part("Moon", root.transform, SphereMesh, new[] { mMoon }, new Vector3(-260f, 330f, 1000f), Vector3.one * 60f);
            Random.state = state;
        }
    }
}
