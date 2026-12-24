#define GetSurfaceAndBuiltinData DrySurface
#define NO_HOLD
#include "Assets/Shaders/Rock.hlsl"
#undef GetSurfaceAndBuiltinData
#include "Assets/Shaders/Spray.hlsl"

// Relief of a scan from all sides, for rounded shapes: Stone.hlsl's Grain has no weight where all three planes face alike. Returns its slope, and its height in w.
float4 Relief(Texture2D normal, Texture2D mask, float tile, float3 p, float3 dx, float3 dy, float3 n)
{
    float3 w = pow(abs(n), 6);
    w /= w.x + w.y + w.z;
    float4 k = 0;
    for (int axis = 0; axis < 3; axis++)
    {
        UNITY_BRANCH if (w[axis] > 0.02)
        {
            float2 uv = Across(p, axis) / tile, ux = Across(dx, axis) / tile, uy = Across(dy, axis) / tile;
            k.xyz += w[axis] * Back(UnpackDerivativeNormalRGorAG(SAMPLE_TEXTURE2D_GRAD(normal, STONE_SAMPLER, uv, ux, uy), 1), axis);
            k.w += w[axis] * SAMPLE_TEXTURE2D_GRAD(mask, STONE_SAMPLER, uv, ux, uy).b;
        }
    }
    return k;
}

// The mountain's rock where warm water has laid its own stone on it. Vertex colour as in Rock.hlsl, and blue: how wet, alpha: how much mineral lies on it. Uv0 x: ochre, y: snow.
void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
    DrySurface(input, V, posInput, surfaceData, builtinData);
#if SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD
    float3 p = GetAbsolutePositionWS(posInput.positionWS), n = normalize(input.tangentToWorld[2]);
    float3 sx = ddx(posInput.positionWS), sy = ddy(posInput.positionWS);
    float away = length(posInput.positionWS), close = saturate(1.6 - away / 9);
    float4 wide = Cloud(p.xz / 9 + p.y / 5), fine = Cloud(p.zx / 2.3 + p.y / 1.7);
    float4 pits = Relief(_RockN, _RockM, 0.7, p, sx, sy, n), knobs = Relief(_CliffN, _CliffM, 1.9, p, sx, sy, n);

    // The crust starts in the hollows of the stone and grows over it.
    float grown = input.color.a * 1.5 - 0.25 + (wide.r - 0.5) * 0.9 + (0.5 - knobs.w) * 0.5 + (fine.g - 0.5) * 0.3, crust = smoothstep(0.2, 0.62, grown) * step(0.01, input.color.a);
    float3 pale = lerp(float3(0.46, 0.4, 0.31), float3(0.7, 0.66, 0.57), saturate(wide.g * 1.5 - 0.3 + (pits.w - 0.5) * 0.6));
    pale = lerp(pale, float3(0.36, 0.35, 0.32), saturate(wide.b * 2.2 - 1.2) * 0.6); // old crust weathers grey
    float rust = smoothstep(0.3, 0.75, input.texCoord0.x * 1.1 + (wide.a - 0.5) * 0.9 + (fine.r - 0.5) * 0.5) * step(0.01, input.texCoord0.x);
    // Laid down in films: fine ledges along the contours, close together where it is steep, each with its dark edge.
    float lines = p.y * 13 + (wide.r - 0.5) * 5 + (fine.b - 0.5) * 2.4, way = frac(lines), steep = saturate((1 - n.y) * 4);
    float fade = steep * saturate(1.2 - fwidth(p.y) * 30) * smoothstep(0.25, 0.65, fine.g + (wide.b - 0.5) * 0.8) * lerp(1, 0.45, input.color.b), ledge = smoothstep(0, 0.6, way) * smoothstep(1, 0.8, way);
    rust = saturate(rust * (0.55 + 0.9 * smoothstep(0.35, 0.7, fine.a + (pits.w - 0.5) * 0.8)) + (frac(floor(lines) * 0.618) - 0.6) * 0.5 * rust);
    float3 ochre = lerp(float3(0.17, 0.085, 0.035), float3(0.44, 0.27, 0.12), saturate(fine.b * 1.6 - 0.3));
    float3 stone = lerp(pale, ochre, rust * 0.85) * lerp(0.5, 1.12, saturate(pits.w * 0.8 + knobs.w * 0.55 - 0.1)) * lerp(1, 0.74 + 0.32 * ledge, fade);
    surfaceData.baseColor = lerp(lerp(surfaceData.baseColor, surfaceData.baseColor * float3(1.2, 0.85, 0.55), rust * 0.6), stone, crust);
    surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, 0.3, crust);
    float3 bumps = (pits.xyz * 0.9 + knobs.xyz * 0.7) * close + float3(0, 0.6, 0) * (smoothstep(0.72, 0.92, way) * smoothstep(1, 0.96, way) - 0.2) * fade;
    surfaceData.normalWS = normalize(lerp(surfaceData.normalWS, normalize(n - (bumps - n * dot(n, bumps))), crust * 0.85));
    surfaceData.ambientOcclusion = lerp(surfaceData.ambientOcclusion, saturate(0.6 + pits.w * 0.6), crust);

    // Wet stone goes dark; the pale crust less so.
    float wet = input.color.b;
    surfaceData.baseColor = lerp(surfaceData.baseColor, surfaceData.baseColor * 0.45 + 0.02, wet * 0.55 * (1 - crust));
    float3 dry = surfaceData.baseColor;
    Drench(wet, fine.a, surfaceData);
    surfaceData.baseColor = lerp(surfaceData.baseColor, dry * lerp(1, 0.55, wet), crust);

    // What is left of the winter, where the warmth does not reach.
    float white = smoothstep(0, 0.14, input.texCoord0.y * 1.1 + (wide.r - 0.5) * 0.9 + surfaceData.normalWS.y * 0.5 - 0.95 + Crumbs(_RockM, p.xz) * 0.25) * step(0.01, input.texCoord0.y);
    surfaceData.baseColor = lerp(surfaceData.baseColor, 0.82, white);
    surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, 0.3, white);
    surfaceData.normalWS = normalize(lerp(surfaceData.normalWS, n, white * 0.7));
    GetBuiltinData(input, V, posInput, surfaceData, 1, surfaceData.normalWS, 0, builtinData);
#endif
}
