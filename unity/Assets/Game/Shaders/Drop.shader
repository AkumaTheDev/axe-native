// Balls and flying droplets.
Shader "Axe/Drop"
{
    Properties { _Color ("Paint", Color) = (1,.04,.3,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard
        #pragma target 3.0
        half4 _Color;
        struct Input { float3 viewDir; };
        void surf (Input i, inout SurfaceOutputStandard o) { o.Albedo = _Color.rgb; o.Emission = _Color.rgb * .12; o.Smoothness = .85; }
        ENDCG
    }
}
