#include "Assets/Shaders/Rings.hlsl"
#include "Assets/Shaders/SkyShare.hlsl"
#include "Assets/Shaders/Polar.hlsl"

TEXTURE2D(_StreamNoise); // xy: slope of ripples, z: their height, w: foam, dense where it holds longest
SAMPLER(sampler_StreamNoise);
#ifndef WARM
TEXTURE2D(_FallWater); // see Fall.shader
float4 _FallFoot, _FallRight, _FallFace, _FallSun, _FallShade; // see Fall.shader
#endif
float4 _SunLight; // set by Campfire.cs
float4 _Brook; // x: how much water comes down, 1 on a dry day; y: seconds; z: seconds that go faster when more comes down; w: how brown it runs after rain
float4 _RiseRings[8]; // rises on running water, set by Rings.cs: xy the middle on the map, carried by the current; z seconds since, below 0 none; w metres it spreads to
float _RiseForce[8];
#ifndef WARM
// Fish standing in the brook, set by Holding: xyz the middle, w half the length (0: none); the way each faces, w how dark its shadow is; the flank it turns to the eye, w how much of its silver flashes just now.
float4 _FishLie[4], _FishWay[4], _FishSide[4], _FishSun; // _FishSun: xy how far aside the sun's ray runs in the water for each metre up, z how much brighter than the bed around it silver is

// Its shadow on the bed: in clear water that is seen before the fish, and the sun's own shadow map is far too coarse for a hand's length of fish.
// And the flash of one that takes food: a band of scales along the flank, small mirrors, while back, belly and fins keep their paint.
void Fishes(inout float3 bed, float dim, float lit, float2 seen)
{
    float3 at = GetAbsolutePositionWS(ComputeWorldSpacePosition(seen, LoadCameraDepth(saturate(seen) * _ScreenSize.xy), UNITY_MATRIX_I_VP));
    float shade = 0, silver = 0, bright = 0;
    bool by = false;
    float dusk = saturate((_FishSun.z - 1.8) / 2.7); // 0 while the sun is on the water
    [unroll] for (int i = 0; i < 4; i++)
    {
        float reach = _FishLie[i].w;
        float3 d = at - _FishLie[i].xyz, way = _FishWay[i].xyz, side = _FishSide[i].xyz;
        UNITY_BRANCH if (reach > 0 && dot(d, d) < 4)
        {
            by = true;
            float up = -d.y;
            float2 q = d.xz + _FishSun.xy * up, flat = normalize(way.xz);
            float a = dot(q, flat) / reach, b = abs(q.x * flat.y - q.y * flat.x) / reach;
            float wide = a > -0.75 ? 0.24 * sqrt(saturate(1 - a * a * 0.9)) : 0.08 + 0.7 * (-0.75 - a); // the body, then the fan of the tail
            float soft = 0.05 + 0.25 * max(up, 0);
            shade = max(shade, _FishWay[i].w * smoothstep(soft, -soft, b - wide) * smoothstep(1 + soft, 1 - soft, abs(a)) * saturate((up - 0.06) * 25));
            float along = dot(d, way) / reach, high = dot(d, cross(way, side)) / reach;
            // Near by a line along the scales, no brighter than a pebble. From 8 m on most of the flank and, with the sun off the water, a true mirror's flash (in the sun it was a fish cut out of white paper): at a pebble's brightness the dark fish only vanished for that moment. Never less than three pixels of 1440 high.
            float off = distance(_FishLie[i].xyz, _WorldSpaceCameraPos), far = smoothstep(4, 8, off), tall = max(lerp(0.08, 0.17, far), 3.0 / 1440 * off / (abs(UNITY_MATRIX_P._m11) * reach));
            float s = _FishSide[i].w * step(abs(dot(d, side)), 0.3 * reach) * smoothstep(tall + 0.03, tall - 0.03, abs(high)) * smoothstep(-0.7, -0.45, along) * smoothstep(0.68, 0.5, along);
            if (s > silver) { silver = s; bright = lerp(_FishSun.z, lerp(2, 5.5, dusk), far); }
        }
    }
    // The colour of the very pixel whose depth was read (Behind): blended with its neighbours, the sunlit bed got into the rim of back and fins without the water over it, and every brook fish wore white glints.
    UNITY_BRANCH if (by) bed = SampleCameraColor((floor(saturate(seen) * (_ScreenSize.xy - 1)) + 0.5) * _ScreenSize.zw, 0) * lit;
    bed *= 1 - shade;
    UNITY_BRANCH if (silver > 0.01) bed = lerp(bed, SampleCameraColor(seen, 5) * dim * bright, silver * lerp(0.6, 1, dusk));
}
#endif

// Slope of the rings of rising fish, as a trout's take shows on running water: the water bulges over its nose for a moment, then two or three
// thin rings run out one inside the other, the outer one lowest, each a few fine waves behind its front (as Rings.hlsl draws the lake's:
// capillary waves of some centimetres, the older the longer), broken by the riffle and gone in some two seconds. One fat 20 cm ripple was
// drawn here before, a rubber hoop growing on the water (Logs/tackle-edit/02-rods-brooktake). Never finer than about five pixels a wave as long as that is
// no more than 14 cm: at three, the smoothing from picture to picture wiped the ring of a take 7 m off away, and only its foam was seen.
float3 RiseRings(float3 p, out float lens)
{
    float2 slope = 0;
    lens = 0; // how its crests gather the sun on the bed, its troughs spread it: over a sunlit bed that is what one sees of a ring
    float footprint = max(length(fwidth(p.xz)), 1e-4);
    [unroll] for (int i = 0; i < 8; i++)
    {
        float4 r = _RiseRings[i];
        UNITY_BRANCH if (r.z >= 0)
        {
            float t = saturate(r.z / (1 + r.w * 0.6)); // as long as Rings.Carry keeps it
            float2 d = p.xz - r.xy;
            float away = length(d);
            float2 outward = d / max(away, 0.02);
            // The bulge over the nose, for the first fifth of a second.
            float dome = exp(-away * away / 0.012) * saturate(1 - r.z / 0.2);
            float2 one = -outward * (away / 0.006) * dome * 0.17;
            // The current pulls it out of round and tears it into arcs, more and more, another way for each fish.
            float side = atan2(d.y, d.x), front = lerp(0.04, r.w, 1 - (1 - t) * (1 - t));
            away += front * 0.09 * t * (sin(side * 2 + i * 2.1) + 0.6 * sin(side * 5 - i * 1.3 + r.z * 2));
            // Three or four waves, the outermost the clearest and the next always three quarters as far behind it as that before: ten even ones looked drawn with
            // compasses. No wave under five pixels: finer ones are wiped out by the smoothing over time.
            float k = (front - away) / max(0.3 * front, 5 * footprint);
            k = k > 0 ? log2(max(1 - 0.25 * k, 0.1)) / log2(0.75) : k * 1.5;
            float rings = (k > 0 ? exp(-0.4 * k) * smoothstep(4, 2.5, k) : exp(-6 * k * k));
            float torn = saturate(0.55 + 0.6 * sin(side * 4 + i * 1.7 + k) * sin(side * 3 - i * 2.3 + 1.1));
            rings *= lerp(1, torn, 0.3 + 0.6 * t) * (1 - t * t) * smoothstep(0, 0.05, r.z);
            one += outward * sin(6.2832 * k) * rings * 0.35;
            lens += cos(6.2832 * k) * rings * _RiseForce[i];
            slope += one * _RiseForce[i];
        }
    }
    return float3(slope.x, 0, slope.y);
}

