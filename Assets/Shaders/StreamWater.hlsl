#include "Assets/Shaders/Rings.hlsl"

TEXTURE2D(_StreamNoise); // xy: slope of ripples, z: their height, w: foam, dense where it holds longest
SAMPLER(sampler_StreamNoise);
float4 _Brook; // x: how much water comes down, 1 on a dry day; y: seconds

// The pattern is carried along by the current. Two copies take turns, so that it never shears for long.
float4 Carried(float2 uv, float2 way, float scale, float time, float life)
{
    float a = frac(time / life), b = frac(time / life + 0.5);
    float4 one = SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, (uv - way * (a - 0.5) * life) * scale + floor(time / life) * float2(0.37, 0.61));
    float4 two = SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, (uv - way * (b - 0.5) * life) * scale + floor(time / life + 0.5) * float2(0.71, 0.23) + 0.5);
    return lerp(one, two, abs(a * 2 - 1));
}

// Uv0: metres across and along the stream. Vertex colour red: speed / 5, green: broken water, blue: how round the flow turns (pool), alpha: where the sheet begins and ends.
void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
    LitSurface(input, V, posInput, surfaceData, builtinData);
    float3 p = GetAbsolutePositionWS(posInput.positionWS), n = normalize(input.tangentToWorld[2]);
    float3 along = normalize(input.tangentToWorld[0].xyz), aside = normalize(cross(n, along));
    float speed = input.color.r * 5, broken = input.color.g * lerp(0.75, 1.15, saturate(_Brook.x - 0.6)), time = _Brook.y, away = length(posInput.positionWS);
    float2 uv = input.texCoord0.xy, way = float2(0, speed);

    // In the pool the water runs outwards from the fall, so there the pattern lies on the map instead of along the stream.
    bool pool = input.color.b > 0.5;
    if (pool) { uv = p.xz; way = along.xz * speed; aside = float3(1, 0, 0); along = float3(0, 0, 1); }

    // Ripples lie across quick water and everywhere on slow.
    float quick = saturate(speed / 2.2);
    float2 drawn = float2(1, pool ? 1 : lerp(1, 0.55, quick));
    float4 big = Carried(uv * drawn, way * drawn, 0.21, time, 2.6), small = Carried(uv.yx * drawn.yx + 3.1, way.yx * drawn.yx, 0.62, time, 1.3);
    float rough = lerp(0.1, 0.55, quick) + 0.5 * broken, calm = 1 / (1 + away * 0.018);
    float2 slope = (big.xy - 0.5) * 1.5 + (small.yx - 0.5) * 1.1;
    slope *= rough * calm;
    float3 rings = 0;
    Rings_float(p, rings);
#ifdef WARM
    rings += WarmRings(p);
#endif
    float3 normal = normalize(n - aside * slope.x - along * slope.y - rings * 0.6);

#if SHADERPASS == SHADERPASS_FORWARD || SHADERPASS == SHADERPASS_TRANSPARENT_DEPTH_PREPASS
    surfaceData.normalWS = normal;
    surfaceData.metallic = 0;
    surfaceData.ambientOcclusion = 1;
    surfaceData.specularOcclusion = 1;
    surfaceData.perceptualSmoothness = lerp(0.95, 0.86, saturate(away / 60));
#endif
#if SHADERPASS == SHADERPASS_FORWARD
    // What lies under it, bent by the ripples.
    float own = posInput.linearDepth, under = LinearEyeDepth(LoadCameraDepth(posInput.positionSS), _ZBufferParams);
    float through = max(0, under - own);
    float2 bent = posInput.positionNDC + mul((float3x3)UNITY_MATRIX_V, normal - n).xy * float2(1, 1) * 0.35 * saturate(through * 2) / max(own, 1.2);
#ifdef WARM
    bent = min(bent, 1 - _ScreenSize.zw); // beyond the last pixel there is no depth, and the water would look bottomless
#endif
    float there = LinearEyeDepth(LoadCameraDepth(saturate(bent) * _ScreenSize.xy), _ZBufferParams) - own;
    if (there < 0.02) { bent = posInput.positionNDC; there = through; }
    float ray = length(posInput.positionWS) / max(own, 0.01), path = there * ray, deep = path * max(V.y, 0.05);
    float3 bed = SampleCameraColor(bent, 0);

    // Light drawn together by the ripples dances on a shallow bed.
    float2 light = (p.xz - V.xz * path) * 0.33;
    float a = SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, light + time * 0.031).z, b = SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, light * 1.3 - time * float2(0.027, -0.034)).z;
    float net = pow(saturate(1 - abs(a - b) * 5), 3);
    bed *= 1 + (net * 1.1 - 0.25) * saturate(deep * 6) * exp(-deep * 1.2) * (1 - broken) * calm;

    float3 clear = exp(-path * float3(0.62, 0.2, 0.24)), depths = float3(0.012, 0.045, 0.042);
#ifdef WARM
    path = pool ? min(path + 0.25, 3) : min(path, 0.1); // over the lip there is nothing close behind the film
    clear = exp(-path * float3(0.95, 0.17, 0.17)); depths = float3(0.022, 0.16, 0.19); // fine silica in it scatters blue
#endif

    // Foam: strings and patches torn from what breaks, and a thin seam where quick water meets a stone.
    float2 pulled = float2(1, pool ? 1 : lerp(0.7, 0.38, quick)); // quick water draws its foam out into strings
    float seam = smoothstep(0.16, 0.02, deep) * saturate(speed * 0.7 - 0.25);
    float white = broken + seam * 0.55;
    float foam = 0;
    UNITY_BRANCH if (white > 0.02)
    {
        float foamy = Carried(uv * pulled, way * pulled, 0.33, time, 2.1).w * 0.6 + Carried(uv.yx * pulled.yx + 5.3, way.yx * pulled.yx, lerp(0.9, 0.6, quick), time, 1.1).w * 0.4;
        foam = smoothstep(1 - white, 1.28 - white * 0.8, foamy + 0.1 * white) * saturate(white * 4);
    }
    foam = saturate(foam * lerp(1, 0.55 + 0.6 * big.z, quick) + 0.12 * broken * broken); // air under the surface

    float edge = smoothstep(0, 0.035, deep) * input.color.a;
    float fresnel = 0.02 + 0.98 * pow(1 - saturate(dot(normal, V)), 5);
    surfaceData.baseColor = lerp(depths * (1 - clear), 0.82, foam);
    surfaceData.specularOcclusion = 1 - foam * 0.8;
    surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, 0.35, foam);
    surfaceData.normalWS = normalize(lerp(normal, float3(0, 1, 0), foam * 0.4));
    GetBuiltinData(input, V, posInput, surfaceData, 1, surfaceData.normalWS, 0, builtinData);
    // The picture behind is already exposed.
    builtinData.emissiveColor = bed * clear * (1 - foam) * (1 - fresnel) * GetInverseCurrentExposureMultiplier();
    builtinData.opacity = edge;
#endif
}
