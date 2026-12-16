using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// A pooled city building: a scalable block (window shader) plus optional neon strips and a roof light.
    /// RoadGenerator calls Setup with a random size every time it is reused.
    /// </summary>
    public class BuildingProp : MonoBehaviour
    {
        public Transform block;
        public Renderer blockRenderer;
        public Transform[] neonStrips;
        public Transform roofBeacon;
        public Transform sign;

        private MaterialPropertyBlock mpb;

        public void Setup(float width, float height, float depth, int side, float seed, float neonChance)
        {
            if (mpb == null) mpb = new MaterialPropertyBlock();
            if (block) block.localScale = new Vector3(width, height, depth);
            if (blockRenderer)
            {
                blockRenderer.GetPropertyBlock(mpb);
                mpb.SetFloat(MaterialUtil.SeedId, seed);
                blockRenderer.SetPropertyBlock(mpb);
            }

            // side = +1 building is on the right of the road, so its road-facing wall is at -x
            float faceX = -side * (width * 0.5f + 0.05f);
            if (neonStrips != null)
            {
                for (int i = 0; i < neonStrips.Length; i++)
                {
                    var s = neonStrips[i];
                    if (s == null) continue;
                    bool on = Random.value < neonChance;
                    s.gameObject.SetActive(on);
                    if (!on) continue;
                    bool vertical = (i % 2) == 0;
                    if (vertical)
                    {
                        float h = height * Random.Range(0.3f, 0.8f);
                        s.localScale = new Vector3(0.12f, h, 0.35f);
                        s.localPosition = new Vector3(faceX, height - h * 0.5f - Random.Range(0f, height * 0.15f), Random.Range(-depth * 0.4f, depth * 0.4f));
                    }
                    else
                    {
                        s.localScale = new Vector3(0.12f, 0.35f, depth * Random.Range(0.5f, 0.95f));
                        s.localPosition = new Vector3(faceX, Random.Range(height * 0.25f, height * 0.95f), 0f);
                    }
                }
            }
            if (roofBeacon)
            {
                bool on = height > 60f;
                roofBeacon.gameObject.SetActive(on);
                roofBeacon.localPosition = new Vector3(0f, height + 0.6f, 0f);
            }
            if (sign)
            {
                bool on = Random.value < neonChance * 0.6f && height > 25f;
                sign.gameObject.SetActive(on);
                if (on)
                {
                    float w = Mathf.Min(depth * 0.8f, Random.Range(6f, 12f));
                    sign.localScale = new Vector3(0.2f, w * Random.Range(0.25f, 0.45f), w);
                    sign.localPosition = new Vector3(faceX - side * 0.2f, Random.Range(height * 0.5f, height * 0.85f), 0f);
                }
            }
        }
    }
}
