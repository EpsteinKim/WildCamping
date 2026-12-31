#ifndef WILDCAMPING_WIND
#define WILDCAMPING_WIND

#include "Assets/Shaders/Gust.hlsl"
#include "Assets/Shaders/Rain.hlsl"
// Feet of the player, and the distance at which ground plants are gone. Set by GroundCover.cs.
float4 _Walker;
float4 _Lantern; // where it hangs and how bright, 0 when out: Lantern.cs

float WindHash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

// How deep a cushion of moss is sunk at a place, metres.
float Sunk(float2 p) { return 0.085 * smoothstep(0.3, 0.7, WindNoise(p / 0.26)); }
// 1 where GroundCover.Lay found a carpet of moss.
float OnMoss() { float4x4 m = GetObjectToWorldMatrix(); return saturate(50 * (length(m._m00_m10_m20) / length(m._m02_m12_m22) - 1)); }

AttributesMesh ApplyMeshModification(AttributesMesh input, float3 timeParameters)
{
    float time = timeParameters.x;
    float3 root = GetAbsolutePositionWS(TransformObjectToWorld(float3(0, 0, 0)));
    float3 here = GetAbsolutePositionWS(TransformObjectToWorld(input.positionOS));
    float3 arm = here - root;

#if defined(_CARD) && defined(ATTRIBUTES_NEED_NORMAL)
    // Lit as the round crown it stands for: outwards to either side as made, towards the eye in the middle, so that the side one sees is darker when the light is behind it; mostly upwards, for light falls through the needles and a near fir against the sun is never black.
    float3 out3 = TransformObjectToWorldDir(input.normalOS);
    float2 eye = normalize(_WorldSpaceCameraPos.xz - here.xz + 1e-4);
    float2 side = float2(-eye.y, eye.x);
    input.normalOS = TransformWorldToObjectDir(normalize(float3(side.x * dot(out3.xz, side) + eye.x * 0.5, 0.52, side.y * dot(out3.xz, side) + eye.y * 0.5)));
#endif
#ifdef _STILL
    return input; // merged cells have no root per tree for the wind to bend around; at 300 m the sway is not visible
#endif
    float own = WindHash(root.xz) * 6.283, force = _Wind.z / 8;
    float gust = Gust(root.xz, time);

#ifdef _SOFT_PLANT
    // Grass and ferns: lie down in gusts, part around the walker, sink into the ground far away.
    float tall = max(arm.y, 0);
    float shiver = sin(time * 4.1 + dot(here.xz, float2(3.1, 2.3))) * 0.5 + sin(time * 7.3 + dot(here.xz, float2(5.3, 6.1))) * 0.25;
    float press = force * (0.12 + 0.75 * gust * gust + 0.16 * shiver * (0.3 + gust));
    float3 push = float3(_Wind.x * press, 0, _Wind.y * press);
    float2 away = here.xz - _Walker.xz;
    float apart = length(away), near = saturate(1 - apart / 0.7) * step(abs(root.y - _Walker.y), 1.5);
    push.xz += away / max(apart, 0.05) * near * near * 1.6;
    push.xz += arm.xz / (length(arm.xz) + 0.05) * 0.35 * _Wetness; // heavy with rain the blades hang outwards
    push *= _Thickness < 0.8; // needles, moss and fallen wood lie still
    if (_Thickness > 0.86 && _Thickness < 0.9) here.y -= Sunk(here.xz); // a dome of moss is a sharp oval: bays and islands break it up
#ifndef STANDS_IN_WATER
    else if (_Thickness < 0.8) here.y -= 0.015 * saturate(1 - tall / 0.1); // a tuft grows out of the floor and does not stand on it
#endif
    float bend = length(push.xz);
    here.xz += push.xz * tall / (1 + bend * 0.6);
    here.y -= tall * (1 - 1 / sqrt(1 + bend * bend)) + tall * near * 0.35;
    // And the tops, seed heads most of all, hang over.
    float hang = _Wetness * clamp(tall - 0.3, 0, 0.3) * step(_Thickness, 0.8);
    here += float3(arm.x, 0, arm.z) / (length(arm.xz) + 0.05) * hang * 0.6 - float3(0, hang * 0.45, 0);
    float gone = saturate((distance(root.xz, _WorldSpaceCameraPos.xz) / (_Thickness > 0.86 && _Thickness < 0.9 ? min(_Walker.w, 22) : _Walker.w) - 0.6) / 0.4); // cushions of moss end sooner (Level, GroundCover.cs)
    here.y -= (tall + 0.05) * gone;
    input.positionOS = TransformWorldToObject(GetCameraRelativePositionWS(here));
    return input;
#endif

    // The whole plant leans with the gust and swings back at its own pace; the root stays put.
    float height = max(arm.y, 0), reach = height * height / (height + 12);
    float lean = force * reach * (0.015 + 0.05 * gust * gust + 0.012 * gust * sin(time * 1.3 + own));
    float across = force * reach * 0.006 * sin(time * 0.9 + own * 2);

    // Branches bob, more the further they are from the trunk, and tips shiver in strong gusts.
    float out_ = max(length(arm.xz) - 0.35, 0);
    float bob = sin(time * 2.1 + own + dot(here, float3(0.5, 0.35, 0.4))) * 0.022
              + sin(time * 6.7 + dot(here, float3(2.3, 1.7, 2.9))) * 0.006 * gust;
    float3 move = float3(_Wind.x * lean - _Wind.y * across, 0, _Wind.y * lean + _Wind.x * across);
    move.y = -lean * lean / max(2 * height, 1) + force * out_ * bob * (0.3 + gust);
    move.xz += _Wind.xy * force * out_ * bob * 0.5;

#if defined(_CARD) && SHADERPASS == SHADERPASS_SHADOWS
    // A tree of crossed cards throws its shadow from behind itself, or every card would lie half in the shadow of the next, with a bright line where they meet.
    // The foot stays, so that the shadow on the ground begins at the trunk.
    if (!IsPerspectiveProjection()) move += GetViewForwardDir() * 7 * length(GetObjectToWorldMatrix()._m00_m10_m20) * saturate(height / 8);
#endif
    input.positionOS = TransformWorldToObject(GetCameraRelativePositionWS(here + move));
    return input;
}

