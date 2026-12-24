#ifndef WILDCAMPING_LIGHTNET
#define WILDCAMPING_LIGHTNET
float4 _Wind; // Wind.cs: direction, speed, lead
float _LightNet; // how strongly the sun draws its net on the beds, set by Day.cs

// The light that ripples gather on a bed, 1 where they gather none: eight waves of 105 to 6 cm bend each ray by a quarter of their slope, and where rays draw together it is as much brighter as they are closer.
// One step of Newton's finds the place on the surface whose ray lands here; against rays sent down by the thousand it is hardly told apart until they cross, in deep water, where all is blurred anyway.
// (Edges of cells were a football net: all closed, all of one width.) HDRP's own caustics come out as one even brightness here.
float Net(float2 at, float deep, float away)
{
    float t = _TimeParameters.x, bent = 0.25 * deep, soft = 0.003 + deep * (0.006 + 0.018 * deep) + away * 0.0012;
    // Smoother here than there, and rougher with the wind.
    float rough = lerp(0.6, 1.15, saturate(_Wind.z / 4)) * (0.85 + 0.2 * sin(at.x * 1.1 + 1.3 * sin(at.y * 0.9)) + 0.2 * sin(at.y * 1.4 + 1.1 * sin(at.x * 0.7) + t * 0.2));
    // Bends in the crests, or they run by the ruler.
    float2 q = at + 0.1 * sin(at.yx * float2(2.1, 1.7) + t * float2(0.3, -0.27)) + 0.05 * sin(at.yx * float2(5.3, 4.6) - at.xy * float2(2.2, -2.9));
    float det = 1;
    [unroll] for (int n = 0; n < 2; n++)
    {
        float2 slope = 0;
        float3 curve = 0;
        float k = 6, steep = 0.3 * rough;
        [unroll] for (int i = 0; i < 8; i++)
        {
            static const float2 ways[8] = { float2(0.693, 0.721), float2(0.999, 0.052), float2(0.636, -0.772), float2(0.317, 0.949), float2(0.574, -0.819), float2(0.986, 0.166), float2(0.756, 0.655), float2(0.344, -0.939) };
            float2 way = ways[i];
            float s, c;
            sincos(k * dot(way, q) + i * i * 1.7 - sqrt(k) * 2.2 * t, s, c);
            float high = steep * exp(-k * k * soft * soft);
            slope += way * (c * high);
            curve += way.xyx * way.xyy * (s * high * k);
            k *= 1.5; steep *= 0.76;
        }
        float3 m = float3(1, 0, 1) + bent * curve;
        det = m.x * m.z - m.y * m.y;
        if (n == 0) q += bent * float2(m.z * slope.x - m.y * slope.y, m.x * slope.y - m.y * slope.x) / max(det, 0.25);
    }
    return rcp(abs(det) + 0.06 + 0.2 * deep);
}

// What the net does to the colour of a thing that lies `deep` under still water. Pebbles, boulders and the bed itself ask for it, so that the lines run on from one to the other.
float NetLight(float2 at, float deep, float away)
{
    float net = _LightNet * smoothstep(0.02, 0.15, deep) * smoothstep(4.5, 2, deep) * smoothstep(28, 14, away);
    UNITY_BRANCH if (net <= 0.01) return 1;
    return 1 + net * 1.4 * (min(Net(at, deep, away), 3.5) - 0.8);
}

float4 _StillPond, _StillTarn; // x, z, how far its shore reaches, height of its water. Set by WaterLevel.cs
// The height of the lake, or of the pond or the tarn where they lie.
float StillAt(float2 at) { return distance(at, _StillPond.xy) < _StillPond.z ? _StillPond.w : distance(at, _StillTarn.xy) < _StillTarn.z ? _StillTarn.w : 0; }
#endif