// The pattern is carried along by the current. Two copies take turns, so that it never shears for long.
float4 Carried(float2 uv, float2 way, float scale, float time, float life)
{
    float a = frac(time / life), b = frac(time / life + 0.5);
    float4 one = SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, (uv - way * (a - 0.5) * life) * scale + floor(time / life) * float2(0.37, 0.61));
    float4 two = SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, (uv - way * (b - 0.5) * life) * scale + floor(time / life + 0.5) * float2(0.71, 0.23) + 0.5);
    float w = abs(a * 2 - 1);
#ifdef WARM
    return lerp(one, two, w);
#else
    return 0.5 + (lerp(one, two, w) - 0.5) / sqrt(w * w + (1 - w) * (1 - w)); // a mean of two is flatter than either: twice a turn all foam sank below its threshold together
#endif
}

#ifndef WARM
// What falls through the gaps of a cascade (StreamBuilder.Tongue): glassy where it leaves the lip, torn and white within a hand's breadth, its strands drawn out as each bit of water falls by itself.
void Thrown(FragInputs input, float3 V, PositionInputs posInput, inout SurfaceData surfaceData, inout BuiltinData builtinData)
{
    float id = floor(input.texCoord0.x / 100), x = input.texCoord0.x - id * 100 - 50, t = input.texCoord0.y, e = input.color.r * 2 - 1, springs = step(0.75, input.color.b);
    float3 n = normalize(input.tangentToWorld[2]), across = normalize(cross(float3(0, 1, 0), V));
    n *= dot(n, V) < 0 ? -1 : 1;
    surfaceData.metallic = 0;
    surfaceData.ambientOcclusion = 1;
    float a, torn = 1, full, film = 0, close = smoothstep(13, 10.5, length(posInput.positionWS)); // only near by the picture behind is read; further off a dark film does
    float3 rough = 0;
    UNITY_BRANCH if (input.color.b > 0.05 && input.color.b < 0.25)
    {
        // The skin that slides over the stone under the lip (Drape): clear, with some white threads; they grow together to white as it leaves the stone, and grey hollows stay between them.
        float left = fmod(_Brook.y, 64) - t, w = input.color.g;
        x += max(t, 0) * (0.04 * sin(left * 9 + x * 5 + id) + 0.02 * sin(left * 23 - x * 9 + id * 3));
        float4 water = SAMPLE_TEXTURE2D(_FallWater, sampler_StreamNoise, float2(x / 0.45 + id * 0.37, left * 0.75));
        float thread = SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, float2(x * 5.3 + id * 0.61, left * 1.3125)).z, lump = SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, float2(x * 1.7 + id * 0.21, t * 0.5 + id * 0.7)).z; // stays: where it is thin the stone always shows, only the threads run (films). Carried along, the whole fall went white and empty twice a second
        float fine = SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, float2(x * 13.7 + id * 0.43, left * 2.8125)).z;
        thread = 0.5 + (thread + fine - 1) * 0.9;
        float inside = smoothstep(0, 0.12, 1 - abs(e + 0.06 * w * sin(t * 13 + id * 2 + e)) - w * (0.5 * saturate(1.15 - water.z * 0.6 - thread * 0.7) + 0.3 * saturate(lump - 0.35))); // its sides come apart into threads: whole, they were cut with a knife
        float over = (water.z - 0.5) * 0.3 + thread * 0.6 + (lump - 0.5) * 0.7 - 0.65 + lerp(0.3, 1.1, w * lerp(0.85, 1.1, saturate(_Brook.x - 0.5)));
        full = smoothstep(0, 0.85, over) * inside;
        film = (1 - full) * inside * lerp(1, 0.35, w) * smoothstep(0, 0.5, input.color.a) * lerp(0.4, 1, close);
        a = saturate(full * smoothstep(0, 0.5, input.color.a) + film);
        full /= max(a, 0.01);
        rough = (across * (0.5 - water.x + (0.5 - thread) * 0.6) + float3(0, 0.5 - water.y, 0)) * 1.6;
        torn = full;
        full *= lerp(0.42, 1, smoothstep(0.3, 0.75, thread * 0.6 + water.z * 0.4)); // grey furrows down to the foot, and along each thread its tone changes
    }
    else if (springs < 1)
    {
        // The heap where it lands: froth that wells up in the middle and is torn at its edge.
        float time = fmod(_Brook.y, 64);
        float4 one = SAMPLE_TEXTURE2D(_FallWater, sampler_StreamNoise, float2(x, t) * 1.7 + float2(id * 0.37, -time * 0.375)), two = SAMPLE_TEXTURE2D(_FallWater, sampler_StreamNoise, float2(t, x) * 2.6 + float2(time * 0.3125, id * 0.61));
        float over = (one.z + two.z) * 0.5 - 1 + saturate(1.4 - 1.35 * input.color.r);
        float beads = SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, float2(x, t) * 7.3 + float2(id * 0.21, -time * 0.875)).z;
        over += (beads - 0.5) * 0.9 - 0.15; // bubbles down to its edge: by the two large patterns alone it was a cap of snow
        float lands = smoothstep(0.35, -0.35, t) * smoothstep(1, 0.6, input.color.r); // under a skin (Drape) white all through where it strikes, and torn only where it runs out
        over += 0.7 * lands;
        full = saturate(over * 1.1) * lerp(0.55, 1, beads); a = smoothstep(0, 0.9, over) * smoothstep(1, 0.65, input.color.r); // it thins out on the water
        rough = float3(one.x + two.y - 1, 0, one.y + two.x - 1) * 1.3;
    }
    else
    {
        // What springs up is drops, and thick only at its foot: as a sheet it stood there like torn paper.
        float left = fmod(_Brook.y, 64) - t;
        x += t * (0.05 * sin(left * 9 + x * 5 + id) + 0.02 * sin(left * 23 - x * 9 + id * 3));
        float4 water = SAMPLE_TEXTURE2D(_FallWater, sampler_StreamNoise, float2(x / 0.35 + id * 0.37, left * 2.5)); // z: the share of it that holds less water, w: drops
        float lump = SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, float2(x * 1.9 + id * 0.61, left * 1.5)).z, edge = smoothstep(0, 0.75, 1 - abs(e) + lump - 0.5) * smoothstep(0, 0.6, input.color.a);
        float much = saturate(input.color.g * (0.5 + lump)) * edge, drops = smoothstep(0.4, 0.7, water.w) * edge;
        a = max(drops, smoothstep(0, 0.45, water.z - 1 + much) * 0.8 * smoothstep(0.14, 0, t));
        a = max(a, 0.2 * smoothstep(0.3, 0.7, lump) * edge * smoothstep(0.4, 0.05, t)) * close; // and a breath of mist
        full = 1;
        rough = (across * (0.5 - water.x) + float3(0, 0.5 - water.y, 0)) * 1.8;
    }
