#ifndef WILDCAMPING_SPRAY
#define WILDCAMPING_SPRAY

// Rock and gravel that never dry: nearly black, with a skin of water on them.
void Drench(float wet, float low, inout SurfaceData s)
{
    wet = saturate(wet * 1.6 - 0.35 + (low - 0.5) * 0.7 * (1 - abs(wet * 2 - 1)));
    s.baseColor *= lerp(1, 0.42, wet);
    s.perceptualSmoothness = lerp(s.perceptualSmoothness, 0.84, wet);
}

void Overgrow(float moss, float streak, float patch, inout SurfaceData s)
{
    float grown = smoothstep(0.35, 0.6, moss * (0.5 + 0.6 * patch + 0.5 * streak) * smoothstep(-0.35, 0.5, s.normalWS.y + 0.25 * moss));
    s.baseColor = lerp(s.baseColor, lerp(float3(0.028, 0.042, 0.01), float3(0.075, 0.1, 0.022), patch), grown * 0.9);
    s.perceptualSmoothness = lerp(s.perceptualSmoothness, 0.25, grown);
}
#endif
