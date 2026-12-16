using System.Collections.Generic;
using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// Small flat-shaded mesh builder for the stylized low-poly vehicles, pickups and props.
    /// Faces are oriented automatically (outward from the shape centre), so convex shapes can be
    /// described by their corners only.
    /// </summary>
    public class MeshBuilder
    {
        private readonly List<Vector3> verts = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<List<int>> subs = new List<List<int>>();

        public MeshBuilder(int submeshCount = 1)
        {
            for (int i = 0; i < submeshCount; i++) subs.Add(new List<int>());
        }

        public int SubmeshCount => subs.Count;

        /// <summary>Adds a quad (a,b,c,d around the edge) facing away from 'inside'.</summary>
        public void Quad(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-10f) n = Vector3.Cross(c - a, d - a);
            Vector3 center = (a + b + c + d) * 0.25f;
            if (Vector3.Dot(n, center - inside) < 0f)
            {
                Vector3 t = b; b = d; d = t;
                n = -n;
            }
            n.Normalize();
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            for (int k = 0; k < 4; k++) normals.Add(n);
            uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(1, 0)); uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(0, 1));
            var tri = subs[sub];
            tri.Add(i); tri.Add(i + 1); tri.Add(i + 2);
            tri.Add(i); tri.Add(i + 2); tri.Add(i + 3);
        }

        /// <summary>Single-sided quad with an explicit facing direction.</summary>
        public void QuadFacing(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing)
        {
            Vector3 center = (a + b + c + d) * 0.25f;
            Quad(sub, a, b, c, d, center - facing.normalized);
        }

        /// <summary>
        /// Convex hexahedron. Corner order: bottom 0(-x,-z) 1(+x,-z) 2(+x,+z) 3(-x,+z), top 4..7 same order.
        /// </summary>
        public void Hex(int sub, Vector3[] c)
        {
            Vector3 inside = Vector3.zero;
            for (int i = 0; i < 8; i++) inside += c[i];
            inside /= 8f;
            Quad(sub, c[0], c[1], c[2], c[3], inside); // bottom
            Quad(sub, c[4], c[5], c[6], c[7], inside); // top
            Quad(sub, c[0], c[1], c[5], c[4], inside); // back (-z)
            Quad(sub, c[3], c[2], c[6], c[7], inside); // front (+z)
            Quad(sub, c[0], c[3], c[7], c[4], inside); // left (-x)
            Quad(sub, c[1], c[2], c[6], c[5], inside); // right (+x)
        }

        public void Box(int sub, Vector3 center, Vector3 size)
        {
            Vector3 h = size * 0.5f;
            TaperedBox(sub, center.y - h.y, center.y + h.y,
                center.x, center.z, size.x, size.z, size.x, size.z, 0f);
        }

        /// <summary>
        /// Box whose top face can be narrower/shorter and shifted along Z (cabins, hoods, wedges).
        /// </summary>
        public void TaperedBox(int sub, float y0, float y1, float cx, float cz,
            float bottomWidth, float bottomLength, float topWidth, float topLength, float topOffsetZ)
        {
            float bw = bottomWidth * 0.5f, bl = bottomLength * 0.5f;
            float tw = topWidth * 0.5f, tl = topLength * 0.5f;
            float tz = cz + topOffsetZ;
            Hex(sub, new[]
            {
                new Vector3(cx - bw, y0, cz - bl), new Vector3(cx + bw, y0, cz - bl),
                new Vector3(cx + bw, y0, cz + bl), new Vector3(cx - bw, y0, cz + bl),
                new Vector3(cx - tw, y1, tz - tl), new Vector3(cx + tw, y1, tz - tl),
                new Vector3(cx + tw, y1, tz + tl), new Vector3(cx - tw, y1, tz + tl)
            });
        }

        /// <summary>Box with independent Z extents at bottom and top (z0b..z1b bottom, z0t..z1t top).</summary>
        public void Slab(int sub, float y0, float y1, float bottomWidth, float topWidth,
            float z0b, float z1b, float z0t, float z1t, float cx = 0f)
        {
            float bw = bottomWidth * 0.5f, tw = topWidth * 0.5f;
            Hex(sub, new[]
            {
                new Vector3(cx - bw, y0, z0b), new Vector3(cx + bw, y0, z0b),
                new Vector3(cx + bw, y0, z1b), new Vector3(cx - bw, y0, z1b),
                new Vector3(cx - tw, y1, z0t), new Vector3(cx + tw, y1, z0t),
                new Vector3(cx + tw, y1, z1t), new Vector3(cx - tw, y1, z1t)
            });
        }

        /// <summary>Cylinder along X (wheels) or Y (posts, canisters) or Z (coins).</summary>
        public void Cylinder(int sideSub, int capSub, Vector3 center, float radius, float length, int axis, int segments = 12)
        {
            Vector3 ax = axis == 0 ? Vector3.right : axis == 1 ? Vector3.up : Vector3.forward;
            Vector3 u = axis == 0 ? Vector3.up : axis == 1 ? Vector3.right : Vector3.right;
            Vector3 v = axis == 0 ? Vector3.forward : axis == 1 ? Vector3.forward : Vector3.up;
            Vector3 h = ax * (length * 0.5f);
            var ring = new Vector3[segments];
            for (int i = 0; i < segments; i++)
            {
                float a = (i + 0.5f) / segments * Mathf.PI * 2f;
                ring[i] = center + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * radius;
            }
            for (int i = 0; i < segments; i++)
            {
                Vector3 p0 = ring[i], p1 = ring[(i + 1) % segments];
                Quad(sideSub, p0 - h, p1 - h, p1 + h, p0 + h, center);
            }
            // caps (triangle fans built from quads around centre)
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 c = center + h * s;
                for (int i = 0; i < segments; i += 2)
                {
                    Vector3 p0 = ring[i] + h * s;
                    Vector3 p1 = ring[(i + 1) % segments] + h * s;
                    Vector3 p2 = ring[(i + 2) % segments] + h * s;
                    Quad(capSub, c, p0, p1, p2, c - ax * s);
                }
            }
        }

        public void Prism(int sub, IList<Vector2> profile, float x0, float x1)
        {
            // profile in (z, y); extruded along X. Convex profile expected.
            Vector3 inside = Vector3.zero;
            foreach (var p in profile) inside += new Vector3((x0 + x1) * 0.5f, p.y, p.x);
            inside /= profile.Count;
            int n = profile.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = profile[i], b = profile[(i + 1) % n];
                Quad(sub, new Vector3(x0, a.y, a.x), new Vector3(x0, b.y, b.x),
                    new Vector3(x1, b.y, b.x), new Vector3(x1, a.y, a.x), inside);
            }
            for (int i = 1; i < n - 1; i += 1)
            {
                // side caps as fans (degenerate quads are fine for flat shading)
                Vector2 a = profile[0], b = profile[i], c = profile[i + 1];
                Quad(sub, new Vector3(x0, a.y, a.x), new Vector3(x0, b.y, b.x), new Vector3(x0, c.y, c.x), new Vector3(x0, c.y, c.x), inside);
                Quad(sub, new Vector3(x1, a.y, a.x), new Vector3(x1, b.y, b.x), new Vector3(x1, c.y, c.x), new Vector3(x1, c.y, c.x), inside);
            }
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            if (verts.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(verts);
            m.SetNormals(normals);
            m.SetUVs(0, uvs);
            m.subMeshCount = subs.Count;
            for (int i = 0; i < subs.Count; i++) m.SetTriangles(subs[i], i);
            m.RecalculateBounds();
            return m;
        }
    }
}
