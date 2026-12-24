#ifndef WILDCAMPING_RINGS
#define WILDCAMPING_RINGS
#ifndef SHADERGRAPH_PREVIEW
#include "Assets/Shaders/Rain.hlsl"
#include "Assets/Shaders/LightNet.hlsl"
#include "Assets/Shaders/LakeRings.hlsl"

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

// A fish's ring among the drops. The ripples of the decal are finer than what a pixel covers from 15 m on, and a grey sky gives them nothing to mirror: 25 m off a rise in the rain
// was not to be found (Logs/holding/1225-0507-rings-calm-far). So it is drawn once more as the eye takes it in: one broad wave, dark where it leans to the eye and bright where it leans
// away, the broader the farther, round water that heaves. Steep only from afar: near by its own ripples are plain enough, and steeper they mirrored what lies below the horizon.
float2 Risen(float2 p, float wide, float eye)
{
    float2 lean = 0;
    wide = min(wide, 0.5); // no ring lies further than 30 m (Rings.Drop); pixels at the horizon cover tens of metres, and their waves, as broad, reached from there to the ring as black specks
    for (int i = 0; i < (int)_LakeMany; i++)
    {
        float3 ring = LakeRing(i, p);
        float away = ring.x, wave = max(0.36, 3.8 * wide), behind = (ring.y - away) / wave, heave = away / max(0.28, 1.2 * wide);
        UNITY_BRANCH if (behind < -1) continue;
        lean += (p - _LakeRings[i].xy) / max(away, 0.02) * (sin(behind * 6.2832) * exp(-pow((behind - 0.3) / 0.4, 2)) + 1.4 * heave * exp(-heave * heave - _LakeRings[i].z * 1.6)) * ring.z * sqrt(_LakeForce[i]);
    }
    // Two pixels to a wave, and as steep as it liked, its trough was a row of black dashes, like a zip. Now four, and the steepest gives way: a soft dark line on the near side, a light one on the far.
    lean *= 0.9 * smoothstep(2, 24, eye);
    return lean / (1 + 1.3 * length(lean));
}

// A soft random tilt over patches one unit wide, another at every beat.
float2 Pocks(float2 q, uint beat)
{
    float2 c = floor(q), f = q - c;
    f = f * f * (3 - 2 * f);
    float2 tilt[4];
    [unroll] for (int k = 0; k < 4; k++) { float2 o = float2(k & 1, k >> 1); tilt[k] = RainHash(asuint((int)(c.x + o.x)) * 73856093u ^ asuint((int)(c.y + o.y)) * 19349663u ^ beat) - 0.5; }
    return lerp(lerp(tilt[0], tilt[1], f.x), lerp(tilt[2], tilt[3], f.x), f.y);
}
#endif

void Rings_float(float3 P, out float3 N)
{
    N = 0;
#ifndef SHADERGRAPH_PREVIEW
    float away = distance(P, _WorldSpaceCameraPos);
    float near = 1 - smoothstep(14, 46, away);
    // Metres a pixel covers. The drops' rings are a few centimetres across: once a pixel is as wide they only glitter, and from some ten metres on
    // the rain is drawn as what the eye sees there, the whole surface pocked and its mirror broken up, which a fish's single spreading ring stands out against.
    float footprint = length(fwidth(P.xz)), blur = smoothstep(0.012, 0.04, footprint);
    N.xz = Rippled(P.xz, footprint, away);
    N.xz += Risen(P.xz, footprint, away);
    float calm = Unbeaten(P.xz);
    UNITY_BRANCH if (_Rain.x > 0.01 && near * (1 - blur) > 0)
    {
        float2 slope = RingLayer(P.xz, 0.37, 1, footprint) + RingLayer(P.xz + 0.137, 0.61, 2, footprint) + RingLayer(P.zx + 0.391, 0.23, 3, footprint) + RingLayer(P.zx + 0.713, 0.16, 4, footprint);
        // What is left of all the older ones crosses everywhere: no spot between the rings is smooth.
        float beat = _RainMove.w * 6; uint now = (uint)beat;
        slope = slope * 0.75 + lerp(Pocks(P.xz / 0.03, now * 83492791u), Pocks(P.xz / 0.03, (now + 1u) * 83492791u), frac(beat)) * 0.17 * _Rain.x;
        N += float3(slope.x, 0, slope.y) * near * (1 - blur) * (1 - 0.7 * calm);
    }
    UNITY_BRANCH if (_Rain.x > 0.01 && blur > 0)
    {
        // Pocks: a soft random tilt over patches of a few centimetres, new several times a second, stronger as the rain is heavier.
        // Once a pixel holds several patches, one tilt drawn for it sparkles white and black. What is left of them there is their mean as seen aslant:
        // the sides turned to the eye hide the others, so the water mirrors higher, even sky. Not by smoothness: under 0.9 the lake loses its
        // screen reflections, along a line.
        // Patches grow with the pixel and tilt less by as much. Faded out at one size between 13 and 17 m, some thirty lines of the picture, they ended in a line across the lake just before the float.
        float fine = min(1, 0.06 / footprint), many = 1 - fine, steep = 0.1 + 0.3 * _Rain.x, spread = steep * 0.4;
        float3 back = _WorldSpaceCameraPos - P;
        float flat = max(length(back.xz), 0.01);
        N += float3(back.x, 0, back.z) / flat * many * spread * spread / max(abs(back.y) / flat, spread);
        UNITY_BRANCH if (fine < 0.08) return;
        // Less steep than the drops make them: at 0.4 a rise 8 m off was lost among them to the bare eye.
        float size = -log2(fine), step_ = floor(size);
        uint beat = (uint)(_RainMove.w * 7) * 83492791u;
        float2 q = P.xz / 0.06 * exp2(-step_), pock = Pocks(q, beat);
        UNITY_BRANCH if (size > step_) pock = lerp(pock, Pocks(q * 0.5, beat), size - step_);
        N += float3(pock.x, 0, pock.y) * blur * (0.1 + 0.08 * _Rain.x) * (fine - 0.08) / 0.92 * (1 - 0.92 * calm); // hardly any on the ring itself: they broke its dark line into dashes
    }
#endif
}
#endif
