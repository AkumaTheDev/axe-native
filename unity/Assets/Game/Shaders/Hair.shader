// The moving hair pattern: slides and spins at the speeds saved in SchizoAxe's VRM file.
Shader "Axe/Hair"
{
    Properties
    {
        _MainTex ("Pattern", 2D) = "white" {}
        _Scroll ("Slide per second (xy), turns per second (z)", Vector) = (.0618,-.0618,.03,0)
        _Smooth ("Smoothness", Float) = .55
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _MainTex;
        float4 _Scroll;
        half _Smooth;
        struct Input { float2 uv_MainTex; float face : VFACE; };
        void surf (Input i, inout SurfaceOutputStandard o)
        {
            float2 uv = i.uv_MainTex + frac(_Scroll.xy * _Time.y) - .5;
            float s, c;
            sincos(frac(_Scroll.z * _Time.y) * 6.2831853, s, c);
            uv = float2(c * uv.x - s * uv.y, s * uv.x + c * uv.y) + .5;
            fixed3 k = tex2D(_MainTex, uv).rgb;
            o.Albedo = k;
            o.Emission = k * .12;
            o.Smoothness = _Smooth;
            o.Normal = half3(0, 0, i.face > 0 ? 1 : -1);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
