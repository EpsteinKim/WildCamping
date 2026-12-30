#define GetSurfaceAndBuiltinData DrySurface
#define NO_HOLD
#include "Assets/Shaders/Rock.hlsl"
#undef GetSurfaceAndBuiltinData
#include "Assets/Shaders/Spray.hlsl"
#include "Assets/Shaders/SkyShare.hlsl"

TEXTURE2D(_Speck);

float4 _FallFoot, _FallRight, _FallFace, _FallSun, _FallShade; // see Fall.shader

// The mountain's rock where the fall keeps it wet. Vertex colour as in Rock.hlsl, and blue: how wet, alpha: how much moss grows. A trace of red: the skin of Tools/make_fall_wall.py, whose picture (_NormalMapOS) holds its chipped edges and cracks, and in alpha the tone.
void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
#if SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD
    float3 bare_ = SafeNormalize(input.tangentToWorld[2]);
    UNITY_BRANCH if (input.color.r > 0.002) // not isFrontFace: HDRP leaves that false where a material shows one side only
    {
        float4 own = SAMPLE_TEXTURE2D(_NormalMapOS, s_linear_clamp_sampler, input.texCoord0.xy);
        // On a floor or a roof the picture, laid on from the front, is drawn out into stripes. Its red is the right of one who looks at the fall, which is Brook.Right the other way round.
        float upright = smoothstep(0.92, 0.65, abs(input.tangentToWorld[2].y));
        input.tangentToWorld[2] = SafeNormalize(lerp(bare_, mul(own.xyz * 2 - 1, float3x3(-_FallRight.xyz, float3(0, 1, 0), _FallFace.xyz)), upright));
        input.color.g = lerp(input.color.g, own.a, upright);
    }
    input.color.r = 0;
#endif
    DrySurface(input, V, posInput, surfaceData, builtinData);
