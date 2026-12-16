using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// Police car. Behaves like normal traffic until a chase starts; then it switches on the light bar
    /// and siren and hunts the player: catches up, cuts in front, side-swipes and rams.
    /// Arcade AI tuned for fun, not realism.
    /// </summary>
    public class PoliceVehicleAI : TrafficVehicleAI
    {
        [Header("Police")]
        public GameObject[] redLights;
        public GameObject[] blueLights;
        public Light redPointLight;
        public Light bluePointLight;
        public AudioSource siren;
        public float flashRate = 7f;

        [Header("Chase (defaults, overwritten by the tier)")]
        public float chaseMaxSpeedKmh = 200f;
        public float chaseAccel = 9f;
        [Range(0f, 2f)] public float aggression = 1f;
        public float chaseLateralSpeed = 6f;

        public bool IsChasing { get; private set; }
        public string TierName { get; private set; } = "Patrol";

        private float flashTimer;
        private float backOffTimer;
        private float rubberBand = 1f;
        private float decisionTimer, avoidTimer, aheadTimer;
        private float chaseX, avoidX, latVel, smoothYaw;
        private int side;
        private int idSeed;

        private void Start()
        {
            if (siren != null && siren.clip == null && AudioManager.Instance != null) AudioManager.Instance.SetupSiren(siren);
        }

        public override void Init(TrafficManager m, int lane, float z, float speedMs)
        {
            base.Init(m, lane, z, speedMs);
            IsChasing = false;
            backOffTimer = 0f;
            SetLights(false, false);
            if (siren) siren.Stop();
        }

        protected override void ApplyPaint()
        {
            // police keep their livery
        }

        public override void Deactivate()
        {
            base.Deactivate();
            IsChasing = false;
            SetLights(false, false);
            if (siren) siren.Stop();
        }

        public void BeginChase(PoliceManager.PoliceTier tier)
        {
            if (tier != null)
            {
                chaseMaxSpeedKmh = tier.chaseMaxSpeedKmh;
                chaseAccel = tier.chaseAcceleration;
                aggression = tier.aggression;
                damageMultiplier = tier.damageMultiplier;
                TierName = tier.name;
            }
            IsChasing = true;
            CountsForOvertake = false;
            decisionTimer = 0f;
            avoidTimer = 0f;
            aheadTimer = 0f;
            chaseX = posX;
            latVel = 0f;
            smoothYaw = 0f;
            side = 0;
            idSeed = Random.Range(0, 1000);
            changingLane = false;
            SetIndicators(0);
            if (siren != null && siren.clip == null && AudioManager.Instance != null) AudioManager.Instance.SetupSiren(siren);
            if (siren && !siren.isPlaying)
            {
                siren.time = Random.Range(0f, siren.clip != null ? siren.clip.length * 0.9f : 0f);
                siren.Play();
            }
        }

        protected override void Drive(float dt)
        {
            if (!IsChasing || manager == null || manager.player == null)
            {
                base.Drive(dt);
                return;
            }

            var p = manager.player;
            Vector3 pp = p.transform.position;
            float dz = pp.z - Z; // > 0: player is ahead of us
            float maxS = chaseMaxSpeedKmh / 3.6f;
            backOffTimer -= dt;
            decisionTimer -= dt;
            avoidTimer -= dt;
            aheadTimer = dz < -6f ? aheadTimer + dt : 0f;

            // ---- speed ----
            float target;
            if (dz > 60f) target = maxS * 1.12f * rubberBand;          // rubber band to stay in the game
            else if (dz > 10f) target = maxS;
            else if (dz > -6f) target = p.Speed + Mathf.Clamp(dz, -2f, 6f) * 0.8f * aggression;
            else
            {
                // in front of the player: a short brake check, then drop back so the player can get past
                target = aheadTimer < 1.5f ? p.Speed - 1f * aggression : p.Speed - 6f;
            }
            if (backOffTimer > 0f) target = Mathf.Min(target, p.Speed - 4f);

            // ---- steering decision (only every few tenths of a second -> no jitter) ----
            if (decisionTimer <= 0f)
            {
                decisionTimer = Random.Range(0.55f, 0.9f);
                if (dz > 12f)
                {
                    // approaching from behind: line up next to the player's lane on our current side
                    if (Mathf.Abs(posX - pp.x) > 3.5f || side == 0) side = posX < pp.x ? -1 : 1;
                    chaseX = pp.x + side * 2.2f;
                }
                else if (dz > -6f)
                {
                    // alongside: lean into the player for a side swipe (sometimes)
                    if (side == 0) side = posX < pp.x ? -1 : 1;
                    float lean = Random.value < 0.45f * aggression ? 0.9f : 2.0f;
                    chaseX = pp.x + side * lean;
                }
                else
                {
                    // ahead: hold the current lane, never mirror the player's steering
                    chaseX = manager.LaneX(manager.ClosestLane(posX));
                }
            }

            float desiredX = chaseX;
            // ---- traffic avoidance with commitment ----
            if (avoidTimer > 0f)
            {
                desiredX = avoidX;
            }
            else if (manager.GetObstacleAhead(this, posX, Z, width, 8f + Speed * 0.9f, false, out float gap, out float aheadSpeed))
            {
                if (FindFreeSide(out float freeX, chaseX))
                {
                    avoidX = freeX;
                    avoidTimer = 1.1f;
                    desiredX = freeX;
                }
                else target = Mathf.Min(target, aheadSpeed + gap * 0.5f);
            }

            // ---- keep apart from other police cars ----
            foreach (var v in manager.Active)
            {
                if (v == this || !(v is PoliceVehicleAI o) || !o.IsActive) continue;
                float ddz = o.Z - Z, ddx = o.X - posX;
                if (Mathf.Abs(ddz) < length + 3f && Mathf.Abs(ddx) < width + 0.6f)
                {
                    desiredX -= Mathf.Sign(ddx == 0f ? (GetInstanceIDSafe() & 1) * 2 - 1 : ddx) * 1.2f;
                    if (ddz > 0f) target = Mathf.Min(target, o.Speed - 0.5f);
                }
            }

            target = Mathf.Clamp(target, 0f, maxS * 1.15f);
            float a = target > Speed ? chaseAccel : 14f;
            Speed = Mathf.MoveTowards(Speed, target, a * dt);

            // ---- lateral: critically damped, speed limited ----
            float half = manager.laneCount * manager.laneWidth * 0.5f + 1.2f - width * 0.5f;
            desiredX = Mathf.Clamp(desiredX, -half, half);
            float prevX = posX;
            float maxLat = chaseLateralSpeed * Mathf.Lerp(0.7f, 1.3f, aggression * 0.5f);
            if (vertical.airborne) maxLat *= 0.2f;
            posX = Mathf.SmoothDamp(posX, desiredX, ref latVel, 0.42f, maxLat, dt);
            Lane = manager.ClosestLane(posX);

            UpdateHitReaction(dt);
            lateralSpeed = (posX - prevX) / dt;
            float targetYaw = Mathf.Clamp(lateralSpeed * 2.2f, -14f, 14f);
            smoothYaw = Mathf.Lerp(smoothYaw, targetYaw, 1f - Mathf.Exp(-8f * dt));
            yaw = smoothYaw + hitSpin;

            MoveBody(posX + hitLateral, Z + Speed * dt, yaw, dt);
        }

        private int GetInstanceIDSafe() => idSeed;

        private bool FindFreeSide(out float x, float preferX)
        {
            x = posX;
            int lane = manager.ClosestLane(posX);
            float best = float.MaxValue;
            bool found = false;
            for (int d = -1; d <= 1; d += 2)
            {
                int l = lane + d;
                if (l < 0 || l >= manager.laneCount) continue;
                if (!manager.IsLaneFree(l, Z, 3f, 16f + Speed * 0.5f, this)) continue;
                float lx = manager.LaneX(l);
                float score = Mathf.Abs(lx - preferX);
                if (score < best) { best = score; x = lx; found = true; }
            }
            return found;
        }

        protected override void Update()
        {
            base.Update();
            if (!IsActive) return;
            if (IsChasing)
            {
                flashTimer += Time.deltaTime * flashRate;
                bool phase = Mathf.FloorToInt(flashTimer) % 2 == 0;
                bool strobe = (flashTimer % 1f) < 0.7f;
                SetLights(phase && strobe, !phase && strobe);
            }
        }

        private void SetLights(bool red, bool blue)
        {
            if (redLights != null) foreach (var g in redLights) if (g && g.activeSelf != red) g.SetActive(red);
            if (blueLights != null) foreach (var g in blueLights) if (g && g.activeSelf != blue) g.SetActive(blue);
            if (redPointLight) redPointLight.enabled = red;
            if (bluePointLight) bluePointLight.enabled = blue;
        }

        public override void OnHitByPlayer(PlayerCarController player, Vector3 point, float intensity)
        {
            base.OnHitByPlayer(player, point, intensity * 0.6f);
            backOffTimer = 1.3f; // don't grind against the player forever
        }

        public void SetRubberBand(float k) => rubberBand = k;
    }
}
