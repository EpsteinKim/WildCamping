#ifndef WILDCAMPING_FIRE
#define WILDCAMPING_FIRE

// A 64^3 tiling cloud of noise, 0..1. Set by Campfire.cs.
TEXTURE3D(_Grain);
SAMPLER(sampler_Grain);
float _FireTime;

float Grain(float3 p) { return SAMPLE_TEXTURE3D_LOD(_Grain, sampler_Grain, p, 0).x; }

// Fire is far brighter than anything at night and dimmer than a sunlit beach. Following the exposure only halfway keeps its colours in both.
float Shown(float nits) { return pow(max(nits * GetCurrentExposureMultiplier(), 1e-6), 0.4); }

// Colour of something glowing, from barely red (0) to yellow-white (1).
float3 Glow(float heat)
{
    heat = saturate(heat);
    return float3(1, 0.055 + 0.62 * heat * heat, 0.004 + 0.3 * heat * heat * heat * heat) * heat;
}
#endif
