using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// Third-person chase camera, slightly above and behind the car. It always looks down the highway
    /// (+Z) and only follows the car's position, so 360° spins never rotate the camera.
    /// Speed-based FOV, tilt in turns, trauma-based shake and nitro effects.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraController : MonoBehaviour
    {
        public PlayerCarController target;
        public NitroSystem nitro;

        [Header("Placement")]
        public float height = 2.9f;
        public float distance = 6.6f;
        [Tooltip("Extra distance at top speed (sense of speed).")]
        public float distanceAtSpeed = 1.1f;
        public float lookAhead = 9f;
        public float lookHeight = 0.9f;
        [Tooltip("How much of the car's sideways position the camera follows (1 = fully).")]
        [Range(0f, 1f)] public float followX = 0.85f;
        public float xSharpness = 5f;
        public float distanceSharpness = 3f;

        [Header("Tilt")]
        public float tiltPerLateralSpeed = 0.45f;
        public float maxTilt = 5f;
        public float tiltSharpness = 4f;

        [Header("Field of view")]
        public float baseFov = 60f;
        public float maxSpeedFov = 70f;
        public float nitroFovBoost = 10f;
        public float fovSharpness = 3f;

        [Header("Drift")]
        public float driftFovBoost = 4f;
        public float driftExtraDistance = 0.45f;
        public float driftTilt = 1.6f;
        public float driftBlendSharpness = 4f;

        [Header("Shake")]
        public float maxShakeOffset = 0.35f;
        public float maxShakeAngle = 3f;
        public float traumaDecay = 1.4f;
        public float shakeFrequency = 22f;
        public float nitroShake = 0.12f;

        [Header("Garage menu orbit")]
        public float menuDistance = 6.2f;
        public float menuHeight = 1.6f;
        public float menuOrbitSpeed = 9f;
        public float menuFov = 42f;
        [Tooltip("Screen offset of the car in the menu (car sits slightly left of centre).")]
        public float menuSideShift = 1.1f;

        [Header("Speed lines")]
        public float speedLinesFromKmh = 210f;
        public float speedLinesRate = 70f;

        private Camera cam;
        private float trauma;
        private float x;
        private float dist;
        private float tilt;
        private ParticleSystem speedLines;
        private float seed;
        private bool menuMode;
        private float orbitAngle = 35f;
        private float smoothY;
        private float menuBlend;
        private float driftBlend;
        private float driftSide;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            seed = Random.value * 100f;
            dist = distance;
        }

        private void Start()
        {
            speedLines = VfxFactory.CreateSpeedLines(transform);
            Snap();
        }

        public void AddTrauma(float amount)
        {
            trauma = Mathf.Clamp01(trauma + amount);
        }

        public void SetMenuMode(bool on)
        {
            menuMode = on;
            if (on) { orbitAngle = 35f; menuBlend = 1f; }
        }

        public void Snap()
        {
            if (target == null) return;
            Vector3 p = target.transform.position;
            smoothY = p.y;
            x = p.x * followX;
            dist = distance;
            tilt = 0f;
            trauma = 0f;
            Place(p, 0f);
            if (cam) cam.fieldOfView = baseFov;
        }

        private void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.deltaTime;
            Vector3 p = target.transform.position;
            if (menuMode || menuBlend > 0.001f)
            {
                menuBlend = Mathf.MoveTowards(menuBlend, menuMode ? 1f : 0f, Time.unscaledDeltaTime * 1.6f);
                if (menuMode)
                {
                    PlaceMenu(p, Time.unscaledDeltaTime);
                    return;
                }
            }
            smoothY = Mathf.Lerp(smoothY, p.y, 1f - Mathf.Exp(-(target.IsAirborne ? 5f : 12f) * dt));
            p.y = smoothY;

            x = Mathf.Lerp(x, p.x * followX, 1f - Mathf.Exp(-xSharpness * dt));
            float speed01 = Mathf.Clamp01(target.Speed01);
            dist = Mathf.Lerp(dist, distance + distanceAtSpeed * speed01 + driftExtraDistance * driftBlend, 1f - Mathf.Exp(-distanceSharpness * dt));
            var drift = target.drift;
            bool drifting = drift != null && drift.IsDrifting;
            driftBlend = Mathf.Lerp(driftBlend, drifting ? 1f : 0f, 1f - Mathf.Exp(-driftBlendSharpness * dt));
            if (drifting) driftSide = Mathf.Lerp(driftSide, drift.Direction, 1f - Mathf.Exp(-3f * dt));
            float targetTilt = Mathf.Clamp(-target.LateralVelocity * tiltPerLateralSpeed, -maxTilt, maxTilt) - driftSide * driftTilt * driftBlend;
            tilt = Mathf.Lerp(tilt, targetTilt, 1f - Mathf.Exp(-tiltSharpness * dt));

            bool boosting = nitro != null && nitro.IsBoosting;
            float fov = Mathf.Lerp(baseFov, maxSpeedFov, speed01) + (boosting ? nitroFovBoost : 0f) + driftFovBoost * driftBlend;
            if (cam) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, 1f - Mathf.Exp(-fovSharpness * dt));

            if (boosting) trauma = Mathf.Max(trauma, nitroShake);
            Place(p, dt);
            trauma = Mathf.Max(0f, trauma - traumaDecay * dt);

            if (speedLines != null)
            {
                float rate = 0f;
                if (boosting) rate = speedLinesRate;
                else if (target.SpeedKmh > speedLinesFromKmh) rate = speedLinesRate * 0.4f;
                VfxFactory.SetRate(speedLines, rate);
            }
        }

        private void PlaceMenu(Vector3 carPos, float dt)
        {
            orbitAngle += menuOrbitSpeed * dt;
            float a = orbitAngle * Mathf.Deg2Rad;
            Vector3 focus = carPos + new Vector3(0f, 0.55f, 0f);
            Vector3 pos = focus + new Vector3(Mathf.Sin(a) * menuDistance, menuHeight, -Mathf.Cos(a) * menuDistance);
            Quaternion rot = Quaternion.LookRotation(focus - pos, Vector3.up);
            // shift the view so the car sits left of the garage panel
            pos += rot * Vector3.right * menuSideShift;
            transform.SetPositionAndRotation(pos, rot);
            if (cam) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, menuFov, 1f - Mathf.Exp(-6f * dt));
            if (speedLines != null) VfxFactory.SetRate(speedLines, 0f);
        }

        private void Place(Vector3 carPos, float dt)
        {
            Vector3 pos = new Vector3(x, carPos.y + height, carPos.z - dist);
            Vector3 look = new Vector3(x + (carPos.x - x) * 0.5f, carPos.y + lookHeight, carPos.z + lookAhead);
            Quaternion rot = Quaternion.LookRotation(look - pos, Vector3.up) * Quaternion.Euler(0f, 0f, tilt);

            float shake = trauma * trauma;
            if (shake > 0.0001f)
            {
                float t = Time.unscaledTime * shakeFrequency;
                Vector3 offset = new Vector3(
                    Mathf.PerlinNoise(seed, t) * 2f - 1f,
                    Mathf.PerlinNoise(seed + 10f, t) * 2f - 1f,
                    0f) * maxShakeOffset * shake;
                Vector3 angles = new Vector3(
                    Mathf.PerlinNoise(seed + 20f, t) * 2f - 1f,
                    Mathf.PerlinNoise(seed + 30f, t) * 2f - 1f,
                    Mathf.PerlinNoise(seed + 40f, t) * 2f - 1f) * maxShakeAngle * shake;
                pos += rot * offset;
                rot *= Quaternion.Euler(angles);
            }
            transform.SetPositionAndRotation(pos, rot);
        }
    }
}
