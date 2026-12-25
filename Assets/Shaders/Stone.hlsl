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

// What lies on a picture laid by Flat (level 0) throws its shade: x, how open a point lies among what is higher round it, a hand wide; y, whether the sun reaches it. Without this cones, flakes and twigs were print on bare earth.
float2 Nested(Texture2D mask, float tile, float2 p, float2 dx, float2 dy, float here, float3 sun)
{
    const float2x2 turned = float2x2(0.955336, -0.295520, 0.295520, 0.955336);
    float2 at = mul(turned, p) / tile, way = mul(turned, sun.xz / max(sun.y, 0.4)) * 0.014 / tile;
    float about = SAMPLE_TEXTURE2D_LOD(mask, STONE_SAMPLER, at, 5.5).b, over = SAMPLE_TEXTURE2D_GRAD(mask, STONE_SAMPLER, at + way, mul(turned, dx) / tile, mul(turned, dy) / tile).b;
    return 1 - float2(smoothstep(-0.01, 0.13, about - here), smoothstep(0.03, 0.12, over - here));
}

// Stones freshly broken off the walls, 5 to 15 cm where they are not `coarse`, 20 to 55 cm where they are, and small ones between the large in the middle. scree.png, Tools/make_scree.py: brightness (1 on average here), height, slope.
// Blotches that never repeat, `size` metres wide or, further off, as wide as is needed to be no smaller than `least`: from there on each doubling takes over softly from the last. 0..1.
float Spots(float2 p, float size, float least)
{
    float l = max(0, log2(least / size)); float2 two = 0;
    for (int i = 0; i < 2; i++)
    {
        UNITY_BRANCH if (i == 0 || l > 0) // close by there is only one size
        {
            float2 at = float2(p.x * 0.82 + p.y * 0.57, p.y * 0.82 - p.x * 0.57) / (size * exp2(floor(l) + i)) + 40.3 * (floor(l) + i), cell = floor(at), f = smoothstep(0, 1, at - cell);
            // Without a sine: with one, neighbouring cells came out alike, and the blotches ran together into the grain of wood.
            float4 a = frac((cell.x + float4(0, 1, 0, 1)) * 0.1031), b = frac((cell.y + float4(0, 0, 1, 1)) * 0.1031), c = a * (b + 33.33) + b * (a + 33.33) + a * (a + 33.33), own = frac((a + b + 2 * c) * (a + c));
            two[i] = lerp(lerp(own.x, own.y, f.x), lerp(own.z, own.w, f.x), f.y);
        }
    }
    return lerp(two.x, two.y, frac(l));
}

TEXTURE2D(_GroundScree);
// The same from further off. The heap has stones of every size, and the eye picks out those that are still some pixels wide: so the picture is laid on larger and larger, each doubling (`grow`) taking over softly.
// Wherever `drift` turns over it starts at another place and lies turned by another angle, or its repeat would show as a net; the higher stones of one lie on the other there, for cut off along a line they were patches.
float4 Turned(float2 p, float2 dx, float2 dy, float size, float turn)
{
    float2 way; sincos(turn * 2.4, way.y, way.x);
    float2x2 r = float2x2(way.x, way.y, -way.y, way.x);
    float4 k = SAMPLE_TEXTURE2D_GRAD(_GroundScree, STONE_SAMPLER, mul(r, p) / size + frac(turn * float2(0.37, 0.71)), mul(r, dx) / size, mul(r, dy) / size);
    k.ba = mul(k.ba * 4 - 2, r);
    return k;
}
float4 Heap(float2 p, float2 dx, float2 dy, float size, float drift)
{
    float at = drift * 7 + size, turn = floor(at), next = saturate((at - turn - 0.7) / 0.3);
    float4 k = Turned(p, dx, dy, size, turn);
    UNITY_BRANCH if (next > 0)
    {
        float4 other = Turned(p, dx, dy, size, turn + 1);
        k = lerp(k, other, saturate(next * 5 - 2 + 8 * next * (1 - next) * (other.g - k.g)));
    }
    return k;
}
// Which way a slope falls, to the next eighth of the round (`odd` frays where one eighth meets the next): x across it, y down it.
float2 Down(float3 n, float odd) { float2 e; sincos(floor(atan2(n.z, n.x) / 0.7854 + 0.5 + (odd - 0.5) * 0.7) * 0.7854, e.y, e.x); return e; }
// The place on a slope as whoever looks up it sees it: across, and down it. By the plan alone every stone lay squeezed flat, in level rows like tiles; the blocks of a fan lie with their long side down it.
float2 Laid(float3 p, float2 down) { return float2(p.z * down.x - p.x * down.y, 0.12 * dot(p.xz, down) - 0.5 * p.y); } // stretched any more it was straw
float3 LaidBack(float2 s, float2 down) { return float3(0.12 * s.y * down.x - s.x * down.y, -0.5 * s.y, s.x * down.x + 0.12 * s.y * down.y); }

