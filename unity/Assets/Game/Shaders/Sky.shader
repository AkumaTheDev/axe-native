// The air over the forest: the game's own mist, lighter upwards, with a glow where the sun is. No trees in it: every tree there is stands in
// the world, or they would be seen to be of another size and another make.
Shader "Axe/Sky"
{
    Properties
    {
        _Mist ("Mist", Color) = (.7,.7,.65,1)
        _SunDir ("To the sun", Vector) = (0,.5,1,0)
        _SunTint ("Sun", Color) = (1,.86,.66,1)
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
            half4 _Mist, _SunTint;
            float4 _SunDir;
            half _AxeHigh;
            struct v2f { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.d = v.vertex.xyz; return o; }
            half4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.d);
                float up = asin(clamp(d.y, -1, 1)) / 3.14159265;
                // the mist is thinner above: more light comes through it, a little cooler
                half3 c = lerp(_Mist.rgb, _Mist.rgb * half3(1.16, 1.20, 1.25), smoothstep(.02, .34, up));
                // over the treetops there is open sky above the mist
                c = lerp(c, lerp(_Mist.rgb, half3(.20, .37, .62), smoothstep(-.03, .22, up)), _AxeHigh);
                half s = saturate(dot(d, normalize(_SunDir.xyz)));
                c += _SunTint.rgb * (pow(s, 220) * 2.2 + pow(s, 14) * .38 + pow(s, 3) * .10);
                return half4(c, 1);
            }
            ENDCG
        }
    }
}
