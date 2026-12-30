#ifndef WILDCAMPING_SKYSHARE
#define WILDCAMPING_SKYSHARE
float4 _LightWay; // towards the sun, or the moon by night (GroundCover.cs)
float _LightNet; // how high and clear the sun stands, 0 to 1, set by Day.cs: how strongly it draws its net on the beds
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
// The same by any night: at new moon, when the sky is raised most, less than half was taken, and boulders, shingle and paths lay there white, as if a lamp stood over them.
float Taken(float part) { return pow(SkyShare(), part); }
// For what lies bare under the open sky, gravel and loose stones: with all the raised light they shone pinkish white, four stops over the grass and brighter than all but the sky.
// Multiplies the sky's light alone, so that fire and lantern colour them as before. After sunset that light is blue; HDRP's twilight is brown.
// Round sunset HDRP's sky has red and blue with too little green between, and all grey wood and stone was lilac: Day.cs says how much of each is taken.
float4 _DuskTaken;
float3 OpenNight(float part) { return Taken(part) * lerp(float3(0.86, 1, 1.09), 1, SkyShare()) * (1 - _DuskTaken.rgb); }
// For crowns and trunks. What sunlit gravel throws back into the shade at noon (Day.cs, groundTint and Raise) does not reach into a wood: needles and trunks stood there half a stop too bright.
float Crowded() { return pow(SkyShare(), 0.9) * lerp(1, 0.6, _LightNet); }
// What bare paths and loose stones keep of the light in the blue hour: a third less between sunset and night, when they glowed beside the grass; by day and in full night nothing is taken.
// By where the sun stands, as in Path.hlsl: SkyShare is at its least a quarter of an hour after sunset already and cannot tell dusk from night.
float BlueHour() { return lerp(1, 0.67, smoothstep(0.02, -0.06, _LightWay.y) * smoothstep(-0.32, -0.2, _LightWay.y)); }
// 1 by day, 0 from dusk on.
float ByDay() { return saturate(SkyShare() * 2.5 - 1.5); }
// What reaches a spruce's stem. The floor sees the gaps overhead; an upright face sees only other stems and the undersides of crowns, up to where the crown narrows (14 m), and got the whole open sky: under cloud stems stood paler than the floor, like posts of cement (photographs: 0.2 to 0.7 of the floor). Brown from the needles below, a third more on the side towards the sun, clouds or not.
// shortcut: a stem at the wood's edge counts as inside; give it the open share when edges look too dark
float3 OnTheStem(float high, float3 normal, float3 sun)
{
    float side = 1 + 0.15 * dot(normal.xz, sun.xz) / max(length(sun.xz), 0.05);
    return lerp(1, float3(0.50, 0.43, 0.36) * side, (1 - saturate((high - 14) / 10)) * saturate(1 - normal.y) * lerp(0.6, 1, ByDay()));
}
// The hollows between needles come nearer to what lies round them, by day a fifth as much as after sunset: the picture's dark end doubles every difference, and they stood there like holes. Each needle keeps its own shade (high: how high it lies).
// For the wood's floor and for the rims of its paths: with one of them alone the path was cut out of the floor along a ragged dark line towards evening.
float3 Lifted(float3 needles, float high) { return needles * pow(max(1, 0.033 * (0.2 + 1.75 * high) / max(dot(needles, float3(0.21, 0.72, 0.07)), 0.002)), saturate(max(2 - 2 * SkyShare(), 0.2 * ByDay()))); }
// The light that sunlit needles throw back into the shade beside them, which HDRP does not reckon: that shade was black at noon.
// Only while the sun stands high enough to reach the floor (_LightNet): under cloud and in the evening it was on in full, and the wood lay there bright and brick red. Never 0: Wind.hlsl divides by it.
float3 FloorGlow() { return lerp(1, float3(1.14, 1.01, 0.88), _LightNet); }
// A clear sky whose sun is low or gone, before night: 0 at noon, under cloud and by night. (_Overcast is declared later than this file is read.)
#define DUSK ((1 - _LightNet) * (1 - _Overcast) * saturate(2 * SkyShare() - 0.5))
// Grass and turf under a clear sky whose sun is low or gone: lit by the blue sky alone they were teal (red and blue to green 0.64 and 0.51; photographs of meadows in the evening's shade 0.70 to 1.1 and 0.35 to 0.41).
#define GRASS_AT_DUSK lerp(1, float3(1.22, 1, 0.68), DUSK)
#endif
