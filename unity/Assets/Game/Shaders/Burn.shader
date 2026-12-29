// Fire in the air: torn by noise, white hot at first, then orange, then a dark red that goes out.
Shader "Axe/Burn"
{
    Properties { _Noise ("Noise", 3D) = "gray" {} }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            sampler3D _Noise;
            struct a2v { float4 vertex : POSITION; half4 color : COLOR; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; half4 c : COLOR; };
            v2f vert (a2v v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = float4(v.uv.xy * 2 - 1, v.uv.zw); o.c = v.color; return o; }
            half4 frag (v2f i) : SV_Target
            {
                float r = length(i.uv.xy), age = i.uv.z;
                float3 p = float3(i.uv.xy * .42 + i.uv.w * 5.1, i.uv.w * 9.7 + age * .5);
                half n = tex3D(_Noise, p).r * .6 + tex3D(_Noise, p * 2.6 + .4).r * .4;
                half body = saturate((1 - r) * 1.9 - (1 - n) * (.55 + 1.25 * age));
                half heat = saturate(body * 1.6 * (1.15 - age));
                half3 c = lerp(half3(.55, .07, .01), half3(1, .36, .05), saturate(heat * 2));
                c = lerp(c, half3(1, .86, .52), saturate(heat * 2 - 1));
                half a = saturate(body * 3) * i.c.a;
                return half4(c * i.c.rgb * (heat * 3.2 + .25) * a, a * .55);
            }
            ENDCG
        }
    }
}