// `coarse`: how many blocks nearly three times as large stand out between them. All of one size, it was a paved bank. The slope comes back along `p`.
Look Heaped(float grow, float2 p, float2 dx, float2 dy, float drift, float coarse)
{
    float size = 3.4 * exp2(floor(grow));
    float next = smoothstep(0.2, 0.8, frac(grow)), least = lerp(0.8, 0.52, coarse);
    float4 k = lerp(Heap(p, dx, dy, size, drift), Heap(p, dx, dy, size * 2, drift), next), block = lerp(Heap(p, dx, dy, size * 2.7, drift), Heap(p, dx, dy, size * 5.4, drift), next);
    k = lerp(k, block, smoothstep(least, least + 0.1, block.g));
    Look l;
    l.colour = k.r * 3 * (0.3 + 1.2 * k.g); l.slope = float3(k.b, 0, k.a); l.mask = float3(0.05, lerp(0.35, 1, k.g), k.g);
    return l;
}

Look Scree(float coarse, float2 p, float2 dx, float2 dy)
{
    float4 small = SAMPLE_TEXTURE2D_GRAD(_GroundScree, STONE_SAMPLER, p / 0.9, dx / 0.9, dy / 0.9);
    float4 large = SAMPLE_TEXTURE2D_GRAD(_GroundScree, STONE_SAMPLER, float2(p.y, -p.x) / 3.4 + 0.37, float2(dx.y, -dx.x) / 3.4, float2(dy.y, -dy.x) / 3.4);
    float t = saturate((coarse * 1.6 - 0.3 + (large.g - small.g) * 0.6) * 4 - 1.5);
    float2 slope = lerp(small.ba, float2(1 - large.a, large.b), t) * 4 - 2;
    float high = lerp(small.g, large.g, t);
    Look k;
    k.colour = lerp(small.r, large.r, t) * 3 * (0.5 + 1.05 * high); k.slope = float3(slope.x, 0, slope.y); k.mask = float3(0.05, lerp(0.35, 1, high), high);
    return k;
}

float2 Across(float3 p, int axis) { return axis == 0 ? p.zy : axis == 1 ? p.xz : p.xy; }
float3 Back(float2 s, int axis) { return axis == 0 ? float3(0, s.y, s.x) : axis == 1 ? float3(s.x, 0, s.y) : float3(s.x, s.y, 0); }

// On a slope of 45 degrees the beds of the rock are read from the side, where they run level; from above they ran down it like syrup.
static const float Lying = 0.6;

