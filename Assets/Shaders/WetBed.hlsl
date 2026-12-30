#include "Assets/Shaders/Rain.hlsl"
#include "Assets/Shaders/SkyShare.hlsl"
#include "Assets/Shaders/Spray.hlsl"
#include "Assets/Shaders/LightNet.hlsl"

TEXTURE2D(_StreamNoise);
SAMPLER(sampler_StreamNoise);
float4 _SunWay; // set by Campfire.cs

// Gravel and stones of the stream. Vertex colour green: how far the gravel has thinned out towards the meadow, blue: up to a half how wet, from there how deep under water (1: half a metre), alpha: how much moss grows, and under water how much silt settles.
void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
    LitSurface(input, V, posInput, surfaceData, builtinData);
    // Not with the sampler of the colour: a pass that reads no colour has none (Metal).
    // Towards the meadow the grit goes first, then stone after stone, whole: cut from pixel to pixel by their brightness they lay in the grass like torn paper.
    UNITY_BRANCH if (input.color.g > 0.004)
    {
        float2 at = GetAbsolutePositionWS(posInput.positionWS).xz;
        float stays = SAMPLE_TEXTURE2D(_HeightMap, sampler_StreamNoise, input.texCoord0.xy * _BaseColorMap_ST.xy + _BaseColorMap_ST.zw).r * 0.7 + SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, at * 0.23).z * 0.4;
        clip(stays - lerp(1.08, 1.8, smoothstep(0.97, 0.9, input.tangentToWorld[2].y)) * input.color.g); // on a slope its last pebbles stood off the turf as slivers
    }
