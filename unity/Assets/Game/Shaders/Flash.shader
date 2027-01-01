// The fire at a barrel's mouth (a ragged star) and a round's glowing line: light only, added to what is behind it.
Shader "Axe/Flash"
{
    Properties { _Color ("Colour", Color) = (1,.78,.42,1) _Power ("Power", Float) = 3 _Line ("Line", Float) = 0 _Edge ("Edge", Color) = (1,.34,.06,1) }
    SubShader
    {
        Tags { "Queue"="Transparent+14" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            half4 _Color, _Edge;
            half _Power, _Line;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; };
            v2f vert (appdata_full v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy * 2 - 1; o.c = _Line > .5 ? v.color : half4(1,1,1,1); return o; }
            half4 frag (v2f i) : SV_Target
            {
                if (_Line > .5) { half k = saturate(1 - abs(i.uv.y)); return half4(_Color.rgb * i.c.rgb * (i.c.a * k * k * _Power), 1); }
                float r = length(i.uv), a = atan2(i.uv.y, i.uv.x);
                float reach = .34 + .30 * pow(abs(cos(a * 2.5 + .4)), 5) + .22 * pow(abs(cos(a * 3.5 + 1.9)), 7);
                half k = saturate(1 - r / reach), core = saturate(1 - r * 3.2);
                half3 c = lerp(_Edge.rgb, _Color.rgb, k) * k * k * _Power + half3(1, .93, .8) * core * _Power * 1.4;
                return half4(c, 1);
            }
            ENDCG
        }
    }
}
