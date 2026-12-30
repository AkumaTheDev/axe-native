// The car's windows and lamp covers: dark glass that mirrors the forest, more so the flatter one looks at it.
Shader "Axe/CarGlass"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-20" }
        CGPROGRAM
        #pragma surface surf Standard alpha:premul vertex:vert nolightmap nodynlightmap nodirlightmap noshadow
        #pragma target 3.5
        // colour, and how much of what is behind it is kept back
        float4 _CarLook[80];
        struct Input { float4 look; float3 viewDir; };
        void vert (inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.look = _CarLook[(int)(v.texcoord.z + .5)]; }
        void surf (Input i, inout SurfaceOutputStandard o)
        {
            o.Albedo = i.look.rgb;
            o.Smoothness = .96;
            half flat_ = 1 - saturate(dot(normalize(i.viewDir), o.Normal));
            o.Alpha = saturate(i.look.a + .5 * flat_ * flat_ * flat_);
        }
        ENDCG
    }
}
