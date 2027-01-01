// The picture of the world laid on a finer screen: edges that the stretching would soften are drawn a little firmer, never past the
// brightest and darkest spot beside them, so nothing gets a rim.
Shader "Hidden/Axe/Sharp"
{
    Properties { _MainTex ("", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            half _AxePlain;
            half4 frag (v2f_img i) : SV_Target
            {
                float2 d = _MainTex_TexelSize.xy;
                half3 c = tex2D(_MainTex, i.uv).rgb;
                if (_AxePlain > .5) return half4(c, 1);
                half3 n = tex2D(_MainTex, i.uv + float2(0, d.y)).rgb, s = tex2D(_MainTex, i.uv - float2(0, d.y)).rgb;
                half3 e = tex2D(_MainTex, i.uv + float2(d.x, 0)).rgb, w = tex2D(_MainTex, i.uv - float2(d.x, 0)).rgb;
                half3 lo = min(c, min(min(n, s), min(e, w))), hi = max(c, max(max(n, s), max(e, w)));
                return half4(clamp(c + (c * 4 - n - s - e - w) * .16, lo, hi), 1);
            }
            ENDCG
        }
    }
}
