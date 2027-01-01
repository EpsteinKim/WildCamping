#include "Assets/Shaders/Rain.hlsl"
#include "Assets/Shaders/Among.hlsl"
#include "Assets/Shaders/Fire.hlsl"
#include "Assets/Shaders/Lamp.hlsl"
float4 _SunLight, _SunWay; // set by Campfire.cs
float _InHand; // 1 for what Bounce.cs lights as held: the raised sky is already taken from it
float4 _HungPot, _Hearth, _HearthTint; // a pot hung over the fire: xyz 6 cm over its bottom, w 0 for none (Pot); the fire's light: xyz where, w candela (Campfire)

// What the water in the bottom of the boat sees from `at` along `way`, in the boat's own metres: 1 the sky, 0 its own side or the underside of a thwart. The side leans outwards, so where the ray passes the height of the rail tells it all.
// Lines of Tools/make_boat.py (beam, sheer, thwarts), as in Rain.shader.
float PastTheRail(float3 at, float3 way)
{
    way.y = max(way.y, 0.05);
    float3 p = at;
    for (int i = 0; i < 2; i++)
    {
        float z = clamp(p.z, -1.9, 1.95), rail = 0.34 + 0.17 * Sq(max(0, z / 1.95)) + 0.07 * Sq(max(0, -z / 1.9));
        p = at + way * ((rail - at.y) / way.y);
    }
    float beam = 0.68 * (p.z > -0.1 ? 1 - pow(abs(p.z + 0.1) / 2.05, 2.4) : 1 - 0.27 * Sq((-0.1 - p.z) / 1.8)) - 0.038;
    float open = smoothstep(0.012, -0.012, max(abs(p.x) - beam, -1.88 - p.z));
    float low = at.z + way.z * (0.166 - at.y) / way.y, high = at.z + way.z * (0.186 - at.y) / way.y;
    return open * smoothstep(-0.006, 0.006, min(abs(low + 1.5) - 0.2, min(abs(low + 0.15) - 0.133, abs(high - 1.1) - 0.133)));
}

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
    // Red and white rings from its top down, as on every marked way over bare rock, worn to the wood in places: grey on grey nobody found the next one. Blue: how far under the top, in units of two metres.
    if (pole && input.color.b < 0.33 && input.color.g < 0.1) surfaceData.baseColor = lerp(surfaceData.baseColor, frac(input.color.b * 2 / 0.44) < 0.5 ? float3(0.36, 0.035, 0.022) : float3(0.52, 0.5, 0.46), 0.92 * smoothstep(0.02, 0.07, grain));
    if (pole && abs(input.color.g - 0.3) < 0.1) // the rag, faded by years of sun
    {
        // The sun shines through it: the side turned away from it has most of its light too. And towards evening it is paler, or one looked for it.
        float3 cloth = normalize(input.tangentToWorld[2]);
        float toSun = dot(cloth, _SunWay.xyz);
        surfaceData.normalWS = toSun < 0 ? -cloth : cloth;
        surfaceData.baseColor = float3(0.36, 0.06, 0.042) * (0.75 + 2 * grain) * (toSun < 0 ? 0.75 : 1) * lerp(1, 1.9, smoothstep(0.4, 0.15, _SunWay.y));
        surfaceData.perceptualSmoothness = 0.08;
    }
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
    // By night what stands round the fire is amber, dimmer than the flames (Lamp.hlsl): poles by the place, pot, axe, stool and ropes by their own colour. The log one sits on and the block (specular colour) as a whole. Not cloth, ash and lantern, nor what hangs over the flames.
    float2 held = 1; // of its colour, of what it mirrors
#ifdef _SOOT
    // Measured on pictures: what is drawn is some five times less than ByTheFire reckons, and held by their full colour bare poles were black. So a fifth of it is told; of soot half, for its notches must not shine.
    float bare = smoothstep(0.45, 0.8, input.color.r);
    // From 2.5 m on the eye stands open and more of it must be told: with 0.06 the poles of smoker and clothes line were the brightest things of the camp.
    float3 place = GetAbsolutePositionWS(posInput.positionWS);
    held = ByTheFire(place, _Hearth, lerp(0.1, lerp(0.06, 0.2, smoothstep(2.5, 4.5, length(place.xz - _Hearth.xz))), bare));
    held.y = lerp(held.x, ByTheFire(place, _Hearth, 0.012), bare); // sooty wood mirrors nothing, bare wood its 4 %
