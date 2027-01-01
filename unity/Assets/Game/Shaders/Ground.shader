// Forest floor: mossy ground and fallen needles mixed in soft patches, two sizes of the same picture so it never repeats.
// Vertex colour: r light under trees and rocks, g how much litter lies here, b the light of mushrooms close by, a its colour.
Shader "Axe/Ground"
{
    Properties
    {
        _MainTex ("Moss", 2D) = "white" {}
        [Normal] _BumpMap ("Moss normal", 2D) = "bump" {}
        _RoughTex ("Rough", 2D) = "white" {}
        _LitterTex ("Litter", 2D) = "white" {}
        [Normal] _LitterBump ("Litter normal", 2D) = "bump" {}
        _Moss ("Moss tint", Color) = (1,1,1,1)
        _Litter ("Litter tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        // (after what grows on it: most of it lies hidden under that, and what is hidden need not be worked out)
        Tags { "RenderType"="Opaque" "Queue"="AlphaTest+5" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap, _RoughTex, _LitterTex, _LitterBump;
        fixed4 _Moss, _Litter;
        struct Input { float2 uv_MainTex; float4 color : COLOR; };
        void surf (Input i, inout SurfaceOutputStandard o)
        {
            float2 u = i.uv_MainTex, far = float2(u.y, -u.x) * .23 + .37;
            half3 a = tex2D(_MainTex, u).rgb, big = tex2D(_MainTex, far).rgb;
            half3 b = tex2D(_LitterTex, u * 1.25 + .2).rgb;
            half high = dot(a, half3(.3, .5, .2));
            half k = saturate((i.color.g - .5) * 3 + .5 + (dot(b, .333) - high) * 1.6);
            half3 c = lerp(a * _Moss.rgb, b * _Litter.rgb, k);
            c *= lerp(.72, 1.3, saturate(dot(big, .333) * 2.4));
            o.Albedo = c * i.color.r;
            o.Normal = normalize(lerp(UnpackScaleNormal(tex2D(_BumpMap, u), 1.35), UnpackScaleNormal(tex2D(_LitterBump, u * 1.25 + .2), 1.2), k));
            o.Smoothness = (1 - tex2D(_RoughTex, u).g) * .55 * (1 - k * .5);
            o.Occlusion = i.color.r;
            // the glow lies on what stands up and leaves the hollows dark
            half3 hue = saturate(abs(frac(i.color.a + half3(1, .6667, .3333)) * 6 - 3) - 1);
            half beat = .85 + .15 * sin(_Time.y * 1.1 + i.color.a * 20);
            o.Emission = lerp(half3(.6, .6, .6), hue, .75) * (i.color.b * beat) * (.02 + dot(c, half3(.6, .9, .6)) * 1.5);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
