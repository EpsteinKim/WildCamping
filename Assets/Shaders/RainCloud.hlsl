#ifndef WILDCAMPING_RAINCLOUD
#define WILDCAMPING_RAINCLOUD
// The low dark cloud that brings the rain: Veil.shader draws it, and the lake mirrors it (WaterLighting.compute). `_Wind` is declared by whoever includes this.
float4 _Spell; // hours since it reached the camp, its length, its strength (0: none near), steam. See Rain.cs
float4 _Rain;  // see Rain.hlsl

static const float CampAlong = 1090, Pace = 1000, Base = 500;

float Ease(float from, float to, float x) { x = saturate((x - from) / (to - from)); return x * x * (3 - 2 * x); }

// Hours since its front passed a place on the map.
float Since(float2 at) { return _Spell.x - (dot(at, _Wind.xy) - CampAlong) / Pace; }

// Where a look along `v` meets it, or its mirrored picture when looking down: its base, or the face of the body that stands over it.
// The place on the map (xy), Since there (z), and how many km up the face (w).
float4 CloudAt(float3 eye, float3 v)
{
    float2 at = eye.xz + v.xz * Base / max(abs(v.y), 0.05);
    float since = Since(at), along = dot(v.xz, _Wind.xy), face = (CampAlong + Pace * _Spell.x - dot(eye.xz, _Wind.xy)) / (abs(along) < 1e-4 ? 1e-4 : along);
    float rise = since < 0 && face > 0 ? max(0, abs(v.y) * face - Base) / 1000 : 0;
    return float4(rise > 0 ? eye.xz + v.xz * face : at, since, rise);
}

// How much of the sky it hides there. It is darkest as the front goes over and thins to one grey in the first hour of rain: gone with the first drop, that brought light. Drawn from three hours before, and it must not be there at once.
// Its far end is seen only once half the rain is over: before, a white gap over the pass said that it cleared up just where the rain came from.
float Covered(float since, float rise, float lump)
{
    return max(Ease(-0.4, -0.05, since + 0.1 * lump), rise > 0 ? Ease(1.25, 0.8, rise - 2 * lump) : 0)
        * Ease(-0.2, 0.5, _Spell.y - since + 1.5 * lump + 20 * saturate(1 - 2 * _Spell.x / max(_Spell.y, 0.1)))
        * Ease(-3, -2.3, _Spell.x) * (1 - Ease(0.1, 1.3, _Spell.x)) * saturate(2 * _Spell.z);
}
#endif
