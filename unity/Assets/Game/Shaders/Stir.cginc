// What passes through the plants bends them (Stir.cs): two maps of the ground round the player, one for what grows on it, one for the boughs.
#ifndef STIR
#define STIR
sampler2D _StirLow, _StirHigh;
// the middle of the map, one over its width, and how far from the middle it holds
float4 _StirAt;

float StirHolds(float2 p)
{
    float2 d = abs(p - _StirAt.xy);
    return saturate(_StirAt.w - max(d.x, d.y));
}
// leans over from its root and stays as long as it was: the map says which way and how far, as an angle
void StirLow(inout float3 w, float3 root, float2 at, float give)
{
    float2 p = tex2Dlod(_StirLow, float4(at * _StirAt.z, 0, 0)).xy * (StirHolds(at) * give);
    float a = length(p), h = max(0, w.y - root.y);
    p /= max(a, .0001);
    a = min(a, 1.42);
    w.xz += p * (h * sin(a));
    w.y -= h * (1 - cos(a));
}
// only pushed along, by up to so many metres
void StirAside(inout float3 w, float far)
{
    w.xz += tex2Dlod(_StirLow, float4(w.xz * _StirAt.z, 0, 0)).xy * (StirHolds(w.xz) * far);
}
// a bough is moved by so many metres, about the height at which he goes through
void StirHigh(inout float3 w, float give)
{
    float4 p = tex2Dlod(_StirHigh, float4(w.xz * _StirAt.z, 0, 0));
    w += p.xyz * (StirHolds(w.xz) * give * saturate(1.6 - abs(w.y - p.w) * 1.4));
}
#endif
