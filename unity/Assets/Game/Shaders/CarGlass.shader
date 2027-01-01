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
        // how far each side window is down (driver, behind him, beside him, behind that one), 0 to 1
        float4 _CarDrop;
        // how far in and down such a window goes
        float4 _CarPane;
        // pane: how clear its edge is, and how high above the door's sill this spot of a side window is
        struct Input { float4 look; float3 viewDir; float3 worldNormal; float2 pane; };
        void vert (inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.look = _CarLook[(int)(v.texcoord.z + .5)]; 
            o.pane = float2(v.color.g, 1);
            int w = (int)(v.texcoord1.x + .5);
            if (w > 0)
            {
                // it slides into the door along its own slant
                float d = _CarDrop[w - 1];
                v.vertex.xyz += float3(w <= 2 ? -_CarPane.x : _CarPane.x, -_CarPane.y, 0) * d;
                o.pane.y = v.texcoord1.y + .01 * (1 - d) - _CarPane.y * d;
            }
        }
        void surf (Input i, inout SurfaceOutputStandard o)
        {
            clip(i.pane.y);
            o.Albedo = i.look.rgb;
            // (its rims mirror nothing, or they stand as white dots: Car.shader)
            float3 n = normalize(i.worldNormal);
            half thin = saturate(max(1 - i.pane.x, (length(ddx(n)) + length(ddy(n))) * 4 - .1));
            o.Smoothness = .96 - .8 * thin;
            half flat_ = 1 - saturate(dot(normalize(i.viewDir), o.Normal));
            flat_ *= 1 - .5 * thin;
            o.Alpha = saturate(i.look.a + .5 * flat_ * flat_ * flat_);
        }
        ENDCG
    }
}
