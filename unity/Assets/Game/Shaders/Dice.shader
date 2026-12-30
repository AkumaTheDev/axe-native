// Toughened glass that has been hit: it is dice from edge to edge at once, hangs together a moment, and is gone up to _From.z round the blow.
Shader "Axe/Dice"
{
    Properties
    {
        _Room ("The room", Cube) = "black" {}
        _Tint ("Tint", Color) = (.75,.85,.85,.10)
        _From ("Where it was hit, how far it has fallen", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Blend One OneMinusSrcAlpha
            ZWrite Off Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "UnityLightingCommon.cginc"
            samplerCUBE _Room;
            half4 _Tint;
            float4 _From;
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 o : TEXCOORD2; half on : TEXCOORD3; half3 lit : TEXCOORD4; UNITY_FOG_COORDS(5) };
            v2f vert (appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; o.n = UnityObjectToWorldNormal(v.normal); o.o = v.vertex.xy; o.on = v.color.a;
                o.lit = ShadeSH9(half4(0, .8, 0, 1)) + _LightColor0.rgb * .35;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            float2 Hash (float2 p) { p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3))); return frac(sin(p) * 43758.5453); }
            half4 frag (v2f i) : SV_Target
            {
                float3 v = normalize(i.w - _WorldSpaceCameraPos), n = normalize(i.n);
                // dice of about a centimetre, longer ones round the blow
                float2 g = i.o * 78, c0 = floor(g), f = frac(g);
                float d1 = 9, d2 = 9;
                float2 id = 0;
                for (int y = -1; y <= 1; y++)
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 q = float2(x, y), h = Hash(c0 + q);
                        float2 r = q + .12 + .76 * h - f;
                        float d = dot(r, r);
                        if (d < d1) { d2 = d1; d1 = d; id = c0 + q; } else if (d < d2) d2 = d;
                    }
                float rag = (Hash(id).x - .5) * .05;
                if (_From.z > 0) clip(length((id + .5) / 78 - _From.xy) + rag - _From.z);
                half2 lean = (Hash(id + 7) - .5) * .5;
                float wide = fwidth(g.x) + fwidth(g.y);
                // too far off to see the dice one by one it is an even white
                half line_ = lerp(1 - smoothstep(.03, .13, sqrt(d2) - sqrt(d1)), .42, saturate(wide * 1.1 - .35));
                half3 nn = normalize(n + half3(lean, 0));
                half fr = .05 + .95 * pow(1 - abs(dot(v, i.on > .5 ? nn : n)), 5);
                half3 room = texCUBElod(_Room, float4(reflect(v, i.on > .5 ? nn : n), 1)).rgb;
                half4 c = half4(room * fr + _Tint.rgb * _Tint.a * .35, saturate(_Tint.a + fr * .7));
                half white = i.on * saturate(line_ * .85 + .16 + Hash(id + 3).x * .14);
                c = lerp(c, half4(i.lit * half3(.80, .88, .87), .95), white);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, c, unity_FogColor * c.a);
                return c;
            }
            ENDCG
        }
    }
}
