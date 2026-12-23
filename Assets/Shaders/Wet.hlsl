#include "Assets/Shaders/Rain.hlsl"

void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
    LitSurface(input, V, posInput, surfaceData, builtinData);
#if SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD
    float3 was = max(surfaceData.baseColor, 0.02);
#ifdef _TWIGS
    surfaceData.baseColor *= input.color.r;
#endif
    UNITY_BRANCH if (_Wetness > 0)
        Soak(Wet(GetAbsolutePositionWS(posInput.positionWS)), surfaceData.normalWS.y, 1, surfaceData.baseColor, surfaceData.perceptualSmoothness);
    builtinData.bakeDiffuseLighting *= surfaceData.baseColor / was; // LitSurface has already lit the dry colour with the sky
#endif
}
