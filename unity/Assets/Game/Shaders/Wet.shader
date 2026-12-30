// Wet paint lying on things. Picture: rg the slope of the paint, b how thick, a its outline.
Shader "Axe/Wet"
{
    Properties
    {
        _MainTex ("Splats", 2D) = "black" {}
        _Color ("Paint", Color) = (1,.04,.3,1)
        [HideInInspector] _Own ("", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest+20" "IgnoreProjector"="True" }
        Offset -2, -2
        AlphaToMask On
        ZWrite Off
        CGPROGRAM
        #pragma surface surf Standard
        #pragma target 3.0
        sampler2D _MainTex;
        half4 _Color;
        struct Input { float2 uv_MainTex; float2 uv2_Own; };
        void surf (Input i, inout SurfaceOutputStandard o)
        {
            // on skin the sheet is as large as its triangles: past the picture's edge there is no paint
            clip(min(min(i.uv2_Own.x, 1 - i.uv2_Own.x), min(i.uv2_Own.y, 1 - i.uv2_Own.y)) + 1e-4);
            half4 t = tex2D(_MainTex, i.uv_MainTex);
            half a = saturate((t.a - .5) / max(fwidth(t.a), .0001) + .5);
            clip(a - .05);
            half3 n = half3((t.rg * 2 - 1) * .55, 0);
            n.z = sqrt(saturate(1 - dot(n.xy, n.xy)));
            o.Albedo = _Color.rgb * (.82 + .18 * t.b);
            o.Emission = _Color.rgb * .1;
            o.Normal = n;
            o.Smoothness = .8;
            o.Occlusion = .7;
            o.Alpha = a;
        }
        ENDCG
    }
}
