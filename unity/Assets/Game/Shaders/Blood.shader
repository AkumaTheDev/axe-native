// Blood lying on floors and walls: matte, lit like what it lies on, spreading if it is a pool, drying brown with time (00's fx/blood.ts).
// Each stain is four corners at its middle, told how far out they go; the shader does the rest, so a stain costs nothing once it lies.
Shader "Axe/Blood"
{
    Properties { _MainTex ("Splats", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="AlphaTest+21" "IgnoreProjector"="True" }
        Offset -3, -3
        ZWrite Off
        CGPROGRAM
        #pragma surface surf Lambert decal:blend vertex:vert
        #pragma target 3.0
        sampler2D _MainTex;
        float _Now;
        struct Input { float2 cell; float3 kind; };
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            // texcoord1: when it landed, how long it lasts, how long it fades, how strong; texcoord2: the corner, when it dries
            float age = max(0, _Now - v.texcoord1.x), p = saturate(age / 7);
            float size = lerp(v.color.r, 1, 1 - (1 - p) * (1 - p)) * step(age, v.texcoord1.y);
            float3 side = cross(v.normal, v.tangent.xyz);
            v.vertex.xyz += (v.tangent.xyz * v.texcoord2.x + side * v.texcoord2.y) * size;
            o.cell = v.texcoord.xy;
            o.kind = float3(smoothstep(v.texcoord2.z, v.texcoord2.w, age), v.texcoord1.w * saturate((v.texcoord1.y - age) / v.texcoord1.z), v.color.g);
        }
        void surf (Input i, inout SurfaceOutput o)
        {
            half a = tex2D(_MainTex, i.cell).a * i.kind.y;
            clip(a - .02);
            // floors here are brighter than white: what little shows through a stain would wash it out
            a = 1 - pow(1 - a, 3);
            half3 c = lerp(half3(.431, .078, .063), half3(.2, .071, .039), i.kind.x);
            #ifndef UNITY_COLORSPACE_GAMMA
            c = GammaToLinearSpace(c);
            #endif
            // half its own colour, as 00's, which no light touches; half lit, so that it is dark in the dark
            o.Albedo = c * .5;
            o.Emission = c * .35;
            o.Alpha = a;
        }
        ENDCG
    }
}
