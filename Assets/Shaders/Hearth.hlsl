#ifndef WILDCAMPING_HEARTH
#define WILDCAMPING_HEARTH
float4 _HearthShare; // set by Campfire: slope down and slope up from which the share falls, times as much straight down, the most that goes out level

// The share of the fire's light that goes out at this slope (sine, up is positive), as FireLight.Share has it: change both.
float HearthOpen(float rise) { return min(1, pow((rise < 0 ? _HearthShare.x : _HearthShare.y) / max(abs(rise), 0.01), 1.6)); }
float HearthMost(float rise) { return lerp(1, _HearthShare.w, smoothstep(-0.22, -0.08, rise)); }
float HearthShare(float rise) { return min(HearthOpen(rise), HearthMost(rise)) * lerp(1, _HearthShare.z, smoothstep(0.15, 0.7, -rise)); }
// What the cut of the level light leaves there, for what was fitted to the whole of it.
float HearthLeft(float rise) { return min(1, HearthMost(rise) / HearthOpen(rise)); }
#endif