#include "Assets/Shaders/SkyShare.hlsl"
#include "Assets/Shaders/Pine.hlsl"
void GreyAtNight(inout SurfaceData surfaceData, inout BuiltinData builtinData)
{
    float3 was = max(surfaceData.baseColor, 0.002);
    surfaceData.baseColor = ByNight(was);
    builtinData.bakeDiffuseLighting *= surfaceData.baseColor / was;
}
#ifdef _MATERIAL_FEATURE_TRANSMISSION
// HDRP lets whatever light passes through mirror fully at a grazing angle, however rough it is: leaves and grass between the eye and the sun turned white. So no leaf is lit as if seen edge-on.
void GetLeafAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData)
{
    GetSurfaceAndBuiltinData(input, V, posInput, surfaceData, builtinData);
#if SHADERPASS != SHADERPASS_SHADOWS && defined(_ALPHATEST_ON)
    // A spray of alder is one card. Turned edge-on its leaves were drawn out to straws: they shrink away before that. The place comes from the depth, for the depth pass is not told it.
    if (_Thickness < 0.5)
    {
        float3 at = ComputeWorldSpacePosition(input.positionSS.xy * _ScreenSize.zw, input.positionSS.z, UNITY_MATRIX_I_VP);
        float faces = abs(dot(normalize(cross(ddx(at), ddy(at))), normalize(at)));
        clip(builtinData.opacity - lerp(1, _AlphaCutoff, smoothstep(0.1, 0.32, faces)));
    }
#endif
#if SHADERPASS != SHADERPASS_SHADOWS && defined(_ALPHATEST_ON) && !defined(STANDS_IN_WATER)
    if (ON_THE_FLOOR) // blade by blade it ends at another height: cards cut off level stood on the floor like cut flowers
    {
        float4x4 stands = GetObjectToWorldMatrix(); float3 at = ComputeWorldSpacePosition(input.positionSS.xy * _ScreenSize.zw, input.positionSS.z, UNITY_MATRIX_I_VP);
        clip(dot(at - stands._m03_m13_m23, normalize(stands._m01_m11_m21)) - 0.03 * WindHash(floor(input.texCoord0.xx * 256)) + 0.012 * InterleavedGradientNoise(input.positionSS.xy, (int)_TaaFrameInfo.z));
    }
#endif
#ifdef STANDS_IN_WATER
    surfaceData.transmissionMask *= lerp(0.1, 1, SkyShare()); // reeds with the full moon behind them shone like a white wall across the lake
    builtinData.bakeDiffuseLighting *= lerp(0.35, 1, SkyShare()); // and at new moon they were the palest thing on their shore, twice the grass behind them
#endif
    float foot = 0;
    if (ON_THE_FLOOR) // _SOFT_PLANT is known to the vertex stage alone
    {
#ifdef STANDS_IN_WATER
    float3 tone = 1; // a bed of reeds is one plant and never dry: patches of straw and mint ran through it, and lily leaves went orange
#else
    // Every tuft its own green, olive, straw or blue, and more straw in some places than in others: of one lime it was an artificial lawn. Photographs of alpine meadows in the sun have red to green .7 to 1.1, blue to green .23 to .49.
    float2 lies = GetAbsolutePositionWS(posInput.positionWS).xz;
    float own = WindHash(GetAbsolutePositionWS(GetObjectToWorldMatrix()._m03_m13_m23).xz);
    float3 tone = lerp(float3(0.7, 0.98, 0.68), float3(1.35, 1.06, 0.95), smoothstep(0.25, 0.75, WindNoise(lies / 11) * 0.45 + WindNoise(lies / 0.5) * 0.55));
    tone *= float3(1.09, 1, lerp(0.9, 0.7, _Overcast)) * lerp(1, float3(0.9, 0.98, 1.12), smoothstep(0.65, 0.8, own)) * lerp(0.8, 1.2, frac(own * 57.3)); // every fifth was teal beside the olive ground
    tone *= lerp(GRASS_AT_DUSK, 1, saturate(4 * surfaceData.baseColor.r * tone.r / max(surfaceData.baseColor.g * tone.g, 0.001) - 3.6)); // what is straw already would turn orange
    tone = lerp(1, tone, saturate(4 - 4 * surfaceData.baseColor.b / max(surfaceData.baseColor.g, 0.01))); // no petal is dyed
#endif
    // Water fills what made it pale: rained on, grass is darker and of a slightly deeper green, and straw goes a dull greyish brown; deepened like the green it glowed orange in all the grey. No gloss: over whole blades it mirrored the white sky, like frost.
    float3 dry = max(surfaceData.baseColor * tone, 0.002);
    float straw = saturate(4 * dry.r / dry.g - 3.2);
    tone *= lerp(1, lerp(0.58, 0.3, straw) * pow(dry / max(dry.r, max(dry.g, dry.b)), lerp(0.2, -0.3, straw)) * float3(1, 1, 0.94), _Wetness);
    // Ears and dead tips stood out of the evening meadow as if they shone, and by night petals with them: those darken where they overlap and towards the middle, a violet one as a whole.
    float night = saturate(2 - 2 * SkyShare()), blue = surfaceData.baseColor.b / max(surfaceData.baseColor.g, 0.01), pale = max(surfaceData.baseColor.r, max(surfaceData.baseColor.g, surfaceData.baseColor.b));
    tone *= lerp(1, 0.72, straw * max(DUSK, night) * saturate(4 - 4 * blue)) * lerp(1, lerp(0.85 * clamp(pow(pale / 0.86, 1.5), 0.5, 1), 0.75, saturate(5 * blue - 5.5)), night * saturate(4 * blue - 3));
    surfaceData.specularOcclusion *= 1 - 0.6 * _Wetness;
    surfaceData.baseColor *= tone;
    builtinData.bakeDiffuseLighting *= tone; // LitSurface has already lit it with the sky
#ifndef STANDS_IN_WATER
    // The last 5 cm go over into what they stand in, turf or needles (Ground.hlsl), lit as it lies: a tuft ended in a dark jagged rim, as if cut out of paper.
    float4x4 stands = GetObjectToWorldMatrix();
    float high = dot(input.positionRWS - stands._m03_m13_m23, normalize(stands._m01_m11_m21)), stalk = WindHash(floor(input.texCoord0.xx * 256));
    foot = 1 - smoothstep(0.005, 0.05, high);
    float3 blade = max(surfaceData.baseColor, 0.002);
    // In a wood last year's blades hang brown round the foot, and no two reach equally far down.
    if (abs(_Thickness - 0.718) < 0.001) surfaceData.baseColor = lerp(blade, float3(0.056, 0.040, 0.020) * clamp(Luminance(blade) / 0.035, 0.4, 1.8), 0.85 * step(0.3, stalk) * smoothstep(0.05 + 0.1 * stalk, 0.03, high));
    surfaceData.baseColor = lerp(surfaceData.baseColor, (IN_THE_WOOD ? lerp(float3(0.028, 0.022, 0.014), float3(0.030, 0.041, 0.009), OnMoss()) : float3(0.036, 0.045, 0.015) * GRASS_AT_DUSK) * (IN_THE_WOOD ? lerp(1, 0.7, _Wetness) * clamp(Luminance(blade) / 0.035, 0.4, 1.8) : clamp(Luminance(blade) / lerp(0.035, 0.024, _Wetness), 0.4, 1.8)), foot); // each blade keeps its own light and dark, or the foot is a flat blot; wet turf stays paler than wet blades, and tufts hung over it on dark, cut-off ends
    builtinData.bakeDiffuseLighting *= surfaceData.baseColor / blade;
#endif
    }
    // Rained on, needles are darker and of a deeper green, or they look dusted; and near by drops hang in them, each a small picture of the sky. The sheet of boughs is 4 m wide (make_sprays.py): one place for a drop every 3 cm.
    if (_Wetness > 0 && _Thickness > 0.55 && _Thickness < 0.65)
    {
        float3 dry = max(surfaceData.baseColor, 0.002), wet = lerp(1, 0.65 * pow(dry / max(dry.r, max(dry.g, dry.b)), 0.35), _Wetness);
        surfaceData.baseColor = dry * wet;
        float2 at = input.texCoord0.xy * 120, cell = floor(at);
        float own = WindHash(cell), near = _Wetness * smoothstep(6, 3, length(input.positionRWS));
        float drop = near * step(0.88, own) * smoothstep(0.11, 0.05, length(at - cell - 0.25 - 0.5 * float2(frac(own * 17.3), frac(own * 91.7))));
        builtinData.bakeDiffuseLighting *= lerp(wet, 0.35 / dry, drop);
    }
    surfaceData.specularOcclusion *= saturate(1 - 3 * foot); // the ground there mirrors nothing (groundMatt, Ground.hlsl): the feet stood in a violet haze of sky
    surfaceData.normalWS = normalize(lerp(surfaceData.normalWS, normalize(GetObjectToWorldMatrix()._m01_m11_m21), foot)); // before the next line, not after it: towards the morning sun the feet stood edge-on to the eye and shone like scraps of paper
    surfaceData.normalWS = normalize(surfaceData.normalWS + V * max(0, 0.6 - dot(surfaceData.normalWS, V)));
    // Against a low sun even that is not enough: the mirrored light stood as grey-brown scraps of paper all over the morning meadow. There the eye sees a leaf's shaded side, and the light that came through it.
    float against = smoothstep(0.3, 0.8, -dot(_LightWay.xyz, V));
    surfaceData.normalWS = normalize(surfaceData.normalWS - _LightWay.xyz * 2 * max(0, dot(surfaceData.normalWS, _LightWay.xyz)) * against);
    if (ON_THE_FLOOR) surfaceData.baseColor *= 1 + 1.2 * against; // after the sky's light: this is the sun's alone
    // So is this. A low sun is gold on needles and olive through them; the green of their picture made it lime.
    else if (_Thickness > 0.55) surfaceData.baseColor = lerp(surfaceData.baseColor, Luminance(surfaceData.baseColor) * float3(1.05, 0.8, 0.24), 0.4 * ByDay() * lerp(0.5, 1, smoothstep(0.35, 0.12, _LightWay.y)));
    // A young spruce is dark within and paler towards its tips: this year's shoots. Known by its size: the others stand more than half as high as their models.
    if (_Thickness > 0.55 && _Thickness < 0.65)
    {
        float4x4 grows = GetObjectToWorldMatrix(); float tall = length(grows._m01_m11_m21); float3 from = input.positionRWS - grows._m03_m13_m23;
        float out_ = saturate(length(from.xz) / max(2.1 * tall - 0.2 * from.y, 0.2 * tall)), up = saturate(from.y / (9.5 * tall));
        float tip = lerp(1, lerp(0.8, 1.2, smoothstep(0.1, 0.95, 0.6 * out_ + 0.4 * up)), smoothstep(0.62, 0.5, tall)); // slowly, or a pale top seemed to float over a dark tree
        surfaceData.baseColor *= tip; builtinData.bakeDiffuseLighting *= tip;
    }
    GreyAtNight(surfaceData, builtinData);
}
#define GetSurfaceAndBuiltinData GetLeafAndBuiltinData
#elif defined(_MATERIAL_FEATURE_SPECULAR_COLOR) && !defined(_ALPHATEST_ON)
// Bark. The sky's light is left as it is: a factor 2 was once set by pictures that lacked that light, and by moonlight trunks stood white.
// What tells one spruce from the next: purple brown or greyish green, paler or darker; crusts of lichen towards the weather, needles and earth on the foot. All of one grey, they stood under clouds like posts of cement.
void Spruce(FragInputs input, float3 positionRWS, float3 up, inout SurfaceData surfaceData, inout BuiltinData builtinData)
{
    float3 was = max(surfaceData.baseColor, 0.002);
    if (input.texCoord0.y < -10) surfaceData.baseColor = Luminance(was) * float3(0.62, 0.48, 0.35); // dead wood: the broken stubs (make_wood.py) and stumps (make_stump.py)
    else
    {
        float2 at = GetAbsolutePositionWS(positionRWS - up).xz, own = abs(frac(float2(dot(at, float2(0.37, 0.61)), dot(at, float2(0.53, -0.29)))) * 2 - 1);
        surfaceData.baseColor *= lerp(float3(0.84, 0.62, 0.50), float3(0.82, 0.74, 0.60), own.x) * lerp(0.75, 1.15, own.y) * lerp(1, 1.35, Young()); // the thin bark of a young stem is paler
        // The bark's own picture, blurred and drawn out, makes the edges of the crusts.
        float blots = Luminance(SAMPLE_TEXTURE2D_LOD(_BaseColorMap, sampler_BaseColorMap, input.texCoord0.xy * float2(1, 1.3) + own, 4).rgb) / 0.057 - 1;
        float weather = dot(normalize(up.xz + 0.0001), float2(-0.7, 0.7));
        surfaceData.baseColor = lerp(surfaceData.baseColor, float3(0.056, 0.061, 0.039) * clamp(Luminance(was) / 0.057, 0.4, 1.4), 0.5 * smoothstep(0.55, 1.05, 0.12 + 0.38 * weather + 0.2 * own.y + 2 * blots));
        surfaceData.baseColor = lerp(surfaceData.baseColor, float3(0.040, 0.026, 0.016) * clamp(Luminance(was) / 0.057, 0.3, 1.8), 0.8 * smoothstep(0.45, 0.05, up.y + 0.8 * blots));
    }
    surfaceData.specularOcclusion *= 0.25; // it mirrors dark trees, not the sky: that shine was a grey film, as bright as the bark under it
    builtinData.bakeDiffuseLighting *= surfaceData.baseColor / was;
}

