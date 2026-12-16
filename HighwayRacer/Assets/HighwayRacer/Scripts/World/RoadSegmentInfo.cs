using UnityEngine;

namespace HighwayRacer
{
    /// <summary>Marks the ground pieces of a road segment so RoadGenerator can tint them per district.</summary>
    public class RoadSegmentInfo : MonoBehaviour
    {
        public Renderer[] ground;
    }
}