#if SHADERPASS == SHADERPASS_TRANSPARENT_DEPTH_PREPASS
    clip(a - 0.6); // through its holes the water behind it is seen
#else
    clip(a - 0.01);
#endif
    surfaceData.normalWS = normalize(n + float3(0, film > 0 ? 0.8 * full : 0.8, 0) + rough); // full of air, it takes the light of the whole sky
    // Strands with hollows between them: white all over, it was a sheet hung out in the sun.
    surfaceData.baseColor = lerp(float3(0.2, 0.22, 0.22), float3(0.68, 0.665, 0.64), torn * full);
    surfaceData.specularOcclusion = lerp(1, 0.25, torn);
    surfaceData.perceptualSmoothness = lerp(0.9, 0.4, torn);
    UNITY_BRANCH if (film > 0) surfaceData.specularOcclusion *= 0.45; // under trees and rock it mirrors little sky: whole, it was navy glass
    UNITY_BRANCH if (film > 0) surfaceData.baseColor = 0.58 * float3(1, 0.98, 0.94) * full * full; // where it is clear the wet stone behind it (below)
#if SHADERPASS == SHADERPASS_FORWARD
    GetBuiltinData(input, V, posInput, surfaceData, 1, surfaceData.normalWS, 0, builtinData);
    builtinData.bakeDiffuseLighting *= Taken(1.6); // by moonlight the palest thing about, but dim: with a third of the raised sky (Day.cs) it shone blue as if lit from within
    UNITY_BRANCH if (film * close > 0) builtinData.emissiveColor = close * SampleCameraColor(posInput.positionNDC + mul((float3x3)UNITY_MATRIX_V, rough).xy * 0.012 / max(posInput.linearDepth, 1), 0) * float3(0.62, 0.66, 0.64) * (1 - full) * GetInverseCurrentExposureMultiplier();
    a *= film > 0 ? smoothstep(0, lerp(0.012, 0.07, input.color.g), LinearEyeDepth(LoadCameraDepth(posInput.positionSS), _ZBufferParams) - posInput.linearDepth) :
        smoothstep(0, 0.07, LinearEyeDepth(LoadCameraDepth(posInput.positionSS), _ZBufferParams) - posInput.linearDepth); // where a sheet runs into a boulder it ended in white triangles
#endif
    builtinData.opacity = a;
}
#endif

// Uv0: metres across the stream, and how far along the pattern is (Brook.Node.laid; in the hot spring metres). Vertex colour red: speed / 5, green: broken water, blue: 1 in the pool, where the flow runs outwards; below a half how sharp a seam between quick and slow water is there (Lies.Seam), alpha: where the sheet begins and ends.
void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
    LitSurface(input, V, posInput, surfaceData, builtinData);
#ifndef WARM
    UNITY_BRANCH if (input.texCoord0.x > 50) { Thrown(input, V, posInput, surfaceData, builtinData); return; }
#endif
    float3 p = GetAbsolutePositionWS(posInput.positionWS), n = normalize(input.tangentToWorld[2]);
    float3 along = normalize(input.tangentToWorld[0].xyz), aside = normalize(cross(n, along));
    float speed = input.color.r * 5, broken = input.color.g * min(0.87, lerp(0.75, 1.15, saturate(_Brook.x - 0.6))), away = length(posInput.positionWS); // more in a spate closed every rent: crumpled paper
#ifdef WARM
    float time = _Brook.y;
#else
    float time = _Brook.z;
#endif
    float2 uv = input.texCoord0.xy, way = float2(0, speed);

    // In the pool the water runs outwards from the fall, so there the pattern lies on the map instead of along the stream.
    bool pool = input.color.b > 0.5;
    if (pool) { uv = p.xz; way = along.xz * speed; aside = float3(1, 0, 0); along = float3(0, 0, 1); }

    // Ripples lie across quick water and everywhere on slow.
#ifdef WARM
    float quick = saturate(speed / 2.2);
    float2 drawn = float2(1, pool ? 1 : lerp(1, 0.55, quick)), laid = uv * drawn;
