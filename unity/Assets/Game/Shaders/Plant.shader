// The cannabis: real leaf shapes and flowers, no cut-outs. Vertex colour: r how much light reaches it, g how far up the plant it is
// (it sways more there), b which shade it is, and 1 for the flowers' hairs. Each plant has its own strain of colour.
Shader "Axe/Plant"
{
    Properties
    {
        _MainTex ("Colour", 2D) = "white" {}
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Flower ("A flower (1) or leaves (0)", Float) = 0
        _Glow ("Light through it", Float) = .5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Plant vertex:vert addshadow
        #pragma multi_compile_instancing
        #pragma target 3.0
        #include "Stir.cginc"
        sampler2D _MainTex, _BumpMap;
        fixed4 _Color;
        half _Flower, _Glow;
        struct Input { float2 uv_MainTex; float4 c : COLOR; half strain; float3 worldPos; float face : VFACE; };
        struct Out { fixed3 Albedo; fixed3 Normal; half3 Emission; half Specular; fixed Gloss; fixed Alpha; };
        half4 LightingPlant (Out s, half3 l, half3 v, half atten)
        {
            half d = saturate(dot(s.Normal, l) * .72 + .28);
            half through = (pow(saturate(dot(v, -l)), 3) * 1.2 + saturate(-dot(s.Normal, l)) * .5) * _Glow * s.Alpha;
            half shine = pow(saturate(dot(s.Normal, normalize(l + v))), 28) * s.Gloss;
            half4 c;
            c.rgb = _LightColor0.rgb * atten * (s.Albedo * (d + through * half3(1.15, 1.25, .5)) + shine);
            c.a = 1;
            return c;
        }
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 root = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
            o.strain = frac(sin(dot(floor(root.xz * 10), float2(12.99, 78.23))) * 437.58);
            float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
            float t = _Time.y, up = v.color.g;
            up *= up;
            float gust = .6 + .4 * sin(t * .43 + root.x * .12 + root.z * .09);
            w.xz += float2(sin(t * 1.4 + root.x * 2.1 + root.z), cos(t * 1.15 + root.z * 1.9)) * .035 * up * gust;
            w += float3(sin(t * 4.1 + w.x * 19), sin(t * 3.4 + w.z * 23), cos(t * 4.6 + w.y * 21)) * .0022 * (1 - _Flower);
            // a stem is stiffer than grass and leans as one; its leaves are pushed aside a little, each for itself
            StirLow(w, root, root.xz, .26);
            StirAside(w, .085 * saturate(v.color.g * 3));
            v.vertex.xyz = mul(unity_WorldToObject, float4(w, 1)).xyz;
        }
        void surf (Input i, inout Out o)
        {
            half ao = pow(saturate(i.c.r), .5);
            fixed3 c = tex2D(_MainTex, i.uv_MainTex).rgb * _Color.rgb;
            half purple = smoothstep(.62, .86, i.strain) * .8, lime = smoothstep(.30, .05, i.strain);
            half grey = dot(c, half3(.35, .5, .15));
            if (_Flower > .5)
            {
                half hair = step(.93, i.c.b);
                // fresh, not dried: the photographed bud's own marks on living green
                c = lerp(pow(c, .82) * 1.15, half3(.50, .74, .25) * pow(grey, .6) * 1.35, .62);
                grey = dot(c, half3(.35, .5, .15));
                c = lerp(c, grey * half3(.58, .17, .74), purple * .9);
                c = lerp(c, c * half3(1.12, 1.18, .72), lime);
                c = lerp(c, half3(.86, .33, .06) * (.55 + i.c.r * .6), hair);
                // resin: grains that catch the light one after another
                float3 q = floor(i.worldPos * 420);
                half grain = frac(sin(dot(q, float3(12.9898, 78.233, 37.719))) * 43758.5453);
                half3 v = normalize(_WorldSpaceCameraPos - i.worldPos);
                half near = saturate(2.2 - distance(_WorldSpaceCameraPos, i.worldPos) * .55);
                c += step(.93, grain) * (1 - hair) * near * (.10 + .55 * pow(saturate(sin(grain * 900 + dot(v, half3(31, 17, 23)) * 4)), 6)) * half3(.95, 1, .85) * ao;
                o.Gloss = .10 * (1 - hair);
            }
            else
            {
                c = lerp(c, grey * half3(.85, .62, .95), purple * .45 * saturate(i.c.g * 1.4 - .3));
                c = lerp(c, c * half3(1.12, 1.1, .8), lime);
                o.Gloss = .06;
            }
            o.Albedo = c * (.30 + .70 * ao);
            o.Alpha = ao;
            o.Normal = UnpackScaleNormal(tex2D(_BumpMap, i.uv_MainTex), _Flower) * half3(1, 1, i.face > 0 ? 1 : -1);
        }
        ENDCG
    }
    FallBack "VertexLit"
}
