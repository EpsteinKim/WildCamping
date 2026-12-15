#ifndef WILDCAMPING_GROUND
#define WILDCAMPING_GROUND

// Keeps the package's declarations and its own shading for variants without a normal map per pixel.
#define TerrainLitShade PackageTerrainLitShade
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/TerrainLit/TerrainLit_Splatmap.hlsl"
#include "Assets/Shaders/Rain.hlsl"
#undef TerrainLitShade

TEXTURE2D(_GroundNoise); // four unrelated cloudy patterns that repeat
TEXTURE2D(_GroundShape); // how open the ground lies to the sky: dark in gullies and at the foot of walls
float _Canopy;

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
    k.colour = SAMPLE_TEXTURE2D_GRAD(colour, sampler_Splat0, uv, dx, dy).rgb;
    k.mask = SAMPLE_TEXTURE2D_GRAD(mask, sampler_Splat0, uv, dx, dy).rgb;
    slope = mul(UnpackDerivativeNormalRGorAG(SAMPLE_TEXTURE2D_GRAD(normal, sampler_Splat0, uv, dx, dy), 1), m);
    k.slope = 0;
    return k;
}

// Two neighbouring levels, the higher stones of each winning, so the size of the pattern follows the distance.
Look Levels(Texture2D colour, Texture2D normal, Texture2D mask, float tile, float level, float2 p, float2 dx, float2 dy, bool turn, out float2 slope)
{
    float low = floor(level), f = level - low;
    float2 slopeA, slopeB;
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
Look Wall(Texture2D colour, Texture2D normal, Texture2D mask, float tile, float level, float3 p, float3 dx, float3 dy, float3 n)
{
    float3 a = abs(n);
    int first = a.x > a.y && a.x > a.z ? 0 : a.y > a.z ? 1 : 2;
    int last = a.x < a.y && a.x < a.z ? 0 : a.y < a.z ? 1 : 2;
    if (last == first) last = (first + 1) % 3;
    int second = 3 - first - last;
    float2 w = saturate((float2(a[first], a[second]) - 0.5773) / 0.4227) + float2(1e-3, 0);
    float2 slope;
    Look k = Levels(colour, normal, mask, tile, level, Across(p, first), Across(dx, first), Across(dy, first), false, slope);
    k.slope = Back(slope, first);
    UNITY_BRANCH if (w.y > 0.02)
    {
        Look other = Levels(colour, normal, mask, tile, level, Across(p, second), Across(dx, second), Across(dy, second), false, slope);
        other.slope = Back(slope, second);
        float t = w.y / (w.x + w.y);
        k = Mix(k, other, saturate(t + (other.mask.b - k.mask.b) * 2 * t * (1 - t)));
    }
    return k;
}

float Grey(float3 c) { return dot(c, float3(0.3, 0.59, 0.11)); }

#ifdef ENABLE_TERRAIN_PERPIXEL_NORMAL
// The sampler only knows 256 steps between two samples, which shows as stripes on walls.
float Tall(float2 at)
{
    int2 i = (int2)floor(at), most = (int2)(1 / _TerrainHeightmapRecipSize.xy) - 1;
    float2 f = at - i;
    #define TALL(x, y) UnpackHeightmap(_TerrainHeightmapTexture.Load(int3(clamp(i + int2(x, y), 0, most), 0)))
    return lerp(lerp(TALL(0, 0), TALL(1, 0), f.x), lerp(TALL(0, 1), TALL(1, 1), f.x), f.y);
}
#endif

float4 Cloud(float2 uv) { return SAMPLE_TEXTURE2D(_GroundNoise, s_trilinear_repeat_sampler, uv); }

void TerrainLitShade(float2 uv, inout TerrainLitSurfaceData surface)
{
#if !defined(ENABLE_TERRAIN_PERPIXEL_NORMAL) || !defined(_TERRAIN_8_LAYERS)
    PackageTerrainLitShade(uv, surface);
#else
    float2 texel = (uv / _TerrainHeightmapRecipSize.zw + 0.5) * _TerrainHeightmapRecipSize.xy;
    float tall = Tall(uv / _TerrainHeightmapRecipSize.zw);
    float3 n = normalize(SAMPLE_TEXTURE2D(_TerrainNormalmapTexture, sampler_TerrainNormalmapTexture, texel).rgb * 2 - 1);
    float3 p = GetAbsolutePositionWS(TransformObjectToWorld(float3(uv.x / _TerrainHeightmapRecipSize.z * _TerrainHeightmapScale.x,
        tall * _TerrainHeightmapScale.y, uv.y / _TerrainHeightmapRecipSize.w * _TerrainHeightmapScale.z)));
    float away = distance(p, _WorldSpaceCameraPos);

    // Patterns also run down walls, where x and z hardly change.
    float2 q = p.xz + p.y * float2(0.6, -0.8);
    float4 wide = Cloud(q / 2300), near = Cloud(q / 210);
    float3 bent = p + (near.rgb - 0.5) * 9 + (wide.rgb - 0.5) * 90;
    float3 dx = ddx(bent), dy = ddy(bent);

    float4 w0 = SAMPLE_TEXTURE2D(_Control0, sampler_Control0, (uv * (_Control0_TexelSize.zw - 1) + 0.5) * _Control0_TexelSize.xy);
    float4 w1 = SAMPLE_TEXTURE2D(_Control1, sampler_Control0, (uv * (_Control1_TexelSize.zw - 1) + 0.5) * _Control1_TexelSize.xy);
    float snow = w1.x;
    float w[5] = { w0.x, w0.y, w0.z + snow * 0.5, w0.w, w1.y + snow * 0.5 }; // rock lies under the snow
    float open = SAMPLE_TEXTURE2D(_GroundShape, s_linear_clamp_sampler, uv).r;

    float rockLevel = clamp(0.5 * log2(max(away, 1) / 7), 0, 4), soilLevel = max(0, 0.5 * log2(max(away, 1) / 14));
    Look looks[5];
    for (int z = 0; z < 5; z++) { looks[z].colour = 0; looks[z].slope = 0; looks[z].mask = float3(0, 1, 0); }

    UNITY_BRANCH if (w[0] > 0.01)
    {
        looks[0] = Flat(_Splat0, _Normal0, _Mask0, 6, min(soilLevel, 1), bent, dx, dy);
        looks[0].colour = lerp(Grey(looks[0].colour).xxx, looks[0].colour, 0.7) * _DiffuseRemapScale0.rgb * lerp(float3(1.12, 1.04, 0.84), float3(0.72, 0.92, 0.66), saturate(wide.g * 1.6 + near.r * 0.8 - 0.7));
    }
    UNITY_BRANCH if (w[1] > 0.01)
    {
        looks[1] = Flat(_Splat1, _Normal1, _Mask1, 4, 0, bent, dx, dy);
        looks[1].colour *= _DiffuseRemapScale1.rgb * lerp(float3(0.62, 0.72, 0.5), float3(1, 0.95, 0.85), near.g);
        // From afar, litter in the open is half overgrown.
        looks[1].colour = lerp(looks[1].colour, float3(0.1, 0.105, 0.045), 0.6 * saturate((away - 30) / 200));
    }
    UNITY_BRANCH if (w[2] > 0.01)
    {
        looks[2] = Wall(_Splat2, _Normal2, _Mask2, 4, rockLevel, bent, dx, dy, n);
        looks[2].colour *= _DiffuseRemapScale2.rgb;
    }
    UNITY_BRANCH if (w[3] > 0.01)
    {
        looks[3] = Flat(_Splat3, _Normal3, _Mask3, 3, min(soilLevel, 1), bent, dx, dy);
        // River pebbles at the lake, broken grey rock higher up.
        float scree = saturate((p.y - 6) / 20);
        float grey = Grey(looks[3].colour);
        looks[3].colour = lerp(looks[3].colour, grey * float3(0.52, 0.5, 0.47), scree) * _DiffuseRemapScale3.rgb;
    }
    UNITY_BRANCH if (w[4] > 0.01)
    {
        looks[4] = Wall(_Splat5, _Normal5, _Mask5, 5, rockLevel, bent, dx, dy, n);
        looks[4].colour *= _DiffuseRemapScale5.rgb;
    }

    // Rock: greyer than the scans, in beds that dip gently, with dark streaks where water runs.
    float steep = saturate((0.86 - n.y) / 0.3);
    float bed = p.y + dot(p.xz, float2(0.13, 0.06)) + (wide.b - 0.5) * 160 + (near.b - 0.5) * 10;
    float4 beds = Cloud(float2(bed / 620, 0.31)), thin = Cloud(float2(bed / 70, 0.77));
    float streak = Cloud(float2((p.x + p.z * 0.8) / 260, p.y / 2600)).a;
    float3 tint = lerp(float3(0.8, 0.84, 0.9), float3(1.12, 0.98, 0.82), saturate(beds.r * 2.4 - 0.7));
    tint *= lerp(0.62, 1.25, saturate(beds.g * 2 - 0.5)) * lerp(1, lerp(0.7, 1.15, saturate(thin.r * 2.2 - 0.6)), steep);
    tint *= lerp(1, lerp(0.55, 1.08, saturate(streak * 3 - 0.9)), steep * 0.8) * lerp(0.8, 1.2, wide.a);
    for (int r = 2; r < 5; r += 2) looks[r].colour = lerp(Grey(looks[r].colour).xxx, looks[r].colour, 0.45) * tint;

    // The higher stones of a layer stand in the next one.
    float top = 0, v[5], total = 0;
    for (int i = 0; i < 5; i++)
    {
        float here = w[i] * (1 + (near[i & 3] - 0.5) * 0.5);
        v[i] = here + looks[i].mask.b * 0.55 * saturate(w[i] * 6);
        top = max(top, v[i]);
    }
    Look k;
    k.colour = 0; k.slope = 0; k.mask = 0;
    for (int j = 0; j < 5; j++)
    {
        float b = max(0, v[j] - top + 0.07) * step(0.01, w[j]);
        k.colour += looks[j].colour * b; k.slope += looks[j].slope * b; k.mask += looks[j].mask * b;
        total += b;
    }
    k.colour /= total; k.slope /= total; k.mask /= total;
    float rock = saturate(w[2] + w[4]);

    float3 facing = normalize(n - (k.slope - n * dot(n, k.slope)) * 1.2);

    // Moss in the hollows of shaded, not too steep rock; pale lichen on the open faces.
    float damp = saturate(0.5 + n.z * 0.6 + (near.g - 0.5) * 1.6 + (1 - open) * 0.8 - saturate((p.y - 320) / 260));
    float moss = rock * smoothstep(0.35, 0.8, damp) * smoothstep(0.42, 0.75, facing.y) * saturate(1.5 - k.mask.b * 1.3);
    k.colour = lerp(k.colour, float3(0.055, 0.07, 0.02) * (0.6 + k.mask.b), moss * 0.85);
    float lichen = rock * (1 - moss) * smoothstep(0.6, 0.72, near.a) * smoothstep(0.45, 0.7, k.mask.b) * saturate(0.4 - n.z) * saturate((900 - p.y) / 300);
    k.colour = lerp(k.colour, float3(0.36, 0.36, 0.2), lichen * 0.4);

    // Beyond the planted map the wood is only a dark, uneven green.
    float wood = _Canopy * w[1];
    k.colour = lerp(k.colour, float3(0.028, 0.045, 0.016) * (0.5 + near.a), wood);

    // Snow stays on every ledge that the small shape of the rock offers.
    float rest = snow * 1.5 - 0.35 * k.mask.b - 1.5 * saturate(0.72 - facing.y) + (near.r - 0.5) * 0.5;
    float white = smoothstep(0.28, 0.42, rest) * step(0.01, snow);
    UNITY_BRANCH if (white > 0.01)
    {
        Look s = Flat(_Splat4, _Normal4, _Mask4, 6, min(soilLevel, 2), bent, dx, dy);
        k.mask = lerp(k.mask, float3(0.35, lerp(1, s.mask.g, 0.4), s.mask.b), white);
        k.colour = lerp(k.colour, lerp(0.72, 0.86, s.mask.b), white);
        facing = normalize(lerp(facing, normalize(n - (s.slope - n * dot(n, s.slope)) * 0.6), white));
    }

    // Waves keep the edge of the lake dark and shiny, the gaps between stones wettest.
    float wet = smoothstep(0.75, 0.1, p.y + (near.b - 0.5) * 0.7 + k.mask.b * 0.25);
    k.colour *= lerp(1, 0.42, wet);

    surface.albedo = saturate(k.colour * lerp(0.72, 1, open));
    surface.normalData = facing;
    surface.smoothness = lerp(k.mask.r * 0.75, 0.78, wet);
    Soak(Wet(p), facing.y, 1 - white, surface.albedo, surface.smoothness);
    surface.metallic = 0;
    surface.ao = k.mask.g * lerp(0.45, 1, open);
#endif
}
#endif