#else
    // Never uv times a share that changes with the speed: far down the stream that presses the pattern into lines. The mesh holds the sum of it.
    float quick = saturate(speed / 1.7);
    float2 drawn = float2(1, pool ? 1 : lerp(1, 0.55, quick)), laid = uv;
#endif
#ifdef WARM
    const float facets = 0.62;
#else
    float facets = pool ? 0.62 : 1.25; // quick water is chopped into facets of a hand's breadth, that glitter and break up the bed
#endif
    float4 big = Carried(laid, way * drawn, 0.21, time, 1.4), small = 0.5;
    UNITY_BRANCH if (away < 60) small = lerp(0.5, Carried(laid.yx + 3.1, way.yx * drawn.yx, facets, time, 0.9), saturate((60 - away) / 15));
#ifdef WARM
    float rough = lerp(0.1, 0.55, quick) + 0.5 * broken;
#else
    float rough = lerp(0.06, 0.85, smoothstep(0.15, 0.8, quick)) + 0.5 * broken; // a glide is nearly smooth, a riffle ruffled
    float shallow = pool ? 0 : saturate(input.color.a * 2 - 1); // the lower half of alpha is how it ends (StreamBuilder.Water)
    rough = max(rough, 0.6 * shallow); // a hand deep over pebbles even slow water shivers: smooth, it was glass laid on a floor
    rough *= lerp(1, 0.4, saturate(_Rain.x * 2) * smoothstep(1.4, 0.6, speed)); // rain beats small waves down, and on slow water the rings of its drops are what one sees
#endif
#ifndef WARM
    if (pool) rough = max(rough, 0.6 * smoothstep(9.5, 3, input.texCoord0.y)); // what lands there keeps half the pool in a chop, and breaks up the fall's picture in it
#endif
    float calm = 1 / (1 + away * 0.018);
    float2 slope = (big.xy - 0.5) * 1.5 + (small.yx - 0.5) * (facets > 1 ? 1.7 : 1.1);
    slope *= rough * calm;
    float3 rings = 0;
    Rings_float(p, rings);
#ifndef WARM
    rings *= (1 - smoothstep(0.3, 0.7, broken)) * smoothstep(0.75, 0.95, n.y) * lerp(1, 2, saturate(_Rain.x * 2) * smoothstep(1.2, 0.5, speed)); // a drop leaves no ring on white water, nor on what falls
#endif
    // A fish's ring no steeper than a real one (slope 0.3 once the 0.6 below is applied): steeper, it mirrored the dark under the horizon, a black record,
    // and at 0.45 its bent view of the bed reached the brown gravel out of the water, brown bands inside the ring.
    float lens;
    float3 rise = RiseRings(p, lens) * 3.5;
    rise *= min(1, 0.5 / max(length(rise), 1e-4));
    rings += rise;
#ifdef WARM
    rings += WarmRings(p);
#else
    // Waves run out from where the fall lands and are gone before the banks, where the rings of rising fish are looked for. In the pool uv0.y is the way from there.
    UNITY_BRANCH if (pool)
    {
        float from = input.texCoord0.y;
        rings += normalize(input.tangentToWorld[0].xyz) * (sin(from * 6.5 - _Brook.y * 6 + big.z * 5) * 0.3 * smoothstep(7.5, 2, from) * calm);
    }
#endif
#ifdef WARM
    float3 even = n;
#else
    float3 run = normalize(input.tangentToWorld[0].xyz), even = pool ? n : normalize(cross(run, cross(float3(0, 1, 0), run))); // the water without its standing waves: they bend the look to the bed too
#endif
    float3 normal = normalize(n - aside * slope.x - along * slope.y - rings * 0.6);
#ifndef WARM
    // No ripple turns away from the eye further than the water it lies on: the backs of small waves mirrored the white horizon whole, as scraps of paper.
    float turned = dot(n, V);
    normal = normalize(normal + V * max(0, (turned < 0 ? 0.6 : min(0.15, turned)) - dot(normal, V))); // below 0: seen from beneath, where it comes up again at the foot of a boulder
#endif

#if SHADERPASS == SHADERPASS_FORWARD || SHADERPASS == SHADERPASS_TRANSPARENT_DEPTH_PREPASS
    surfaceData.normalWS = normal;
    surfaceData.metallic = 0;
    surfaceData.ambientOcclusion = 1;
    surfaceData.specularOcclusion = 1;
    surfaceData.perceptualSmoothness = lerp(0.95, 0.86, saturate(away / 60));
#ifndef WARM
    // Broken and falling water is no mirror. Smooth, it was grey film, cut sharply into what mirrored the white sky and what met a tree.
    float choppy = pool ? 0 : max(smoothstep(0.35, 0.65, broken), smoothstep(0.85, 0.6, n.y));
    surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, 0.65, choppy);
    // Beaten by rain neither: in a sharp mirror each ripple either met the wood in the picture or missed it, rags of brown with sawn edges. Low over the ground stand woods, not the sky (as Film in Rain.hlsl).
    float beaten = pool ? 0 : saturate(_Rain.x * 2), sky = 2 * dot(normal, V) * normal.y - V.y;
    surfaceData.perceptualSmoothness = min(surfaceData.perceptualSmoothness, lerp(1, 0.8, beaten));
#endif
#endif
#if SHADERPASS == SHADERPASS_FORWARD
    // What lies under it, bent by the ripples.
    float own = posInput.linearDepth, under = LinearEyeDepth(LoadCameraDepth(posInput.positionSS), _ZBufferParams);
    float through = max(0, under - own);
#ifdef WARM
    const float bend = 0.35;
#else
    // Water bends the look aside by a quarter of the ripple's slope for each metre of depth. Five times that, the bed of the first glide was combed into rows of teeth.
    // By the true depth and never quite still, as in the lake.
    float down = through * length(posInput.positionWS) / max(own, 0.01) * max(V.y, 0.05);
    float bend = 0.18 * min(max(down, 0.015 * smoothstep(0, 0.015, down)), 1);
#endif
#ifdef WARM
    float2 bent = posInput.positionNDC + mul((float3x3)UNITY_MATRIX_V, normal - even).xy * bend * saturate(through * 2) / max(own, 1.2);
