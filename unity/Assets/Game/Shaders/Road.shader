// British tarmac: a scanned surface with every stone in it (Poly Haven, CC0), older cracked lengths, the dark smooth tracks the tyres make,
// grit along the edges, and on it what the law wants painted: marks in the middle, lines along the edges, yellow ones past the shop, give-way
// lines before a roundabout. With SLABS it is the pavement by the shop (Paving.cs). The paint is worn away where the stones stand up. Kerbs and cat's eyes are of the same drawing (Tarmac.cs).
Shader "Axe/Road"
{
    Properties
    {
        _MainTex ("Tarmac", 2D) = "gray" {}
        [Normal] _BumpMap ("Its stones", 2D) = "bump" {}
        _Worn ("Old tarmac", 2D) = "gray" {}
        _Data ("Rough, height, height of the old", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="AlphaTest+4" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Offset -1, -1
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodynlightmap nodirlightmap
            #pragma multi_compile_fog
            #pragma shader_feature_local SLABS
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            sampler2D _MainTex, _BumpMap, _Worn, _Data;
            struct Corner { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 what : TEXCOORD1; };
            struct Way
            {
                float4 pos : SV_POSITION;
                float4 at : TEXCOORD0;      // where in the world
                float4 uv : TEXCOORD1;      // metres across and along, metres to the give-way line, which side gives way
                half3 n : TEXCOORD2;
                half2 what : TEXCOORD3;     // what is painted on it, kerbed
                half3 round : TEXCOORD4;
                UNITY_SHADOW_COORDS(5)
                UNITY_FOG_COORDS(6)
            };
            Way vert (Corner v)
            {
                Way o;
                UNITY_INITIALIZE_OUTPUT(Way, o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.at = mul(unity_ObjectToWorld, v.vertex);
                o.uv = float4(v.uv, v.what.y, v.what.z);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.what = half2(v.what.x, v.what.w);
                o.round = ShadeSH9(half4(o.n, 1));
                #ifdef VERTEXLIGHT_ON
                o.round += Shade4PointLights(unity_4LightPosX0, unity_4LightPosY0, unity_4LightPosZ0, unity_LightColor[0].rgb, unity_LightColor[1].rgb, unity_LightColor[2].rgb, unity_LightColor[3].rgb, unity_4LightAtten0, o.at.xyz, o.n);
                #endif
                TRANSFER_SHADOW(o);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            // a line this wide with its middle at 0, smooth at any distance; e: how much one point of the picture covers
            float Stripe (float d, float wide, float e) { return saturate((wide * .5 - abs(d)) / max(e, 1e-4) + .5) * saturate(wide / max(e, 1e-4)); }
            // marks this long with this much between them
            float Dash (float v, float mark, float gap, float e) { float p = mark + gap, f = abs(frac(v / p) * p - p * .5); return lerp(saturate((mark * .5 - f) / max(e, 1e-4) + .5), mark / p, saturate(e / p * 1.5 - .5)); }
            half4 frag (Way i) : SV_Target
            {
                // (what is made of steps is worked out in full precision: the phones' compiler breaks on them in half)
                float kind = i.what.x;
                // a kerb stands up: its stone is laid round it and not seen through from above
                float2 w = kind > 2.5 && kind < 3.5 ? i.uv.yx * float2(1, 1.7) : i.at.xz;
                float Tar = abs(i.uv.w);
                float kerb = saturate(kind - 2), eye = saturate(kind - 3);
                kerb = kerb - eye;
                float mark_ = step(4.5, kind);
                // (the glass of a stud: white, red or amber)
                float part_ = i.what.y;
                float3 glow = lerp(lerp(float3(.9, .92, .85), float3(1, .05, .03), step(.5, part_)), float3(1, .45, .03), step(1.5, part_));
                eye *= 1 - mark_;
                // 6 the motorway, 7 its slip roads
                float mway = step(5.5, kind) * step(kind, 6.5), slip = step(6.5, kind);
                mark_ *= 1 - mway - slip;
                #ifdef SLABS
                // slabs 1.1 m long, their long joints across the way one walks (the scan has them upright: 6 beside each other, 3 in a row)
                float2 t = i.at.zx * .303;
                half4 d = tex2D(_Data, t);
                half3 c = tex2D(_MainTex, t).rgb, b = UnpackNormal(tex2D(_BumpMap, t)).yxz;
                half3 far = half3(tex2D(_Worn, i.at.xz * .031 + .13).gb, tex2D(_Worn, i.at.zx * .11).g);
                float row = floor(t.x * 6 - .5), one = floor((-t.y - (frac(row * .5) < .25 ? .064 : .231)) * 3);
                half tone = frac(sin(dot(float2(row, one), float2(12.9898, 78.233)) * .37) * 4375.85);
                half stand = d.g, bump = .9, rough = lerp(.78, .95, d.r), edge = 0;
                float u = 0, v = 0;
                eye = 0;
                // new ones among the old, rain and feet have left them uneven in colour
                c = lerp(dot(c, half3(.3, .59, .11)).xxx * half3(1.03, 1, .95), c, .45) * 1.85 * (.80 + .30 * tone) * (.70 + .52 * far.x);
                half dirt = saturate((far.y - .42) * 2.2 + (far.z - .5) * .6);
                c *= 1 - .34 * dirt;
                // moss and grit in the joints
                half joint = saturate((.62 - stand) * 2.4);
                c = lerp(c, lerp(half3(.05, .045, .035), half3(.055, .075, .025), saturate((far.z - .42) * 5)), joint * .8);
                // chewing gum, trodden flat
                float2 gp = i.at.xz / .55, gc = floor(gp);
                half3 g3 = frac(sin(float3(dot(gc, float2(127.1, 311.7)), dot(gc, float2(269.5, 183.3)), dot(gc, float2(419.2, 371.9))) * .13) * 4375.85);
                float gr = length(gp - gc - .15 - .7 * g3.xy) * .55, ge = max(fwidth(gp.x) * .55, 1e-4);
                half gum = saturate((.013 + .011 * g3.x - gr) / max(ge, .003) + .5) * saturate(.02 / ge) * step(g3.z, .42);
                c = lerp(c, g3.y > .5 ? half3(.10, .10, .095) : half3(.36, .35, .33), gum * .7);
                // the buff slabs with their blisters, six and six, where one crosses
                float2 bp = i.at.xz / .0867, bf = frac(bp) - .5, bs = abs(frac(bp / 6) - .5) * 6;
                float bl = length(bf), be = max(fwidth(bp.x), fwidth(bp.y));
                half near_ = saturate(1.7 - be * 2.6), blister = step(.5, i.uv.w);
                half dome = smoothstep(.37, .25, bl), side = smoothstep(.40, .33, bl) * smoothstep(.20, .27, bl);
                half3 buff = half3(.40, .27, .135) * (.72 + .5 * far.x) * (.80 + .3 * d.g) * (1 - .25 * dirt);
                buff *= lerp(1, .80 + .28 * dome, near_) * (1 - .6 * smoothstep(2.93, 2.98, max(bs.x, bs.y)) * near_);
                c = lerp(c, buff, blister);
                b.xy = lerp(b.xy, bf / max(bl, .05) * side * .9 * near_, blister);
                #else
                half4 d = tex2D(_Data, w * .385);
                half3 c = tex2D(_MainTex, w * .385).rgb, b = UnpackNormal(tex2D(_BumpMap, w * .385));
                half2 far = tex2D(_Data, w * .027 + .31).gb;
                // older lengths, with cracks in them
                half old = smoothstep(.50, .66, far.y * .6 + far.x * .4 + (d.g - .5) * .12);
                c = lerp(c, tex2D(_Worn, w * .256).rgb, old * .85) * (.50 + .26 * far.x) * half3(.96, 1, 1.05);
                half rough = lerp(.80, .92, d.r) , stand = d.g, bump = lerp(2.2, 1.4, old);
                float u = i.uv.x, v = i.uv.y, eu = max(fwidth(u), 1e-4), ev = max(fwidth(v), 1e-4), a = abs(u);
                float ring = step(1.5, kind) * step(kind, 2.5), road = step(kind, 1.5);
                // where the tyres go it is darker and smoother, and oil drips between them
                half lane = abs(a - Tar * .5), track = exp(-(lane - .98) * (lane - .98) * 9) * (road + mark_), oil = exp(-lane * lane * 7) * road;
                half go = track + ring * (exp(-(a - 11) * (a - 11) * .5) + exp(-(a - 14) * (a - 14) * .5)) * .8;
                // three lanes: two tracks in each, hardly any on the shoulder
                float ml = (a - 3.58) / 4.87, mf = abs(frac(ml) - .5) * 4.87;
                float on_ = step(0, ml) * step(ml, 3);
                go += mway * on_ * exp(-(mf - 1.05) * (mf - 1.05) * 7) * .9 + slip * exp(-(a - 1.05) * (a - 1.05) * 6) * .8;
                oil += mway * on_ * exp(-mf * mf * 6) * .8;
                // each lane was laid on its own and in lengths, with a sealed joint between them; the shoulder is older, grit lies along it and the barrier
                float left_ = step(u, 0);
                float2 bit = float2(floor(ml) + 7 * left_, floor((v + floor(ml) * 17.3) / 60));
                c *= 1 + mway * on_ * (.22 * frac(sin(dot(bit, float2(12.9898, 78.233)) * .37) * 4375.85) - .16);
                c = lerp(c, half3(.008, .008, .008), mway * .7 * (Stripe(a - 8.67, .05, eu) + Stripe(a - 13.54, .05, eu) + Stripe(a - 18.47, .05, eu)));
                // (a motorway is laid with a darker, closer stone)
                c *= 1 - (mway * .40 + slip * .30) * float3(.94, 1, 1.03);
                c *= 1 + mway * step(3, ml) * .24;
                float grit = mway * (smoothstep(21.2, 22.5, a + far.y * 1.3) + smoothstep(1.3, .5, a - far.y * .9));
                c = lerp(c, half3(.070, .062, .050) * (.5 + d.g), grit * .55);
                c *= 1 - .17 * go - .10 * oil;
                rough -= .16 * go;
                bump *= 1 - .35 * go;
                // grit and soil along the edge, less where a kerb is; none where the road opens into a ring
                half edge = road * smoothstep(Tar - .5, Tar + .35, a + (stand - .5) * .5 + (far.y - .5) * .9 - i.what.y * .22) * saturate((i.uv.z - 5) * .5);
                c = lerp(c, half3(.072, .056, .036) * (.5 + stand), edge);
                rough = lerp(rough, 1, edge);
                // ---- paint
                half white = mark_, yellow = 0, bare = step(1.2, kind) * road;
                float mark = i.what.x > .5 ? 5.2 : 2.6, gap = i.what.x > .5 ? 2.6 : 5.2;
                half open = saturate((i.uv.z - .9) * 4) * (1 - bare);
                white += road * Stripe(u, .13, eu) * Dash(v, mark, gap, ev) * open;
                white += road * (1 - i.what.y) * Stripe(a - Tar + .32, .14, eu) * open;
                yellow += road * (1 - bare) * i.what.y * saturate(i.uv.z * .2 - 4) * (Stripe(a - Tar + .26, .10, eu) + Stripe(a - Tar + .52, .10, eu));
                // give way: two broken lines across the half that drives up
                float ez = max(fwidth(i.uv.z), 1e-4);
                half his = road * step(kind, 1.05) * saturate(u * sign(i.uv.w) / eu + .5);
                white += his * Dash(u, .78, .39, eu) * (Stripe(i.uv.z - .30, .26, ez) + Stripe(i.uv.z - .82, .26, ez));
                // edge lines 200 wide on the motorway, lane lines two metres long and seven apart, all a third larger
                // its left line is broken where one may leave or join, and where the slip road has parted chevrons lie between the two lines
                float out_ = part_, broken = 1 - step(17, out_), parted = step(18.45, out_), cd = abs(a - (18.19 + out_) * .5);
                float cf = abs(frac((v * (2 * left_ - 1) - cd * 1.7) / 5.5) - .5);
                white += mway * parted * (Stripe(a - out_, .26, eu) + step(cd, (out_ - 18.19) * .5 - .32) * saturate((.13 - cf) / max(ev * .4, .004) + .5));
                white += mway * (Stripe(a - 18.19, .26, eu) * lerp(1, Dash(v, 1.3, 1.3, ev), broken) + Stripe(a - 3.58, .26, eu) + (Stripe(a - 8.45, .15, eu) + Stripe(a - 13.32, .15, eu)) * Dash(v, 2.67, 9.33, ev));
                white += slip * (Stripe(u - Tar + .45, .20, eu) + Stripe(u + Tar - .45, .20, eu) * part_);
                half worn = saturate((far.x - .30) * 1.6 + .55 - go * .22 + (.5 - stand) * .9);
                half2 paint = saturate(half2(white, yellow)) * lerp(.35, .97, worn);
                c = lerp(c, half3(.60, .60, .57) * (.82 + .3 * stand), paint.x);
                c = lerp(c, half3(.62, .36, .028) * (.82 + .3 * stand), paint.y);
                half painted = max(paint.x, paint.y);
                rough = lerp(rough, .55, painted);
                bump *= 1 - .55 * painted;
                // ---- kerbs: stones of grey concrete, 915 mm each as they are sold, a third larger here
                float joint = abs(frac(v / 1.19) - .5) * 1.19;
                half gapped = saturate((joint - .582) / max(ev, .004) + .5);
                half3 stone = half3(.27, .265, .25) * (.72 + .5 * d.g) * (.82 + .36 * frac(sin(floor(v / 1.19) * 12.9898) * 43758.5)) * (1 - .6 * gapped) * lerp(.55, 1, saturate(u * 9));
                c = lerp(c, stone, kerb); rough = lerp(rough, .9, kerb); bump = lerp(bump, .5, kerb);
                // ---- a cat's eye: a white rubber block with glass in it
                c = lerp(c, half3(.42, .42, .40), eye);

                // ---- the grates over the drains, along the kerb
                float2 gd = float2(a - Tar + .30, frac(v / 26 + .5) * 26 - 13);
                half iron = road * i.what.y * step(13, i.uv.z) * step(abs(gd.x), .235) * step(abs(gd.y), .30);
                half slot = step(abs(gd.x), .19) * step(abs(gd.y), .255) * step(.45, abs(frac(gd.y / .085) - .5) * 2);
                c = lerp(c, lerp(half3(.055, .052, .05) * (.7 + .6 * d.g), half3(.004, .004, .004), slot), iron);
                rough = lerp(rough, .55, iron); bump *= 1 - .8 * iron;
                #endif

                half3 n = normalize(i.n + half3(b.x, 0, b.y) * (bump * (1 - eye)));
                float3 look = normalize(_WorldSpaceCameraPos - i.at.xyz), l = _WorldSpaceLightPos0.xyz;
                UNITY_LIGHT_ATTENUATION(shade, i, i.at.xyz)
                half3 sun = _LightColor0.rgb * shade, h = normalize(l + look);
                half nl = saturate(dot(n, l)), nh = saturate(dot(n, h)), lh = saturate(dot(l, h)), nv = saturate(dot(n, look));
                half r2 = rough * rough; r2 *= r2;
                half q = nh * nh * (r2 - 1) + 1.0001, spot = r2 / (max(.1, lh * lh) * (rough + .5) * q * q * 4);
                // seen flat along the ground a road shines in the light of the sky
                half shine = (1 - rough) * (1 - rough) * .35 + pow(1 - nv, 5) * .09 * (1 - .6 * edge);
                half3 sky = DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, reflect(-look, n), 4.5), unity_SpecCube0_HDR);
                half hollow = lerp(.70, 1, stand);
                half3 o = c * (i.round * hollow + sun * nl) + sun * (nl * .04 * spot) + sky * (shine * hollow);
                // the glass throws the light back to where it is seen from
                half2 bead = half2(abs(abs(u - .5) - .24), v - .55);
                o += eye * smoothstep(.16, .08, length(bead * half2(1, .8))) * glow * (.35 + saturate(dot(n, look)));
                UNITY_APPLY_FOG(i.fogCoord, o);
                return half4(o, 1);
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}
