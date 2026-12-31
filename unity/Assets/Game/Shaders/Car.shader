// The car: one drawing for all of it. Every corner says which material it is of (a row of the two tables), which switch its lamp hangs on, and
// how much sky reaches it; the pictures lie in one stack. Its paint is real paint: colour with flakes of metal in it, and clear lacquer over
// that, which mirrors the sky by itself. The rounded rims of its panels are thinner than a point of the picture and would mirror the sky like
// chrome from the side: rows of white dots along every gap. So every corner also says whether it may mirror (blender/rims.py), and what
// turns away within a point does not either.
Shader "Axe/Car"
{
    Properties
    {
        _Pics ("Pictures", 2DArray) = "" {}
        _Bumps ("Bumps", 2DArray) = "" {}
        _Paint ("Paint", Color) = (.95, .62, .02, 1)
        // how much of the colour is metal, and how much its flakes glitter
        _Metal ("Metal in the paint", Range(0,1)) = .55
        _Flakes ("Flakes", Range(0,1)) = .5
        [Toggle(_HOLES)] _Holes ("Holes", Float) = 0
    }
    CGINCLUDE
    #include "UnityCG.cginc"
    #include "Lighting.cginc"
    #include "AutoLight.cginc"
    UNITY_DECLARE_TEX2DARRAY(_Pics);
    UNITY_DECLARE_TEX2DARRAY(_Bumps);
    // colour and metal; picture, bumps, smoothness, glow
    float4 _CarLook[80], _CarWork[80];
    float _CarPaint[80];
    // how brightly each switch burns: 0 none, 1 front, 2 back, 3 brake, 4 left, 5 right, 6 reverse, 7 always
    float _CarLamp[8];
    half4 _Paint;
    half _Metal, _Flakes;
    struct Corner { float4 vertex : POSITION; float3 normal : NORMAL; float4 tangent : TANGENT; float4 texcoord : TEXCOORD0; float4 color : COLOR; };
    ENDCG
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodynlightmap nodirlightmap
            #pragma multi_compile_fog
            #pragma shader_feature_local _HOLES
            #pragma target 3.5
            struct Way
            {
                float4 pos : SV_POSITION;
                centroid float4 uv : TEXCOORD0;      // picture, lamp, sky
                centroid float3 at : TEXCOORD1;
                centroid float3 n : TEXCOORD2;
                centroid float4 t : TEXCOORD3;
                centroid half4 look : TEXCOORD4;
                centroid half4 work : TEXCOORD5;
                centroid float4 own : TEXCOORD6;     // where on the car, and whether it is painted
                centroid half4 round : TEXCOORD7;    // the light from all sides, and whether it is wide and open enough to mirror the sky
                UNITY_SHADOW_COORDS(8)
                UNITY_FOG_COORDS(9)
            };
            Way vert (Corner v)
            {
                Way o;
                UNITY_INITIALIZE_OUTPUT(Way, o);
                int m = (int)(v.texcoord.z + .5);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.at = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.n = UnityObjectToWorldNormal(v.normal);
                o.t = float4(UnityObjectToWorldDir(v.tangent.xyz), v.tangent.w * unity_WorldTransformParams.w);
                o.uv = float4(v.texcoord.xy, _CarLamp[(int)(v.texcoord.w + .5)], v.color.r);
                o.look = _CarLook[m];
                o.look.rgb = lerp(o.look.rgb, _Paint.rgb, _CarPaint[m]);
                o.work = _CarWork[m];
                o.own = float4(v.vertex.xyz, _CarPaint[m]);
                o.round = half4(ShadeSH9(half4(o.n, 1)), v.color.g);
                #ifdef VERTEXLIGHT_ON
                o.round.rgb += Shade4PointLights(unity_4LightPosX0, unity_4LightPosY0, unity_4LightPosZ0, unity_LightColor[0].rgb, unity_LightColor[1].rgb, unity_LightColor[2].rgb, unity_LightColor[3].rgb, unity_4LightAtten0, o.at, o.n);
                #endif
                TRANSFER_SHADOW(o);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            // the sun's spot on a surface this rough
            half Spot (half nh, half lh, half r)
            {
                half a = r * r, a2 = a * a, d = nh * nh * (a2 - 1) + 1.0001;
                return a2 / (max(.1, lh * lh) * (r + .5) * (d * d) * 4);
            }
            half3 Sky (float3 way, half r)
            {
                return DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, way, r * (1.7 - .7 * r) * 6), unity_SpecCube0_HDR);
            }
            // how much of what it mirrors a surface gives back (Karis)
            half2 Gives (half r, half nv)
            {
                half4 q = r * half4(-1, -.0275, -.572, .022) + half4(1, .0425, 1.04, -.04);
                half a = min(q.x * q.x, exp2(-9.28 * nv)) * q.x + q.y;
                return half2(-1.04, 1.04) * a + q.zw;
            }
            half4 frag (Way i) : SV_Target
            {
                half4 c = UNITY_SAMPLE_TEX2DARRAY(_Pics, float3(i.uv.xy, round(i.work.x)));
                #ifdef _HOLES
                clip(c.a - .45);
                #endif
                c.rgb *= i.look.rgb;
                half3 n = normalize(i.n);
                float3 smooth_ = normalize(i.n);
                half thin = saturate(max(1 - i.round.w, (length(ddx(smooth_)) + length(ddy(smooth_))) * 4 - .1));
                float3 v = normalize(_WorldSpaceCameraPos - i.at), l = _WorldSpaceLightPos0.xyz;
                // only what has bumps asks which way its picture lies
                if (i.work.y > .5)
                {
                    half3 b = UNITY_SAMPLE_TEX2DARRAY(_Bumps, float3(i.uv.xy, round(i.work.y))).xyz * 2 - 1;
                    half3 t = i.t.xyz - n * dot(n, i.t.xyz);
                    half size2 = dot(t, t);
                    if (size2 > .01) { t *= rsqrt(size2); n = normalize(t * b.x + cross(n, t) * (i.t.w * b.y) + n * max(b.z, .2)); }
                }
                // what is seen edge on faces him at least a little
                half nv = dot(n, v);
                if (nv < .04) { n = normalize(n + v * (.04 - nv)); nv = .04; }
                half seen = nv < .5 ? lerp(nv, .5, thin) : nv, bright = 1 - .85 * thin;
                UNITY_LIGHT_ATTENUATION(lit, i, i.at)
                half3 sun = _LightColor0.rgb * lit, h = normalize(l + v);
                half nl = saturate(dot(n, l)), nh = saturate(dot(n, h)), lh = saturate(dot(l, h)), sky = i.uv.w;
                half painted = saturate(i.own.w), glow = i.work.w;
                half metal = lerp(i.look.a, _Metal, painted), r = 1 - lerp(i.work.z, .55, painted);
                half3 body = glow > 0 ? c.rgb * .25 : c.rgb;
                half3 soft = body * (1 - metal), back = lerp(half3(.04, .04, .04), body, metal);
                // the flakes: each lies its own way, and glitters when it catches the light; from further off they are one shimmer
                float3 cell = i.own.xyz * 520;
                half close = painted * _Flakes * saturate(1.2 - length(fwidth(cell)));
                if (close > .01)
                {
                    float3 q = floor(cell);
                    half3 lies = frac(sin(float3(dot(q, float3(12.99, 78.23, 37.72)), dot(q, float3(39.35, 11.14, 83.16)), dot(q, float3(73.16, 52.24, 9.15)))) * 43758.5) - .5;
                    back *= 1 + close * lies.x * 1.3;
                    half spark = saturate(dot(normalize(n + lies * .5), h));
                    back += body * (close * 5 * pow(spark, 90));
                }
                float3 away = reflect(-v, n);
                half2 g = Gives(r, seen);
                half3 o = soft * (i.round.rgb * sky + sun * nl) + back * (sun * nl * min(Spot(nh, lh, r), 8) * bright) + (back * g.x + g.y) * Sky(away, r) * sky;
                // the lacquer: a mirror over the colour, faint from the front and strong along the side
                if (painted > .5)
                {
                    half f = .04 + .96 * pow(1 - seen, 5);
                    o = o * (1 - f) + Sky(away, .06) * (f * sky) + sun * (nl * .04 * min(Spot(nh, lh, .16), 220) * bright);
                }
                // a lamp that is off is grey glass; one that is on is whiter in its middle
                half on = i.uv.z * glow;
                o += c.rgb * on * 3 + saturate(on - 1) * dot(c.rgb, .33);
                UNITY_APPLY_FOG(i.fogCoord, o);
                return half4(o, 1);
            }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #pragma shader_feature_local _HOLES
            #pragma target 3.5
            struct Way { V2F_SHADOW_CASTER; float3 uv : TEXCOORD1; };
            Way vert (Corner v)
            {
                Way o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                o.uv = float3(v.texcoord.xy, _CarWork[(int)(v.texcoord.z + .5)].x);
                return o;
            }
            float4 frag (Way i) : SV_Target
            {
                #ifdef _HOLES
                clip(UNITY_SAMPLE_TEX2DARRAY(_Pics, float3(i.uv.xy, round(i.uv.z))).a - .45);
                #endif
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
}
