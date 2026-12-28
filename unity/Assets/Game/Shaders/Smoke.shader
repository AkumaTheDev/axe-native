// Soft round puffs, lit a little by the sun's colour.
Shader "Axe/Smoke"
{
    Properties { _Color ("Colour", Color) = (.8,.8,.78,.28) }
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Color;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; };
            v2f vert (appdata_full v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy * 2 - 1; o.c = v.color; return o; }
            half4 frag (v2f i) : SV_Target { half r = saturate(1 - dot(i.uv, i.uv)); return half4(_Color.rgb * i.c.rgb, _Color.a * i.c.a * r * r); }
            ENDCG
        }
    }
}
