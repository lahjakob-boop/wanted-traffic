using System;
using System.Collections.Generic;
using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// Runs the police chase: when the chase starts every police car on the road joins in, and over
    /// time more (and stronger) police cars are sent from behind, based on the wanted level.
    /// </summary>
    public class PoliceManager : MonoBehaviour
    {
        [Serializable]
        public class PoliceTier
        {
            public string name = "Cruiser";
            public GameObject prefab;
            [Tooltip("Wanted level from which this tier can be sent.")]
            public int minWantedLevel = 1;
            public float chaseMaxSpeedKmh = 195f;
            public float chaseAcceleration = 8f;
            [Range(0f, 2f)] public float aggression = 0.8f;
            public float damageMultiplier = 1f;
            public float spawnWeight = 1f;
        }

        public List<PoliceTier> tiers = new List<PoliceTier>();

        [Header("Reinforcements")]
        public int baseMaxChasers = 1;
        public float chasersPerLevel = 0.8f;
        public int absoluteMaxChasers = 7;
        public float baseSpawnInterval = 11f;
        public float minSpawnInterval = 3.5f;
        [Tooltip("Spawn interval multiplier per wanted level.")]
        public float spawnIntervalPerLevel = 0.75f;
        public Vector2 spawnBehindDistance = new Vector2(55f, 85f);

        [Header("References")]
        public TrafficManager traffic;
        public WantedLevelManager wanted;
        public PlayerCarController player;

        public int ActiveChasers { get; private set; }

        private float spawnTimer;

        private void OnEnable()
        {
            if (wanted != null) wanted.ChaseStarted += OnChaseStarted;
            if (traffic != null) traffic.VehicleSpawned += OnVehicleSpawned;
        }

        private void OnDisable()
        {
            if (wanted != null) wanted.ChaseStarted -= OnChaseStarted;
            if (traffic != null) traffic.VehicleSpawned -= OnVehicleSpawned;
        }

        private void Start()
        {
            var pool = ObjectPoolManager.Instance;
            if (pool != null) foreach (var t in tiers) if (t.prefab) pool.Prewarm(t.prefab, 2);
        }

        public void ResetSystem()
        {
            spawnTimer = 3f;
            ActiveChasers = 0;
        }

        private void OnChaseStarted()
        {
            spawnTimer = 3f;
            if (traffic == null) return;
            foreach (var v in traffic.Active)
                if (v is PoliceVehicleAI p && p.IsActive && !p.IsChasing)
                    p.BeginChase(TierForPrefabOrLevel(p));
        }

        private void OnVehicleSpawned(TrafficVehicleAI v)
        {
            // police that spawn as regular traffic during a chase join the chase immediately
            if (wanted != null && wanted.ChaseActive && v is PoliceVehicleAI p && !p.IsChasing)
                p.BeginChase(TierForPrefabOrLevel(p));
        }

        private PoliceTier TierForPrefabOrLevel(PoliceVehicleAI p)
        {
            var po = p.GetComponent<PooledObject>();
            if (po != null)
                foreach (var t in tiers)
                    if (t.prefab == po.sourcePrefab) return t;
            return PickTier(wanted != null ? wanted.Level : 1);
        }

        public PoliceTier PickTier(int level)
        {
            float total = 0f;
            foreach (var t in tiers)
                if (t.prefab && level >= t.minWantedLevel) total += t.spawnWeight * (1f + (level - t.minWantedLevel) * 0.3f);
            if (total <= 0f) return tiers.Count > 0 ? tiers[0] : null;
            float r = UnityEngine.Random.value * total;
            foreach (var t in tiers)
            {
                if (!t.prefab || level < t.minWantedLevel) continue;
                r -= t.spawnWeight * (1f + (level - t.minWantedLevel) * 0.3f);
                if (r <= 0f) return t;
            }
            return tiers[0];
        }

        public int MaxChasers(int level)
        {
            return Mathf.Min(absoluteMaxChasers, baseMaxChasers + Mathf.FloorToInt((level - 1) * chasersPerLevel) + Mathf.FloorToInt((wanted != null ? wanted.ChaseTime : 0f) / 90f));
        }

        private void Update()
        {
            if (wanted == null || !wanted.ChaseActive || traffic == null || player == null) return;
            var gm = GameManager.Instance;
            if (gm != null && !gm.IsPlaying) return;

            int count = 0;
            bool near = false;
            foreach (var v in traffic.Active)
                if (v is PoliceVehicleAI p && p.IsChasing && p.IsActive)
                {
                    count++;
                    if (Mathf.Abs(player.transform.position.z - p.Z) < wanted.pressureDistance) near = true;
                    // the further back a police car is, the harder it pushes to catch up
                    float behind = player.transform.position.z - p.Z;
                    p.SetRubberBand(behind > 100f ? 1.2f : 1f);
                }
            ActiveChasers = count;
            wanted.PoliceNearby = near;

            spawnTimer -= Time.deltaTime;
            int level = Mathf.Max(1, wanted.Level);
            if (spawnTimer > 0f || count >= MaxChasers(level)) return;

            float interval = Mathf.Max(minSpawnInterval, baseSpawnInterval * Mathf.Pow(spawnIntervalPerLevel, level - 1));
            spawnTimer = interval;
            SpawnChaser(level);
        }

        private void SpawnChaser(int level)
        {
            var tier = PickTier(level);
            if (tier == null || tier.prefab == null) return;
            float pz = player.transform.position.z;
            for (int attempt = 0; attempt < 6; attempt++)
            {
                int lane = UnityEngine.Random.Range(0, traffic.laneCount);
                float z = pz - UnityEngine.Random.Range(spawnBehindDistance.x, spawnBehindDistance.y);
                if (!traffic.IsLaneFree(lane, z, 10f, 10f)) continue;
                var ai = traffic.SpawnVehicle(tier.prefab, lane, z, player.Speed * 0.95f);
                if (ai is PoliceVehicleAI p)
                {
                    p.Overtaken = true;
                    if (!p.IsChasing) p.BeginChase(tier);
                }
                return;
            }
        }
    }
}
