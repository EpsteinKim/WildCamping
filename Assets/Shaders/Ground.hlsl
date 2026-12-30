#ifndef WILDCAMPING_GROUND
#define WILDCAMPING_GROUND

// Keeps the package's declarations and its own shading for variants without a normal map per pixel.
#define TerrainLitShade PackageTerrainLitShade
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/TerrainLit/TerrainLit_Splatmap.hlsl"
#include "Assets/Shaders/Rain.hlsl"
#undef TerrainLitShade

#define STONE_SAMPLER sampler_Splat0
#include "Assets/Shaders/Stone.hlsl"
#include "Assets/Shaders/LightNet.hlsl"
#include "Assets/Shaders/Among.hlsl"
TEXTURE2D(_GroundShape); // r: how open the ground lies to the sky, dark in gullies and at the foot of walls; g: tongues of lighter and darker stone down the fans (GroundBuilder.Fallen)
TEXTURE2D(_GroundMoss);
float _Canopy;
float4 _SunWay; // set by Campfire.cs
float _Overcast; // how closed the clouds are by day, set by Day.cs
float4 _Lantern; // where it hangs and how bright, 0 when out: Lantern.cs
float4 _Pond, _Tarn; // x, z, how far its shore reaches, height of its water
float4 _FallFoot; // where the fall lands, w: its height (Stream.cs)

// Where Spots lie on a slope. What stands on it, a tuft or a stone, is as high as wide, so it is laid on from the side; on the plan of the ground it was squeezed flat for whoever looks up the slope.
float2 Upright(float3 p, float3 n) { return n.y > 0.97 ? p.xz : abs(n.x) > abs(n.z) ? p.zy : p.xy; }

// Standing grass where no blades are drawn any more. Uneven rows of it stand some 1.2 m apart, fixed in the world, and the eye's ray passes through them before it meets the ground; no card and no triangle is needed, and nothing swims as one walks.
// `p`, `ray`: across the rows, along them. `sink`: how fast the ray comes down on the ground. Returns how far up its blade the ray meets one, 0 where it reaches the foot, and how bright that tuft is.
float2 Rows(float2 p, float2 ray, float sink, float level, float gust)
{
    const float gap = 1.2, tallest = 0.65;
    float way = ray.x < 0 ? -1 : 1, before = min(tallest / sink, 60), step = gap / abs(ray.x), at = (p.x - ray.x * before) / gap * way;
    float row = ceil(at);
    float2 seen = float2(0, 0.5);
    for (int i = 0; i < 6; i++, row++)
    {
        float lane = frac(sin(row * way * 12.9898) * 437.5), left = before - (row + 0.8 * lane - at) * step; // metres of the ray from this row to the ground
        if (left <= 0) break;
        float along = p.y - ray.y * left + gust * left * sink * left * sink * 0.7;
        float4 tuft = SAMPLE_TEXTURE2D_LOD(_GroundNoise, s_trilinear_repeat_sampler, float2(along / 1.6 + lane * 17, lane * 31 + left * sink * 0.15), level); // each row its own place in the picture: moved on by a little from row to row, its pale spots joined to furrows across them
        // Each tuft, 0.9 m wide, stands before or behind its row and is round at the top: on ground that rises towards the eye whole rows were long pale waves, or furrows where one looked along them aslant.
        float wide = along / 0.9 + tuft.b + lane * 9, own = frac(sin(floor(wide) * 78.233 + lane * 91) * 437.5), side = 2 * frac(wide) - 1;
        float up = (left + (own - 0.5) * 2 * step) * sink;
        if (up <= 0) continue;
        float high = tallest * saturate(0.75 + (tuft.r - 0.5) * 1.6 + (own - 0.5) * 0.4) * (1 - 0.6 * side * side);
        seen = float2(saturate(up / high), saturate(0.5 + (tuft.g - 0.5) * 2));
        if (up < high) break;
        seen.x = 0.4; // past the last row looked at: somewhere among the stalks
    }
    return seen;
}

#ifdef ENABLE_TERRAIN_PERPIXEL_NORMAL
// How steeply the ground climbs between the four samples around a point.
float2 Rise(float2 at)
{
    int2 i = (int2)floor(at), most = (int2)(1 / _TerrainHeightmapRecipSize.xy) - 1;
    float2 f = at - i;
    #define TALL(x, y) UnpackHeightmap(_TerrainHeightmapTexture.Load(int3(clamp(i + int2(x, y), 0, most), 0)))
    float a = TALL(0, 0), b = TALL(1, 0), c = TALL(0, 1), d = TALL(1, 1);
    return float2(lerp(b - a, d - c, f.y), lerp(c - a, d - b, f.x));
}
#endif

