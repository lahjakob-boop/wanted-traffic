using System;
using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// Space = drift. While drifting the car body swings into the turn, the rear tyres smoke and
    /// leave skid marks, a screech plays and drift points are awarded every second.
    /// </summary>
    public class DriftSystem : MonoBehaviour
    {
        [Header("Rules")]
        public float minSpeedKmh = 55f;
        [Tooltip("Body angle while drifting without extra steering input.")]
        public float baseDriftAngle = 24f;
        [Tooltip("Body angle while drifting and holding the steering key in the drift direction.")]
        public float maxDriftAngle = 42f;
        public float yawResponsiveness = 8f;
        [Tooltip("Damping of the drift swing (1 = no overshoot, lower = the tail kicks out a bit further first).")]
        [Range(0.4f, 1f)] public float yawDamping = 0.68f;
        [Tooltip("Sideways speed multiplier while drifting (slidey).")]
        public float lateralFactor = 1.15f;
        [Tooltip("Sideways acceleration multiplier while drifting (lower = more slide).")]
        public float lateralGrip = 0.45f;
        public float speedLossPerSecond = 1.5f;

        [Header("Scoring")]
        [Tooltip("Continuous drift seconds needed for one Stunts multiplier progress step.")]
        public float secondsPerStuntProgress = 1.5f;
        [Tooltip("Drift shorter than this does not count as a stunt (prevents tap spam).")]
        public float minDriftForStunt = 0.6f;

        [Header("Effects")]
        public float smokeRate = 38f;
        public SkidMarks skidMarks;

        [Header("References")]
        public PlayerCarController player;
        public StuntSystem stunt;
        public ScoreManager score;
        public MultiplierSystem multipliers;

        public bool IsDrifting { get; private set; }
        public int Direction { get; private set; } = 1;
        public float CurrentDriftTime { get; private set; }
        public float CurrentDriftPoints { get; private set; }
        public float TargetYaw { get; private set; }

        public event Action DriftStarted;
        public event Action<float, float> DriftEnded; // duration, points

        private ParticleSystem[] smoke;
        private float stuntTimer;
        private int lastDirection = 1;

        private void Start()
        {
            if (player != null && player.rearWheelContacts != null)
            {
                smoke = new ParticleSystem[player.rearWheelContacts.Length];
                for (int i = 0; i < smoke.Length; i++)
                    if (player.rearWheelContacts[i] != null)
                        smoke[i] = VfxFactory.CreateTyreSmoke(player.rearWheelContacts[i], Vector3.up * 0.15f);
            }
        }

        public void ResetState()
        {
            if (IsDrifting) EndDrift(false);
            IsDrifting = false;
            CurrentDriftTime = 0f;
            stuntTimer = 0f;
            SetSmoke(0f);
            if (skidMarks) skidMarks.EndAll();
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            bool canPlay = gm == null || gm.IsPlaying;
            if (player == null) return;

            bool spinning = stunt != null && stunt.IsSpinning;
            bool wantDrift = canPlay && player.ControlEnabled && InputReader.Drift && player.SpeedKmh >= minSpeedKmh;
            float steer = player.SteerInput;

            if (!IsDrifting)
            {
                if ((wantDrift && !player.IsAirborne) || spinning) StartDrift(steer);
            }
            else
            {
                if (!wantDrift && !spinning) EndDrift(true);
                else if (Mathf.Abs(steer) > 0.5f && Mathf.Sign(steer) != Direction && !spinning)
                {
                    // flick to the other side (counter drift)
                    Direction = (int)Mathf.Sign(steer);
                }
            }

            if (IsDrifting)
            {
                float dt = Time.deltaTime;
                CurrentDriftTime += dt;
                bool holdingInto = Mathf.Abs(steer) > 0.3f && Mathf.Sign(steer) == Direction;
                float angle = holdingInto ? maxDriftAngle : baseDriftAngle;
                TargetYaw = Direction * angle;

                float pts = score != null ? score.AddDriftPoints(dt) : 0f;
                CurrentDriftPoints += pts;

                if (CurrentDriftTime >= minDriftForStunt)
                {
                    stuntTimer += dt;
                    if (multipliers != null) multipliers.stunts.Refresh();
                    if (stuntTimer >= secondsPerStuntProgress)
                    {
                        stuntTimer -= secondsPerStuntProgress;
                        if (multipliers != null) multipliers.stunts.AddProgress(1);
                    }
                }

                bool grounded = !player.IsAirborne;
                SetSmoke(grounded ? smokeRate * Mathf.Lerp(0.6f, 1.2f, player.Speed01) : 0f);
                if (!grounded && skidMarks != null) skidMarks.EndAll();
                if (grounded && skidMarks != null && player.rearWheelContacts != null)
                {
                    for (int i = 0; i < player.rearWheelContacts.Length; i++)
                    {
                        var t = player.rearWheelContacts[i];
                        if (t != null) skidMarks.AddPoint(i, t.position, 1f);
                    }
                }
            }
        }

        private void StartDrift(float steer)
        {
            IsDrifting = true;
            if (Mathf.Abs(steer) > 0.1f) Direction = (int)Mathf.Sign(steer);
            else if (Mathf.Abs(player.LateralVelocity) > 0.5f) Direction = (int)Mathf.Sign(player.LateralVelocity);
            else Direction = lastDirection;
            CurrentDriftTime = 0f;
            CurrentDriftPoints = 0f;
            stuntTimer = 0f;
            DriftStarted?.Invoke();
        }

        private void EndDrift(bool notify)
        {
            IsDrifting = false;
            lastDirection = Direction;
            SetSmoke(0f);
            if (skidMarks) skidMarks.EndAll();
            if (notify) DriftEnded?.Invoke(CurrentDriftTime, CurrentDriftPoints);
        }

        private void SetSmoke(float rate)
        {
            if (smoke == null) return;
            foreach (var s in smoke) VfxFactory.SetRate(s, rate);
        }
    }
}
