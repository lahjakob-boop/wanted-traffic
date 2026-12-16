using UnityEngine;

namespace HighwayRacer
{
    public enum VehicleType { Sedan, Sports, SUV, Van, Truck, Police }

    /// <summary>
    /// A traffic vehicle. Kinematic rigidbody driven along +Z, keeps distance to whatever is ahead in
    /// its lane, changes lanes now and then, reacts to being hit by the player.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class TrafficVehicleAI : MonoBehaviour
    {
        [Header("Type")]
        public VehicleType type = VehicleType.Sedan;
        public float length = 4.5f;
        public float width = 1.9f;
        [Tooltip("Scales collision damage dealt to the player.")]
        public float damageMultiplier = 1f;

        [Header("Driving")]
        public Vector2 speedRangeKmh = new Vector2(60f, 105f);
        public float accel = 3.5f;
        public float brake = 9f;
        public float safeGap = 7f;
        [Tooltip("Lane changes per second (chance).")]
        public float laneChangeChance = 0.12f;
        public float laneChangeDuration = 1.7f;

        [Header("Visual")]
        public Transform[] wheels;
        public float wheelRadius = 0.34f;
        public Renderer paintRenderer;
        public int paintMaterialIndex;
        public Color[] paintColors =
        {
            new Color(0.75f, 0.75f, 0.78f), new Color(0.12f, 0.12f, 0.14f), new Color(0.55f, 0.08f, 0.08f),
            new Color(0.1f, 0.22f, 0.5f), new Color(0.9f, 0.9f, 0.88f), new Color(0.25f, 0.35f, 0.25f),
            new Color(0.85f, 0.55f, 0.1f), new Color(0.35f, 0.38f, 0.42f)
        };
        public GameObject brakeGlow;
        public GameObject[] indicatorLeft;
        public GameObject[] indicatorRight;

        // ---- runtime ----
        public bool IsActive { get; protected set; }
        public int Lane { get; protected set; }
        public float Speed { get; protected set; }
        public float DesiredSpeed { get; protected set; }
        public bool Overtaken { get; set; }
        public bool CountsForOvertake { get; set; } = true;
        public bool IsChangingLane => changingLane;
        public float X => rb != null ? rb.position.x : transform.position.x;
        public float Z => rb != null ? rb.position.z : transform.position.z;
        public Vector3 Velocity => new Vector3(lateralSpeed, 0f, Speed);
        public int TargetLane => changingLane ? targetLane : Lane;
        public bool IsAirborne => vertical.airborne;

        protected TrafficManager manager;
        protected Rigidbody rb;
        protected float posX;
        protected float lateralSpeed;
        protected float yaw;
        protected bool changingLane;
        protected int targetLane;
        protected float laneFromX, laneToX, laneT;
        protected float hitTimer, hitSpin, hitYawVel, hitLateral;
        protected float wheelAngle;
        protected float blinkTimer;
        private MaterialPropertyBlock mpb;
        private Quaternion[] wheelBase;
        private float laneChangeCooldown;
        protected VerticalMotion vertical;

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            mpb = new MaterialPropertyBlock();
            if (wheels != null)
            {
                wheelBase = new Quaternion[wheels.Length];
                for (int i = 0; i < wheels.Length; i++) wheelBase[i] = wheels[i] ? wheels[i].localRotation : Quaternion.identity;
            }
        }

        public virtual void Init(TrafficManager m, int lane, float z, float speedMs)
        {
            manager = m;
            Lane = lane;
            targetLane = lane;
            posX = m.LaneX(lane);
            DesiredSpeed = speedMs;
            Speed = speedMs;
            changingLane = false;
            hitTimer = 0f;
            hitSpin = 0f;
            hitYawVel = 0f;
            hitLateral = 0f;
            yaw = 0f;
            lateralSpeed = 0f;
            Overtaken = false;
            CountsForOvertake = true;
            laneChangeCooldown = Random.Range(2f, 5f);
            vertical.Reset(z);
            Vector3 p = new Vector3(posX, vertical.y, z);
            transform.SetPositionAndRotation(p, Quaternion.identity);
            rb.position = p;
            rb.rotation = Quaternion.identity;
            if (brakeGlow) brakeGlow.SetActive(false);
            SetIndicators(0);
            ApplyPaint();
            IsActive = true;
        }

        protected virtual void ApplyPaint()
        {
            if (paintRenderer == null || paintColors == null || paintColors.Length == 0) return;
            Color c = paintColors[Random.Range(0, paintColors.Length)];
            paintRenderer.GetPropertyBlock(mpb, paintMaterialIndex);
            MaterialUtil.SetColor(mpb, c);
            paintRenderer.SetPropertyBlock(mpb, paintMaterialIndex);
        }

        public virtual void Deactivate()
        {
            IsActive = false;
        }

        protected virtual void FixedUpdate()
        {
            if (!IsActive || manager == null) return;
            float dt = Time.fixedDeltaTime;
            Drive(dt);
        }

