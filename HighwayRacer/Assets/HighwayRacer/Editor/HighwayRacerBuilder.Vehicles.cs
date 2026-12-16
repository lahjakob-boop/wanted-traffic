using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HighwayRacer.EditorTools
{
    public static partial class HighwayRacerBuilder
    {
        // ------------------------------------------------------------------ player cars

        public class CarSpec
        {
            public string id, displayName, fbx, description;
            public int tier, price, upgradeBase;
            public Color paint, stripe, rim, caliper, glow;
            public float maxKmh, nitroKmh, accel, nitroAccel, lateral, lateralAccel, health, nitroSeconds, brake = 20f;
        }

        public static readonly CarSpec[] CarSpecs =
        {
            new CarSpec { id = "hatch_kiwi", displayName = "Kiwi Hatch", fbx = "KiwiHatch.fbx", tier = 1, price = 0, upgradeBase = 150,
                description = "Tiny, light and cheap. Slow and fragile, but nimble enough to slip through traffic.",
                paint = C(150, 205, 40), stripe = C(30, 32, 36), rim = C(40, 40, 44), caliper = C(230, 230, 230), glow = C(120, 255, 60),
                maxKmh = 172f, nitroKmh = 228f, accel = 7.5f, nitroAccel = 15f, lateral = 10.5f, lateralAccel = 36f, health = 70f, nitroSeconds = 3f, brake = 18f },
            new CarSpec { id = "stylized_sedan", displayName = "Sunburst 77", fbx = "StylizedSedan.fbx", tier = 2, price = 2500, upgradeBase = 300,
                description = "The yellow widebody street brawler. Balanced, tough and great at drifting.",
                paint = C(232, 160, 18), stripe = C(30, 32, 36), rim = C(232, 232, 230), caliper = C(210, 22, 22), glow = C(255, 110, 15),
                maxKmh = 190f, nitroKmh = 255f, accel = 9f, nitroAccel = 18f, lateral = 11f, lateralAccel = 38f, health = 90f, nitroSeconds = 4f },
            new CarSpec { id = "muscle_brute", displayName = "Brute V8", fbx = "BruteV8.fbx", tier = 3, price = 6000, upgradeBase = 500,
                description = "Big block V8 and a steel body. Shrugs off crashes, but turns like a boat.",
                paint = C(170, 18, 26), stripe = C(240, 240, 236), rim = C(28, 28, 30), caliper = C(240, 200, 30), glow = C(255, 40, 40),
                maxKmh = 205f, nitroKmh = 272f, accel = 10f, nitroAccel = 19f, lateral = 10.5f, lateralAccel = 34f, health = 130f, nitroSeconds = 4.4f, brake = 19f },
            new CarSpec { id = "gt_arrow", displayName = "Arrow GT", fbx = "ArrowGT.fbx", tier = 4, price = 12000, upgradeBase = 800,
                description = "Wedge-shaped grand tourer with a huge wing. Fast, sharp and hungry for nitro.",
                paint = C(22, 105, 235), stripe = C(250, 250, 250), rim = C(210, 212, 216), caliper = C(255, 120, 10), glow = C(40, 170, 255),
                maxKmh = 225f, nitroKmh = 292f, accel = 11.5f, nitroAccel = 21f, lateral = 12.5f, lateralAccel = 44f, health = 95f, nitroSeconds = 5.2f, brake = 22f },
            new CarSpec { id = "hyper_phantom", displayName = "Phantom X", fbx = "PhantomX.fbx", tier = 5, price = 25000, upgradeBase = 1200,
                description = "The ultimate hypercar. Insane top speed, razor handling and the biggest nitro tank.",
                paint = C(118, 36, 220), stripe = C(18, 18, 20), rim = C(22, 22, 24), caliper = C(60, 255, 200), glow = C(190, 60, 255),
                maxKmh = 250f, nitroKmh = 322f, accel = 13f, nitroAccel = 24f, lateral = 13.5f, lateralAccel = 48f, health = 110f, nitroSeconds = 6f, brake = 24f },
        };

        public static readonly Dictionary<string, GameObject> CarModels = new Dictionary<string, GameObject>();

        private static void BuildCarModels()
        {
            CarModels.Clear();
            foreach (var spec in CarSpecs)
            {
                var m = BuildCarModel(spec);
                if (m != null) CarModels[spec.id] = m;
            }
        }

        private static GameObject BuildCarModel(CarSpec spec)
        {
            string path = Root + "/Models/" + spec.fbx;
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError("[Highway Racer] " + path + " not found.");
                return null;
            }
            if (!importer.isReadable)
            {
                importer.isReadable = true; // needed for dent deformation
                importer.SaveAndReimport();
            }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);

            var root = new GameObject("CarModel_" + spec.id);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.name = System.IO.Path.GetFileNameWithoutExtension(spec.fbx);
            inst.transform.SetParent(root.transform, false);
            inst.transform.localPosition = Vector3.zero;

            // --- normalise scale (FBX unit mismatch) ---
            Bounds b = RendererBounds(inst, root.transform);
            float longest = Mathf.Max(b.size.x, b.size.z);
            if (longest > 20f || longest < 1f)
            {
                float k = 4.4f / longest;
                inst.transform.localScale *= k;
                Debug.Log("[Highway Racer] " + spec.displayName + " model rescaled by " + k);
            }
            b = RendererBounds(inst, root.transform);
            if (b.size.x > b.size.z * 1.2f) inst.transform.localRotation = Quaternion.Euler(0f, 90f, 0f) * inst.transform.localRotation;

            var wheels = FindAll(inst.transform, "Wheel_").Where(t => !t.name.Contains("Collider")).ToList();
            var fl = wheels.FirstOrDefault(t => t.name.EndsWith("FL"));
            var rl = wheels.FirstOrDefault(t => t.name.EndsWith("RL"));
            if (fl != null && rl != null)
            {
                float flz = root.transform.InverseTransformPoint(fl.position).z;
                float rlz = root.transform.InverseTransformPoint(rl.position).z;
                if (flz < rlz) inst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * inst.transform.localRotation;
            }
            b = RendererBounds(inst, root.transform);
            inst.transform.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);
            b = RendererBounds(inst, root.transform);

            // --- materials (per-car colours for paint, stripes, rims, calipers, underglow) ---
            var carMats = new Dictionary<string, Material>
            {
                { "paint", Lit("Car_Paint_" + spec.id, spec.paint, 0.7f, 0.15f) },
                { "stripe", Lit("Car_Stripe_" + spec.id, spec.stripe, 0.6f, 0.1f) },
                { "rim", Lit("Car_Rim_" + spec.id, spec.rim, 0.65f, 0.35f) },
                { "caliper", Lit("Car_Caliper_" + spec.id, spec.caliper, 0.6f) },
                { "glow", Unlit("Car_Underglow_" + spec.id, spec.glow, 2.4f) },
            };
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = MapCarMaterial(mats[i], carMats);
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }

            // --- wheels ---
            var front = new List<Transform>();
            var rear = new List<Transform>();
            float wheelRadius = 0.31f;
            if (wheels.Count >= 4)
            {
                var sorted = wheels.OrderByDescending(t => root.transform.InverseTransformPoint(t.position).z).ToList();
                front.AddRange(sorted.Take(2));
                rear.AddRange(sorted.Skip(2).Take(2));
                var wr = wheels[0].GetComponentInChildren<Renderer>();
                if (wr != null)
                {
                    var wb = RendererBounds(wheels[0].gameObject, wheels[0]);
                    wheelRadius = Mathf.Max(wb.extents.y, wb.extents.z) * wheels[0].lossyScale.y / Mathf.Max(0.0001f, root.transform.lossyScale.y);
                }
            }
            else Debug.LogWarning("[Highway Racer] Wheel_FL/FR/RL/RR not found in " + spec.fbx + "; wheels will not spin.");

            var v = root.AddComponent<CarVisual>();
            v.frontWheels = front.ToArray();
            v.rearWheels = rear.ToArray();
            v.wheelRadius = Mathf.Clamp(wheelRadius, 0.2f, 0.5f);
            var body = FindAll(inst.transform, "Body").Select(t => t.GetComponent<Renderer>()).Where(r => r != null).ToArray();
            if (body.Length == 0) body = inst.GetComponentsInChildren<Renderer>().ToArray();
            v.bodyRenderers = body;
            v.deformTargets = body.Select(r => r.GetComponent<MeshFilter>()).Where(f => f != null).ToArray();
            v.boundsCenter = b.center;
            v.boundsSize = b.size;
            var exhausts = FindAll(inst.transform, "exhaust").Where(t => t.GetComponent<Renderer>() != null).ToList();
            var exPts = new List<Vector3>();
            foreach (var e in exhausts)
            {
                var eb = RendererBounds(e.gameObject, root.transform);
                exPts.Add(new Vector3(eb.center.x, eb.center.y, b.min.z + 0.02f));
            }
            if (exPts.Count == 0)
            {
                exPts.Add(new Vector3(-0.09f, 0.31f, b.min.z + 0.02f));
                exPts.Add(new Vector3(0.09f, 0.31f, b.min.z + 0.02f));
            }
            v.exhaustPoints = exPts.ToArray();
            var contacts = new List<Vector3>();
            foreach (var w in rear)
            {
                Vector3 p = root.transform.InverseTransformPoint(w.position);
                contacts.Add(new Vector3(p.x, 0.02f, p.z));
            }
            if (contacts.Count == 0)
            {
                contacts.Add(new Vector3(-0.75f, 0.02f, b.min.z + 0.9f));
                contacts.Add(new Vector3(0.75f, 0.02f, b.min.z + 0.9f));
            }
            v.rearContacts = contacts.ToArray();
            v.engineSmokePoint = new Vector3(0f, b.max.y * 0.62f, b.max.z - 0.9f);
            v.underglowColor = spec.glow;
            return SavePrefab(root, "CarModel_" + spec.id);
        }

        private static void BuildCarDefinitions(out CarCatalog catalog)
        {
            var cat = ScriptableObject.CreateInstance<CarCatalog>();
            cat.defaultCarId = "stylized_sedan";
            var defs = new List<CarDefinition>();
            foreach (var s in CarSpecs)
            {
                var d = ScriptableObject.CreateInstance<CarDefinition>();
                d.carId = s.id;
                d.displayName = s.displayName;
                d.description = s.description;
                d.tier = s.tier;
                d.price = s.price;
                d.menuColor = Color.Lerp(s.paint, Color.white, 0.25f);
                d.modelPrefab = CarModels.TryGetValue(s.id, out var m) ? m : null;
                d.minSpeedKmh = 70f;
                d.maxSpeedKmh = s.maxKmh;
                d.nitroMaxSpeedKmh = s.nitroKmh;
                d.acceleration = s.accel;
                d.nitroAcceleration = s.nitroAccel;
                d.brakeDeceleration = s.brake;
                d.maxLateralSpeed = s.lateral;
                d.lateralAcceleration = s.lateralAccel;
                d.maxHealth = s.health;
                d.nitroCapacitySeconds = s.nitroSeconds;
                d.upgradeBaseCost = s.upgradeBase;
                d = SaveAsset(d, Gen + "/Car_" + s.id + ".asset");
                defs.Add(d);
            }
            cat.cars = defs;
            catalog = SaveAsset(cat, Gen + "/CarCatalog.asset");
            catalog.cars = defs;
            EditorUtility.SetDirty(catalog);
        }

        private static GameObject BuildPlayerPrefab(GameObject defaultModel)
        {
            if (defaultModel == null)
            {
                Debug.LogError("[Highway Racer] No car model could be built; check Assets/HighwayRacer/Models.");
                return null;
            }
            var visualProto = defaultModel.GetComponent<CarVisual>();
            var root = new GameObject("PlayerCar");
            var pivot = Node("ModelPivot", root.transform, Vector3.zero);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(defaultModel);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.name = defaultModel.name;
            inst.transform.SetParent(pivot.transform, false);
            var visual = inst.GetComponent<CarVisual>();
            Vector3 c = visualProto.boundsCenter, size = visualProto.boundsSize;
            float zMin = c.z - size.z * 0.5f, zMax = c.z + size.z * 0.5f;

            // --- gameplay root ---
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 1300f;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, c.y + 0.05f, c.z);
            col.size = new Vector3(size.x * 0.92f, size.y * 0.75f, size.z * 0.95f);

            var exL = Node("Exhaust_L", root.transform, new Vector3(-0.09f, 0.31f, zMin + 0.02f));
            var exR = Node("Exhaust_R", root.transform, new Vector3(0.09f, 0.31f, zMin + 0.02f));
            var rcL = Node("RearContact_L", root.transform, new Vector3(-0.75f, 0.02f, zMin + 0.9f));
            var rcR = Node("RearContact_R", root.transform, new Vector3(0.75f, 0.02f, zMin + 0.9f));
            var smokePoint = Node("EngineSmoke", root.transform, visualProto.engineSmokePoint);

            var head = Node("Headlight", root.transform, new Vector3(0f, 0.75f, zMax - 0.1f), Quaternion.Euler(9f, 0f, 0f));
            var spot = head.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.range = 55f;
            spot.spotAngle = 70f;
            spot.intensity = urp ? 6f : 2.6f;
            spot.color = new Color(1f, 0.93f, 0.8f);
            spot.shadows = LightShadows.None;
            spot.renderMode = LightRenderMode.ForcePixel;
            var beam = Glow("HeadBeamOnRoad", root.transform, gWhite, new Vector3(0f, 0.03f, zMax + 7f), new Vector2(4.2f, 13f), true);
            var tail = Glow("TailGlowOnRoad", root.transform, gRed, new Vector3(0f, 0.03f, zMin - 1.0f), new Vector2(3.2f, 2.4f), true);
            var under = Glow("Underglow", root.transform, gUnder, new Vector3(0f, 0.02f, 0f), new Vector2(3.4f, 5.6f), true);

            // --- components ---
            var pc = root.AddComponent<PlayerCarController>();
            var drift = root.AddComponent<DriftSystem>();
            var stunt = root.AddComponent<StuntSystem>();
            var nitro = root.AddComponent<NitroSystem>();
            var health = root.AddComponent<HealthSystem>();
            var dmg = root.AddComponent<CarDamageVisuals>();

            pc.modelPivot = pivot.transform;
            pc.visual = visual;
            pc.frontWheels = visual.frontWheels;
            pc.rearWheels = visual.rearWheels;
            pc.wheelRadius = visual.wheelRadius;
            pc.headlights = new[] { spot };
            pc.brakeLightRenderers = visual.bodyRenderers;
            pc.exhaustPoints = new[] { exL.transform, exR.transform };
            pc.rearWheelContacts = new[] { rcL.transform, rcR.transform };
            pc.engineSmokePoint = smokePoint.transform;
            pc.headlightNode = head.transform;
            pc.headBeamGlow = beam.transform;
            pc.tailGlow = tail.transform;
            pc.underglow = under.GetComponent<Renderer>();
            pc.carHalfWidth = size.x * 0.5f * 0.95f;
            pc.carHalfLength = size.z * 0.5f;
            pc.drift = drift; pc.stunt = stunt; pc.nitro = nitro; pc.health = health;

            drift.player = pc; drift.stunt = stunt;
            stunt.player = pc; stunt.drift = drift; stunt.health = health;
            nitro.player = pc;
            dmg.health = health;
            dmg.deformTargets = visual.deformTargets;
            dmg.paintRenderers = visual.bodyRenderers;
            dmg.engineSmokePoint = smokePoint.transform;
            return SavePrefab(root, "PlayerCar");
        }

        private static Material MapCarMaterial(Material m, Dictionary<string, Material> car)
        {
            if (m == null) return car["paint"];
            string n = m.name.ToLowerInvariant();
            if (n.Contains("paint")) return car["paint"];
            if (n.Contains("stripe")) return car["stripe"];
            if (n.Contains("glass")) return pGlass;
            if (n.Contains("chrome")) return pChrome;
            if (n.Contains("trim")) return pTrim;
            if (n.Contains("black")) return pBlack;
            if (n.Contains("tire") || n.Contains("tyre")) return pTire;
            if (n.Contains("rim")) return car["rim"];
            if (n.Contains("hub")) return pHub;
            if (n.Contains("disc")) return pDisc;
            if (n.Contains("caliper")) return car["caliper"];
            if (n.Contains("headlight")) return pHead;
            if (n.Contains("taillight")) return pTail;
            if (n.Contains("indicator")) return pIndic;
            if (n.Contains("glow")) return car["glow"];
            return m;
        }

        private static Bounds RendererBounds(GameObject go, Transform space)
        {
            bool has = false;
            var b = new Bounds();
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 p = space.InverseTransformPoint(r.transform.TransformPoint(c));
                    if (!has) { b = new Bounds(p, Vector3.zero); has = true; }
                    else b.Encapsulate(p);
                }
            }
            return b;
        }

        private static List<Transform> FindAll(Transform root, string contains)
        {
            string c = contains.ToLowerInvariant();
            return root.GetComponentsInChildren<Transform>(true).Where(t => t.name.ToLowerInvariant().Contains(c)).ToList();
        }

        // ------------------------------------------------------------------ traffic & police

        private class VSpec
        {
            public string name;
            public VehicleType type;
            public float L = 4.5f, W = 1.85f, y0 = 0.3f, y1 = 0.85f, y2 = 1.42f;
            public float cabB0 = -1.35f, cabB1 = 0.75f, cabT0 = -1.0f, cabT1 = 0.2f;
            public float wheelR = 0.34f, wheelW = 0.26f;
            public float[] axles;
            public bool spoiler, van, truck, police;
            public Vector2 speed = new Vector2(70, 110);
            public float damage = 1f;
            public Color[] palette;
            public float weightEasy = 1f, weightHard = 1f;
        }

        public static readonly List<GameObject> TrafficPrefabs = new List<GameObject>();
        public static readonly Dictionary<string, GameObject> PolicePrefabs = new Dictionary<string, GameObject>();

        private static void BuildVehiclePrefabs()
        {
            TrafficPrefabs.Clear();
            PolicePrefabs.Clear();
            var civilian = new Color[]
            {
                C(190, 192, 198), C(30, 31, 36), C(140, 24, 28), C(28, 58, 128), C(232, 232, 228),
                C(60, 90, 64), C(210, 140, 30), C(90, 96, 106), C(110, 40, 120), C(20, 110, 120)
            };
            var sporty = new Color[] { C(230, 40, 40), C(255, 200, 20), C(40, 200, 120), C(30, 140, 255), C(250, 250, 250), C(255, 110, 20), C(170, 60, 255) };

            var specs = new List<VSpec>
            {
                new VSpec { name = "Traffic_Sedan", type = VehicleType.Sedan, palette = civilian, speed = new Vector2(70, 110), weightEasy = 4f, weightHard = 3f },
                new VSpec { name = "Traffic_Sports", type = VehicleType.Sports, L = 4.4f, W = 1.95f, y0 = 0.24f, y1 = 0.72f, y2 = 1.13f,
                    cabB0 = -1.3f, cabB1 = 0.45f, cabT0 = -0.95f, cabT1 = -0.05f, wheelR = 0.33f, spoiler = true,
                    palette = sporty, speed = new Vector2(110, 160), damage = 0.9f, weightEasy = 1f, weightHard = 2f },
                new VSpec { name = "Traffic_SUV", type = VehicleType.SUV, L = 4.8f, W = 2.0f, y0 = 0.42f, y1 = 1.12f, y2 = 1.85f,
                    cabB0 = -2.1f, cabB1 = 0.9f, cabT0 = -2.05f, cabT1 = 0.35f, wheelR = 0.4f, wheelW = 0.3f,
                    palette = civilian, speed = new Vector2(65, 105), damage = 1.15f, weightEasy = 2f, weightHard = 2f },
                new VSpec { name = "Traffic_Van", type = VehicleType.Van, L = 5.2f, W = 2.05f, y0 = 0.38f, y1 = 1.05f, y2 = 2.25f,
                    wheelR = 0.37f, wheelW = 0.28f, van = true, palette = new[] { C(235, 235, 235), C(200, 200, 205), C(30, 60, 120), C(200, 40, 30), C(40, 40, 45) },
                    speed = new Vector2(60, 95), damage = 1.2f, weightEasy = 1.5f, weightHard = 1.5f },
                new VSpec { name = "Traffic_Truck", type = VehicleType.Truck, L = 9.5f, W = 2.5f, y0 = 0.45f, y1 = 1.4f, y2 = 3.5f,
                    wheelR = 0.52f, wheelW = 0.34f, truck = true, axles = new[] { 3.4f, -2.6f, -3.75f },
                    palette = new[] { C(200, 30, 30), C(30, 80, 170), C(235, 235, 235), C(240, 170, 20), C(30, 110, 60) },
                    speed = new Vector2(55, 85), damage = 1.6f, weightEasy = 1f, weightHard = 1.3f },
                new VSpec { name = "Police_Cruiser", type = VehicleType.Police, police = true, speed = new Vector2(75, 105), damage = 1f, weightEasy = 0.45f, weightHard = 0.8f },
                new VSpec { name = "Police_Interceptor", type = VehicleType.Police, police = true, L = 4.4f, W = 1.95f, y0 = 0.24f, y1 = 0.72f, y2 = 1.13f,
                    cabB0 = -1.3f, cabB1 = 0.45f, cabT0 = -0.95f, cabT1 = -0.05f, wheelR = 0.33f, spoiler = true, speed = new Vector2(90, 120), damage = 1.1f },
                new VSpec { name = "Police_SUV", type = VehicleType.Police, police = true, L = 4.9f, W = 2.05f, y0 = 0.45f, y1 = 1.15f, y2 = 1.9f,
                    cabB0 = -2.15f, cabB1 = 0.9f, cabT0 = -2.1f, cabT1 = 0.35f, wheelR = 0.42f, wheelW = 0.3f, speed = new Vector2(80, 110), damage = 1.5f },
                new VSpec { name = "Police_Van", type = VehicleType.Police, police = true, van = true, L = 5.3f, W = 2.08f, y0 = 0.4f, y1 = 1.08f, y2 = 2.3f,
                    cabT0 = -1.7f, cabT1 = 0.3f, wheelR = 0.38f, wheelW = 0.3f, speed = new Vector2(75, 100), damage = 1.8f },
            };

            var wheelMeshes = new Dictionary<string, Mesh>();
            foreach (var s in specs)
            {
                string wkey = s.wheelR.ToString("0.00") + "_" + s.wheelW.ToString("0.00");
                if (!wheelMeshes.TryGetValue(wkey, out var wm))
                {
                    var mb = new MeshBuilder(2);
                    mb.Cylinder(0, 1, Vector3.zero, s.wheelR, s.wheelW, 0, 14);
                    mb.Cylinder(1, 1, new Vector3(0f, 0f, 0f), s.wheelR * 0.62f, s.wheelW + 0.02f, 0, 10);
                    wm = SaveMesh(mb.ToMesh("Wheel_" + wkey), "Wheel_" + wkey);
                    wheelMeshes[wkey] = wm;
                }
                var prefab = BuildVehicle(s, wm);
                if (s.police) PolicePrefabs[s.name] = prefab;
                else TrafficPrefabs.Add(prefab);
                vehicleWeights[prefab] = new Vector2(s.weightEasy, s.weightHard);
            }
        }

        private static readonly Dictionary<GameObject, Vector2> vehicleWeights = new Dictionary<GameObject, Vector2>();

        private static Mesh BuildBodyMesh(VSpec s)
        {
            // submeshes: 0 paint, 1 glass, 2 trim, 3 headlight, 4 taillight, 5 extra (cargo / police white)
            var mb = new MeshBuilder(6);
            float L = s.L, W = s.W, hl = L * 0.5f;
            if (s.truck)
            {
                float cabLen = 2.4f;
                mb.Box(2, new Vector3(0f, 0.62f, 0f), new Vector3(W * 0.8f, 0.35f, L * 0.97f));                    // chassis
                mb.Slab(0, 0.55f, 2.95f, W, W * 0.94f, hl - cabLen, hl, hl - cabLen + 0.05f, hl - 0.35f);        // cab
                mb.Slab(1, 1.7f, 2.65f, W * 0.86f, W * 0.82f, hl - 0.3f, hl - 0.06f, hl - 0.6f, hl - 0.36f);     // windshield
                mb.Box(5, new Vector3(0f, 2.15f, -hl + (L - cabLen - 0.2f) * 0.5f), new Vector3(W * 1.02f, 3.0f, L - cabLen - 0.2f)); // cargo box
                mb.Box(2, new Vector3(0f, 0.55f, hl - 0.02f), new Vector3(W, 0.3f, 0.12f));                       // bumper
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    mb.Box(3, new Vector3(sx * W * 0.36f, 0.9f, hl - 0.02f), new Vector3(0.38f, 0.2f, 0.08f));
                    mb.Box(4, new Vector3(sx * W * 0.4f, 0.85f, -hl - 0.02f), new Vector3(0.3f, 0.18f, 0.08f));
                }
                return mb.ToMesh(s.name + "_Body");
            }

            mb.Slab(0, s.y0, s.y1, W, W * 0.97f, -hl, hl, -hl + 0.12f, hl - 0.3f);                                 // lower body
            mb.Box(2, new Vector3(0f, s.y0 + 0.1f, hl - 0.03f), new Vector3(W * 1.01f, 0.2f, 0.12f));                // front bumper
            mb.Box(2, new Vector3(0f, s.y0 + 0.1f, -hl + 0.03f), new Vector3(W * 1.01f, 0.2f, 0.12f));               // rear bumper
            mb.Box(2, new Vector3(0f, s.y0 - 0.06f, 0f), new Vector3(W * 0.9f, 0.12f, L * 0.9f));                     // underbody

            if (s.van)
            {
                float front = hl - 1.0f;
                mb.Slab(0, s.y1, s.y2, W * 0.97f, W * 0.93f, -hl + 0.04f, front, -hl + 0.08f, front - 0.3f);
                mb.Slab(1, s.y1 + 0.05f, s.y2 - 0.08f, W * 0.9f, W * 0.86f, front - 0.02f, front + 0.04f, front - 0.32f, front - 0.26f); // windshield
                for (int sx = -1; sx <= 1; sx += 2)
                    mb.Box(1, new Vector3(sx * W * 0.475f, s.y1 + 0.55f, front - 1.0f), new Vector3(0.05f, 0.5f, 1.2f));          // side windows
            }
            else
            {
                mb.Slab(1, s.y1, s.y2, W * 0.88f, W * 0.7f, s.cabB0, s.cabB1, s.cabT0, s.cabT1);                   // cabin glass
                mb.Slab(0, s.y2, s.y2 + 0.05f, W * 0.71f, W * 0.68f, s.cabT0, s.cabT1, s.cabT0 + 0.02f, s.cabT1 - 0.02f); // roof
                for (int sx = -1; sx <= 1; sx += 2)                                                                 // B-pillars
                    mb.Box(0, new Vector3(sx * W * 0.4f, (s.y1 + s.y2) * 0.5f, (s.cabT0 + s.cabT1) * 0.5f), new Vector3(0.06f, s.y2 - s.y1, 0.12f));
            }

            for (int sx = -1; sx <= 1; sx += 2)
            {
                mb.Box(3, new Vector3(sx * W * 0.33f, s.y1 - 0.15f, hl - 0.2f), new Vector3(W * 0.22f, 0.12f, 0.24f));
                mb.Box(4, new Vector3(sx * W * 0.34f, s.y1 - 0.13f, -hl + 0.07f), new Vector3(W * 0.26f, 0.13f, 0.2f));
            }
            if (s.spoiler)
            {
                mb.Box(2, new Vector3(0f, s.y1 + 0.3f, -hl + 0.28f), new Vector3(W * 0.92f, 0.05f, 0.32f));
                for (int sx = -1; sx <= 1; sx += 2) mb.Box(2, new Vector3(sx * W * 0.32f, s.y1 + 0.15f, -hl + 0.3f), new Vector3(0.05f, 0.28f, 0.12f));
            }
            if (s.police)
            {
                mb.Box(5, new Vector3(0f, (s.y0 + s.y1) * 0.5f + 0.04f, 0.15f), new Vector3(W * 1.005f, 0.24f, L * 0.42f)); // white door band
                mb.Box(2, new Vector3(0f, s.y2 + 0.09f, (s.cabT0 + s.cabT1) * 0.5f), new Vector3(W * 0.62f, 0.08f, 0.3f));   // light bar base
                mb.Box(2, new Vector3(0f, s.y0 + 0.22f, hl + 0.08f), new Vector3(W * 0.7f, 0.25f, 0.1f));                    // push bar
            }
            return mb.ToMesh(s.name + "_Body");
        }

        private static GameObject BuildVehicle(VSpec s, Mesh wheelMesh)
        {
            var root = new GameObject(s.name);
            var bodyMesh = SaveMesh(BuildBodyMesh(s), s.name + "_Body");
            var extra = s.truck ? mCargo : mWhite;
            var body = Part("Body", root.transform, bodyMesh,
                new[] { s.police ? mPoliceBody : mPaint, mGlass, mTrim, mHeadlight, mTaillight, extra }, Vector3.zero, Vector3.one);

            // wheels
            var wheels = new List<Transform>();
            float[] axles = s.axles ?? new[] { s.L * 0.5f - 0.85f, -s.L * 0.5f + 0.85f };
            foreach (float z in axles)
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    var w = Part("Wheel", root.transform, wheelMesh, new[] { mTire, mRim },
                        new Vector3(sx * (s.W * 0.5f - s.wheelW * 0.5f + 0.02f), s.wheelR, z), Vector3.one);
                    wheels.Add(w.transform);
                }

            float hl = s.L * 0.5f;
            float tailY = s.truck ? 0.85f : s.y1 - 0.13f;
            float tailX = s.truck ? s.W * 0.4f : s.W * 0.34f;
            // tail light glows (always on) + glow on the road
            for (int sx = -1; sx <= 1; sx += 2)
                Glow("TailGlow", root.transform, gRed, new Vector3(sx * tailX, tailY, -hl - 0.06f), new Vector2(0.7f, 0.5f), false);
            Glow("TailGlowRoad", root.transform, gRed, new Vector3(0f, 0.03f, -hl - 1.1f), new Vector2(s.W * 1.3f, 2.4f), true);
            Glow("HeadBeamRoad", root.transform, gWhite, new Vector3(0f, 0.03f, hl + 4.5f), new Vector2(s.W * 1.7f, 8.5f), true);

            var brake = Node("BrakeGlow", root.transform, Vector3.zero);
            for (int sx = -1; sx <= 1; sx += 2)
                Glow("Brake", brake.transform, gRedBright, new Vector3(sx * tailX, tailY, -hl - 0.08f), new Vector2(1.1f, 0.8f), false);
            Glow("BrakeRoad", brake.transform, gRed, new Vector3(0f, 0.035f, -hl - 1.5f), new Vector2(s.W * 1.5f, 3.2f), true);
            brake.SetActive(false);

            var indL = new List<GameObject>();
            var indR = new List<GameObject>();
            for (int sx = -1; sx <= 1; sx += 2)
            {
                var a = Glow(sx < 0 ? "IndicatorL_Rear" : "IndicatorR_Rear", root.transform, gOrange, new Vector3(sx * (s.W * 0.5f - 0.05f), tailY + 0.12f, -hl - 0.06f), new Vector2(0.5f, 0.5f), false);
                var f = Glow(sx < 0 ? "IndicatorL_Front" : "IndicatorR_Front", root.transform, gOrange, new Vector3(sx * (s.W * 0.5f - 0.05f), tailY, hl + 0.05f), new Vector2(0.4f, 0.4f), false);
                a.SetActive(false); f.SetActive(false);
                (sx < 0 ? indL : indR).Add(a);
                (sx < 0 ? indL : indR).Add(f);
            }

            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            var col = root.AddComponent<BoxCollider>();
            float top = s.truck ? 3.65f : s.y2 + 0.05f;
            col.center = new Vector3(0f, (s.y0 * 0.5f + top) * 0.5f, 0f);
            col.size = new Vector3(s.W * 0.98f, top - s.y0 * 0.5f, s.L * 0.98f);

            TrafficVehicleAI ai;
            if (s.police)
            {
                var p = root.AddComponent<PoliceVehicleAI>();
                ai = p;
                float barY = s.y2 + 0.18f;
                float barZ = (s.cabT0 + s.cabT1) * 0.5f;
                var red = Node("LightRed", root.transform, Vector3.zero);
                var blue = Node("LightBlue", root.transform, Vector3.zero);
                Box("Lens", red.transform, mPoliceRed, new Vector3(-s.W * 0.17f, barY, barZ), new Vector3(s.W * 0.27f, 0.11f, 0.26f));
                Glow("Halo", red.transform, gPoliceRed, new Vector3(-s.W * 0.2f, barY, barZ - 0.2f), new Vector2(2.6f, 1.6f), false);
                Glow("RoadFlash", red.transform, gPoliceRed, new Vector3(-1.5f, 0.04f, 0f), new Vector2(6f, 9f), true);
                Box("Lens", blue.transform, mPoliceBlue, new Vector3(s.W * 0.17f, barY, barZ), new Vector3(s.W * 0.27f, 0.11f, 0.26f));
                Glow("Halo", blue.transform, gPoliceBlue, new Vector3(s.W * 0.2f, barY, barZ - 0.2f), new Vector2(2.6f, 1.6f), false);
                Glow("RoadFlash", blue.transform, gPoliceBlue, new Vector3(1.5f, 0.04f, 0f), new Vector2(6f, 9f), true);
                Box("LensOff", root.transform, mPoliceDim, new Vector3(0f, barY - 0.01f, barZ), new Vector3(s.W * 0.6f, 0.09f, 0.24f));
                red.SetActive(false);
                blue.SetActive(false);
                p.redLights = new[] { red };
                p.blueLights = new[] { blue };
                var redL = Node("RedPointLight", root.transform, new Vector3(-0.5f, barY + 0.4f, barZ)).AddComponent<Light>();
                redL.type = LightType.Point; redL.color = new Color(1f, 0.15f, 0.2f); redL.range = 14f; redL.intensity = urp ? 4f : 2.5f; redL.enabled = false;
                redL.shadows = LightShadows.None;
                var blueL = Node("BluePointLight", root.transform, new Vector3(0.5f, barY + 0.4f, barZ)).AddComponent<Light>();
                blueL.type = LightType.Point; blueL.color = new Color(0.2f, 0.35f, 1f); blueL.range = 14f; blueL.intensity = urp ? 4f : 2.5f; blueL.enabled = false;
                blueL.shadows = LightShadows.None;
                p.redPointLight = redL;
                p.bluePointLight = blueL;
                var siren = root.AddComponent<AudioSource>();
                siren.playOnAwake = false;
                siren.loop = true;
                siren.spatialBlend = 1f;
                p.siren = siren;
            }
            else ai = root.AddComponent<TrafficVehicleAI>();

            ai.type = s.type;
            ai.length = s.L;
            ai.width = s.W;
            ai.speedRangeKmh = s.speed;
            ai.damageMultiplier = s.damage;
            ai.wheels = wheels.ToArray();
            ai.wheelRadius = s.wheelR;
            ai.paintRenderer = body.GetComponent<MeshRenderer>();
            ai.paintMaterialIndex = 0;
            if (s.palette != null) ai.paintColors = s.palette;
            ai.brakeGlow = brake;
            ai.indicatorLeft = indL.ToArray();
            ai.indicatorRight = indR.ToArray();
            ai.safeGap = s.truck ? 10f : 7f;
            return SavePrefab(root, s.name);
        }
    }
}
