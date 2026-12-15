#include "Assets/Shaders/Fire.hlsl"

#ifdef _CHARRED
// x: burnt 0..1, y: glow 0..1, z: own offset into the noise, w: 1 for the loose coals
float4 _Burn;
#endif
#ifdef _ROASTED
// Per flank: x wet, y cooked through, z browned. Low and High: corners of the mesh.
float4 _Left, _Right, _Low, _High;
#endif
#ifdef _BROTH
// Broth: colour, and how far it hides the bottom. Boil: x 0 still to 1 rolling, y oil, z how far it was stirred round.
float4 _Broth, _Boil;

// Bubbles that swell and burst, one to a cell. xy: slope of the skin, z: cover.
float3 Bubbles(float2 p, float size, float share, float pace)
{
    float3 sum = 0;
    float2 home = floor(p / size);
    for (int y = -1; y <= 1; y++)
        for (int x = -1; x <= 1; x++)
        {
            float2 cell = home + float2(x, y);
            float3 r = frac(sin(float3(dot(cell, float2(127.1, 311.7)), dot(cell, float2(269.5, 183.3)), dot(cell, float2(419.2, 371.9)))) * 43758.5);
            float life = _FireTime * pace * (0.7 + 0.6 * r.z) + r.x * 7;
            // Each time somewhere else in its cell.
            float2 again = frac(sin(float2(floor(life) * 12.9 + r.x * 78, floor(life) * 39.3 + r.y * 11)) * 4375.5);
            if (frac(again.x * 7 + r.y) > share) continue;
            float t = frac(life), wide = size * (0.16 + 0.3 * again.y) * sqrt(t) * step(t, 0.93);
            float2 off = p - (cell + 0.25 + 0.5 * again) * size;
            float d = length(off) / max(wide, 1e-5);
            if (d < 1) sum = float3(off / max(wide, 1e-5) * (0.35 + 1.1 * d * d), 1);
        }
    return sum;
}
#endif

void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
    LitSurface(input, V, posInput, surfaceData, builtinData);
#if (SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD) && (defined(_CHARRED) || defined(_ROASTED))
    float3 p = TransformWorldToObject(posInput.positionWS);
    float3 up = TransformWorldToObjectDir(float3(0, 1, 0));
    float3 side = normalize(TransformWorldToObjectDir(input.tangentToWorld[2]));
#endif

#if defined(_CHARRED) && (SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD)
    float3 q = p + _Burn.z;
    float broad = Grain(q * 1.3), fine = Grain(q * 6.1) * 0.6 + Grain(q * 13) * 0.4;
    float black = smoothstep(0, 0.22, _Burn.x * 2.6 - broad * 0.9 - fine * 0.25);
    // Char splits into small blocks; the fire shows in the gaps.
    float3 cell = q * float3(34, 15, 34) + (Grain(q * 3.7) - 0.5) * 5;
    float3 gap = abs(frac(cell) - 0.5) * 2;
    float crack = smoothstep(0.72, 1, max(gap.x * 0.96, max(gap.y, gap.z * 0.96)) + fine * 0.22 - 0.1);
    float ash = smoothstep(0.35, 0.85, _Burn.x + fine * 0.5 - 0.25) * saturate(dot(side, up) * 0.6 + 0.55) * (0.35 + 0.65 * fine);
    float3 coal = lerp(float3(0.014, 0.012, 0.011), float3(0.33, 0.31, 0.29), ash * 0.75 * (1 - crack));
    surfaceData.baseColor = lerp(surfaceData.baseColor, coal, black);
    surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, 0.16, black);
    surfaceData.ambientOcclusion *= 1 - 0.5 * crack * black;
    float breath = 0.55 + 0.9 * Grain(q * 1.1 + float3(0, -_FireTime * 0.07, _FireTime * 0.05));
    float below = saturate(0.75 - dot(side, up) * 0.45);
    float heat = black * _Burn.y * breath * below * (crack * 1.1 + 0.42 * smoothstep(0.35, 0.8, fine));
    // Small lumps glow as a whole, deepest between their neighbours, under a skin of ash.
    heat = lerp(heat, _Burn.y * breath * (0.12 + 0.75 * smoothstep(0.2, 1.1, fine * 0.8 + 0.4 - dot(side, up) * 0.55)), _Burn.w);
    builtinData.emissiveColor += Glow(heat * 0.8) * Shown(5000 * heat) * 1.6 / GetCurrentExposureMultiplier();
#endif

