// Soft dark patch where a shoe meets the ground.
Shader "Axe/Blob"
{
    Properties { _Dark ("Dark", Range(0,1)) = .6 }
    SubShader
    {
        Tags { "Queue"="AlphaTest+15" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend Zero SrcColor
            ZWrite Off
            Cull Off
            Offset -3, -3
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half _Dark;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy * 2 - 1; return o; }
            half4 frag (v2f i) : SV_Target { half r = saturate(1 - length(i.uv)); return half4((1 - _Dark * r * r * (3 - 2 * r)).xxx, 1); }
            ENDCG
        }
    }
}
