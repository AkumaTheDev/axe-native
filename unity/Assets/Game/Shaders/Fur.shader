// The white tiger's coat: its picture made as light as a white tiger is, a soft shine along the edge as short hair has, and wet eyes
Shader "Axe/Fur"
{
    Properties { _MainTex ("Picture", 2D) = "white" {} _BumpMap ("Hair", 2D) = "bump" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard addshadow
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap;
        struct Input { float2 uv_MainTex; float3 viewDir; };
        void surf (Input i, inout SurfaceOutputStandard o)
        {
            float2 uv = i.uv_MainTex;
            half3 c = tex2D(_MainTex, uv).rgb;
            half light = dot(c, half3(.3, .59, .11));
            // grey hair becomes white, the stripes stay black
            c *= lerp(.8, 1.55, smoothstep(.06, .4, light));
            o.Albedo = min(c, .92);
            o.Normal = UnpackNormal(tex2D(_BumpMap, uv));
            half eye = step(.88, uv.x) * step(.19, uv.y) * step(uv.y, .295);
            half edge = 1 - saturate(dot(normalize(i.viewDir), o.Normal));
            o.Emission = o.Albedo * (.05 + .22 * edge * edge * edge) + eye * c * .25;
            o.Smoothness = lerp(.16, .9, eye);
        }
        ENDCG
    }
}
