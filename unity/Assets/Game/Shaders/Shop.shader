// The dispensary: its own pictures under the light worked out for it beforehand (second uv; the square root of a quarter of the light),
// the sun through its windows, and the room mirrored in what is polished.
Shader "Axe/Shop"
{
    Properties
    {
        _MainTex ("Colour", 2D) = "white" {}
        _LightTex ("Light", 2D) = "gray" {}
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _GlossTex ("Gloss", 2D) = "white" {}
        _Room ("The room", Cube) = "black" {}
        _Gloss ("Polish", Range(0,1)) = .2
        _Mirror ("Mirrors", Range(0,1)) = .04
        _Shine ("Gives light", Float) = 0
        _Cut ("Cut out", Float) = 0
        _RoomAt ("Room middle", Vector) = (0,0,0,0)
        _RoomHalf ("Room size", Vector) = (0,0,0,0)
        _Lamp ("Lamps", Float) = 1
        _Pull ("Stands off its wall", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull [_Cull]
        CGPROGRAM
        #pragma surface surf Shop noambient vertex:vert addshadow
        #pragma target 3.0
        sampler2D _MainTex, _LightTex, _BumpMap, _GlossTex;
        samplerCUBE _Room;
        half _Gloss, _Mirror, _Shine, _Cut, _Lamp;
        float _Pull;
        float4 _RoomAt, _RoomHalf;
        struct Input { float2 uv_MainTex; float2 baked; float4 color : COLOR; float3 worldPos; float3 worldNormal; INTERNAL_DATA };
        struct Out { fixed3 Albedo; fixed3 Normal; half3 Emission; half Specular; fixed Gloss; fixed Alpha; };
        half4 LightingShop (Out s, half3 l, half3 v, half atten)
        {
            half d = saturate(dot(s.Normal, l));
            half shine = pow(saturate(dot(s.Normal, normalize(l + v))), 8 + s.Specular * 240) * s.Gloss * (1 + s.Specular * 5);
            return half4(_LightColor0.rgb * (atten * s.Alpha) * (s.Albedo * d + shine), 1);
        }
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.baked = v.texcoord1.xy;
            // names laid on a wall come a little nearer, or a curved one cuts into them
            if (_Pull > 0)
            {
                float3 w = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                w += normalize(_WorldSpaceCameraPos - w) * _Pull;
                v.vertex.xyz = mul(unity_WorldToObject, float4(w, 1)).xyz;
            }
        }
        void surf (Input i, inout Out o)
        {
            fixed4 c = tex2D(_MainTex, i.uv_MainTex);
            clip(c.a - _Cut);
            // what is small carries its light in its corners
            half3 b = lerp(tex2D(_LightTex, i.baked).rgb, i.color.rgb, i.color.a);
            b = b * b * 4 * _Lamp;
            o.Normal = UnpackNormal(tex2D(_BumpMap, i.uv_MainTex));
            half g = _Gloss * tex2D(_GlossTex, i.uv_MainTex).g;
            float3 v = normalize(i.worldPos - _WorldSpaceCameraPos), n = WorldNormalVector(i, o.Normal), r = reflect(v, n);
            // where the mirrored ray leaves the room, seen from where the room's picture was taken
            float3 a = (_RoomAt.xyz + _RoomHalf.xyz - i.worldPos) / r, z = (_RoomAt.xyz - _RoomHalf.xyz - i.worldPos) / r, far = max(a, z);
            bool in_ = all(abs(i.worldPos - _RoomAt.xyz) < _RoomHalf.xyz);
            if (in_) r = i.worldPos + r * min(far.x, min(far.y, far.z)) - _RoomAt.xyz;
            half3 room = texCUBElod(_Room, float4(r, (1 - g) * 6)).rgb;
            half fres = _Mirror + (1 - _Mirror) * pow(1 - saturate(dot(-v, n)), 5) * g;
            o.Albedo = c.rgb;
            o.Emission = c.rgb * (b + _Shine) + room * fres * g * (in_ ? 1 : .35);
            o.Specular = g;
            o.Gloss = g * .5;
            // indoors the sun only counts where its shadows are drawn, or it would shine through the roof from afar
            float3 q = _RoomHalf.xyz - abs(i.worldPos - _RoomAt.xyz);
            o.Alpha = min(q.x, min(q.y, q.z)) > .15 ? saturate((27 - distance(_WorldSpaceCameraPos, i.worldPos)) * .25) : 1;
        }
        ENDCG
    }
    FallBack "VertexLit"
}
