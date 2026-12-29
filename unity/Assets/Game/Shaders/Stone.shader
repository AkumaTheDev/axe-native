// Old stone and old wood: moss from the forest floor grows where rain lies and where the ground is near.
Shader "Axe/Stone"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Colour", 2D) = "white" {}
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _RoughTex ("Shade, rough", 2D) = "white" {}
        _MossTex ("Moss", 2D) = "white" {}
        _Moss ("How much moss", Float) = 1
        _Low ("Where its ground is", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap, _RoughTex, _MossTex;
        fixed4 _Color;
        half _Moss;
        struct Input { float2 uv_MainTex; float3 worldPos; float3 worldNormal; float up; INTERNAL_DATA };
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.up = mul(unity_ObjectToWorld, v.vertex).y - mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).y;
        }
        void surf (Input i, inout SurfaceOutputStandard o)
        {
            half3 c = tex2D(_MainTex, i.uv_MainTex).rgb * _Color.rgb, r = tex2D(_RoughTex, i.uv_MainTex).rgb;
            half3 bump = UnpackScaleNormal(tex2D(_BumpMap, i.uv_MainTex), 1.3);
            half3 n = WorldNormalVector(i, bump);
            float3 p = i.worldPos;
            half blot = tex2D(_MossTex, p.xz * .06 + p.y * .11).g + tex2D(_MossTex, float2(p.x + p.z, p.y) * .21).g;
            half damp = saturate(1 - i.up / 1.7), lie = smoothstep(.35, .85, n.y);
            half k = saturate((lie * 1.15 + damp * .75 + blot * 1.5 - 1.28 - dot(c, .333) * .8) * 2.4) * _Moss;
            half3 side = abs(n) + .001;
            half3 m = side.y > max(side.x, side.z) ? tex2D(_MossTex, p.xz * .55).rgb : tex2D(_MossTex, float2(side.x > side.z ? p.z : p.x, p.y) * .55).rgb;
            c *= lerp(1, .62, damp * damp);
            o.Albedo = lerp(c, m * half3(.72, .92, .48), k) * lerp(1, r.r, .75);
            o.Normal = normalize(lerp(bump, half3(0, 0, 1), k * .55));
            o.Smoothness = (1 - r.g) * .55 * (1 - k) + damp * .12;
            o.Occlusion = r.r;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
