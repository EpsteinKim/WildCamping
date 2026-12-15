#include "Assets/Shaders/RockTint.hlsl"
#include "Assets/Shaders/Rain.hlsl"

// A scanned face of the long climb in the colours of the mountain around it, with snow on its treads high up.
void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
    LitSurface(input, V, posInput, surfaceData, builtinData);
#if SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD
    float3 p = GetAbsolutePositionWS(posInput.positionWS), n = normalize(input.tangentToWorld[2]);
    float2 q = p.xz + p.y * float2(0.6, -0.8);
    float4 wide = Cloud(q / 2300), near = Cloud(q / 210), fine = Cloud(p.xz / 9 + p.y * 0.07);
    float grey = Grey(surfaceData.baseColor);
    // The scans differ in brightness; their own shades are kept only as detail.
    float3 rock = lerp(grey.xxx, surfaceData.baseColor, 0.2) * RockTint(p, normalize(float3(n.x, 0.25, n.z)), wide, near) * 0.48;
    rock *= lerp(0.8, 1, saturate(n.y + 1)); // undersides stay dirty and damp
    surfaceData.ambientOcclusion *= 0.8;
    float up = dot(surfaceData.normalWS, float3(0, 1, 0)) * 0.5 + n.y * 0.5;
    float snow = smoothstep(540, 900, p.y + (near.r - 0.5) * 160);
    float white = smoothstep(0.02, 0.12, snow * 0.42 + up - 1.06 + (fine.g - 0.5) * 0.35) * step(0.01, snow);
    surfaceData.baseColor = lerp(saturate(rock), 0.78 + 0.1 * fine.r, white);
    surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, 0.3, white);
    surfaceData.normalWS = normalize(lerp(surfaceData.normalWS, n, white * 0.7));
    Soak(Wet(p), surfaceData.normalWS.y, 1 - white, surfaceData.baseColor, surfaceData.perceptualSmoothness);
#endif
}
