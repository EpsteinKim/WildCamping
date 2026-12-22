#define GetSurfaceAndBuiltinData DrySurface
#include "Assets/Shaders/Rock.hlsl"
#undef GetSurfaceAndBuiltinData
#include "Assets/Shaders/Spray.hlsl"

float4 _FallSun, _FallShade; // see Fall.shader

// The mountain's rock where the fall keeps it wet. Vertex colour as in Rock.hlsl, and blue: how wet, alpha: how much moss grows.
void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
    DrySurface(input, V, posInput, surfaceData, builtinData);
#if SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD
    float3 p = GetAbsolutePositionWS(posInput.positionWS);
    // White water in front of it throws light back into the hollow.
    surfaceData.baseColor *= 1.25;
    surfaceData.ambientOcclusion = lerp(surfaceData.ambientOcclusion, 1, 0.5);
    // Water runs down in streaks, and moss keeps beside them.
    float streak = Cloud(float2((p.x + p.z * 0.8) / 23, p.y / 190)).r, patch = Cloud(p.xz / 31 + p.y / 27).g * 0.55 + Cloud(float2(p.x + p.z * 0.8, p.y) / 5.3).r * 0.45;
    float wet = input.color.b * (1 - 0.7 * Overgrow(input.color.a, streak, patch, surfaceData)); // moss drinks the film up and does not shine
    // Under a film of water the pale grains of the stone go dark with the rest.
    surfaceData.baseColor = lerp(surfaceData.baseColor, surfaceData.baseColor * 0.3 + float3(0.05, 0.046, 0.042), wet * 0.65);
    Drench(wet, streak, surfaceData);
    GetBuiltinData(input, V, posInput, surfaceData, 1, surfaceData.normalWS, 0, builtinData);
    // What the fall, the mist and the sunlit side opposite throw back, which the light of the open sky does not know.
    // The valley floor before it lies in the sun even while the wall has none.
    builtinData.bakeDiffuseLighting = builtinData.bakeDiffuseLighting * 1.6 + surfaceData.baseColor * _FallSun.rgb * (0.07 + 0.13 * _FallShade.y);
#endif
}
