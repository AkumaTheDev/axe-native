// Exhaust and dust: every puff is torn by moving noise, is brighter towards the sun and darker below, and thins as it ages.
// TEXCOORD0: uv, then how old it is (0-1), then its own number.
Shader "Axe/Smoke"
{
    Properties { _Color ("Colour", Color) = (.8,.8,.78,.28) _Noise ("Noise", 3D) = "gray" {} }
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            half4 _Color;
            sampler3D _Noise;
            struct a2v { float4 vertex : POSITION; half4 color : COLOR; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; half4 c : COLOR; half2 sun : TEXCOORD1; };
            v2f vert (a2v v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = float4(v.uv.xy * 2 - 1, v.uv.zw);
                o.c = v.color;
                o.sun = mul((float3x3)UNITY_MATRIX_V, _WorldSpaceLightPos0.xyz).xy;
                return o;
            }
            half4 frag (v2f i) : SV_Target
            {
                float r = length(i.uv.xy);
                float3 p = float3(i.uv.xy * .34 + i.uv.w * 7.3, i.uv.w * 3.7 + i.uv.z * .35);
                half n = tex3D(_Noise, p).r * .65 + tex3D(_Noise, p * 2.7 + .3).r * .35;
                half a = saturate((1 - r) * 1.7 - (1 - n) * (.75 + .9 * i.uv.z));
                half lit = saturate(.62 + .5 * dot(i.uv.xy, i.sun) + (n - .5) * .7);
                half3 light = _LightColor0.rgb * .55 * lit + ShadeSH9(half4(0, 1, 0, 1)) * .75;
                return half4(_Color.rgb * i.c.rgb * light, saturate(a * 1.5) * _Color.a * i.c.a);
            }
            ENDCG
        }
    }
}
