using System.Collections.Generic;
using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// Endless highway made of modular segments. The scenery cycles through districts (downtown towers,
    /// suburbs with houses and trees, an industrial zone, countryside with forests, hills and wind
    /// turbines). Tunnels come regularly, and now and then the road ends in a ramp that jumps over a canal
    /// onto the next stretch of road. Everything is pooled: taken ahead of the player, returned behind.
    /// </summary>
    public class RoadGenerator : MonoBehaviour
    {
        public enum District { Downtown, Suburbs, Industrial, Countryside }

        [Header("Segments")]
        public float segmentLength = 40f;
        public int segmentsAhead = 11;
        public int segmentsBehind = 2;

        [Header("Prefabs")]
        public GameObject roadSegmentPrefab;
        public GameObject tunnelSegmentPrefab;
        public GameObject tunnelPortalPrefab;
        public GameObject overpassPrefab;
        public GameObject streetLightPrefab;
        public GameObject buildingPrefab;
        public GameObject billboardPrefab;
        public GameObject housePrefab;
        public GameObject treePrefab;
        public GameObject warehousePrefab;
        public GameObject hillPrefab;
        public GameObject turbinePrefab;
        public GameObject jumpRampPrefab;
        public GameObject jumpGapPrefab;

        [Header("Layout")]
        public float lampX = 13.6f;
        public Vector2 nearBuildingX = new Vector2(24f, 34f);
        public Vector2 farBuildingX = new Vector2(48f, 85f);
        public Vector2 nearHeight = new Vector2(14f, 55f);
        public Vector2 farHeight = new Vector2(40f, 140f);
        public Vector2 buildingWidth = new Vector2(10f, 22f);
        [Range(0f, 1f)] public float neonChance = 0.45f;

        [Header("Districts (length in segments)")]
        public Vector2Int downtownLength = new Vector2Int(20, 30);
        public Vector2Int suburbsLength = new Vector2Int(22, 32);
        public Vector2Int industrialLength = new Vector2Int(16, 24);
        public Vector2Int countrysideLength = new Vector2Int(22, 32);
        public int firstDistrictLength = 14;
        public Color downtownGround = new Color(0.05f, 0.052f, 0.065f);
        public Color suburbsGround = new Color(0.045f, 0.07f, 0.05f);
        public Color industrialGround = new Color(0.075f, 0.07f, 0.065f);
        public Color countrysideGround = new Color(0.04f, 0.08f, 0.045f);

        [Header("Specials")]
        public Vector2Int tunnelEvery = new Vector2Int(16, 26);
        public Vector2Int tunnelLengthSegments = new Vector2Int(5, 9);
        public Vector2Int jumpEvery = new Vector2Int(24, 38);
        public int firstJumpSegment = 22;
        [Range(0f, 1f)] public float overpassChance = 0.09f;
        [Range(0f, 1f)] public float billboardChance = 0.2f;
        public int minSegmentsBetweenSpecials = 4;
        public int safeStartSegments = 8;

        [Header("References")]
        public PlayerCarController player;

        public District CurrentDistrict => district;

        private class Segment
        {
            public float z;
            public readonly List<GameObject> objects = new List<GameObject>(24);
        }

        private readonly Queue<Segment> active = new Queue<Segment>();
        private readonly Stack<Segment> spare = new Stack<Segment>();
        private float nextZ;
        private int segmentIndex;
        private int tunnelRemaining;
        private int sinceSpecial;
        private int toNextTunnel, toNextJump, districtLeft;
        private District district;
        private bool gapNext;
        private MaterialPropertyBlock mpb;

        private void OnEnable()
        {
            if (GameManager.Instance != null) GameManager.Instance.OriginShifted += OnOriginShifted;
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OriginShifted -= OnOriginShifted;
                GameManager.Instance.OriginShifted += OnOriginShifted;
            }
            var pool = ObjectPoolManager.Instance;
            if (pool != null)
            {
                int total = segmentsAhead + segmentsBehind + 2;
                pool.Prewarm(roadSegmentPrefab, total);
                pool.Prewarm(streetLightPrefab, total * 2);
                pool.Prewarm(buildingPrefab, total * 6);
                if (tunnelSegmentPrefab) pool.Prewarm(tunnelSegmentPrefab, tunnelLengthSegments.y + 1);
                if (housePrefab) pool.Prewarm(housePrefab, total * 4);
                if (treePrefab) pool.Prewarm(treePrefab, total * 10);
                if (warehousePrefab) pool.Prewarm(warehousePrefab, total * 2);
            }
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null) GameManager.Instance.OriginShifted -= OnOriginShifted;
        }

        private void OnOriginShifted(Vector3 offset)
        {
            nextZ += offset.z;
            foreach (var s in active) s.z += offset.z;
            RoadProfile.Shift(offset.z);
        }

        public void ResetRoad()
        {
            while (active.Count > 0) Recycle(active.Dequeue());
            RoadProfile.Clear();
            float pz = player != null ? player.transform.position.z : 0f;
            nextZ = Mathf.Floor(pz / segmentLength) * segmentLength - segmentsBehind * segmentLength;
            segmentIndex = 0;
            tunnelRemaining = 0;
            sinceSpecial = 0;
            gapNext = false;
            district = District.Downtown;
            districtLeft = firstDistrictLength + segmentsBehind;
            toNextTunnel = Random.Range(tunnelEvery.x, tunnelEvery.y + 1) + safeStartSegments;
            toNextJump = firstJumpSegment + segmentsBehind;
            Fill();
        }

        private void Update()
        {
            if (player == null) return;
            Fill();
            float pz = player.transform.position.z;
            while (active.Count > 0 && active.Peek().z + segmentLength < pz - segmentsBehind * segmentLength)
                Recycle(active.Dequeue());
            RoadProfile.Prune(pz - 150f);
        }

        private void Fill()
        {
            float pz = player != null ? player.transform.position.z : 0f;
            int guard = 0;
            while (nextZ < pz + segmentsAhead * segmentLength && guard++ < 64)
            {
                active.Enqueue(BuildSegment(nextZ));
                nextZ += segmentLength;
                segmentIndex++;
            }
        }

        private GameObject Spawn(GameObject prefab, Vector3 pos, Quaternion rot, Segment seg)
        {
            if (prefab == null) return null;
            var pool = ObjectPoolManager.Instance;
            var go = pool != null ? pool.Get(prefab, pos, rot, transform) : Instantiate(prefab, pos, rot, transform);
            seg.objects.Add(go);
            return go;
        }

        private void NextDistrict()
        {
            district = (District)(((int)district + 1) % 4);
            Vector2Int len;
            switch (district)
            {
                case District.Downtown: len = downtownLength; break;
                case District.Suburbs: len = suburbsLength; break;
                case District.Industrial: len = industrialLength; break;
                default: len = countrysideLength; break;
            }
            districtLeft = Random.Range(len.x, len.y + 1);
        }

        private Color GroundColor(District d)
        {
            switch (d)
            {
                case District.Suburbs: return suburbsGround;
                case District.Industrial: return industrialGround;
                case District.Countryside: return countrysideGround;
                default: return downtownGround;
            }
        }

        private void TintGround(GameObject road)
        {
            if (road == null) return;
            var info = road.GetComponent<RoadSegmentInfo>();
            if (info == null || info.ground == null) return;
            if (mpb == null) mpb = new MaterialPropertyBlock();
            Color c = GroundColor(district);
            foreach (var r in info.ground)
            {
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                MaterialUtil.SetColor(mpb, c);
                r.SetPropertyBlock(mpb);
            }
        }

        private Segment BuildSegment(float z)
        {
            var seg = spare.Count > 0 ? spare.Pop() : new Segment();
            seg.z = z;
            seg.objects.Clear();
            float mid = z + segmentLength * 0.5f;

            districtLeft--;
            if (districtLeft <= 0) NextDistrict();
            sinceSpecial++;
            toNextTunnel--;
            toNextJump--;
            bool canSpecial = segmentIndex > safeStartSegments && sinceSpecial > minSegmentsBetweenSpecials;

            // ---- second half of a jump: the gap over the canal and the landing ----
            if (gapNext)
            {
                gapNext = false;
                TintGround(Spawn(jumpGapPrefab, new Vector3(0f, 0f, z), Quaternion.identity, seg));
                sinceSpecial = 0;
                Scenery(seg, z, mid, true);
                return seg;
            }

            // ---- jump ramp ----
            if (tunnelRemaining <= 0 && toNextJump <= 0 && canSpecial && jumpRampPrefab != null && jumpGapPrefab != null)
            {
                TintGround(Spawn(jumpRampPrefab, new Vector3(0f, 0f, z), Quaternion.identity, seg));
                RoadProfile.AddJump(z + segmentLength - RoadProfile.RampLength);
                gapNext = true;
                toNextJump = Random.Range(jumpEvery.x, jumpEvery.y + 1);
                toNextTunnel = Mathf.Max(toNextTunnel, 4);
                sinceSpecial = 0;
                Scenery(seg, z, mid, true);
                return seg;
            }

            // ---- tunnels ----
            if (tunnelRemaining <= 0 && toNextTunnel <= 0 && canSpecial && tunnelSegmentPrefab != null && toNextJump > 3)
            {
                tunnelRemaining = Random.Range(tunnelLengthSegments.x, tunnelLengthSegments.y + 1);
                toNextTunnel = Random.Range(tunnelEvery.x, tunnelEvery.y + 1) + tunnelRemaining;
                toNextJump = Mathf.Max(toNextJump, tunnelRemaining + 4);
                if (tunnelPortalPrefab) Spawn(tunnelPortalPrefab, new Vector3(0f, 0f, z), Quaternion.identity, seg);
            }
            if (tunnelRemaining > 0)
            {
                TintGround(Spawn(roadSegmentPrefab, new Vector3(0f, 0f, z), Quaternion.identity, seg));
                Spawn(tunnelSegmentPrefab, new Vector3(0f, 0f, z), Quaternion.identity, seg);
                tunnelRemaining--;
                sinceSpecial = 0;
                if (tunnelRemaining == 0 && tunnelPortalPrefab)
                    Spawn(tunnelPortalPrefab, new Vector3(0f, 0f, z + segmentLength), Quaternion.Euler(0f, 180f, 0f), seg);
                return seg;
            }

            TintGround(Spawn(roadSegmentPrefab, new Vector3(0f, 0f, z), Quaternion.identity, seg));

            // ---- street lights (alternating sides; sparser in the countryside) ----
            if (district != District.Countryside || segmentIndex % 2 == 0)
            {
                int lampSide = (segmentIndex % 2 == 0) ? 1 : -1;
                for (int k = 0; k < 2; k++)
                {
                    int side = k == 0 ? lampSide : -lampSide;
                    float lz = z + (k == 0 ? 0.25f : 0.75f) * segmentLength;
                    Spawn(streetLightPrefab, new Vector3(side * lampX, 0f, lz), Quaternion.Euler(0f, side > 0 ? 0f : 180f, 0f), seg);
                }
            }

            // ---- overpass / billboard ----
            if (canSpecial && overpassPrefab != null && district != District.Countryside && Random.value < overpassChance)
            {
                Spawn(overpassPrefab, new Vector3(0f, 0f, mid), Quaternion.identity, seg);
                sinceSpecial = 0;
            }
            else if (billboardPrefab != null && Random.value < (district == District.Downtown ? billboardChance : billboardChance * 0.5f))
            {
                int side = Random.value < 0.5f ? -1 : 1;
                Spawn(billboardPrefab, new Vector3(side * 17.5f, 0f, mid), Quaternion.Euler(0f, side > 0 ? 0f : 180f, 0f), seg);
            }

            Scenery(seg, z, mid, false);
            return seg;
        }

        // ---------------- scenery per district ----------------

        private void Scenery(Segment seg, float z, float mid, bool jumpSection)
        {
            switch (district)
            {
                case District.Downtown: Downtown(seg, z, mid, jumpSection); break;
                case District.Suburbs: Suburbs(seg, z, mid, jumpSection); break;
                case District.Industrial: Industrial(seg, z, mid, jumpSection); break;
                default: Countryside(seg, z, mid, jumpSection); break;
            }
        }

        private void Downtown(Segment seg, float z, float mid, bool jumpSection)
        {
            if (buildingPrefab == null) return;
            for (int side = -1; side <= 1; side += 2)
            {
                float bz = z + Random.Range(0f, 8f);
                while (bz < z + segmentLength && !jumpSection)
                {
                    float w = Random.Range(buildingWidth.x, buildingWidth.y);
                    float d = Random.Range(buildingWidth.x, buildingWidth.y);
                    float h = Random.Range(nearHeight.x, nearHeight.y);
                    float x = side * (Random.Range(nearBuildingX.x, nearBuildingX.y) + w * 0.5f);
                    PlaceBuilding(new Vector3(x, 0f, bz + d * 0.5f), w, h, d, side, seg, neonChance);
                    bz += d + Random.Range(2f, 9f);
                }
                if (Random.value < 0.85f)
                {
                    float w = Random.Range(14f, 30f);
                    float d = Random.Range(14f, 30f);
                    float h = Random.Range(farHeight.x, farHeight.y);
                    float x = side * (Random.Range(farBuildingX.x, farBuildingX.y) + w * 0.5f);
                    PlaceBuilding(new Vector3(x, 0f, mid), w, h, d, side, seg, neonChance);
                }
            }
        }

        private void Suburbs(Segment seg, float z, float mid, bool jumpSection)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                // a row of houses with gardens
                float hz = z + Random.Range(1f, 6f);
                while (hz < z + segmentLength - 4f)
                {
                    if (!jumpSection && housePrefab != null && Random.value < 0.85f)
                    {
                        float x = side * Random.Range(24f, 30f);
                        var h = Spawn(housePrefab, new Vector3(x, 0f, hz + 5f), Quaternion.Euler(0f, side > 0 ? 90f : -90f, 0f), seg);
                        var hp = h != null ? h.GetComponent<HouseProp>() : null;
                        if (hp != null) hp.Randomize();
                    }
                    if (treePrefab != null && Random.value < 0.7f)
                        PlaceTree(new Vector3(side * Random.Range(18.5f, 21f), 0f, hz + Random.Range(0f, 10f)), seg, 0.8f);
                    hz += Random.Range(12f, 16f);
                }
                // second row further back: more houses, small apartment blocks, trees
                if (buildingPrefab != null && Random.value < 0.35f)
                {
                    float w = Random.Range(12f, 20f), d = Random.Range(10f, 16f), hgt = Random.Range(9f, 22f);
                    PlaceBuilding(new Vector3(side * (Random.Range(44f, 60f) + w * 0.5f), 0f, mid), w, hgt, d, side, seg, 0.1f);
                }
                else if (housePrefab != null)
                {
                    var h = Spawn(housePrefab, new Vector3(side * Random.Range(42f, 55f), 0f, z + Random.Range(5f, 35f)), Quaternion.Euler(0f, Random.Range(0, 4) * 90f, 0f), seg);
                    var hp = h != null ? h.GetComponent<HouseProp>() : null;
                    if (hp != null) hp.Randomize();
                }
                for (int i = 0; i < 3; i++)
                    PlaceTree(new Vector3(side * Random.Range(36f, 75f), 0f, z + Random.Range(0f, segmentLength)), seg, 1f);
            }
        }

        private void Industrial(Segment seg, float z, float mid, bool jumpSection)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                if (warehousePrefab != null && !jumpSection && Random.value < 0.9f)
                {
                    var w = Spawn(warehousePrefab, new Vector3(side * Random.Range(32f, 44f), 0f, mid + Random.Range(-6f, 6f)), Quaternion.Euler(0f, side > 0 ? 0f : 180f, 0f), seg);
                    var ip = w != null ? w.GetComponent<IndustrialProp>() : null;
                    if (ip != null) ip.Randomize();
                }
                if (warehousePrefab != null && Random.value < 0.6f)
                {
                    var w = Spawn(warehousePrefab, new Vector3(side * Random.Range(75f, 110f), 0f, z + Random.Range(0f, segmentLength)), Quaternion.Euler(0f, Random.value < 0.5f ? 0f : 180f, 0f), seg);
                    var ip = w != null ? w.GetComponent<IndustrialProp>() : null;
                    if (ip != null) ip.Randomize();
                }
                if (buildingPrefab != null && Random.value < 0.25f)
                {
                    float wdt = Random.Range(18f, 28f);
                    PlaceBuilding(new Vector3(side * (Random.Range(130f, 160f) + wdt * 0.5f), 0f, mid), wdt, Random.Range(25f, 50f), wdt, side, seg, 0.15f);
                }
            }
        }

        private void Countryside(Segment seg, float z, float mid, bool jumpSection)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                int trees = Random.Range(5, 10);
                for (int i = 0; i < trees; i++)
                {
                    float x = side * Random.Range(17.5f, 80f);
                    PlaceTree(new Vector3(x, 0f, z + Random.Range(0f, segmentLength)), seg, Random.Range(0.8f, 1.5f));
                }
                if (hillPrefab != null && Random.value < 0.45f)
                {
                    var h = Spawn(hillPrefab, new Vector3(side * Random.Range(95f, 150f), -1f, mid), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), seg);
                    if (h != null) h.transform.localScale = new Vector3(Random.Range(60f, 110f), Random.Range(14f, 34f), Random.Range(60f, 120f));
                }
                if (turbinePrefab != null && Random.value < 0.12f)
                    Spawn(turbinePrefab, new Vector3(side * Random.Range(80f, 130f), 0f, mid), Quaternion.Euler(0f, Random.Range(-30f, 30f), 0f), seg);
                if (housePrefab != null && !jumpSection && Random.value < 0.1f)
                {
                    var h = Spawn(housePrefab, new Vector3(side * Random.Range(40f, 60f), 0f, mid), Quaternion.Euler(0f, Random.Range(0, 4) * 90f, 0f), seg);
                    var hp = h != null ? h.GetComponent<HouseProp>() : null;
                    if (hp != null) hp.Randomize();
                }
            }
        }

        private void PlaceTree(Vector3 pos, Segment seg, float scale)
        {
            if (treePrefab == null) return;
            var t = Spawn(treePrefab, pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), seg);
            if (t == null) return;
            var tp = t.GetComponent<TreeProp>();
            if (tp != null) tp.Randomize(scale);
            else t.transform.localScale = Vector3.one * scale;
        }

        private void PlaceBuilding(Vector3 pos, float w, float h, float d, int side, Segment seg, float neon)
        {
            var go = Spawn(buildingPrefab, pos, Quaternion.identity, seg);
            if (go == null) return;
            var b = go.GetComponent<BuildingProp>();
            if (b != null) b.Setup(w, h, d, side, Random.value * 100f, neon);
            else go.transform.localScale = new Vector3(w, h, d);
        }

        private void Recycle(Segment seg)
        {
            var pool = ObjectPoolManager.Instance;
            foreach (var go in seg.objects)
            {
                if (go == null) continue;
                if (pool != null) pool.Release(go); else Destroy(go);
            }
            seg.objects.Clear();
            spare.Push(seg);
        }
    }
}