// No sky shines through a card of a fir as it does through boughs, and in the evening that is all the light there is: the wood stepped from dark to pale where cards become models. Most at sunset; nothing by day, under cloud and by night (then _LightWay is the moon's).
// Cards have no transmission, so they come through GetBarkAndBuiltinData: in the leaves' function this did nothing.
float CardGlow()
{
    float y = _LightWay.y;
    return 1 + 0.45 * smoothstep(0.25, 0, y) * lerp(1, 0.35, smoothstep(-0.02, -0.1, y)) * smoothstep(-0.32, -0.2, y) * (y > -0.02 ? saturate(4 * SkyShare() - 1) : 1) * (1 - _Overcast);
}

void GetBarkAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData)
{
    GetSurfaceAndBuiltinData(input, V, posInput, surfaceData, builtinData);
    // Moss climbs out of the litter, higher on some sides, first in the cracks. Far cards come here too, and the pixel does not know their keyword: only bark keeps the thickness of 1.
    if (_Thickness > 0.9)
    {
        if (_Thickness < 0.97) Pine(input, surfaceData, builtinData);
        float3 up = input.positionRWS - GetObjectToWorldMatrix()._m03_m13_m23;
        // The scales stand out more towards the foot, where they are oldest and lift at the rim.
        float old = saturate(1.1 - up.y / 1.8);
        surfaceData.normalWS = normalize(lerp(input.tangentToWorld[2], surfaceData.normalWS, 1 + 0.4 * old));
        float gaps = lerp(1, clamp(Luminance(surfaceData.baseColor) / 0.057, 0.4, 1.3), 0.4 * old) * (1 - 0.75 * Wet(GetAbsolutePositionWS(posInput.positionWS))); // soaked bark is not half as bright: dry, trunks stood in the rain like posts of cement
        surfaceData.baseColor *= gaps;
        builtinData.bakeDiffuseLighting *= gaps;
        if (_Thickness > 0.99) Spruce(input, posInput.positionWS, up, surfaceData, builtinData);
        float side = atan2(up.z, up.x), climbs = 0.3 + 0.16 * sin(side * 2 + up.y * 3) + 0.1 * sin(side * 5 + 2);
        float moss = saturate((climbs - up.y) * 4) * saturate(1.3 - 6 * Luminance(surfaceData.baseColor));
        float3 was = max(surfaceData.baseColor, 0.02);
        surfaceData.baseColor = lerp(surfaceData.baseColor, float3(0.036, 0.042, 0.011) * (_Thickness > 0.99 ? clamp(30 * Luminance(was), 0.4, 1.4) : 1), moss * (_Thickness > 0.99 ? 0.4 : 0.85)); // on a spruce the scales show through
        builtinData.bakeDiffuseLighting *= surfaceData.baseColor / was; // LitSurface has already lit the bare bark with the sky
    }
    else
    {
        float sunny = ByDay() * (1 - _Overcast), soaked = Wet(GetAbsolutePositionWS(posInput.positionWS));
        // What lies on the needles (0.85, FloorBuilder) is raised by night as they are (Ground.hlsl), or heaps lay there like holes and branches like cracks.
        bool stump = _Thickness > 0.8 && input.texCoord0.x < 0; // wood that stands up (make_stump.py): dark as the stems, raised less than the needles; cushions still less: they lay there four times as bright as the carpet round them, but not by the lantern, which lights the carpet too (Ground.hlsl)
        float lamp = _Lantern.w > 0 ? smoothstep(8, 3, distance(GetAbsolutePositionWS(posInput.positionWS), _Lantern.xyz)) : 0;
        float lift = _Thickness > 0.8 ? pow(stump ? 1.4 : _Thickness > 0.86 ? lerp(1.2, 2.2, lamp) : 1.8, saturate(2 - 2 * SkyShare())) * lerp(1, 0.5, soaked) : 1; // and darkens in the rain as they do: dry, it lay there like a pink film
        if (_Thickness > 0.8) { surfaceData.specularOcclusion = 0; surfaceData.specularColor *= 1 - 0.9 * sunny; } // its shine was a blue film on them, under a grey sky and in the shade at noon, which the needles beside them do not have (Ground.hlsl); under the low morning sun heaps lay there as smooth grey plates
        float3 bare = max(surfaceData.baseColor, 0.002), trunk = builtinData.bakeDiffuseLighting;
        surfaceData.baseColor *= lift;
        bool cushion = _Thickness > 0.86 && _Thickness < 0.9; // of moss (make_cushions.py): no two alike, dark where they end, and that edge frays shoot by shoot into what they lie on
        if (cushion)
        {
            float4x4 stands = GetObjectToWorldMatrix();
            float high = dot(input.positionRWS - stands._m03_m13_m23, normalize(stands._m01_m11_m21));
            float2 lies = GetAbsolutePositionWS(posInput.positionWS).xz; float fine = WindNoise(lies / 0.08), mossy = OnMoss();
            clip(high - 0.03 * (1.1 - saturate(Luminance(bare) / 0.016)) + (InterleavedGradientNoise(posInput.positionSS, (int)_TaaFrameInfo.z) - 0.5) * 0.012);
            surfaceData.baseColor *= sqrt(max(1, 0.02 / max(Luminance(bare), 0.002))); // the gaps between its shoots were black specks when one lay at the feet
            surfaceData.baseColor *= lerp(0.6, 1.1, smoothstep(0.005, 0.05, high)) * lerp(0.5, 1.4, fine) * (1 - 6 * Sunk(lies)) * lerp(0.75, 1.15, WindHash(GetAbsolutePositionWS(stands._m03_m13_m23).xz)) * float3(1.42, 1.24, 1.7) * lerp(1, float3(0.83, 1, 1.4), _Overcast) * (1 - 0.1 * soaked) * lerp(1, 2.6, sunny * saturate(2 * _LightWay.y)); // measured beside the carpets, under cloud, at noon and in the evening
            surfaceData.baseColor = lerp(surfaceData.baseColor, lerp(float3(0.028, 0.022, 0.014), float3(0.034, 0.045, 0.009), mossy) * lift * clamp(Luminance(bare) / 0.016, 0.3, 2), smoothstep(0.045, 0.01, high - 0.03 * (fine - 0.3))); // needles lie over its rim, or it runs out into the carpet
        }
        bool rind = input.texCoord0.x > 0.75 && input.texCoord0.y < 0.25; // the bark in that picture (make_floor.py, TILES): roots keep the colour of their trunk
        if (_Thickness > 0.8 && !rind && !cushion && !stump) surfaceData.baseColor *= clamp(pow(Luminance(bare) / 0.0108, 0.8), 0.15, 1.9) * 0.95; // needles with gaps between them, as those of the ground (Nested, Stone.hlsl): of one tone the heaps lay there like a pink film. 0.0108: the mean of its needles, linear and with the material's tint; measured without that the heaps lay there as black plates
        if (_Thickness > 0.8 && !rind) { surfaceData.baseColor = lerp(surfaceData.baseColor, Luminance(surfaceData.baseColor) * float3(1.25, 0.77, 0.47), stump ? 0 : 0.8 * saturate(8 * bare.r / bare.g - 7)) + (float3(0.0040, 0.0033, 0.0022) * ByDay() + float3(0.0075, 0.006, 0.005) * sunny) * (cushion || stump ? 0 : 1 - _Wetness); builtinData.bakeDiffuseLighting *= lerp(float3(1.75, 1.55, 1.35), FloorGlow(), _LightNet); } // lit as the needles round them (Ground.hlsl), or they were red blots
        if (_Thickness > 0.8 && rind) surfaceData.baseColor *= lerp(1, float3(3.2, 2.05, 3.6), saturate(5 * bare.g / bare.r - 6)); // the moss on a fallen bough is the moss of the cushions: deep green, its thick end was a flat strap
        builtinData.bakeDiffuseLighting *= surfaceData.baseColor / bare;
        if (_Thickness > 0.55 && _Thickness < 0.65)
        {
            // A low sun and the bright sky about it shine through needles but not through a card, which was black before them, and lime with them in the back. By noon a tree shades itself, a card does not. Measured against the models (TreeCheck, 2026-12-31).
            float low = smoothstep(0.7, 0.35, _LightWay.y), way = dot(_LightWay.xyz, V), before = smoothstep(0.3, 0.6, SkyShare()) * low * smoothstep(0.1, 0.8, -way); // not the moon's
            builtinData.bakeDiffuseLighting *= CardGlow() * (1 + 1.2 * before * (1 - _Overcast) + 0.4 * _Overcast);
            // After the sky's light: this is the sun's alone, and gold when low, as on the needles.
            surfaceData.normalWS = normalize(surfaceData.normalWS + _LightWay.xyz * 1.2 * before);
            surfaceData.baseColor = lerp(surfaceData.baseColor, Luminance(surfaceData.baseColor) * float3(1.05, 0.8, 0.24), 0.4 * ByDay() * low) * lerp(1, lerp(0.7, lerp(1, 0.85, smoothstep(0.1, 0.8, way)), low), ByDay());
        }
        GreyAtNight(surfaceData, builtinData);
        // A root is the bark of the trunk over it: what the floor's brown tint (FloorBuilder), its light (LeafLight.hlsl) and its rain take from it is given back, except to what lies in the litter, fallen boughs and the ends of the roots.
        float4x4 lies = GetObjectToWorldMatrix();
        float root = _Thickness > 0.8 && rind ? smoothstep(0.03, 0.08, dot(input.positionRWS - lies._m03_m13_m23, normalize(lies._m01_m11_m21))) : 0;
        surfaceData.baseColor = lerp(surfaceData.baseColor, bare * float3(2.3, 2.71, 2.73) * (1 - 0.5 * soaked), root);
        builtinData.bakeDiffuseLighting = lerp(builtinData.bakeDiffuseLighting, trunk * float3(2.3, 2.71, 2.73) * (1 - 0.5 * soaked) * OnTheStem(0, surfaceData.normalWS, _LightWay) * Crowded() / (FloorShare() * FloorGlow()), root);
        surfaceData.specularColor *= 1 - root;
    }
}
#define GetSurfaceAndBuiltinData GetBarkAndBuiltinData
#endif
#endif
