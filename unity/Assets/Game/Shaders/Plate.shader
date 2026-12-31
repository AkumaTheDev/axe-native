// A number plate: letters under clear plastic, on a sheet that throws light back.
Shader "Axe/Plate"
{
    Properties { _MainTex ("Plate", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard nolightmap nodynlightmap nodirlightmap
        #pragma target 3.0
        sampler2D _MainTex;
        struct Input { float2 uv_MainTex; };
        void surf (Input i, inout SurfaceOutputStandard o)
        {
            half3 c = tex2D(_MainTex, i.uv_MainTex).rgb;
            o.Albedo = c * .85;
            o.Emission = c * .05;
            o.Smoothness = .72;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
