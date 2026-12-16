using System;
using System.Collections.Generic;
using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// Player health (0..max). Collision damage depends on the vehicle type and the impact intensity.
    /// A short global invulnerability plus a per-vehicle cooldown stop one long contact from
    /// draining health repeatedly.
    /// </summary>
    public class HealthSystem : MonoBehaviour
    {
        public float maxHealth = 100f;

        [Header("Collision damage (at intensity 1)")]
        public float sedanDamage = 9f;
        public float sportsDamage = 8f;
        public float suvDamage = 12f;
        public float vanDamage = 13f;
        public float truckDamage = 20f;
        public float policeDamage = 11f;
        [Tooltip("Global damage scale (lower = easier).")]
        public float damageScale = 1f;

        [Header("Protection")]
        public float invulnerabilityTime = 0.7f;
        public float sameVehicleCooldown = 1.6f;

        [Header("References")]
        public CameraController cameraController;

        public float Health { get; private set; }
        public float Health01 => maxHealth > 0f ? Health / maxHealth : 0f;
        public bool IsDead { get; private set; }
        public bool IsInvulnerable => invulnTimer > 0f;

        public event Action<float, Vector3> Damaged;  // amount, world point
        public event Action<float> Healed;
        public event Action Died;

        private float invulnTimer;
        private readonly Dictionary<TrafficVehicleAI, float> vehicleCooldowns = new Dictionary<TrafficVehicleAI, float>();
        private readonly List<TrafficVehicleAI> cooldownKeys = new List<TrafficVehicleAI>();

        public void ResetHealth(float max)
        {
            maxHealth = Mathf.Max(1f, max);
            Health = maxHealth;
            IsDead = false;
            invulnTimer = 1.5f; // short grace period at start
            vehicleCooldowns.Clear();
            Healed?.Invoke(0f);
        }

        public float DamageFor(VehicleType type)
        {
            switch (type)
            {
                case VehicleType.Sports: return sportsDamage;
                case VehicleType.SUV: return suvDamage;
                case VehicleType.Van: return vanDamage;
                case VehicleType.Truck: return truckDamage;
                case VehicleType.Police: return policeDamage;
                default: return sedanDamage;
            }
        }

        public void ApplyCollision(TrafficVehicleAI vehicle, float intensity, Vector3 point)
        {
            if (IsDead || vehicle == null) return;
            if (vehicleCooldowns.ContainsKey(vehicle)) return;
            if (invulnTimer > 0f) return;

            vehicleCooldowns[vehicle] = sameVehicleCooldown;
            float dmg = DamageFor(vehicle.type) * vehicle.damageMultiplier * intensity * damageScale;
            TakeDamage(dmg, point, false);
            invulnTimer = invulnerabilityTime;
            if (cameraController != null) cameraController.AddTrauma(Mathf.Clamp01(0.35f + intensity * 0.25f));
        }

        /// <summary>Generic damage. continuous = small per-frame damage (wall scrape) that ignores invulnerability.</summary>
        public void TakeDamage(float amount, Vector3 point, bool continuous)
        {
            if (IsDead || amount <= 0f) return;
            if (!continuous && invulnTimer > 0f) return;
            var gm = GameManager.Instance;
            if (gm != null && !gm.IsPlaying) return;

            Health = Mathf.Max(0f, Health - amount);
            Damaged?.Invoke(amount, point);
            if (Health <= 0f)
            {
                IsDead = true;
                Died?.Invoke();
            }
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;
            Health = Mathf.Min(maxHealth, Health + amount);
            Healed?.Invoke(amount);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (invulnTimer > 0f) invulnTimer -= dt;
            if (vehicleCooldowns.Count == 0) return;
            cooldownKeys.Clear();
            cooldownKeys.AddRange(vehicleCooldowns.Keys);
            foreach (var k in cooldownKeys)
            {
                float t = vehicleCooldowns[k] - dt;
                if (t <= 0f) vehicleCooldowns.Remove(k);
                else vehicleCooldowns[k] = t;
            }
        }
    }
}
