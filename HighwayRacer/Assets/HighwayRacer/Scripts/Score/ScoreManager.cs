using System;
using UnityEngine;

namespace HighwayRacer
{
    public enum ScoreCategory { Overtake, Drift, Spin, Speed, Jump, Landing }

    /// <summary>
    /// Per-run score. Every category is multiplied by its own multiplier
    /// (overtakes → Overtakes, drift/360 → Stunts, high speed → Speed).
    /// The high score is saved permanently.
    /// </summary>
    public class ScoreManager : MonoBehaviour
    {
        [Header("Base points (adjustable)")]
        public int overtakePoints = 100;
        public float driftPointsPerSecond = 50f;
        public int spinPoints = 500;
        public int jumpPoints = 150;
        public float jumpPointsPerAirSecond = 120f;
        public int cleanLandingPoints = 100;
        public float highSpeedPointsPerSecond = 25f;
        [Tooltip("Speed from which speed points are awarded.")]
        public float highSpeedThresholdKmh = 140f;

        [Header("References")]
        public MultiplierSystem multipliers;
        public PlayerCarController player;

        public double Score { get; private set; }
        public long ScoreRounded => (long)Math.Round(Score);
        public int OvertakenCars { get; private set; }
        public long HighScore => SaveSystem.Data.highScore;

        /// <summary>(category, points, multiplier)</summary>
        public event Action<ScoreCategory, long, int> PointsAwarded;
        public event Action<int> OvertakeCountChanged;

        public void ResetRun()
        {
            Score = 0;
            OvertakenCars = 0;
            OvertakeCountChanged?.Invoke(0);
        }

        public void RegisterOvertake(TrafficVehicleAI vehicle)
        {
            OvertakenCars++;
            OvertakeCountChanged?.Invoke(OvertakenCars);
            int mult = 1;
            if (multipliers != null)
            {
                multipliers.overtakes.AddProgress(1);
                mult = multipliers.overtakes.Value;
            }
            long pts = (long)overtakePoints * mult;
            Score += pts;
            PointsAwarded?.Invoke(ScoreCategory.Overtake, pts, mult);
        }

        /// <summary>Called every frame while drifting. Returns the points added.</summary>
        public float AddDriftPoints(float dt)
        {
            int mult = multipliers != null ? multipliers.stunts.Value : 1;
            float pts = driftPointsPerSecond * dt * mult;
            Score += pts;
            return pts;
        }

        public void AddSpin()
        {
            // the spin itself also raises the stunt multiplier (StuntSystem), the points use the current one
            int mult = multipliers != null ? multipliers.stunts.Value : 1;
            long pts = (long)spinPoints * mult;
            Score += pts;
            PointsAwarded?.Invoke(ScoreCategory.Spin, pts, mult);
        }

        public void AddJump(float airTime, bool clean)
        {
            int mult = multipliers != null ? multipliers.stunts.Value : 1;
            long pts = (long)Mathf.Round((jumpPoints + jumpPointsPerAirSecond * airTime) / 10f) * 10 * mult;
            Score += pts;
            PointsAwarded?.Invoke(ScoreCategory.Jump, pts, mult);
            if (clean)
            {
                long lp = (long)cleanLandingPoints * mult;
                Score += lp;
                PointsAwarded?.Invoke(ScoreCategory.Landing, lp, mult);
            }
            if (multipliers != null) multipliers.stunts.AddProgress(1);
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm != null && !gm.IsPlaying) return;
            if (player == null) return;
            float kmh = player.SpeedKmh;
            if (kmh >= highSpeedThresholdKmh)
            {
                int mult = multipliers != null ? multipliers.speed.Value : 1;
                Score += highSpeedPointsPerSecond * (kmh / highSpeedThresholdKmh) * mult * Time.deltaTime;
            }
        }

        /// <summary>Saves the high score. Returns true if this run is a new record.</summary>
        public bool FinalizeRun()
        {
            long s = ScoreRounded;
            if (s > SaveSystem.Data.highScore)
            {
                SaveSystem.Data.highScore = s;
                SaveSystem.Save();
                return true;
            }
            return false;
        }

        public static string Format(double value)
        {
            if (value >= 1_000_000) return (value / 1_000_000d).ToString(value >= 10_000_000 ? "0.0" : "0.00") + "M";
            if (value >= 10_000) return (value / 1000d).ToString(value >= 100_000 ? "0" : "0.0") + "k";
            return Math.Round(value).ToString("0");
        }
    }
}
