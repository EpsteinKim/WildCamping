#include "Assets/Shaders/Lamp.hlsl"
float4 _Hearth; // the fire's light (Campfire): xyz where, w candela
float _Sheen, _Glints, _Shut, _Ripple, _Waves, _WaveSize, _Veil;
float _Overcast; // how closed the clouds are by day, set by Day.cs

// HDRP gives a skin the sky on all sides: chrome, a carp in the hands mirrored a bright horizon down to two thirds of its flank. In truth only the back mirrors the sky;
// the flank mirrors shore, wood and ground, and the angler's own dark coat.
float OpenSky(float3 r, float3 V, float metal)
{
    float2 to = normalize(V.xz + 1e-4), way = normalize(r.xz + 1e-4);
    float beyond = smoothstep(0.3, 0.9, -dot(to, way)); // away from the eye, over the ridge of the back, lies what is seen behind the fish: mostly bright water. Shut out too, it drew a black line round the back
    float open = lerp(lerp(lerp(0.15, 0.6, metal), 0.8, beyond), 1, smoothstep(0.08, 0.45, r.y)); // whole from some 25 degrees up
    float body = smoothstep(0.7, 0.95, dot(to, way)) * (1 - smoothstep(V.y, V.y + 0.2, r.y)); // he stands towards the eye, as high as it is
    return open * (1 - lerp(0.8, 0.3, metal) * body); // every scale leans its own way: together they mirror more than the one dark coat
}

float FilmHash(float2 p) { p = frac(p * float2(0.1031, 0.1030) + 0.07); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
// A smooth random height, and in y and z how it slopes.
float3 FilmHeight(float2 p)
{
    float2 i = floor(p), f = p - i, u = f * f * (3 - 2 * f);
    float a = FilmHash(i), b = FilmHash(i + float2(1, 0)), c = FilmHash(i + float2(0, 1)), d = FilmHash(i + 1), e = a - b - c + d;
    return float3(a + (b - a) * u.x + (c - a) * u.y + e * u.x * u.y, 6 * f * (1 - f) * (float2(b - a, c - a) + e * u.yx));
}

void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
    LitSurface(input, V, posInput, surfaceData, builtinData);
#if SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD
    if (_Glints < 0) // it hangs on the drying rack (DryFish.Skin)
    {
        float held = ByTheFire(GetAbsolutePositionWS(posInput.positionWS), _Hearth);
#ifndef _MATERIAL_FEATURE_TRANSMISSION
        if (held < 1) // what it mirrors of the fire as well: that alone kept it silver
        {
            surfaceData.specularColor = lerp(0.04, surfaceData.baseColor, surfaceData.metallic) * held;
            surfaceData.baseColor *= 1 - surfaceData.metallic;
            surfaceData.metallic = 0;
            surfaceData.coatMask *= held;
            surfaceData.materialFeatures = (surfaceData.materialFeatures & ~MATERIALFEATUREFLAGS_LIT_IRIDESCENCE) | MATERIALFEATUREFLAGS_LIT_SPECULAR_COLOR;
        }
#endif
        surfaceData.baseColor *= held;
    }
    // The film of water lies on the scales and has waves of its own: they break the edge of the sky, and what looks straight up glints. Without them the sky lay on the back as a painted band.
    float2 uv = input.texCoord0.xy;
    float3 broad = FilmHeight(uv * 210 / _WaveSize), fine = FilmHeight(uv.yx * 520 / _WaveSize + 7);
    float2 wave = (broad.yz * 0.17 + fine.zy * 0.07) * _Waves;
    float3 film = normalize(surfaceData.normalWS + input.tangentToWorld[0] * wave.x + input.tangentToWorld[1] * wave.y), r = reflect(-V, film);
    float silver = 0;
#ifndef _MATERIAL_FEATURE_TRANSMISSION
    silver = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, uv).b; // where the flank has its mirrors (make_fish.py)
