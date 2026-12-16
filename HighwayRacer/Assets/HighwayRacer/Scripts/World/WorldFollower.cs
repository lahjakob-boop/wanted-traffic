using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// Keeps distant scenery (skyline, moon, sky glow) at a fixed distance from the player along Z,
    /// so the far city panorama never runs out.
    /// </summary>
    public class WorldFollower : MonoBehaviour
    {
        public Transform target;
        [Range(0f, 1f)] public float followZ = 1f;
        public float zOffset;

        private void LateUpdate()
        {
            if (target == null) return;
            Vector3 p = transform.position;
            p.z = target.position.z * followZ + zOffset;
            transform.position = p;
        }
    }
}
