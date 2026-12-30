// Fir boughs: real photographed needles on bent sheets. Vertex colour: r how much light reaches here, g how far it sways.
Shader "Axe/Fir"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Colour", 2D) = "white" {}
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _Cutoff ("Cutoff", Range(0,1)) = .35
        _Glow ("Light through needles", Float) = .7
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        AlphaToMask On
        CGPROGRAM
        #pragma surface surf Needle vertex:vert addshadow dithercrossfade
        #pragma multi_compile_instancing
        #pragma target 3.0
        #include "Stir.cginc"
        sampler2D _MainTex, _BumpMap;
        fixed4 _Color;
        half _Glow, _Cutoff;
        struct Input { float2 uv_MainTex; fixed4 color : COLOR; };
        half4 LightingNeedle (SurfaceOutput s, half3 l, half3 v, half atten)
        {
            half d = saturate(dot(s.Normal, l) * .7 + .3);
            half through = (pow(saturate(dot(v, -l)), 4) * 1.4 + saturate(-dot(s.Normal, l)) * .35) * _Glow * s.Gloss;
            half4 c;
            c.rgb = _LightColor0.rgb * atten * (s.Albedo * d + s.Albedo * through * half3(1.15, 1.15, .62));
            c.a = s.Alpha;
            return c;
        }
        void vert (inout appdata_full v)
        {
            float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
            float t = _Time.y, p = v.color.b * 9 + w.x * .35 + w.z * .27;
            float gust = .6 + .4 * sin(t * .43 + w.x * .12 + w.z * .09);
            float3 sway = float3(sin(t * 1.15 + p), sin(t * 1.7 + p * 1.7) * .55, cos(t * .95 + p * 1.3)) * (.16 * gust);
            sway += float3(sin(t * 5.3 + p * 7), sin(t * 6.1 + p * 5), cos(t * 4.9 + p * 6)) * .012;
            w += sway * v.color.g;
            // the needles near the trunk cannot give way
            StirHigh(w, saturate(v.color.g * 3));
            v.vertex.xyz = mul(unity_WorldToObject, float4(w, 1)).xyz;
        }
        void surf (Input i, inout SurfaceOutput o)
        {
            fixed4 c = tex2D(_MainTex, i.uv_MainTex);
            half a = saturate((c.a - _Cutoff) / max(fwidth(c.a), .0001) + .5);
            clip(a - .08);
            half ao = i.color.r;
            o.Albedo = c.rgb * _Color.rgb * (.28 + .72 * ao);
            o.Gloss = ao;
            o.Alpha = a;
            o.Normal = UnpackNormal(tex2D(_BumpMap, i.uv_MainTex));
        }
        ENDCG
    }
    FallBack "Transparent/Cutout/VertexLit"
}