#elif !defined(_MATERIAL_FEATURE_SPECULAR_COLOR) && !defined(_MATERIAL_FEATURE_TRANSMISSION)
    UNITY_BRANCH if (_Hearth.w > 0 && abs(_Thickness - 2.5) > 0.6)
    {
        float3 place = GetAbsolutePositionWS(posInput.positionWS);
        held = lerp(1, float2(ByTheFire(place, _Hearth, surfaceData.baseColor.r * 0.2), ByTheFire(place, _Hearth, 0.008)), smoothstep(0.4, 0.6, length(place.xz - _Hearth.xz)));
    }
#elif defined(_MATERIAL_FEATURE_SPECULAR_COLOR)
    float dimmed = Dimmed(GetAbsolutePositionWS(posInput.positionWS), _Hearth, 0.016);
    surfaceData.baseColor *= dimmed; surfaceData.specularColor *= dimmed;
#endif
    Hold(surfaceData, held);
    // The ash in the ring, only a little paler than its stones. Over it one leans to roast, and the eye shuts so far that this takes nothing there.
    if (abs(_Thickness - 2) < 0.1) surfaceData.baseColor *= Dimmed(GetAbsolutePositionWS(posInput.positionWS), _Hearth, 0.045, -1);
    if (abs(_Thickness - 0.31) < 0.005) surfaceData.baseColor *= Dimmed(GetAbsolutePositionWS(posInput.positionWS), _Hearth, 0.05); // the smoker's sooty cloth (Drying.Smoker): the eye, wide open in the dark, drew it as new canvas
    if (abs(_Thickness - 0.55) < 0.01) surfaceData.baseColor = ByTheLamp(surfaceData.baseColor, GetAbsolutePositionWS(posInput.positionWS)); // the forked sticks others left on the shore (PlacesBuilder)
    // The pale stone on top of a cairn is for the night. By day it is grey quartz, and greyer where the sun is away: white, it shone like a bulb in every shade.
    float night = smoothstep(0.45, 0.28, SkyShare());
    if (abs(_Thickness) < 0.02) surfaceData.baseColor *= lerp(1, lerp(0.36, 0.6, _LightNet), smoothstep(0.2, 0.5, surfaceData.baseColor.g) * (1 - night));
#ifdef _DOUBLESIDED_ON
    if (abs(_Thickness - 0.25) < 0.01 && !input.isFrontFace) surfaceData.baseColor = lerp(float3(0.342, 0.285, 0.187), surfaceData.baseColor, 0.6); // the back of a fish print (PrintLine.Cotton as light): the ink comes through thin cotton paler
