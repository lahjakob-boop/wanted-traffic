using UnityEngine;

namespace HighwayRacer
{
    /// <summary>Pooled low-poly tree: picks a variant (pine, tall pine, round tree, bush) and a size.</summary>
    public class TreeProp : MonoBehaviour
    {
        public GameObject[] variants;
        public Renderer[] foliage;
        public Color[] foliageColors =
        {
            new Color(0.1f, 0.24f, 0.13f), new Color(0.13f, 0.28f, 0.12f), new Color(0.08f, 0.2f, 0.15f), new Color(0.18f, 0.27f, 0.1f)
        };

        private MaterialPropertyBlock mpb;

        public void Randomize(float scale)
        {
            if (mpb == null) mpb = new MaterialPropertyBlock();
            int v = variants != null && variants.Length > 0 ? Random.Range(0, variants.Length) : -1;
            if (variants != null)
                for (int i = 0; i < variants.Length; i++)
                    if (variants[i]) variants[i].SetActive(i == v);
            Color c = foliageColors[Random.Range(0, foliageColors.Length)];
            if (foliage != null)
                foreach (var r in foliage)
                {
                    if (r == null) continue;
                    r.GetPropertyBlock(mpb);
                    MaterialUtil.SetColor(mpb, c);
                    r.SetPropertyBlock(mpb);
                }
            float s = scale * Random.Range(0.75f, 1.3f);
            transform.localScale = new Vector3(s, s * Random.Range(0.9f, 1.25f), s);
        }
    }
}
