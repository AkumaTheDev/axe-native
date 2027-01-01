// The motorway's furniture: shuttered concrete with every hole of its mould (Poly Haven, CC0) and rain marks, zinc with its flowers, and painted
// things. One surface for all (blender/motorway.py): in the corners' colour the shade of the place, and which of them a face is made of.
Shader "Axe/Works"
{
    Properties
    {
        _MainTex ("Concrete", 2D) = "gray" {}
        [Normal] _BumpMap ("Its mould", 2D) = "bump" {}
        _RoughTex ("Rough", 2D) = "gray" {}
        _Signs ("The signs", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow dithercrossfade
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap, _RoughTex, _Signs;
        struct Input { float2 uv_MainTex; float4 color : COLOR; float3 worldPos; };
        void surf (Input i, inout SurfaceOutputStandard o)
        {
            // 0 concrete, 1 zinc, 2 paint, 3 black, 4 orange, 5 white, 6 a lamp, 7 red, 8 a sign, 9 a lit one, 10 the board behind
            float id = floor(i.color.g * 16);
            float shade = i.color.r, stone = step(id, .5), zinc = step(.5, id) * step(id, 1.5);
            float2 uv = i.uv_MainTex;
            float3 c = tex2D(_MainTex, uv).rgb;
            float grey = dot(c, float3(.3, .59, .11));
            float blot = tex2D(_RoughTex, i.worldPos.xz * .021 + i.worldPos.y * .013).g, run = tex2D(_RoughTex, float2((i.worldPos.x + i.worldPos.z) * .37, i.worldPos.y * .02)).g;
            // rain runs down it and leaves its marks; under edges it stays dark
            float3 con = lerp(grey.xxx, c, .25) * float3(1.02, 1, .955) * 1.75 * (.80 + .42 * blot) * (1 - .30 * saturate((run - .52) * 4));
            float flower = tex2D(_RoughTex, uv * .9).g, big = tex2D(_RoughTex, uv * .13 + .4).g;
            float3 zn = float3(.43, .45, .46) * (.72 + .36 * flower + .22 * big);
            float3 p = id < 2.5 ? float3(.30, .32, .33) : id < 3.5 ? float3(.014, .014, .016) : id < 4.5 ? float3(.72, .15, .012) : id < 5.5 ? float3(.66, .66, .63) : id < 6.5 ? float3(.60, .24, .02) : id < 7.5 ? float3(.52, .012, .01) : float3(.29, .34, .315);
            float sign = step(7.5, id) * step(id, 9.5), lit = step(8.5, id) * step(id, 9.5);
            float3 face = tex2D(_Signs, uv).rgb;
            p = lerp(p, face * (1 - .8 * lit), sign);
            o.Albedo = (stone * con + zinc * zn + (1 - stone - zinc) * p) * lerp(lerp(.35, .62, stone), 1, shade);
            float3 n = UnpackNormal(tex2D(_BumpMap, uv));
            o.Normal = normalize(float3(n.xy * stone * 1.1, 1));
            o.Metallic = zinc * .55;
            o.Smoothness = stone * (1 - tex2D(_RoughTex, uv).g) * .35 + zinc * (.34 + .22 * flower) + (1 - stone - zinc) * lerp(.46, .08, saturate(sign)); // (the face of a sign is matt: the sun must not wash it out)
            o.Occlusion = lerp(shade, 1, stone * .5);
            // the signal's lamps outshine the day; the amber ones in its corners are off. A sign throws some light back
            o.Emission = lit * face * face * 3.2 + (sign - lit) * face * .05;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
