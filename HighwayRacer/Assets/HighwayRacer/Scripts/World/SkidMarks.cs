using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// Tyre marks left on the asphalt while drifting. One dynamic mesh used as a ring buffer of quads,
    /// so there are no allocations and the oldest marks simply get overwritten.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class SkidMarks : MonoBehaviour
    {
        public int maxQuads = 1200;
        public float markWidth = 0.26f;
        public float minSegmentLength = 0.35f;
        public float groundOffset = 0.025f;
        public Color markColor = new Color(0.02f, 0.02f, 0.02f, 0.75f);

        private Mesh mesh;
        private Vector3[] verts;
        private Color32[] colors;
        private Vector2[] uvs;
        private int[] tris;
        private int next;
        private bool dirty;
        private const int MaxWheels = 4;
        private readonly Vector3[] lastPos = new Vector3[MaxWheels];
        private readonly Vector3[] lastLeft = new Vector3[MaxWheels];
        private readonly Vector3[] lastRight = new Vector3[MaxWheels];
        private readonly bool[] hasLast = new bool[MaxWheels];

        private void Awake()
        {
            mesh = new Mesh { name = "SkidMarks" };
            mesh.MarkDynamic();
            verts = new Vector3[maxQuads * 4];
            colors = new Color32[maxQuads * 4];
            uvs = new Vector2[maxQuads * 4];
            tris = new int[maxQuads * 6];
            for (int i = 0; i < maxQuads; i++)
            {
                int v = i * 4, t = i * 6;
                tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 1;
                tris[t + 3] = v + 2; tris[t + 4] = v + 3; tris[t + 5] = v + 1;
                uvs[v] = new Vector2(0, 0); uvs[v + 1] = new Vector2(1, 0);
                uvs[v + 2] = new Vector2(0, 1); uvs[v + 3] = new Vector2(1, 1);
            }
            mesh.vertices = verts;
            mesh.colors32 = colors;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);
            GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = GetComponent<MeshRenderer>();
            if (r.sharedMaterial == null && GameAssets.Instance != null) r.sharedMaterial = GameAssets.Instance.skidMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            transform.position = Vector3.zero;
            transform.rotation = Quaternion.identity;
        }

        // Note: SkidMarks is a scene root, so the floating origin moves it together with the world.
        // Points are stored in local space, which therefore stays valid after a shift.

        public void AddPoint(int wheel, Vector3 worldPos, float intensity)
        {
            if (wheel < 0 || wheel >= MaxWheels) return;
            Vector3 local = transform.InverseTransformPoint(new Vector3(worldPos.x, groundOffset, worldPos.z));
            if (!hasLast[wheel])
            {
                hasLast[wheel] = true;
                lastPos[wheel] = local;
                lastLeft[wheel] = local;
                lastRight[wheel] = local;
                return;
            }
            Vector3 delta = local - lastPos[wheel];
            if (delta.sqrMagnitude < minSegmentLength * minSegmentLength) return;
            Vector3 dir = delta.normalized;
            Vector3 side = Vector3.Cross(Vector3.up, dir) * (markWidth * 0.5f);
            Vector3 l = local - side, r = local + side;
            bool first = lastLeft[wheel] == lastPos[wheel];
            Vector3 pl = first ? lastPos[wheel] - side : lastLeft[wheel];
            Vector3 pr = first ? lastPos[wheel] + side : lastRight[wheel];

            int v = next * 4;
            verts[v] = pl; verts[v + 1] = pr; verts[v + 2] = l; verts[v + 3] = r;
            Color32 c = markColor;
            c.a = (byte)(markColor.a * 255f * Mathf.Clamp01(intensity));
            colors[v] = colors[v + 1] = colors[v + 2] = colors[v + 3] = c;
            next = (next + 1) % maxQuads;
            lastPos[wheel] = local;
            lastLeft[wheel] = l;
            lastRight[wheel] = r;
            dirty = true;
        }

        public void EndStrip(int wheel)
        {
            if (wheel >= 0 && wheel < MaxWheels) hasLast[wheel] = false;
        }

        public void EndAll()
        {
            for (int i = 0; i < MaxWheels; i++) hasLast[i] = false;
        }

        public void Clear()
        {
            if (verts == null) return;
            System.Array.Clear(verts, 0, verts.Length);
            next = 0;
            EndAll();
            dirty = true;
        }

        private void LateUpdate()
        {
            if (!dirty) return;
            dirty = false;
            mesh.vertices = verts;
            mesh.colors32 = colors;
        }
    }
}
