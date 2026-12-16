#ifndef WILDCAMPING_ROCKTINT
#define WILDCAMPING_ROCKTINT

TEXTURE2D(_GroundNoise); // four unrelated cloudy patterns that repeat

float Grey(float3 c) { return dot(c, float3(0.3, 0.59, 0.11)); }
float4 Cloud(float2 uv) { return SAMPLE_TEXTURE2D(_GroundNoise, s_trilinear_repeat_sampler, uv); }

// Flat patterns laid on a mountain: they also run down walls, where x and z hardly change. The north wall rises against the direction in which they would
// stand still, so above the lake's shore they run the other way.
float2 Spread(float3 p) { return p.xz + (20 - abs(p.y - 20)) * float2(0.6, -0.8); }

// Rock: greyer than the scans, in beds that dip gently, with dark streaks where water runs. Terrain and climbing faces share it, so they are one mountain.
float3 RockTint(float3 p, float3 n, float4 wide, float4 near)
{
    float steep = saturate((0.86 - n.y) / 0.3);
    float bed = p.y + dot(p.xz, float2(0.13, 0.06)) + (wide.b - 0.5) * 160 + (near.b - 0.5) * 10;
    float4 beds = Cloud(float2(bed / 620, 0.31)), thin = Cloud(float2(bed / 70, 0.77));
    float streak = Cloud(float2((p.x + p.z * 0.8) / 260, p.y / 2600)).a;
    float3 tint = lerp(float3(0.8, 0.84, 0.9), float3(1.12, 0.98, 0.82), saturate(beds.r * 2.4 - 0.7));
    tint *= lerp(0.62, 1.25, saturate(beds.g * 2 - 0.5)) * lerp(1, lerp(0.7, 1.15, saturate(thin.r * 2.2 - 0.6)), steep);
    return tint * lerp(1, lerp(0.55, 1.08, saturate(streak * 3 - 0.9)), steep * 0.8) * lerp(0.8, 1.2, wide.a);
}
#endif
