// The wire of a fence: thinner than a dot from a little way off, so it is mixed in by how much of a dot it covers and never flickers.
Shader "Axe/Wire"
{
    Properties { _MainTex ("Colour", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-20" "IgnoreProjector"="True" }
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
            #include "Lighting.cginc"
            sampler2D _MainTex;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half3 light : TEXCOORD1; UNITY_FOG_COORDS(2) };
            v2f vert (appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                // its light was worked out beforehand (the square root of a quarter of it), and a little of the sun on a round wire
                o.light = v.color.rgb * v.color.rgb * 4 + _LightColor0.rgb * .3;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            half4 frag (v2f i) : SV_Target
            {
                half4 c = tex2D(_MainTex, i.uv);
                c.rgb *= i.light * c.a;
                UNITY_APPLY_FOG_COLOR(i.fogCoord, c, unity_FogColor * c.a);
                return c;
            }
            ENDCG
        }
    }
}
