using System.Collections.Generic;
using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// Generic prefab pool used for road segments, buildings, lamps, traffic, police and pickups,
    /// so nothing is instantiated or destroyed while driving (no GC spikes / stutter).
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public class ObjectPoolManager : MonoBehaviour
    {
        public static ObjectPoolManager Instance { get; private set; }

        private readonly Dictionary<GameObject, Stack<GameObject>> pools = new Dictionary<GameObject, Stack<GameObject>>();
        private Transform poolRoot;

        public int TotalPooled { get; private set; }

        private void Awake()
        {
            Instance = this;
            var go = new GameObject("[Pool]");
            go.transform.SetParent(transform, false);
            poolRoot = go.transform;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Prewarm(GameObject prefab, int count)
        {
            if (prefab == null) return;
            var stack = GetStack(prefab);
            for (int i = stack.Count; i < count; i++)
            {
                var go = CreateInstance(prefab);
                go.SetActive(false);
                go.transform.SetParent(poolRoot, false);
                go.GetComponent<PooledObject>().inPool = true;
                stack.Push(go);
                TotalPooled++;
            }
        }

        public GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            var stack = GetStack(prefab);
            GameObject go = null;
            while (stack.Count > 0 && go == null)
            {
                go = stack.Pop();
                if (go != null) TotalPooled--;
            }
            if (go == null) go = CreateInstance(prefab);

            var t = go.transform;
            t.SetParent(parent, false);
            t.SetPositionAndRotation(position, rotation);
            var rb = go.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.position = position;
                rb.rotation = rotation;
            }
            go.GetComponent<PooledObject>().inPool = false;
            go.SetActive(true);
            return go;
        }

        public void Release(GameObject go)
        {
            if (go == null) return;
            var po = go.GetComponent<PooledObject>();
            if (po == null || po.sourcePrefab == null)
            {
                Destroy(go);
                return;
            }
            if (po.inPool) return;
            po.inPool = true;
            go.SetActive(false);
            go.transform.SetParent(poolRoot, false);
            GetStack(po.sourcePrefab).Push(go);
            TotalPooled++;
        }

        private Stack<GameObject> GetStack(GameObject prefab)
        {
            if (!pools.TryGetValue(prefab, out var s))
            {
                s = new Stack<GameObject>();
                pools[prefab] = s;
            }
            return s;
        }

        private GameObject CreateInstance(GameObject prefab)
        {
            var go = Instantiate(prefab, poolRoot);
            go.name = prefab.name;
            var po = go.GetComponent<PooledObject>();
            if (po == null) po = go.AddComponent<PooledObject>();
            po.sourcePrefab = prefab;
            return go;
        }
    }
}
