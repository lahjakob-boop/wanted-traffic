using System.Collections.Generic;
using UnityEngine;

namespace HighwayRacer
{
    public enum UpgradeType { Engine, Nitro, Armor, Handling }

    /// <summary>
    /// One playable car: identity, price, base stats and how much each upgrade level adds.
    /// Cars are listed in a <see cref="CarCatalog"/>; the garage menu buys/selects/upgrades them.
    /// </summary>
    [CreateAssetMenu(menuName = "Highway Racer/Car Definition", fileName = "CarDefinition")]
    public class CarDefinition : ScriptableObject
    {
        public const int MaxUpgradeLevel = 5;

        [Header("Identity")]
        public string carId = "stylized_sedan";
        public string displayName = "Stylized Sedan";
        [TextArea] public string description = "";
        [Range(1, 5)] public int tier = 1;
        public int price;
        public Color menuColor = Color.white;
        [Tooltip("Visual model prefab (has a CarVisual component, no gameplay components).")]
        public GameObject modelPrefab;

        [Header("Speed (km/h)")]
        public float minSpeedKmh = 70f;
        public float maxSpeedKmh = 190f;
        public float nitroMaxSpeedKmh = 265f;

        [Header("Acceleration (m/s²)")]
        public float acceleration = 9f;
        public float nitroAcceleration = 18f;
        public float brakeDeceleration = 20f;
        public float coastDeceleration = 3.5f;

        [Header("Handling")]
        public float maxLateralSpeed = 11f;
        public float lateralAcceleration = 38f;

        [Header("Durability / Nitro")]
        public float maxHealth = 100f;
        [Tooltip("Seconds of continuous boost from a full tank.")]
        public float nitroCapacitySeconds = 5f;

        [Header("Upgrades (per level)")]
        public int upgradeBaseCost = 300;
        public float engineTopSpeedPerLevel = 6f;
        public float engineAccelPerLevel = 0.6f;
        public float nitroSecondsPerLevel = 0.5f;
        public float armorHealthPerLevel = 12f;
        public float handlingLateralPerLevel = 0.6f;
        public float handlingAccelPerLevel = 3f;

        public CarStats GetStats(CarProgress progress)
        {
            var s = new CarStats
            {
                minSpeedKmh = minSpeedKmh,
                maxSpeedKmh = maxSpeedKmh,
                nitroMaxSpeedKmh = nitroMaxSpeedKmh,
                acceleration = acceleration,
                nitroAcceleration = nitroAcceleration,
                brakeDeceleration = brakeDeceleration,
                coastDeceleration = coastDeceleration,
                maxLateralSpeed = maxLateralSpeed,
                lateralAcceleration = lateralAcceleration,
                maxHealth = maxHealth,
                nitroCapacitySeconds = nitroCapacitySeconds
            };
            if (progress != null)
            {
                s.maxSpeedKmh += progress.engineLevel * engineTopSpeedPerLevel;
                s.nitroMaxSpeedKmh += progress.engineLevel * engineTopSpeedPerLevel;
                s.acceleration += progress.engineLevel * engineAccelPerLevel;
                s.nitroAcceleration += progress.engineLevel * engineAccelPerLevel;
                s.nitroCapacitySeconds += progress.nitroLevel * nitroSecondsPerLevel;
                s.maxHealth += progress.armorLevel * armorHealthPerLevel;
                s.maxLateralSpeed += progress.handlingLevel * handlingLateralPerLevel;
                s.lateralAcceleration += progress.handlingLevel * handlingAccelPerLevel;
            }
            return s;
        }

        public int UpgradeCost(int currentLevel)
        {
            if (currentLevel >= MaxUpgradeLevel) return 0;
            return Mathf.RoundToInt(upgradeBaseCost * Mathf.Pow(currentLevel + 1, 1.45f) / 50f) * 50;
        }

        public static int GetLevel(CarProgress p, UpgradeType t)
        {
            if (p == null) return 0;
            switch (t)
            {
                case UpgradeType.Engine: return p.engineLevel;
                case UpgradeType.Nitro: return p.nitroLevel;
                case UpgradeType.Armor: return p.armorLevel;
                default: return p.handlingLevel;
            }
        }

        public static void SetLevel(CarProgress p, UpgradeType t, int level)
        {
            level = Mathf.Clamp(level, 0, MaxUpgradeLevel);
            switch (t)
            {
                case UpgradeType.Engine: p.engineLevel = level; break;
                case UpgradeType.Nitro: p.nitroLevel = level; break;
                case UpgradeType.Armor: p.armorLevel = level; break;
                default: p.handlingLevel = level; break;
            }
        }
    }

    public struct CarStats
    {
        public float minSpeedKmh, maxSpeedKmh, nitroMaxSpeedKmh;
        public float acceleration, nitroAcceleration, brakeDeceleration, coastDeceleration;
        public float maxLateralSpeed, lateralAcceleration;
        public float maxHealth, nitroCapacitySeconds;

        /// <summary>Nitro shown on the HUD as units (20 units per second of boost).</summary>
        public float NitroUnits => nitroCapacitySeconds * 20f;
    }
}
