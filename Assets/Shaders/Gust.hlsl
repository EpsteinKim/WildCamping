#ifndef WILDCAMPING_GUST
#define WILDCAMPING_GUST

// xy: direction on the ground, z: speed in m/s, w: metres to add to speed * time for the distance gusts have travelled. Set by Wind.cs.
float4 _Wind;

// Whole numbers only, so Wind.cs gets exactly the same gusts; a sine hash differs between processors.
float WindCell(int2 c)
{
    uint h = asuint(c.x) * 0x9E3779B1u ^ asuint(c.y) * 0x85EBCA77u;
    h = (h ^ h >> 15) * 0x2C1B3C6Du;
    h = (h ^ h >> 12) * 0x297A2D39u;
    return ((h ^ h >> 15) >> 8) / 16777216.0;
}

float WindNoise(float2 p)
{
    int2 i = (int2)floor(p);
    float2 f = frac(p);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(WindCell(i), WindCell(i + int2(1, 0)), f.x), lerp(WindCell(i + int2(0, 1)), WindCell(i + 1), f.x), f.y);
}

// 0..1: gusts about 70 m across that travel with the wind. Wind.Gust in Wind.cs is the same sum.
float Gust(float2 at, float time)
{
    float2 p = at - _Wind.xy * (_Wind.z * time + _Wind.w);
    return WindNoise(p / 70) * 0.7 + WindNoise(p / 23) * 0.3;
}
#endif
