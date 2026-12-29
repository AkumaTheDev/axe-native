// Shop windows and fridge doors: clear straight on, mirroring at a slant.
Shader "Axe/Glass"
{
    Properties
    {
        _MainTex ("Colour", 2D) = "white" {}
        _Room ("The room", Cube) = "black" {}
        _Tint ("Tint", Color) = (.75,.85,.85,.10)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma target 3.0
            #include "UnityCG.cginc"
            samplerCUBE _Room;
            half4 _Tint;
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; UNITY_FOG_COORDS(2) };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; o.n = UnityObjectToWorldNormal(v.normal); UNITY_TRANSFER_FOG(o, o.pos); return o; }
            half4 frag (v2f i) : SV_Target
            {
                float3 v = normalize(i.w - _WorldSpaceCameraPos), n = normalize(i.n);
                half f = .05 + .95 * pow(1 - abs(dot(v, n)), 5);
                half3 room = texCUBElod(_Room, float4(reflect(v, n), 1)).rgb;
                half4 c = half4(room * f + _Tint.rgb * _Tint.a * .35, saturate(_Tint.a + f * .7));
                UNITY_APPLY_FOG_COLOR(i.fogCoord, c, unity_FogColor * c.a);
                return c;
            }
            ENDCG
        }
    }
}
