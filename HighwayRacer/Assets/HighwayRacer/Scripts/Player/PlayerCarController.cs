using System;
using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// Arcade car controller. The car always moves forward along +Z (the highway direction),
    /// never stops and never reverses. Lateral movement is free (not lane-snapped).
    /// The body yaw is purely a function of steering / drift / 360 spin, so spins never change
    /// the direction of travel.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerCarController : MonoBehaviour
    {
        [Header("Speed (km/h) - overwritten by the CarDefinition at run start")]
        public float minSpeedKmh = 70f;
        public float maxSpeedKmh = 190f;
        public float nitroMaxSpeedKmh = 265f;

        [Header("Acceleration (m/s²)")]
        public float acceleration = 9f;
        public float nitroAcceleration = 18f;
        public float brakeDeceleration = 20f;
        public float coastDeceleration = 3.5f;
        [Tooltip("How quickly speed above the current top speed bleeds off (e.g. after nitro).")]
        public float overSpeedDeceleration = 6f;

        [Header("Steering")]
        public float maxLateralSpeed = 11f;
        public float lateralAcceleration = 38f;
        [Range(0.2f, 1f)] public float lateralAtMinSpeed = 0.75f;
        [Tooltip("Body yaw (degrees) per m/s of sideways speed when driving normally.")]
        public float yawPerLateralSpeed = 1.1f;
        public float maxNormalYaw = 12f;
        public float yawResponsiveness = 8f;

        [Header("Road limits")]
        [Tooltip("Half width of the drivable asphalt (between the barriers).")]
        public float roadHalfWidth = 12.3f;
        public float carHalfWidth = 0.95f;
        public float carHalfLength = 2.2f;
        [Tooltip("Speed lost per second while scraping a barrier.")]
        public float wallScrapeSpeedLoss = 8f;
        public float wallScrapeDamagePerSecond = 3f;

        [Header("Collisions")]
        public float collisionSideKnock = 7f;
        [Range(0f, 1f)] public float rearEndSpeedKeep = 0.82f;

        [Header("Visual")]
        public Transform modelPivot;
        public Transform[] frontWheels;
        public Transform[] rearWheels;
        public float wheelRadius = 0.31f;
        public float maxWheelSteerAngle = 22f;
        public float bodyRollPerLateralAccel = 0.25f;
        public float maxBodyRoll = 4f;
        public float bodyPitchAccel = 1.2f;
        public Light[] headlights;
        [Tooltip("Renderers that contain the tail light material (only that material slot is brightened).")]
        public Renderer[] brakeLightRenderers;
        public string brakeLightMaterialKeyword = "taillight";
        public Color brakeLightOn = new Color(1f, 0.08f, 0.05f) * 4f;
        public Color brakeLightOff = new Color(1f, 0.08f, 0.05f) * 1.3f;
        public Transform[] exhaustPoints;
        public Transform[] rearWheelContacts;
        public Transform engineSmokePoint;
        public Transform headlightNode;
        public Transform headBeamGlow;
        public Transform tailGlow;
        public Renderer underglow;
        [Tooltip("Visual of the currently fitted model (set by SetModel).")]
        public CarVisual visual;

        [Header("Jumps")]
        [Range(0f, 1f)] public float airSteering = 0.35f;

        [Header("Systems")]
        public DriftSystem drift;
        public StuntSystem stunt;
        public NitroSystem nitro;
        public HealthSystem health;

        // ---- runtime state ----
        public float Speed { get; private set; }          // m/s along +Z
        public float LateralVelocity { get; private set; } // m/s along X
        public float Yaw { get; private set; }             // degrees
        public float SteerInput { get; private set; }
        public bool IsAccelerating { get; private set; }
        public bool IsBraking { get; private set; }
        public float DistanceTravelled { get; private set; }
        public bool ControlEnabled { get; set; } = true;
        public bool IsTouchingWall { get; private set; }
        public bool IsAirborne => vertical.airborne;
        public float AirTime => vertical.airTime;
        public float Height => vertical.y;

        public float SpeedKmh => Speed * 3.6f;
        public float MinSpeed => minSpeedKmh / 3.6f;
        public float MaxSpeed => maxSpeedKmh / 3.6f;
        public float NitroMaxSpeed => nitroMaxSpeedKmh / 3.6f;
        /// <summary>0 at min speed, 1 at normal top speed (can exceed 1 with nitro).</summary>
        public float Speed01 => Mathf.InverseLerp(MinSpeed, MaxSpeed, Speed);
        public Vector3 Velocity => new Vector3(LateralVelocity, 0f, Speed);
        public Rigidbody Body => rb;

        public event Action<TrafficVehicleAI, float, Vector3> CrashedIntoVehicle; // vehicle, intensity, point
        public event Action<float> WallScrape; // side (-1 left / +1 right)
        public event Action Launched;
        public event Action<float, float> Landed; // air time, impact speed

        private Rigidbody rb;
        private float knockVelocity;
        private float wheelSpinAngle;
        private float visualSteer;
        private float bodyRoll, bodyPitch;
        private float prevLateral, prevSpeed;
        private float wallFxTimer;
        private MaterialPropertyBlock mpb;
        private float brakeLightLevel;
        private float baseYaw;
        private float baseYawVel;
        private VerticalMotion vertical;
        private BoxCollider box;
        private Quaternion[] frontWheelBase, rearWheelBase;
        private Vector3[] frontAxle, frontUp, rearAxle, rearUp;
        private readonly System.Collections.Generic.List<(Renderer r, int index)> brakeSlots = new System.Collections.Generic.List<(Renderer, int)>();

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            box = GetComponent<BoxCollider>();
            mpb = new MaterialPropertyBlock();
            if (visual == null && modelPivot != null) visual = modelPivot.GetComponentInChildren<CarVisual>();
            if (visual != null) BindVisual(visual);
            else CacheParts();
        }

        private void CacheParts()
        {
            frontWheelBase = CacheRotations(frontWheels);
            rearWheelBase = CacheRotations(rearWheels);
            CacheAxes(frontWheels, out frontAxle, out frontUp);
            CacheAxes(rearWheels, out rearAxle, out rearUp);
            brakeSlots.Clear();
            if (brakeLightRenderers != null)
            {
                foreach (var r in brakeLightRenderers)
                {
                    if (r == null) continue;
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                        if (mats[i] != null && mats[i].name.ToLowerInvariant().Contains(brakeLightMaterialKeyword))
                            brakeSlots.Add((r, i));
                }
            }
        }

        /// <summary>Replaces the visual model (garage). Returns the new CarVisual.</summary>
        public CarVisual SetModel(GameObject modelPrefab)
        {
            if (modelPrefab == null || modelPivot == null) return visual;
            if (visual != null && visual.name == modelPrefab.name) return visual;
            if (modelPivot != null)
            {
                Quaternion keep = modelPivot.localRotation;
                modelPivot.localRotation = Quaternion.identity;
                for (int i = modelPivot.childCount - 1; i >= 0; i--)
                {
                    var c = modelPivot.GetChild(i).gameObject;
                    c.SetActive(false);
                    Destroy(c);
                }
                var go = Instantiate(modelPrefab, modelPivot, false);
                go.name = modelPrefab.name;
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                var v = go.GetComponent<CarVisual>();
                if (v != null) BindVisual(v);
                modelPivot.localRotation = keep;
            }
            return visual;
        }

        /// <summary>Points wheels, lights, exhausts and the collider at the given model.</summary>
        public void BindVisual(CarVisual v)
        {
            visual = v;
            frontWheels = v.frontWheels;
            rearWheels = v.rearWheels;
            wheelRadius = v.wheelRadius > 0.05f ? v.wheelRadius : wheelRadius;
            brakeLightRenderers = v.bodyRenderers;
            Vector3 c = v.boundsCenter, size = v.boundsSize;
            carHalfWidth = size.x * 0.5f * 0.95f;
            carHalfLength = size.z * 0.5f;
            if (box == null) box = GetComponent<BoxCollider>();
            if (box != null)
            {
                box.center = new Vector3(0f, c.y + 0.05f, c.z);
                box.size = new Vector3(size.x * 0.92f, size.y * 0.75f, size.z * 0.95f);
            }
            if (exhaustPoints != null)
                for (int i = 0; i < exhaustPoints.Length; i++)
                    if (exhaustPoints[i] != null && v.exhaustPoints != null && v.exhaustPoints.Length > 0)
                        exhaustPoints[i].localPosition = v.exhaustPoints[Mathf.Min(i, v.exhaustPoints.Length - 1)];
            if (rearWheelContacts != null)
                for (int i = 0; i < rearWheelContacts.Length; i++)
                    if (rearWheelContacts[i] != null && v.rearContacts != null && v.rearContacts.Length > 0)
                        rearWheelContacts[i].localPosition = v.rearContacts[Mathf.Min(i, v.rearContacts.Length - 1)];
            float front = c.z + size.z * 0.5f, back = c.z - size.z * 0.5f;
            if (engineSmokePoint) engineSmokePoint.localPosition = v.engineSmokePoint;
            if (headlightNode) headlightNode.localPosition = new Vector3(0f, Mathf.Min(0.75f, size.y * 0.55f), front - 0.1f);
            if (headBeamGlow) headBeamGlow.localPosition = new Vector3(0f, 0.03f, front + 7f);
            if (tailGlow) tailGlow.localPosition = new Vector3(0f, 0.03f, back - 1f);
            if (underglow)
            {
                if (mpb == null) mpb = new MaterialPropertyBlock();
                underglow.GetPropertyBlock(mpb);
                MaterialUtil.SetColor(mpb, v.underglowColor);
                underglow.SetPropertyBlock(mpb);
                underglow.transform.localScale = new Vector3(size.x * 1.75f, size.z * 1.25f, 1f);
            }
            CacheParts();
            var dmg = GetComponent<CarDamageVisuals>();
            if (dmg != null) dmg.Bind(v.deformTargets, v.bodyRenderers);
        }

        private static Quaternion[] CacheRotations(Transform[] ts)
        {
            if (ts == null) return new Quaternion[0];
            var r = new Quaternion[ts.Length];
            for (int i = 0; i < ts.Length; i++) r[i] = ts[i] ? ts[i].localRotation : Quaternion.identity;
            return r;
        }

        /// <summary>
        /// Wheel spin/steer axes expressed in each wheel's parent space, so imported models work
        /// whatever rotation their FBX hierarchy carries.
        /// </summary>
        private void CacheAxes(Transform[] ts, out Vector3[] axle, out Vector3[] up)
        {
            int n = ts != null ? ts.Length : 0;
            axle = new Vector3[n];
            up = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                if (ts[i] == null) continue;
                Transform p = ts[i].parent != null ? ts[i].parent : transform;
                axle[i] = p.InverseTransformDirection(transform.right).normalized;
                up[i] = p.InverseTransformDirection(transform.up).normalized;
            }
        }

        public void ResetCar(Vector3 position, CarStats stats)
        {
            minSpeedKmh = stats.minSpeedKmh;
            maxSpeedKmh = stats.maxSpeedKmh;
            nitroMaxSpeedKmh = stats.nitroMaxSpeedKmh;
            acceleration = stats.acceleration;
            nitroAcceleration = stats.nitroAcceleration;
            brakeDeceleration = stats.brakeDeceleration;
            coastDeceleration = stats.coastDeceleration;
            maxLateralSpeed = stats.maxLateralSpeed;
            lateralAcceleration = stats.lateralAcceleration;

            if (rb == null) rb = GetComponent<Rigidbody>();
            vertical.Reset(position.z);
            position.y = vertical.y;
            transform.SetPositionAndRotation(position, Quaternion.identity);
            rb.position = position;
            rb.rotation = Quaternion.identity;
            rb.SetVelocity(Vector3.zero);
            rb.angularVelocity = Vector3.zero;
            Speed = MinSpeed + 4f;
            LateralVelocity = 0f;
            Yaw = 0f;
            baseYaw = 0f;
            baseYawVel = 0f;
            knockVelocity = 0f;
            DistanceTravelled = 0f;
            bodyRoll = bodyPitch = 0f;
            if (modelPivot) modelPivot.localRotation = Quaternion.identity;
        }

        private void Update()
        {
            if (ControlEnabled && Time.timeScale > 0f)
            {
                SteerInput = InputReader.Steer;
                IsAccelerating = InputReader.Accelerate;
                IsBraking = InputReader.Brake && !IsAccelerating;
            }
            else
            {
                SteerInput = 0f;
                IsAccelerating = false;
                IsBraking = false;
            }
            UpdateVisuals(Time.deltaTime);
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            bool boosting = nitro != null && nitro.IsBoosting;
            bool spinning = stunt != null && stunt.IsSpinning;
            bool drifting = drift != null && drift.IsDrifting;

            // ---------- forward speed ----------
            float top = boosting ? NitroMaxSpeed : MaxSpeed;
            if (!ControlEnabled)
            {
                Speed = Mathf.MoveTowards(Speed, 0f, 14f * dt);
            }
            else
            {
                if (boosting)
                {
                    Speed += nitroAcceleration * dt;
                }
                else if (IsAccelerating)
                {
                    // ease off near top speed so it feels like a curve, not a wall
                    float headroom = Mathf.Clamp01((top - Speed) / Mathf.Max(1f, top * 0.35f));
                    Speed += acceleration * Mathf.Lerp(0.35f, 1f, headroom) * dt;
                }
                else if (IsBraking)
                {
                    Speed -= brakeDeceleration * dt;
                }
                else
                {
                    Speed = Mathf.MoveTowards(Speed, MinSpeed, coastDeceleration * dt);
                }

                if (Speed > top) Speed = Mathf.MoveTowards(Speed, top, overSpeedDeceleration * dt);
                if (drifting && drift != null) Speed -= drift.speedLossPerSecond * dt;
                if (spinning && stunt != null) Speed -= stunt.speedLossPerSecond * dt;
                Speed = Mathf.Max(Speed, MinSpeed); // never below the base speed, never stops/reverses
            }

            // ---------- lateral ----------
            float lateralScale = Mathf.Lerp(lateralAtMinSpeed, 1f, Speed01);
            float targetLateral = SteerInput * maxLateralSpeed * lateralScale;
            float latAccel = lateralAcceleration;
            if (vertical.airborne)
            {
                targetLateral = LateralVelocity;
                latAccel *= airSteering;
                targetLateral += SteerInput * maxLateralSpeed * airSteering;
            }
            if (drifting)
            {
                targetLateral *= drift.lateralFactor;
                latAccel *= drift.lateralGrip;
            }
            if (spinning) latAccel *= 0.5f;
            LateralVelocity = Mathf.MoveTowards(LateralVelocity, targetLateral, latAccel * dt);
            knockVelocity = Mathf.MoveTowards(knockVelocity, 0f, 18f * dt);
            float lateralTotal = LateralVelocity + knockVelocity;

            // ---------- barrier clamp ----------
            Vector3 pos = rb.position;
            float limit = roadHalfWidth - carHalfWidth;
            float nextX = pos.x + lateralTotal * dt;
            IsTouchingWall = false;
            if (Mathf.Abs(nextX) > limit)
            {
                float side = Mathf.Sign(nextX);
                nextX = side * limit;
                if (Mathf.Sign(lateralTotal) == side)
                {
                    LateralVelocity = -side * 1.5f;
                    knockVelocity = 0f;
                    lateralTotal = 0f;
                }
                IsTouchingWall = true;
                if (ControlEnabled)
                {
                    Speed = Mathf.Max(MinSpeed, Speed - wallScrapeSpeedLoss * dt);
                    if (health != null) health.TakeDamage(wallScrapeDamagePerSecond * dt, pos + Vector3.right * side, true);
                    wallFxTimer -= dt;
                    if (wallFxTimer <= 0f)
                    {
                        wallFxTimer = 0.06f;
                        VfxFactory.EmitSparks(pos + new Vector3(side * carHalfWidth, 0.4f, UnityEngine.Random.Range(-1f, 1f)), Vector3.back, 3);
                        WallScrape?.Invoke(side);
                    }
                }
            }
            // ---------- vertical (ramps, jumps, landings) ----------
            float nextZ = pos.z + Speed * dt;
            bool wasAir = vertical.airborne;
            float impact = vertical.Step(nextZ, Speed, dt, out bool launched);
            if (launched) Launched?.Invoke();
            if (wasAir && !vertical.airborne) Landed?.Invoke(vertical.airTime, impact);

            float vx = (nextX - pos.x) / dt;
            float vy = (vertical.y - pos.y) / dt;
            rb.SetVelocity(new Vector3(vx, vy, Speed));
            rb.angularVelocity = Vector3.zero;

            // ---------- yaw (visual heading, never the travel direction) ----------
            float targetYaw;
            if (drifting) targetYaw = drift.TargetYaw;
            else targetYaw = Mathf.Clamp(LateralVelocity * yawPerLateralSpeed, -maxNormalYaw, maxNormalYaw);
            // spring-damper heading: drifting swings out with a little overshoot (weight), driving is critically damped
            float resp = (drifting ? drift.yawResponsiveness : yawResponsiveness) * 1.6f;
            float zeta = drifting ? drift.yawDamping : 1f;
            float err = Mathf.DeltaAngle(baseYaw, targetYaw);
            baseYawVel += (resp * resp * err - 2f * zeta * resp * baseYawVel) * dt;
            baseYaw += baseYawVel * dt;
            Yaw = baseYaw + (stunt != null ? stunt.ExtraYaw : 0f);
            rb.MoveRotation(Quaternion.Euler(-vertical.pitch, 0f, 0f) * Quaternion.Euler(0f, Yaw, 0f));

            DistanceTravelled += Speed * dt;
        }


        private void UpdateVisuals(float dt)
        {
            if (dt <= 0f) return;

            // wheels
            wheelSpinAngle += Speed / Mathf.Max(0.05f, wheelRadius) * Mathf.Rad2Deg * dt;
            wheelSpinAngle %= 360f;
            visualSteer = Mathf.Lerp(visualSteer, SteerInput * maxWheelSteerAngle, 1f - Mathf.Exp(-10f * dt));
            if (drift != null && drift.IsDrifting) visualSteer = Mathf.Lerp(visualSteer, -drift.Direction * maxWheelSteerAngle * 0.8f, 1f - Mathf.Exp(-8f * dt)); // counter-steer look
            ApplyWheels(frontWheels, frontWheelBase, frontAxle, frontUp, visualSteer);
            ApplyWheels(rearWheels, rearWheelBase, rearAxle, rearUp, 0f);

            // body roll / pitch
            float latAccel = (LateralVelocity - prevLateral) / dt;
            float fwdAccel = (Speed - prevSpeed) / dt;
            prevLateral = LateralVelocity;
            prevSpeed = Speed;
            float targetRoll = Mathf.Clamp(-latAccel * bodyRollPerLateralAccel, -maxBodyRoll, maxBodyRoll);
            if (drift != null && drift.IsDrifting) targetRoll += drift.Direction * 2.5f;
            float targetPitch = Mathf.Clamp(-fwdAccel * bodyPitchAccel * 0.1f, -2.5f, 2.5f);
            bodyRoll = Mathf.Lerp(bodyRoll, targetRoll, 1f - Mathf.Exp(-6f * dt));
            bodyPitch = Mathf.Lerp(bodyPitch, targetPitch, 1f - Mathf.Exp(-5f * dt));
            if (modelPivot) modelPivot.localRotation = Quaternion.Euler(bodyPitch, 0f, bodyRoll);

            // brake lights
            float targetBrake = IsBraking ? 1f : 0f;
            brakeLightLevel = Mathf.MoveTowards(brakeLightLevel, targetBrake, dt * 10f);
            if (brakeSlots.Count > 0)
            {
                Color c = Color.Lerp(brakeLightOff, brakeLightOn, brakeLightLevel);
                foreach (var slot in brakeSlots)
                {
                    slot.r.GetPropertyBlock(mpb, slot.index);
                    mpb.SetColor(MaterialUtil.EmissionColorId, c);
                    MaterialUtil.SetColor(mpb, c);
                    slot.r.SetPropertyBlock(mpb, slot.index);
                }
            }
        }

        private void ApplyWheels(Transform[] wheels, Quaternion[] baseRot, Vector3[] axle, Vector3[] up, float steer)
        {
            if (wheels == null) return;
            for (int i = 0; i < wheels.Length; i++)
            {
                if (wheels[i] == null) continue;
                wheels[i].localRotation = Quaternion.AngleAxis(steer, up[i]) * Quaternion.AngleAxis(wheelSpinAngle, axle[i]) * baseRot[i];
            }
        }

        public void ApplyKnock(float lateralImpulse)
        {
            knockVelocity += lateralImpulse;
        }

        public void ScaleSpeed(float factor)
        {
            Speed = Mathf.Max(MinSpeed, Speed * factor);
        }

        public void SetSpeedAtMost(float metersPerSecond)
        {
            Speed = Mathf.Max(MinSpeed, Mathf.Min(Speed, metersPerSecond));
        }

        private void OnCollisionEnter(Collision c)
        {
            var vehicle = c.collider.GetComponentInParent<TrafficVehicleAI>();
            if (vehicle == null || !vehicle.IsActive) return;

            Vector3 point = c.contactCount > 0 ? c.GetContact(0).point : vehicle.transform.position;
            Vector3 vehVel = vehicle.Velocity;
            Vector3 rel = Velocity - vehVel;
            float intensity = Mathf.Clamp(rel.magnitude / 12f, 0.35f, 2.5f);

            float dz = vehicle.transform.position.z - rb.position.z;
            float dx = rb.position.x - vehicle.transform.position.x;
            bool rearEnd = dz > carHalfLength * 0.8f && Mathf.Abs(dx) < (carHalfWidth + vehicle.width * 0.5f) * 0.8f;

            if (rearEnd)
            {
                // ran into the back of it: lose speed, get pushed slightly sideways
                SetSpeedAtMost(Mathf.Max(vehVel.z * rearEndSpeedKeep, MinSpeed));
                ApplyKnock(Mathf.Sign(dx == 0f ? UnityEngine.Random.Range(-1f, 1f) : dx) * collisionSideKnock * 0.6f);
            }
            else
            {
                // side swipe: bounce away sideways
                ApplyKnock(Mathf.Sign(dx == 0f ? 1f : dx) * collisionSideKnock * Mathf.Lerp(0.7f, 1.3f, intensity / 2.5f));
                LateralVelocity *= 0.2f;
                ScaleSpeed(0.93f);
            }

            vehicle.OnHitByPlayer(this, point, intensity);
            if (health != null) health.ApplyCollision(vehicle, intensity, point);
            VfxFactory.EmitSparks(point, (rb.position - vehicle.transform.position).normalized, Mathf.RoundToInt(12 + 14 * intensity));
            CrashedIntoVehicle?.Invoke(vehicle, intensity, point);
        }
    }
}
