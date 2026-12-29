// Blood in the air: small soft matte drops, and the breath of red that hangs where the hit was
Shader "Axe/Drops"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "UnityLightingCommon.cginc"
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; UNITY_FOG_COORDS(1) };
            v2f vert (appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy * 2 - 1;
                half3 c = v.color.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                c = GammaToLinearSpace(c);
                #endif
                o.c = half4(c * min(1.5, .35 + ShadeSH9(half4(0, 1, 0, 1)) + _LightColor0.rgb * .45), v.color.a);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            half4 frag (v2f i) : SV_Target
            {
                half a = pow(saturate(1 - length(i.uv)), 1.4 * .5) * i.c.a;
                clip(a - .02);
                a = i.c.a > .3 ? 1 - pow(1 - a, 3) : a;
                half4 c = half4(i.c.rgb, a);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
}