#else
    float2 bent = posInput.positionNDC + mul((float3x3)UNITY_MATRIX_V, normal - even).xy * bend / max(own, 1.2);
#endif
#ifdef WARM
    bent = min(bent, 1 - _ScreenSize.zw); // beyond the last pixel there is no depth, and the water would look bottomless
#endif
#ifndef WARM
    UNITY_BRANCH if (own < 8 && through > 0.05) bent = FirstMet(posInput.positionNDC, bent, own, through);
#endif
    float there = Behind(bent, own);
    if (there < 0.02) { bent = posInput.positionNDC; there = through; }
    float ray = length(posInput.positionWS) / max(own, 0.01), path = there * ray, deep = path * max(V.y, 0.05);
    float3 bed = SampleCameraColor(bent, 0);
#ifndef WARM
    float dim = lerp(lerp(1, 0.55, _LightNet), 0.45, max(quick, shallow)); // light coming out of water spreads by the square of 1.33: by day the bed is darker than the dry gravel beside it, and the facets of quick water throw a good part of the light back before it reaches the stones: as bright as in a glide, the bed drowned the sky in them
    float lit = dim * (1 + 1.8 * clamp(lens, -0.4, 0.6) * _LightNet);
    bed *= lit;
    UNITY_BRANCH if (_FishLie[0].w > 0 && away < 30) Fishes(bed, dim, lit, bent);
#endif

    // Light drawn together by the ripples dances on a shallow bed, as in the lake (LightNet.hlsl), but in running water only its brightest lines, thin and faint, and a hand deep: whole, it lay on the stones as cream bands.
    float nets = 0.4 * saturate(1 - 1.25 * broken) * exp(-3 * deep);
#ifndef WARM
    float3 ground = p - V * through * ray, lie = cross(ddx(ground), ddy(ground));
    lie *= (dot(lie, V) < 0 ? -1 : 1) / max(length(lie), 1e-9);
    nets *= smoothstep(0.35, 0.8, lie.y); // it lies on the map: down the side of a boulder it hung as a striped curtain
#endif
    bed *= 1 + nets * max(0, Netted(p.xz - V.xz * path, deep, away) - 1.8);

    // After rain fine silt hides the bed within a hand or two and the water itself turns the colour of tea with milk.
    // Squared: what a real rain brings (about 0.5) is strong tea that still shows the bed at the edges; only the most is near opaque.
    float silt = _Brook.w * _Brook.w;
#ifdef WARM
    path = pool ? min(path + 0.25, 3) : min(path, 0.1); // over the lip there is nothing close behind the film
    float3 clear = exp(-path * float3(0.95, 0.17, 0.17)), depths = float3(0.022, 0.16, 0.19); // fine silica in it scatters blue
#else
    // The first hand's depth at the edge stays clear enough to show its stones: opaque to the brim, the pool was a brown board.
    // Down with the light and up again to the eye, which water bends steeply: along the straight look a hand's depth was dyed like two metres.
    // From photographs of granite brooks: red goes first, and what leaves give to the water takes the blue, so it is clear to the knee and bottle green in the plunge pool, never turquoise.
    float dyed = deep * (1 + 1 / sqrt(1 - (1 - V.y * V.y) / 1.77));
    // Below the knee it closes, red first: with the bed plain to see at a man's waist nobody took a pool for deep. It sets in softly, or it was paint with a rim: at 0.9 m the bed is just made out, at 1.1 m its stones are dim shapes and a fish a shadow.
    float knee = deep - 0.45, murk = pool ? 0 : 1.1 * (knee + sqrt(knee * knee + 0.03));
    float3 clear = exp(-murk * float3(1.15, 0.92, 1.05) - dyed * (float3(0.33, 0.15, 0.21) + silt * smoothstep(0, 0.14, deep) * float3(2.3, 2.9, 4))), depths = lerp(lerp(float3(0.013, 0.02, 0.013), float3(0.0035, 0.0068, 0.0042), saturate(murk * 0.6)), float3(0.062, 0.052, 0.027), saturate(_Brook.w * 1.4));
#endif

    // Foam: strings and patches torn from what breaks, and a thin seam where quick water meets a stone.
#ifdef WARM
    float2 pulled = float2(1, pool ? 1 : lerp(0.8, 0.55, quick)), torn = uv * pulled; // quick water draws its foam out into strings
#else
    float2 pulled = float2(1, pool ? 1 : 0.8), torn = laid * pulled;
    pulled *= drawn;
#endif
#ifdef WARM
    float white = broken + smoothstep(0.16, 0.02, deep) * saturate(speed * 0.7 - 0.25) * 0.55;
#else
    // It piles up white against the side of a stone that faces it; behind the stone and along the banks it slips by.
    float meets = pool ? 0.3 : lerp(0.1, 1, smoothstep(0.15, 0.6, -dot(lie, along)));
    // By the depth straight through, not along the bent look: every drop of rain bent it elsewhere, and the foam went on and off from pixel to pixel like a weave.
    float skin = through * ray * max(V.y, 0.05);
    // Only where it leans back: down an upright side a hand's depth of it was one white shard, like torn paper. There `line_` below draws the froth.
    float white = broken + smoothstep(0.12, 0.03, skin) * saturate(speed * 1.6 - 0.4) * meets * smoothstep(0.65, 0.9, lie.y);
#endif
#ifndef WARM
    white += _Brook.w * 0.4 * saturate(speed * 0.8 - 0.1) * saturate(1 - 2 * broken); // what breaks already is white enough: more made one cloth of it. A spate carries streaks of foam down its quick middle
    white += pool ? 0 : input.color.b * 0.85; // flecks gather where quick water runs beside slow, and there the trout lie
#endif
#ifndef WARM
    // In the rain drops break up the last bubbles on quiet water: what drifted there looked like shadows of trees that wandered.
    if (!pool) white = saturate((white - lerp(0.16, 0.42, _Brook.w * smoothstep(1.3, 0.5, speed))) * 1.19); // what hardly breaks makes no foam: on a glide its peaks were white scraps without a cause
