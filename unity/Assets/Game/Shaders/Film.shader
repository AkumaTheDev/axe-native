Shader "Hidden/Axe/Film"
{
    Properties { _MainTex ("", 2D) = "black" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _Glow, _Glow2;
    float4 _MainTex_TexelSize;
    half3 box (float2 uv)
    {
        float4 d = _MainTex_TexelSize.xyxy * float4(-1, -1, 1, 1);
        return (tex2D(_MainTex, uv + d.xy).rgb + tex2D(_MainTex, uv + d.zy).rgb + tex2D(_MainTex, uv + d.xw).rgb + tex2D(_MainTex, uv + d.zw).rgb) * .25;
    }
    half4 bright (v2f_img i) : SV_Target
    {
        half3 c = min(box(i.uv), 8);
        half b = max(c.r, max(c.g, c.b));
        return half4(c * saturate((b - .85) * 1.2) , 1);
    }
    half4 blur (v2f_img i) : SV_Target { return half4(box(i.uv), 1); }
    half4 film (v2f_img i) : SV_Target
    {
        half3 c = tex2D(_MainTex, i.uv).rgb + tex2D(_Glow, i.uv).rgb * .35 + tex2D(_Glow2, i.uv).rgb * .3;
        c *= half3(1.05, 1, .93);
        c = saturate((c * (2.51 * c + .03)) / (c * (2.43 * c + .59) + .14));
        float2 p = i.uv - .5;
        c *= 1 - dot(p, p) * .75;
        return half4(c, 1);
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment bright
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment blur
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment film
            ENDCG }
    }
}
