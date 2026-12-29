// Mushrooms that give off light: from their gills, their spots and round their rims, breathing slowly, each group in its own time.
// The slim ones made by formula (_Made) have in their colour: r 0 stem, .5 gills, 1 cap; g their own number; a how far out on the cap.
Shader "Axe/Shroom"
{
    Properties
    {
        _MainTex ("Colour", 2D) = "white" {}
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HDR] _Light ("Its light", Color) = (.3,1,.8,1)
        _Spots ("Spots give light", Float) = 0
        _Made ("Made by formula", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard vertex:vert addshadow
        #pragma multi_compile_instancing
        #pragma target 3.0
        #include "Stir.cginc"
        sampler2D _MainTex, _BumpMap;
        fixed4 _Color;
        half4 _Light;
        half _Spots, _Made;
        struct Input { float2 uv_MainTex; float2 at; float4 c : COLOR; half beat; float3 viewDir; float3 worldNormal; float face : VFACE; INTERNAL_DATA };
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 root = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
            o.beat = .78 + .22 * sin(_Time.y * 1.3 + root.x * 3.1 + root.z * 1.7) + .05 * sin(_Time.y * 5.1 + root.z * 9);
            o.at = v.texcoord.xy;
            float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
            StirLow(w, root, lerp(root.xz, w.xz, .5), .35);
            v.vertex.xyz = mul(unity_WorldToObject, float4(w, 1)).xyz;
        }
        void surf (Input i, inout SurfaceOutputStandard o)
        {
            fixed3 c = tex2D(_MainTex, i.uv_MainTex).rgb * _Color.rgb;
            o.Normal = UnpackNormal(tex2D(_BumpMap, i.uv_MainTex)) * half3(1, 1, i.face > 0 ? 1 : -1);
            half3 n = WorldNormalVector(i, o.Normal);
            half rim = pow(1 - saturate(dot(normalize(i.viewDir), o.Normal)), 2.6), under = saturate(-n.y * 1.3 - .05), shine;
            if (_Made > .5)
            {
                half cap = smoothstep(.75, .95, i.c.r), gill = smoothstep(.2, .45, i.c.r) * (1 - cap), stem = 1 - cap - gill;
                half ray = abs(frac(i.at.x * 22) - .5) * 2, out_ = i.at.y;
                half3 deep = _Light.rgb / max(.001, max(_Light.r, max(_Light.g, _Light.b)));
                c = cap * lerp(half3(.30, .27, .24), deep * .5, out_) * (.7 + .3 * ray) + gill * deep * (.35 + .4 * ray) + stem * lerp(half3(.13, .11, .10), half3(.55, .6, .58), i.at.y);
                // light shines through the thin cap, brightest at its rim and between its rays
                shine = cap * (.10 + .75 * pow(out_, 3) * (.55 + .45 * ray) + rim * .5) + gill * (.8 + .6 * ray) + stem * (.05 + .30 * pow(i.at.y, 3));
            }
            else
            {
                half light = dot(c, .333), spread = max(c.r, max(c.g, c.b)) - min(c.r, min(c.g, c.b));
                half spot = smoothstep(.34, .62, light) * smoothstep(.30, .12, spread) * saturate(n.y * 1.5 + .5);
                shine = under * (.25 + light) * .95 + rim * .42 + spot * _Spots + light * .05;
            }
            o.Albedo = c * .8;
            o.Emission = _Light.rgb * shine * i.beat;
            o.Smoothness = .52;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
