// The inside of a tree: rings round its middle, fibres up and down, pale where it grew last. _Chip: a piece of it, whose grain runs along x.
Shader "Axe/Wood"
{
    Properties { _Noise ("Noise", 3D) = "gray" {} _Chip ("A chip", Float) = 0 _Open ("Show the notches", Float) = 1 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
        #pragma multi_compile_instancing
        #pragma target 3.0
        #include "Notch.cginc"
        sampler3D _Noise;
        half _Chip, _Open;
        struct Input { float3 own; float3 lie; float seed; };
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.own = v.vertex.xyz; o.lie = v.normal;
            float4x4 m = unity_ObjectToWorld;
            o.seed = _Chip > .5 ? frac(dot(m._m03_m13_m23, float3(3.1, 5.7, 7.3))) : 0;
        }
        void surf (Input i, inout SurfaceOutputStandard o)
        {
            float3 p = i.own;
            if (_Open > .5 && _Chip < .5) clip(.002 - Gone(p));
            half flat_ = saturate(abs(i.lie.y) * 1.6 - .5);
            float ring, fibre;
            if (_Chip > .5) { ring = p.z * .10 + i.seed; fibre = tex3D(_Noise, float3(p.x * .25, p.z * 3.1, i.seed * 9)).r; flat_ = 0; }
            else
            {
                float wob = (tex3D(_Noise, p * float3(2.1, .25, 2.1)).r - .5) * .045;
                ring = length(p.xz) + wob;
                fibre = tex3D(_Noise, float3(p.x * 14, p.y * .9, p.z * 14)).r;
            }
            float t = frac(ring * 150);
            // each year pale first, then a narrow dark line
            half late = smoothstep(.45, .92, t) * (1 - smoothstep(.93, 1, t));
            float wide = fwidth(ring * 150);
            late = lerp(late, .28, saturate(wide * 1.3 - .4));
            half heart = _Chip > .5 ? 0 : 1 - smoothstep(.07, .15, ring);
            half3 c = lerp(half3(.46, .31, .165), half3(.33, .18, .085), heart * .7);
            c *= lerp(1, .56, late * lerp(.55, 1, flat_));
            c *= lerp(.74 + .5 * fibre, .92 + .16 * fibre, flat_);
            o.Albedo = c;
            o.Smoothness = .16;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
