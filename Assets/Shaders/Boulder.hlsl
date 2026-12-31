TEXTURE2D(_RockD); TEXTURE2D(_RockN); TEXTURE2D(_RockM); TEXTURE2D(_CliffD); TEXTURE2D(_CliffN); TEXTURE2D(_CliffM);
SAMPLER(sampler_RockN);
#define STONE_SAMPLER sampler_RockN
#include "Assets/Shaders/Stone.hlsl"
#include "Assets/Shaders/Rain.hlsl"
#include "Assets/Shaders/Among.hlsl"
#include "Assets/Shaders/Spray.hlsl"
#include "Assets/Shaders/LightNet.hlsl"
#include "Assets/Shaders/Lamp.hlsl"

float4 _SunLight, _SunWay, _Hearth; // set by Campfire.cs

// A loose stone of the valley. The scan gives its form, two pictures the ground has loaded anyway its grain, and where it lies gives the rest: soil at the foot, a dark band and
// a brown film at the water, moss on the shaded side, lichen where it is dry.
// Stones of the stream carry colours (StreamBuilder.Boulders): red how pale, green 0 (0.25 on the pale stones beside the paths, PlacesBuilder.Edge; 0.06 round the camp's fire, CampBuilder.Soot), blue up to a half how wet and from there how deep under water, alpha how much moss, and under water silt.
#if SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD
// All others carry white and learn here what grows beside them, once a point instead of once a pixel: red grass and needles, blue needles.
#define HAVE_MESH_MODIFICATION
AttributesMesh ApplyMeshModification(AttributesMesh input, float3 timeParameters)
{
    if (input.color.g > 0.5)
    {
        // What is no larger than a fist lies on trodden paths (GroundCover.cs), which the paint does not know: feet keep it as pale as they are. Weathered like the meadow beside it, it was a black hole there by night.
        float size = length(GetObjectToWorldMatrix()._m00_m10_m20);
        input.color.rb = Among(GetAbsolutePositionWS(TransformObjectToWorld(input.positionOS)).xz, 1) * smoothstep(0.15, 0.3, size);
    }
    return input;
}
#endif

void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
    LitSurface(input, V, posInput, surfaceData, builtinData);
