using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// Pooled suburban house. Picks one of its variants (gable roof bungalow, two-storey, flat-roof
    /// villa), a wall and roof colour, a size and which windows are lit, every time it is reused.
    /// </summary>
    public class HouseProp : MonoBehaviour
    {
        public GameObject[] variants;
        public Renderer[] wallRenderers;
        public Renderer[] roofRenderers;
        public GameObject[] windowLights;
        public GameObject[] extras; // fences, cars, lamps (each randomly on/off)
        public Color[] wallColors =
        {
            new Color(0.62f, 0.58f, 0.52f), new Color(0.45f, 0.5f, 0.56f), new Color(0.7f, 0.64f, 0.5f),
            new Color(0.52f, 0.4f, 0.36f), new Color(0.75f, 0.75f, 0.72f), new Color(0.42f, 0.5f, 0.44f)
        };
        public Color[] roofColors =
        {
            new Color(0.32f, 0.12f, 0.1f), new Color(0.18f, 0.19f, 0.22f), new Color(0.3f, 0.22f, 0.16f), new Color(0.12f, 0.2f, 0.22f)
        };
        [Range(0f, 1f)] public float litChance = 0.55f;

        private MaterialPropertyBlock mpb;

        public void Randomize()
        {
            if (mpb == null) mpb = new MaterialPropertyBlock();
            int v = variants != null && variants.Length > 0 ? Random.Range(0, variants.Length) : -1;
            if (variants != null)
                for (int i = 0; i < variants.Length; i++)
                    if (variants[i]) variants[i].SetActive(i == v);
            Tint(wallRenderers, wallColors[Random.Range(0, wallColors.Length)]);
            Tint(roofRenderers, roofColors[Random.Range(0, roofColors.Length)]);
            if (windowLights != null)
                foreach (var w in windowLights) if (w) w.SetActive(Random.value < litChance);
            if (extras != null)
                foreach (var e in extras) if (e) e.SetActive(Random.value < 0.5f);
            float s = Random.Range(0.9f, 1.2f);
            transform.localScale = new Vector3(s * Random.Range(0.9f, 1.15f), s, s);
        }

        private void Tint(Renderer[] rs, Color c)
        {
            if (rs == null) return;
            foreach (var r in rs)
            {
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                MaterialUtil.SetColor(mpb, c);
                r.SetPropertyBlock(mpb);
            }
        }
    }
}
