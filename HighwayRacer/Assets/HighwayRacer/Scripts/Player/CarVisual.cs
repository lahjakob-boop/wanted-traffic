using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// Sits on the root of a car model prefab (visual only). Tells the player car where the wheels,
    /// paint and lights are, and how big the car is, so models can be swapped at runtime (garage).
    /// All positions are in the model root's local space (model root = car origin, front = +Z).
    /// </summary>
    public class CarVisual : MonoBehaviour
    {
        public Transform[] frontWheels;
        public Transform[] rearWheels;
        public float wheelRadius = 0.31f;
        [Tooltip("Renderers with the paint / tail light materials (dents, damage darkening, brake lights).")]
        public Renderer[] bodyRenderers;
        public MeshFilter[] deformTargets;
        public Vector3 boundsCenter = new Vector3(0f, 0.7f, 0f);
        public Vector3 boundsSize = new Vector3(1.9f, 1.4f, 4.4f);
        public Vector3[] exhaustPoints = { new Vector3(-0.09f, 0.31f, -2.2f), new Vector3(0.09f, 0.31f, -2.2f) };
        public Vector3[] rearContacts = { new Vector3(-0.75f, 0.02f, -1.2f), new Vector3(0.75f, 0.02f, -1.2f) };
        public Vector3 engineSmokePoint = new Vector3(0f, 0.9f, 1.3f);
        public Color underglowColor = new Color(1f, 0.43f, 0.06f);
    }
}
