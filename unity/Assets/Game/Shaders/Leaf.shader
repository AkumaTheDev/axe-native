Shader "Axe/Leaf"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Colour", 2D) = "white" {}
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _Cutoff ("Cutoff", Range(0,1)) = .4
        _Wind ("Wind", Float) = .03
        _Glow ("Light through leaves", Float) = .55
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Leaf vertex:vert addshadow alphatest:_Cutoff
        #pragma multi_compile_instancing
        #pragma target 3.0
        #include "Stir.cginc"
        sampler2D _MainTex, _BumpMap;
        fixed4 _Color;
        half _Wind, _Glow;
        struct Input { float2 uv_MainTex; float3 worldPos; float face : VFACE; };
        half4 LightingLeaf (SurfaceOutput s, half3 l, half3 v, half atten)
        {
            half d = saturate(dot(s.Normal, l) * .75 + .25);
            half through = pow(saturate(dot(v, -l)), 3) * _Glow + saturate(-dot(s.Normal, l)) * _Glow * .6;
            half4 c;
            c.rgb = s.Albedo * _LightColor0.rgb * atten * (d + through * half3(1.1, 1.2, .6));
            c.a = s.Alpha;
            return c;
        }
        void vert (inout appdata_full v)
        {
            float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
            float up = saturate((w.y - mul(unity_ObjectToWorld, float4(0,0,0,1)).y) * .8);
            w.xz += float2(sin(_Time.y * 1.7 + w.x * 1.3 + w.z), cos(_Time.y * 1.3 + w.z * 1.7)) * _Wind * up;
            float3 root = mul(unity_ObjectToWorld, float4(0,0,0,1)).xyz;
            StirLow(w, root, lerp(root.xz, w.xz, .65), 1);
            v.vertex.xyz = mul(unity_WorldToObject, float4(w, 1)).xyz;
        }
        void surf (Input i, inout SurfaceOutput o)
        {
            fixed4 c = tex2D(_MainTex, i.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            // right before the lens a leaf thins out and is gone before the lens can cut into it
            o.Alpha = c.a * saturate((distance(_WorldSpaceCameraPos, i.worldPos) - .35) * 4);
            o.Normal = UnpackNormal(tex2D(_BumpMap, i.uv_MainTex)) * half3(1, 1, i.face > 0 ? 1 : -1);
        }
        ENDCG
    }
    FallBack "Transparent/Cutout/VertexLit"
}
