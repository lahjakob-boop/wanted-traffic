using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// Pooled industrial building: a warehouse hall of random size, optionally with a chimney (red beacon),
    /// storage tanks and lit loading docks. Faces the road along local -X.
    /// </summary>
    public class IndustrialProp : MonoBehaviour
    {
        public Transform hall;
        public Renderer hallRenderer;
        public Transform roofLights;
        public Transform dockLights;
        public GameObject chimney;
        public GameObject tanks;
        public Color[] hallColors =
        {
            new Color(0.32f, 0.34f, 0.36f), new Color(0.4f, 0.36f, 0.3f), new Color(0.22f, 0.3f, 0.36f), new Color(0.36f, 0.24f, 0.2f)
        };

        private MaterialPropertyBlock mpb;

        public void Randomize()
        {
            if (mpb == null) mpb = new MaterialPropertyBlock();
            float w = Random.Range(16f, 30f);   // along X (away from road)
            float h = Random.Range(7f, 13f);
            float d = Random.Range(22f, 36f);   // along Z (road direction)
            if (hall) hall.localScale = new Vector3(w, h, d);
            if (hallRenderer)
            {
                hallRenderer.GetPropertyBlock(mpb);
                MaterialUtil.SetColor(mpb, hallColors[Random.Range(0, hallColors.Length)]);
                hallRenderer.SetPropertyBlock(mpb);
            }
            if (roofLights)
            {
                roofLights.localPosition = new Vector3(0f, h + 0.05f, 0f);
                roofLights.localScale = new Vector3(w * 0.7f, 1f, d * 0.8f);
            }
            if (dockLights)
            {
                dockLights.localPosition = new Vector3(-w * 0.5f - 0.05f, 0f, 0f);
                dockLights.gameObject.SetActive(Random.value < 0.75f);
            }
            if (chimney)
            {
                bool on = Random.value < 0.55f;
                chimney.SetActive(on);
                if (on) chimney.transform.localPosition = new Vector3(Random.Range(-w * 0.2f, w * 0.4f), 0f, Random.Range(-d * 0.3f, d * 0.3f));
            }
            if (tanks)
            {
                bool on = Random.value < 0.4f;
                tanks.SetActive(on);
                if (on) tanks.transform.localPosition = new Vector3(w * 0.5f + 6f, 0f, Random.Range(-d * 0.3f, d * 0.3f));
            }
        }
    }
}
