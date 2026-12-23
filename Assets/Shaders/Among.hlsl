#ifndef WILDCAMPING_AMONG
#define WILDCAMPING_AMONG
#include "Assets/Shaders/Land.hlsl"
#include "Assets/Shaders/SkyShare.hlsl"

TEXTURE2D(_GroundPaint); // what the ground is of: red grass, green needles, blue rock, alpha gravel. Set by Rain.cs

// Of the sky's light, which Day.cs raises after sunset, a stone gets what trunks and grass beside it get. With all of it stones stood white as snow in a dark wood.
// On rock and gravel, which keep it all, so does the stone. x: 1 among trees or grass, y: 1 among trees; level 1 looks 4 m around, each next one twice as far.
float2 Among(float2 at, float level)
{
    if (_GroundPlace.z <= 0) return 0;
    float2 paint = SAMPLE_TEXTURE2D_LOD(_GroundPaint, s_linear_clamp_sampler, (at - _GroundPlace.xy) / _GroundPlace.z, level).rg;
    return float2(saturate(paint.r + paint.g), paint.g);
}

void Shade(float among, inout SurfaceData surface)
{
    surface.baseColor = lerp(surface.baseColor, ByNight(surface.baseColor), among);
    surface.ambientOcclusion *= lerp(1, pow(SkyShare(), 0.9), among);
}
#endif
