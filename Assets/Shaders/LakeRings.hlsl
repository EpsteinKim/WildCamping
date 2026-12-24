#ifndef WILDCAMPING_LAKERINGS
#define WILDCAMPING_LAKERINGS
// Rises on the lake while it rains, set by Rings.cs: xy the middle on the map, z seconds since, w metres it spreads to.
float4 _LakeRings[8];
float _LakeForce[8], _LakeMany;

// x: metres from the middle of ring i to a place, y: where its front is, z: what is left of it. It goes on when the rings of the drops that fell with it are gone.
float3 LakeRing(int i, float2 p)
{
    float4 r = _LakeRings[i];
    float t = saturate(r.z / (1.1 + r.w * 1.1));
    return float3(distance(p, r.xy), lerp(0.25, r.w, 1 - (1 - t) * (1 - t)), (1 - t * t) * smoothstep(0, 0.08, r.z));
}

// 0..1: water that a rise has just thrown up, on which the drops leave no mark yet.
float Unbeaten(float2 p)
{
    float calm = 0;
    for (int i = 0; i < (int)_LakeMany; i++)
    {
        float3 ring = LakeRing(i, p);
        calm = max(calm, smoothstep(ring.y + 0.3, ring.y - 0.2, ring.x) * ring.z);
    }
    return calm;
}
#endif