void TerrainLitShade(float2 uv, inout TerrainLitSurfaceData surface)
{
#if !defined(ENABLE_TERRAIN_PERPIXEL_NORMAL) || !defined(_TERRAIN_8_LAYERS)
    PackageTerrainLitShade(uv, surface);
#else
    float2 texel = (uv / _TerrainHeightmapRecipSize.zw + 0.5) * _TerrainHeightmapRecipSize.xy;
    float2 rise = Rise(uv / _TerrainHeightmapRecipSize.zw);
    float3 n = normalize(SAMPLE_TEXTURE2D(_TerrainNormalmapTexture, sampler_TerrainNormalmapTexture, texel).rgb * 2 - 1);
    float3 p = GetAbsolutePositionWS(groundFromEye);
    float away = length(groundFromEye);

    float3 lie = normalize(float3(-rise.x * _TerrainHeightmapScale.y / _TerrainHeightmapScale.x, 1, -rise.y * _TerrainHeightmapScale.y / _TerrainHeightmapScale.z));
    lie = normalize(lerp(lie, n, saturate((away - 300) / 600)));
    float3 lay = Lay(n, lie);

    float2 q = Spread(p);
    float4 wide = Cloud(q / 2300), near = Cloud(q / 210);
    float3 bent = Seat(p, q); // the finer clouds in `near` would stretch every pebble
    float3 sx = ddx(groundFromEye), sy = ddy(groundFromEye);
    float3 dx = sx + ddx(bent - p), dy = sy + ddy(bent - p);

    float4 w0 = SAMPLE_TEXTURE2D(_Control0, sampler_Control0, (uv * (_Control0_TexelSize.zw - 1) + 0.5) * _Control0_TexelSize.xy);
    float4 w1 = SAMPLE_TEXTURE2D(_Control1, sampler_Control0, (uv * (_Control1_TexelSize.zw - 1) + 0.5) * _Control1_TexelSize.xy);
    float snow = w1.x;
    float w[5] = { w0.x, w0.y, w0.z + snow * 0.5, w0.w, w1.y + snow * 0.5 }; // rock lies under the snow
    // Where the ground drops within the two metres over which the normal is smoothed, only rock can stay.
    float fall = lie.y;
    // The height map's own cells drew the edge between broken stone and bare rock with a ruler, along every brink by the tarn's path: there each point asks a little to one side.
    UNITY_BRANCH if (p.y > 800 && away < 120)
    {
        float2 aside = float2(Spots(p.xz, 1.1, 0.02), Spots(p.zx + 9, 1.1, 0.02)) * 2 + float2(Spots(p.xz + 3, 0.3, 0.02), Spots(p.zx + 17, 0.3, 0.02)) * 0.8 - 1.4, there = Rise(uv / _TerrainHeightmapRecipSize.zw + aside * 1.6 / _TerrainHeightmapScale.xz);
        fall = min(lerp(lie.y, 1, 0.3), normalize(float3(-there.x * _TerrainHeightmapScale.y / _TerrainHeightmapScale.x, 1, -there.y * _TerrainHeightmapScale.y / _TerrainHeightmapScale.z)).y);
        fall += 0.7 * max(0, Spots(p.xz + 5, 0.8, 0.02) * 0.6 + Spots(p.zx, 0.25, 0.02) * 0.4 - 0.45); // and handfuls of stones lie on the bare lip
    }
    float drop = smoothstep(0.1, 0.35, n.y - fall);
    w[2] += (w[0] + w[1] + w[3]) * drop;
    w[0] *= 1 - drop; w[1] *= 1 - drop; w[3] *= 1 - drop;
    float pixel = 2.5 * (lie.y > 0.97 ? sqrt(length(sx) * length(sy)) : min(length(sx), length(sy))); // the smallest thing worth drawing, metres
    float caught = 0; // up by the tarn it lies in every hollow of the bare flanks
    UNITY_BRANCH if (p.y > 800 && away < 150) caught = (Spots(p.xz, 1.9, pixel) - 0.5) * 0.3 * (1 - smoothstep(100, 150, away));
    float slip = smoothstep(0.72, 0.62, fall + caught) * saturate((p.y - 6) / 20); // nor does loose stone lie on what is steeper than some 45 degrees
    w[4] += w[3] * slip; w[3] *= 1 - slip;
    float2 upright = Upright(p, lie);
    // The wood's floor frays out into the turf over a metre or two: the paint has cells of two metres, and its edge ran through the grass as if cut.
    float poor = w[1]; // a third in the open, where the grass stands thin (FloorBuilder.Paint): below, only more than that frays, or whole slopes were spotted like a leopard
    // Under the crowns the needles lie deep, red-brown and dark (photographs: red to green 1.7 to 2, this picture 1.35): so what is trodden is the pale thing in the wood.
    float3 fallen = lerp(1, float3(0.92, 0.74, 0.63), smoothstep(0.35, 0.85, poor)); float nested = 1; // how little lies over a spot of the litter
    UNITY_BRANCH if (min(w[0], w[1]) > 0.01 && away < 300)
    {
        float both = w[0] + w[1], share = w[1] / both, fringe = Spots(p.xz, 1.3, pixel) * 0.45 + Spots(p.zx, 0.35, pixel) * 0.3 + Spots(p.xz + 7.3, 0.09, pixel) * 0.25; // the smallest are single tufts and handfuls of needles: the last half metre thins out
        share = saturate((share - 0.5 + (fringe - 0.5) * 1.9 * saturate((share - 0.42) * 6)) * 1.8 + 0.5);
        w[1] = both * share; w[0] = both - w[1];
    }
    float2 down = Down(n, near.b), run = float2(p.z * down.x - p.x * down.y, dot(p.xz, down)); // across the slope and down it
    UNITY_BRANCH if (min(w[0], w[3]) > 0.01 && p.y > 20 && away < 600) // and the last stones of a fan lie singly in the turf
    {
        float both = w[0] + w[3], share = w[3] / both, fringe = Spots(p.xz, 0.9, pixel) * 0.35 + Spots(run * float2(1, 0.3), 2.7, pixel) * 0.3 + Spots(run * float2(1, 0.2) + 11, 6.5, pixel) * 0.35; // in tongues, up and down the slope
        share = saturate((share - 0.5 + (fringe - 0.5) * 3.4 * saturate(min(share, 1 - share) * 8)) * 3 + 0.5);
        w[3] = both * share; w[0] = both - w[3];
    }
    float2 shape = SAMPLE_TEXTURE2D(_GroundShape, s_linear_clamp_sampler, uv).rg;
    float open = shape.r;

    // From afar a fan is one even sheet of small stones: what one sees on it are the runs, 4 to 10 m wide and ten times as long, the fresh ones pale and the old ones dark with lichen.
    float runs = 1;
    UNITY_BRANCH if (p.y > 6 && p.y < 750 && away > 30 && w[2] + w[3] + w[4] > 0.01)
        runs = lerp(1, lerp(0.66, 1.36, smoothstep(0.3, 0.7, Spots(run * float2(1, 0.1), 9, pixel) * 0.6 + Spots(run * float2(1, 0.14) + 23, 3.7, pixel) * 0.4)) * lerp(0.86, 1.14, Spots(run * float2(1, 0.5) + 5, 0.9, pixel)), smoothstep(30, 90, away) * (1 - smoothstep(500, 750, p.y)));

    // Two scans of rock share the walls. Close by, their soft edges into each other hung on the stone like smoke: there the sharper one has it alone, as light as both were.
    float alone = w[2] * saturate(w[4] * 2) * (1 - smoothstep(30, 150, away)), lift = 1 + 0.75 * alone / max(w[2] + w[4], 0.01);
    w[2] -= alone; w[4] += alone;
    // The wall's scan has its grain along the beds: lying, as round the tarn, that was lichen drawn out to streaks. What one walks on up there wears the other, which has none.
    // So it is on the small land's hill round the fall, which leans back over the brook: there it was hatching in coarse stripes.
    float hill = _FallFoot.w > 1 ? step(_FallFoot.y, 20) * smoothstep(170, 120, distance(p.xz, _FallFoot.xz)) : 0, high_ = max(smoothstep(780, 850, p.y), hill);
    bool held = p.y > 800 || hill > 0;
    float lain = max(n.y, lie.y - 0.05), lies = high_ * smoothstep(0.45, 0.65, lain) * (1 - smoothstep(60, 200, away)), trodden = w[4] * lies;
    w[4] -= trodden; w[2] += trodden;
    UNITY_BRANCH if (lies > 0.01) // and where it is not too steep the frost's rubble covers it, thinning out on the steeper humps: bare, they were wet clay
    {
        float rubble = lies * smoothstep(0, 0.12, lain - 0.7 + (Spots(p.xz, 2.6, pixel) * 0.6 + Spots(p.zx, 0.7, pixel) * 0.4 - 0.5) * 0.7);
        w[3] += w[2] * rubble; w[2] *= 1 - rubble;
    }

    // The bedding of both scans runs level, and up a hillside seen from its foot that was fur combed one way. Such a hill keeps soil: needles and moss hold on it, up to the edge of the fall's rock, and only the steepest of it is bare in patches.
    float soil = 0;
    UNITY_BRANCH if (hill > 0.01 && w[2] + w[3] + w[4] > 0.01)
    {
        float patchy = Spots(p.xz + p.y, 5.5, pixel) * 0.6 + Spots(p.zx - p.y, 1.7, pixel) * 0.4 - 0.5;
        soil = hill * smoothstep(-0.06, 0.06, n.y - 0.33 + patchy * 0.6) * smoothstep(-0.4, 0.4, p.y - 1.7 + patchy * 3);
        w[1] += (w[2] + w[3] + w[4]) * soil;
        w[2] *= 1 - soil; w[3] *= 1 - soil; w[4] *= 1 - soil;
    }

    float rockLevel = RockLevel(away), soilLevel = max(0, 0.5 * log2(max(away, 1) / 14));
    Look looks[5];
    for (int z = 0; z < 5; z++) { looks[z].colour = 0; looks[z].slope = 0; looks[z].mask = float3(0, 1, 0); }

    // On a slope of 45 degrees that rises one certain way Spread stands still, and there moss and tufts were drawn out into hair: such a bank takes them from the plan. All others keep it, GroundCover.Moss reckons with it.
    float2 climb = -lay.xz / max(lay.y, 0.2); float tall = max(length(climb), 1e-3), fray = (Spots(p.xz, 0.35, pixel) - 0.5) * 0.1;
    float2 at = length(climb / tall - tall * (p.y > 20 ? 1 : -1) * float2(0.6, -0.8)) * lay.y + fray < 0.6 ? bent.xz : q;
    // And what is steeper than some 45 degrees wears them as it lies, across the slope and down it (`down`, an eighth of the round), turf, needles and all, by the same reads; the edge between the two frays.
    // From the side, along x or z, a bank that faces between the two was combed slantwise, and by the bare height map's slope one way met the other in an upright line.
    float3 sod = bent, tx = dx, ty = dy;
    bool bank = p.y < 800 && lay.y + fray * 1.5 < 0.73;
    float3 across = float3(-down.y, 0, down.x), along = 0.7071 * float3(down.x, -1, down.y);
    if (bank) { sod = float3(dot(bent, across), 0, dot(bent, along)); tx = float3(dot(dx, across), 0, dot(dx, along)); ty = float3(dot(dy, across), 0, dot(dy, along)); at = sod.xz; }
    UNITY_BRANCH if (w[0] > 0.01)
    {
        looks[0] = Flat(_Splat0, _Normal0, _Mask0, 2.4, min(soilLevel, 2), sod, tx, ty);
        // Level ground keeps the wet and stays green, a slope is last year's straw. Far off neither: the tints of the slopes are set there.
        // By the smoothed normal and frayed: the slope of the bare height map turns at every cell, and green met brown along straight lines.
        float4 tuft = SAMPLE_TEXTURE2D_GRAD(_GroundNoise, s_trilinear_repeat_sampler, at / 6.1, tx.xz / 6.1, ty.xz / 6.1);
        float high = looks[0].mask.b, close = 1 - smoothstep(25, 70, away);
        float damp = lerp(smoothstep(0.91, 1, n.y + (tuft.r + near.g - 1) * 0.07 + (high - 0.5) * 0.04), 0.5, smoothstep(60, 200, away));
        // Worn to the earth in places, and straw-coloured round them.
        float worn = smoothstep(0.56, 0.74, near.b * 0.75 + wide.r * 0.25 + 0.4 * poor + (tuft.b - 0.5) * 0.3 + (high - 0.5) * 0.12 + (0.5 - damp) * 0.16);
        looks[0].colour = lerp(looks[0].colour, Grey(looks[0].colour) * float3(1.25, 0.95, 0.62), worn * 0.45);
        looks[0].colour = max(0, lerp(Grey(looks[0].colour).xxx, looks[0].colour, lerp(0.88, 0.95, close))) * _DiffuseRemapScale0.rgb * lerp(float3(1, 1.03, 0.8), float3(0.8, 0.92, 0.64), saturate(wide.g * 1.6 + near.r * 0.8 - 0.7)) * lerp(float3(1.1, 0.97, 1), float3(0.84, 1.06, 0.9), damp); // as light as before
        UNITY_BRANCH if (close > 0)
        {
            // Tools/make_sward.py: lit tips over dark hollows, or it was felt, and brighter than the blades that stand in it. More dead stalks in some places than in others.
            float3 turf = looks[0].colour * (0.25 + 1.45 * high);
            turf = lerp(turf, Grey(turf) * float3(1.25, 1.08, 0.5), saturate((tuft.a - 0.5) * 3 + 0.3 + (high - 0.5)) * (1 - 0.35 * damp) * 0.6);
            turf = lerp(turf, float3(0.045, 0.033, 0.022), 0.7 * saturate((0.32 - high) * 6) * smoothstep(0.45, 0.65, tuft.g)); // and here and there earth between them
            // In the light places of a wood few tall blades stand over it (GroundCover) and it lay there as a pale mat of straw: there it is short and green, and moss comes up through it, most towards the needles.
            float mossy = smoothstep(0.2, 0.42, poor);
            UNITY_BRANCH if (mossy > 0)
            {
                float4 bed = SAMPLE_TEXTURE2D_GRAD(_GroundMoss, STONE_SAMPLER, at / 1.2, tx.xz / 1.2, ty.xz / 1.2);
                float3 cushion = lerp(float3(0.0135, 0.020, 0.004), lerp(float3(0.045, 0.064, 0.010), float3(0.094, 0.098, 0.011), saturate(tuft.g * 1.2 - 0.2)), bed.r) * lerp(0.3, 1.2, bed.g);
                turf = lerp(turf, lerp(Grey(turf) * float3(0.62, 0.72, 0.15), cushion / 0.53, smoothstep(0.95, 0.45, high + (tuft.b - 0.5) * 0.8)) * lerp(1, 0.7, _Wetness), mossy);
            }
            looks[0].colour = lerp(looks[0].colour, turf, close);
            looks[0].slope = lerp(looks[0].slope, looks[0].slope * 1.3 + float3(tuft.r - tuft.a, 0, tuft.b - tuft.g) * 0.5, close);
        }
        looks[0].colour *= lerp(float3(0.53, 0.53, 0.5), 1, smoothstep(22, 50, away)); // between standing blades (GroundCover) it lies in their shade; further off its colour stands for theirs
        // Where none stand any more (GroundCover.Reach) the ground has to look like them, up to where a tuft is smaller than a pixel.
        float stand = smoothstep(36, 58, away) * (1 - 0.6 * smoothstep(250, 600, away));
        UNITY_BRANCH if (stand > 0)
        {
            float3 ray = groundFromEye / away;
            float4 field = SAMPLE_TEXTURE2D_GRAD(_GroundNoise, STONE_SAMPLER, q.yx / 170 + 0.3, dx.zx / 170, dy.zx / 170);
            // Gusts lay it over and it shines: as wide and as fast as those that bend the blades (Wind.hlsl).
            float gust = SAMPLE_TEXTURE2D_LOD(_GroundNoise, s_trilinear_repeat_sampler, (p.xz - _Wind.xy * (_Wind.z * _TimeParameters.x + _Wind.w)) / 280, 2).r;
            gust = saturate(gust * 4 - 1.6) * saturate(_Wind.z / 8);
            float sink = max(dot(-ray, n), 0.004), level = log2(max(length(sx), 1e-3) * 512 / 1.6) - 0.5, side = saturate((abs(ray.x) - abs(ray.z)) * 5 + 0.5);
            float2 seen = float2(0.62, 0.5); float rows = smoothstep(0.14, 0.07, sink) * (1 - smoothstep(130, 240, away)); // on a slope one would see how the rows run
            UNITY_BRANCH if (rows < 1) // there one looks down on single tufts, which run together the smaller they are to the eye: as strong from afar, they were a leopard's skin
            {
                float strong = 0.2 * smoothstep(0.5, 0.12, pixel);
                seen = float2(lerp(0.62, smoothstep(0.1, 0.75, Spots(upright, 0.3, pixel)), strong), 0.5 + strong * (Spots(upright.yx, 0.7, pixel) - 0.5));
            }
            UNITY_BRANCH if (rows > 0)
            {
                float2 wavy = p.xz + (SAMPLE_TEXTURE2D_LOD(_GroundNoise, s_trilinear_repeat_sampler, q.yx / 170 + 0.3, 4.5).gb - 0.5) * 13, met = 0; // straight rows looked sown; bent by the finer grain of that picture too they folded into squiggles
                UNITY_BRANCH if (side > 0) met += side * Rows(wavy, ray.xz, sink, level, gust);
                UNITY_BRANCH if (side < 1) met += (1 - side) * Rows(wavy.yx, ray.zx, sink, level, gust);
                met.x = lerp(0.62, met.x, lerp(1, 0.45, smoothstep(45, 110, away))); // their feet are lost among the tips of the next, more so the further off
                seen = lerp(seen, met, rows);
            }
            float3 blades = looks[0].colour * float3(0.76, 0.84, 0.6) * lerp(0.12, 1, seen.x) * lerp(0.65, 1.35, seen.y) * lerp(0.75, 1.2, lerp(0.55, smoothstep(0.35, 0.65, field.r), 0.35 + 0.65 * rows)) * (1 + 0.35 * gust * seen.x);
            blades = lerp(blades, Grey(blades) * float3(1.6, 1.3, 0.75), saturate(seen.x * 2.5 - 1.5) * smoothstep(0.4, 0.62, field.a) * 0.55); // heads of straw, more of them in some places
            blades *= lerp(1.25, 1, smoothstep(60, 150, away)); // where the last blades end one saw a line
            blades *= lerp(1, lerp(float3(0.76, 0.93, 0.78), float3(1.3, 1.08, 0.9), smoothstep(0.3, 0.7, Spots(p.xz, 11, pixel) * 0.65 + Spots(p.zx + 3.7, 3.4, pixel) * 0.35)), 1 - smoothstep(150, 400, away)); // green sorts and pale ones in patches, as among the blades (Wind.hlsl): of one kind it was rubbed cloth
            // A slope is no lawn: low bushes in clumps, dark, and paler hollows between them. Without them the tufts were one hatching in one direction.
            // They stand in strips down it, where the water runs, and fainter on gentle ground: dark and as wide as long, seen as flat as one sees a meadow, they were ovals of paint.
            float2 strip = run * float2(1, 0.22);
            float clumps = Spots(strip, 7, pixel) * 0.35 + Spots(strip.yx, 2.9, pixel) * 0.35 + Spots(run + 5.1, 1.1, pixel) * 0.3, slopes = smoothstep(0.998, 0.985, n.y) * smoothstep(50, 85, away);
            float steep = smoothstep(0.985, 0.95, n.y);
            blades = lerp(blades, lerp(float3(0.034, 0.048, 0.016), float3(0.022, 0.034, 0.013), steep) * (0.6 + 0.8 * seen.y), lerp(0.6, 0.8, steep) * slopes * smoothstep(lerp(0.48, 0.55, steep), 0.68, clumps + (near.r - 0.5) * 0.3));
            blades = lerp(blades, Grey(blades) * float3(1.45, 1.35, 0.7), 0.6 * slopes * smoothstep(0.5, 0.36, clumps + (near.a - 0.5) * 0.3));
            looks[0].colour = lerp(looks[0].colour, blades, stand);
        }
        looks[0].colour = GRASS_AT_DUSK * lerp(ByNight(looks[0].colour), looks[0].colour, smoothstep(80, 300, away)); // or it is a billiard table under the moon; far slopes are greyed below
    }
    UNITY_BRANCH if (w[1] > 0.01)
    {
        looks[1] = Flat(_Splat1, _Normal1, _Mask1, 2.2, min(soilLevel, 1), sod, tx * 0.6, ty * 0.6); // a finer picture than the distance asks for: twigs and needles ran together 5 m off
        UNITY_BRANCH if (away < 16)
        {
            float2 open = Nested(_Mask1, 2.2, sod.xz, tx.xz * 0.6, ty.xz * 0.6, looks[1].mask.b, _LightWay.xyz);
            nested = lerp(lerp(0.35, 1.1, open.x) * lerp(1, 0.45, (1 - open.y) * ByDay() * (1 - _Overcast)), 1, smoothstep(9, 16, away));
        }
        // On photographs the floor is grainy at any distance, three times as much as here: from a few paces on the small copies of the picture lost it and the floor was a smooth sheet. 0.04 is the picture's mean, the division takes back what the bright grains add.
        float grain = 1 + (0.8 + 1.8 * smoothstep(2, 12, away)) * smoothstep(160, 60, away);
        looks[1].colour *= nested * clamp(1 + (Grey(looks[1].colour) / 0.04 - 1) * 0.5 * (grain - 1), 0.35, 2) / (1 + 0.1 * (grain - 1));
        // Paler and darker places, their rims broken up by the needles themselves, and hardly any while the sun is away: wide and soft they were taken for its spots, under cloud too.
        float pale = saturate((near.g - 0.5) * 1.6 + (looks[1].mask.b - 0.45) * 1.8 + 0.5);
        looks[1].colour *= fallen * _DiffuseRemapScale1.rgb * lerp(float3(0.49, 0.48, 0.44), float3(0.67, 0.62, 0.57), lerp(0.5, pale, 0.3 + 0.7 * _LightNet));
        // Needles gather in drifts a hand or two wide, dry and pale on top, black and rotten between them.
        float4 tuft = SAMPLE_TEXTURE2D_GRAD(_GroundNoise, s_trilinear_repeat_sampler, at / 9.7, tx.xz / 9.7, ty.xz / 9.7);
        float4 drift = SAMPLE_TEXTURE2D_GRAD(_GroundNoise, s_trilinear_repeat_sampler, at.yx / 2.9, tx.zx / 2.9, ty.zx / 2.9);
        float dry = saturate((drift.g * 0.55 + tuft.a * 0.45 - 0.5) * 2.6 + 0.5 + (looks[1].mask.b - 0.45) * 1.6); // what lies on top is dry first: a soft edge looked like trodden earth
        dry = lerp(dry, 0.35, 0.8 * max(_Wetness, _Overcast)); // all wet it is of one tone; and without the sun the pale drifts looked like its spots
        looks[1].mask.b = saturate(0.45 + (looks[1].mask.b - 0.45) * grain);
        looks[1].colour *= (0.2 + 1.75 * looks[1].mask.b) * lerp(float3(0.48, 0.51, 0.43), float3(0.68, 0.69, 0.52), dry); // under the blue sky alone redder needles were violet
        looks[1].slope += float3(drift.r - drift.a, 0, drift.b - drift.g) * 1.1 + float3(tuft.r - tuft.a, 0, tuft.b - tuft.g) * 0.6; // humps of litter, or it lies like a sheet
        looks[1].mask.g = 0.55 + 0.5 * looks[1].mask.g; // the gaps are dark in the colour already: twice, and litter in the shade was black
        looks[1].colour = Lifted(looks[1].colour, looks[1].mask.b);
        // Moss creeps over them. GroundCover.Moss is the same sum: its heaps of needles lie beside the carpets.
        float grown = near.b * 0.35 + wide.g * 0.15 - 0.275 + 0.14 * soil; // two fifths of the floor, as in a real spruce wood, and somewhere in every view: by the wide clouds alone whole slopes had none
        UNITY_BRANCH if (grown > -0.6)
        {
            // Carpets a stride wide that swell in the middle and end where their last cushions do, a finger above the needles.
            // Two sizes of cushion, so that neither shows its repeat. Tools/make_litter.py: tone, height, slope.
            float4 bed = SAMPLE_TEXTURE2D_GRAD(_GroundMoss, STONE_SAMPLER, at / 1.2, tx.xz / 1.2, ty.xz / 1.2);
            float4 large = SAMPLE_TEXTURE2D_GRAD(_GroundMoss, STONE_SAMPLER, at.yx / 5.3 + 0.37, tx.zx / 5.3, ty.zx / 5.3);
            float high = bed.g * 0.35 + large.g * 0.65;
            float strewn = smoothstep(0.52, 0.7, looks[1].mask.b) * saturate(drift.r * 3 - 0.5); // the topmost needles lie on the moss
            float edge = grown + (tuft.r * 0.6 + tuft.b * 0.4 - 0.5) * 0.9 + (drift.b - 0.5) * 0.3 + (high - 0.72) * 0.14 + (bed.g - 0.5) * 0.12 + (0.5 - looks[1].mask.b) * 0.1, moss = smoothstep(0, 0.03, edge) * (1 - 0.8 * strewn), deep = smoothstep(0, 0.16, edge);
            float3 green = lerp(float3(0.0135, 0.020, 0.004), lerp(float3(0.045, 0.064, 0.010), float3(0.094, 0.098, 0.011), saturate(tuft.g * 1.2 + drift.a * 0.8 - 0.6)), bed.r);
            looks[1].colour *= 1 - 0.5 * SkyShare() * saturate(1 + edge / 0.04) * (1 - moss);
            looks[1].colour = lerp(looks[1].colour, green * lerp(lerp(0.7, 0.4, deep), 1.35, smoothstep(0.3, 0.9, high)) * lerp(0.65, 1.05, deep), moss);
            looks[1].slope = lerp(looks[1].slope, float3(bed.b - 0.5, 0, bed.a - 0.5) * 0.9 + float3(large.a - 0.5, 0, large.b - 0.5) * 4.5 + float3(tuft.r - tuft.a, 0, tuft.b - tuft.g), moss);
            looks[1].mask = lerp(looks[1].mask, float3(0, 0.6 + 0.4 * high, 0.5 + 0.5 * high), moss);
        }
        // From afar, litter in the open is half overgrown.
        looks[1].colour = lerp(looks[1].colour, float3(0.034, 0.04, 0.017), 0.6 * saturate((away - 30) / 200));
    }
    if (bank) for (int s = 0; s < 2; s++) looks[s].slope = looks[s].slope.x * across + looks[s].slope.z * along;
    float lying = lerp(Lying, 0.95, high_); // round the tarn one walks on slopes of 30 to 40 degrees: from the side its lichen was drawn out to streaks
    UNITY_BRANCH if (w[2] > 0.01 && away < 150)
    {
        UNITY_BRANCH if (held) looks[2] = Hold(_Splat2, _Normal2, _Mask2, 4, bent, sx, sy, lay, rockLevel); // the bare flanks by the tarn's path face between the axes: laid on one of them the rock was drawn out like bark
        else looks[2] = Wall(_Splat2, _Normal2, _Mask2, 4, rockLevel, bent, sx, sy, lay, false, lying);
        looks[2].colour *= _DiffuseRemapScale2.rgb;
        looks[2].slope *= lerp(1, 2.2, lies);
        looks[2].colour = lerp(looks[2].colour, Grey(looks[2].colour) * float3(1.02, 1, 0.97), 0.6 * lies) * lerp(1, 0.75, lies); // as dark as the walls beside it
    }
    UNITY_BRANCH if (w[3] > 0.01)
    {
        // River pebbles at the lake, broken stone higher up.
        float scree = saturate((p.y - 6) / 20);
        // Round the plunge pool lie the brook's own pebbles (WetBed.hlsl): in the shade the grey rock beside them was black.
        if (_FallFoot.w > 1) scree *= smoothstep(20, 36, distance(p.xz, _FallFoot.xz));
        UNITY_BRANCH if (scree < 1)
        {
            looks[3] = Flat(_Splat3, _Normal3, _Mask3, 3, min(soilLevel, 1), bent, dx, dy);
            // Their picture holds grey, brown, green and violet stones under one warm light. Without that light, each with more of its own colour and the palest held back: under a low sun the whole beach was one cream.
            float3 own = looks[3].colour * float3(0.86, 1, 1.24);
            own = max(0, lerp(Grey(own).xxx, own, 1.5)) * pow(min(1, 0.17 / max(Grey(own), 0.01)), 0.55);
            looks[3].colour = lerp(looks[3].colour, own, smoothstep(-0.3, 0.3, p.y));
            looks[3].colour *= _DiffuseRemapScale3.rgb * lerp(0.75, 0.5, saturate((p.y - 8) / 6)); // or patches of gravel in the turf shine like snow
            looks[3].colour *= lerp(0.72, float3(0.58, 0.54, 0.48) * (1 - 0.3 * _Wetness), smoothstep(0.7, 1.6, p.y)); // above the waves' reach dust and lichen dull them: under a low sun they lay in the camp like scraps of paper
            looks[3].colour *= 1 - 0.6 * (1 - 0.5 * _Wetness) * lerp(smoothstep(0.36, 0.1, looks[3].mask.b), 0.2, smoothstep(6, 20, away)); // no sun reaches between pebbles: in their picture the gaps are one stop darker than the stones, and at noon the shore lay there like a photograph. Half of it in the rain, which darkens them by itself. They take a fifth of the ground: far off, where none is seen for itself, that share of it
        }
        UNITY_BRANCH if (scree > 0)
        {
            // Fans of fallen stone are the palest thing on a mountain: freshly broken, without lichen, in runs from the gully down. The large stones roll furthest: small ones lie under the wall.
            // Down in the valley it has lain for long and is as grey as the wall it came from: as pale as fresh stone it was the whitest thing in every picture, a sheet laid on the turf.
            float old = 1 - smoothstep(500, 750, p.y), low = smoothstep(0.8, 0.93, n.y), // where the slope eases, at its foot
                coarse = smoothstep(0.4, 0.85, lerp(open, open * 0.45 + low * 0.55, old) + (near.g - 0.5) * 0.45 - 0.7 * smoothstep(650, 850, p.y)); // high up the frost breaks it small
            float level = smoothstep(0.89, 0.95, n.y) * old; // gravel that shows through the turf of a meadow: small and earthy, or it was a white sheet spread to dry
            coarse *= 1 - level;
            float fan = smoothstep(7, 16, away);
            Look stones = (Look)0, heap = (Look)0;
            UNITY_BRANCH if (fan < 1) stones = Scree(coarse, bent.xz, dx.xz, dy.xz);
            UNITY_BRANCH if (fan > 0)
            {
                // Up at the tarn the stones grow with the distance, or there is nothing to see. In the valley they hardly do: at 160 m they were as large as sheds, and the fan a wall of tiles. Finer and coarser runs lie side by side.
                float afar = log2(max(away, 7) / 20), grow = lerp(0.6 * afar + coarse - 0.6, min(0.4 * afar, 0.33) + 0.5 * coarse - 0.4 + (Spots(run * float2(1, 0.35), 9, pixel) - 0.5) * 0.6, old);
                float beside = smoothstep(60, 110, away) * step(p.y + (near.r - 0.5) * 80, 650); // near by one looks down on them
                UNITY_BRANCH if (beside < 1) heap = Heaped(grow, bent.xz, dx.xz, dy.xz, near.b, coarse);
                UNITY_BRANCH if (beside > 0)
                {
                    Look up = Heaped(grow, Laid(p, down), Laid(sx, down), Laid(sy, down), near.b, coarse);
                    up.slope = LaidBack(up.slope.xz, down) * 1.4;
                    heap = Mix(heap, up, saturate(beside * 3 - 1 + 6 * beside * (1 - beside) * (up.mask.b - heap.mask.b)));
                }
                heap.colour *= lerp(0.85, 1, smoothstep(150, 900, away)) * lerp(1, (0.56 + 0.56 * heap.mask.b) * float3(1.08, 1, 0.88), old); // the shade in all the gaps
            }
            // Splinters of one size, with earth and handfuls of grit in the gaps. The painted slabs among them were a mosaic: what is larger lies there itself (TarnBuilder.Chips).
            float sorted = smoothstep(650, 850, p.y) * (1 - smoothstep(25, 70, away));
            UNITY_BRANCH if (sorted > 0)
            {
                float lot = Spots(p.xz, 2.1, pixel) * 0.6 + Spots(p.zx, 0.7, pixel) * 0.4;
                Look base = Mix(stones, heap, fan), grit = Scree(0, bent.xz * 3.1, dx.xz * 3.1, dy.xz * 3.1);
                base = Mix(base, grit, sorted * smoothstep(0.6, 0.7, lot + (0.5 - base.mask.b) * 0.3));
                base.colour = lerp(base.colour, float3(0.56, 0.49, 0.4) * (0.6 + 0.5 * grit.mask.b), sorted * smoothstep(0.32, 0.14, base.mask.b + (0.5 - near.b) * 0.3));
                stones = heap = base;
            }
            stones.colour = lerp(stones.colour, heap.colour, fan) * float3(0.158, 0.146, 0.13) * (0.4 + 0.5 * near.a + 0.7 * Cloud(q.yx / 43).g) * lerp(0.6, 1.4, shape.g) * lerp(1, 0.6 * lerp(0.68, 1.1, coarse), old); // fine and dark under the wall, where it is damp
            // In the sun a fan is nearly as pale as the wall it came from; darker it was a stain. Without the sun, under cloud and towards evening, it lies in the same shade as the grass: it stood there white and lilac, as bright as at noon.
            stones.colour *= lerp(1, lerp(lerp(0.65, 1, _LightNet), lerp(float3(0.95, 1, 0.9), 1.4, _LightNet), smoothstep(40, 120, away)), old) * lerp(runs, float3(0.55, 0.51, 0.43), level);
            stones.colour *= lerp(1, float3(0.7, 0.68, 0.63), smoothstep(650, 850, p.y)); // grown over with lichen; what feet keep bare is the pale line in it (Path.hlsl)
            stones.slope = lerp(stones.slope, heap.slope, fan); stones.mask = lerp(stones.mask, heap.mask, fan);
            looks[3] = Mix(looks[3], stones, scree);
        }
    }
    UNITY_BRANCH if (w[4] > 0.01 && away < 150)
    {
        UNITY_BRANCH if (held) looks[4] = Hold(_Splat5, _Normal5, _Mask5, 5, bent, sx, sy, lay, rockLevel);
        else looks[4] = Wall(_Splat5, _Normal5, _Mask5, 5, rockLevel, bent, sx, sy, lay, false, lying);
        looks[4].colour *= _DiffuseRemapScale5.rgb * lift;
    }

    UNITY_BRANCH if (away > 3 && w[2] + w[4] > 0.01)
    {
        Look crag = Crag(p, sx, sy, lay, Broken(p, wide, near), away, smoothstep(0.42, 0.58, n.y + (near.r - 0.5) * 0.25) * step(p.y, 550)); // not `bent`: it turns within 18 m, and cracks and ledges came out as waves
        // What breaks off a wall lies at its foot as steep as it can, some 35 degrees, and from afar it is one even grey.
        float talus = smoothstep(-0.03, 0.03, n.y - 0.78 + (0.8 - open) * 0.3 + (0.5 - crag.mask.b) * 0.14 + (near.g - 0.5) * 0.1); // highest up in the gullies
        crag.colour = lerp(crag.colour, (1.5 + 0.3 * (near.a - 0.5)) * lerp(0.5 * runs, 1, smoothstep(250, 550, p.y)), talus); crag.slope *= 1 - 0.85 * talus; crag.mask.g = lerp(crag.mask.g, 1, talus);
        float slab = smoothstep(0.5, 0.7, n.y) * smoothstep(550, 250, p.y); // what leans back at the head of the meadow meets the sun full on and shows its beds squeezed: it was birch bark
        crag.colour = lerp(crag.colour, 1, 0.4 * slab); crag.slope *= 1 - 0.3 * slab;
        crag.colour *= lerp(1, lerp(float3(0.6, 0.63, 0.57), 0.82, _LightNet) * lerp(1, 0.72, slab), smoothstep(550, 250, p.y) * smoothstep(80, 160, away)); // nor do the valley's walls shine down on the meadows
        crag.colour = lerp(crag.colour, 1, 0.4 * lies); crag.mask.g = lerp(crag.mask.g, 1, 0.4 * lies); // its upright cracks ran down the humps like fur
        crag.colour = lerp(crag.colour, 1, 0.65 * hill); crag.slope *= 1 - 0.5 * hill; crag.mask.g = lerp(crag.mask.g, 1, 0.5 * hill); // the hill is no wall: a mountain's cracks, a stride apart, were its stripes
        looks[2] = Afar(looks[2], crag, SAMPLE_TEXTURE2D_LOD(_Splat2, STONE_SAMPLER, 0.5, 12).rgb * _DiffuseRemapScale2.rgb, away, 3);
        looks[4] = Afar(looks[4], crag, SAMPLE_TEXTURE2D_LOD(_Splat5, STONE_SAMPLER, 0.5, 12).rgb * _DiffuseRemapScale5.rgb * lift, away, 3);
    }

    float3 tint = RockTint(p, n, wide, near);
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
        float b = max(0, v[j] - top + 0.16) * step(0.01, w[j]); // narrower, and grass would end at fallen needles as if cut
        k.colour += looks[j].colour * b; k.slope += looks[j].slope * b; k.mask += looks[j].mask * b;
        total += b;
    }
    k.colour /= total; k.slope /= total; k.mask /= total;
    float rock = saturate(w[2] + w[4]);

    // The bed of the lake, the pond and the tarn. Waves keep the edge clean; further down fine silt fills the gaps first and then covers all but the larger stones, in patches.
    float deep = (distance(p.xz, _Pond.xy) < _Pond.z ? _Pond.w : distance(p.xz, _Tarn.xy) < _Tarn.z ? _Tarn.w : 0) - p.y, under = smoothstep(0, 0.2, deep);
    UNITY_BRANCH if (under > 0)
    {
        float2 lie = p.xz / 9.7;
        float2 turned = float2(p.x * 0.8 + p.z * 0.6, p.z * 0.8 - p.x * 0.6) / 37;
        float drift = Cloud(lie).g * 0.22 + Cloud(turned).g * 0.43 + near.r * 0.35, // the small pattern alone came back every 9.7 m: a checkerboard of weed seen from the boat
             rest = smoothstep(0.35, 2.6, deep + (drift - 0.5) * 3.2);
        float silt = smoothstep(0.1, 0.42, rest * 1.15 - k.mask.b * 0.75) * (1 - rock * 0.6);
        // A brown film on the stones where light reaches them and the waves do not scour.
        k.colour *= lerp(1, float3(0.86, 0.84, 0.58), smoothstep(0.15, 0.7, deep) * 0.8);
        k.colour = lerp(k.colour, float3(0.27, 0.235, 0.165) * (0.75 + 0.5 * drift), silt * 0.88);
        k.slope *= 1 - silt * 0.8;
    }

    float3 facing = normalize(n - (k.slope - n * dot(n, k.slope)) * 1.2);

    Grow(k, rock * (1 - 0.8 * smoothstep(30, 250, away)), facing, n, p, near, open); // on every ledge of a far wall it made the whole mountain green

    // Beyond the planted map the wood is only a dark, uneven green.
    float wood = _Canopy * w[1];
    k.colour = lerp(k.colour, float3(0.028, 0.045, 0.016) * (0.5 + near.a), wood);

    float cover = 0;
    // Snow stays on every ledge that the small shape of the rock offers, and thins out in tongues and crumbs towards a drop. Steeper than some 60 degrees it slides off.
    UNITY_BRANCH if (snow > 0.01)
    {
        // By the ground itself: where it drops, the smoothed normal would hang a comb of snow under every ledge.
        float lies = facing.y + min(0, lie.y - n.y), thin = saturate((0.95 - lies) * 3);
        float rest = snow * 1.5 - 0.35 * k.mask.b - 1.5 * saturate(0.72 - lies) - 3.5 * saturate(0.5 - lies) * saturate((700 - away) / 200) + (near.r - 0.5) * 0.5 ;
        UNITY_BRANCH if (away < 500) rest += Crumbs(_Mask2, q) * thin;
        // On broken stone it lies in sheets with a border, and only there do stones look out: everywhere at once they were a print on it.
        UNITY_BRANCH if (p.y > 800 && away < 300) rest += (0.2 * k.mask.b + (Spots(p.xz, 3.1, pixel) * 0.65 + Spots(p.zx, 0.9, pixel) * 0.35 - 0.5) * 1.5) * saturate(w[3] * 2) * smoothstep(300, 150, away);
        float white = smoothstep(0.22, 0.46, rest);
        UNITY_BRANCH if (white > 0.01)
        {
            // Far off, snow smeared down a wall cannot be told from other snow: one plane will do.
            Look s = Wall(_Splat4, _Normal4, _Mask4, 6, min(soilLevel, 2), bent, sx, sy, away < 200 ? lay : float3(0, 1, 0), true);
            k.mask = lerp(k.mask, float3(0.35, lerp(1, s.mask.g, 0.4), s.mask.b), white);
            k.colour = lerp(k.colour, lerp(0.72, 0.86, s.mask.b), white);
            facing = normalize(lerp(facing, normalize(n - (s.slope - n * dot(n, s.slope)) * 0.6), white));
        }
        k.colour *= 1 - 0.4 * smoothstep(-0.15, 0.22, rest) * (1 - white) * smoothstep(300, 150, away); // what it melts into is wet
        cover = white;
    }
    float2 step2 = float2(ddx(cover), ddy(cover));
    UNITY_BRANCH if (p.y > 800 && away < 80) // and it is a hand deep: its rim catches or loses the light
    {
        float3 rx = cross(sy, n), ry = cross(n, sx); float turned = dot(sx, rx);
        float3 rim = (step2.x * rx + step2.y * ry) * sign(turned) / max(abs(turned), 1e-9) * 0.07;
        facing = normalize(facing - rim / max(1, length(rim)) * smoothstep(80, 40, away));
    }

    // Waves keep the edge of the lake dark and shiny, the gaps between stones wettest. The pond lies still and wets less.
    float over = distance(p.xz, _Pond.xy) < _Pond.z ? max(0, p.y - _Pond.w) * 4 : distance(p.xz, _Tarn.xy) < _Tarn.z ? max(0, p.y - _Tarn.w) * 2.6 : p.y;
    // Soaked where waves reach, between and over the stones alike; above that damp, drying first on top of the stones.
    float wet = max(smoothstep(0.68, 0.46, over + (near.b - 0.5) * 0.35 + k.mask.b * 0.1), 0.6 * smoothstep(1.15, 0.5, over + (near.b - 0.5) * 0.6 + k.mask.b * 0.3));
    // Under water there is no film of it to shine or to swallow light a second time: the water itself does both.
    // It ends a hand's breadth from the edge: carried on to where the water is 20 cm deep, shallows were black, with the sun white on the bed, up to a line where the bed turned pale.
    float drowned = saturate(deep * 25);
    // Wet stones keep a good half of their brightness and gain in colour. Litter is dark when dry: darkened as much as they are it was a bank of tar.
    // Dry ones are greyer than their picture: on photographs of shingle at noon red, green and blue are as good as equal, here it was cream (now for the most part undone where the pebbles are read).
    // Rain does more to pebbles, all of them and those the waves had wetted too: the shore looked the same as on a dry day.
    float litter = saturate(w[1]), rain = Wet(p) * (1 - under), soaked = rain * saturate(w[3]), dark = max(wet, soaked), pebbles = saturate(w[3]) * (1 - saturate((p.y - 6) / 20));
    k.colour = max(0, lerp(Grey(k.colour).xxx, k.colour, 1 + lerp(0.25, 0.5, soaked) * dark * (1 - drowned) - 0.1 * pebbles * (1 - dark) * (1 - under))) * lerp(1, lerp(lerp(0.55, 0.5, soaked), 0.72, max(drowned, litter)), dark);
    k.colour *= lerp(1, Porous(k.colour * 2), soaked * (1 - litter)); // twice: it is already halved
    float trees = 0;
    UNITY_BRANCH if (soaked > 0.01) trees = smoothstep(0.08, 0.45, Among(p.xz, 3).y) * soaked;
    k.colour *= Lichened(trees);

    surface.albedo = saturate(k.colour * lerp(0.72, 1, open));
    // The sky's light is raised at night for the ground one walks on. Far slopes had it too, and rock stood paler than the sky behind it: there it is as real as the sky.
    float far = smoothstep(80, 300, away);
    float crag = 0; // rock that stands in a wood, as behind the practice cliff
    UNITY_BRANCH if (SkyShare() < 1 && w[2] + w[4] > 0.01) crag = saturate((w[2] + w[4]) * Among(p.xz, 4).y * 1.5);
    surface.albedo = lerp(surface.albedo, ByNight(surface.albedo), max(max(saturate(w[1]), far), crag));
    surface.albedo *= lerp(1, float3(0.78, 1, 1.16), far * (1 - SkyShare())); // after sunset the blue sky alone lights a wall; HDRP's twilight is brown
    float moonlit = lerp(1, lerp(0.3, 1, SkyShare()), far); // rock under a full moon stood as bright as its sky, on photographs two stops under it. Taken from what the moon itself lights: the sky's part gets it back below
    surface.albedo *= moonlit;
    surface.normalData = facing;
    float glassy = lerp(smoothstep(60, 15, away), 1, ByDay()); // by night the wet stones of a far shore, each smaller than a pixel, mirrored moon and sky in a glaring band
    surface.smoothness = lerp(k.mask.r * lerp(0.75, 0.35, saturate(rock + w[3])), lerp(0.2, 1, glassy) * lerp(lerp(0.45, 0.85, k.mask.b * (1 - litter)), 0.1, drowned), wet); // the film shines on top of the stones, between them it is broken; dry rock is dull: any shine washes whole slopes out against a low or high sun
    float soaks = saturate(w[0] + w[1] + rock), turf = rain * saturate(w[0]);
    Soak(rain * (1 - wet), facing.y, (1 - cover) * soaks * lerp(1, 0.4, turf), surface.albedo, surface.smoothness, lerp(lerp(0.78, 0.6, saturate((p.y - 6) / 20)), 0.42, soaks)); // broken stone is rougher than pebbles
    groundSheen = Sheen(soaked * (1 - drowned) * ByDay() * smoothstep(0.35, 0.85, k.mask.g), facing, -groundFromEye, trees, _SunWay.xz);
    float film = Film(rain, facing, -groundFromEye, surface.smoothness) * lerp(1, 0.3, turf) * Boughs(trees) * (1 - 0.55 * soaked * smoothstep(3, 12, away)); // far off pebbles mirror the woods and hills over there, not the sky: with it all the shore in the rain was lilac and paler than at one's feet. Wet turf mirrors no more than wet needles
    float stands = rain * litter * wet * smoothstep(0.5, 0.35, k.mask.b); // at the lake's edge the rain stands between the needles and gives back the sky
    surface.normalData = normalize(lerp(facing, n, stands));
    surface.smoothness = lerp(surface.smoothness, 0.88, stands);
    // Needles and blades point all ways and catch the lantern from any side: carried low it left the far side of every hump black, as if the floor had holes.
    UNITY_BRANCH if (_Lantern.w > 0)
    {
        float3 to = _Lantern.xyz - p; float apart = length(to); to /= apart;
        surface.normalData = normalize(surface.normalData + to * max(0, 0.7 * dot(n, to) - dot(surface.normalData, to)) * saturate(w[0] + w[1]) * smoothstep(16, 8, apart));
    }
    film = lerp(film * lerp(1, glassy, wet), 1, stands);
    surface.metallic = 0;
    // Broken litter and moss have no gloss: they scatter that light. HDRP gives every surface some, for these dark ones half of what the sun lit, and the shade had none of it: it was a stop too dark.
    // Nor has turf near by: by day it wore a blue film of sky, teal under cloud and pale in the sun, and the blades that stand in it did not.
    // Rained on it is as dull as the wet needles: with its film it lay there like milk.
    float lawn = saturate(w[0]) * (1 - smoothstep(60, 200, away)), sward = lawn * (1 - rain);
    // Wet or dry, near or far (`lawn` and what lies beyond it): when the sun came out low after the rain, the moss of the turf was a field of snow and the far hills stood white (HDRP's sheen at a grazing look is ten times what turf gives).
    groundMatt = saturate(litter * (1 - 0.4 * rain) * ByDay() + saturate(w[0])); // turf by night too: towards a full moon it shone as pale as the path; soaked needles keep a little gloss; with all of it the bare floor was blue-black in the rain
    surface.albedo += (float3(0.0146, 0.0127, 0.0108) * nested * nested * fallen * litter * (1 - rain) + float3(0.008, 0.009, 0.0045) * sward) * ByDay(); // a little brown: grey, the shade under a blue sky looked like charcoal
    groundDull = 1 - film * (1 - 0.85 * saturate(w[1] + lawn + w[3] * (1 - rain) * saturate((p.y - 6) / 20)) * (1 - wet)); groundGlow = lerp(1, FloorGlow(), saturate(w[1])) * lerp(1, OpenNight(1.35) * BlueHour(), saturate(w[3]) * (1 - far)); // loose needles mirror no sky: shade under the firs shone blue, as if wet
    groundGlow *= 1 + 0.35 * sward * _Overcast; // blades catch the light of a grey sky from all sides: beside them the trodden strip along a trail lay there as a flat dark green
    surface.ao = lerp(k.mask.g * lerp(0.45, 1, open), 1, 0.6 * turf) * // without the sun the ground between the tufts was a black hole: they shade it already on the screen
         lerp(1, FloorShare(), saturate(w[1])) * lerp(1, SkyShare(), max(far, crag)) / moonlit; // under the firs, where needles lie
    surface.albedo *= 1 - rain * saturate(0.42 * w[3] + 0.4 * rock * (1 - cover)) * saturate((p.y - 6) / 20); // broken stone is rougher than pebbles and drinks more, and so do the slabs over it: they were the palest thing in the rain
    // By day stones lie in what the sunlit ground round them throws back (none in the rain), which HDRP does not reckon, and the gaps between them are dark in the colour already: a wall's shade was a black hole in its scree.
    float shaded = (1 - saturate(w[0] + w[1])) * (1 - under) * (1 - far) * ByDay(), stone = shaded * smoothstep(0.1, 0.3, _SunWay.y); // nor does a sun that has left the ground: in the evening shade scree stood white as at noon
    surface.ao = lerp(surface.ao, 1, 0.8 * shaded * lerp(saturate((p.y - 6) / 20), 0.65, rain)); groundGlow *= lerp(1, float3(1.6, 1.5, 1.4), stone * (1 - rain)); // with all their shade in the rain, pebbles had rims of ink
    surface.ao *= 1 - 0.55 * (1 - saturate(w[0] + w[1])) * saturate(_Wetness - Wet(p)); // what a cloth keeps dry it also keeps from the sky: dry gravel under the tent lay there like a patch of sun. Not the wood's floor: its boughs' shade is reckoned already
#endif
}
#endif
