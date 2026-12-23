#ifndef WILDCAMPING_STONE
#define WILDCAMPING_STONE
// How the mountain's rock is laid on a surface. Terrain and climbing faces share it, so the pattern runs on from one to the other.
// Define STONE_SAMPLER before including this.
#include "Assets/Shaders/RockTint.hlsl"

struct Look { float3 colour, slope; float3 mask; }; // mask: smoothness, occlusion, height

Look Mix(Look a, Look b, float t)
{
    a.colour = lerp(a.colour, b.colour, t);
    a.slope = lerp(a.slope, b.slope, t);
    a.mask = lerp(a.mask, b.mask, t);
    return a;
}

// One scan laid on a plane. Every level is four times as large as the one before, turned (on flat ground) and shifted.
Look Tile(Texture2D colour, Texture2D normal, Texture2D mask, float tile, float level, float2 p, float2 dx, float2 dy, bool turn, out float2 slope)
{
    float size = 1 / (tile * exp2(2 * level)), c = 1, s = 0;
    if (turn) sincos(level * 0.65 + 0.3, s, c);
    float2x2 m = float2x2(c, -s, s, c);
    float2 uv = mul(m, p) * size + level * float2(0.37, 0.71);
    dx = mul(m, dx) * size; dy = mul(m, dy) * size;
    Look k;
    k.colour = SAMPLE_TEXTURE2D_GRAD(colour, STONE_SAMPLER, uv, dx, dy).rgb;
    k.mask = SAMPLE_TEXTURE2D_GRAD(mask, STONE_SAMPLER, uv, dx, dy).rgb;
    slope = mul(UnpackDerivativeNormalRGorAG(SAMPLE_TEXTURE2D_GRAD(normal, STONE_SAMPLER, uv, dx, dy), 1), m);
    k.slope = 0;
    return k;
}

// Two neighbouring levels, the higher stones of each winning, so the size of the pattern follows the distance.
Look Levels(Texture2D colour, Texture2D normal, Texture2D mask, float tile, float level, float2 p, float2 dx, float2 dy, bool turn, out float2 slope)
{
    float low = floor(level), f = level - low;
    float2 slopeA, slopeB;
    // On a whole level the next one never shows.
    UNITY_BRANCH if (f <= 0) return Tile(colour, normal, mask, tile, low, p, dx, dy, turn, slope);
    Look a = Tile(colour, normal, mask, tile, low, p, dx, dy, turn, slopeA);
    Look b = Tile(colour, normal, mask, tile, low + 1, p, dx, dy, turn, slopeB);
    float t = saturate(f * 3 - 1 + b.mask.b - a.mask.b);
    slope = lerp(slopeA, slopeB, t);
    return Mix(a, b, t);
}

Look Flat(Texture2D colour, Texture2D normal, Texture2D mask, float tile, float level, float3 p, float3 dx, float3 dy)
{
    float2 slope;
    Look k = Levels(colour, normal, mask, tile, level, p.xz, dx.xz, dy.xz, true, slope);
    k.slope = float3(slope.x, 0, slope.y);
    return k;
}

float2 Across(float3 p, int axis) { return axis == 0 ? p.zy : axis == 1 ? p.xz : p.xy; }
float3 Back(float2 s, int axis) { return axis == 0 ? float3(0, s.y, s.x) : axis == 1 ? float3(s.x, 0, s.y) : float3(s.x, s.y, 0); }

// Triplanar, but only the two planes that face the surface most; the third always has no weight where it is swapped.
// `turn` lays the level plane exactly as Flat does.
Look Wall(Texture2D colour, Texture2D normal, Texture2D mask, float tile, float level, float3 p, float3 dx, float3 dy, float3 n, bool turn = false)
{
    float3 a = abs(n);
    int first = a.x > a.y && a.x > a.z ? 0 : a.y > a.z ? 1 : 2;
    int last = a.x < a.y && a.x < a.z ? 0 : a.y < a.z ? 1 : 2;
    if (last == first) last = (first + 1) % 3;
    int second = 3 - first - last;
    float2 w = saturate((float2(a[first], a[second]) - 0.5773) / 0.4227) + float2(1e-3, 0);
    float2 slope;
    Look k = Levels(colour, normal, mask, tile, level, Across(p, first), Across(dx, first), Across(dy, first), turn && first == 1, slope);
    k.slope = Back(slope, first);
    UNITY_BRANCH if (w.y > 0.02)
    {
        Look other = Levels(colour, normal, mask, tile, level, Across(p, second), Across(dx, second), Across(dy, second), turn && second == 1, slope);
        other.slope = Back(slope, second);
        float t = w.y / (w.x + w.y);
        k = Mix(k, other, saturate(t + (other.mask.b - k.mask.b) * 2 * t * (1 - t)));
    }
    return k;
}

