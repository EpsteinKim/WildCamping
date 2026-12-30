#ifndef WILDCAMPING_LAMP
#define WILDCAMPING_LAMP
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
// The share is the place's, not the colour's: grey wood under 0.3, what is darker keeps as much darker.
float ByTheFire(float3 at, float4 hearth)
{
    if (hearth.w <= 0) return 1;
    float3 to = at - hearth.xyz;
    float far2 = max(dot(to, to), 0.05), rise = to.y / sqrt(far2);
    float lux = hearth.w / far2 * min(1, pow((rise < 0 ? 0.19 : 0.45) / max(abs(rise), 0.01), 1.6)); // Lantern.Share
    return 1 / (1 + max(0, 0.2 * lux * INV_PI * GetCurrentExposureMultiplier() - 0.15) / 0.3);
}
#endif
