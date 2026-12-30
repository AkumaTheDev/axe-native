// What the axe has taken out of a trunk, in the tree's own metres: up to two notches, each a wedge that opens towards who cut it.
// _Notch: the way out of it (x, z), how far along that way its tip is; w: 1 if there is one. _NotchAt: its height, how steeply it opens up and down.
float4 _Notch0, _Notch1, _NotchAt0, _NotchAt1;
float Wedge (float3 p, float4 n, float4 at)
{
    float s = dot(p.xz, n.xy) - n.z, y = p.y - at.x;
    return n.w > .5 ? min(s, min(s * at.y - y, s * at.z + y)) : -1;
}
// more than nothing where the wood is gone
float Gone (float3 p) { return max(Wedge(p, _Notch0, _NotchAt0), Wedge(p, _Notch1, _NotchAt1)); }
