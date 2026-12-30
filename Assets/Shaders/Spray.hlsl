#ifndef WILDCAMPING_SPRAY
#define WILDCAMPING_SPRAY

// Rock and gravel that never dry: nearly black, with a skin of water on them.
float Drenched(float wet, float low) { return saturate(wet * 1.6 - 0.35 + (low - 0.5) * 0.7 * (1 - abs(wet * 2 - 1))); }
float4 _MoonLight; // set by Day.cs; w: 1 by night, 0 until the sun is 6 degrees down
void Drench(float wet, float low, inout SurfaceData s)
{
    wet = Drenched(wet, low);
    s.baseColor *= lerp(1, 0.42, wet);
    s.perceptualSmoothness = lerp(s.perceptualSmoothness, lerp(0.84, 0.55, _MoonLight.w), wet); // the eye is so wide open by night that the moon in a smooth film stood on the stone like a lamp: rougher, it is a soft glint
}

// Returns how much of it is grown over. With `cushion` (0 to 1, a pattern of small lumps) it thins out into single ones towards its edge.
float Overgrow(float moss, float streak, float patch, inout SurfaceData s, float cushion = -1)
{
    // It begins in the dark joints of the stone and keeps its light and shade.
    float grey = dot(s.baseColor, 0.333), keep = clamp(0.45 + 3.5 * grey, 0.5, 1.5);
    float thick = saturate(0.16 - grey) * 1.2 * moss + moss * (0.5 + 0.6 * patch + 0.5 * streak) * smoothstep(-0.35, 0.5, s.normalWS.y + 0.25 * moss);
    float grown = cushion < 0 ? smoothstep(0.35, 0.6, thick) : smoothstep(cushion - 0.1, cushion + 0.25, smoothstep(0.2, 0.85, thick) * 1.2 - 0.12);
    s.baseColor = lerp(s.baseColor, lerp(float3(0.036, 0.043, 0.01), float3(0.07, 0.087, 0.023), patch) * keep, grown * 0.9);
    s.perceptualSmoothness = lerp(s.perceptualSmoothness, 0.25, grown);
    return grown;
}
#endif
