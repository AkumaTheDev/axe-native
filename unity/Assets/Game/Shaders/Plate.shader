// A number plate: black letters under clear plastic, on a sheet of small cells that throws light back to where it came from.
Shader "Axe/Plate"
{
    Properties
    {
        _MainTex ("What is black", 2D) = "black" {}
        _Sheet ("Its sheet", Vector) = (.9, .9, .88, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard nolightmap nodynlightmap nodirlightmap
        #pragma target 3.0
        sampler2D _MainTex;
        float4 _Sheet;
        struct Input { float2 uv_MainTex; float3 viewDir; float4 color : COLOR; };

        // how near to the rim of its six-sided cell a point is: 0 in the middle, .5 on the rim
        float Cell(float2 p)
        {
            const float2 s = float2(1, 1.7320508);
            float2 a = p - (floor(p / s) + .5) * s;
            float2 b = p - (floor(p / s - .5) + 1) * s;
            float2 q = abs(dot(a, a) < dot(b, b) ? a : b);
            return max(dot(q, s * .5), q.x);
        }

        void surf (Input i, inout SurfaceOutputStandard o)
        {
            half3 sheet = _Sheet.rgb;
            half ink = tex2D(_MainTex, i.uv_MainTex).r * i.color.r;
            // the cells, 2.4 mm wide, seen only from near by
            float2 p = i.uv_MainTex * float2(.520, .111) / .0024;
            half seen = saturate(1.6 - 2.5 * max(fwidth(p.x), fwidth(p.y))) * i.color.r;
            half rim = smoothstep(.40, .48, Cell(p)) * seen;
            half3 c = sheet * (.93 - .10 * rim);
            // road dirt that gathers along the foot
            c *= 1 - .16 * i.color.r * saturate(1 - i.uv_MainTex.y * 5);
            c = lerp(c, half3(.006, .006, .007), ink);
            // the cut edge of clear plastic, and the caps with their dark foot
            c = lerp(c, sheet * .55 + .10, i.color.g);
            c = lerp(c, sheet * i.color.b * .9, saturate(i.color.b * 4) * (1 - i.color.r) * (1 - i.color.g));
            o.Albedo = c;
            half back = pow(saturate(dot(normalize(i.viewDir), _WorldSpaceLightPos0.xyz)), 6);
            o.Emission = c * (.09 + .16 * back * i.color.r);
            o.Smoothness = lerp(.86, .5, i.color.b);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
