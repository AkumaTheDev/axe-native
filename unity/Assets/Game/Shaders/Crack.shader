// The faces of a crack, from one side of the glass to the other: they catch the light and mirror it, so a crack is a thin bright line seen
// straight on and a shining band seen from the side. The line never gets thinner than the screen can show.
Shader "Axe/Crack"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+1" }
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
            struct v2f { float4 pos : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_FOG_COORDS(1) };
            // normal: across the crack in the plane of the glass; uv.x: which face of the pane, uv.y: to which side it slants
            v2f vert (appdata_full v)
            {
                v2f o;
                float4 at = UnityObjectToClipPos(v.vertex), by = UnityObjectToClipPos(float4(v.vertex.xyz + v.normal * .001, 1));
                float px = length((by.xy / by.w - at.xy / at.w) * _ScreenParams.xy) * .5;
                // how many millimetres one screen pixel is, across the crack
                float mm = 1 / max(px, 1e-4), least = min(.60 * mm, 40);
                float4 q = v.vertex;
                q.xyz += v.normal * (v.texcoord.x * v.texcoord.y * least * .001);
                o.pos = UnityObjectToClipPos(q);
                float3 w = mul(unity_ObjectToWorld, q).xyz, view = normalize(_WorldSpaceCameraPos - w), n = UnityObjectToWorldNormal(v.normal);
                half3 sky = ShadeSH9(half4(0, 1, 0, 1)), l = _WorldSpaceLightPos0.xyz;
                half side = abs(dot(n, view)), sun = pow(saturate(dot(reflect(-l, n), view) * .5 + .5), 6) + pow(saturate(dot(reflect(-l, -n), view) * .5 + .5), 6);
                // far off a line covers less than its pixel: it fades instead
                half thin = saturate(lerp(1, 2.2 / max(mm, .001), .75));
                half a = v.color.a * thin * (.62 + .30 * side);
                o.c = half4((dot(sky, .333) * half3(.86, 1, .99) * 1.05 + _LightColor0.rgb * (.05 + .6 * sun)) * a, a * .8);
                o.uv = v.texcoord.xy;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            half4 frag (v2f i) : SV_Target
            {
                half4 c = i.c;
                // one flank of the break mirrors the light, the other one lets none through: so it is seen on white and on dark alike
                c.rgb *= i.uv.x * i.uv.y > 0 ? 1.15 : .30;
                UNITY_APPLY_FOG_COLOR(i.fogCoord, c, unity_FogColor * c.a);
                return c;
            }
            ENDCG
        }
    }
}
