// Bark, as Prop.shader, with the notches of the axe cut out of it.
Shader "Axe/Bark"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Colour", 2D) = "white" {}
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _RoughTex ("Rough", 2D) = "white" {}
        _Bump ("Normal strength", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow dithercrossfade vertex:vert
        #pragma multi_compile_instancing
        #pragma target 3.0
        #include "Notch.cginc"
        sampler2D _MainTex, _BumpMap, _RoughTex;
        fixed4 _Color;
        half _Bump;
        struct Input { float2 uv_MainTex; float3 own; };
        void vert (inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.own = v.vertex.xyz; }
        void surf (Input i, inout SurfaceOutputStandard o)
        {
            fixed3 c = tex2D(_MainTex, i.uv_MainTex).rgb, r = tex2D(_RoughTex, i.uv_MainTex).rgb;
            // the bark tears a little past the cut
            float gone = Gone(i.own) + (c.g - .3) * .02;
            clip(-gone);
            o.Albedo = lerp(c * _Color.rgb, half3(.55, .38, .22), saturate(1 + gone / .007) * .8);
            o.Normal = UnpackScaleNormal(tex2D(_BumpMap, i.uv_MainTex), _Bump);
            o.Smoothness = (1 - r.g) * .8;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
