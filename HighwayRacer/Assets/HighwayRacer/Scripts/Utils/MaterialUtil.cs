using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// Helpers that work for both the Built-in pipeline (Standard: _Color) and URP (Lit: _BaseColor).
    /// </summary>
    public static class MaterialUtil
    {
        public static readonly int ColorId = Shader.PropertyToID("_Color");
        public static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        public static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        public static readonly int SeedId = Shader.PropertyToID("_Seed");
        public static readonly int IntensityId = Shader.PropertyToID("_Intensity");

        public static void SetColor(MaterialPropertyBlock mpb, Color c)
        {
            mpb.SetColor(ColorId, c);
            mpb.SetColor(BaseColorId, c);
        }

        public static void SetColor(Material m, Color c)
        {
            if (m == null) return;
            if (m.HasProperty(BaseColorId)) m.SetColor(BaseColorId, c);
            if (m.HasProperty(ColorId)) m.SetColor(ColorId, c);
        }

        public static Color GetColor(Material m)
        {
            if (m == null) return Color.white;
            if (m.HasProperty(BaseColorId)) return m.GetColor(BaseColorId);
            if (m.HasProperty(ColorId)) return m.GetColor(ColorId);
            return Color.white;
        }
    }

    public static class RigidbodyCompat
    {
        public static Vector3 GetVelocity(this Rigidbody rb)
        {
#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity;
#else
            return rb.velocity;
#endif
        }

        public static void SetVelocity(this Rigidbody rb, Vector3 v)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = v;
#else
            rb.velocity = v;
#endif
        }
    }
}
