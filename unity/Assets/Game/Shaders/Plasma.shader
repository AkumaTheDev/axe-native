// The sticky bomb: a ball of restless blue plasma, white in the middle. _Shell 1: a thin wave racing outwards instead.
Shader "Axe/Plasma"
{
    Properties { _Color ("Colour", Color) = (.35,.75,1.6,1) _Noise ("Noise", 3D) = "gray" {} _Glow ("Glow", Float) = 1 _Shell ("Shell", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent+11" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend One One
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            half4 _Color;
            half _Glow, _Shell;
            sampler3D _Noise;
            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 v : TEXCOORD1; float3 at : TEXCOORD2; };
            v2f vert (appdata_base i) { v2f o; o.pos = UnityObjectToClipPos(i.vertex); o.n = UnityObjectToWorldNormal(i.normal); o.v = WorldSpaceViewDir(i.vertex); o.at = i.vertex.xyz; return o; }
            half4 frag (v2f i) : SV_Target
            {
                half face = saturate(dot(normalize(i.n), normalize(i.v)));
                half n = tex3D(_Noise, i.at * 1.1 + _Time.y * float3(.31, .5, .23)).r;
                half veins = saturate(1 - abs(n - .5) * 9);
                half3 ball = _Color.rgb * (.35 + veins * 1.6 + pow(face, 3) * 1.1) * saturate(face * 5) + pow(face, 6) * half3(.8, .95, 1.1) * 1.4;
                half3 shell = _Color.rgb * pow(1 - face, 2.5) * saturate(face * 6) * (.6 + veins) * 3;
                return half4(lerp(ball, shell, _Shell) * _Glow, 1);
            }
            ENDCG
        }
    }
}
