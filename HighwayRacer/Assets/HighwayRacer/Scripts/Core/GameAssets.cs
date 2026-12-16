using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// Shared materials used by code-created effects (particles, skid marks, glows).
    /// Created by the editor builder so every shader is referenced and included in builds (WebGL too).
    /// </summary>
    [CreateAssetMenu(menuName = "Highway Racer/Game Assets", fileName = "GameAssets")]
    public class GameAssets : ScriptableObject
    {
        public static GameAssets Instance { get; set; }

        [Header("Particles")]
        public Material smokeMaterial;
        public Material sparkMaterial;
        public Material flameMaterial;
        public Material glowParticleMaterial;
        public Material speedLineMaterial;

        [Header("World")]
        public Material skidMaterial;
        public Material glowMaterial;
    }
}
