// What rushes past while he rides is drawn out along its way over the picture, as a film camera sees it. Passes: 0 how far away things are and
// 1 what goes along with the camera (drawn small, Relief.cs), 2 the picture in half size without what goes along, 3 the drawing out.
Shader "Hidden/Axe/Rush"
{
    Properties { _MainTex ("", 2D) = "black" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    struct on { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
    struct off { float4 pos : SV_POSITION; float far : TEXCOORD0; };
    off place (on v)
    {
        off o;
        UNITY_SETUP_INSTANCE_ID(v);
        o.pos = UnityObjectToClipPos(v.vertex);
        o.far = -UnityObjectToViewPos(v.vertex.xyz).z;
        return o;
    }
    float4 far (off i) : SV_Target { return float4(i.far, 0, 0, 1); }
    float4 along (off i) : SV_Target { return float4(i.far, 1, 0, 1); }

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
    half4 drawn (v2f_img i) : SV_Target
    {
        // the nearest thing close by counts, so that a trunk is drawn out over its own edge
        float4 e = _Relief_TexelSize.xyxy * float4(-1.2, -1.2, 1.2, 1.2);
        float2 a = tex2D(_Relief, i.uv).rg, near = a;
        float2 k[4] = { e.xy, e.zy, e.xw, e.zw };
        for (int n = 0; n < 4; n++) { float2 b = tex2D(_Relief, i.uv + k[n]).rg; if (b.g < .3 && (b.r < near.r || near.g > .3)) near = b; }
        float2 v = went(i.uv, near.r);
        float long_ = length(v);
        v.x /= _Wide;
        const int N = 11;
        half dither = frac(52.9829189 * frac(dot(i.pos.xy, float2(.06711056, .00583715))));
        half4 sum = 0;
        for (int j = 0; j < N; j++) sum += tex2Dlod(_MainTex, float4(i.uv + v * ((j + dither) / N - .5), 0, 0));
        // from two thousandths of the picture's height on it shows
        return half4(sum.rgb / max(sum.a, .0001), saturate((long_ - .0015) * 260) * (1 - saturate(a.g * 1.6)));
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
            #pragma fragment drawn
            #pragma target 3.0
            ENDCG }
    }
}