#if SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD
    float3 p = GetAbsolutePositionWS(posInput.positionWS), n = normalize(input.tangentToWorld[2]), facing = surfaceData.normalWS, colour = surfaceData.baseColor;
    float away = distance(p, _WorldSpaceCameraPos), scan = Grey(colour);
    bool stream = input.color.g < 0.5, hearth = input.color.g > 0.03 && input.color.g < 0.1; // round the camp's fire
    // Seen near, the scan has some 2 px a centimetre: its blots are held back and the grain below carries the stone.
    colour = lerp(0.2 * float3(1.08, 1, 0.9), colour, 0.6) * 0.62;
    if (stream) facing = normalize(lerp(facing, n, 0.6)); // nor may its relief be as deep as on the small stone it was taken from: a boulder in the sun was hammered metal

    // In metres of the stone's own space, so that the grain stays on one that is carried.
    float4x4 to = GetWorldToObjectMatrix();
    float3x3 from = (float3x3)GetObjectToWorldMatrix();
    float3 size = float3(length(from._m00_m10_m20), length(from._m01_m11_m21), length(from._m02_m12_m22));
    float3 own = mul(to, float4(posInput.positionWS, 1)).xyz * size, ox = ddx(own), oy = ddy(own), lie = normalize(mul((float3x3)to, n) * size);
    float rough = saturate((60 - away) / 30), grain = saturate((7 - away) / 4), height = 0.5;
    UNITY_BRANCH if (rough > 0)
    {
        float4 g = Speck(_RockN, 1.5, own, ox, oy, lie);
        float3 slope = g.xyz * rough;
        colour *= lerp(1, g.w, rough);
        height = lerp(0.5, saturate(g.w * 0.5), rough);
        UNITY_BRANCH if (grain > 0)
        {
            g = Speck(_RockN, 0.37, own.yzx, ox.yzx, oy.yzx, lie.yzx);
            slope += g.zxy * grain * 0.6;
            colour *= lerp(1, g.w, grain * 0.6);
        }
        slope = mul(from, slope / size);
        facing = normalize(facing - (slope - facing * dot(facing, slope)));
    }

    // Beyond 60 m only the broadest of these is read: a stone is a few pixels there and may cost no more than any other thing.
    float4 wide = Cloud(p.xz / 47 + p.y / 61), near = 0.5, small = 0.5;
    float runs = 0.5, tussock = 0.5, foot = 1;
    UNITY_BRANCH if (rough > 0)
    {
        near = lerp(0.5, Cloud(own.xz / 9.1 + own.y * float2(0.13, -0.09) + wide.rg), rough);
        small = lerp(0.5, Cloud(own.zx / 2.3 + own.y * float2(-0.31, 0.37)), rough);
        runs = lerp(0.5, Cloud(float2(own.x + own.z * 0.8, own.y * 0.12) / 3.7).g, rough);
        tussock = lerp(0.5, Cloud(own.xy / 1.7 + own.z * float2(0.29, 0.41)).a, rough);
        if (_GroundPlace.z > 0) foot = lerp(1, p.y - Land(p.xz), rough);
    }
    // One valley, one stone: a little paler or darker, warmer or cooler from place to place.
    colour *= lerp(0.82, 1.18, wide.r) * lerp(float3(0.96, 1, 1.05), float3(1.06, 1, 0.92), saturate(near.r * 2 - 0.5));
    if (stream) colour *= input.color.r * 2 * (input.color.g > 0.1 ? 1.5 - 0.5 * ByDay() : 1); // the pale ones show the way by night; as pale by day they lay there like paper

    float over = p.y - StillAt(p.xz);
    float wet = smoothstep(0.3, 0.1, over + (near.b - 0.5) * 0.25), under = smoothstep(0, 0.35, -over), stain = smoothstep(0.75, 0.3, over + (near.g - 0.5) * 0.5), dry = smoothstep(0.5, 1.2, over);
    if (stream) { stain = saturate(input.color.b * 3); wet = smoothstep(0.25, 0.65, input.color.b * 2); under = saturate(input.color.b * 2 - 1); dry = 1 - stain; } // a band at the water, not a slow fade up the whole stone

    // Lichen: pale crusts on what sees the sky and is seldom wet, a few of them ochre.
    float crust = dry * smoothstep(0.54, 0.6, small.r * 0.6 + near.a * 0.4 + (height - 0.5) * 0.12) * smoothstep(-0.3, 0.5, facing.y);
    colour = lerp(colour, lerp(float3(0.36, 0.37, 0.31), float3(0.29, 0.21, 0.1), smoothstep(0.64, 0.8, small.b)) * (0.6 + 0.8 * height), crust * 0.5);
    // Black weathering runs down from the top where rain runs.
    colour *= lerp(1, 0.55, dry * smoothstep(0.52, 0.68, runs) * 0.7);

    // What has long lain among trees and grass is weathered to nearly their darkness, or it stood there like fresh chalk: a dark film, on it hard-edged crusts of pale lichen and spots of black.
    float2 beside = stream ? 0 : input.color.rb;
    float among = beside.x;
    // Nor is a big one on open gravel paler than it: on photographs of lake shores it is as dark or darker. Ours stood two stops over the pebbles at every hour, and by night as if it had a lamp of its own.
    float aged = stream ? 0 : max(among, 0.85 * smoothstep(0.15, 0.3, size.x));
    UNITY_BRANCH if (aged > 0)
    {
        float3 side = abs(lie);
        int axis = side.x > max(side.y, side.z) ? 0 : side.y > side.z ? 1 : 2;
        float4 spots = 0.5;
        UNITY_BRANCH if (rough > 0) spots = lerp(0.5, SAMPLE_TEXTURE2D_GRAD(_GroundNoise, s_trilinear_repeat_sampler, Across(own, axis) / 0.7 + near.rg, Across(ox, axis) / 0.7, Across(oy, axis) / 0.7), rough);
        float3 old = colour * lerp(float3(0.34, 0.345, 0.31), float3(0.52, 0.51, 0.48), smoothstep(0.35, 0.65, small.g));
        old = lerp(old, float3(0.1, 0.104, 0.086) * (0.5 + height), 0.75 * smoothstep(0.66, 0.71, spots.a * 0.6 + near.a * 0.4 + (height - 0.5) * 0.12));
        old *= lerp(1, 0.45, smoothstep(0.64, 0.69, spots.r * 0.7 + small.b * 0.3));
        colour = lerp(colour, old * lerp(1, 0.7, beside.y), aged * (1 - stain)); // the floor of the wood is darker than a meadow
    }

    // Waves scour what they reach; above, water leaves a dark rim, below a brown film grows in the light.
    colour *= lerp(1, float3(0.58, 0.56, 0.5), stain * (1 - under));
    colour = lerp(colour, colour * float3(0.85, 0.62, 0.32) + float3(0.012, 0.012, 0), under * 0.85);

    surfaceData.normalWS = facing;
    surfaceData.baseColor = colour;
    surfaceData.perceptualSmoothness = 0.1 + 0.15 * height + max(0, _Smoothness - 0.25); // more only for the cooking slab while it is wet (HotStone.cs)
    // Earth is splashed up its foot and the light of the sky hardly reaches there.
    float soaking = stream ? 0 : Wet(p), low = 1 - smoothstep(0, lerp(0.26, 0.5, soaking), foot + (small.g - 0.5) * lerp(0.3, 0.5, soaking)); // wet stone is as dark as the earth on it: in the rain its foot was a brown band, cut as with a knife
    if (stream) low *= saturate(input.color.r * 4) * (hearth ? 0.25 : 1); // soot of a fire covers it; stones laid round one are no higher than this earth, and all of it made them part of the ground
    surfaceData.baseColor = lerp(surfaceData.baseColor, float3(0.1, 0.08, 0.055) * lerp(1, 0.65, among) * (0.6 + 0.8 * height), low * lerp(0.7, 0.45, soaking) * (1 - under));
    surfaceData.ambientOcclusion = lerp(0.45, 1, smoothstep(-0.02, hearth ? 0.07 : 0.3, foot)) * lerp(1, 0.6 + 0.8 * height, 0.5 * rough); // those of the hearth are no higher than a boulder's foot: all in its shade, they were a blue-black hole in the evening's gravel

    // Moss sits in cushions on the shaded side and in the damp near the ground, never where waves scour.
    float damp = 0.32 + 0.3 * n.z + 0.35 * (wide.g - 0.5) + 0.25 * smoothstep(0.7, 0.1, foot) + among * (0.45 * smoothstep(0.35, 0.9, n.y) + 0.25 * smoothstep(0.7, 0.1, foot));
    float moss = stream ? input.color.a * (1 - under) : dry * saturate(damp) * smoothstep(-0.2, 0.6, n.y + 0.3) * saturate((700 - p.y) / 300);
    // Two clouds that lie across each other, or it hangs down the sides in stripes. Green 0.02: the shelves of the bend's bank, mostly grown over (StreamBuilder.Boulders).
    float tuft = small.g * 0.3 + tussock * 0.35 + near.r * 0.15 + (height - 0.5) * 0.7 + scan * 0.3;
    float grown = Overgrow(moss * smoothstep(0.36, 0.62, tuft + (input.color.g > 0.01 && input.color.g < 0.03 ? 0.17 : 0)), 0.1 + 0.8 * height, small.b, surfaceData);
    surfaceData.baseColor *= lerp(1, 0.45 + 1.0 * height, grown);

    float rain = Wet(p) * (1 - under);
    float trees = stream ? 0 : input.color.b;
    float dryer = stream ? 1 - max(0.6 * stain, Drenched(wet, 1 - height)) : 1; // stone is wet once: what the brook has darkened the rain does not darken again, or beside it a boulder on the bank seemed dry
    surfaceData.baseColor = max(0, lerp(dot(surfaceData.baseColor, 0.333).xxx, surfaceData.baseColor, 1 + 0.5 * rain)) * lerp(1, Porous(surfaceData.baseColor) * Lichened(trees) * (stream ? 0.3 : 0.35), rain * dryer); // those of the brook stay no paler than the wet gravel round them, as on a dry day (0.18 against 0.09)
    Soak(rain, stream ? max(surfaceData.normalWS.y, 0.4) : surfaceData.normalWS.y, dryer, surfaceData.baseColor, surfaceData.perceptualSmoothness); // rain runs down their sides too
    surfaceData.specularOcclusion *= Film(rain, surfaceData.normalWS, -posInput.positionWS, surfaceData.perceptualSmoothness) * lerp(1, Boughs(trees) * (stream ? 1 : 0.55), rain); // half of what a wet top showed was the sky, all over it: milk
    surfaceData.materialFeatures |= MATERIALFEATUREFLAGS_LIT_SPECULAR_COLOR; surfaceData.specularColor = Sheen(rain * ByDay() * 0.8, surfaceData.normalWS, -posInput.positionWS, trees, _SunWay.xz);
    Drench(wet * (1 - under), 1 - height, surfaceData);
    // Beside the brook the water is a thin film in a coarse grain: as smooth as a pool, every lump had its own light, and the boulders were of rubber.
    if (stream)
    {
        float film = max(wet * (1 - under), rain);
        surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, min(surfaceData.perceptualSmoothness, 0.3 + 0.4 * height), film);
        surfaceData.specularOcclusion *= lerp(1, 0.4, film);
        surfaceData.normalWS = normalize(lerp(surfaceData.normalWS, n, 0.4 * film));
        // In the sun it glints only where the grain stands up, in small sharp specks, and the rest is dark and dull (photographs): half smooth all over, a boulder had one broad milky gleam, like brushed metal.
        float glints = smoothstep(0.52, 0.72, height);
        film = wet * (1 - under) * (1 - rain);
        surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, lerp(0.25, 0.72, glints), film);
        surfaceData.specularColor *= lerp(1, lerp(0.15, 1, glints), film);
    }
    surfaceData.perceptualSmoothness = Broken(surfaceData.perceptualSmoothness, surfaceData.normalWS); // or the sun, even behind cloud, and the moon stood on wet rock in white scraps like torn paper
    // Under water no film of it shines. Silt settles on top and in the gaps.
    UNITY_BRANCH if (under > 0)
    {
        surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, 0.1, saturate(under * 6));
        float silt = smoothstep(0.35, 0.8, (stream ? input.color.a : saturate(-over / 2.2)) + (n.y - 0.6) * 0.6 + (near.r - height) * 0.5) * under;
        surfaceData.baseColor = lerp(surfaceData.baseColor, float3(0.25, 0.215, 0.15) * (0.75 + 0.5 * near.r), silt * 0.8);
        if (!stream) surfaceData.baseColor *= lerp(1, 0.6, under); // it stays about as dark as Drench left the rim above it: in the lake the foot of a dark rock was a pale veil from the waterline down
    }
    Shade(among, surfaceData);
    float dimmed = Dimmed(p, _Hearth, hearth ? 0.09 : 0.045, 0.2); // Lamp.hlsl: by night the block and the ring by the fire were nearly white
    surfaceData.baseColor *= dimmed; surfaceData.specularColor *= dimmed;
    // The light of the sky was already taken up with the scan's own normal; take it again with the one above.
    GetBuiltinData(input, V, posInput, surfaceData, 1, surfaceData.normalWS, 0, builtinData);
    builtinData.bakeDiffuseLighting *= BlueHour() * OpenNight(hearth ? 1.15 : stream && input.color.g > 0.1 ? 1.2 : 1.2 * (1 - among)); // among grass and trees Shade has taken it already; the pale ones by the paths keep as much as the path does: with all of it they were lamps. Those of the hearth lie in open gravel, sooty: a little less is taken than from it (Ground.hlsl)
    // Without a sun (evening, cloud) nothing round it shines, and it lies as dark as the scree does then (Ground.hlsl): pale and pink, it seemed lit by a lamp of its own.
    if (input.color.g > 0.1) builtinData.bakeDiffuseLighting *= lerp(1, lerp(0.6, 1, _LightNet), ByDay());
    // The mountains round the valley hide the low sky, where a dawn glows brightest. HDRP lights a stone as on a plain: its east side shone long before sunrise.
    UNITY_BRANCH if (SkyShare() * _LightNet < 1) builtinData.bakeDiffuseLighting *= pow(min(1, Luminance(EvaluateAmbientProbe(float3(0, 1, 0))) / max(Luminance(EvaluateAmbientProbe(surfaceData.normalWS)), 1e-6)), 1 - SkyShare() * _LightNet);
    // Sunlit ground throws light back at what looks along it or down (as in Rock.hlsl): the shaded side of a stone was a black hole in a noon meadow.
    builtinData.bakeDiffuseLighting += surfaceData.baseColor * _SunLight.rgb * 0.1 * smoothstep(0.1, 0.3, _SunWay.y) * saturate(1 - surfaceData.normalWS.y); // a sun this low is behind the mountains for the ground
#endif
}