// From some 200 m on a scan two strides wide would have to be blown up a hundredfold, and the mountain looked like one boulder seen through fog. There lies a scan of a whole
// cliff instead (crag.png, Tools/make_crag.py), always at the same size: blocks of 5 to 30 m, and once more four times as large, for buttresses. Its colour is only a shade, 1 on average.
// `broken` 0..1: smooth slabs lie between shattered stretches, or a whole range is wrinkled alike.
TEXTURE2D(_GroundCrag);
Look Crag(float3 p, float3 dx, float3 dy, float3 n, float broken)
{
    float3 a = abs(n), w = max(0.001, a - min(a.x, min(a.y, a.z)) - 0.1);
    w /= w.x + w.y + w.z;
    Look k = (Look)0;
    for (int axis = 0; axis < 3; axis++)
    {
        UNITY_BRANCH if (w[axis] > 0.02)
        {
            float2 at = Across(p, axis), ax = Across(dx, axis), ay = Across(dy, axis);
            float4 small = SAMPLE_TEXTURE2D_GRAD(_GroundCrag, STONE_SAMPLER, at / 230, ax / 230, ay / 230), large = SAMPLE_TEXTURE2D_GRAD(_GroundCrag, STONE_SAMPLER, at / 970 + 0.37, ax / 970, ay / 970);
            k.slope += w[axis] * Back((small.gb - 0.5) * lerp(2.5, 7, broken) + (large.gb - 0.5) * 6, axis);
            k.colour += w[axis] * lerp(1, small.a * 2.4 * lerp(0.5, 1.3, small.r), lerp(0.45, 1, broken)) * large.a * 2.3 * lerp(0.6, 1.25, large.r);
            k.mask += w[axis] * float3(0.1, lerp(0.45, 1, small.r), small.r * 0.6 + large.r * 0.4);
        }
    }
    return k;
}

// The cliff's cracks and ledges under the near look of the rock from 25 m on; from 380 m on nothing else is left. `mean`: the near look's colour all over.
Look Afar(Look k, Look crag, float3 mean, float away)
{
    float under = smoothstep(25, 90, away);
    k.colour *= lerp(1, crag.colour, under); k.slope += crag.slope * under; k.mask.g *= lerp(1, crag.mask.g, under);
    crag.colour *= mean;
    return Mix(k, crag, smoothstep(120, 380, away));
}
float Broken(float4 wide, float4 near) { return smoothstep(0.35, 0.65, near.r * 0.6 + wide.g * 0.4); }

// Only the relief of a scan, on the two planes that face the surface most. Returns its slope, and its height in w.
float4 Grain(Texture2D normal, Texture2D mask, float tile, float3 p, float3 dx, float3 dy, float3 n)
{
    float3 a = abs(n), w = max(0.001, a - min(a.x, min(a.y, a.z)) - 0.1); // never nothing at all: a face that looks along none of the axes was divided by it and stood black, like a hole
    w /= w.x + w.y + w.z;
    float4 k = 0;
    for (int axis = 0; axis < 3; axis++)
    {
        UNITY_BRANCH if (w[axis] > 0.02)
        {
            float2 uv = Across(p, axis) / tile, ux = Across(dx, axis) / tile, uy = Across(dy, axis) / tile;
            k.xyz += w[axis] * Back(UnpackDerivativeNormalRGorAG(SAMPLE_TEXTURE2D_GRAD(normal, STONE_SAMPLER, uv, ux, uy), 1), axis);
            k.w += w[axis] * SAMPLE_TEXTURE2D_GRAD(mask, STONE_SAMPLER, uv, ux, uy).b;
        }
    }
    return k;
}

