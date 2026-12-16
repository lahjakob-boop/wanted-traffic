// Unlit colour with optional fake lighting and fog. Works in the Built-in pipeline and in URP.
Shader "HighwayRacer/UnlitFog"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Intensity ("Intensity", Float) = 1
        _Shade ("Fake Shading", Range(0,1)) = 0
        _FogInfluence ("Fog Influence", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            fixed4 _Color;
            half _Intensity;
            half _Shade;
            half _FogInfluence;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; UNITY_FOG_COORDS(1) };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.n = UnityObjectToWorldNormal(v.normal);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n);
                float l = saturate(dot(n, normalize(float3(0.35, 0.8, -0.45)))) * 0.6 + 0.4;
                fixed4 col = _Color * _Intensity;
                col.rgb *= lerp(1.0, l, _Shade);
                fixed4 fogged = col;
                UNITY_APPLY_FOG(i.fogCoord, fogged);
                col.rgb = lerp(col.rgb, fogged.rgb, _FogInfluence);
                col.a = 1;
                return col;
            }
            ENDCG
        }
    }
    Fallback Off
}
