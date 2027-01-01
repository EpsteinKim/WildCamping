// _Held is in UnityPerMaterial (LitPlusProperties.hlsl)

// The share of open light that a hold leaves each point (Tools/hands/shade.py), sun and fire as well as sky: the sun's shadow map is too coarse for the gap between two fingers.
void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
    LitSurface(input, V, posInput, surfaceData, builtinData);
#if (SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD) && defined(VARYINGS_NEED_COLOR)
    float2 left = lerp(1, input.color.rg, _Held.xy);
    float open = left.x * left.y;
    surfaceData.baseColor *= pow(open, float3(1.2, 1.45, 1.6)); // sun and fire only: the light of the sky already holds the colour. Steeper than the share itself, for the sun comes from one side; what gets in has met skin before: red
    surfaceData.specularOcclusion *= open;
    surfaceData.ambientOcclusion *= open;
#endif
}
