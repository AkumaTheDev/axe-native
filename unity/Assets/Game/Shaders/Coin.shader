// The coins: gold with enamel let into it. The forest has little bright in it for metal to mirror, so the coin is given its own sky and sun.
Shader "Axe/Coin"
{
    Properties { _MainTex ("Colour, metal in alpha", 2D) = "white" {} _BumpMap ("Relief", 2D) = "bump" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma multi_compile_instancing
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap;
        struct Input { float2 uv_MainTex; float3 viewDir; float3 worldRefl; half4 what : COLOR; float round; INTERNAL_DATA };
        void vert (inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.round = v.texcoord1.x; }
        void surf (Input i, inout SurfaceOutputStandard o)
        {
            half4 c = tex2D(_MainTex, i.uv_MainTex);
            half3 n = UnpackNormal(tex2D(_BumpMap, i.uv_MainTex));
            // the milled edge
            half edge = i.what.r;
            c = lerp(c, half4(1, .74, .30, 1), edge);
            n = lerp(n, normalize(half3(sin(i.round * 6.28318 * 90) * .7, 0, 1)), edge);
            o.Normal = n;
            half metal = c.a;
            o.Albedo = c.rgb;
            o.Metallic = metal * .85;
            o.Smoothness = lerp(.55, .74, metal);
            float3 r = WorldReflectionVector(i, n);
            half sky = smoothstep(-.35, .9, r.y), sun = pow(saturate(dot(normalize(r), normalize(float3(.35, .55, .4)))), 24);
            half rim = pow(1 - saturate(dot(normalize(i.viewDir), n)), 3);
            o.Emission = c.rgb * (metal * (.10 + .42 * sky) + (1 - metal) * .16) + half3(1, .86, .55) * (sun * .9 * metal + rim * .22);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
