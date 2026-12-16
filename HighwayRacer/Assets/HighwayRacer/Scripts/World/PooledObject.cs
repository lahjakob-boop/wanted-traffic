using UnityEngine;

namespace HighwayRacer
{
    /// <summary>Remembers which prefab a pooled instance came from.</summary>
    public class PooledObject : MonoBehaviour
    {
        public GameObject sourcePrefab;
        public bool inPool;
    }
}
