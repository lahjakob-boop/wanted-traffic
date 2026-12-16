// Soft additive glow (light pools on the asphalt, halos around lamps, tail light glows, pickup glows).
// Radial falloff from the quad centre; _Stretch > 0 turns it into a horizontal beam.
Shader "HighwayRacer/GlowAdditive"
{
    Properties
    {
        _Color ("Color", Color) = (1,0.8,0.5,1)
        _Intensity ("Intensity", Float) = 1
        _Falloff ("Falloff", Range(0.5, 8)) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            fixed4 _Color;
            half _Intensity;
            half _Falloff;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; UNITY_FOG_COORDS(1) };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float d = saturate(1.0 - length(i.uv - 0.5) * 2.0);
                float a = pow(d, _Falloff);
                fixed4 col = _Color * (_Intensity * a);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, col, fixed4(0,0,0,0));
                return col;
            }
            ENDCG
        }
    }
    Fallback Off
}
