// The stream's water, warm: standing, blue-green, with rings where hands move, drops fall and gas comes up.
#define WARM
float4 _SpringRings[12]; // xy: where on the map, z: seconds old, w: how strong

// Slope of the rings that spread at a place.
float3 WarmRings(float3 p)
{
    float2 slope = 0;
    for (int i = 0; i < 12; i++)
    {
        float4 r = _SpringRings[i];
        float2 off = p.xz - r.xy;
        float away = length(off), front = r.z * 0.34, wave = (away - front) * 42;
        UNITY_BRANCH if (r.z > 3 || abs(wave) > 10) continue;
        float packet = exp(-wave * wave * 0.04) * r.w * exp(-r.z * 1.5) * saturate(r.z * 10);
        slope += off / max(away, 0.015) * sin(wave) * packet / (1 + away * 2);
    }
    return float3(slope.x, 0, slope.y);
}
#include "Assets/Shaders/StreamWater.hlsl"
