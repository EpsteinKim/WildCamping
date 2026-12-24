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
// `gloss`: how smooth its film of water lies: 0.82 on pebbles, half on whatever is rough itself. Rough rock as smooth as pebbles was tinfoil once the sun came out.
void Soak(float wet, float up, float soft, inout float3 colour, inout float smoothness, float gloss = 0.5)
{
    wet *= saturate(0.55 + 0.6 * up);
    colour *= lerp(1, 0.52, wet * soft);
    smoothness = lerp(smoothness, max(smoothness, gloss * lerp(0.73, 1, saturate(up))), wet);
}

// How smooth a wet surface still is where its relief is finer than a pixel and breaks the mirror up.
float Broken(float smoothness, float3 n)
{
    float3 dx = ddx(n), dy = ddy(n);
    return 1 - sqrt(sqrt(Pow4(1 - smoothness) + min(0.2 * (dot(dx, dx) + dot(dy, dy)), 0.06)));
}

// After Soak: how much of HDRP's mirrored sky a wet surface shows, 0..1. `n`: its normal, `eye`: from the surface to the eye in metres.
// Without it gravel and far slopes in the rain were white as frost, brighter than the sky over them.
float Film(float wet, float3 n, float3 eye, inout float smoothness)
{
    float share = 1;
    UNITY_BRANCH if (_Wetness > 0) // a dry day pays nothing
    {
        float away = length(eye);
        smoothness = lerp(smoothness, min(Broken(smoothness, n), lerp(0.82, 0.3, smoothstep(15, 180, away))), wet); // a far slope is all relief
        // Water mirrors half of what HDRP takes for granted (2 % against 4 %), and low over the ground stand woods and mountains, not the sky.
        float3 v = eye / away;
        float up = 2 * dot(n, v) * n.y - v.y;
        share = lerp(1, lerp(0.25, 0.75, smoothstep(-0.05, 0.3, up)), wet);
    }
    return share;
}
#endif
