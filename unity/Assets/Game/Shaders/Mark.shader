// The buttons and readouts: every ring, disc, bar and letter is worked out for the screen's own pixels, so none of it is
// ever a stretched picture. uv: where in the mark (px); uv2: kind, radius, line width, alpha.
Shader "Axe/Mark"
{
    Properties { _MainTex ("Letters", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZTest Always ZWrite Off Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct a2v { float4 pos : POSITION; float4 c : COLOR; float4 uv : TEXCOORD0; float4 how : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float4 how : TEXCOORD1; };
            v2f vert (a2v v) { v2f o; o.pos = UnityObjectToClipPos(v.pos); o.c = v.c; o.uv = v.uv.xy; o.how = v.how; return o; }
            float4 frag (v2f i) : SV_Target
            {
                float a = 1;
                if (i.how.x > 2.5) a = tex2D(_MainTex, i.uv).a;
                else if (i.how.x > .5)
                {
                    float d = length(i.uv);
                    // 1: a ring, 2: a disc
                    d = i.how.x < 1.5 ? abs(d - i.how.y) - i.how.z * .5 : d - i.how.y;
                    a = saturate(.5 - d);
                }
                return float4(i.c.rgb, i.c.a * a);
            }
            ENDCG
        }
    }
}
