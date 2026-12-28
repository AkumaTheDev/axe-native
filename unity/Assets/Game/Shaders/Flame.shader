// The jetpack's flame: hot core, orange skirt, licking downwards.
Shader "Axe/Flame"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 v : TEXCOORD2; };
            v2f vert (appdata_base i)
            {
                v2f o;
                float down = saturate(-i.vertex.y / .28);
                i.vertex.xz += float2(sin(_Time.y * 38 + down * 9), cos(_Time.y * 31 + down * 8)) * .012 * down * down;
                o.pos = UnityObjectToClipPos(i.vertex);
                o.uv = float2(i.texcoord.x, down);
                o.n = UnityObjectToWorldNormal(i.normal);
                o.v = WorldSpaceViewDir(i.vertex);
                return o;
            }
            half4 frag (v2f i) : SV_Target
            {
                half face = abs(dot(normalize(i.n), normalize(i.v)));
                half lick = .75 + .25 * sin(i.uv.y * 34 - _Time.y * 70);
                half a = pow(face, 1.6) * pow(1 - i.uv.y, 1.3) * lick;
                half3 c = lerp(half3(1.6, .42, .06), half3(1.9, 1.35, .6), saturate(a * 1.5 - i.uv.y * .5));
                return half4(c * a * 1.5, 1);
            }
            ENDCG
        }
    }
}