#endif
    if (abs(_Thickness - 0.25) < 0.01) surfaceData.baseColor *= lerp(0.6, 1, _LightNet); // as much as the scree they lie on (Ground.hlsl)
    bool boards = abs(_Thickness - 4) < 0.1, drinks = _Thickness > 3.5 && _Thickness < 6.5; // the boat's; with them its oars and the camp's poles (5) and all rope (6) (BoatBuilder.Skins, CampBuilder.Pole)
    bool bedding = _Thickness > 6.5; // 7: the bed, dry under its tent (CampBuilder.Skin)
    float pooled = 0;
    UNITY_BRANCH if (_Wetness > 0 && !bedding)
    {
        float wet = Wet(GetAbsolutePositionWS(posInput.positionWS));
        if (abs(_Thickness) < 0.02) surfaceData.baseColor *= lerp(1, 0.62, wet * (1 - night)); // the ways' cairns, white in all the grey
        if (abs(_Thickness - 2) < 0.1) surfaceData.baseColor *= lerp(1, 0.6, wet); // the ash (CampBuilder): powder drinks more than anything, wet it is nearly as dark as wet gravel
        float aslant = Pow4(1 - saturate(dot(surfaceData.normalWS, V)));
        if (drinks)
        {
            // Old grey wood and rope soak it up: dark all over, upright boards too, hemp yellow-brown, matt but for a sheen aslant, and the wood shows its red again. (The dark end of the picture makes half of these two thirds.) By Soak and Film the boards hardly darkened, under a grey veil of mirrored sky.
            surfaceData.baseColor *= lerp(1, _Thickness > 5.5 ? float3(0.23, 0.165, 0.095) : boards ? float3(0.3, 0.25, 0.205) : float3(0.36, 0.3, 0.25), wet);
            surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, min(surfaceData.perceptualSmoothness, 0.45), wet);
            surfaceData.specularOcclusion *= lerp(1, lerp(0.1, 0.5, aslant), wet);
            UNITY_BRANCH if (_Thickness < 5.5)
            {
                // On what lies level the rain stands: a film, long along the grain (v runs along it, 2.2 m to the picture). Its brightness is the angle's alone: from above dark wood shows through it, low towards the end of the boat it is the sky. One brightness from everywhere was mould.
                float3 level = normalize(input.tangentToWorld[2]);
                float2 lie = input.texCoord0.xy * 2.2;
                float fine = Grain(float3(lie.x * 22, lie.y * 3, 0.7));
                float film = wet * smoothstep(0.75, 0.97, level.y) * smoothstep(0.36, 0.66, Grain(float3(lie.x * 4, lie.y * 0.7, 0.3)) * 0.8 + fine * 0.2);
                level = normalize(level + (fine - 0.5) * (0.55 * input.tangentToWorld[0] + 0.25 * input.tangentToWorld[1])); // no water lies like glass on grain: what it mirrors, oar or side, ended on it in a ruled line
                surfaceData.normalWS = normalize(lerp(surfaceData.normalWS, level, film * 0.9));
                surfaceData.baseColor *= lerp(1, 0.8, film);
                surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, 0.88, film);
                surfaceData.materialFeatures |= MATERIALFEATUREFLAGS_LIT_SPECULAR_COLOR;
                surfaceData.specularColor = lerp(0.04, 0.025, film) * (1 - surfaceData.metallic) * held.y; // soot, marked as metal above, mirrors nothing when damp either: with the 4 % back the pot's hanger had white rings over the fire
                surfaceData.specularOcclusion = lerp(surfaceData.specularOcclusion, 0.9, film);
                // A few drops along the lower edge of the thwarts, 16.6 cm over the waterline: not between their boards nor on the transom. Many of one size were a row of rivets.
                float3 aboard = TransformWorldToObject(posInput.positionWS); // the boat's own height: it rolls
                float edge = (aboard.y - 0.1705) / 0.004;
                UNITY_BRANCH if (boards && abs(edge) < 1 && abs(aboard.z) < 1.8 && abs(aboard.z + 0.15) > 0.1 && abs(dot(level, TransformObjectToWorldDir(float3(0, 0, 1)))) > 0.8)
                {
                    float cell = lie.y / 0.033, own = frac(sin(floor(cell) * 12.99) * 43758.5);
                    float2 at = float2((frac(cell) - 0.3 - 0.4 * own) * 8, edge) / lerp(0.5, 1, frac(own * 17.3));
                    float drop = wet * step(0.6, own) * smoothstep(1, 0.8, length(at));
                    surfaceData.normalWS = normalize(lerp(surfaceData.normalWS, level + float3(0, at.y * 1.6 + 0.3, 0), drop));
                    surfaceData.baseColor *= lerp(1, 0.6, drop);
                    surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, 0.93, drop);
                    surfaceData.specularColor = lerp(surfaceData.specularColor, 0.06, drop);
                    surfaceData.specularOcclusion = lerp(surfaceData.specularOcclusion, 1, drop);
                }
            }
        }
        else Soak(wet, surfaceData.normalWS.y, 1, surfaceData.baseColor, surfaceData.perceptualSmoothness);
        // Rain gathers in the bottom of the boat, level however it rolls: at the most a finger's breadth over the floor boards, which lie 6.5 cm under its waterline.
        // Thin as it is one sees the brown boards through it; as clear water does, it mirrors a fiftieth from above and the sky only low over it (rowing boats after rain on photographs). With more it was a sheet of tin. What tells it for water is what stands in its mirror: dark where it sees the boat's side and thwarts, the sky between them.
        UNITY_BRANCH if (boards && _Rain.y > 0)
        {
            float3 at = TransformWorldToObject(posInput.positionWS);
            float deep = lerp(-0.11, -0.056, _Rain.y) - (posInput.positionWS.y - GetObjectToWorldMatrix()._m13) + 0.004 * (Grain(at * float3(5, 5, 2)) - 0.5);
            float pool = smoothstep(0, 0.002, deep) * step(0, surfaceData.normalWS.y);
            pooled = pool;
            surfaceData.baseColor *= lerp(1, 0.7, smoothstep(-0.025, 0, deep) * _Rain.y); // the wood drinks a finger's breadth above it
            float3 toEye = TransformWorldToObjectDir(V, false), top = at + toEye * (max(deep, 0) / max(V.y, 0.15)); // where the eye meets the water, not the wood under it
            surfaceData.baseColor *= lerp(1, float3(0.8, 0.7, 0.55) * exp(-max(deep, 0) * float3(14, 22, 38)), pool);
            float2 rings = 0;
            UNITY_BRANCH if (pool > 0 && _Rain.x > 0.01)
            {
                float wide = length(posInput.positionWS) * 0.001; // they go with the boat
                rings = RingLayer(top.xz, 0.23, 1, wide) + RingLayer(top.zx + 0.391, 0.16, 2, wide);
            }
            float2 sway = float2(Grain(float3(top.xz * 1.3, _TimeParameters.x * 0.12)), Grain(float3(top.zx * 1.3 + 0.4, _TimeParameters.x * 0.12))) - 0.5; // it never lies quite still in a boat
            rings += sway * 0.05;
            surfaceData.normalWS = normalize(lerp(surfaceData.normalWS, float3(0, 1, 0) + TransformObjectToWorldDir(float3(rings.x, 0, rings.y), false), pool * 0.96));
            surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, 0.94, pool);
            surfaceData.specularColor = lerp(surfaceData.specularColor, 0.02 + 0.03 * ByDay() * saturate(length(rings) * 1.5 - 0.05), pool);
            surfaceData.specularOcclusion = lerp(surfaceData.specularOcclusion, lerp(0.05, 0.42, PastTheRail(top, TransformWorldToObjectDir(reflect(-V, surfaceData.normalWS), false))), pool);
        }
        if (!drinks) surfaceData.specularOcclusion *= Film(wet, surfaceData.normalWS, -posInput.positionWS, surfaceData.perceptualSmoothness);
    }
    // The anchor's rope and the trap's cord (6.3: Anchoring.InWater): soaked brown under the lake's level and as far over it as hemp draws and waves reach.
    if (abs(_Thickness - 6.3) < 0.1)
    {
        float3 place = GetAbsolutePositionWS(posInput.positionWS);
        float drunk = smoothstep(0.17, 0.07, place.y + 0.08 * (Grain(place * 6) - 0.5)) * (1 - _Wetness);
        surfaceData.baseColor *= lerp(1, float3(0.19, 0.165, 0.135), drunk);
        surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, 0.6, drunk);
    }
    // The boat is solid by its own shade and the lake's mark, not by being bright: with inside, transom and far side in one grey it looked like glass. Measures as in Tools/make_boat.py: y up from the waterline, z to the bow.
    float shaded = 1;
    UNITY_BRANCH if (boards)
    {
        float3 at = TransformWorldToObject(posInput.positionWS), out_ = TransformWorldToObjectNormal(input.tangentToWorld[2]);
        if (out_.y < 0.5 && (out_.x * sign(at.x) > 0.12 || at.z < -1.8 && out_.z < -0.5)) // its outer side, or the transom's: wet a hand's breadth up, where the ripples reach
        {
            float lapped = smoothstep(0.02, -0.02, at.y - 0.085 + 0.05 * (Grain(at * 1.7) - 0.5));
            surfaceData.baseColor *= lerp(1, float3(0.34, 0.31, 0.27), lapped);
            surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, 0.55, lapped);
        }
        else // the inner side: the deeper below the gunwale, the less sky; under thwarts and knees least
        {
            float2 rise = max(0, float2(at.z / 1.95, -at.z / 1.9));
            shaded = lerp(1, 0.45, smoothstep(0.03, 0.36, 0.32 + 0.17 * rise.x * rise.x + 0.07 * rise.y * rise.y - at.y));
            surfaceData.specularOcclusion *= lerp(shaded, 1, pooled);
        }
    }
    // What the flames that lick round a hung pot throw on its bottom and its outer sides: their one light burns under its middle, where the sides are turned away from it, and they stayed black.
    float3 licked = 0;
    UNITY_BRANCH if (_HungPot.w > 0)
    {
        float3 off = GetAbsolutePositionWS(posInput.positionWS) - _HungPot.xyz;
        float far = length(off.xz);
        if (far < 0.16)
        {
            // Tongues of it, climbing with the flames: bright where one just licks, next to nothing between them.
            float tongue = Grain(float3(off.x * 2.6, off.y * 1.1 - _FireTime * 0.9, off.z * 2.6)) * 0.65 + Grain(float3(off.x * 6 + 0.3, off.y * 2.5 - _FireTime * 1.6, off.z * 6)) * 0.35;
            licked = _HearthTint.rgb * (_Hearth.w * 0.4 * (0.12 + smoothstep(0.42, 0.78, tongue)) * exp(-max(off.y + 0.06, 0) * 14) * smoothstep(0.24, 0.16, abs(off.y)) * saturate(saturate(-surfaceData.normalWS.y) + 0.8 * dot(surfaceData.normalWS.xz, off.xz) / max(far, 0.01)));
            // Bare metal has no colour of its own to light: it mirrors the flames, and only where they stand in the mirror. Lit like clay it looked painted orange.
            float3 mirrored = reflect(normalize(posInput.positionWS), surfaceData.normalWS);
            licked *= lerp(1, 1.1 * smoothstep(0.35, -0.45, mirrored.y), surfaceData.metallic);
        }
    }
    builtinData.bakeDiffuseLighting *= surfaceData.baseColor / was; // LitSurface has already lit the dry colour with the sky
    // _Thickness 0 marks the cairns by the ways (PlacesBuilder; tarp, linen, cut wood and moths have 0.2 and more; Lit itself reads it only where light passes through). By night, when Day.cs raises the sky's light, they stood like snowmen two stops over the path: one is enough to find them by.
    if (abs(_Thickness - 2) < 0.1) builtinData.bakeDiffuseLighting *= Taken(0.8); // the ash: a patch of snow after sunset
    if (drinks || bedding) builtinData.bakeDiffuseLighting *= OpenNight(1); // boat, oars, ropes and poles, like the gravel they lie on: after sunset they shone white
    // At dusk the side of the hull that faces the camp was as dark as the water behind it, and of the boat one saw a rim, like a ghost's. The pale beach before it lights what stands upright there.
    if (boards) builtinData.bakeDiffuseLighting *= shaded * (1 + (shaded < 1 ? 0 : 0.35) * (1 - abs(surfaceData.normalWS.y)) * smoothstep(0.3, 0.1, _SunWay.y) * (1 - night));
