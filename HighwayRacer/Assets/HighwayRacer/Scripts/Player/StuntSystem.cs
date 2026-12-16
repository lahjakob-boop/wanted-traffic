using System;
using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// Player-controlled 360° spins. While drifting, hold Space + the steering key into the drift and the
    /// rear keeps coming round: the rotation builds up smoothly and keeps going as long as you hold.
    /// Let go (or counter-steer) before 180° and the car swings smoothly back into a normal drift, so deep
    /// drifts are fully under your control. Once the car passes 180° the spin is committed and finishes
    /// the full 360° on its own with an even, gentle ease-out. The car keeps travelling forward the whole time.
    /// </summary>
    public class StuntSystem : MonoBehaviour
    {
        [Header("Controlled part (before the commit angle)")]
        [Tooltip("Seconds of holding into the drift before the rear starts coming round.")]
        public float intentTime = 0.15f;
        [Tooltip("Rotation speed (deg/s) the car builds up to while you hold.")]
        public float spinRate = 350f;
        [Tooltip("How softly the rotation speed builds up (seconds). Higher = gentler start.")]
        public float rateSmoothTime = 0.22f;
        [Tooltip("Over-rotation (degrees, on top of the drift angle) after which the spin finishes by itself.")]
        public float commitAngle = 180f;
        [Tooltip("How firmly the car swings back into the drift when released before the commit angle.")]
        public float returnStiffness = 7f;
        [Tooltip("Return is this much firmer while counter-steering.")]
        public float counterSteerBoost = 1.6f;

        [Header("Finish (after the commit angle)")]
        [Tooltip("Finish time = this x remaining angle / current rate. Higher = longer, softer ease-out.")]
        public float finishStretch = 1.3f;
        public float minFinishRate = 220f;
        public float speedLossPerSecond = 2f;
        [Tooltip("Minimum seconds between two completed spins.")]
        public float cooldown = 0.25f;

        [Header("References")]
        public PlayerCarController player;
        public DriftSystem drift;
        public ScoreManager score;
        public MultiplierSystem multipliers;
        public HealthSystem health;

        /// <summary>True while the car is over-rotating (including the swing back into the drift).</summary>
        public bool IsSpinning => finishing || extra > 0.5f;
        /// <summary>Extra yaw on top of the drift angle, in degrees (signed).</summary>
        public float ExtraYaw => SpinDirection * extra;
        public int SpinDirection { get; private set; } = 1;
        /// <summary>0..1 progress of the current spin (for the HUD).</summary>
        public float SpinProgress => Mathf.Clamp01(extra / 360f);
        /// <summary>True once the spin passed the commit angle and finishes by itself.</summary>
        public bool Committed => finishing;
        public float ChargeProgress => finishing ? 0f : Mathf.Clamp01(hold / Mathf.Max(0.01f, intentTime));
        public int SpinsThisRun { get; private set; }

        public event Action<int> SpinStarted;            // direction (fired when the spin commits)
        public event Action<bool, int> SpinFinished;      // success, total spins this run

        private float hold;        // seconds held into the drift
        private float extra;       // over-rotation in degrees (0..360)
        private float rate;        // deg/s along SpinDirection
        private float rateVel;
        private bool finishing;
        private float finishT, finishDur, finishFrom, finishRate;
        private bool failed;
        private float cooldownTimer;

        private void OnEnable()
        {
            if (health != null) health.Damaged += OnDamaged;
        }

        private void OnDisable()
        {
            if (health != null) health.Damaged -= OnDamaged;
        }

        private void OnDamaged(float amount, Vector3 point)
        {
            if (IsSpinning && amount >= 1f) failed = true; // crashing ruins the trick
        }

        public void ResetState()
        {
            hold = 0f;
            extra = 0f;
            rate = 0f;
            rateVel = 0f;
            finishing = false;
            failed = false;
            SpinsThisRun = 0;
            cooldownTimer = 0f;
        }

        private void Update()
        {
            if (player == null || drift == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            cooldownTimer -= dt;

            if (finishing)
            {
                // cubic Hermite from (commit angle, current rate) to (360, 0): continuous speed, soft stop
                finishT += dt / finishDur;
                float u = Mathf.Clamp01(finishT);
                float u2 = u * u, u3 = u2 * u;
                float h00 = 2f * u3 - 3f * u2 + 1f, h10 = u3 - 2f * u2 + u, h01 = -2f * u3 + 3f * u2;
                extra = h00 * finishFrom + h10 * finishRate * finishDur + h01 * 360f;
                if (finishT >= 1f) Complete();
                return;
            }

            float steer = player.SteerInput;
            bool canSpin = player.ControlEnabled && drift.IsDrifting && InputReader.Drift && !player.IsAirborne &&
                           (cooldownTimer <= 0f || extra > 0.5f);
            int dir = extra > 0.5f ? SpinDirection : (drift.Direction == 0 ? 1 : drift.Direction);
            bool holdingInto = canSpin && Mathf.Abs(steer) > 0.5f && (int)Mathf.Sign(steer) == dir;
            bool counterSteer = Mathf.Abs(steer) > 0.5f && (int)Mathf.Sign(steer) == -dir;

            if (holdingInto)
            {
                if (hold <= 0f && extra <= 0.5f) failed = false; // a fresh attempt
                SpinDirection = dir;
                hold += dt;
                // the rotation speed builds up smoothly (and smoothly reverses a swing-back in progress)
                rate = Mathf.SmoothDamp(rate, hold >= intentTime ? spinRate : 0f, ref rateVel, rateSmoothTime, Mathf.Infinity, dt);
                extra = Mathf.Max(0f, extra + rate * dt);
                if (extra >= commitAngle) BeginFinish();
                return;
            }

            // released before the commit angle: critically damped swing back into the drift
            hold = 0f;
            rateVel = 0f;
            if (extra > 0.5f || Mathf.Abs(rate) > 1f)
            {
                float k = returnStiffness * (counterSteer ? counterSteerBoost : 1f);
                rate += (-k * k * extra - 2f * k * rate) * dt;
                extra += rate * dt;
                if (extra <= 0f) { extra = 0f; rate = 0f; }
                if (extra < 0.5f && Mathf.Abs(rate) < 15f) { extra = 0f; rate = 0f; }
            }
            else { extra = 0f; rate = 0f; }
        }

        private void BeginFinish()
        {
            finishing = true;
            hold = 0f;
            finishFrom = extra;
            finishRate = Mathf.Max(rate, minFinishRate);
            float remaining = Mathf.Max(1f, 360f - extra);
            // keep the start slope within the monotonic range of the Hermite curve
            finishDur = Mathf.Clamp(finishStretch * remaining / finishRate, 0.35f, 1.2f);
            finishDur = Mathf.Min(finishDur, 2.9f * remaining / finishRate);
            finishT = 0f;
            SpinStarted?.Invoke(SpinDirection);
        }

        private void Complete()
        {
            finishing = false;
            extra = 0f;
            rate = 0f;
            rateVel = 0f;
            hold = 0f;
            cooldownTimer = cooldown;
            bool success = !failed && GameManager.Instance != null && GameManager.Instance.IsPlaying;
            if (success)
            {
                SpinsThisRun++;
                if (score != null) score.AddSpin();
                if (multipliers != null) multipliers.stunts.AddLevel();
            }
            failed = false;
            SpinFinished?.Invoke(success, SpinsThisRun);
        }
    }
}
