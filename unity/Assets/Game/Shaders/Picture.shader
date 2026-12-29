// A far tree: four pictures of it, one for each side, standing crosswise and one lying flat for when he flies over. The light is already in them.
Shader "Axe/Picture"
{
    Properties { _MainTex ("Pictures", 2D) = "white" {} _Cutoff ("Cutoff", Float) = .4 }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Back
        Pass
        {
            AlphaToMask On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half _Cutoff;
            struct a2v { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half face : TEXCOORD1; UNITY_FOG_COORDS(2) };
            v2f vert (a2v v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                float3 root = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz, n = normalize(mul((float3x3)unity_ObjectToWorld, v.normal)), to = normalize(_WorldSpaceCameraPos - root - float3(0, 5, 0));
                // a picture seen on its edge fades out
                o.face = saturate(abs(dot(n, to)) * 4 - .35);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            half4 frag (v2f i) : SV_Target
            {
                half4 c = tex2D(_MainTex, i.uv);
                c.a = saturate((c.a - _Cutoff) / max(fwidth(c.a), .0001) + .5) * i.face;
                clip(c.a - .06);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
}