#ifdef _SWAY
    // The blanket on its rope: from dawn to dusk the sky's light is raised two- and threefold (Day.cs), and in the shade it glowed red, brighter than anything round it. OpenNight takes back only what is over 2.2; this the rest, down to noon's.
    builtinData.bakeDiffuseLighting *= OpenNight(1) * clamp(1.3 / max(_IndirectDiffuseLightingMultiplier, 0.01), 0.59, 1);
#else
    if (abs(_Thickness - 0.45) < 0.01) builtinData.bakeDiffuseLighting *= OpenNight(1); // the trader and his wares (TraderBuilder.Skin), like the hull they sit in
    if (abs(_Thickness - 0.25) < 0.01) builtinData.bakeDiffuseLighting *= OpenNight(1); // stones at the edge of a scree (PlacesBuilder.Fringe): by the plain sky they were snow on the evening's meadow
    if (abs(_Thickness - 0.38) < 0.01) builtinData.bakeDiffuseLighting *= OpenNight(input.texCoord0.y > 0.36 ? 0.7 : 1); // the trail signs, as white as the tent after sunset: the post like all old wood, the boards (the picture's upper rows) a little paler, for one must read them
    if (abs(_Thickness - 0.35) < 0.01) builtinData.bakeDiffuseLighting *= OpenNight(1); // the tent, and the tarpaulin on the trader's chest: mint white by all the raised sky, and by half of it still three times the boat's planks. Pale cloth is found without more
    // Canvas and bedding stay pale in the rain, while the ground round them turns dark: by night they lay there as if lit.
    if (abs(_Thickness - 0.35) < 0.01 || bedding) builtinData.bakeDiffuseLighting *= lerp(1, 0.45, _Wetness * night);