#if SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD
    float3 p = GetAbsolutePositionWS(posInput.positionWS);
    // Gravel (StreamBuilder marks it by its thickness): red as above, green how much sky reaches a place, blue how high it lies. As dark as the same pebbles at the lake (Ground.hlsl) and shaded in its gaps: without either the banks were a printed sheet, six times as bright as the turf, wet or dry.
    bool gravel = _Thickness < 0.9;
    float3 lay = float3(0, 1, 0);
    UNITY_BRANCH if (gravel) lay = SAMPLE_TEXTURE2D(_HeightMap, sampler_BaseColorMap, input.texCoord0.xy * _BaseColorMap_ST.xy + _BaseColorMap_ST.zw).rgb;
    float grey = dot(surfaceData.baseColor, 0.333);
    surfaceData.baseColor *= input.color.r * 2 * lerp(1, 0.42, input.color.g) * (gravel ? 0.72 : 1); // red: brighter and darker stones, 0.5 as scanned; the last pale ones lay on the darker ground like chips of paper
    // Moss in cushions of every size, whatever the triangles are like.
    float2 lie = p.xz + p.y * float2(0.6, -0.5);
    float cushions = SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, lie * 0.29).z * 0.6 + SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, lie.yx * 1.7).z * 0.4;
    float wet = smoothstep(0, 0.5, input.color.b), under = saturate(input.color.b * 2 - 1);
    float moss = input.color.a * (under > 0 ? 0 : 1) * smoothstep(0.42, 0.58, cushions) * saturate(1.5 - grey * 2.6); // in the gaps and on the dark ones; a coat over all of them looked dyed
    moss *= smoothstep(0.07, -0.07, lay.b - 0.4 * moss); // between pebbles it fills the gaps from below and leaves their tops grey; boulders have no height
    Overgrow(moss, 0.4, saturate(grey * 3), surfaceData);
    float rain = Wet(p);
    surfaceData.baseColor = max(0, lerp(dot(surfaceData.baseColor, 0.333).xxx, surfaceData.baseColor, 1 + 0.5 * rain * (1 - wet))) * lerp(1, Porous(surfaceData.baseColor), rain * (1 - wet));
    surfaceData.materialFeatures |= MATERIALFEATUREFLAGS_LIT_SPECULAR_COLOR; surfaceData.specularColor = Sheen(rain * (1 - under) * ByDay() * (gravel ? 1 : 0.4), surfaceData.normalWS, -posInput.positionWS, 0, _SunWay.xz);
    // Stone is wet once: what the brook has soaked grows no darker in the rain (pebbles were black by it), and the palest pebble lies there pale, not white.
    surfaceData.baseColor *= lerp(1, gravel ? Porous(surfaceData.baseColor * 1.5) : 0.45, rain * (1 - wet)); // loose stones in the camp and on the shore were the palest thing in the rain
    float dark = gravel ? 1 - smoothstep(0.02, 0.12, dot(surfaceData.baseColor, 0.333)) : 0; // and what is dark already hardly darkens: such pebbles were lumps of pitch
    Soak(rain, max(surfaceData.normalWS.y, 0.4), (1 - Drenched(wet, 1 - saturate(grey * 2))) * (1 - 0.8 * dark), surfaceData.baseColor, surfaceData.perceptualSmoothness, gravel ? 0.6 : 0.75);
    float film = Film(rain, surfaceData.normalWS, -posInput.positionWS, surfaceData.perceptualSmoothness);
    Drench(wet * (1 - 0.5 * rain * dark), 1 - saturate(grey * 2), surfaceData);
    surfaceData.specularOcclusion = lerp(1, 0.4, max(wet, rain)) * film * lay.g; // rain wets it as the brook does: with all of the sky in it the shingle along the grass was white as paper beside the dark bank
    surfaceData.ambientOcclusion *= lay.g; // pebbles shade each other from the sky: soaked gravel in the shade of the wall shone lilac
    // Pebbles do not lie on a bank steeper than they roll: there single stones stick in dark earth, laid on from the side. As gravel it was wallpaper, drawn out into streaks.
    float3 lean = normalize(input.tangentToWorld[2]);
    float bare = 0;
    UNITY_BRANCH if (gravel)
    {
        bare = smoothstep(0.9, 0.78, lean.y + (cushions - 0.5) * 0.3); // not by the triangles' own lean: that drew straight seams across the bank
        // But a short steep face between two flat ones has their even normals, and there the pebbles were drawn out into splinters.
        float3 face = normalize(cross(ddx(posInput.positionWS), ddy(posInput.positionWS)));
        bare = max(bare, smoothstep(0.75, 0.6, abs(face.y) + (cushions - 0.5) * 0.3));
        float by = smoothstep(0.35, 0.65, abs(lean.x) / (abs(lean.x) + abs(lean.z) + 1e-4));
        float2 one = float2(p.x, p.y * 1.1) / 2.6 * _BaseColorMap_ST.xy, two = float2(p.z, p.y * 1.1) / 2.6 * _BaseColorMap_ST.xy + 0.37;
        float4 onX = ddx(float4(one, two)), onY = ddy(float4(one, two));
        UNITY_BRANCH if (bare > 0)
        {
            float3 stone = lerp(SAMPLE_TEXTURE2D_GRAD(_BaseColorMap, sampler_BaseColorMap, one, onX.xy, onY.xy).rgb, SAMPLE_TEXTURE2D_GRAD(_BaseColorMap, sampler_BaseColorMap, two, onX.zw, onY.zw).rgb, by);
            float high = lerp(SAMPLE_TEXTURE2D_GRAD(_HeightMap, sampler_BaseColorMap, one, onX.xy, onY.xy).b, SAMPLE_TEXTURE2D_GRAD(_HeightMap, sampler_BaseColorMap, two, onX.zw, onY.zw).b, by);
            float3 u = UnpackNormalMapRGorAG(SAMPLE_TEXTURE2D_GRAD(_NormalMap, sampler_NormalMap, one, onX.xy, onY.xy), 1), v = UnpackNormalMapRGorAG(SAMPLE_TEXTURE2D_GRAD(_NormalMap, sampler_NormalMap, two, onX.zw, onY.zw), 1);
            float3 relief = lerp(float3(u.x, u.y, 0), float3(0, v.y, v.x), by);
            float sticks = smoothstep(0.4, 0.5, high + (cushions - 0.5) * 0.8);
            float3 earth = lerp(float3(0.03, 0.023, 0.015), float3(0.026, 0.034, 0.01), smoothstep(0.5, 0.62, cushions)) * (0.3 + 1.4 * high);
            surfaceData.baseColor = lerp(surfaceData.baseColor, lerp(earth, stone * 0.6 * (0.3 + high), sticks) * saturate(input.color.r * 2.4) * lerp(1, 0.6, wet), bare);
            surfaceData.normalWS = normalize(lerp(surfaceData.normalWS, lean + relief, bare));
            surfaceData.ambientOcclusion = lerp(surfaceData.ambientOcclusion, 0.25 + 0.75 * high, bare);
            surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, lerp(0.1, 0.5, wet), bare);
        }
    }
    // Under water no film of it shines or swallows light a second time. Where the current slackens silt fills the gaps, then covers the smaller stones.
    UNITY_BRANCH if (under > 0)
    {
        surfaceData.baseColor *= lerp(1, 1.15, under);
        // Brown algae coat what is always wet: bare, a dark block under water was a black hole that mirrored the sky.
        surfaceData.baseColor = lerp(surfaceData.baseColor, float3(0.12, 0.1, 0.062) * (0.55 + 0.9 * cushions), smoothstep(0.09, 0.02, dot(surfaceData.baseColor, 0.333)) * 0.8 * saturate(under * 4));
        // A bank cut steep is coated too, its stones as well as its earth, and mud leans against its foot: bare, at dusk it was a black band with white pebbles, cut off from the bed as with a knife.
        surfaceData.baseColor = lerp(surfaceData.baseColor, float3(0.12, 0.1, 0.062) * (0.55 + 0.9 * cushions), 0.55 * bare * saturate(under * 4));
        surfaceData.ambientOcclusion = lerp(surfaceData.ambientOcclusion, 1, 0.6 * bare * saturate(under * 4));
        surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, 0.1, saturate(under * 6));
        // It rises between the pebbles and their tops stay out the longest: laid on stones and gaps alike it ended in the brook like a sheet of paper, along a line of the mesh.
        float drift = SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, lie.yx * 0.37 + 0.4).z - 0.5 + (cushions - 0.5) * 0.8;
        // Where red is brighter than any stone it is pale sand and fine gravel (StreamBuilder.Sand): the same pebbles, a quarter as large.
        float sand = gravel ? smoothstep(0.64, 0.92, input.color.r) * input.color.a : 0;
        float silt = smoothstep(-0.1, 0.16, input.color.a * 1.15 - 0.3 + 0.35 * sand + drift * 1.5 - lay.b) * under * (1 - 0.6 * bare); // little settles on a steep side
        float3 settled = float3(0.17, 0.145, 0.1) * (0.6 + 0.8 * cushions);
        float2 fine = input.texCoord0.xy * _BaseColorMap_ST.xy * 4, fineX = ddx(fine), fineY = ddy(fine);
        UNITY_BRANCH if (sand > 0) settled = lerp(settled, float3(0.42, 0.335, 0.21) * (0.45 + 1.5 * dot(SAMPLE_TEXTURE2D_GRAD(_BaseColorMap, sampler_BaseColorMap, fine, fineX, fineY).rgb, 0.333) + 0.2 * cushions), sand);
        surfaceData.baseColor = lerp(surfaceData.baseColor, settled, silt * lerp(0.85, 0.95, sand));
        surfaceData.normalWS = normalize(lerp(surfaceData.normalWS, normalize(input.tangentToWorld[2]), silt * 0.8));
    }
    GetBuiltinData(input, V, posInput, surfaceData, 1, surfaceData.normalWS, 0, builtinData);
    builtinData.bakeDiffuseLighting *= BlueHour() * OpenNight(1.1);
#endif
}