#endif
    float foam = 0, thick = 0, drops = 0, boil = 0, heads = 0.5;
    float3 lumps = normal;
    UNITY_BRANCH if (white > 0.02)
    {
        // Rafts of it, and the bubbles they are made of. Even in the whitest water there are rents where the dark shows.
#ifdef WARM
        float2 combed = 1;
#else
        float2 combed = pool ? 1 : float2(1.1, 2.1); // the pattern lies drawn out along the stream (Brook.Drawn): foam takes that back, for below a step it churns on the spot, and in long streaks it lay there like torn cloth
#endif
#ifdef WARM
        const float2 grains = 1;
        const float stays = 1, soft = 0.4;
#else
        const float soft = 0.75;
        float2 grains = pool ? 1 : float2(1, 1.8);
        float stays = pool ? 1 : 0.45; // below a step it churns on the spot while the water runs through it
#endif
        float4 rafts = Carried(torn * combed, way * pulled * combed * stays, 0.33, time, 1.1), bubbles = Carried((torn * grains).yx + 5.3, (way * pulled * grains).yx, pool ? 1.35 : 2.3, time, pool ? 0.7 : 0.45); // only the net of bubbles is read this fine: of its lumps the same one rose over the threshold every 31 cm, a carpet of white dots in rows
        float foamy = rafts.w * 0.62 + lerp(0.5, bubbles.w, calm) * 0.38, from = lerp(0.98, 0.26, saturate(white));
#ifndef WARM
        // In a riffle white is the smaller part: the mesh lays it on crests below stones (StreamBuilder.Wake), and there it is a scatter of beads, thin at its edges, not a cloth.
        // Where hardly anything breaks it is strings of single bubbles, thin: by the rafts alone a white rag as large as a hand lay here and there on smooth water.
        float near = saturate((26 - away) / 16), lone = 1 - smoothstep(0.12, 0.45, white);
        float stands = smoothstep(0.15, 0.5, broken); // what a stone breaks is white in its place and only its grain runs: with the rafts whole chutes went white and clear twice a second
        if (!pool) { from = lerp(0.95, 0.36, saturate(white)); foamy = 0.5 + (rafts.z - 0.5) * 0.9 * (1 - 0.5 * lone) * lerp(1, 0.35, stands) + ((small.z - 0.5) * 0.9 + (bubbles.w - 0.5) * 0.9 * (1 + 0.6 * lone)) * near; }
#endif
        foam = smoothstep(from, from + (pool ? soft : 0.42), foamy) * saturate(white * 4); // round the foot of the fall it fades out into the pool
        thick = smoothstep(from + 0.04, from + (pool ? 0.42 : 0.6), foamy); // lumps and hollows in it, not a white cloth
#ifndef WARM
        if (!pool)
        {
            foam *= lerp(0.55, 1, thick) * (1 - 0.5 * lone) * smoothstep(0.004, 0.03, skin); // none on a stone that the water only wets
            // What falls between two boulders is white all through, in strands: as thin as in a riffle it was clear film.
            float falls = smoothstep(0.7, 0.98, broken);
            foam = lerp(foam, 1, falls * lerp(0.3, 0.95, smoothstep(0.35, 0.6, lerp(rafts.z, bubbles.w, 0.8 * near)))); thick = max(thick, 0.8 * falls * bubbles.w); // bubbles too: of the rafts alone every wave at the foot was milky glass
            // Down a drop it is torn into strands some hand's breadths long, opaque, with the dark rock between them (photographs): by the pattern of the run above it was a sheet of plastic hung over the stones.
            drops = smoothstep(lerp(0.35, 0.2, falls), lerp(0.6, 0.42, falls), 1 - n.y) * saturate(white * 3); // from 50 degrees on, between two boulders from 37: over a riffle they lay like silk, and without them the jet of a step wore the clots of a pool
            UNITY_BRANCH if (drops > 0)
            {
                float2 hangs = float2(uv.x, p.y);
                float strand = SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, hangs * float2(3.7, 0.5) + float2(0, time * 1.2)).z
                    + (SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, hangs * float2(11, 1.3) + float2(0.4, time * 2.6)).z - 0.5) * near + (bubbles.w - 0.5) * 0.5 * near;
                strand = smoothstep(0.34, 0.58, strand);
                foam = lerp(foam, lerp(0.35, 1, strand) * smoothstep(0, 0.015, skin), drops);
                thick = lerp(thick, strand, drops);
            }
            heads = lerp(rafts.z, bubbles.w, 0.45 * near);
            // Where it lands and runs out it boils: clots and strings with clear dark water between them, not marble and not cloth. Read again a little further on where it is high, each is sharp at its upstream edge and torn at the lower one.
            boil = smoothstep(0.3, 0.65, broken) * (1 - drops) * saturate((15 - away) / 6) * (1 - 0.6 * saturate(_Brook.w * 1.4)); // in the brown water of a spate they were white spots on a dark cloth
            UNITY_BRANCH if (boil > 0)
            {
                float2 at = float2(uv.x, uv.y * 1.7), runs = float2(0, time);
                float clot = SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, at * 3.1 - runs * 1.1).z;
                clot = SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, at * 3.1 - runs * 1.1 + float2(0, 0.3 * (clot - 0.5))).z;
                float beads = SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, at * 8.3 - runs * 2.1 + 0.3 * clot).z, froth = SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, at * float2(23, 7) - runs * 2.6).z; // drawn out along the run: round, they were a carpet of white dots
                clot = smoothstep(0.3, 1.05, clot + (beads - 0.5) * 0.6 + (froth - 0.5) * 0.3 + (rafts.z - 0.5) * 0.7 + (broken - 0.6) * 1.3); // the more it breaks the fewer holes, but never none: dark rents run through the whitest water (photographs)
                foam = lerp(foam, max(0.35 * foam, clot * lerp(clot, 1, 0.4) * smoothstep(0.25, 0.8, broken) * smoothstep(0.004, 0.03, skin) * lerp(0.8, 1, froth)), boil); thick = lerp(thick, clot * lerp(clot, 1, 0.4) * saturate(0.25 + 0.6 * beads + 0.5 * (froth - 0.3)), boil); // milky first and white only in its heart, with grainy edges: with sharp ones, all of one white, the clots were scraps of paper
            }
        }
        else
        {
            heads = lerp(rafts.z, bubbles.w, 0.3 * calm);
            // Where it lands the pool boils white all through: lace alone let the green show at the very foot of the fall.
            float core = smoothstep(3.6, 1.6, input.texCoord0.y + 3 * (0.5 - rafts.z));
            foam = max(foam * lerp(0.6, 1, heads), 0.85 * core * lerp(0.45, 1, smoothstep(0.3, 0.65, heads))); thick = max(thick, core * lerp(0.3, 1, smoothstep(0.3, 0.65, lerp(rafts.z, bubbles.w, 0.6)))); // heads and hollows: of one white it was a mound of ice
        }
