// The light over the place a box goes to: light only, through the mist, so it can be found from far off.
Shader "Axe/Beacon"
{
    Properties { _Color ("Colour", Color) = (.16,.62,1,1) }
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            Offset -1, -1
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Color;
            struct v2f { float4 pos : SV_POSITION; half4 c : COLOR; };
            v2f vert (appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                // the column, seen from inside, is nearly nothing
                float d = distance(_WorldSpaceCameraPos.xz, unity_ObjectToWorld._m03_m23);
                half near = saturate((d - 1.2) / 2.5) * .85 + .15;
                // it thins out towards its sides, as light in mist does
                float2 to = normalize(_WorldSpaceCameraPos.xz - mul(unity_ObjectToWorld, v.vertex).xz + 1e-4);
                half face = abs(dot(to, normalize(UnityObjectToWorldNormal(v.normal).xz)));
                near *= face * face * .8;
                o.c = half4(_Color.rgb * (v.color.a * lerp(1, near, v.color.r) * (.88 + .12 * sin(_Time.y * 2.4))), 1);
                return o;
            }
            half4 frag (v2f i) : SV_Target { return i.c; }
            ENDCG
        }
    }
    // cannot fall back: it is light
}
