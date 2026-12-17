#include "Assets/Shaders/Rain.hlsl"
#include "Assets/Shaders/Spray.hlsl"

TEXTURE2D(_StreamNoise);
SAMPLER(sampler_StreamNoise);

// Gravel and stones of the stream. Vertex colour green: how far the gravel has thinned out towards the meadow, blue: how wet, alpha: how much moss grows.
void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
    LitSurface(input, V, posInput, surfaceData, builtinData);
    // The gaps between the stones go first, then patches and the darker stones; single pale ones lie furthest out in the grass.
    UNITY_BRANCH if (input.color.g > 0.004)
    {
        float2 at = GetAbsolutePositionWS(posInput.positionWS).xz;
        float stays = saturate(dot(surfaceData.baseColor, 0.333) * 2.4) * 0.6 + SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, at * 0.23).z * 0.4;
        clip(stays - lerp(0.05, 1.02, input.color.g));
    }
#if SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD
    float3 p = GetAbsolutePositionWS(posInput.positionWS);
    float grey = dot(surfaceData.baseColor, 0.333);
    surfaceData.baseColor *= input.color.r * 2; // red: brighter and darker stones, 0.5 as scanned
    // Moss in cushions of every size, whatever the triangles are like.
    float2 lie = p.xz + p.y * float2(0.6, -0.5);
    float cushions = SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, lie * 0.29).z * 0.6 + SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, lie.yx * 1.7).z * 0.4;
    Overgrow(input.color.a * smoothstep(0.36, 0.54, cushions), 0.5, saturate(grey * 3), surfaceData);
    Soak(Wet(p), surfaceData.normalWS.y, 1, surfaceData.baseColor, surfaceData.perceptualSmoothness);
    Drench(input.color.b, 1 - saturate(grey * 2), surfaceData);
    GetBuiltinData(input, V, posInput, surfaceData, 1, surfaceData.normalWS, 0, builtinData);
#endif
}
