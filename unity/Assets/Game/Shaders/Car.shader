// The car: one drawing for all of it. Every corner says which material it is of (a row of the two tables), which switch its lamp hangs on, and
// how much sky reaches it; the pictures lie in one stack.
Shader "Axe/Car"
{
    Properties
    {
        _Pics ("Pictures", 2DArray) = "" {}
        _Bumps ("Bumps", 2DArray) = "" {}
        _Paint ("Paint", Color) = (.95, .62, .02, 1)
        [Toggle(_HOLES)] _Holes ("Holes", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        CGPROGRAM
        #pragma surface surf Standard vertex:vert addshadow nolightmap nodynlightmap nodirlightmap
        #pragma shader_feature_local _HOLES
        #pragma target 3.5
        UNITY_DECLARE_TEX2DARRAY(_Pics);
        UNITY_DECLARE_TEX2DARRAY(_Bumps);
        // colour and metal; picture, bumps, smoothness, glow
        float4 _CarLook[80], _CarWork[80];
        float _CarPaint[80];
        // how brightly each switch burns: 0 none, 1 front, 2 back, 3 brake, 4 left, 5 right, 6 reverse, 7 always
        float _CarLamp[8];
        half4 _Paint;
        struct Input { float2 uv; float4 look; float4 work; float3 more; };
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            int m = (int)(v.texcoord.z + .5);
            o.uv = v.texcoord.xy;
            o.look = _CarLook[m];
            o.look.rgb = lerp(o.look.rgb, _Paint.rgb, _CarPaint[m]);
            o.work = _CarWork[m];
            o.more = float3(_CarLamp[(int)(v.texcoord.w + .5)], v.color.r, _CarPaint[m]);
        }
        void surf (Input i, inout SurfaceOutputStandard o)
        {
            half4 c = UNITY_SAMPLE_TEX2DARRAY(_Pics, float3(i.uv, round(i.work.x)));
            #ifdef _HOLES
            clip(c.a - .45);
            #endif
            half3 n = UNITY_SAMPLE_TEX2DARRAY(_Bumps, float3(i.uv, round(i.work.y))).xyz * 2 - 1;
            c.rgb *= i.look.rgb;
            o.Albedo = i.work.w > 0 ? c.rgb * .25 : c.rgb;
            o.Normal = normalize(half3(n.xy, max(n.z, .2)));
            o.Metallic = i.look.a;
            o.Smoothness = i.work.z;
            o.Occlusion = i.more.y;
            // a lamp that is off is grey glass; one that is on is whiter in its middle
            half on = i.more.x * i.work.w;
            o.Emission = c.rgb * on * 3 + saturate(on - 1) * dot(c.rgb, .33);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