// boulder_grain.jpg on the two planes that face the surface most: its slope, and how bright it is beside its middle in w.
float4 Speck(Texture2D map, float tile, float3 p, float3 dx, float3 dy, float3 n)
{
    float3 a = abs(n), w = max(0.001, a - min(a.x, min(a.y, a.z)) - 0.1); // never nothing at all: a face that looks along none of the axes was divided by it and stood black, like a hole
    w /= w.x + w.y + w.z;
    float4 k = 0;
    for (int axis = 0; axis < 3; axis++)
    {
        UNITY_BRANCH if (w[axis] > 0.02)
        {
            float3 g = SAMPLE_TEXTURE2D_GRAD(map, STONE_SAMPLER, Across(p, axis) / tile + axis * 0.37, Across(dx, axis) / tile, Across(dy, axis) / tile).rgb;
            float2 slope = g.xy * 2 - 1;
            k.xyz += w[axis] * Back(-slope / sqrt(max(0.05, 1 - dot(slope, slope))), axis);
            k.w += w[axis] * g.b * 2;
        }
    }
    return k;
}

// The sampler only knows 256 steps between two texels, which shows as combs where the pattern moves a surface by metres. Four texels blended here do not.
float3 Smooth(float2 uv)
{
    const int size = 128; // of the third mip: without the small clouds, which would shear the rock
    float2 at = uv * size - 0.5, f = frac(at);
    int2 i = (int2)floor(at);
    f = f * f * (3 - 2 * f);
    #define CLOUD(x, y) _GroundNoise.Load(int3((i + int2(x, y)) & (size - 1), 2)).rgb
    return lerp(lerp(CLOUD(0, 0), CLOUD(1, 0), f.x), lerp(CLOUD(0, 1), CLOUD(1, 1), f.x), f.y) - 0.5;
}

// Where a point of rock lies in the pattern: moved a little, so that no tiling shows, but never so fast that it stretches.
float3 Seat(float3 p, float2 q) { return p + Smooth(q / 210) * 3 + Smooth(q / 2300) * 36; }

// Broken edges for snow: between about -0.5 and 0.5, in lumps and, smaller, in grains.
float Crumbs(Texture2D mask, float2 q)
{
    return (SAMPLE_TEXTURE2D(mask, STONE_SAMPLER, q / 13).b + SAMPLE_TEXTURE2D(mask, STONE_SAMPLER, q.yx / 2.9).b - 1) * 0.8;
}

// Moss in the hollows of shaded, not too steep rock; pale lichen on the open faces.
void Grow(inout Look k, float rock, float3 facing, float3 n, float3 p, float4 near, float open)
{
    float damp = saturate(0.5 + n.z * 0.6 + (near.g - 0.5) * 1.6 + (1 - open) * 0.8 - saturate((p.y - 320) / 260));
    float moss = rock * smoothstep(0.35, 0.8, damp) * smoothstep(0.42, 0.75, facing.y) * saturate(1.5 - k.mask.b * 1.3);
    k.colour = lerp(k.colour, float3(0.055, 0.07, 0.02) * (0.6 + k.mask.b), moss * 0.85);
    float lichen = rock * (1 - moss) * smoothstep(0.6, 0.72, near.a) * smoothstep(0.45, 0.7, k.mask.b) * saturate(0.4 - n.z) * saturate((900 - p.y) / 300);
    k.colour = lerp(k.colour, float3(0.33, 0.33, 0.25) * (0.5 + k.mask.b * 0.6), lichen * 0.2);
}

// Which way to lay the pattern: by the smoothed normal `n`, unless the ground itself `lie`s quite another way, as at the edge of a ledge. There `n` would smear it.
float3 Lay(float3 n, float3 lie) { return normalize(lerp(n, lie, smoothstep(0.02, 0.14, 1 - dot(n, lie)))); }

float RockLevel(float away) { return clamp(0.5 * log2(max(away, 0.1) / 7), -1, 1.5); } // no larger than 32 m: beyond that Crag shows
#endif
