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

float Hush(float2 at) { return _NetHush.z > 0 ? lerp(_NetHush.w, 1, smoothstep(0.4 * _NetHush.z, _NetHush.z, distance(at, _NetHush.xy))) : 1; }

// Sparks of a high sun near by, 0 to 1. `slope`: of the ripples drawn, `want`: what it must be to throw the sun into the eye, `wide`: metres a pixel covers. Ripples of 7 to 3 cm that nobody sees otherwise carry them: crests of nearly one direction, so a spark is a thin bent sliver along one, soft at its ends, and gone in a tenth of a second.
float Sparks(float2 at, float2 slope, float2 want, float wide)
{
    static const float4 fine[3] = { float4(0.79, 0.61, 88, 0.08), float4(0.95, 0.31, 137, 0.07), float4(0.5, 0.866, 211, 0.045) }; // which way, how close, how steep
    float2 q = at + 0.012 * sin(at.yx * float2(31, 27) + _TimeParameters.x * float2(1.1, -0.9));
    [unroll] for (int i = 0; i < 3; i++) slope += fine[i].xy * (fine[i].w * cos(fine[i].z * dot(fine[i].xy, q) - sqrt(fine[i].z) * 2.2 * _TimeParameters.x + i * 1.9));
    slope -= want;
    float most = 2.5e-4 + 120 * wide * wide;
    return 2.5e-4 / most * exp(-dot(slope, slope) / most) * saturate(2 * Hush(at) - 1);
}

// How much brighter the net makes a thing `deep` under water. Just under the surface real ripples are too long to gather much; it is drawn there as 30 cm down, or a hand held in clear water looked dry.
float NetShare(float2 at, float deep, float away) { return _LightNet * smoothstep(0, 0.04, deep) * smoothstep(4.5, 2, deep) * smoothstep(28, 14, away) * Hush(at); }
float Netted(float2 at, float deep, float away)
{
    float net = NetShare(at, deep, away);
    UNITY_BRANCH if (net <= 0.01) return 1;
    float more = min(Net(at, max(deep, 0.3), away), 3) - 0.8;
    return 1 + net * more * (more < 0 ? 1.8 : 3.1);
}
// Ripples gather light, they add none: drawn this strong the net made the bed 1.54 times as bright on the whole at 30 cm, 1.22 at 2 m (counted over 15,000 places), and at noon sunken stones lay chalky beside the wet ones at the edge. Divided by that mean.
// What still water does to the colour of a thing under it: a little darker and greener, and with the net on it. The water asks for it (WaterLighting.compute) for all it is looked through at: bed, pebbles, hand and fish.
// The shadow of a hooked fish on the bed in sun (Angler.Shade): where an angler finds it first in clear water. xy where it lies, z half its length, w how dark;
// the second: xy along the fish, z half its width. A soft ellipse, a little larger than life; w 0 when no fish is on.
float4 _FishShade, _FishShadeWay;
float FishShade(float2 at)
{
    UNITY_BRANCH if (_FishShade.w <= 0) return 1;
    float2 d = at - _FishShade.xy;
    float r = length(float2(dot(d, _FishShadeWay.xy) / _FishShade.z, dot(d, float2(-_FishShadeWay.y, _FishShadeWay.x)) / _FishShadeWay.z));
    return 1 - _FishShade.w * smoothstep(1, 0.3, r);
}
float3 NetLight(float2 at, float deep, float away) { return FishShade(at) * lerp(1, float3(0.8, 0.92, 0.86), smoothstep(0, 0.04, deep) * smoothstep(28, 14, away)) * Netted(at, deep, away) / (1 + NetShare(at, deep, away) * max(0, 0.6 - 0.19 * deep)); }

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

// How far behind the water, `own` metres deep in the picture, lies what is seen there.
float Behind(float2 ndc, float own) { return LinearEyeDepth(LoadCameraDepth(saturate(ndc) * (_ScreenSize.xy - 1)), _ZBufferParams) - own; }
// Where a look ends that is bent `from` the straight one `to` a place on the bed, `under` metres behind the water: at the first thing it meets, bent only as far as that lies. Tried from near to far: aimed at the bed it leapt over a finger, and the finger had a slit.
float2 FirstMet(float2 from, float2 to, float own, float under)
{
    float2 look = to;
    float near = min(0.7 * under, under - 0.04); // not for the tops of pebbles: their edges broke into dots
    [unroll] for (int i = 1; i < 6; i++)
    {
        look = lerp(from, to, 0.2 * i);
        float there = Behind(look, own);
        UNITY_BRANCH if (there > 0.005 && there < near)
        {
            look = lerp(from, to, there / under);
            if (Behind(look, own) < near) return look;
        }
    }
    return look;
}

float4 _StillPond, _StillTarn; // x, z, how far its shore reaches, height of its water. Set by WaterLevel.cs
// The height of the lake, or of the pond or the tarn where they lie.
float StillAt(float2 at) { return distance(at, _StillPond.xy) < _StillPond.z ? _StillPond.w : distance(at, _StillTarn.xy) < _StillTarn.z ? _StillTarn.w : 0; }
#endif
