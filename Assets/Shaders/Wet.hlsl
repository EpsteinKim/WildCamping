#include "Assets/Shaders/Rain.hlsl"
#include "Assets/Shaders/SkyShare.hlsl"

void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
    LitSurface(input, V, posInput, surfaceData, builtinData);
#if SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD
    float3 was = max(surfaceData.baseColor, 0.02);
#ifdef _TWIGS
    surfaceData.baseColor *= input.color.r;
#endif
    UNITY_BRANCH if (_Wetness > 0)
    {
        float wet = Wet(GetAbsolutePositionWS(posInput.positionWS));
        Soak(wet, surfaceData.normalWS.y, 1, surfaceData.baseColor, surfaceData.perceptualSmoothness);
        surfaceData.specularOcclusion *= Film(wet, surfaceData.normalWS, -posInput.positionWS, surfaceData.perceptualSmoothness);
    }
    builtinData.bakeDiffuseLighting *= surfaceData.baseColor / was; // LitSurface has already lit the dry colour with the sky
    // _Thickness 0 marks the cairns by the ways (PlacesBuilder; tarp, linen, cut wood and moths have 0.2 and more; Lit itself reads it only where light passes through). By night, when Day.cs raises the sky's light, they stood like snowmen two stops over the path: one is enough to find them by.
    if (_Thickness < 0.1) builtinData.bakeDiffuseLighting *= sqrt(SkyShare());
#endif
}