#if SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD
    float3 p = GetAbsolutePositionWS(posInput.positionWS);
    float away = distance(p, _WorldSpaceCameraPos), fine = saturate((30 - away) / 15), far = smoothstep(80, 300, away); // as Ground.hlsl
    // White water in front of it throws light back into the hollow.
    // Of the valley's grey stone: with all of the mountain's red it looked purple under the sky.
    surfaceData.baseColor = lerp(Grey(surfaceData.baseColor) * float3(1.03, 1, 0.95), surfaceData.baseColor, lerp(0.25, 0.8, far)) * 1.25;
    float g0 = saturate(Grey(surfaceData.baseColor) / 0.24); // the grain breaks up the rim of the shade
    // Pale crust and dark bed, each as large as a hand, made it flicker like snow on earth.
    surfaceData.baseColor = lerp(float3(0.118, 0.112, 0.104), surfaceData.baseColor, lerp(0.42, 1, far)) // from afar these are the cracks and ledges of the mountain (Crag)
        * lerp(lerp(0.3, 1.4, smoothstep(0.1, 0.9, input.color.g + (g0 - 0.5) * 0.35)), 1, far); // the joints between the blocks stay dark, or in the shade the wall is one smooth face
    surfaceData.ambientOcclusion = lerp(surfaceData.ambientOcclusion, 1, 0.5);
    // Water runs down in streaks, and moss keeps beside them.
    float3 n = normalize(input.tangentToWorld[2]);
    float streak = lerp(Cloud(float2((p.x + p.z * 0.8) / 23, p.y / 190)).r, Cloud(p.xz / 9).r, smoothstep(0.4, 0.75, n.y)), patch = Cloud(p.xz / 31 + p.y / 27).g * 0.55 + Cloud(float2(p.x + p.z * 0.8, p.y) / 5.3).r * 0.45;
    float4 g = float4(0, 0, 0, 1);
    UNITY_BRANCH if (fine > 0) g = lerp(g, Speck(_Speck, 0.9, p, ddx(posInput.positionWS), ddy(posInput.positionWS), n), fine);
    // Grain on the flat faces for one who stands before them: the mountain's own pictures are four metres wide and leave them bare.
    float near_ = saturate((24 - away) / 10);
    UNITY_BRANCH if (near_ > 0)
    {
        float4 s = Grain(_CliffN, _CliffM, 1.3, p, ddx(posInput.positionWS), ddy(posInput.positionWS), n);
        surfaceData.normalWS = normalize(surfaceData.normalWS - 0.7 * near_ * (s.xyz - surfaceData.normalWS * dot(surfaceData.normalWS, s.xyz)));
        surfaceData.baseColor *= 1 + (s.w - 0.5) * 0.6 * near_;
    }
    // Cushions lie on what looks up and in the corners; sheer rock stays bare.
    float seat = max(smoothstep(0.12, 0.6, n.y * 0.5 + surfaceData.normalWS.y * 0.5 + (g.w - 1) * 0.15), smoothstep(0.4, 0.15, input.color.g) * 0.7);
    // It is no carpet: worn off edges and in patches as wide as a stride, thick and yellow here, thin and brown there.
    float gap = Cloud(p.xz / 3.1 + p.y / 4.7).g, age = Cloud(p.zx / 7.3 + p.y / 9).r;
    float bare = smoothstep(0.55, 0.95, input.color.g + (gap - 0.5) * 0.7 + (g.w - 1) * 0.3) + smoothstep(0.44, 0.76, gap + (g.w - 1) * 0.5) * 0.9;
    // Towards its edge it thins out into single cushions of a hand's breadth: by the wide patches alone it ended as if cut with scissors. Where no water reaches there is little of it.
    float tuft = smoothstep(0.2, 0.8, Cloud(float2(p.x + p.z * 0.8, p.y * 1.3) / 1.1).b * 0.65 + Cloud(float2(p.y * 1.3, p.x - p.z * 0.8) / 2.7).b * 0.35);
    float moss = Overgrow(input.color.a * lerp(0.15, 0.95, seat) * (1 - 0.8 * saturate(bare)) * lerp(0.6, 1.15, saturate(input.color.b * 1.6)), streak + (g.w - 1) * 1.7, patch, surfaceData, tuft), rain = Wet(p) * saturate(0.95 + 0.8 * n.y), wet = max(input.color.b, rain * 0.75) * (1 - 0.7 * moss) * (1 - 0.6 * far); // moss drinks the film up and does not shine
    // Up on the brow it goes under the grass at a flat slant: there turf has crept over it by two feet or so, in tongues, or it ended as if cut with scissors. Not down at the ledge, where people walk.
    UNITY_BRANCH if (_GroundPlace.z > 0 && far < 1 && n.y > 0.3 && p.y > _FallFoot.y + 8)
    {
        float turf = smoothstep(0.6, 0.15, p.y - Land(p.xz) + (tuft - 0.5) * 0.5 + (gap - 0.5) * 0.4) * smoothstep(0.3, 0.6, n.y) * (1 - far);
        surfaceData.baseColor = lerp(surfaceData.baseColor, lerp(float3(0.036, 0.043, 0.01), float3(0.07, 0.087, 0.023), patch), turf * 0.95);
        surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, 0.25, turf);
        moss = max(moss, turf);
    }
    surfaceData.baseColor = lerp(surfaceData.baseColor, surfaceData.baseColor * lerp(float3(0.8, 0.66, 0.6), float3(1.35, 1.2, 0.9), age * saturate(input.color.b * 1.6 + 0.25)), moss); // yellow green only where the water reaches it, brown where it dries
    // It stands in cushions with dark gaps, not as a coat of paint.
    float3 slope = g.xyz * (0.5 + 2 * moss);
    surfaceData.normalWS = normalize(surfaceData.normalWS - (slope - surfaceData.normalWS * dot(surfaceData.normalWS, slope)));
    surfaceData.baseColor *= lerp(lerp(1, g.w, 0.5), g.w * g.w * 0.8, moss);
    // Under a film of water the pale grains of the stone go dark with the rest.
    surfaceData.baseColor = lerp(surfaceData.baseColor, surfaceData.baseColor * 0.3 + float3(0.05, 0.046, 0.042), wet * 0.85);
    Drench(wet, streak, surfaceData);
    surfaceData.normalWS = normalize(lerp(surfaceData.normalWS, n, lerp(0.12 * (1 - moss) * (1 - far), 0.35, Drenched(wet, streak)))); // the film fills the grain of the stone and shines in broad calm patches: with all its relief the wet rock in the low sun was crumpled foil; smoothed whole it was polished bronze
    surfaceData.perceptualSmoothness = min(surfaceData.perceptualSmoothness, 0.6); // glossier, the broken rock looked molten in the evening sun
    // From the camp it is one with the mountain: as bright, and with the shape of its great pieces, not a smooth dark sign cut out of it.
    float moonlit = lerp(1, lerp(0.3, 1, SkyShare()), far); // by night as Ground.hlsl does with the mountain, or the wall stood pale in the dark
    // The small land's fall stands in its own dark hill, not in the pale mountain: brought up to that, it was a white fan.
    float grey = lerp(0.5, 1, smoothstep(10, 40, _FallFoot.y));
    // Close by the moss kept a full yellow green by moonlight, which no eye sees, and where the moon shone on it the wall stood white as plaster, three stops over the grass.
    // Most of that was the raised light of the sky on dry pale rock: it is brought down towards the wet rock beside the fall, which stays.
    float moonlight = pow(SkyShare(), 0.85);
    float3 dim = ByNight(surfaceData.baseColor);
    float3 dull = dim * pow(min(1, 0.045 / max(dot(dim, float3(0.21, 0.72, 0.07)), 0.001)), 1.2 * (1 - SkyShare()));
    surfaceData.baseColor = lerp(lerp(dull, ByNight(dull), moss) * moonlight, dim * lerp(1, float3(0.78, 1, 1.16), 1 - SkyShare()) * lerp(1.4, 2, ByDay()) * grey, far) * moonlit;
    surfaceData.normalWS = normalize(surfaceData.normalWS + 0.6 * far * n);
    // What stands or hangs over mirrors the valley and dark water, not the sky HDRP takes it for.
    surfaceData.perceptualSmoothness *= lerp(1, 0.35, smoothstep(0.1, -0.35, n.y));
    surfaceData.specularOcclusion = lerp(0.06, 0.13, smoothstep(0.1, 0.9, n.y)); // more of it drew every edge white, like frost, and every wet ledge blue
    GetBuiltinData(input, V, posInput, surfaceData, 1, surfaceData.normalWS, 0, builtinData);
    // What the fall, the mist and the sunlit side opposite throw back, which the light of the open sky does not know.
    // The valley floor before it lies in the sun even while the wall has none.
    // What hangs over sees only dark water and the ledge below it.
    builtinData.bakeDiffuseLighting *= lerp(0.45, 1, smoothstep(-0.7, 0.05, surfaceData.normalWS.y)) * lerp(1, 0.6, Wet(p)) * lerp(lerp(float3(0.86, 1, 1.09), 1, SkyShare()) / moonlight, SkyShare() / moonlit, far);
    builtinData.bakeDiffuseLighting = builtinData.bakeDiffuseLighting * 1.6 + surfaceData.baseColor * _FallSun.rgb * (0.13 + 0.13 * _FallShade.y + 0.12 * far);
    // One pixel of this rock that is no number, in the lake's mirror (Mirror.cs), is blurred over all of it: the whole shore burnt out white by night. By its bits: the Metal compiler may leave out isnan.
    if (AnyIsNaN(surfaceData.normalWS) || AnyIsInf(surfaceData.normalWS)) surfaceData.normalWS = bare_;
    if (AnyIsNaN(surfaceData.baseColor) || AnyIsInf(surfaceData.baseColor)) surfaceData.baseColor = 0.05;
    if (AnyIsNaN(builtinData.bakeDiffuseLighting) || AnyIsInf(builtinData.bakeDiffuseLighting)) builtinData.bakeDiffuseLighting = 0;
#endif
}