#endif
    // The bleached dead firs stood chalk white in the lake by night, brighter than the sky: by all its raised light under cloud, by the moon itself on clear nights. A quarter of the moon leaves them just under the moonlit rock; taken only from afar, they lit up as one came near.
#ifdef _TWIGS
    if (abs(_Thickness - 1) < 0.01) { builtinData.bakeDiffuseLighting *= Taken(1 + 0.5 * night); surfaceData.baseColor *= pow(0.25, night); }
#else
    // All that carries no mark of its own: thermos, pegs, pots, stump, hut, animals. By the whole raised sky the thermos shone mint and the lantern salmon between dark stones.
    if (abs(_Thickness - 1) < 0.01 || abs(_Thickness - 3) < 0.1) builtinData.bakeDiffuseLighting *= lerp(OpenNight(1), 1, _InHand);
    // And less where it is pale: the thermos' stopper was the one bright spot of a moonless camp.
    if (abs(_Thickness - 1) < 0.01) builtinData.bakeDiffuseLighting *= lerp(1, 0.35, night * (1 - _InHand) * smoothstep(0.2, 0.45, Luminance(surfaceData.baseColor)));
    if (abs(_Thickness - 0.42) < 0.01) builtinData.bakeDiffuseLighting *= Taken(1 + 0.5 * night); // the trunks that came down (PlacesBuilder.Bay), brown enough for all of the moon
