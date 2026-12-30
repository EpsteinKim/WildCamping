#ifndef WILDCAMPING_LAMP
#define WILDCAMPING_LAMP
#include "Assets/Shaders/SkyShare.hlsl"
float4 _Lantern, _LanternFlame; // set by Lantern.cs: where its beam is, and its candela, 0 while it is out; its flame, w 1, less while it burns low

// Pale wood that stands within reach of the lantern: its beam goes out level at full strength from 0.6 m over the flame, to reach the ground far off, and what stands in it half a metre away gets twenty to a hundred times
// the light of the ground there. It burnt out white; an eye that sits there sees warm pale wood. What would be drawn brighter than 0.15 is held under 0.3, all three colours alike. By day and further off nothing changes.
// Not for the lamp in the boat or under a roof (7 and 9 candela, Lantern.InBoat and Indoors).
float3 ByTheLamp(float3 colour, float3 at)
{
    if (_Lantern.w < 9.1) return colour;
    float3 low = at - _LanternFlame.xyz, high = at - _Lantern.xyz;
    float far2 = max(dot(high, high), 0.02), drop = max(-high.y / sqrt(far2), 0.01);
    float lux = min(_Lantern.w, _Lantern.w * 0.015 / (drop * drop * drop)) / far2; // the steeper down, the less: Lantern.Share
    if (_Lantern.y - _LanternFlame.y > 0.1) lux += 2.3 * _LanternFlame.w / max(dot(low, low), 0.02); // it stands: Lantern.Standing
    float drawn = colour.r * lux * INV_PI * GetCurrentExposureMultiplier();
    return colour / (1 + max(0, drawn - 0.15) / 0.3);
}

// The same by the campfire, for what stands or hangs round it (`hearth`: Campfire's _Hearth): all of its light goes out level (Campfire.Begin), and by night the drying rack three metres off was as white as its fish.
// What has the brightness `pale` is drawn under 0.3, what is darker keeps as much darker.
float ByTheFire(float3 at, float4 hearth, float pale)
{
    if (hearth.w <= 0) return 1;
    float3 to = at - hearth.xyz;
    float far2 = max(dot(to, to), 0.05), rise = to.y / sqrt(far2);
    float lux = hearth.w / far2 * min(1, pow((rise < 0 ? 0.19 : 0.45) / max(abs(rise), 0.01), 1.6)); // Lantern.Share
    return 1 / (1 + max(0, pale * lux * INV_PI * GetCurrentExposureMultiplier() - 0.15) / 0.3);
}

// At dusk the other way round: a tenth of that light goes down to ring and ash (Campfire.Begin), enough by night, but under the evening's sky they lay blue beside high flames. On photographs what looks at the flames glows orange,
// and a metre further all is blue. What is missing comes from the middle of the flames, with no light and no shadow of its own; the eye set for it sees less of the sky's blue there. It goes as the sky darkens. `pale`: how bright such skin is.
void Embers(inout BuiltinData b, SurfaceData s, float3 at, float4 hearth, float pale)
{
    float3 low = hearth.xyz - float3(0, 0.3, 0) - at, high = hearth.xyz - at;
    float dusk = smoothstep(0.28, 0.45, SkyShare()) * smoothstep(1.6, 0.6, length(high.xz));
    if (hearth.w <= 0 || dusk <= 0) return;
    float near2 = dot(low, low) + 0.04, far2 = max(dot(high, high), 0.05), scale = pale * INV_PI * GetCurrentExposureMultiplier();
    float wanted = 3 * scale * hearth.w / near2 * saturate(dot(s.normalWS, low) / sqrt(near2));
    float has = scale * hearth.w / far2 * saturate(dot(s.normalWS, high) / sqrt(far2)) * min(1, pow(0.19 / max(high.y / sqrt(far2), 0.01), 1.6));
    float missing = dusk * max(0, wanted / (1 + wanted / 0.5) - has);
    b.bakeDiffuseLighting = b.bakeDiffuseLighting * (1 - 0.5 * saturate(missing * 4)) + s.baseColor * float3(1, 0.42, 0.12) * missing / (pale * GetCurrentExposureMultiplier());
}

// Leaves x of the skin and y of what it mirrors: with the 4 % of any rough thing left, black soot was white over the flames; with none of it, poles three metres off were black.
void Hold(inout SurfaceData s, float2 held)
{
    if (min(held.x, held.y) >= 1) return;
    s.specularColor = lerp(0.04, s.baseColor, s.metallic) * held.y;
    s.baseColor *= (1 - s.metallic) * held.x; // Lit no longer reads the metal itself
    s.coatMask *= held.y;
    s.materialFeatures = (s.materialFeatures & ~MATERIALFEATUREFLAGS_LIT_IRIDESCENCE) | MATERIALFEATUREFLAGS_LIT_SPECULAR_COLOR;
}
#endif