#endif
        float2 heap = (rafts.xy - 0.5) * 1.5 + (bubbles.yx - 0.5) * (pool ? 1.3 : 2) * calm;
        lumps = normalize(n - aside * heap.x - along * heap.y);
    }
#ifdef WARM
    float air = 0.16 * broken; // bubbles under the surface
#else
    float air = 0.16 * saturate(pool ? broken : broken * 1.5 - 0.4) * (1 - 0.7 * saturate(_Brook.w)); // silt hides them; where it hardly breaks they lay on the bed as a grey veil
    // Where it lands it drives air under: a milky cloud in the water, densest at the drop, that wells up in heads and clears downstream. The froth on top is only its crown: by that alone the white was flakes lying on glass.
    air = max(air, 0.52 * smoothstep(0.25, 0.95, broken + 0.5 * (big.z - 0.5) + 0.4 * (small.z - 0.5)) * lerp(0.35, 1, smoothstep(0.32, 0.62, heads)) * smoothstep(0.01, 0.12, skin) * (1 - 0.7 * saturate(_Brook.w)));
#endif
#ifdef WARM
    const float3 bubbly = float3(0.35, 0.55, 0.55);
#else
    float3 bubbly = lerp(pool ? float3(0.39, 0.43, 0.39) : float3(0.38, 0.405, 0.365), float3(0.36, 0.3, 0.2), saturate(_Brook.w * 1.4)); // the silt of a spate dyes them
#endif

#ifdef WARM
    float edge = smoothstep(0, 0.035, deep) * input.color.a, rim = 0;
#else
    // It runs in between the pebbles and leaves their tops dry: the height picture of the gravel, laid on the map as StreamBuilder lays it. Cut by the triangles alone it ended like a sheet of film.
    // Not on the side of a block: there it cut a row of teeth. Nor where the water falls: over the top of a stone behind it, holes in the shape of pebbles hung in the white as black splinters.
    UNITY_BRANCH if (skin < 0.07) skin -= 0.1 * saturate(SAMPLE_TEXTURE2D(_HeightMap, sampler_StreamNoise, ground.xz / 2.6).b - 0.25) * smoothstep(0.5, 0.8, abs(lie.y)) * smoothstep(0.87, 0.96, n.y) * (1 - smoothstep(0.25, 0.5, broken)); // by the slope of the water itself: the edge of a step runs ragged, and `along`, the run's own, lay flat where it fell
    float edge = smoothstep(0, 0.006, skin) * saturate(input.color.a * 2), rim = 0.12 * smoothstep(0.012, 0.005, skin) * smoothstep(0.42, 0.66, small.z) * calm; // its skin climbs the stones and shines there
#endif
#ifndef WARM
    if (!pool)
    {
        // Along the flank of a stone runs a thin broken line of froth, most on the side that faces the current: without it the water was cut off there as with a knife.
        float line_ = smoothstep(0.75, 0.5, abs(lie.y)) * smoothstep(0.022, 0.006, skin) * smoothstep(0, 0.004, skin) * saturate(speed * 1.6 - 0.2) * smoothstep(0.46, 0.64, small.z * 0.75 + big.z * 0.25 + 0.06 * meets) * saturate((13 - away) / 7); // far off it was chips of paper, and 5 cm deep a white shard on every upright side
        UNITY_BRANCH if (line_ > 0) line_ *= smoothstep(0.42, 0.62, SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, float2(uv.x, uv.y) * 4.7 - float2(0, time * 0.6)).z) * smoothstep(0.25, 0.6, speed); // in beads that come and go: unbroken it was a white string round the stone
        foam = max(foam, 0.5 * line_); thick = max(thick, 0.45 * line_);
        // What little runs down between the stones beside a gap does so in threads: whole, it was a pane of grey glass leaning there.
        float leans = smoothstep(0.1, 0.3, 1 - n.y) * smoothstep(0.7, 0.4, broken);
        UNITY_BRANCH if (leans > 0)
        {
            float2 hangs = float2(uv.x, p.y);
            float thread = SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, hangs * float2(7, 0.8) + float2(0, _Brook.y * 0.9)).z * 0.55 + SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, hangs * float2(17, 2.5) + float2(0.4, _Brook.y * 2.2)).z * 0.45;
            edge *= lerp(1, smoothstep(0.5, 0.58, thread), leans);
        }
    }
#endif
    float fresnel = 0.02 + 0.98 * pow(1 - saturate(dot(normal, V)), 5);
    // Thin foam lets the water's colour through, only heaped foam is white.
    surfaceData.baseColor = lerp(depths * (1 - clear) + air * bubbly, lerp(bubbly * 0.6, float3(0.67, 0.65, 0.61) * (pool ? 1 : 0.82) * lerp(1, float3(0.9, 0.82, 0.7), saturate(_Brook.w)), thick), max(foam, rim)); // the silt of a spate dyes its foam too; // a little warm: pure white, under the blue sky of the shade it was blue beside the brown stones
#ifdef WARM
    float upper = 0;
#else
    float upper = step(_FallFoot.y + _FallFoot.w - 0.5, p.y); // the run above the fall
#endif
    surfaceData.baseColor *= lerp(1, (upper > 0 ? 0.38 : 0.8) * pow(SkyShare(), 0.8), smoothstep(80, 300, away)); // the thread above the fall shone by night as if lit, and by day it was brighter than the fall
    // In the shade what fell held the blue sky like a pane of glass.
    float matt = max(foam, 0.9 * drops);
