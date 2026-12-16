using UnityEngine;
using UnityEngine.UI;

namespace HighwayRacer
{
    /// <summary>
    /// Resolution-independent curved bar for the HUD (speed, nitro, health, multiplier timers).
    /// Angles are in degrees, counter-clockwise from +X, around this RectTransform's pivot.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class UIArc : MaskableGraphic
    {
        [SerializeField] private float radius = 300f;
        [SerializeField] private float thickness = 20f;
        [SerializeField] private float startAngle = 215f;
        [SerializeField] private float endAngle = 160f;
        [SerializeField, Range(0f, 1f)] private float fill = 1f;
        [SerializeField] private int segmentsPerCircle = 160;
        [SerializeField] private bool roundCaps = true;

        public float Radius { get => radius; set { radius = value; SetVerticesDirty(); } }
        public float Thickness { get => thickness; set { thickness = value; SetVerticesDirty(); } }
        public float StartAngle { get => startAngle; set { startAngle = value; SetVerticesDirty(); } }
        public float EndAngle { get => endAngle; set { endAngle = value; SetVerticesDirty(); } }
        public bool RoundCaps { get => roundCaps; set { roundCaps = value; SetVerticesDirty(); } }

        public float Fill
        {
            get => fill;
            set
            {
                value = Mathf.Clamp01(value);
                if (Mathf.Abs(value - fill) < 0.0005f) return;
                fill = value;
                SetVerticesDirty();
            }
        }

        /// <summary>Point on the arc centre line at parameter t (0 = start, 1 = end), in local space.</summary>
        public Vector2 PointAt(float t, float radialOffset = 0f)
        {
            float a = Mathf.Lerp(startAngle, endAngle, t) * Mathf.Deg2Rad;
            float r = radius + radialOffset;
            return new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
        }

        /// <summary>Angle (degrees) of the arc at parameter t.</summary>
        public float AngleAt(float t) => Mathf.Lerp(startAngle, endAngle, t);

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (fill <= 0.0001f || thickness <= 0f) return;
            float a0 = startAngle;
            float a1 = Mathf.Lerp(startAngle, endAngle, fill);
            float span = Mathf.Abs(a1 - a0);
            int steps = Mathf.Max(2, Mathf.CeilToInt(span / 360f * segmentsPerCircle));
            float rIn = radius - thickness * 0.5f;
            float rOut = radius + thickness * 0.5f;
            Color32 c = color;

            var v = UIVertex.simpleVert;
            v.color = c;
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Lerp(a0, a1, (float)i / steps) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                v.position = dir * rIn;
                v.uv0 = new Vector2((float)i / steps, 0f);
                vh.AddVert(v);
                v.position = dir * rOut;
                v.uv0 = new Vector2((float)i / steps, 1f);
                vh.AddVert(v);
                if (i > 0)
                {
                    int k = i * 2;
                    vh.AddTriangle(k - 2, k - 1, k + 1);
                    vh.AddTriangle(k - 2, k + 1, k);
                }
            }

            if (roundCaps)
            {
                AddCap(vh, a0, -Mathf.Sign(a1 - a0), c);
                AddCap(vh, a1, Mathf.Sign(a1 - a0), c);
            }
        }

        private void AddCap(VertexHelper vh, float angleDeg, float outward, Color32 c)
        {
            if (outward == 0f) outward = 1f;
            const int capSteps = 8;
            float a = angleDeg * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Vector2 tangent = new Vector2(-dir.y, dir.x) * outward;
            Vector2 centre = dir * radius;
            float hr = thickness * 0.5f;
            var v = UIVertex.simpleVert;
            v.color = c;
            int start = vh.currentVertCount;
            v.position = centre;
            vh.AddVert(v);
            for (int i = 0; i <= capSteps; i++)
            {
                float t = Mathf.PI * i / capSteps; // from -dir side over tangent to +dir side
                Vector2 p = centre + (-dir * Mathf.Cos(t) + tangent * Mathf.Sin(t)) * hr;
                v.position = p;
                vh.AddVert(v);
                if (i > 0) vh.AddTriangle(start, start + i, start + i + 1);
            }
        }
    }
}
