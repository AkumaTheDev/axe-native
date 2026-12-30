// What rushes past while he rides is drawn out along its way over the picture, as a film camera sees it. Passes: 0 how far away things are and
// 1 what goes along with the camera (drawn small, Relief.cs), 2 the picture in half size without what goes along, 3 how far each spot goes over the
// picture, 4 and 5 the longest way in each tile and round it, 6 the drawing out: every spot takes from another only what really passes over it,
// a near trunk over the forest behind it and never the other way round (after McGuire 2012 and Guertin 2014).
Shader "Hidden/Axe/Rush"
{
    Properties { _MainTex ("", 2D) = "black" {} _Cut ("", 2D) = "white" {} _Least ("", Float) = 0 }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _Cut;
    float _Least;
    struct on { float4 vertex : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
    struct off { float4 pos : SV_POSITION; float3 far : TEXCOORD0; };
    off place (on v)
    {
        off o;
        UNITY_SETUP_INSTANCE_ID(v);
        o.pos = UnityObjectToClipPos(v.vertex);
        o.far = float3(-UnityObjectToViewPos(v.vertex.xyz).z, v.uv);
        return o;
    }
    // boughs are flat cards: only where there are needles is there anything
    float4 far (off i) : SV_Target { clip(tex2D(_Cut, i.far.yz).a - _Least); return float4(i.far.x, 0, 0, 1); }
    float4 along (off i) : SV_Target { return float4(i.far.x, 1, 0, 1); }

    sampler2D _MainTex;
    sampler2D_float _Relief;
    float4 _MainTex_TexelSize, _Relief_TexelSize;
    // the camera now (its right and up as long as half the picture is wide and high, a metre before it), and as it was: where, and its turn
    float3 _Fore, _Right, _Up, _Went, _Fore0, _Right0, _Up0;
    float _Wide, _Most;

    half4 without (v2f_img i) : SV_Target
    {
        float4 d = _MainTex_TexelSize.xyxy * float4(-.5, -.5, .5, .5);
        half3 c = (tex2D(_MainTex, i.uv + d.xy).rgb + tex2D(_MainTex, i.uv + d.zy).rgb + tex2D(_MainTex, i.uv + d.xw).rgb + tex2D(_MainTex, i.uv + d.zw).rgb) * .25;
        half w = max(1 - saturate(tex2D(_Relief, i.uv).g * 1.6), .002);
        return half4(min(c, 8) * w, w);
    }

    // how far this spot has gone over the picture while the shutter was open, in picture heights across and up
    float2 went (float2 uv, float dist)
    {
        float2 s = uv * 2 - 1;
        float3 p = (_Fore + _Right * s.x + _Up * s.y) * dist + _Went;
        float z = max(dot(p, _Fore0), .15);
        float2 was = float2(dot(p, _Right0), dot(p, _Up0)) / z;
        float2 v = (s - was) * .5;
        v.x *= _Wide;
        return v * min(1, _Most / max(length(v), 1e-5));
    }
    // its way (picture heights), how far off it is, and whether it goes along
    float4 ways (v2f_img i) : SV_Target
    {
        float2 a = tex2D(_Relief, i.uv).rg;
        return float4(went(i.uv, a.r) * (1 - saturate(a.g * 1.6)), a.r, a.g);
    }
    float2 longer (float2 a, float2 b) { return dot(b, b) > dot(a, a) ? b : a; }
    float4 tiles (v2f_img i) : SV_Target
    {
        float2 v = 0;
        for (int y = 0; y < 12; y++) for (int x = 0; x < 12; x++) v = longer(v, tex2Dlod(_MainTex, float4(i.uv + (float2(x, y) - 5.5) * _MainTex_TexelSize.xy, 0, 0)).rg);
        return float4(v, 0, 0);
    }
    float4 round_ (v2f_img i) : SV_Target
    {
        float2 v = 0;
        for (int y = -1; y < 2; y++) for (int x = -1; x < 2; x++) v = longer(v, tex2Dlod(_MainTex, float4(i.uv + float2(x, y) * _MainTex_TexelSize.xy, 0, 0)).rg);
        return float4(v, 0, 0);
    }
    sampler2D_float _Ways, _Tiles;
    float4 _Tiles_TexelSize;
    // 1 where a is in front of b or as far off
    float before (float a, float b) { return saturate(1 - (a - b) / (.15 + .06 * min(a, b))); }
    half4 drawn (v2f_img i) : SV_Target
    {
        float dither = frac(52.9829189 * frac(dot(i.pos.xy, float2(.06711056, .00583715))));
        float4 me = tex2D(_Ways, i.uv);
        // (the tiles' own edges are not to be seen)
        float2 most = tex2D(_Tiles, i.uv + (frac(dither * float2(7.13, 11.7)) - .5) * _Tiles_TexelSize.xy * .8).rg;
        float far_ = length(most), own = length(me.xy);
        half4 mid = tex2D(_MainTex, i.uv);
        if (far_ < .0015) return half4(mid.rgb / max(mid.a, .0001), 0);
        const int N = 12;
        float2 wide = float2(1 / _Wide, 1);
        // what it keeps of itself: the longer its own way, the less
        float keep = .0022 / max(own, .0022), all = keep;
        half4 sum = mid * keep;
        for (int j = 0; j < N; j++)
        {
            float k = (j + .5 + (dither - .5) * .9) / N - .5;
            // by turns along its own way and along that of the fastest thing near it
            float2 way = (j & 1) ? me.xy : most, d = way * k;
            float off_ = length(d);
            float2 at = i.uv + d * wide;
            float4 it = tex2Dlod(_Ways, float4(at, 0, 0));
            float its = length(it.xy) * .5 + 1e-5, mine = own * .5 + 1e-5;
            // it passes over this spot; or this spot is itself on its way and shows what is behind
            float a = before(it.z, me.z) * saturate(1 - off_ / its) + before(me.z, it.z) * saturate(1 - off_ / mine) + 2 * (1 - smoothstep(.95 * its, 1.05 * its, off_)) * (1 - smoothstep(.95 * mine, 1.05 * mine, off_));
            a *= (1 - saturate(it.w * 1.6)) / N * 2;
            sum += tex2Dlod(_MainTex, float4(at, 0, 0)) * a;
            all += a;
        }
        return half4(sum.rgb / max(sum.a, .0001), saturate((all - keep) / all * 1.6) * saturate((far_ - .0015) * 260) * (1 - saturate(me.w * 1.6)));
    }
    ENDCG
    SubShader
    {
        Pass { Cull Off ZWrite On ZTest LEqual
            CGPROGRAM
            #pragma vertex place
            #pragma fragment far
            #pragma multi_compile_instancing
            ENDCG }
        Pass { Cull Off ZWrite On ZTest LEqual
            CGPROGRAM
            #pragma vertex place
            #pragma fragment along
            ENDCG }
        Pass { Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment without
            #pragma target 3.0
            ENDCG }
        Pass { Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment ways
            #pragma target 3.0
            ENDCG }
        Pass { Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment tiles
            #pragma target 3.0
            ENDCG }
        Pass { Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment round_
            #pragma target 3.0
            ENDCG }
        Pass { Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment drawn
            #pragma target 3.0
            ENDCG }
    }
}