        protected virtual void Drive(float dt)
        {
            // ---- longitudinal: keep distance ----
            float target = DesiredSpeed;
            float lookRange = 12f + Speed * 1.6f;
            if (manager.GetObstacleAhead(this, posX, Z, width, lookRange, true, out float gap, out float aheadSpeed))
            {
                float desiredGap = safeGap + Speed * 0.35f;
                float followSpeed = aheadSpeed + (gap - desiredGap) * 0.6f;
                target = Mathf.Min(target, Mathf.Max(0f, followSpeed));
                // stuck behind something slow? try to change lane
                if (!changingLane && gap < desiredGap * 1.6f && aheadSpeed < DesiredSpeed - 2f) TryChangeLane(0.02f);
            }
            bool braking = target < Speed - 0.6f;
            Speed = Mathf.MoveTowards(Speed, target, (braking ? brake : accel) * dt);
            if (brakeGlow && brakeGlow.activeSelf != braking) brakeGlow.SetActive(braking);

            // ---- random lane change ----
            laneChangeCooldown -= dt;
            if (!changingLane && laneChangeCooldown <= 0f && Random.value < laneChangeChance * manager.LaneChangeScale * dt)
                TryChangeLane(1f);

            // ---- lateral ----
            float prevX = posX;
            if (changingLane)
            {
                laneT += dt / laneChangeDuration;
                float s = Mathf.SmoothStep(0f, 1f, laneT);
                posX = Mathf.Lerp(laneFromX, laneToX, s);
                if (laneT >= 1f)
                {
                    changingLane = false;
                    Lane = targetLane;
                    SetIndicators(0);
                    laneChangeCooldown = Random.Range(4f, 9f);
                }
            }
            UpdateHitReaction(dt);
            float x = posX + hitLateral;
            lateralSpeed = (posX - prevX) / dt;
            yaw = Mathf.Clamp(lateralSpeed * 2.2f, -15f, 15f) + hitSpin;

            MoveBody(x, Z + Speed * dt, yaw, dt);
        }

        /// <summary>Moves the kinematic body, following ramps and flying over jump gaps.</summary>
        protected void MoveBody(float x, float z, float yawDeg, float dt)
        {
            vertical.Step(z, Speed, dt, out _);
            rb.MovePosition(new Vector3(x, vertical.y, z));
            rb.MoveRotation(Quaternion.Euler(-vertical.pitch, 0f, 0f) * Quaternion.Euler(0f, yawDeg, 0f));
        }

        protected void UpdateHitReaction(float dt)
        {
            if (hitTimer <= 0f)
            {
                hitSpin = Mathf.MoveTowards(hitSpin, 0f, 30f * dt);
                hitLateral = Mathf.MoveTowards(hitLateral, 0f, 1.2f * dt);
                return;
            }
            hitTimer -= dt;
            hitSpin += hitYawVel * dt;
            hitYawVel = Mathf.MoveTowards(hitYawVel, 0f, 120f * dt);
            hitSpin = Mathf.Clamp(hitSpin, -35f, 35f);
        }

        /// <summary>chanceScale 1 = normal random lane change, smaller = forced attempt.</summary>
        protected bool TryChangeLane(float chanceScale)
        {
            if (changingLane || manager == null) return false;
            if (vertical.airborne || RoadProfile.InJumpZone(Z, 25f, 5f)) return false;
            int dir = Random.value < 0.5f ? -1 : 1;
            for (int k = 0; k < 2; k++, dir = -dir)
            {
                int nl = Lane + dir;
                if (nl < 0 || nl >= manager.laneCount) continue;
                if (!manager.CanChangeLane(this, nl)) continue;
                changingLane = true;
                targetLane = nl;
                laneFromX = posX;
                laneToX = manager.LaneX(nl);
                laneT = 0f;
                SetIndicators(dir);
                return true;
            }
            return false;
        }

        protected void SetIndicators(int dir)
        {
            if (indicatorLeft != null) foreach (var g in indicatorLeft) if (g) g.SetActive(dir < 0);
            if (indicatorRight != null) foreach (var g in indicatorRight) if (g) g.SetActive(dir > 0);
            blinkTimer = 0f;
        }

        protected virtual void Update()
        {
            if (!IsActive) return;
            float dt = Time.deltaTime;
            wheelAngle = (wheelAngle + Speed / Mathf.Max(0.05f, wheelRadius) * Mathf.Rad2Deg * dt) % 360f;
            if (wheels != null)
                for (int i = 0; i < wheels.Length; i++)
                    if (wheels[i]) wheels[i].localRotation = Quaternion.Euler(wheelAngle, 0f, 0f) * wheelBase[i];

            if (changingLane)
            {
                blinkTimer += dt;
                bool on = (blinkTimer % 0.6f) < 0.35f;
                int dir = targetLane > Lane ? 1 : -1;
                if (indicatorLeft != null) foreach (var g in indicatorLeft) if (g) g.SetActive(on && dir < 0);
                if (indicatorRight != null) foreach (var g in indicatorRight) if (g) g.SetActive(on && dir > 0);
            }
        }

        /// <summary>Crash reaction: wobble/spin, get shoved sideways, lose or gain a bit of speed.</summary>
        public virtual void OnHitByPlayer(PlayerCarController player, Vector3 point, float intensity)
        {
            float side = Mathf.Sign(X - player.transform.position.x);
            if (side == 0f) side = 1f;
            hitTimer = 0.9f;
            hitYawVel = side * Random.Range(60f, 140f) * intensity;
            hitLateral += side * Mathf.Clamp(0.5f * intensity, 0.2f, 1.2f);
            bool hitFromBehind = player.transform.position.z < Z - length * 0.3f;
            if (hitFromBehind) Speed = Mathf.Max(Speed, player.Speed * 0.75f);
            else Speed *= 0.85f;
            if (manager != null) manager.NotifyVehicleHit(this);
        }
    }
}
