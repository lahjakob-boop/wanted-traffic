// Night-city building facade with procedurally lit windows (no textures).
// Window grid is in object-relative world units, so scaled/pooled buildings keep correct window sizes.
Shader "HighwayRacer/Building"
{
    Properties
    {
        _BaseColor ("Facade", Color) = (0.06,0.065,0.08,1)
        _RoofColor ("Roof", Color) = (0.03,0.03,0.04,1)
        _WindowDark ("Window Off", Color) = (0.02,0.025,0.035,1)
        _WindowColorA ("Window Warm", Color) = (1,0.72,0.38,1)
        _WindowColorB ("Window Cool", Color) = (0.55,0.75,1,1)
        _WindowIntensity ("Window Intensity", Float) = 1.4
        _CellSize ("Cell Size (w,h)", Vector) = (2.6, 3.4, 0, 0)
        _LitRatio ("Lit Ratio", Range(0,1)) = 0.35
        _Seed ("Seed", Float) = 0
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

            fixed4 _BaseColor, _RoofColor, _WindowDark, _WindowColorA, _WindowColorB;
            half _WindowIntensity;
            float4 _CellSize;
            half _LitRatio;
            float _Seed;
            half _FogInfluence;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float3 rel : TEXCOORD0; float3 n : TEXCOORD1; UNITY_FOG_COORDS(2) };

            float hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                float3 origin = float3(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13, unity_ObjectToWorld._m23);
                o.rel = wp - origin;
                o.n = UnityObjectToWorldNormal(v.normal);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n);
                fixed4 col;
                if (abs(n.y) > 0.5)
                {
                    col = _RoofColor;
                }
                else
                {
                    bool xFace = abs(n.x) > abs(n.z);
                    float u = xFace ? i.rel.z : i.rel.x;
                    float2 coord = float2(u, i.rel.y) / _CellSize.xy;
                    float2 cell = floor(coord);
                    float2 f = frac(coord);
                    float win = step(0.16, f.x) * step(f.x, 0.84) * step(0.24, f.y) * step(f.y, 0.80);
                    float faceId = xFace ? (n.x > 0 ? 1.0 : 2.0) : (n.z > 0 ? 3.0 : 4.0);
                    float seed = _Seed + faceId * 17.31;
                    float h = hash(cell + seed);
                    float floorBand = hash(float2(cell.y, seed * 0.37));
                    float lit = step(h, _LitRatio * lerp(0.4, 1.6, floorBand));
                    float tone = hash(cell * 1.7 + seed + 3.1);
                    fixed4 lightCol = lerp(_WindowColorA, _WindowColorB, step(0.72, tone)) * _WindowIntensity * lerp(0.6, 1.0, frac(tone * 7.3));
                    fixed4 windowCol = lerp(_WindowDark, lightCol, lit);
                    float shade = lerp(0.55, 1.0, saturate(i.rel.y / 40.0));
                    col = lerp(_BaseColor * shade, windowCol, win);
                }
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
