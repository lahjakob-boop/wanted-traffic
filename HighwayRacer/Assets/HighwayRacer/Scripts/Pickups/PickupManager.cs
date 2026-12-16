using System;
using System.Collections.Generic;
using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// Spawns Money / Health / Nitro pickups ahead of the player in lanes that are free of traffic,
    /// recycles them behind the player and applies their effect when collected.
    /// </summary>
    public class PickupManager : MonoBehaviour
    {
        public static PickupManager Instance { get; private set; }

        [Header("Prefabs")]
        public GameObject moneyPrefab;
        public GameObject healthPrefab;
        public GameObject nitroPrefab;

        [Header("Spawning")]
        public Vector2 spacing = new Vector2(35f, 75f);
        public float spawnAhead = 230f;
        public float despawnBehind = 25f;
        public float moneyWeight = 6f;
        public float healthWeight = 1.2f;
        public float nitroWeight = 2f;
        [Tooltip("Chance that a money pickup comes as a short line of coins.")]
        [Range(0f, 1f)] public float moneyLineChance = 0.45f;
        public Vector2Int moneyLineCount = new Vector2Int(3, 6);
        public float moneyLineSpacing = 6f;

        [Header("References")]
        public PlayerCarController player;
        public TrafficManager traffic;
        public HealthSystem health;
        public NitroSystem nitro;
        public CurrencyManager currency;

        public event Action<Pickup> Collected;

        private readonly List<Pickup> active = new List<Pickup>(32);
        private float nextZ;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            var pool = ObjectPoolManager.Instance;
            if (pool != null)
            {
                pool.Prewarm(moneyPrefab, 16);
                pool.Prewarm(healthPrefab, 3);
                pool.Prewarm(nitroPrefab, 4);
            }
            if (GameManager.Instance != null) GameManager.Instance.OriginShifted += OnOriginShifted;
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null) GameManager.Instance.OriginShifted -= OnOriginShifted;
            if (Instance == this) Instance = null;
        }

        private void OnOriginShifted(Vector3 offset) => nextZ += offset.z;

        public void ResetSystem()
        {
            for (int i = active.Count - 1; i >= 0; i--) Release(active[i]);
            active.Clear();
            float pz = player != null ? player.transform.position.z : 0f;
            nextZ = pz + 60f;
        }

        private void Update()
        {
            if (player == null) return;
            var gm = GameManager.Instance;
            if (gm != null && gm.State == GameState.Paused) return;
            float pz = player.transform.position.z;

            for (int i = active.Count - 1; i >= 0; i--)
            {
                var p = active[i];
                if (p == null || !p.gameObject.activeSelf) { active.RemoveAt(i); continue; }
                if (p.transform.position.z < pz - despawnBehind) Release(p);
            }

            if (gm != null && (gm.State == GameState.GameOver || gm.State == GameState.Menu)) return;
            int guard = 0;
            while (nextZ < pz + spawnAhead && guard++ < 8)
            {
                SpawnGroup(nextZ);
                nextZ += UnityEngine.Random.Range(spacing.x, spacing.y);
            }
        }

        private void SpawnGroup(float z)
        {
            if (RoadProfile.InJumpZone(z, 8f, 6f)) return;
            PickupType type = PickType();
            int count = 1;
            if (type == PickupType.Money && UnityEngine.Random.value < moneyLineChance)
                count = UnityEngine.Random.Range(moneyLineCount.x, moneyLineCount.y + 1);

            int lanes = traffic != null ? traffic.laneCount : 6;
            int start = UnityEngine.Random.Range(0, lanes);
            for (int k = 0; k < lanes; k++)
            {
                int lane = (start + k) % lanes;
                float len = (count - 1) * moneyLineSpacing;
                if (traffic != null && !traffic.IsLaneFree(lane, z + len * 0.5f, len * 0.5f + 14f, len * 0.5f + 14f)) continue;
                float x = traffic != null ? traffic.LaneX(lane) : 0f;
                for (int i = 0; i < count; i++) Spawn(type, new Vector3(x, 0f, z + i * moneyLineSpacing));
                return;
            }
        }

        private PickupType PickType()
        {
            float hw = healthWeight;
            float nw = nitroWeight;
            if (health != null) hw *= Mathf.Lerp(3f, 0.25f, health.Health01);   // more health when hurt
            if (nitro != null) nw *= Mathf.Lerp(2.2f, 0.4f, nitro.Amount);      // more nitro when empty
            float total = moneyWeight + hw + nw;
            float r = UnityEngine.Random.value * total;
            if (r < moneyWeight) return PickupType.Money;
            if (r < moneyWeight + hw) return PickupType.Health;
            return PickupType.Nitro;
        }

        private void Spawn(PickupType type, Vector3 pos)
        {
            GameObject prefab = type == PickupType.Money ? moneyPrefab : type == PickupType.Health ? healthPrefab : nitroPrefab;
            if (prefab == null) return;
            var pool = ObjectPoolManager.Instance;
            var go = pool != null ? pool.Get(prefab, pos, Quaternion.identity, transform) : Instantiate(prefab, pos, Quaternion.identity, transform);
            var p = go.GetComponent<Pickup>();
            if (p != null) active.Add(p);
        }

        public void Collect(Pickup p)
        {
            switch (p.type)
            {
                case PickupType.Money:
                    if (currency != null) currency.AddMoney(Mathf.RoundToInt(p.value));
                    break;
                case PickupType.Health:
                    if (health != null) health.Heal(p.value);
                    break;
                case PickupType.Nitro:
                    if (nitro != null) nitro.Refill(p.value);
                    break;
            }
            Vector3 vel = player != null ? player.Velocity * 0.8f : Vector3.zero;
            VfxFactory.EmitBurst(p.visual != null ? p.visual.position : p.transform.position, p.color, 22, vel);
            Collected?.Invoke(p);
            Release(p);
        }

        private void Release(Pickup p)
        {
            if (p == null) return;
            active.Remove(p);
            var pool = ObjectPoolManager.Instance;
            if (pool != null) pool.Release(p.gameObject); else Destroy(p.gameObject);
        }
    }
}