#endif
    surfaceData.specularOcclusion *= lerp(1, OpenSky(r, V, max(surfaceData.metallic, silver)), _Shut); // silver is nothing but what it mirrors: water and pale shingle, less dark than wood
#ifndef _MATERIAL_FEATURE_TRANSMISSION
    surfaceData.perceptualSmoothness = saturate(surfaceData.perceptualSmoothness);
    surfaceData.normalWS = normalize(lerp(surfaceData.normalWS, film, _Ripple)); // the sun as well: on the bare skin it lay as one white field over the whole shoulder
    // The silver under a clear skin is white, whatever the skin's colour: with HDRP's metal a dark back could mirror only darkly.
    bool eye = uv.x > 0.936 && uv.y < 0.142; // their place in the picture (make_fish.py): a veil over the pupil is a dead fish's
    float metal = surfaceData.metallic, thick = smoothstep(0.35, 0.8, broad.x), mirror = eye ? 0 : _Sheen * lerp(0.8, 3.6, silver); // _Sheen .05: 4 % on the back and the marks, 18 % on the flank
    // One soft gleam along the upper side, broken by the scales alone, with small hard points in drops and runs: hard-edged all over it was flakes of paint, everywhere at once crumpled foil.
    float sheen = eye ? 0 : saturate(mirror + _Glints * (0.4 * smoothstep(0.35, 0.95, r.y) + 0.6 * thick * smoothstep(0.93, 1.0, r.y)));
    // Under a closed sky no sun glints: the sky itself lies along the back and the top of the gill cover as one soft band, broken by the scales, and the wet marks below it are deeper.
    // In photographs the back is there as bright as the flank or up to three times brighter, ours was half as bright.
    float grey = eye ? 0 : _Overcast * saturate(_Sheen * 50); // none in the water, less as it dries
    float band = grey * _Veil * smoothstep(0.75, 1.0, r.y), light = Luminance(surfaceData.baseColor);
    band *= lerp(0.6, 1.15, smoothstep(0.01, 0.12, light)); // it lies over the marks of the skin and in its colour: white and even it washed a char's brown back and its spots away
    float3 sky = lerp(1, lerp(1, surfaceData.baseColor / max(light, 0.01), 0.35), band / max(sheen + band, 1e-4));
    sheen = saturate(sheen * (1 - 0.75 * grey * (1 - silver)) + band); // what the whole back mirrors evenly is the flat grey: only the band is left of it, and below it the skin is dark
    surfaceData.coatMask *= 1 - 0.8 * grey;
    if (_Sheen + _Glints > 0)
    {
        surfaceData.baseColor = lerp(surfaceData.baseColor, pow(saturate(surfaceData.baseColor), 1.2) * 1.3, grey);
#ifdef _MATERIAL_FEATURE_SPECULAR_COLOR
        surfaceData.specularColor = lerp(surfaceData.specularColor, sky, sheen);
#else
        surfaceData.specularColor = lerp(lerp(0.04 * (1 - 0.6 * grey), surfaceData.baseColor, metal), sky, sheen);
        surfaceData.baseColor *= 1 - 0.45 * metal; // and what they throw about at random is as good as pale paint: a pure mirror under a shut out sky made a silver flank the darkest part of the fish
        surfaceData.metallic = 0;
#endif
        surfaceData.baseColor *= 1 - mirror; // not by the glints: when the sun is low the sky overhead is dimmer than the skin, and they lay on it like mould
        surfaceData.materialFeatures = (surfaceData.materialFeatures & ~MATERIALFEATUREFLAGS_LIT_IRIDESCENCE) | MATERIALFEATUREFLAGS_LIT_SPECULAR_COLOR;
        GetBuiltinData(input, V, posInput, surfaceData, 1, surfaceData.normalWS, 0, builtinData); // the sky's light is by then multiplied by the old colour
    }
#endif
#endif
}
