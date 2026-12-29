// The misty forest photograph all round, melting into the game's own mist towards the ground, with a glow where the sun is.
Shader "Axe/Sky"
{
    Properties
    {
        _MainTex ("Forest", 2D) = "white" {}
        _Mist ("Mist", Color) = (.7,.7,.65,1)
        _SunDir ("To the sun", Vector) = (0,.5,1,0)
        _SunTint ("Sun", Color) = (1,.86,.66,1)
        _Bright ("Brightness", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half4 _Mist, _SunTint;
            float4 _SunDir;
            half _Bright, _AxeHigh;
            struct v2f { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.d = v.vertex.xyz; return o; }
            half4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.d);
                float up = asin(clamp(d.y, -1, 1)) / 3.14159265;
                float2 uv = float2(atan2(d.x, d.z) / 6.2831853 + .5, up + .5);
                half3 c = tex2Dlod(_MainTex, float4(uv, 0, 0)).rgb * _Bright * lerp(half3(1, 1, 1), _Mist.rgb / max(_Mist.g, .01), .65);
                c = lerp(_Mist.rgb, c, smoothstep(.005, .20, up) * .8);
                // over the treetops: no more trunks behind the trees, but open sky above the mist
                c = lerp(c, lerp(_Mist.rgb, half3(.25, .40, .60), smoothstep(-.01, .42, up)), _AxeHigh);
                half s = saturate(dot(d, normalize(_SunDir.xyz)));
                c += _SunTint.rgb * (pow(s, 220) * 2.2 + pow(s, 14) * .38 + pow(s, 3) * .10);
                return half4(c, 1);
            }
            ENDCG
        }
    }
}
