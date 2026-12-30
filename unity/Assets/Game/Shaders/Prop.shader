Shader "Axe/Prop"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Colour", 2D) = "white" {}
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _RoughTex ("Rough", 2D) = "white" {}
        _Bump ("Normal strength", Float) = 1
        _Screen ("Screens give light (blue of Rough)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow dithercrossfade
        #pragma multi_compile_instancing
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap, _RoughTex;
        fixed4 _Color;
        half _Bump, _Screen;
        struct Input { float2 uv_MainTex; };
        void surf (Input i, inout SurfaceOutputStandard o)
        {
            fixed3 c = tex2D(_MainTex, i.uv_MainTex).rgb, r = tex2D(_RoughTex, i.uv_MainTex).rgb;
            half lit = saturate(_Screen) * r.b;
            o.Albedo = c * _Color.rgb * (1 - lit * .9);
            o.Emission = c * (r.b * _Screen);
            o.Normal = UnpackScaleNormal(tex2D(_BumpMap, i.uv_MainTex), _Bump);
            o.Smoothness = (1 - r.g) * .8;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
