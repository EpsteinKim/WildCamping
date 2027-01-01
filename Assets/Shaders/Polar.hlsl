#ifndef WILDCAMPING_POLAR
#define WILDCAMPING_POLAR
float _Polar; // 0 none, 1 polarised glasses on: Glasses.cs
// What glasses that hold back the level half of the light let through, as a share of what they do to all else: x of what water mirrors, y of what comes up through it.
// Fresnel's two halves for water. At 53 degrees nothing of the mirror is left; straight down and far off nearly all. n: the facet, V: to the eye.
float2 Polarised(float3 n, float3 V)
{
    // Never quite edge on: there both halves mirror all, 0 / 0 comes of it and the backs of far waves went black.
    float c = clamp(dot(n, V), 0.001, 1), g = sqrt(0.777 + c * c);
    float2 r = float2((c - g) / (c + g), (1.777 * c - g) / (1.777 * c + g)); // across the plane of the look, and in it
    r *= r;
    // How level the light a facet mirrors swings, as the glasses see it: a wave that leans aside, or a head, lets some through.
    float3 right = UNITY_MATRIX_V[0].xyz;
    float aside = dot(cross(n, V), right), turned = dot(right, V);
    float passes = lerp(r.x, r.y, saturate(aside * aside / max((1 - c * c) * (1 - turned * turned), 1e-7))), both = r.x + r.y;
    float2 share = float2(passes, 1 - passes) / float2(both, 2 - both);
    return lerp(1, 2 * share, _Polar);
}
#endif
