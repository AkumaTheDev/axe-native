// Slivers and dice of glass lying about: clear, with bright edges, and now and then one that throws the sun into the eye.
Shader "Axe/Bits"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-1" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "UnityLightingCommon.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; half edge : TEXCOORD2; UNITY_FOG_COORDS(3) };
            v2f vert (appdata_full v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; o.n = UnityObjectToWorldNormal(v.normal); o.edge = 1 - abs(v.normal.y);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            half4 frag (v2f i) : SV_Target
            {
                float3 v = normalize(_WorldSpaceCameraPos - i.w), n = normalize(i.n), l = _WorldSpaceLightPos0.xyz;
                half f = .06 + .94 * pow(1 - saturate(dot(v, n)), 4);
                half3 sky = ShadeSH9(half4(reflect(-v, n), 1)) * 1.3;
                half glint = pow(saturate(dot(n, normalize(l + v))), 260) * 5;
                half a = saturate(.16 + f * .7 + saturate(i.edge) * .45);
                half4 c = half4(sky * half3(.86, 1, .97) * a + _LightColor0.rgb * (glint + .10 * a), a);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, c, unity_FogColor * c.a);
                return c;
            }
            ENDCG
        }
    }
}
