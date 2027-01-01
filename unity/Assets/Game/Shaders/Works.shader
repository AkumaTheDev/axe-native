// The motorway's furniture: shuttered concrete with every hole of its mould (Poly Haven, CC0) and rain marks, zinc with its flowers, and painted
// things. One surface for all (blender/motorway.py): in the corners' colour the shade of the place, and which of them a face is made of.
Shader "Axe/Works"
{
    Properties
    {
        _MainTex ("Concrete", 2D) = "gray" {}
        [Normal] _BumpMap ("Its mould", 2D) = "bump" {}
        _RoughTex ("Rough", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow dithercrossfade
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap, _RoughTex;
        struct Input { float2 uv_MainTex; float4 color : COLOR; float3 worldPos; };
        void surf (Input i, inout SurfaceOutputStandard o)
        {
            // 0 concrete, 1 zinc, 2 paint, 3 black, 4 orange, 5 white, 6 a lamp, 7 red
            half id = floor(i.color.g * 8);
            half shade = i.color.r, stone = step(id, .5), zinc = step(.5, id) * step(id, 1.5);
            float2 uv = i.uv_MainTex;
            half3 c = tex2D(_MainTex, uv).rgb;
            half grey = dot(c, half3(.3, .59, .11));
            half blot = tex2D(_RoughTex, i.worldPos.xz * .021 + i.worldPos.y * .013).g, run = tex2D(_RoughTex, float2((i.worldPos.x + i.worldPos.z) * .37, i.worldPos.y * .02)).g;
            // rain runs down it and leaves its marks; under edges it stays dark
            half3 con = lerp(grey.xxx, c, .42) * 1.62 * (.80 + .42 * blot) * (1 - .30 * saturate((run - .52) * 4));
            half flower = tex2D(_RoughTex, uv * .9).g, big = tex2D(_RoughTex, uv * .13 + .4).g;
            half3 zn = half3(.43, .45, .46) * (.72 + .36 * flower + .22 * big);
            half3 p = id < 2.5 ? half3(.30, .32, .33) : id < 3.5 ? half3(.014, .014, .016) : id < 4.5 ? half3(.72, .15, .012) : id < 5.5 ? half3(.66, .66, .63) : id < 6.5 ? half3(.60, .24, .02) : half3(.52, .012, .01);
            o.Albedo = (stone * con + zinc * zn + (1 - stone - zinc) * p) * lerp(.35, 1, shade);
            half3 n = UnpackNormal(tex2D(_BumpMap, uv));
            o.Normal = normalize(half3(n.xy * stone * 1.1, 1));
            o.Metallic = zinc * .55;
            o.Smoothness = stone * (1 - tex2D(_RoughTex, uv).g) * .35 + zinc * (.34 + .22 * flower) + (1 - stone - zinc) * .46;
            o.Occlusion = shade;
            o.Emission = step(5.5, id) * step(id, 6.5) * half3(.5, .19, .01);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
