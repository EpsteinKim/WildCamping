#ifndef WILDCAMPING_LAND
#define WILDCAMPING_LAND

// Height of the playable ground anywhere, in metres. Set by Rain.cs.
TEXTURE2D(_GroundHeights);
float4 _GroundPlace; // xy: corner on the map, z: size, w: lowest height

float Land(float2 at)
{
    float2 size, uv = (at - _GroundPlace.xy) / _GroundPlace.z;
    if (any(uv != saturate(uv))) return 0;
    _GroundHeights.GetDimensions(size.x, size.y);
    uv = (uv * (size - 1) + 0.5) / size;
    // The texture holds half of the range in 0..1.
    return UnpackHeightmap(SAMPLE_TEXTURE2D_LOD(_GroundHeights, s_linear_clamp_sampler, uv, 0)) * 65535.0 / 32766.0 * 1400 + _GroundPlace.w;
}
#endif
