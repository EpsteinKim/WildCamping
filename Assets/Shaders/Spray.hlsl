#ifndef WILDCAMPING_SPRAY
#define WILDCAMPING_SPRAY

// Rock and gravel that never dry: nearly black, with a skin of water on them.
void Drench(float wet, float low, inout SurfaceData s)
{
    wet = saturate(wet * 1.6 - 0.35 + (low - 0.5) * 0.7 * (1 - abs(wet * 2 - 1)));
    s.baseColor *= lerp(1, 0.42, wet);
    s.perceptualSmoothness = lerp(s.perceptualSmoothness, 0.84, wet);
}

// Returns how much of it is grown over.
float Overgrow(float moss, float streak, float patch, inout SurfaceData s)
{
    // It begins in the dark joints of the stone and keeps its light and shade.
    float grey = dot(s.baseColor, 0.333), keep = clamp(0.45 + 3.5 * grey, 0.5, 1.5);
    float grown = smoothstep(0.35, 0.6, saturate(0.16 - grey) * 1.2 * moss + moss * (0.5 + 0.6 * patch + 0.5 * streak) * smoothstep(-0.35, 0.5, s.normalWS.y + 0.25 * moss));
    s.baseColor = lerp(s.baseColor, lerp(float3(0.036, 0.043, 0.01), float3(0.07, 0.087, 0.023), patch) * keep, grown * 0.9);
    s.perceptualSmoothness = lerp(s.perceptualSmoothness, 0.25, grown);
    return grown;
}
#endif
