using UnityEngine;

namespace HighwayRacer
{
    public enum PickupType { Money, Health, Nitro }

    /// <summary>A collectible on the road: hovers, spins, glows and is collected on contact.</summary>
    [RequireComponent(typeof(Collider))]
    public class Pickup : MonoBehaviour
    {
        public PickupType type = PickupType.Money;
        [Tooltip("Money: amount of cash. Health: health points. Nitro: tank fraction (0..1).")]
        public float value = 50f;
        public Color color = Color.yellow;

        [Header("Animation")]
        public Transform visual;
        public float hoverHeight = 1.1f;
        public float bobAmplitude = 0.2f;
        public float bobSpeed = 2.4f;
        public float spinSpeed = 120f;
        public Transform glow;
        public float glowPulse = 0.15f;

        public bool Collected { get; private set; }

        private float phase;
        private Vector3 glowScale;

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            if (glow) glowScale = glow.localScale;
        }

        private void OnEnable()
        {
            Collected = false;
            phase = Random.value * 10f;
        }

        private void Update()
        {
            phase += Time.deltaTime;
            if (visual)
            {
                visual.localPosition = new Vector3(0f, hoverHeight + Mathf.Sin(phase * bobSpeed) * bobAmplitude, 0f);
                visual.localRotation = Quaternion.Euler(0f, phase * spinSpeed, 0f);
            }
            if (glow) glow.localScale = glowScale * (1f + Mathf.Sin(phase * 5f) * glowPulse);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (Collected) return;
            if (other.GetComponentInParent<PlayerCarController>() == null) return;
            var gm = GameManager.Instance;
            if (gm != null && !gm.IsPlaying) return;
            Collected = true;
            if (PickupManager.Instance != null) PickupManager.Instance.Collect(this);
            else gameObject.SetActive(false);
        }
    }
}
