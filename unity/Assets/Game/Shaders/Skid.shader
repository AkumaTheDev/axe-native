// What the tyres leave (Tracks.cs): rubber on the tops of the stones, pressed soil. It only darkens what lies under it, so it is lit as that is.
Shader "Axe/Skid"
{
    Properties { _MainTex ("Rough, height, height of the old", 2D) = "gray" {} }
    SubShader
    {
        Tags { "Queue"="Transparent-300" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend Zero SrcColor
            ZWrite Off
            Cull Off
            Offset -2, -2
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct Corner { float4 vertex : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; };
            struct Way { float4 pos : SV_POSITION; half4 c : COLOR; float4 uv : TEXCOORD0; UNITY_FOG_COORDS(1) };
            Way vert (Corner v)
            {
                Way o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.c = v.c;
                o.uv = float4(v.uv, mul(unity_ObjectToWorld, v.vertex).xz);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            half4 frag (Way i) : SV_Target
            {
                half stand = tex2D(_MainTex, i.uv.zw * .385).g, soft = tex2D(_MainTex, i.uv.zw * .061).b;
                float u = i.uv.x, e = fwidth(u) + .03;
                // soft shoulders, and the four grooves of the tread
                half a = i.c.a * smoothstep(0, .10 + e, u) * smoothstep(0, .10 + e, 1 - u);
                half groove = saturate((abs(frac(u * 5 + .5) - .5) - .06) / (e * 3) + .3);
                // blocks across it, seen in soil
                half block = lerp(1, .72 + .28 * smoothstep(.12, .3, abs(frac(i.uv.y * 9 + abs(u - .5)) - .5)), saturate(1.4 - fwidth(i.uv.y) * 9));
                a *= lerp(.72, 1, groove) * lerp(lerp(.45, 1.1, stand), block * (.7 + .5 * soft), i.c.r);
                half3 to = lerp(half3(.20, .20, .21), half3(.34, .26, .19), i.c.r);
                half3 o = lerp(half3(1, 1, 1), to, saturate(a));
                UNITY_APPLY_FOG_COLOR(i.fogCoord, o, half4(1, 1, 1, 1));
                return half4(o, 1);
            }
            ENDCG
        }
    }
}
