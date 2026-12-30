// A pane that is broken but still hangs together, and the pieces that fell out of it: as Glass.shader, but every piece leans a little its own
// way and mirrors something else; where it was crushed (the colour's alpha) it is white.
Shader "Axe/Cracked"
{
    Properties
    {
        _Room ("The room", Cube) = "black" {}
        _Tint ("Tint", Color) = (.75,.85,.85,.10)
        _Noise ("Noise", 3D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Blend One OneMinusSrcAlpha
            ZWrite Off Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "UnityLightingCommon.cginc"
            samplerCUBE _Room;
            sampler3D _Noise;
            half4 _Tint;
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float3 o : TEXCOORD2; half frost : TEXCOORD3; half3 lit : TEXCOORD4; UNITY_FOG_COORDS(5) };
            v2f vert (appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.w = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.n = UnityObjectToWorldNormal(v.normal);
                o.o = v.vertex.xyz;
                o.frost = v.color.a;
                // crushed glass scatters whatever light there is on either side of it
                o.lit = ShadeSH9(half4(0, .6, 0, 1)) + _LightColor0.rgb * (.18 + .35 * abs(dot(o.n, _WorldSpaceLightPos0.xyz)));
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            half4 frag (v2f i) : SV_Target
            {
                float3 v = normalize(i.w - _WorldSpaceCameraPos), n = normalize(i.n);
                half f = .05 + .95 * pow(1 - abs(dot(v, n)), 5);
                half3 room = texCUBElod(_Room, float4(reflect(v, n), .5)).rgb;
                half glint = pow(abs(dot(normalize(_WorldSpaceLightPos0.xyz - v), n)), 700) * 3;
                half4 c = half4(room * f + _Tint.rgb * _Tint.a * .35 + _LightColor0.rgb * glint, saturate(_Tint.a + f * .7 + glint));
                half grain = tex3D(_Noise, float3(i.o.xy * 38, .3)).r * .6 + tex3D(_Noise, float3(i.o.xy * 120, .7)).r * .4;
                half k = saturate(i.frost * (.45 + 1.1 * (grain - .15)));
                c = lerp(c, half4(i.lit * .82, .93), k);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, c, unity_FogColor * c.a);
                return c;
            }
            ENDCG
        }
    }
}
