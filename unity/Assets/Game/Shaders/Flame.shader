// The jetpack's fire: a real volume, walked through step by step, so it is right from every side. Blue-white and banded with
// shock diamonds where it leaves the nozzle, then yellow, orange and torn dark red tongues; the noise races down it.
// Local space: metres, the nozzle at the middle, fire along -y. _Bend: where the end hangs to; _Fire: how much, how long.
Shader "Axe/Flame"
{
    Properties { _Noise ("Noise", 3D) = "gray" {} _Length ("Length", Float) = .62 }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            sampler3D _Noise;
            float _Length;
            float4 _Bend, _Fire;
            struct v2f { float4 pos : SV_POSITION; float3 at : TEXCOORD0; float3 eye : TEXCOORD1; };
            float2 middle (float s) { float k = s / _Length; return _Bend.xz * k * k * _Length * .75; }
            v2f vert (appdata_base i)
            {
                v2f o;
                float3 p = i.vertex.xyz;
                p.xz += middle(-p.y);
                o.at = p;
                o.pos = UnityObjectToClipPos(float4(p, 1));
                o.eye = mul(unity_WorldToObject, float4(_WorldSpaceCameraPos, 1)).xyz;
                return o;
            }
            half4 frag (v2f i) : SV_Target
            {
                const int N = 16;
                float3 way = normalize(i.at - i.eye);
                // across a thin plume the walk is short, along it as long as the plume
                float step = lerp(.017, _Length / N, abs(way.y) * abs(way.y));
                float3 p = i.at + way * step * frac(52.98 * frac(dot(i.pos.xy, float2(.0671, .00584))));
                float fall = _Time.y * 6.4 + _Bend.w, len = _Length * _Fire.x * _Fire.y;
                half3 sum = 0;
                for (int n = 0; n < N; n++, p += way * step)
                {
                    float s = -p.y, k = s / len;
                    if (k > 1 || s < -.012) continue;
                    float2 q = p.xz - middle(s);
                    float wild = saturate(k * 1.5);
                    half a = tex3Dlod(_Noise, float4(q.x * 5.2 + _Bend.w, s * 2.6 - fall * .62, q.y * 5.2, 0)).r;
                    half b = tex3Dlod(_Noise, float4(q.x * 13 - 3.1, s * 6.5 - fall * 1.7, q.y * 13 + _Bend.w, 0)).r;
                    half torn = (a - .5) * 1.5 + (b - .5) * .8;
                    float wide = .031 + .052 * sqrt(max(k, 0)) - .05 * k * k * k;
                    float r = length(q) / wide + torn * (.12 + 1.15 * wild);
                    // body of the fire, eaten away towards the end
                    half body = saturate(1.05 - r) * saturate((1 - k) * 2.2 + torn * 1.1 * wild);
                    body *= body;
                    half heat = body * (1 - k * .72);
                    half3 c = lerp(half3(.42, .055, .006), half3(1.5, .46, .07), saturate(heat * 2.4));
                    c = lerp(c, half3(2.1, 1.35, .62), saturate(heat * 2.2 - .75));
                    sum += c * body * 34 * step;
                    // the pressed core with its diamonds
                    float2 z = q / (.017 * (1 - k * .8));
                    half core = exp(-dot(z, z)) * saturate(1 - k * 1.7);
                    half beads = pow(.5 + .5 * cos(s * 6.2832 / (.062 * (1 - k * .5)) - .4), 3);
                    sum += lerp(half3(.55, .8, 1.9), half3(2.4, 1.9, 1.2), saturate(k * 4)) * core * (.35 + 1.9 * beads) * 60 * step;
                    // the glow in the nozzle's own mouth
                    sum += half3(.35, .5, 1.3) * exp(-dot(q, q) / .0009 - s * s / .0008) * 40 * step;
                }
                return half4(sum * _Fire.x, 1);
            }
            ENDCG
        }
    }
}