#ifndef WARM
    matt = max(matt, 0.6 * choppy);
    if (pool) matt = max(matt, saturate(1.5 * air)); // full of air it is no mirror: between the froth lay flecks of blue sky
#endif
    surfaceData.specularOcclusion = 1 - matt * 0.8;
#ifndef WARM
    // On a dry day too what is mirrored low down is wood and mountain: with the blue sky of a plain in it, shaded water was a navy wedge that hid its bed (without the mirror the bed was there, brown and dark).
    float hills = pool ? 0 : smoothstep(1.1, 0.5, sky) * (1 - beaten) * lerp(1, 0.55, smoothstep(9, 16, away)); // far off the ripples keep some sky, or a pool lay there like clay
    surfaceData.specularOcclusion *= 1 - 0.85 * hills;
    surfaceData.specularOcclusion *= lerp(1, lerp(0.06, 0.7, smoothstep(0.3, 0.9, sky)), beaten); // a flood under cloud is a dull brown, darker than the shingle: with more of the sky on it it was milk tea (that share alone, taken away, showed it). What tilts to the sky keeps it: the rings of the drops
#endif
#ifndef WARM
    // Past the edges of the screen the pool mirrored the open sky, pale blue with an upright edge, where the fall's rock stands. The rock lies round it as a bowl 22 m wide and open in front:
    // where the look goes there and the screen does not know what it finds, it finds dark rock.
    float stone = 0;
    UNITY_BRANCH if (pool && _FallFoot.w > 1)
    {
        const float round_ = 22;
        float3 back = reflect(-V, normalize(lerp(n, normal, 0.5))), o = p - _FallFoot.xyz;
        float2 at = float2(dot(o, _FallRight.xyz), dot(o, _FallFace.xyz) - round_), go = float2(dot(back, _FallRight.xyz), dot(back, _FallFace.xyz));
        float a = max(dot(go, go), 1e-4), b = dot(at, go), t = (-b + sqrt(max(b * b - a * (dot(at, at) - round_ * round_), 0))) / a, out_ = at.y + go.y * t + round_;
        float high = _FallFoot.w * lerp(1.05, 0.35, saturate(out_ / 24));
        stone = smoothstep(high, high * 0.85, o.y + back.y * t) * smoothstep(27, 21, out_);
        float4 clip_ = mul(UNITY_MATRIX_VP, float4(posInput.positionWS + back * t, 1));
        float2 inside = saturate((1 - abs(clip_.xy / max(clip_.w, 1e-3))) / 0.25); // as MirrorBuilder's screenFadeDistance
        inside = inside * inside * (3 - 2 * inside);
        stone *= 1 - smoothstep(0.85, 1, inside.x * inside.y) * step(0.1, clip_.w); // early, or a pale streak stood where the one fades and the other has not begun
        surfaceData.specularOcclusion *= 1 - 0.92 * stone;
    }
#endif
    float2 polar = 1;
    UNITY_BRANCH if (_Polar > 0) polar = Polarised(normal, V);
    surfaceData.specularOcclusion *= polar.x;
    surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, 0.35, matt);
    surfaceData.normalWS = normalize(lerp(normal, lumps, foam) + float3(0, 0.8 * drops * foam, 0)); // what falls is lit through: by its slope alone half of it lay in flat grey shade, with edges
    GetBuiltinData(input, V, posInput, surfaceData, 1, surfaceData.normalWS, 0, builtinData);
    builtinData.bakeDiffuseLighting *= lerp(1, Taken(1.6), matt); // as what falls: at new moon it shone there as if lit
    // The picture behind is already exposed.
    builtinData.emissiveColor = bed * clear * (1 - foam) * (1 - air) * (1 - fresnel) * polar.y * GetInverseCurrentExposureMultiplier();
    fresnel *= polar.x;
#ifndef WARM
    builtinData.emissiveColor += (_SunLight.rgb * 0.02 + EvaluateAmbientProbe(float3(0, 1, 0)) * 0.05) * float3(0.95, 1, 0.8) * hills * fresnel * (1 - matt); // their own light
    builtinData.emissiveColor += (_SunLight.rgb * 0.02 + EvaluateAmbientProbe(float3(0, 1, 0)) * 0.05) * float3(1, 0.93, 0.84) * stone * fresnel * (1 - matt);
#endif
#ifndef WARM
    // The falling water is drawn without depth, so no mirror finds it: here the look is followed to where it stands. On photographs it lies as a bright streak in the pool.
    UNITY_BRANCH if (pool && _FallFoot.w > 1)
    {
        float3 back = reflect(-V, normalize(normal + 2.5 * (normal - n))), to = _FallFoot.xyz + _FallFace.xyz * _FallFace.w - p;
        float ahead = dot(back, _FallFace.xyz), t = dot(to, _FallFace.xyz) / min(ahead, -0.01);
        float3 hit = back * t - to;
        // Drawn out towards the eye and torn across by the chop, it is lost before the pool ends: whole to there, it was a white board, cut off in a straight line where the brook begins.
        float rags = lerp(1, smoothstep(0.3, 0.75, big.z * 0.6 + small.z * 0.4), saturate(input.texCoord0.y / 4)) * smoothstep(11.5, 3, input.texCoord0.y) * smoothstep(0.55, 0.95, input.color.b);
        float seen = rags * step(0, t) * step(ahead, -0.01) * smoothstep(2.6, 0.4, abs(dot(hit, _FallRight.xyz)) + 1.2 * (big.z - 0.5)) * smoothstep(_FallFoot.w, _FallFoot.w * 0.9, hit.y);
        builtinData.emissiveColor += (_FallSun.rgb * _FallShade.y * 0.6 + EvaluateAmbientProbe(float3(0, 1, 0)) * 0.6 / SkyShare()) * seen * fresnel * (1 - foam);
    }
#endif
    builtinData.opacity = edge * lerp(1, smoothstep(0.12, 0.45, broken), upper * smoothstep(80, 300, away)); // from afar only what is white of it is seen, not the wet rock beside it
#endif
}
