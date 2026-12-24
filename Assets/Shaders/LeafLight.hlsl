#ifndef WILDCAMPING_LEAFLIGHT
#define WILDCAMPING_LEAFLIGHT
// Stands between Lit.hlsl, which makes ModifyBakedDiffuseLighting, and LitData.hlsl, which calls it.
// HDRP lets the sky's light from behind through a leaf as if nothing stood there. In a crown the other leaves do, so after sunset thin leaves shone in a dark valley.
// _ATDistance, which only refraction uses, holds how much of that light arrives (1 as HDRP has it). The sun is not touched: its shadows already know what stands in the way.
#include "Assets/Shaders/SkyShare.hlsl"
#ifdef MODIFY_BAKED_DIFFUSE_LIGHTING
void DimSkyBehind(float3 V, PositionInputs posInput, PreLightData preLightData, BSDFData bsdfData, inout BuiltinData builtinData)
{
    builtinData.backBakeDiffuseLighting *= _ATDistance;
    ModifyBakedDiffuseLighting(V, posInput, preLightData, bsdfData, builtinData);
    // In a wood the crowns hide the sky from each other, from the trunks and from the floor. What lies on it (0.85, FloorBuilder) is as bright as the ground there (Ground.hlsl).
    builtinData.bakeDiffuseLighting *= abs(_Thickness - 0.85) < 0.02 ? FloorShare() * FloorGlow() : ON_THE_FLOOR ? FloorShare() * lerp(0.6, 1, SkyShare()) * (IN_THE_WOOD ? FloorGlow() : 1) : pow(SkyShare(), 0.9); // what grows on the floor is lit as the floor is: under cloud it stood black on it
}
#define ModifyBakedDiffuseLighting DimSkyBehind
#endif
#endif
