using System;
using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// Wanted level. Nothing happens until the player touches a police car. From then on the chase lasts
    /// until the end of the run and the wanted level keeps rising over time.
    /// </summary>
    public class WantedLevelManager : MonoBehaviour
    {
        public int maxLevel = 5;
        [Tooltip("Seconds of chase needed to go from level 1 to level 2.")]
        public float firstLevelTime = 45f;
        [Tooltip("Each next level takes this much longer.")]
        public float levelTimeGrowth = 1.3f;
        [Tooltip("Hitting a police car again during a chase adds this many seconds of progress.")]
        public float contactBonusSeconds = 2.5f;
        [Tooltip("The level only rises while a chasing police car is within this distance.")]
        public float pressureDistance = 160f;
        [Tooltip("Set by PoliceManager every frame: is any chaser close to the player?")]
        public bool PoliceNearby { get; set; } = true;

        public bool ChaseActive { get; private set; }
        public int Level { get; private set; }
        public float ChaseTime { get; private set; }
        /// <summary>Progress towards the next level (0..1).</summary>
        public float LevelProgress => Level >= maxLevel ? 1f : Mathf.Clamp01(timer / Mathf.Max(0.01f, CurrentInterval));

        public event Action ChaseStarted;
        public event Action<int> LevelChanged;

        private float timer;
        private float CurrentInterval => firstLevelTime * Mathf.Pow(levelTimeGrowth, Mathf.Max(0, Level - 1));

        public void ResetSystem()
        {
            ChaseActive = false;
            Level = 0;
            ChaseTime = 0f;
            timer = 0f;
            LevelChanged?.Invoke(0);
        }

        public void ReportPoliceContact(PoliceVehicleAI police)
        {
            var gm = GameManager.Instance;
            if (gm != null && !gm.IsPlaying) return;
            if (!ChaseActive)
            {
                ChaseActive = true;
                Level = 1;
                timer = 0f;
                ChaseStarted?.Invoke();
                LevelChanged?.Invoke(Level);
            }
            else
            {
                timer += contactBonusSeconds;
            }
        }

        private void Update()
        {
            if (!ChaseActive) return;
            var gm = GameManager.Instance;
            if (gm != null && !gm.IsPlaying) return;
            float dt = Time.deltaTime;
            ChaseTime += dt;
            if (Level >= maxLevel) return;
            if (!PoliceNearby) return; // got away for now: heat does not build up
            timer += dt;
            if (timer >= CurrentInterval)
            {
                timer = 0f;
                Level++;
                LevelChanged?.Invoke(Level);
            }
        }
    }
}
