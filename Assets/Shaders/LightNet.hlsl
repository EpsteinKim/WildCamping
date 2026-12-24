#ifndef WILDCAMPING_LIGHTNET
#define WILDCAMPING_LIGHTNET
float4 _Wind; // Wind.cs: direction, speed, lead
float4 _NetHush; // Hands.cs: round a fish that is let go (x, z, metres) only this share of the net (w) is left; all zero: no change
#include "Assets/Shaders/SkyShare.hlsl"

// Ripples of 105 to 4 cm, each two thirds as long as the last, from the `first` on: how far they tilt the water (xy) and how that changes along x, y and across. What is finer than `soft` metres is left out.
void Waves(float2 q, float steep, float soft, const int first, out float2 slope, out float3 curve)
{
    static const float2 ways[9] = { float2(0.693, 0.721), float2(0.999, 0.052), float2(0.636, -0.772), float2(0.317, 0.949), float2(0.574, -0.819), float2(0.986, 0.166), float2(0.756, 0.655), float2(0.344, -0.939), float2(0.891, 0.454) };
    slope = 0; curve = 0;
    [unroll] for (int i = first; i < 9; i++)
    {
        float2 way = ways[i];
        float s, c, k = 6 * pow(1.5, i);
        sincos(k * dot(way, q) + i * i * 1.7 - sqrt(k) * 2.2 * _TimeParameters.x, s, c);
        float high = steep * pow(0.76, i) * exp(-k * k * soft * soft);
        slope += way * (c * high);
        curve += way.xyx * way.xyy * (s * high * k);
    }
}
// Smoother here than there, and rougher with the wind. Never above 0.9: there the net crosses itself into small closed rings, like eyes on the stones (counted over eight moments: 264 at 1.05, 28 at 0.9 and a millimetre softer). Nor under 0.8: whoever kneels in it moves the stillest water.
float Ruffled(float2 at) { return clamp(lerp(0.6, 1.15, saturate(_Wind.z / 4)) * (0.85 + 0.2 * sin(at.x * 1.1 + 1.3 * sin(at.y * 0.9)) + 0.2 * sin(at.y * 1.4 + 1.1 * sin(at.x * 0.7) + _TimeParameters.x * 0.2)), 0.8, 0.9); }
// Bends in the crests, or they run by the ruler.
float2 Bent(float2 at) { return at + 0.1 * sin(at.yx * float2(2.1, 1.7) + _TimeParameters.x * float2(0.3, -0.27)) + 0.05 * sin(at.yx * float2(5.3, 4.6) - at.xy * float2(2.2, -2.9)); }

// The light that ripples gather on a bed, 1 where they gather none: they bend each ray by a quarter of their slope, and where rays draw together it is as much brighter as they are closer.
// One step of Newton's finds the place on the surface whose ray lands here; against rays sent down by the thousand it is hardly told apart until they cross, in deep water, where all is blurred anyway.
// (Edges of cells were a football net: all closed, all of one width.) HDRP's own caustics come out as one even brightness here.
float Net(float2 at, float deep, float away)
{
    float bent = 0.25 * deep, soft = 0.004 + deep * (0.001 + 0.018 * deep) + away * 0.0012, steep = 0.3 * Ruffled(at) * min(1, sqrt(0.3 / deep)), det = 1; // deeper down rays cross, and it drew eyes on the stones
    float2 q = Bent(at);
    [unroll] for (int n = 0; n < 2; n++)
    {
        float2 slope;
        float3 curve;
        Waves(q, steep, soft, 0, slope, curve);
        float3 m = float3(1, 0, 1) + bent * curve;
        det = m.x * m.z - m.y * m.y;
        if (n == 0) q += bent * float2(m.z * slope.x - m.y * slope.y, m.x * slope.y - m.y * slope.x) / max(det, 0.5);
    }
    // Where rays have crossed (det below 0) it stays as bright as at the crossing: growing dark again there, it drew rings like oil.
    return rcp(length(float2(max(det, 0), 0.16 + 0.2 * deep)));
}

// How much brighter the net makes a thing `deep` under water. Just under the surface real ripples are too long to gather much; it is drawn there as 30 cm down, or a hand held in clear water looked dry.
float Netted(float2 at, float deep, float away)
{
    float net = _LightNet * smoothstep(0, 0.04, deep) * smoothstep(4.5, 2, deep) * smoothstep(28, 14, away);
    if (_NetHush.z > 0) net *= lerp(_NetHush.w, 1, smoothstep(0.4 * _NetHush.z, _NetHush.z, distance(at, _NetHush.xy)));
    UNITY_BRANCH if (net <= 0.01) return 1;
    float more = min(Net(at, max(deep, 0.3), away), 3) - 0.8;
    return 1 + net * more * (more < 0 ? 1.8 : 3.1);
}
// What still water does to the colour of a thing under it: a little darker and greener, and with the net on it. The water asks for it (WaterLighting.compute) for all it is looked through at: bed, pebbles, hand and fish.
float3 NetLight(float2 at, float deep, float away) { return lerp(1, float3(0.8, 0.92, 0.86), smoothstep(0, 0.04, deep) * smoothstep(28, 14, away)) * Netted(at, deep, away); }

// How the same ripples, from 47 cm down, tilt the water at one's feet, where HDRP's own have none so fine. `wide`: metres a pixel covers. Gone 6 m off, where a float has to be found among them.
float2 Rippled(float2 at, float wide, float away)
{
    float near = smoothstep(6, 2.5, away);
    UNITY_BRANCH if (near <= 0) return 0;
    float2 slope;
    float3 curve;
    Waves(Bent(at), 0.25 * Ruffled(at) * near, 0.6 * wide, 2, slope, curve);
    return slope;
}

float4 _StillPond, _StillTarn; // x, z, how far its shore reaches, height of its water. Set by WaterLevel.cs
// The height of the lake, or of the pond or the tarn where they lie.
float StillAt(float2 at) { return distance(at, _StillPond.xy) < _StillPond.z ? _StillPond.w : distance(at, _StillTarn.xy) < _StillTarn.z ? _StillTarn.w : 0; }
#endif
