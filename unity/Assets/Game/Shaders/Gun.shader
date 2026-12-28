// The marker: colour from the vertices; alpha holds the shine, above a half also metal.
Shader "Axe/Gun"
{
    Properties { _Shine ("Shine", Float) = 1 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.0
        half _Shine;
        struct Input { half4 paint; float3 at; };
        void vert (inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.paint = v.color; o.at = v.vertex.xyz; }
        void surf (Input i, inout SurfaceOutputStandard o)
        {
            half metal = step(.5, i.paint.a), s = metal > 0 ? (i.paint.a - .5) * 2 : i.paint.a * (i.paint.a > .42 ? 1 : 1);
            o.Albedo = i.paint.rgb;
            o.Metallic = metal * .55;
            o.Smoothness = saturate(s * _Shine);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
