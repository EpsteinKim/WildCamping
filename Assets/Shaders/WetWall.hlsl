#define GetSurfaceAndBuiltinData DrySurface
#include "Assets/Shaders/Rock.hlsl"
#undef GetSurfaceAndBuiltinData
#include "Assets/Shaders/Spray.hlsl"

TEXTURE2D(_Speck);

float4 _FallSun, _FallShade; // see Fall.shader

// The mountain's rock where the fall keeps it wet. Vertex colour as in Rock.hlsl, and blue: how wet, alpha: how much moss grows.
void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
    DrySurface(input, V, posInput, surfaceData, builtinData);
#if SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD
    float3 p = GetAbsolutePositionWS(posInput.positionWS);
    // White water in front of it throws light back into the hollow.
    // Of the valley's grey stone: with all of the mountain's red it looked purple under the sky.
    surfaceData.baseColor = lerp(Grey(surfaceData.baseColor) * float3(1.03, 1, 0.95), surfaceData.baseColor, 0.25) * 1.25;
    // Pale crust and dark bed, each as large as a hand, made it flicker like snow on earth.
    surfaceData.baseColor = lerp(float3(0.118, 0.112, 0.104), surfaceData.baseColor, 0.55);
    surfaceData.ambientOcclusion = lerp(surfaceData.ambientOcclusion, 1, 0.5);
    // Water runs down in streaks, and moss keeps beside them.
    float3 n = normalize(input.tangentToWorld[2]);
    float streak = lerp(Cloud(float2((p.x + p.z * 0.8) / 23, p.y / 190)).r, Cloud(p.xz / 9).r, smoothstep(0.4, 0.75, n.y)), patch = Cloud(p.xz / 31 + p.y / 27).g * 0.55 + Cloud(float2(p.x + p.z * 0.8, p.y) / 5.3).r * 0.45;
    float away = distance(p, _WorldSpaceCameraPos), fine = saturate((30 - away) / 15);
    float4 g = float4(0, 0, 0, 1);
    UNITY_BRANCH if (fine > 0) g = lerp(g, Speck(_Speck, 0.9, p, ddx(posInput.positionWS), ddy(posInput.positionWS), n), fine);
    float moss = Overgrow(input.color.a * 0.8, streak + (g.w - 1) * 0.8, patch, surfaceData), wet = input.color.b * (1 - 0.7 * moss); // moss drinks the film up and does not shine
    // It stands in cushions with dark gaps, not as a coat of paint.
    float3 slope = g.xyz * (0.5 + 2 * moss);
    surfaceData.normalWS = normalize(surfaceData.normalWS - (slope - surfaceData.normalWS * dot(surfaceData.normalWS, slope)));
    surfaceData.baseColor *= lerp(lerp(1, g.w, 0.5), g.w * g.w * 0.8, moss);
    // Under a film of water the pale grains of the stone go dark with the rest.
    surfaceData.baseColor = lerp(surfaceData.baseColor, surfaceData.baseColor * 0.3 + float3(0.05, 0.046, 0.042), wet * 0.65);
    Drench(wet, streak, surfaceData);
    GetBuiltinData(input, V, posInput, surfaceData, 1, surfaceData.normalWS, 0, builtinData);
    // What the fall, the mist and the sunlit side opposite throw back, which the light of the open sky does not know.
    // The valley floor before it lies in the sun even while the wall has none.
    builtinData.bakeDiffuseLighting = builtinData.bakeDiffuseLighting * 1.6 + surfaceData.baseColor * _FallSun.rgb * (0.13 + 0.13 * _FallShade.y);
#endif
}
