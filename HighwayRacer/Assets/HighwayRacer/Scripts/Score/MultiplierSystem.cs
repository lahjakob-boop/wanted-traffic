using System;
using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// One independent score multiplier (1x, 2x, 3x ... no upper limit) with its own timer.
    /// Doing the activity fills progress and refreshes the timer; when the timer runs out the
    /// multiplier steps down one level at a time (5x → 4x → 3x ...) until it is back at 1x.
    /// </summary>
    [Serializable]
    public class ScoreMultiplier
    {
        public string displayName = "Multiplier";
        [Tooltip("Seconds the multiplier is kept after the last activity.")]
        public float window = 4f;
        [Tooltip("Seconds per step down once the window has expired.")]
        public float decayStepTime = 1.2f;
        [Tooltip("Progress points needed for the next level (at 1x).")]
        public int progressPerLevel = 2;
        [Tooltip("Extra progress needed per level already reached (higher levels are harder).")]
        public float progressGrowth = 0.5f;

        public int Value { get; private set; } = 1;
        public float Timer { get; private set; }
        public int Progress { get; private set; }
        public int ProgressNeeded => progressPerLevel + Mathf.FloorToInt((Value - 1) * progressGrowth);

        /// <summary>Remaining time before the next step down (0..1) for the UI gauge.</summary>
        public float Time01
        {
            get
            {
                if (Timer > 0f) return Mathf.Clamp01(Timer / Mathf.Max(0.01f, window));
                if (Value > 1) return Mathf.Clamp01(1f - decayTimer / Mathf.Max(0.01f, decayStepTime)) * 0.25f;
                return 0f;
            }
        }
        public float Progress01 => Mathf.Clamp01((float)Progress / Mathf.Max(1, ProgressNeeded));

        public event Action<int, int> Changed; // old, new

        private float decayTimer;

        public void Reset()
        {
            int old = Value;
            Value = 1;
            Timer = 0f;
            Progress = 0;
            decayTimer = 0f;
            if (old != 1) Changed?.Invoke(old, 1);
        }

        /// <summary>Keeps the multiplier alive without adding progress.</summary>
        public void Refresh()
        {
            Timer = window;
            decayTimer = 0f;
        }

        public void AddProgress(int amount)
        {
            Refresh();
            Progress += amount;
            while (Progress >= ProgressNeeded)
            {
                Progress -= ProgressNeeded;
                SetValue(Value + 1);
            }
        }

        /// <summary>Instantly gains one full level (e.g. a completed 360).</summary>
        public void AddLevel()
        {
            Refresh();
            SetValue(Value + 1);
        }

        public void Tick(float dt)
        {
            if (Timer > 0f)
            {
                Timer -= dt;
                return;
            }
            Progress = 0;
            if (Value <= 1) return;
            decayTimer += dt;
            if (decayTimer >= decayStepTime)
            {
                decayTimer = 0f;
                SetValue(Value - 1);
            }
        }

        private void SetValue(int v)
        {
            v = Mathf.Max(1, v);
            if (v == Value) return;
            int old = Value;
            Value = v;
            Changed?.Invoke(old, v);
        }
    }

    /// <summary>Holds the three independent multipliers and drives the speed multiplier.</summary>
    public class MultiplierSystem : MonoBehaviour
    {
        public ScoreMultiplier overtakes = new ScoreMultiplier { displayName = "Overtakes", window = 4f, progressPerLevel = 2, progressGrowth = 0.5f };
        public ScoreMultiplier stunts = new ScoreMultiplier { displayName = "Stunts", window = 4f, progressPerLevel = 2, progressGrowth = 0.5f };
        public ScoreMultiplier speed = new ScoreMultiplier { displayName = "Speed", window = 2.5f, progressPerLevel = 1, progressGrowth = 0.34f, decayStepTime = 1f };

        [Header("Speed multiplier")]
        [Tooltip("Speed above which the speed multiplier builds up.")]
        public float highSpeedKmh = 150f;
        [Tooltip("Seconds of high speed per progress point.")]
        public float secondsPerSpeedProgress = 2.5f;

        public PlayerCarController player;

        /// <summary>(multiplier, old, new)</summary>
        public event Action<ScoreMultiplier, int, int> AnyChanged;

        private float speedTimer;

        private void Awake()
        {
            overtakes.Changed += (o, n) => AnyChanged?.Invoke(overtakes, o, n);
            stunts.Changed += (o, n) => AnyChanged?.Invoke(stunts, o, n);
            speed.Changed += (o, n) => AnyChanged?.Invoke(speed, o, n);
        }

        public void ResetAll()
        {
            overtakes.Reset();
            stunts.Reset();
            speed.Reset();
            speedTimer = 0f;
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm != null && !gm.IsPlaying) return;
            float dt = Time.deltaTime;

            if (player != null && player.SpeedKmh >= highSpeedKmh)
            {
                speed.Refresh();
                speedTimer += dt * Mathf.Lerp(1f, 1.8f, Mathf.InverseLerp(highSpeedKmh, highSpeedKmh + 80f, player.SpeedKmh));
                if (speedTimer >= secondsPerSpeedProgress)
                {
                    speedTimer -= secondsPerSpeedProgress;
                    speed.AddProgress(1);
                }
            }
            else
            {
                speedTimer = Mathf.Max(0f, speedTimer - dt);
            }

            overtakes.Tick(dt);
            stunts.Tick(dt);
            speed.Tick(dt);
        }
    }
}
