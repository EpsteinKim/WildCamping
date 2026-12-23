#ifndef WILDCAMPING_LEAFLIGHT
#define WILDCAMPING_LEAFLIGHT
// Stands between Lit.hlsl, which makes ModifyBakedDiffuseLighting, and LitData.hlsl, which calls it.
// HDRP lets the sky's light from behind through a leaf as if nothing stood there. In a crown the other leaves do, so after sunset thin leaves shone in a dark valley.
// _ATDistance, which only refraction uses, holds how much of that light arrives (1 as HDRP has it). The sun is not touched: its shadows already know what stands in the way.
#ifdef MODIFY_BAKED_DIFFUSE_LIGHTING
void DimSkyBehind(float3 V, PositionInputs posInput, PreLightData preLightData, BSDFData bsdfData, inout BuiltinData builtinData)
{
    builtinData.backBakeDiffuseLighting *= _ATDistance;
    ModifyBakedDiffuseLighting(V, posInput, preLightData, bsdfData, builtinData);
}
#define ModifyBakedDiffuseLighting DimSkyBehind
#endif
#endif
