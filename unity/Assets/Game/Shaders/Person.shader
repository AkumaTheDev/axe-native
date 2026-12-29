// A person's clothes and skin, and how they go when they are gone: dissolved dot by dot, without any sorting (00's dead)
Shader "Axe/Person"
{
    Properties { _MainTex ("Picture", 2D) = "white" {} _Gone ("Gone", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard addshadow
        #pragma target 3.0
        sampler2D _MainTex;
        half _Gone;
        struct Input { float2 uv_MainTex; float4 screenPos; };
        void surf (Input i, inout SurfaceOutputStandard o)
        {
            float2 p = floor(i.screenPos.xy / max(i.screenPos.w, 1e-4) * _ScreenParams.xy);
            clip(frac(52.9829189 * frac(dot(p, float2(.06711056, .00583715)))) * .998 + .001 - _Gone);
            o.Albedo = tex2D(_MainTex, i.uv_MainTex).rgb;
            // white cloth stays white indoors
            o.Emission = o.Albedo * .14;
            o.Smoothness = .22;
        }
        ENDCG
    }
}
