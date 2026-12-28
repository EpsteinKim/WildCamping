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

// Wet stone, by the same numbers wherever it lies (Ground, Path, WetBed, Boulder). The palest are the most porous and darken most: rained on they lay there like chalk.
float Porous(float3 colour) { return lerp(1, 0.68, saturate(dot(colour, 0.333) * 4 - 0.5)); }
// What its film mirrors straight on. Day.cs raises the sky's light on matt things twofold but not in mirrors: with water's own 0.04 the sheen drowned and wet pebbles looked dry. Far off it is all slant, and there more of it was frost.
// Boulders take 0.4 of it: their broad tops went milky. By day only (callers give wet * ByDay()): the fire's light is not raised, and by it stones were tinfoil.
// `trees`: among them it mirrors dark boughs, not the sky: slabs in the wood shone white.
// A closed sky is brightest high up, a little to the sun's side, and on photographs of wet pebbles just that lies on each: a bright patch where it is turned there, the rest its own dark colour.
// By the height of the normal alone every top had one even grey to its rim and lay there like a plate.
float Sheen(float wet, float3 n, float3 eye, float trees, float2 sun)
{
    float away = length(eye);
    float bright = smoothstep(0.6, 0.97, dot(reflect(-eye / away, n), normalize(float3(sun.x * 0.35, 1, sun.y * 0.35))));
    return lerp(0.04, lerp(0.03, 0.22, bright), wet * (1 - trees) * smoothstep(45, 12, away));
}
float Boughs(float trees) { return 1 - 0.85 * trees; }
// The lichen and dirt on stones among trees drink like soil. Only half as bright as dry they lay in the wet wood like paving, three times as bright as the moss.
float Lichened(float trees) { return lerp(1, 0.5, trees); }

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
        // And far off every stone is turned another way and stands before the next: a scree gave back more sky than the mist before it, lilac, 2.6 times as bright as the meadow.
        share = lerp(1, lerp(0.25, 0.75, smoothstep(-0.05, 0.3, up)) * lerp(1, 0.2, smoothstep(5, 28, away)), wet);
    }
    return share;
}

// Slope of the rings that drops draw in one layer of cells. Each ring stays inside its own cell, so no neighbours are needed. `wide`: metres a pixel covers.
// Drops are of all sizes: most rings stay small and faint, one in some ten grows large and clear. All of one size and strength on smooth water they were stamped on it.
float2 RingLayer(float2 p, float cell, uint layer, float wide)
{
    float2 q = p / cell, i = floor(q), f = q - i - 0.5;
    uint id = asuint((int)i.x) * 73856093u ^ asuint((int)i.y) * 19349663u ^ layer * 83492791u;
    float2 own = RainHash(id);
    float life = 0.6 + 0.7 * own.x, t = _RainMove.w / life + own.y * 17;
    uint drop = id + (uint)t * 2654435u;
    if (RainHash(id * 3 + (uint)t * 7u).x > _Rain.x * 0.95) return 0;
    float2 now = RainHash(drop), kind = RainHash(drop * 5u + 1u);
    float size = lerp(0.4, 1, kind.x * kind.x), strong = lerp(0.2, 1, kind.y * kind.y);
    t = frac(t);
    f -= (now - 0.5) * (1 - 0.84 * size);
    float away = length(f), front = t * 0.36 * size;
    // Four or five fine waves run behind the front, some three centimetres each, as capillary waves are; the older the longer.
    float fine = lerp(200, 130, t) * cell, wave = (away - front) * fine, packet = exp(-wave * wave * (wave > 0 ? 0.3 : 0.007)) * smoothstep(0.42, 0.36, away);
    return f / max(away, 0.02) * sin(wave) * packet * strong * (1 - t) * smoothstep(0, 0.08, t) * smoothstep(0.024, 0.01, wide);
}
#endif
