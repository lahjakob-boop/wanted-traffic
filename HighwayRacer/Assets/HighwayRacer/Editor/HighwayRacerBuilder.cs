using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HighwayRacer.EditorTools
{
    /// <summary>
    /// One-click project builder: Tools > Highway Racer > Build Game.
    /// Creates materials, procedural low-poly meshes, all prefabs (player car from StylizedSedan.fbx,
    /// traffic, police, pickups, road pieces, buildings...), wires the Audio Mixer and audio clips,
    /// builds the HUD and saves a ready-to-play scene. Safe to run again (assets are updated in place).
    /// Works with the Built-in render pipeline and with URP.
    /// </summary>
    public static partial class HighwayRacerBuilder
    {
        public const string Root = "Assets/HighwayRacer";
        public const string Gen = Root + "/Generated";
        public const string MatDir = Gen + "/Materials";
        public const string MeshDir = Gen + "/Meshes";
        public const string PrefabDir = Gen + "/Prefabs";
        public const string ScenePath = Root + "/Scenes/HighwayRacer.unity";
        public const string CarFbxPath = Root + "/Models/StylizedSedan.fbx";
        public const string MixerPath = Root + "/Audio/Mixer/GameMixer.mixer";

        private static bool urp;
        private static Shader litShader, unlitFog, glowShader, buildingShader, particleAdd, particleAlpha, skidShader;

        [MenuItem("Tools/Highway Racer/Build Game (scene, prefabs, materials)", priority = 0)]
        public static void BuildGame()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Highway Racer", "Preparing folders and shaders...", 0.05f);
                EnsureFolders();
                if (!FindShaders()) return;

                EditorUtility.DisplayProgressBar("Highway Racer", "Materials...", 0.15f);
                CreateMaterials();

                EditorUtility.DisplayProgressBar("Highway Racer", "Player cars...", 0.25f);
                BuildCarModels();
                BuildCarDefinitions(out var catalog);
                CarModels.TryGetValue("stylized_sedan", out var defaultModel);
                var player = BuildPlayerPrefab(defaultModel);

                EditorUtility.DisplayProgressBar("Highway Racer", "Traffic and police...", 0.4f);
                BuildVehiclePrefabs();

                EditorUtility.DisplayProgressBar("Highway Racer", "Pickups...", 0.5f);
                BuildPickupPrefabs();

                EditorUtility.DisplayProgressBar("Highway Racer", "Road, tunnels, buildings...", 0.6f);
                BuildWorldPrefabs();
                BuildSceneryPrefabs();

                EditorUtility.DisplayProgressBar("Highway Racer", "Scene, HUD, audio...", 0.8f);
                BuildScene(player, catalog);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[Highway Racer] Build complete. Scene: " + ScenePath + " — press Play. Render pipeline: " + (urp ? "URP" : "Built-in"));
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        [MenuItem("Tools/Highway Racer/Open Game Scene", priority = 1)]
        public static void OpenScene()
        {
            if (File.Exists(ScenePath)) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
            else Debug.LogWarning("[Highway Racer] Scene not built yet. Run Tools > Highway Racer > Build Game.");
        }

        [MenuItem("Tools/Highway Racer/Reset Save Data (money, high score, volume)", priority = 20)]
        public static void ResetSave()
        {
            SaveSystem.DeleteAll();
            Debug.Log("[Highway Racer] Save data deleted.");
        }

        // ------------------------------------------------------------------ helpers

        private static void EnsureFolders()
        {
            foreach (var p in new[] { Gen, MatDir, MeshDir, PrefabDir, Root + "/Scenes" })
            {
                if (AssetDatabase.IsValidFolder(p)) continue;
                string parent = Path.GetDirectoryName(p).Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, Path.GetFileName(p));
            }
        }

        private static bool FindShaders()
        {
            var rp = GraphicsSettings.currentRenderPipeline;
            urp = rp != null && rp.GetType().Name.Contains("Universal");
            if (rp != null && !urp)
                Debug.LogWarning("[Highway Racer] Unknown render pipeline (" + rp.GetType().Name + "). Built for URP/Built-in; lit materials may need manual conversion.");

            litShader = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard");
            if (litShader == null) litShader = Shader.Find("Standard");
            unlitFog = Shader.Find("HighwayRacer/UnlitFog");
            glowShader = Shader.Find("HighwayRacer/GlowAdditive");
            buildingShader = Shader.Find("HighwayRacer/Building");
            particleAdd = Shader.Find("HighwayRacer/ParticleAdditive");
            particleAlpha = Shader.Find("HighwayRacer/ParticleAlpha");
            skidShader = Shader.Find("HighwayRacer/SkidMark");
            if (litShader == null || unlitFog == null || glowShader == null || buildingShader == null ||
                particleAdd == null || particleAlpha == null || skidShader == null)
            {
                Debug.LogError("[Highway Racer] Shaders not found. Make sure Assets/HighwayRacer/Shaders imported without errors.");
                return false;
            }
            return true;
        }

        private static T SaveAsset<T>(T obj, string path) where T : Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                if (obj is Mesh newMesh && existing is Mesh oldMesh)
                {
                    oldMesh.Clear();
                    EditorUtility.CopySerialized(newMesh, oldMesh);
                }
                else
                {
                    EditorUtility.CopySerialized(obj, existing);
                }
                existing.name = Path.GetFileNameWithoutExtension(path);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(obj, path);
            return obj;
        }

        private static Mesh SaveMesh(Mesh m, string name) => SaveAsset(m, MeshDir + "/" + name + ".asset");

        private static GameObject SavePrefab(GameObject go, string name)
        {
            string path = PrefabDir + "/" + name + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static Mesh Builtin(string name) => Resources.GetBuiltinResource<Mesh>(name);
        private static Mesh CubeMesh => Builtin("Cube.fbx");
        private static Mesh QuadMesh => Builtin("Quad.fbx");
        private static Mesh SphereMesh => Builtin("Sphere.fbx");

        private static GameObject Node(string name, Transform parent, Vector3 pos, Quaternion? rot = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            return go;
        }

        private static GameObject Part(string name, Transform parent, Mesh mesh, Material[] mats, Vector3 pos, Vector3 scale, Quaternion? rot = null, bool shadows = false)
        {
            var go = Node(name, parent, pos, rot);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = shadows;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }

        private static GameObject Box(string name, Transform parent, Material mat, Vector3 center, Vector3 size)
            => Part(name, parent, CubeMesh, new[] { mat }, center, size);

        /// <summary>Additive glow quad. horizontal = lying on the road, otherwise facing the camera (-Z).</summary>
        private static GameObject Glow(string name, Transform parent, Material mat, Vector3 pos, Vector2 size, bool horizontal)
        {
            var rot = horizontal ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity;
            return Part(name, parent, QuadMesh, new[] { mat }, pos, new Vector3(size.x, size.y, 1f), rot);
        }
    }
}
