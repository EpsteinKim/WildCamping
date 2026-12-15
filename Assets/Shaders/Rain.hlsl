#ifndef WILDCAMPING_RAIN
#define WILDCAMPING_RAIN

// Set by Rain.cs. x: rain 0..1, y: how full puddles are, z: dripping from branches, w: steam over the woods.
float4 _Rain;
// How wet open ground is, 0 dry to 1 soaked. For every surface under the sky.
float _Wetness;
float4 _RainMove; // xyz: how far drops have travelled, w: seconds of rain
float4 _RainFall; // xyz: velocity of a drop, w: 1 when the player is under a roof
float4 _RainEye;  // xyz: the player's eye, w: how far the map reaches from it
// Around the player, repeating every 2 * _RainEye.w metres. x: height of what the rain hits, y: share the branches hold off, z: 0 soil, 1 stone, 2 sheet, 3 water
Texture2D<float4> _RainMap;
static const float RainCells = 96;

float2 RainHash(uint n)
{
    uint h = n * 0x9E3779B1u;
    h = (h ^ h >> 15) * 0x2C1B3C6Du;
    h = (h ^ h >> 12) * 0x297A2D39u;
    h ^= h >> 15;
    return float2(h & 0xffff, h >> 16) / 65536.0;
}

float4 RainMeets(float2 at)
{
    int2 c = (int2)floor(at * RainCells / (2 * _RainEye.w));
    return _RainMap.Load(int3(c - (int2)floor(c / RainCells) * (int2)RainCells, 0));
}

// How wet a place is: dry under roofs, later and less under branches, where the map reaches.
float Wet(float3 p)
{
    float2 off = abs(p.xz - _RainEye.xz);
    if (_Wetness <= 0 || max(off.x, off.y) > _RainEye.w - 0.5) return _Wetness;
    float4 m = RainMeets(p.xz);
    float dry = m.x > p.y + 0.35 && m.z == 2 ? 1 : 0.45 * m.y * (1 - _Wetness);
    return _Wetness * (1 - dry);
}

// Darkens and polishes a surface by what Wet gives. `soft`: 1 soaks it up (soil, bark, rough rock), 0 does not.
void Soak(float wet, float up, float soft, inout float3 colour, inout float smoothness)
{
    wet *= saturate(0.55 + 0.6 * up);
    colour *= lerp(1, 0.52, wet * soft);
    smoothness = lerp(smoothness, max(smoothness, lerp(0.6, 0.82, saturate(up))), wet);
}
#endif