#endif
    if (_Thickness < 0.1) builtinData.bakeDiffuseLighting *= _Thickness < -0.5 ? SkyShare() : pow(SkyShare(), lerp(1, 0.35, night)); // the cairns keep more than half of it: with none they were blacker than the path they mark, seen against the moon, with all of it lamps in the dusk
    UNITY_BRANCH if (abs(_Thickness) < 0.02 && night < 1) builtinData.bakeDiffuseLighting *= lerp(1, Crowded(), Among(GetAbsolutePositionWS(posInput.positionWS).xz, 1).y * (1 - night)); // under firs no more of the sky than the trunks get
    // -1 marks the chalk on the practice cliff (ChalkBuilder): it takes the light of the rock it lies on, by day what the sunlit ground throws back as well (Rock.hlsl), or it was a blue-grey stain in the shade.
    if (_Thickness < -0.5) builtinData.bakeDiffuseLighting += surfaceData.baseColor * _SunLight.rgb * (0.14 * saturate(_SunWay.y * 4));
    builtinData.bakeDiffuseLighting += surfaceData.baseColor * licked;
    // The lantern itself (3: CampBuilder.Skin). The light that has to reach over the ground stands in its middle, a thumb's length from the tubes: they and the cage burnt white. What looks at the flame takes no light but this:
    // orange-brown on the inner side, as on photographs, the outer side dark.
    UNITY_BRANCH if (abs(_Thickness - 3) < 0.1 && _LanternFlame.w > 0)
    {
        float3 flame = GetCameraRelativePositionWS(_LanternFlame.xyz) - posInput.positionWS;
        float far2 = dot(flame, flame), facing = dot(surfaceData.normalWS, flame) / sqrt(far2), turned = saturate(facing * 6 + 0.3);
        builtinData.emissiveColor += surfaceData.baseColor * float3(1, 0.47, 0.16) * (_LanternFlame.w * 0.013 * saturate(facing * 0.85 + 0.15) / (far2 + 0.0008));
        surfaceData.baseColor *= 1 - turned;
        surfaceData.metallic = max(surfaceData.metallic, turned); // black metal mirrors nothing
    }
#endif
}
