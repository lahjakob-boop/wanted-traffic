using System.Collections.Generic;
using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// Visual damage for the player car: dents (mesh deformation near the impact), paint that gets
    /// darker/dirtier with damage, a damage flash, and engine smoke + fire glow at low health.
    /// </summary>
    public class CarDamageVisuals : MonoBehaviour
    {
        public HealthSystem health;
        [Tooltip("Meshes that get dented. Needs Read/Write enabled on the model import (the builder does that).")]
        public MeshFilter[] deformTargets;
        [Tooltip("Renderers whose paint gets darker with damage.")]
        public Renderer[] paintRenderers;
        public string paintMaterialKeyword = "paint";
        public float dentRadius = 0.9f;
        public float dentDepth = 0.09f;
        public float maxDentPerVertex = 0.22f;
        [Range(0f, 1f)] public float smokeBelowHealth = 0.4f;
        [Range(0f, 1f)] public float fireBelowHealth = 0.15f;
        public Transform engineSmokePoint;

        private class DeformData
        {
            public MeshFilter filter;
            public Mesh mesh;
            public Vector3[] original;
            public Vector3[] current;
            public Vector3 centre;
        }

        private readonly List<DeformData> deform = new List<DeformData>();
        private readonly List<(Renderer r, int index, Color baseColor)> paintSlots = new List<(Renderer, int, Color)>();
        private MaterialPropertyBlock mpb;
        private ParticleSystem smoke;
        private ParticleSystem fire;
        private float flash;

        private bool bound;

        private void Awake()
        {
            if (!bound) Bind(deformTargets, paintRenderers);
        }

        /// <summary>Re-targets dents and paint darkening (called when the car model is swapped).</summary>
        public void Bind(MeshFilter[] targets, Renderer[] paint)
        {
            bound = true;
            if (mpb == null) mpb = new MaterialPropertyBlock();
            deformTargets = targets;
            paintRenderers = paint;
            deform.Clear();
            paintSlots.Clear();
            flash = 0f;
            if (deformTargets != null)
            {
                foreach (var mf in deformTargets)
                {
                    if (mf == null || mf.sharedMesh == null) continue;
                    if (!mf.sharedMesh.isReadable) continue;
                    var m = mf.mesh; // instance
                    var d = new DeformData
                    {
                        filter = mf,
                        mesh = m,
                        original = m.vertices,
                        current = m.vertices,
                        centre = m.bounds.center
                    };
                    deform.Add(d);
                }
            }
            if (paintRenderers != null)
            {
                foreach (var r in paintRenderers)
                {
                    if (r == null) continue;
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] == null) continue;
                        if (mats[i].name.ToLowerInvariant().Contains(paintMaterialKeyword))
                            paintSlots.Add((r, i, MaterialUtil.GetColor(mats[i])));
                    }
                }
            }
        }

        private void Start()
        {
            if (engineSmokePoint != null)
            {
                smoke = VfxFactory.CreateDamageSmoke(engineSmokePoint, Vector3.zero);
                fire = VfxFactory.CreateNitroFlame(engineSmokePoint, Vector3.zero);
                fire.transform.localRotation = Quaternion.LookRotation(Vector3.up);
                var main = fire.main;
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.1f), new Color(1f, 0.2f, 0.05f));
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3f);
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.4f);
                var col = fire.colorOverLifetime;
                col.enabled = false;
            }
        }

        private void OnEnable()
        {
            if (health != null)
            {
                health.Damaged += OnDamaged;
                health.Healed += OnHealed;
            }
        }

        private void OnDisable()
        {
            if (health != null)
            {
                health.Damaged -= OnDamaged;
                health.Healed -= OnHealed;
            }
        }

        private void OnHealed(float amount)
        {
            // full reset at run start (ResetHealth sends 0)
            if (health != null && health.Health01 >= 0.999f) RepairAll();
            UpdatePaint();
        }

        public void RepairAll()
        {
            foreach (var d in deform)
            {
                if (d.mesh == null) continue;
                System.Array.Copy(d.original, d.current, d.original.Length);
                d.mesh.vertices = d.current;
                d.mesh.RecalculateNormals();
                d.mesh.RecalculateBounds();
            }
            flash = 0f;
            UpdatePaint();
        }

        private void OnDamaged(float amount, Vector3 worldPoint)
        {
            if (amount < 2f) { UpdatePaint(); return; }
            flash = 1f;
            foreach (var d in deform) if (d.mesh != null && d.filter != null) Dent(d, worldPoint, Mathf.Clamp(amount / 10f, 0.4f, 2f));
            UpdatePaint();
        }

        private void Dent(DeformData d, Vector3 worldPoint, float strength)
        {
            Transform t = d.filter.transform;
            Vector3 local = t.InverseTransformPoint(worldPoint);
            // impact points are on the collider surface; pull them onto the mesh bounds
            Bounds b = d.mesh.bounds;
            local = b.ClosestPoint(local);
            float r = dentRadius;
            float r2 = r * r;
            bool changed = false;
            var v = d.current;
            var o = d.original;
            for (int i = 0; i < v.Length; i++)
            {
                float dist2 = (v[i] - local).sqrMagnitude;
                if (dist2 > r2) continue;
                float f = 1f - Mathf.Sqrt(dist2) / r;
                Vector3 dir = (d.centre - v[i]);
                dir.y *= 0.3f;
                dir.Normalize();
                Vector3 nv = v[i] + dir * dentDepth * strength * f * f;
                Vector3 offset = Vector3.ClampMagnitude(nv - o[i], maxDentPerVertex);
                v[i] = o[i] + offset;
                changed = true;
            }
            if (changed)
            {
                d.mesh.vertices = v;
                d.mesh.RecalculateNormals();
            }
        }

        private void UpdatePaint()
        {
            if (health == null) return;
            float damage = 1f - health.Health01;
            float dark = Mathf.Lerp(1f, 0.45f, damage);
            foreach (var slot in paintSlots)
            {
                if (slot.r == null) continue;
                Color c = slot.baseColor * dark;
                c = Color.Lerp(c, Color.white, flash * 0.6f);
                c.a = 1f;
                slot.r.GetPropertyBlock(mpb, slot.index);
                MaterialUtil.SetColor(mpb, c);
                slot.r.SetPropertyBlock(mpb, slot.index);
            }
        }

        private void Update()
        {
            if (flash > 0f)
            {
                flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 4f);
                UpdatePaint();
            }
            if (health == null) return;
            float h = health.Health01;
            VfxFactory.SetRate(smoke, h < smokeBelowHealth ? Mathf.Lerp(30f, 6f, h / smokeBelowHealth) : 0f);
            VfxFactory.SetRate(fire, h < fireBelowHealth ? 40f : 0f);
        }
    }
}
