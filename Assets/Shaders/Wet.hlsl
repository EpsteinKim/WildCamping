#include "Assets/Shaders/Rain.hlsl"
#include "Assets/Shaders/SkyShare.hlsl"
float4 _SunLight, _SunWay; // set by Campfire.cs

void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
    LitSurface(input, V, posInput, surfaceData, builtinData);
#if SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD
    float3 was = max(surfaceData.baseColor, 0.02);
#if defined(_TWIGS) || defined(_SOOT)
    surfaceData.baseColor *= input.color.r;
#endif
#ifdef _SOOT
    // What smoke has blackened is dull (the crane over the fire, Tools/make_firewood.py). Not under _TWIGS: a mesh without a second UV hands it the first, and it took the poles for branches.
    surfaceData.perceptualSmoothness *= input.color.r;
    surfaceData.metallic = saturate(1 - 2 * input.color.r); // no metal: this alone takes away the 4 % that anything else mirrors, by which a black hook a hand above the flames shone white
#endif
    UNITY_BRANCH if (_Wetness > 0)
    {
        float wet = Wet(GetAbsolutePositionWS(posInput.positionWS));
        Soak(wet, surfaceData.normalWS.y, 1, surfaceData.baseColor, surfaceData.perceptualSmoothness);
        surfaceData.specularOcclusion *= Film(wet, surfaceData.normalWS, -posInput.positionWS, surfaceData.perceptualSmoothness);
    }
    builtinData.bakeDiffuseLighting *= surfaceData.baseColor / was; // LitSurface has already lit the dry colour with the sky
    // _Thickness 0 marks the cairns by the ways (PlacesBuilder; tarp, linen, cut wood and moths have 0.2 and more; Lit itself reads it only where light passes through). By night, when Day.cs raises the sky's light, they stood like snowmen two stops over the path: one is enough to find them by.
    if (_Thickness < 0.1) builtinData.bakeDiffuseLighting *= _Thickness < -0.5 ? SkyShare() : sqrt(SkyShare());
    // -1 marks the chalk on the practice cliff (ChalkBuilder): it takes the light of the rock it lies on, by day what the sunlit ground throws back as well (Rock.hlsl), or it was a blue-grey stain in the shade.
    if (_Thickness < -0.5) builtinData.bakeDiffuseLighting += surfaceData.baseColor * _SunLight.rgb * (0.14 * saturate(_SunWay.y * 4));
#endif
}
