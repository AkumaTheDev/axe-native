// The traffic lights: one picture for all their parts (blender/signals.py). In the corners' colour stands which lamp a face belongs to:
// 1 red, 2 amber, 3 green, 4 the red man, 5 the green man, 6 WAIT. What burns is told by the crossing (Signals.cs).
Shader "Axe/Signal"
{
    Properties
    {
        _MainTex ("Colour", 2D) = "white" {}
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _RoughTex ("Rough", 2D) = "white" {}
        _Cars ("Red, amber, green", Vector) = (1,0,0,0)
        _Walk ("Red man, green man, wait", Vector) = (1,0,1,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow dithercrossfade
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap, _RoughTex;
        half4 _Cars, _Walk;
        struct Input { float2 uv_MainTex; float4 color : COLOR; };
        void surf (Input i, inout SurfaceOutputStandard o)
        {
            half3 c = tex2D(_MainTex, i.uv_MainTex).rgb;
            half id = floor(i.color.r * 10 + .5);
            half lamp = step(.5, id);
            half on = id < 3.5 ? dot(_Cars.xyz, half3(id == 1, id == 2, id == 3)) : dot(_Walk.xyz, half3(id == 4, id == 5, id == 6));
            on *= lamp;
            // a lamp that is off is dark glass; one that burns is brighter than the day
            o.Albedo = c * lerp(1, .22, lamp);
            o.Emission = c * (on * 2.1) + on * c * c * .8;
            o.Normal = UnpackNormal(tex2D(_BumpMap, i.uv_MainTex));
            o.Smoothness = (1 - tex2D(_RoughTex, i.uv_MainTex).g) * .85;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
