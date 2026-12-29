// The guns: colour from the vertices; alpha holds the shine, above a half also metal. The first picture coordinate says what it is
// made of: 0 plain, 1 oiled wood, 2 steel that has been carried about.
Shader "Axe/Gun"
{
    Properties { _Shine ("Shine", Float) = 1 _Noise ("Noise", 3D) = "gray" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.5
        half _Shine;
        sampler3D _Noise;
        struct Input { half4 paint; float4 at; };
        void vert (inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.paint = v.color; o.at = float4(v.vertex.xyz, v.texcoord.x); }
        void surf (Input i, inout SurfaceOutputStandard o)
        {
            half metal = step(.5, i.paint.a), s = metal > 0 ? (i.paint.a - .5) * 2 : i.paint.a;
            half3 c = i.paint.rgb;
            float3 p = i.at.xyz;
            if (i.at.w > .5 && i.at.w < 1.5)
            {
                // the years of the tree lie along the gun, a little wavy, with short dark pores between them
                half wave = tex3D(_Noise, p * float3(4, 4, 1.3)).r - .5;
                half year = .5 + .5 * sin((p.y * 1.1 + p.x * .5 + wave * .035) * 520);
                half pore = tex3D(_Noise, p * float3(46, 46, 5)).r;
                half broad = tex3D(_Noise, p * float3(6, 6, 2) + .3).r;
                c *= (.62 + .42 * year) * (.72 + .56 * broad) * lerp(.62, 1.05, smoothstep(.34, .52, pore));
                s *= .8 + .4 * pore;
            }
            else if (i.at.w > 1.5)
            {
                half wear = tex3D(_Noise, p * 9).r, scratch = tex3D(_Noise, p * float3(60, 60, 9)).r;
                c *= .80 + .40 * wear;
                c = lerp(c, half3(.42, .43, .44), smoothstep(.70, .84, scratch) * .35);
                s = saturate(s * (.72 + .5 * scratch));
            }
            o.Albedo = c;
            o.Metallic = metal * .55;
            o.Smoothness = saturate(s * _Shine);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
