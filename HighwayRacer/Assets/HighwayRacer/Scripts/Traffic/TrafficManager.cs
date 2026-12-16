using System;
using System.Collections.Generic;
using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// Spawns pooled traffic ahead of the player, removes it far behind, prevents overlapping spawns
    /// and full-width blockades, answers "what is ahead of me" queries for the AI, and detects overtakes.
    /// </summary>
    public class TrafficManager : MonoBehaviour
    {
        [Serializable]
        public class VehicleEntry
        {
            public string name;
            public GameObject prefab;
            [Tooltip("Relative spawn chance at difficulty 0 / 1.")]
            public float weightEasy = 1f;
            public float weightHard = 1f;
            public int prewarm = 6;
        }

        [Header("Road")]
        public int laneCount = 6;
        public float laneWidth = 3.6f;

        [Header("Vehicles")]
        public List<VehicleEntry> vehicles = new List<VehicleEntry>();

        [Header("Spawning")]
        public float spawnAheadMin = 240f;
        public float spawnAheadMax = 300f;
        public float despawnBehind = 70f;
        public float despawnAhead = 420f;
        [Tooltip("Free distance required in a lane around a new vehicle.")]
        public float minSpawnGap = 16f;
        [Tooltip("Vehicles within ± this Z window count towards a possible blockade.")]
        public float blockadeWindow = 22f;
        [Tooltip("At least this many lanes must stay free in any window.")]
        public int minFreeLanes = 2;
        public int activeVehiclesEasy = 16;
        public int activeVehiclesHard = 38;
        [Tooltip("Traffic speed multiplier at difficulty 0 / 1.")]
        public Vector2 speedScale = new Vector2(0.95f, 1.2f);
        public Vector2 laneChangeScaleRange = new Vector2(0.7f, 1.8f);

        [Header("References")]
        public PlayerCarController player;
        public ScoreManager score;
        public WantedLevelManager wanted;

        public readonly List<TrafficVehicleAI> Active = new List<TrafficVehicleAI>(64);
        public float LaneChangeScale { get; private set; } = 1f;

        public event Action<TrafficVehicleAI> VehicleSpawned;
        public event Action<TrafficVehicleAI> VehicleOvertaken;
        public event Action<TrafficVehicleAI> VehicleHit;

        private readonly List<TrafficVehicleAI> removeBuffer = new List<TrafficVehicleAI>();

        private float Difficulty => GameManager.Instance != null ? GameManager.Instance.Difficulty01 : 0f;
        private float PlayerZ => player != null ? player.transform.position.z : 0f;

        private void Start()
        {
            var pool = ObjectPoolManager.Instance;
            if (pool != null)
                foreach (var v in vehicles)
                    if (v.prefab != null) pool.Prewarm(v.prefab, v.prewarm);
        }

        public float LaneX(int lane) => (lane - (laneCount - 1) * 0.5f) * laneWidth;

        public int ClosestLane(float x)
        {
            int l = Mathf.RoundToInt(x / laneWidth + (laneCount - 1) * 0.5f);
            return Mathf.Clamp(l, 0, laneCount - 1);
        }

        public void ResetSystem(bool clearOnly)
        {
            for (int i = Active.Count - 1; i >= 0; i--) Despawn(Active[i]);
            Active.Clear();
            if (clearOnly) return;

            // initial fill so the road is not empty at start
            float z = PlayerZ + 45f;
            int target = Mathf.RoundToInt(Mathf.Lerp(activeVehiclesEasy, activeVehiclesHard, Difficulty) * 0.7f);
            int guard = 0;
            while (Active.Count < target && guard++ < 200)
            {
                TrySpawnAt(z + UnityEngine.Random.Range(0f, 12f));
                z += (spawnAheadMax - 45f) / Mathf.Max(1, target) ;
                if (z > PlayerZ + spawnAheadMax) z = PlayerZ + 45f + UnityEngine.Random.Range(0f, 30f);
            }
        }

        private void Update()
        {
            if (player == null) return;
            var gm = GameManager.Instance;
            if (gm != null && gm.State == GameState.Paused) return;

            float d = Difficulty;
            LaneChangeScale = Mathf.Lerp(laneChangeScaleRange.x, laneChangeScaleRange.y, d);
            float pz = PlayerZ;

            // ---- overtakes & cleanup ----
            for (int i = Active.Count - 1; i >= 0; i--) if (Active[i] == null) Active.RemoveAt(i);
            removeBuffer.Clear();
            float playerHalf = player.carHalfLength;
            for (int i = 0; i < Active.Count; i++)
            {
                var v = Active[i];
                if (!v.IsActive) { removeBuffer.Add(v); continue; }
                float vz = v.Z;
                if (!v.Overtaken && v.CountsForOvertake && vz + v.length * 0.5f < pz - playerHalf)
                {
                    v.Overtaken = true;
                    if (gm == null || gm.IsPlaying)
                    {
                        if (score != null) score.RegisterOvertake(v);
                        VehicleOvertaken?.Invoke(v);
                    }
                }
                bool chasing = v is PoliceVehicleAI pv && pv.IsChasing;
                float behindLimit = chasing ? 220f : despawnBehind;
                if (vz < pz - behindLimit || vz > pz + despawnAhead) removeBuffer.Add(v);
            }
            foreach (var v in removeBuffer) Despawn(v);

            // ---- spawning ----
            if (gm != null && (gm.State == GameState.GameOver || gm.State == GameState.Menu)) return;
            int target = Mathf.RoundToInt(Mathf.Lerp(activeVehiclesEasy, activeVehiclesHard, d));
            int civilians = 0;
            foreach (var v in Active) if (!(v is PoliceVehicleAI pv2 && pv2.IsChasing)) civilians++;

            // new vehicles appear far ahead (hidden by fog), never right in front of the player
            int attempts = 0;
            while (civilians < target && attempts++ < 3)
            {
                float z = pz + UnityEngine.Random.Range(spawnAheadMin, spawnAheadMax);
                if (TrySpawnAt(z) != null) civilians++;
            }
        }

        private TrafficVehicleAI TrySpawnAt(float z)
        {
            var entry = PickEntry();
            if (entry == null) return null;
            if (RoadProfile.InJumpZone(z, 12f, 10f)) return null;
            // try a few random lanes
            int start = UnityEngine.Random.Range(0, laneCount);
            for (int k = 0; k < laneCount; k++)
            {
                int lane = (start + k) % laneCount;
                if (!IsLaneFree(lane, z, minSpawnGap, minSpawnGap)) continue;
                if (WouldBlock(lane, z)) continue;
                var ai = SpawnVehicle(entry.prefab, lane, z, -1f);
                if (ai != null) return ai;
            }
            return null;
        }

        private VehicleEntry PickEntry()
        {
            float d = Difficulty;
            float total = 0f;
            foreach (var v in vehicles) if (v.prefab) total += Mathf.Lerp(v.weightEasy, v.weightHard, d);
            if (total <= 0f) return null;
            float r = UnityEngine.Random.value * total;
            foreach (var v in vehicles)
            {
                if (!v.prefab) continue;
                r -= Mathf.Lerp(v.weightEasy, v.weightHard, d);
                if (r <= 0f) return v;
            }
            return vehicles[vehicles.Count - 1];
        }

        /// <summary>Spawns a vehicle. speedMs &lt; 0 = random speed from the prefab's range.</summary>
        public TrafficVehicleAI SpawnVehicle(GameObject prefab, int lane, float z, float speedMs)
        {
            var pool = ObjectPoolManager.Instance;
            GameObject go = pool != null
                ? pool.Get(prefab, new Vector3(LaneX(lane), 0f, z), Quaternion.identity, transform)
                : Instantiate(prefab, new Vector3(LaneX(lane), 0f, z), Quaternion.identity, transform);
            var ai = go.GetComponent<TrafficVehicleAI>();
            if (ai == null)
            {
                Debug.LogWarning("[TrafficManager] Prefab has no TrafficVehicleAI: " + prefab.name);
                if (pool != null) pool.Release(go); else Destroy(go);
                return null;
            }
            float s = speedMs;
            if (s < 0f)
            {
                float d = Difficulty;
                float kmh = UnityEngine.Random.Range(ai.speedRangeKmh.x, ai.speedRangeKmh.y) * Mathf.Lerp(speedScale.x, speedScale.y, d);
                s = kmh / 3.6f;
            }
            ai.Init(this, lane, z, s);
            Active.Add(ai);
            VehicleSpawned?.Invoke(ai);
            return ai;
        }

        public void Despawn(TrafficVehicleAI v)
        {
            if (v == null) return;
            v.Deactivate();
            Active.Remove(v);
            var pool = ObjectPoolManager.Instance;
            if (pool != null) pool.Release(v.gameObject); else Destroy(v.gameObject);
        }

        /// <summary>True if no vehicle occupies the lane between z-back and z+front.</summary>
        public bool IsLaneFree(int lane, float z, float back, float front, TrafficVehicleAI ignore = null)
        {
            float lx = LaneX(lane);
            for (int i = 0; i < Active.Count; i++)
            {
                var v = Active[i];
                if (v == ignore || !v.IsActive) continue;
                bool inLane = v.Lane == lane || v.TargetLane == lane || Mathf.Abs(v.X - lx) < laneWidth * 0.75f;
                if (!inLane) continue;
                float vz = v.Z;
                float half = v.length * 0.5f;
                if (vz + half > z - back && vz - half < z + front) return false;
            }
            return true;
        }

        /// <summary>Would placing something in this lane at z leave fewer than minFreeLanes free lanes?</summary>
        public bool WouldBlock(int lane, float z, TrafficVehicleAI ignore = null)
        {
            int occupiedMask = 1 << lane;
            for (int i = 0; i < Active.Count; i++)
            {
                var v = Active[i];
                if (v == ignore || !v.IsActive) continue;
                if (Mathf.Abs(v.Z - z) > blockadeWindow + v.length * 0.5f) continue;
                occupiedMask |= 1 << v.Lane;
                occupiedMask |= 1 << v.TargetLane;
            }
            int occupied = 0;
            for (int l = 0; l < laneCount; l++) if ((occupiedMask & (1 << l)) != 0) occupied++;
            return laneCount - occupied < minFreeLanes;
        }

        public bool CanChangeLane(TrafficVehicleAI v, int newLane)
        {
            if (newLane < 0 || newLane >= laneCount) return false;
            float z = v.Z;
            if (RoadProfile.InJumpZone(z, 25f, 5f)) return false;
            if (!IsLaneFree(newLane, z, v.length * 0.5f + 9f, v.length * 0.5f + 14f, v)) return false;
            if (WouldBlock(newLane, z, v)) return false;
            // don't cut right in front of the player
            if (player != null)
            {
                float pz = player.transform.position.z;
                float px = player.transform.position.x;
                if (Mathf.Abs(px - LaneX(newLane)) < laneWidth && z > pz - 4f && z - pz < 14f) return false;
            }
            return true;
        }

        /// <summary>
        /// Finds the nearest thing ahead (in a corridor of the given width around x). Includes the player
        /// when includePlayer is true.
        /// </summary>
        public bool GetObstacleAhead(TrafficVehicleAI self, float x, float z, float width, float range,
            bool includePlayer, out float gap, out float speedAhead)
        {
            gap = float.MaxValue;
            speedAhead = 0f;
            bool found = false;
            float selfHalfLen = self != null ? self.length * 0.5f : 2f;
            for (int i = 0; i < Active.Count; i++)
            {
                var o = Active[i];
                if (o == self || !o.IsActive) continue;
                float dx = Mathf.Abs(o.X - x);
                if (dx > (o.width + width) * 0.5f + 0.4f) continue;
                float g = (o.Z - o.length * 0.5f) - (z + selfHalfLen);
                if (g < -0.5f || g > range) continue;
                if (g < gap) { gap = g; speedAhead = o.Speed; found = true; }
            }
            if (includePlayer && player != null)
            {
                Vector3 p = player.transform.position;
                if (Mathf.Abs(p.x - x) <= (player.carHalfWidth * 2f + width) * 0.5f + 0.4f)
                {
                    float g = (p.z - player.carHalfLength) - (z + selfHalfLen);
                    if (g >= -0.5f && g <= range && g < gap) { gap = g; speedAhead = player.Speed; found = true; }
                }
            }
            if (found) gap = Mathf.Max(0f, gap);
            return found;
        }

        public void NotifyVehicleHit(TrafficVehicleAI v)
        {
            VehicleHit?.Invoke(v);
            if (v is PoliceVehicleAI police && wanted != null) wanted.ReportPoliceContact(police);
        }
    }
}
