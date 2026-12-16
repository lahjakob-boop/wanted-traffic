using System;
using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// Left Shift = nitro. Starts every run full, drains while held, refilled by nitro pickups.
    /// Drives the blue exhaust flames; camera FOV / speed lines and audio read IsBoosting.
    /// </summary>
    public class NitroSystem : MonoBehaviour
    {
        [Tooltip("Seconds of boost from a full tank (overwritten by the CarDefinition).")]
        public float capacitySeconds = 5f;
        [Tooltip("Tank must have at least this much (0..1) to start a new boost.")]
        public float minAmountToStart = 0.04f;
        public float flameRate = 220f;

        [Header("References")]
        public PlayerCarController player;

        /// <summary>0..1</summary>
        public float Amount { get; private set; } = 1f;
        public bool IsBoosting { get; private set; }

        public event Action BoostStarted;
        public event Action BoostEnded;
        public event Action<float> Refilled;

        private ParticleSystem[] flames;

        private void Start()
        {
            if (player != null && player.exhaustPoints != null)
            {
                flames = new ParticleSystem[player.exhaustPoints.Length];
                for (int i = 0; i < flames.Length; i++)
                    if (player.exhaustPoints[i] != null)
                        flames[i] = VfxFactory.CreateNitroFlame(player.exhaustPoints[i], Vector3.zero);
            }
        }

        public void ResetFull(float capacity)
        {
            capacitySeconds = Mathf.Max(0.5f, capacity);
            Amount = 1f;
            SetBoost(false);
        }

        public void Refill(float amount01)
        {
            Amount = Mathf.Clamp01(Amount + amount01);
            Refilled?.Invoke(amount01);
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            bool canPlay = (gm == null || gm.IsPlaying) && player != null && player.ControlEnabled;
            bool want = canPlay && InputReader.Nitro;
            bool canBoost = IsBoosting ? Amount > 0f : Amount >= minAmountToStart;

            if (want && canBoost)
            {
                Amount = Mathf.Max(0f, Amount - Time.deltaTime / capacitySeconds);
                SetBoost(Amount > 0f);
            }
            else
            {
                SetBoost(false);
            }
        }

        private void SetBoost(bool on)
        {
            if (on == IsBoosting) return;
            IsBoosting = on;
            if (flames != null)
                foreach (var f in flames) VfxFactory.SetRate(f, on ? flameRate : 0f);
            if (on) BoostStarted?.Invoke(); else BoostEnded?.Invoke();
        }
    }
}
