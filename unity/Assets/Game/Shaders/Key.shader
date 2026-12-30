// The buttons of Axe (its app.css and the drawings in its index.html), worked out for the screen's own pixels: frosted glass, a thin edge, double
// lines, and while a finger is on it the glow in its own colour. Mixed as a browser mixes them, on the values the screen shows, not on the light.
// uv: css px from the middle, y down; how: where on the screen.
Shader "Axe/Key"
{
    Properties { _Glow ("Blurs", 2D) = "black" {} _Icon ("Weapons", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZTest Always ZWrite Off Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _Glow, _Icon, _AxeFrost;
            float4 _Neon, _Cell;
            // Px: css px in one of the screen's; On: how far the colour has come; Held; Empty: the red pulse of an empty magazine (0 none, else 1 to 2)
            // Charge: how wide the glow of a throw being charged is (css px)
            float _Shape, _Px, _On, _Held, _Empty, _Charge;
            struct a2v { float4 pos : POSITION; float4 uv : TEXCOORD0; float4 how : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 at : TEXCOORD1; };
            v2f vert (a2v v) { v2f o; o.pos = UnityObjectToClipPos(v.pos); o.uv = v.uv.xy; o.at = v.how.xy; return o; }

            float3 Shown (float3 c) { return c < .0031308 ? c * 12.92 : 1.055 * pow(max(c, 1e-5), 1 / 2.4) - .055; }
            float3 Light (float3 c) { return c < .04045 ? c / 12.92 : pow((c + .055) / 1.055, 2.4); }
            float Seg (float2 p, float2 a, float2 b) { p -= a; b -= a; return length(p - b * saturate(dot(p, b) / dot(b, b))); }
            static const float2 X[12] = { float2(3.73,1.47), float2(12,9.74), float2(20.27,1.47), float2(22.53,3.73), float2(14.26,12), float2(22.53,20.27), float2(20.27,22.53), float2(12,14.26), float2(3.73,22.53), float2(1.47,20.27), float2(9.74,12), float2(1.47,3.73) };
            // how much of this spot the lines cover
            float Lines (float2 p)
            {
                float size = _Shape < .5 ? .52 : _Shape < 1.5 ? .62 : _Shape < 2.5 ? .52 : .74, w = _Shape < .5 ? 1.57 : _Shape < 1.5 ? 1.32 : _Shape < 2.5 ? 1.57 : 1.11;
                float u = size * 42 / 24, d = 99;
                p = p / u + 12;
                if (_Shape < .5) for (int i = 0; i < 12; i++) d = min(d, Seg(p, X[i], X[i == 11 ? 0 : i + 1]));
                else if (_Shape < 1.5)
                {
                    float2 a = float2(12, .7), b = float2(2.21, 17.65), c = float2(21.79, 17.65), e = float2(12, 6.88), f = float2(7.57, 14.56), g = float2(16.43, 14.56);
                    d = min(min(min(Seg(p, a, b), Seg(p, b, c)), Seg(p, c, a)), min(min(Seg(p, e, f), Seg(p, f, g)), Seg(p, g, e)));
                }
                else
                {
                    p = abs(p - 12);
                    float r = _Shape < 2.5 ? max(p.x, p.y) : length(p);
                    d = min(abs(r - 9.5), abs(r - 5.8));
                }
                return saturate(.5 - (d - w / 2) * u / _Px);
            }
            float4 Round (float2 p) { float2 u = saturate(p / 184 + .5); return tex2D(_Glow, float2(u.x * .25, .5 - u.y * .5)) * (max(abs(p.x), abs(p.y)) < 91); }
            float Weapon (float2 p) { float2 u = p / 28.7 + .5; return tex2D(_Icon, _Cell.xy + float2(u.x, 1 - u.y) * _Cell.zw).a * (u.x > 0 && u.x < 1 && u.y > 0 && u.y < 1); }

            static float3 c;
            static float left;
            void Over (float3 what, float a) { c = lerp(c, what, a); left *= 1 - a; }

            float4 frag (v2f i) : SV_Target
            {
                float2 p = i.uv;
                float3 behind = tex2D(_AxeFrost, i.at).rgb, seen = Shown(behind), neon = _Neon.rgb;
                float d = length(p) - 22, on = _On, in_ = saturate(.5 - d / _Px), rim = in_ - saturate(.5 - (d + 1) / _Px);
                c = seen; left = 1;
                // the shadow it throws, or its glow, round it
                float4 round_ = Round(p);
                Over(0, .22 * (1 - on * (1 - saturate(_Empty))) * Round(p - float2(0, 4)).b * (1 - in_));
                if (_Charge > 0)
                {
                    float x = d / (_Charge * .5), t = 1 / (1 + .2316419 * abs(x)), q = .39894228 * exp(-x * x / 2) * t * (.31938153 + t * (-.356563782 + t * (1.781477937 + t * (-1.821255978 + t * 1.330274429))));
                    float3 tone = lerp(float3(.969, .514, .788), float3(1, .361, .722), saturate(_Charge / 22));
                    Over(tone, q * (1 - in_)); Over(tone, q * (1 - in_));
                }
                if (_Empty > 0)
                {
                    float k = _Empty - 1, s = lerp(4.5, 10, k), x = (d - lerp(2, 6, k)) / s;
                    // (the area under the bell curve, near enough)
                    float t = 1 / (1 + .2316419 * abs(x)), q = .39894228 * exp(-x * x / 2) * t * (.31938153 + t * (-.356563782 + t * (1.781477937 + t * (-1.821255978 + t * 1.330274429))));
                    Over(float3(1, .2745, .2353), lerp(.5, .9, k) * (x > 0 ? q : 1 - q) * (1 - in_));
                }
                else { Over(neon, .6 * on * round_.g * (1 - in_)); Over(neon, .95 * on * round_.r * (1 - in_)); }
                // the glass
                Over(seen, in_);
                Over(1, .06 * in_);
                if (_Empty <= 0) Over(neon, .4 * on * in_ * (1 - round_.a));
                float3 edge = float3(1, .4157, .3529), line_ = float3(1, .6039, .5412);
                float a = _Empty > 0 ? 1 : lerp(.22, 1, on);
                Over(_Empty > 0 ? edge : lerp(.22, neon, on) / a, a * rim);
                // the drawing
                if (_Shape > 3.5)
                {
                    float soft = Weapon(p) * .16;
                    for (int n = 0; n < 12; n++) { float2 o; sincos(n * .5236, o.y, o.x); soft += Weapon(p + o * 1.5) * .045 + Weapon(p + o * 3.1) * .025; }
                    Over(1, soft * .4 * _Neon.a);
                    Over(float3(.9333, .9647, 1), Weapon(p) * _Neon.a);
                }
                else
                {
                    float2 u = p / 88 + .5;
                    float3 g = max(abs(p.x), abs(p.y)) < 43.5 ? tex2D(_Glow, float2((_Shape + u.x) * .25, 1 - u.y * .5)).rgb : 0;
                    if (_Empty > 0) Over(float3(1, .2745, .2353), g.g * .9);
                    else if (_Held > 0) { Over(neon, g.b * .6); Over(neon, g.g); }
                    else Over(1, g.r * .35);
                    Over(_Empty > 0 ? line_ : lerp(float3(.9333, .9647, 1), neon, on), Lines(p));
                }
                // what shows through is mixed by the screen in light
                float keep = pow(max(left, 0), 2.2);
                return float4(max(0, Light(c) - behind * keep), 1 - keep);
            }
            ENDCG
        }
    }
}
