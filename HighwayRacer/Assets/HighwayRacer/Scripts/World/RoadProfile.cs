using System.Collections.Generic;
using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// Height of the road along Z. The highway is flat except for jump sections: a ramp that rises to
    /// <see cref="RampHeight"/>, a gap (canal) with no road, then the road continues on the far side.
    /// RoadGenerator registers the jumps, every vehicle asks for the ground height under it.
    /// </summary>
    public static class RoadProfile
    {
        public const float RampLength = 20f;
        public const float RampHeight = 2.4f;
        public const float GapLength = 14f;
        public const float Gravity = 22f;
        public const float MinLaunchSpeedY = 7.5f;
        public const float MaxLaunchSpeedY = 11f;

        public struct Jump
        {
            public float rampStart;
            public float LipZ => rampStart + RampLength;
            public float LandZ => LipZ + GapLength;
        }

        private static readonly List<Jump> jumps = new List<Jump>();

        public static IReadOnlyList<Jump> Jumps => jumps;
        public static float RampSlope => RampHeight / RampLength;

        public static void Clear() => jumps.Clear();

        public static void AddJump(float rampStart)
        {
            jumps.Add(new Jump { rampStart = rampStart });
        }

        public static void Shift(float dz)
        {
            for (int i = 0; i < jumps.Count; i++)
            {
                var j = jumps[i];
                j.rampStart += dz;
                jumps[i] = j;
            }
        }

        /// <summary>Forget jumps that are completely behind this Z.</summary>
        public static void Prune(float behindZ)
        {
            for (int i = jumps.Count - 1; i >= 0; i--)
                if (jumps[i].LandZ < behindZ) jumps.RemoveAt(i);
        }

        /// <summary>Ground height at z. Returns false over a gap (no road).</summary>
        public static bool Ground(float z, out float height)
        {
            height = 0f;
            for (int i = 0; i < jumps.Count; i++)
            {
                var j = jumps[i];
                if (z < j.rampStart || z >= j.LandZ) continue;
                if (z < j.LipZ)
                {
                    height = (z - j.rampStart) / RampLength * RampHeight;
                    return true;
                }
                return false; // over the gap
            }
            return true;
        }

        /// <summary>True if z lies within a jump section (ramp + gap) extended by margin on both ends.</summary>
        public static bool InJumpZone(float z, float marginBefore, float marginAfter)
        {
            for (int i = 0; i < jumps.Count; i++)
            {
                var j = jumps[i];
                if (z >= j.rampStart - marginBefore && z <= j.LandZ + marginAfter) return true;
            }
            return false;
        }
    }

    /// <summary>
    /// Vertical motion of a vehicle over the road profile: follows the ground, launches off ramp lips,
    /// flies ballistically and lands. Shared by the player, traffic and police.
    /// </summary>
    public struct VerticalMotion
    {
        public float y;
        public float vy;
        public bool airborne;
        public float airTime;
        public float pitch; // degrees, nose up positive

        public void Reset(float z)
        {
            RoadProfile.Ground(z, out y);
            vy = 0f;
            airborne = false;
            airTime = 0f;
            pitch = 0f;
        }

        /// <summary>Advances one step. Returns the landing impact speed (>0) on the step the vehicle lands.</summary>
        public float Step(float z, float forwardSpeed, float dt, out bool launched)
        {
            launched = false;
            bool hasGround = RoadProfile.Ground(z, out float g);
            if (!airborne)
            {
                bool lip = (!hasGround || g < y - 0.05f) && y > 0.3f;
                if (lip)
                {
                    airborne = true;
                    airTime = 0f;
                    vy = Mathf.Clamp(forwardSpeed * RoadProfile.RampSlope * 1.15f, RoadProfile.MinLaunchSpeedY, RoadProfile.MaxLaunchSpeedY);
                    launched = true;
                }
                else if (!hasGround)
                {
                    airborne = true; // spawned over the gap: just fall
                    airTime = 0f;
                    vy = 0f;
                }
                else
                {
                    float onRamp = g > 0.001f ? Mathf.Atan(RoadProfile.RampSlope) * Mathf.Rad2Deg : 0f;
                    y = g;
                    vy = 0f;
                    pitch = Mathf.Lerp(pitch, onRamp, 1f - Mathf.Exp(-12f * dt));
                    return 0f;
                }
            }

            airTime += dt;
            vy -= RoadProfile.Gravity * dt;
            y += vy * dt;
            float targetPitch = Mathf.Atan2(vy, Mathf.Max(5f, forwardSpeed)) * Mathf.Rad2Deg * 0.8f;
            pitch = Mathf.Lerp(pitch, targetPitch, 1f - Mathf.Exp(-4f * dt));

            if (hasGround && y <= g)
            {
                float impact = -vy;
                y = g;
                vy = 0f;
                airborne = false;
                return Mathf.Max(0.01f, impact);
            }
            // safety: never fall into the canal for long (pops back onto the far side)
            if (!hasGround && y < -1.5f) { y = -1.5f; vy = 0f; }
            return 0f;
        }
    }
}
