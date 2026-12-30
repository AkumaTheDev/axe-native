// Axe's particle axe: every point a small round white dot with a soft glow round it. A point is four corners at one place; uv says which.
Shader "Axe/Spark"
{
    Properties { _Dot ("Dot (m)", Float) = .0032 _Glow ("Glow (m)", Float) = .0085 _Strong ("Glow strength", Float) = .34 }
    CGINCLUDE
    #include "UnityCG.cginc"
    float _Dot, _Glow, _Strong;
    struct a2v { float4 pos : POSITION; float2 uv : TEXCOORD0; };
    struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
    // never less than so many of the screen's pixels, or the far ones would flicker
    v2f Dots (a2v v, float size, float least)
    {
        v2f o;
        o.pos = UnityObjectToClipPos(v.pos);
        float2 half_ = size * .5 * abs(float2(UNITY_MATRIX_P._m00, UNITY_MATRIX_P._m11));
        float w = UNITY_MATRIX_P._m33 > .5 ? 1 : o.pos.w;
        o.pos.xy += (v.uv * 2 - 1) * max(half_, least * w / _ScreenParams.xy);
        o.uv = v.uv * 2 - 1;
        return o;
    }
    // Axe's sprite: 1 in the middle, .85 at .28, .28 at .6, nothing at the edge
    float Soft (float r) { return r < .28 ? lerp(1, .85, r / .28) : r < .6 ? lerp(.85, .28, (r - .28) / .32) : lerp(.28, 0, saturate((r - .6) / .4)); }
    ENDCG
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" }
        Cull Off
        Pass
        {
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            v2f vert (a2v v) { return Dots(v, _Dot, 1.5); }
            float4 frag (v2f i) : SV_Target { clip(1 - length(i.uv)); return 1; }
            ENDCG
        }
        Pass
        {
            Blend One One
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            v2f vert (a2v v) { return Dots(v, _Glow, 3.5); }
            float4 frag (v2f i) : SV_Target { return float4(Soft(length(i.uv)) * _Strong * float3(.86, .93, 1), 0); }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            v2f vert (a2v v) { v2f o = Dots(v, .010, 1); o.pos = UnityApplyLinearShadowBias(o.pos); return o; }
            float4 frag (v2f i) : SV_Target { clip(1 - length(i.uv)); return 0; }
            ENDCG
        }
    }
}
