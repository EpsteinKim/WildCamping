#ifndef WILDCAMPING_LEAFLIGHT
#define WILDCAMPING_LEAFLIGHT
// Stands between Lit.hlsl, which makes ModifyBakedDiffuseLighting, and LitData.hlsl, which calls it.
// HDRP lets the sky's light from behind through a leaf as if nothing stood there. In a crown the other leaves do, so after sunset thin leaves shone in a dark valley.
// _ATDistance, which only refraction uses, holds how much of that light arrives (1 as HDRP has it). The sun is not touched: its shadows already know what stands in the way.
#include "Assets/Shaders/Among.hlsl"
float _Overcast; // how closed the clouds are by day, set by Day.cs
// 1 for a tree set up at half its height or less, which stands in the open and not among stems: with a wood's share of the sky the side of its stem away from the sun was a black pole.
float Young() { return smoothstep(0.62, 0.5, length(GetObjectToWorldMatrix()._m01_m11_m21)); }
#ifdef MODIFY_BAKED_DIFFUSE_LIGHTING
// A crown hides the sky from itself. In the sun its shadows show that; under closed cloud and in the evening nothing did, and boughs stood brighter than their trunk, one flat lime (photographs under cloud: a third as bright as the trunk, near black inside).
// Darker towards the trunk and on the undersides. In merged far cells the root is the cell's: there a mean of it.
// shortcut: the crown is taken to narrow above 14 m, whatever the tree; store its height when a tree of another height needs it
float Veiled() { return max(max(_Overcast, 0.45 * ByDay()), 0.7 * (1 - _LightNet) * saturate(2 * SkyShare())); } // by night half as much, or the wood is one black wall; in the sun too, or the crowns were one glowing lime to the trunk
float3 InTheCrown(float3 at, float3 normal)
{
    float3 arm = at - GetObjectToWorldMatrix()._m03_m13_m23;
    float off = length(arm.xz);
    // The metres below are a grown tree's: under cloud a whole small fir, a pace wide, counted as within and stood there as a black cut-out.
    if (_Thickness > 0.55) off *= lerp(1, 1 / length(GetObjectToWorldMatrix()._m01_m11_m21), Young() * _Overcast);
    float open = off > 9 ? 0.7 : lerp(0.25, 1, saturate(off / 2.5 + max(0, arm.y - 14) / 10)) * lerp(0.4, 1, saturate(0.4 + normal.y));
    float far = smoothstep(35, 90, length(at)); // a picture on two crossed cards: by its own distance from the trunk a lone fir had a dark post in its middle and two pale sides
    open = lerp(open, 0.6, far);
    // The ends of the boughs see the open sky and stay olive: as dark as within, a fir on the shore was a black cut-out in the rain (photographs under cloud: its middle 5 stops under the sky, the ends 3 to 4).
    // Within the wood (16 m around, Among.hlsl) the neighbours hide that sky: there the ends were half as bright again, a pale green wall towards evening.
    // Hardly yellower than within: at 1.25 to 0.86 the ends had red to green .82, lime beside the photographs' .70 to .76 (young spruces under cloud, 2026-12-31).
    // Under a grey sky alone: towards a clear evening a fir that stands by itself was a mint green ghost.
    float tip = off > 9 || _Overcast <= 0 ? 0 : _Overcast * lerp(saturate((off - 0.6) / 1.2), 0.4, far) * saturate(1.3 - 2 * Among(GetAbsolutePositionWS(GetObjectToWorldMatrix()._m03_m13_m23).xz, 3).y);
    return lerp(1, lerp(0.65 * open * float3(1.15, 1, 1.08), lerp(0.6, 1.1, saturate(0.4 + normal.y)) * float3(1.13, 1.12, 1.0), tip), Veiled());
}
void DimSkyBehind(float3 V, PositionInputs posInput, PreLightData preLightData, BSDFData bsdfData, inout BuiltinData builtinData)
{
    builtinData.backBakeDiffuseLighting *= _ATDistance;
    ModifyBakedDiffuseLighting(V, posInput, preLightData, bsdfData, builtinData);
    if (_Thickness > 0.35 && _Thickness < 0.65) builtinData.bakeDiffuseLighting *= InTheCrown(posInput.positionWS, bsdfData.normalWS); // needles .6, alder .4, near and on the cards
    if (abs(_Thickness - 0.98) < 0.005) builtinData.bakeDiffuseLighting *= lerp(1, float3(0.2, 0.19, 0.165), Veiled()); // the grey stems of alders stand under those leaves: in the evening shade they were pale as bones
    if (_Thickness > 0.99) builtinData.bakeDiffuseLighting *= lerp(OnTheStem(GetAbsolutePositionWS(posInput.positionWS).y - GetAbsolutePositionWS(GetObjectToWorldMatrix()._m03_m13_m23).y, bsdfData.normalWS, _LightWay), 1, 0.9 * Young() * ByDay() * (1 - _Overcast)) * lerp(1, 2 / Crowded(), Young() * ByDay() * (1 - _Overcast)); // sunlit needles and grass all round light it too; not under cloud, there it was a pale post among black needles
    // In a wood the crowns hide the sky from each other, from the trunks and from the floor. What lies on it (0.85, FloorBuilder) is as bright as the ground there (Ground.hlsl).
    builtinData.bakeDiffuseLighting *= abs(_Thickness - 0.85) < 0.02 ? FloorShare() * FloorGlow() : ON_THE_FLOOR ? FloorShare() * lerp(0.6, 1, SkyShare()) * (IN_THE_WOOD ? lerp(FloorGlow(), 1, _Overcast) : 1) : Crowded(); // no needle is sunlit under closed cloud: with their glow bushes were lime, twice as bright as the floor. What grows on the floor is lit as the floor is: under cloud it stood black on it
}
#define ModifyBakedDiffuseLighting DimSkyBehind
#endif
#endif
