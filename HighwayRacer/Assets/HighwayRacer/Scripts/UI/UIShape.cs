using UnityEngine;
using UnityEngine.UI;

namespace HighwayRacer
{
    /// <summary>
    /// Vector HUD icons drawn as meshes (no textures needed): gear, star, circle/coin, heart, nitro bottle, car.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class UIShape : MaskableGraphic
    {
        public enum ShapeType { Circle, Ring, Gear, Star, Heart, Bottle, Car, Road }

        [SerializeField] private ShapeType shape = ShapeType.Circle;
        [SerializeField] private int segments = 40;

        public ShapeType Shape { get => shape; set { shape = value; SetVerticesDirty(); } }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            Vector2 c = r.center;
            float s = Mathf.Min(r.width, r.height) * 0.5f;
            switch (shape)
            {
                case ShapeType.Circle: Polygon(vh, c, i => s, segments); break;
                case ShapeType.Ring: Ring(vh, c, s * 0.72f, s, segments); break;
                case ShapeType.Gear: Gear(vh, c, s); break;
                case ShapeType.Star: Star(vh, c, s); break;
                case ShapeType.Heart: Heart(vh, c, s); break;
                case ShapeType.Bottle: Bottle(vh, c, s); break;
                case ShapeType.Car: Car(vh, c, s); break;
                case ShapeType.Road: Road(vh, c, s); break;
            }
        }

        private void AddVert(VertexHelper vh, Vector2 p)
        {
            var v = UIVertex.simpleVert;
            v.color = color;
            v.position = p;
            vh.AddVert(v);
        }

        private void Polygon(VertexHelper vh, Vector2 c, System.Func<int, float> radiusAt, int n)
        {
            int start = vh.currentVertCount;
            AddVert(vh, c);
            for (int i = 0; i <= n; i++)
            {
                float a = (float)i / n * Mathf.PI * 2f + Mathf.PI * 0.5f;
                AddVert(vh, c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radiusAt(i % n));
                if (i > 0) vh.AddTriangle(start, start + i, start + i + 1);
            }
        }

        private void Ring(VertexHelper vh, Vector2 c, float rIn, float rOut, int n, System.Func<float, float> outerAt = null)
        {
            int start = vh.currentVertCount;
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n;
                float a = t * Mathf.PI * 2f;
                Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                AddVert(vh, c + d * rIn);
                AddVert(vh, c + d * (outerAt != null ? outerAt(t) : rOut));
                if (i > 0)
                {
                    int k = start + i * 2;
                    vh.AddTriangle(k - 2, k - 1, k + 1);
                    vh.AddTriangle(k - 2, k + 1, k);
                }
            }
        }

        private void Gear(VertexHelper vh, Vector2 c, float s)
        {
            const int teeth = 8;
            float rOuter = s, rBody = s * 0.78f, rHole = s * 0.34f;
            Ring(vh, c, rHole, rBody, teeth * 8, t =>
            {
                float phase = (t * teeth) % 1f;
                return (phase > 0.15f && phase < 0.55f) ? rOuter : rBody;
            });
        }

        private void Star(VertexHelper vh, Vector2 c, float s)
        {
            Polygon(vh, c, i => (i % 2 == 0) ? s : s * 0.45f, 10);
        }

        private void Heart(VertexHelper vh, Vector2 c, float s)
        {
            int n = 48;
            int start = vh.currentVertCount;
            AddVert(vh, c + new Vector2(0f, -s * 0.05f));
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n * Mathf.PI * 2f;
                float x = 16f * Mathf.Pow(Mathf.Sin(t), 3f);
                float y = 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t);
                AddVert(vh, c + new Vector2(x, y + 2f) * (s / 17f));
                if (i > 0) vh.AddTriangle(start, start + i, start + i + 1);
            }
        }

        private void Quad(VertexHelper vh, Vector2 min, Vector2 max)
        {
            int i = vh.currentVertCount;
            AddVert(vh, new Vector2(min.x, min.y));
            AddVert(vh, new Vector2(min.x, max.y));
            AddVert(vh, new Vector2(max.x, max.y));
            AddVert(vh, new Vector2(max.x, min.y));
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }

        private void Bottle(VertexHelper vh, Vector2 c, float s)
        {
            Quad(vh, c + new Vector2(-s * 0.42f, -s), c + new Vector2(s * 0.42f, s * 0.45f));
            Quad(vh, c + new Vector2(-s * 0.18f, s * 0.45f), c + new Vector2(s * 0.18f, s * 0.75f));
            Quad(vh, c + new Vector2(-s * 0.3f, s * 0.75f), c + new Vector2(s * 0.3f, s * 0.95f));
        }

        private void Car(VertexHelper vh, Vector2 c, float s)
        {
            Quad(vh, c + new Vector2(-s, -s * 0.35f), c + new Vector2(s, s * 0.1f));
            Quad(vh, c + new Vector2(-s * 0.55f, s * 0.1f), c + new Vector2(s * 0.5f, s * 0.5f));
            Polygon(vh, c + new Vector2(-s * 0.55f, -s * 0.35f), i => s * 0.22f, 12);
            Polygon(vh, c + new Vector2(s * 0.55f, -s * 0.35f), i => s * 0.22f, 12);
        }

        private void Road(VertexHelper vh, Vector2 c, float s)
        {
            Quad(vh, c + new Vector2(-s * 0.9f, -s), c + new Vector2(-s * 0.65f, s));
            Quad(vh, c + new Vector2(s * 0.65f, -s), c + new Vector2(s * 0.9f, s));
            for (int i = 0; i < 3; i++)
            {
                float y = -s + i * s * 0.75f;
                Quad(vh, c + new Vector2(-s * 0.1f, y), c + new Vector2(s * 0.1f, y + s * 0.45f));
            }
        }
    }
}
