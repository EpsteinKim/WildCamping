#ifndef WILDCAMPING_SKYSHARE
#define WILDCAMPING_SKYSHARE
// Day.cs raises the sky's light fourfold in the dusk, ninefold by a clear night and sixteenfold under closed cloud, so that open ground can be read. 1 until the sun is low (2.2), then what undoes the raise: a power of it dims what does not lie open.
float SkyShare() { return clamp(2.2 / max(_IndirectDiffuseLightingMultiplier, 0.01), 0.24, 1); }
// For the floor of a wood: darker between the patches of the moon. Under cloud there are none, and the way must still be seen.
float FloorShare() { return pow(SkyShare(), 0.35 * saturate((16.1 - _IndirectDiffuseLightingMultiplier) / 7)); }
// Grass, ferns and shrubs, which Forest.Soft marks with a thickness of 0.7: the only thing about them that a pixel can read.
#define ON_THE_FLOOR (abs(_Thickness - 0.7) < 0.02)
// Those that grow under firs carry 0.715 (FloorBuilder.Add).
#define IN_THE_WOOD (abs(_Thickness - 0.715) < 0.004)
// By little light the eye loses colour first: leaves and moss stood out deep green against grey trunks after sunset and by the moon.
float3 ByNight(float3 colour) { return lerp(colour, dot(colour, float3(0.21, 0.72, 0.07)) * float3(0.98, 1, 0.98), 0.6 * (1 - SkyShare())) * lerp(0.85, 1, SkyShare()); }
// Under closed cloud and with the moon down less is taken, as from grass (FloorShare): the ground must still be read.
float Taken(float part) { return pow(SkyShare(), part * lerp(0.4, 1, saturate((16.1 - _IndirectDiffuseLightingMultiplier) / 7))); }
// For what lies bare under the open sky, gravel and loose stones: with all the raised light they shone pinkish white, four stops over the grass and brighter than all but the sky.
// Multiplies the sky's light alone, so that fire and lantern colour them as before. After sunset that light is blue; HDRP's twilight is brown.
float3 OpenNight(float part) { return Taken(part) * lerp(float3(0.86, 1, 1.09), 1, SkyShare()); }
// 1 by day, 0 from dusk on.
float ByDay() { return saturate(SkyShare() * 2.5 - 1.5); }
// By day, the light that sunlit needles throw back into the shade beside them, which HDRP does not reckon: that shade was black.
float3 FloorGlow() { return lerp(1, float3(1.75, 1.55, 1.35), ByDay()); }
#endif
