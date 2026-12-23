#ifndef WILDCAMPING_SKYSHARE
#define WILDCAMPING_SKYSHARE
// Day.cs raises the sky's light fourfold in the dusk, ninefold by a clear night and sixteenfold under closed cloud, so that open ground can be read. 1 until the sun is low (2.2), then what undoes the raise: a power of it dims what does not lie open.
float SkyShare() { return clamp(2.2 / max(_IndirectDiffuseLightingMultiplier, 0.01), 0.24, 1); }
// For the floor of a wood: darker between the patches of the moon. Under cloud there are none, and the way must still be seen.
float FloorShare() { return pow(SkyShare(), 0.35 * saturate((16.1 - _IndirectDiffuseLightingMultiplier) / 7)); }
#endif
