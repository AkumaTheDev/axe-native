// What a shot leaves on a wall: it darkens what it lies on, so it is lit like it. 0 a hole with a chipped rim, 1 a scorch, 2 cracks in glass.
Shader "Axe/Scar"
{
    Properties { _Kind ("Kind", Float) = 0 _Noise ("Noise", 3D) = "gray" {} }
    SubShader
    {
        Tags { "Queue"="Transparent-40" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Offset -2, -2
        ZWrite Off
        Pass
        {
            Blend DstColor SrcColor
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            half _Kind;
            sampler3D _Noise;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float seed : TEXCOORD1; };
            v2f vert (appdata_full v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy * 2 - 1;
                o.seed = frac(dot(unity_ObjectToWorld._m03_m13_m23, float3(3.17, 5.31, 7.73)));
                return o;
            }
            // a half leaves things as they are, less darkens, more lightens
            half4 frag (v2f i) : SV_Target
            {
                float r = length(i.uv);
                half n = tex3D(_Noise, float3(i.uv * .55 + i.seed * 3, i.seed * 7)).r, fine = tex3D(_Noise, float3(i.uv * 1.6 - i.seed, i.seed * 3)).r;
                half k = .5;
                if (_Kind < .5)
                {
                    half rough = r + (n - .5) * .5 + (fine - .5) * .25;
                    half rim = smoothstep(.85, .62, rough), core = smoothstep(.46, .30, rough);
                    k = lerp(.5, .5 + .22 * saturate((fine - .35) * 2), rim * step(.36, rough));
                    k = lerp(k, .06, core);
                }
                else if (_Kind < 1.5)
                {
                    half soot = smoothstep(1, .15, r + (n - .5) * .7 + (fine - .5) * .3);
                    k = lerp(.5, .07, soot * .92);
                }
                else
                {
                    float a = atan2(i.uv.y, i.uv.x) + (n - .5) * .5;
                    half ray = pow(abs(cos(a * 4.5 + i.seed * 6)), 60 * r + 20) * smoothstep(1, .3, r + (n - .5) * .5);
                    half ring = smoothstep(.035, 0, abs(r - .42 - (fine - .5) * .2)) * step(.5, n);
                    half core = smoothstep(.14, .07, r);
                    k = .5 + .5 * saturate(ray + ring * .7) ;
                    k = lerp(k, .16, core);
                }
                return half4(k, k, k, 1);
            }
            ENDCG
        }
    }
}
