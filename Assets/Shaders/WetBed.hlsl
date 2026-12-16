#include "Assets/Shaders/Rain.hlsl"
#include "Assets/Shaders/Spray.hlsl"

// Gravel and stones of the stream. Vertex colour blue: how wet, alpha: how much moss grows.
void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
    LitSurface(input, V, posInput, surfaceData, builtinData);
#if SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD
    float3 p = GetAbsolutePositionWS(posInput.positionWS);
    float grey = dot(surfaceData.baseColor, 0.333);
    surfaceData.baseColor *= input.color.r * 2; // red: brighter and darker stones, 0.5 as scanned
    Overgrow(input.color.a, 0.5, saturate(grey * 3), surfaceData);
    Soak(Wet(p), surfaceData.normalWS.y, 1, surfaceData.baseColor, surfaceData.perceptualSmoothness);
    Drench(input.color.b, 1 - saturate(grey * 2), surfaceData);
    GetBuiltinData(input, V, posInput, surfaceData, 1, surfaceData.normalWS, 0, builtinData);
#endif
}