// Triplanar, but only the two planes that face the surface most; the third always has no weight where it is swapped.
// `turn` lays the level plane exactly as Flat does.
Look Wall(Texture2D colour, Texture2D normal, Texture2D mask, float tile, float level, float3 p, float3 dx, float3 dy, float3 n, bool turn = false, float lying = Lying)
{
    float3 a = turn ? abs(n) : normalize(abs(n) * float3(1, lying, 1));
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

// One picture laid on the plane that looks along `d`.
Look Laid(Texture2D colour, Texture2D normal, Texture2D mask, float tile, float3 p, float3 dx, float3 dy, float3 d, float level = 0)
{
    float3 t = normalize(cross(abs(d.y) > 0.9 ? float3(0, 0, 1) : float3(0, 1, 0), d)), b = cross(d, t);
    float2 slope;
    Look k = Levels(colour, normal, mask, tile, level, float2(dot(p, t), dot(p, b)) + dot(d, float3(1.3, 2.9, 0.7)), float2(dot(dx, t), dot(dx, b)), float2(dot(dy, t), dot(dy, b)), false, slope);
    k.slope = t * slope.x + b * slope.y;
    return k;
}

// As Wall, but besides the three axes also the planes halfway between them: on a slab at 45 degrees the pattern was drawn out into hair.
Look Hold(Texture2D colour, Texture2D normal, Texture2D mask, float tile, float3 p, float3 dx, float3 dy, float3 n, float level = 0)
{
    float3 a = abs(n) * 1.2, own = step(0.5, a), off = abs(a - 0.5), way = n < 0 ? -1 : 1;
    int i = off.x < off.y && off.x < off.z ? 0 : off.y < off.z ? 1 : 2;
    float3 other = abs(own - float3(i == 0, i == 1, i == 2)); // the neighbour across the nearest border
    Look k = Laid(colour, normal, mask, tile, p, dx, dy, normalize(own * way), level);
    float t = 0.5 * saturate(1 - off[i] / 0.12);
    UNITY_BRANCH if (t > 0.01)
    {
        Look o = Laid(colour, normal, mask, tile, p, dx, dy, normalize(other * way), level);
        k = Mix(k, o, saturate(t + (o.mask.b - k.mask.b) * 4 * t * (1 - t)));
    }
    return k;
}

// From some 200 m on a scan two strides wide would have to be blown up a hundredfold, and the mountain looked like one boulder seen through fog. There lies a scan of a whole
// cliff instead (crag.png, Tools/make_crag.py), always at the same size: blocks of 5 to 30 m, once more four times as large, for buttresses, and up to 420 m off four times as small, for the ledges one could stand on. Its colour is only a shade, 1 on average.
// `broken` 0..1: smooth slabs lie between shattered stretches, or a whole range is wrinkled alike.
TEXTURE2D(_GroundCrag);
Look Crag(float3 p, float3 dx, float3 dy, float3 n, float broken, float away, float lean = 0)
{
    float3 a = abs(n) * float3(1, Lying, 1), w = max(0.001, a - min(a.x, min(a.y, a.z)) - 0.1);
    w /= w.x + w.y + w.z;
    Look k = (Look)0;
    float fine = 1 - smoothstep(180, 420, away), close = smoothstep(5, 14, away) * (1 - smoothstep(50, 120, away));
    for (int axis = 0; axis < 3; axis++)
    {
        UNITY_BRANCH if (w[axis] > 0.02)
        {
            float2 at = Across(p, axis), ax = Across(dx, axis), ay = Across(dy, axis);
            float4 small = SAMPLE_TEXTURE2D_GRAD(_GroundCrag, STONE_SAMPLER, at / 230, ax / 230, ay / 230), large = SAMPLE_TEXTURE2D_GRAD(_GroundCrag, STONE_SAMPLER, at / 970 + 0.37, ax / 970, ay / 970);
            float2 slope = (small.gb - 0.5) * 7 * lerp(0.08, 1, broken) + (large.gb - 0.5) * 6 * lerp(0.6, 1, broken);
            float shade = lerp(1, small.a * 2.4 * lerp(0.5, 1.3, small.r), lerp(0.1, 1, broken)) * large.a * 2.3 * lerp(0.6, 1.25, large.r) * lerp(1.35, 1, saturate(broken * 3)); // sound rock is washed clean
            UNITY_BRANCH if (fine > 0)
            {
                // On a slab that leans back all its beds drawn along it were bark: there the ledges run down it, across the cracks.
                float2 on = lean > 0.5 ? at.yx : at, onx = lean > 0.5 ? ax.yx : ax, ony = lean > 0.5 ? ay.yx : ay;
                float4 ledge = SAMPLE_TEXTURE2D_GRAD(_GroundCrag, STONE_SAMPLER, on / 53 + 0.71, onx / 53, ony / 53);
                if (lean > 0.5) ledge.gb = ledge.bg;
                slope += (ledge.gb - 0.5) * 5 * fine * lerp(0.15, 1, broken);
                shade *= lerp(1, ledge.a * 2.4 * lerp(0.6, 1.2, ledge.r), fine * lerp(0.15, 1, broken));
            }
            UNITY_BRANCH if (close > 0) // cracks a stride or two apart: without them the rock 20 to 60 m off had only its soft bends
            {
                float4 crack = SAMPLE_TEXTURE2D_GRAD(_GroundCrag, STONE_SAMPLER, at / 14 + 0.23, ax / 14, ay / 14);
                slope += (crack.gb - 0.5) * 5 * close;
                shade *= lerp(1, crack.a * 2 * lerp(0.35, 1.45, crack.r), close * 0.8);
            }
            k.slope += w[axis] * Back(slope, axis);
            k.colour += w[axis] * shade;
            k.mask += w[axis] * float3(0.1, lerp(0.45, 1, small.r), small.r * 0.6 + large.r * 0.4);
        }
    }
    return k;
}

// The cliff's cracks and ledges under the near look of the rock, from a few steps on (`from`), so that they stand where they stood when one comes nearer. From 150 m on nothing else is left.
// `mean`: the near look's colour all over.
Look Afar(Look k, Look crag, float3 mean, float away, float from)
{
    float under = smoothstep(from, from * 4, away);
    k.colour *= lerp(1, crag.colour, under); k.slope += crag.slope * under; k.mask.g *= lerp(1, crag.mask.g, under);
    crag.colour *= mean;
    return Mix(k, crag, smoothstep(30, 150, away));
}
// Buttresses of sound rock: x, z and how far they reach. Two in the wall over the camp, one in the crag behind the lake's far end. A range that is shattered alike all over has no size.
static const float3 SoundRock[3] = { float3(930, -580, 95), float3(1300, -450, 85), float3(850, 800, 110) };
// 1 where rock is shattered, 0 on those buttresses.
float Broken(float3 p, float4 wide, float4 near)
{
    float sound = 0;
    for (int i = 0; i < 3; i++) sound = max(sound, smoothstep(0.08, -0.08, distance(p.xz, SoundRock[i].xy) / SoundRock[i].z - 1 + (near.r - 0.5) * 0.9 + (near.b - 0.5) * 0.4));
    return lerp(0.3, 1, smoothstep(0.35, 0.65, near.r * 0.6 + wide.g * 0.4)) * (1 - sound);
}

// Only the relief of a scan, on the two planes that face the surface most. Returns its slope, and its height in w.
// The cliff's beds run level. On what lies they run north to south, as the practice cliff's rim does: along x they looked drawn out down the slope to whoever stood on it.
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
            if (axis == 1) { uv = uv.yx; ux = ux.yx; uy = uy.yx; }
            float2 slope = UnpackDerivativeNormalRGorAG(SAMPLE_TEXTURE2D_GRAD(normal, STONE_SAMPLER, uv, ux, uy), 1);
            k.xyz += w[axis] * Back(axis == 1 ? slope.yx : slope, axis);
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
    float damp = saturate(0.5 + n.z * 0.6 + (near.g - 0.5) * 1.6 + (1 - open) * 0.8 - saturate((p.y - 320) / 260) - saturate((p.y - 900) / 100)); // none among the snow
    float moss = rock * smoothstep(0.35, 0.8, damp) * smoothstep(0.42, 0.75, facing.y) * saturate(1.5 - k.mask.b * 1.3);
    k.colour = lerp(k.colour, float3(0.055, 0.07, 0.02) * (0.6 + k.mask.b), moss * 0.85);
    float lichen = rock * (1 - moss) * smoothstep(0.6, 0.72, near.a) * smoothstep(0.45, 0.7, k.mask.b) * saturate(0.4 - n.z) * saturate((900 - p.y) / 300);
    k.colour = lerp(k.colour, float3(0.33, 0.33, 0.25) * (0.5 + k.mask.b * 0.6), lichen * 0.2);
}

// Which way to lay the pattern: by the smoothed normal `n`, unless the ground itself `lie`s quite another way, as at the edge of a ledge. There `n` would smear it.
float3 Lay(float3 n, float3 lie) { return normalize(lerp(n, lie, smoothstep(0.02, 0.14, 1 - dot(n, lie)))); }

float RockLevel(float away) { return clamp(0.5 * log2(max(away, 0.1) / 7), -1, 0); } // never larger than it is: blown up it looked like smoke on the stone, and Crag shows what is larger
#endif
