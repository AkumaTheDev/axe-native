Shader "Hidden/Axe/Film"
{
    Properties { _MainTex ("", 2D) = "black" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _Glow, _Glow2, _Rays, _Rush;
    half _Rushes;
    float4 _Sun;
    half3 _SunTint;
    float4 _MainTex_TexelSize;
    half _Expose;
    float4 _Heat;
    float _Wide;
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
    // sun shafts: the bright gaps between the trees smeared away from the sun
    half4 gaps (v2f_img i) : SV_Target
    {
        half3 c = min(box(i.uv), 4);
        half2 d = (i.uv - _Sun.xy) * half2(_Sun.w, 1);
        return half4((saturate(dot(c, .333) - .62) * 1.6 * saturate(1.25 - length(d))).xxx, 1);
    }
    half4 shafts (v2f_img i) : SV_Target
    {
        float2 step = (_Sun.xy - i.uv) * (_Sun.z / 12);
        float2 u = i.uv + step * frac(52.98 * frac(dot(i.pos.xy, float2(.0671, .00584))));
        half s = 0, w = 1, n = 0;
        for (int k = 0; k < 12; k++) { s += tex2D(_MainTex, u).r * w; n += w; w *= .93; u += step; }
        return half4((s / n).xxx, 1);
    }
    // the finished picture, small and soft: what is seen through the glass of the buttons (css blur of 8 px). _Soft: one step, half a width of its bell
    float2 _Soft;
    half4 frost (v2f_img i) : SV_Target
    {
        half3 c = tex2D(_MainTex, i.uv).rgb;
        half w = 1;
        for (int k = 1; k < 7; k++) { half b = exp(-k * k * .125); c += (tex2D(_MainTex, i.uv + _Soft * k).rgb + tex2D(_MainTex, i.uv - _Soft * k).rgb) * b; w += 2 * b; }
        return half4(c / w, 1);
    }
    half4 film (v2f_img i) : SV_Target
    {
        // hot air under a burning jetpack bends what is seen through it
        float2 far = (i.uv - _Heat.xy) * float2(_Wide, 1) / max(_Heat.z, .001);
        float hot = _Heat.w * exp(-dot(far, far) * 1.6), t = _Time.y;
        i.uv += hot * _Heat.z * .009 * float2(sin(far.y * 19 + t * 41) + sin(far.y * 31 - far.x * 11 + t * 67), cos(far.x * 23 + far.y * 17 + t * 53));
        half3 c = tex2D(_MainTex, i.uv).rgb;
        // what rushes by while he rides (Rush.cs)
        if (_Rushes > 0) { half4 r = tex2D(_Rush, i.uv); c = lerp(c, r.rgb, r.a); }
        c += tex2D(_Glow, i.uv).rgb * .35 + tex2D(_Glow2, i.uv).rgb * .3;
        c += tex2D(_Rays, i.uv).r * _SunTint;
        half l = dot(c, half3(.3, .59, .11));
        // cool shadows, warm light, a little more colour
        c = lerp(l.xxx, c, .98) * lerp(half3(.95, 1.0, 1.06), half3(1.04, 1.0, .95), saturate(l * 1.6));
        c = max(c, 0) * _Expose;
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
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment gaps
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment shafts
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frost
            ENDCG }
    }
}
