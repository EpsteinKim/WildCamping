#include "Assets/Shaders/Rain.hlsl"
#include "Assets/Shaders/SkyShare.hlsl"
float4 _SunLight, _SunWay; // set by Campfire.cs
float4 _Lantern; // set by Lantern.cs: where it is, and its candela, 0 while it is out

void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
    LitSurface(input, V, posInput, surfaceData, builtinData);
#if SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD
    float3 was = max(surfaceData.baseColor, 0.02);
#if defined(_TWIGS) || defined(_SOOT)
    surfaceData.baseColor *= input.color.r;
    // The old reflecting band on the poles by the tarn's path (0.05: PlacesBuilder.Poles). It sends the lantern's light back to where it came from, so whoever carries the lamp sees it from afar; from the side, and by any other light, it is a dull strip.
    bool pole = abs(_Thickness - 0.05) < 0.01;
    float grain = surfaceData.baseColor.g;
    if (pole) surfaceData.baseColor *= float3(2.4, 2.7, 3.2); // sun and frost have silvered it: brown, it was lost by day before brown rock
    UNITY_BRANCH if (pole && input.color.g > 0.5)
    {
        float worn = smoothstep(0.03, 0.16, grain); // the wood's dark cracks are its scratches
        surfaceData.baseColor = lerp(surfaceData.baseColor, float3(0.36, 0.31, 0.21), 0.35 + 0.5 * worn);
        surfaceData.perceptualSmoothness = 0.45;
        float3 lamp = GetCameraRelativePositionWS(_Lantern.xyz) - posInput.positionWS;
        float far2 = dot(lamp, lamp), back = saturate(1 - acos(min(1, dot(lamp, -posInput.positionWS) / sqrt(far2 * dot(posInput.positionWS, posInput.positionWS)))) / 0.4);
        // Near by it would be a lamp itself: the 60 holds it down.
        builtinData.emissiveColor += float3(1, 0.66, 0.3) * (_Lantern.w * 8 / (far2 + 60) * back * back * sqrt(saturate(dot(surfaceData.normalWS, lamp) / sqrt(far2))) * lerp(0.25, 1, worn));
    }
#endif
#ifdef _SOOT
    // What smoke has blackened is dull (the crane over the fire, Tools/make_firewood.py). Not under _TWIGS: a mesh without a second UV hands it the first, and it took the poles for branches.
    surfaceData.perceptualSmoothness *= input.color.r;
    surfaceData.metallic = saturate(1 - 2 * input.color.r); // no metal: this alone takes away the 4 % that anything else mirrors, by which a black hook a hand above the flames shone white
#endif
    UNITY_BRANCH if (_Wetness > 0)
    {
        float wet = Wet(GetAbsolutePositionWS(posInput.positionWS));
        if (abs(_Thickness) < 0.02) surfaceData.baseColor *= lerp(1, 0.42, wet * ByDay()); // the ways' pale cairns, white in all the grey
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
