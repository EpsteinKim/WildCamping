#ifndef WILDCAMPING_SKYSHARE
#define WILDCAMPING_SKYSHARE
// Day.cs raises the sky's light fourfold in the dusk and ninefold by night, so that open ground can be read. 1 until the sun is low (2.2), then what undoes the raise: a power of it dims what does not lie open.
float SkyShare() { return min(1, 2.2 / max(_IndirectDiffuseLightingMultiplier, 0.01)); }
#endif
