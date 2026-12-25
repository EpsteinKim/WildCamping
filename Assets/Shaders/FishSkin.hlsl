float _Sheen, _Shut;

// HDRP gives a skin the sky on all sides: chrome, a carp in the hands mirrored a bright horizon down to two thirds of its flank. In truth only the back mirrors the sky;
// the flank mirrors shore, wood and ground, and the angler's own dark coat.
float OpenSky(float3 n, float3 V)
{
    float3 r = reflect(-V, n);
    float2 to = normalize(V.xz + 1e-4), way = normalize(r.xz + 1e-4);
    float beyond = smoothstep(0.3, 0.9, -dot(to, way)); // away from the eye, over the ridge of the back, lies what is seen behind the fish: mostly bright water. Shut out too, it drew a black line round the back
    float open = lerp(lerp(0.15, 0.8, beyond), 1, smoothstep(0.08, 0.45, r.y)); // whole from some 25 degrees up
    float body = smoothstep(0.7, 0.95, dot(to, way)) * (1 - smoothstep(V.y, V.y + 0.2, r.y)); // he stands towards the eye, as high as it is
    return open * (1 - 0.8 * body);
}

void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
    LitSurface(input, V, posInput, surfaceData, builtinData);
#if SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD
    // The scales break the edge of the sky, but by a third of their slope only.
    surfaceData.specularOcclusion *= lerp(1, OpenSky(normalize(lerp(surfaceData.geomNormalWS, surfaceData.normalWS, 0.33)), V), _Shut);
#if !defined(_MATERIAL_FEATURE_SPECULAR_COLOR) && !defined(_MATERIAL_FEATURE_TRANSMISSION)
    // The silver under a clear skin is white, whatever the skin's colour: with HDRP's metal a dark back could mirror only darkly.
    bool eye = input.texCoord0.x > 0.936 && input.texCoord0.y < 0.142; // their place in the picture (make_fish.py): a veil over the pupil is a dead fish's
    float sheen = eye ? 0 : _Sheen * _MetallicRemapMax, metal = surfaceData.metallic; // by the fire Fish.Wet turns both down
    if (sheen > 0)
    {
        surfaceData.specularColor = lerp(0.04, surfaceData.baseColor, metal) * (1 - sheen) + sheen;
        surfaceData.baseColor *= (1 - metal) * (1 - sheen);
        surfaceData.metallic = 0;
        surfaceData.materialFeatures = (surfaceData.materialFeatures & ~MATERIALFEATUREFLAGS_LIT_IRIDESCENCE) | MATERIALFEATUREFLAGS_LIT_SPECULAR_COLOR;
        GetBuiltinData(input, V, posInput, surfaceData, 1, surfaceData.normalWS, 0, builtinData); // the sky's light is by then multiplied by the old colour
    }
#endif
#endif
}
