// Embers and plasma: light only, added to what is behind it.
Shader "Axe/Spark"
{
    Properties { _Color ("Colour", Color) = (1,1,1,1) _Power ("Power", Float) = 6 }
    SubShader
    {
        Tags { "Queue"="Transparent+12" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Color;
            half _Power;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; };
            v2f vert (appdata_full v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy * 2 - 1; o.c = v.color; return o; }
            half4 frag (v2f i) : SV_Target { half r = saturate(1 - dot(i.uv, i.uv)); return half4(_Color.rgb * i.c.rgb * i.c.a * (r * r * _Power), 1); }
            ENDCG
        }
    }
}
