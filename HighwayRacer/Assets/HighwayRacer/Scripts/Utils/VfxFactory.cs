using System.Collections.Generic;
using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// Builds every particle effect from code (no hand-made particle prefabs needed) and keeps track of
    /// world-space systems so the floating origin can move their live particles.
    /// </summary>
    public static class VfxFactory
    {
        private static readonly List<ParticleSystem> worldSystems = new List<ParticleSystem>();
        private static ParticleSystem.Particle[] buffer = new ParticleSystem.Particle[512];

        private static ParticleSystem sparks;
        private static ParticleSystem burst;

        private static Material Mat(Material m) => m;

        private static ParticleSystem Create(string name, Transform parent, Vector3 localPos, Material mat, bool worldSpace)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = worldSpace ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = 400;
            var shape = ps.shape;
            shape.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (worldSpace) worldSystems.Add(ps);
            return ps;
        }

        private static GameAssets A => GameAssets.Instance;

        /// <summary>Tyre smoke for drifting; drive emission with SetRate.</summary>
        public static ParticleSystem CreateTyreSmoke(Transform parent, Vector3 localPos)
        {
            var ps = Create("TyreSmoke", parent, localPos, A ? A.smokeMaterial : null, true);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.7f, 1.3f);
            main.startColor = new Color(0.75f, 0.75f, 0.8f, 0.45f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.2f;
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 2.6f));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = Fade(new Color(0.8f, 0.8f, 0.85f), 0.5f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.y = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            ps.Play();
            return ps;
        }

        /// <summary>Thick dark smoke from the engine when health is low.</summary>
        public static ParticleSystem CreateDamageSmoke(Transform parent, Vector3 localPos)
        {
            var ps = Create("DamageSmoke", parent, localPos, A ? A.smokeMaterial : null, true);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startColor = new Color(0.12f, 0.12f, 0.13f, 0.7f);
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.25f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.7f, 1, 3f));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = Fade(new Color(0.15f, 0.15f, 0.16f), 0.75f);
            ps.Play();
            return ps;
        }

        /// <summary>Blue nitro flame (local space, points backwards out of the exhaust).</summary>
        public static ParticleSystem CreateNitroFlame(Transform parent, Vector3 localPos)
        {
            var ps = Create("NitroFlame", parent, localPos, A ? A.flameMaterial : null, false);
            ps.transform.localRotation = Quaternion.LookRotation(Vector3.back);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(7f, 11f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.35f, 0.6f, 1f, 1f), new Color(0.75f, 0.9f, 1f, 1f));
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 6f;
            shape.radius = 0.04f;
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1f, 1, 0.2f));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(0.85f, 0.95f, 1f), 0f), new GradientColorKey(new Color(0.2f, 0.45f, 1f), 0.4f), new GradientColorKey(new Color(0.5f, 0.2f, 1f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            ps.Play();
            return ps;
        }

        /// <summary>Streaks flying past the camera during nitro / very high speed.</summary>
        public static ParticleSystem CreateSpeedLines(Transform cameraTransform)
        {
            var ps = Create("SpeedLines", cameraTransform, new Vector3(0f, 0f, 22f), A ? A.speedLineMaterial : null, false);
            ps.transform.localRotation = Quaternion.LookRotation(Vector3.back);
            var main = ps.main;
            main.startLifetime = 0.35f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(55f, 75f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.08f);
            main.startColor = new Color(0.8f, 0.9f, 1f, 0.35f);
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 9f;
            shape.radiusThickness = 0.35f;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.06f;
            r.lengthScale = 2f;
            ps.Play();
            return ps;
        }

        private static ParticleSystem Sparks
        {
            get
            {
                if (sparks == null)
                {
                    sparks = Create("Sparks", null, Vector3.zero, A ? A.sparkMaterial : null, true);
                    var main = sparks.main;
                    main.loop = false;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 12f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.4f), new Color(1f, 0.5f, 0.1f));
                    main.gravityModifier = 1.6f;
                    var emission = sparks.emission;
                    emission.rateOverTime = 0f;
                    var shape = sparks.shape;
                    shape.enabled = true;
                    shape.shapeType = ParticleSystemShapeType.Sphere;
                    shape.radius = 0.15f;
                    var r = sparks.GetComponent<ParticleSystemRenderer>();
                    r.renderMode = ParticleSystemRenderMode.Stretch;
                    r.velocityScale = 0.05f;
                    r.lengthScale = 1.5f;
                    sparks.Play();
                }
                return sparks;
            }
        }

        private static ParticleSystem Burst
        {
            get
            {
                if (burst == null)
                {
                    burst = Create("PickupBurst", null, Vector3.zero, A ? A.glowParticleMaterial : null, true);
                    var main = burst.main;
                    main.loop = false;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 8f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
                    var emission = burst.emission;
                    emission.rateOverTime = 0f;
                    var shape = burst.shape;
                    shape.enabled = true;
                    shape.shapeType = ParticleSystemShapeType.Sphere;
                    shape.radius = 0.4f;
                    var sol = burst.sizeOverLifetime;
                    sol.enabled = true;
                    sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1f, 1, 0f));
                    burst.Play();
                }
                return burst;
            }
        }

        public static void EmitSparks(Vector3 position, Vector3 direction, int count)
        {
            var ps = Sparks;
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                ep.position = position + Random.insideUnitSphere * 0.2f;
                Vector3 dir = (direction.normalized + Random.insideUnitSphere * 0.9f + Vector3.up * 0.5f).normalized;
                ep.velocity = dir * Random.Range(4f, 13f);
                ep.applyShapeToPosition = false;
                ps.Emit(ep, 1);
            }
        }

        public static void EmitBurst(Vector3 position, Color color, int count, Vector3 inheritVelocity = default)
        {
            var ps = Burst;
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                ep.position = position + Random.insideUnitSphere * 0.3f;
                ep.velocity = Random.onUnitSphere * Random.Range(3f, 8f) + Vector3.up * 2f + inheritVelocity;
                ep.startColor = Color.Lerp(color, Color.white, Random.value * 0.35f);
                ps.Emit(ep, 1);
            }
        }

        public static void SetRate(ParticleSystem ps, float rate)
        {
            if (ps == null) return;
            var e = ps.emission;
            e.rateOverTime = rate;
        }

        public static Gradient Fade(Color c, float startAlpha)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(startAlpha, 0.12f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        /// <summary>Moves all live particles of world-space systems (floating origin).</summary>
        public static void ShiftWorldParticles(Vector3 offset)
        {
            for (int i = worldSystems.Count - 1; i >= 0; i--)
            {
                var ps = worldSystems[i];
                if (ps == null) { worldSystems.RemoveAt(i); continue; }
                int count = ps.particleCount;
                if (count == 0) continue;
                if (buffer.Length < count) buffer = new ParticleSystem.Particle[count * 2];
                int n = ps.GetParticles(buffer);
                for (int p = 0; p < n; p++) buffer[p].position += offset;
                ps.SetParticles(buffer, n);
            }
        }
    }
}