#if defined(_BROTH) && (SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD)
    float2 at = TransformWorldToObject(posInput.positionWS).xz;
    float far = length(at), s, c;
    sincos(_Boil.z, s, c);
    float2 q = mul(float2x2(c, -s, s, c), at);
    float roll = Grain(float3(q * 0.9, _FireTime * 0.09)), small = Grain(float3(q * 3.1, _FireTime * 0.13));
    // Simmering starts in a ring along the wall; a rolling boil breaks everywhere.
    float share = saturate(_Boil.x * 1.25 - 0.5 * (1 - smoothstep(0.35, 0.95, far)) * (1 - _Boil.x) - 0.06);
    float3 big = Bubbles(q, 0.34, share * 0.75, 1.5), fine = Bubbles(q + 5.3, 0.11, share, 2.3);
    float3 skin = big.z > 0 ? big : fine;
    float froth = smoothstep(0.62, 0.95, far * 0.75 + small * 0.45) * smoothstep(0.12, 0.7, _Boil.x) * _Broth.a;
    // Clear water shows the brass below it, darker with depth.
    float3 deep = lerp(float3(0.34, 0.19, 0.09) * (0.55 + 0.35 * roll), _Broth.rgb * (0.8 + 0.4 * roll), _Broth.a);
    float eyes = smoothstep(0.60, 0.66, Grain(float3(q * 5.2, 3.7 + _FireTime * 0.02))) * _Boil.y * (1 - skin.z);
    deep = lerp(deep, deep * float3(1.5, 1.25, 0.7), eyes * 0.6);
    deep = lerp(deep, deep * 0.6 + 0.16, skin.z * 0.35);
    surfaceData.baseColor = lerp(deep, deep * 0.45 + float3(0.42, 0.38, 0.31), froth * 0.6);
    surfaceData.perceptualSmoothness = lerp(0.95, 0.7, froth);
    surfaceData.metallic = 0;
    float e = 0.03, w = 0.15 + _Boil.x * 1.3;
    float2 wave = float2(Grain(float3((q + float2(e, 0)) * 1.7, _FireTime * 0.3)), Grain(float3((q + float2(0, e)) * 1.7, _FireTime * 0.3))) - Grain(float3(q * 1.7, _FireTime * 0.3));
    float2 slope = mul(transpose(float2x2(c, -s, s, c)), skin.z > 0 ? skin.xy : -wave * w);
    surfaceData.normalWS = normalize(TransformObjectToWorldDir(float3(1, 0, 0)) * slope.x + TransformObjectToWorldDir(float3(0, 1, 0)) + TransformObjectToWorldDir(float3(0, 0, 1)) * slope.y);
#endif

#if defined(_ROASTED) && (SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD)
    float3 at = (p - _Low.xyz) / (_High.xyz - _Low.xyz);
    float high = at.y * 2 - 1, mottle = Grain(p * _Low.w * 5), speck = Grain(p * _Low.w * 17);
    float3 flank = lerp(_Left.xyz, _Right.xyz, smoothstep(-0.25, 0.25, side.x + (mottle - 0.5) * 0.3));

    // A trout: olive back with dark spots, a rose band, pale belly.
    float3 skin = lerp(float3(0.50, 0.46, 0.38), float3(0.34, 0.34, 0.29), smoothstep(-0.65, -0.1, high));
    skin = lerp(skin, float3(0.40, 0.19, 0.16), exp(-pow((high - 0.02) / 0.13, 2)) * 0.6);
    skin = lerp(skin, float3(0.085, 0.09, 0.045), smoothstep(0.05, 0.5, high + (mottle - 0.5) * 0.3));
    skin *= 1 - 0.8 * smoothstep(0.60, 0.66, speck) * smoothstep(-0.15, 0.25, high);

    // Cooking turns the skin dull and creamy, then gold from the thin parts inwards, then black in spots that join up.
    float3 done = lerp(skin, dot(skin, 0.33) * 0.8 + float3(0.24, 0.185, 0.105), 0.8);
    float thin = saturate(abs(high) - 0.55) * 1.1 + saturate(abs(at.z * 2 - 1) - 0.65) * 1.4;
    float brown = flank.z * (0.62 + 0.75 * mottle) + flank.z * thin * 0.5;
    float3 colour = lerp(skin, done, saturate(flank.y * 1.5));
    colour = lerp(colour, float3(0.36, 0.165, 0.045), smoothstep(0.15, 0.95, brown) * 0.85);
    colour = lerp(colour, float3(0.13, 0.045, 0.014), smoothstep(0.85, 1.5, brown + (speck - 0.5) * 0.45) * 0.85);
    float black = smoothstep(1.35, 2.0, brown + (speck - 0.5) * 1.1);
    surfaceData.baseColor = lerp(colour, float3(0.012, 0.010, 0.009), black);
    float oil = smoothstep(0.2, 0.9, brown) * (0.35 + 0.65 * mottle);
    surfaceData.perceptualSmoothness = lerp(lerp(0.4, 0.82, saturate(flank.x * 1.3 - 0.3)), 0.72, oil) * (1 - 0.8 * black);
    surfaceData.metallic = 0;

    // Scales first, blisters later.
    float e = 0.02, rough = lerp(0.10, 0.5, saturate(brown));
    float3 s = p * _Low.w * 9;
    float3 slope = float3(Grain(s + float3(e, 0, 0)), Grain(s + float3(0, e, 0)), Grain(s + float3(0, 0, e))) - Grain(s);
    surfaceData.normalWS = normalize(surfaceData.normalWS - TransformObjectToWorldDir(slope, false) * rough * 3 / max(length(TransformObjectToWorldDir(float3(0, 0, 1), false)), 1e-4));
#endif
}
