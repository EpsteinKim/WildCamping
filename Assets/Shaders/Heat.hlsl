#include "Assets/Shaders/Fire.hlsl"
#include "Assets/Shaders/SkyShare.hlsl"
#include "Assets/Shaders/Rain.hlsl"
#include "Assets/Shaders/Lamp.hlsl"
float4 _Hearth; // the fire's light (Campfire): xyz where, w candela
// Bend: how far the free end (the head; the hand has the tail) droops, in the mesh's own units (HotStone bends the mesh by it while held).
float4 _Bend;
// Curl: how far the tail lifts and turns aside as the skin below shrinks; Head: how far the head rises; _Bend.w: how much thinner the body drew
// (FishBend bends the mesh by them), in the mesh's own units.
float4 _Curl, _Head;

#ifdef _CHARRED
// x: burnt 0..1, y: glow 0..1, z: own offset into the noise, w: 1 for the loose coals, -1 for twigs
float4 _Burn;
float4 _Held; // a fish roasting before the fire (Camper, as in Flame.shader): the flames are low then and the coals carry the light
// The checks of charred wood, 20 cm of it (Tools/make_firewood.py): x crack, y where ash stays, zw slope across and along. Set by Campfire.cs.
TEXTURE2D(_Char);
SAMPLER(sampler_Char);
#endif
#ifdef _ROASTED
// Fried fish skin from a photograph (Tools/make_crisp_skin.py, Campfire): r fine bubbles, g deeper brown patches, b where fat shines. And the
// checks of char (Campfire, as for the wood) for the cracks of burnt skin.
TEXTURE2D(_Crisp);
SAMPLER(sampler_Crisp);
// The cooked skin of every fish in their shared layout, from a scan of grilled trout (Tools/make_cooked_skin.py, HotStone sets it): its own spots
// blurred out, each fish's own multiplied back in.
TEXTURE2D(_Cooked);
SAMPLER(sampler_Cooked);
TEXTURE2D(_Char);
SAMPLER(sampler_Char);
// Per flank: x wet, y cooked through, z browned. Low and High: corners of the mesh.
float4 _Left, _Right, _Low, _High;
// Eaten: how far each of three bites has come (the back behind the head, the back towards the tail, the belly); w 1 on the skeleton, which shows only where the flesh is gone.
// Spine: height of the backbone at the tail and at the snout, in fish lengths above Low; z 1 for white flesh, 0 for a trout's.
float4 _Eaten, _Spine;
// The same three bites on the other flank, after the fish is turned over (Camper's meal); 0 where it is not eaten there.
float4 _EatenFar;

// The three bites of one flank (`near` above 0 on it), in fish lengths outside them.
float Bites(float3 p, float3 at, float up, float3 eaten, float near)
{
    // Three bites (the back behind the head, the back towards the tail, the belly), each eaten from its head end on towards the tail
    // (z runs from the tail, 0, to the head, 1): the mouth begins behind the head, not as a band in the middle of the flank. The front of a bite
    // is round, furthest at the spine, nibbled into small arcs; the flesh tears unevenly along its flakes, not in a row of teeth.
    // Nothing straight: the ends and the face left along the spine are torn, as flakes come away unevenly (a plate with straight edges otherwise).
    float rag = Grain(p * _Low.w * 5 + 1.3) - 0.5;
    float3 lo = float3(0.44, 0.14, 0.14) + 0.03 * rag, hi = float3(0.80, 0.47, 0.80) - 0.03 * rag;
    float3 front = lerp(hi - 0.02, lo, saturate(eaten)) + 3 * up * up + 0.008 * abs(sin(up * 90 + Grain(p * _Low.w * 4) * 4));
    float3 away = max(max(lo - at.z, at.z - hi), front - at.z);
    float deep = up + 0.012 * (Grain(p * _Low.w * 7 + 5) - 0.5);
    // One eats the flank turned to the mouth, down to the bones: the other flank stays, and below, the belly is eaten only half way down, so
    // the skin of the lower side is still on. (A strip bare through both flanks read as a white plate.)
    float belly = (_High.y - _Low.y) * _Low.w * (0.36 + 0.08 * Grain(p * _Low.w * 6 + 2)); // nearly to the bottom: left half way it was a white band of flesh; now a torn strip of skin
    away = max(away, float3(max(-deep, -near), max(-deep, -near), max(max(deep, -deep - belly), -near))) - 0.004 + step(eaten, 0);
    return min(away.x, min(away.y, away.z));
}

// How far inside the flesh that is left, in fish lengths. Below 0 it has been eaten. Head and tail stay. First the flank that was towards the
// eye at the first bite (_Spine.w, Camper.Paint), then, turned over, the other (_EatenFar): the spine comes out, head and tail stay on the stick.
float Flesh(float3 p)
{
    float3 at = (p - _Low.xyz) * _Low.w;
    float up = at.y - lerp(_Spine.x, _Spine.y, at.z);
    float across = (p.x - (_Low.x + _High.x) * 0.5) * _Low.w * (_Spine.w < 0 ? -1 : 1);
    float torn = 0.012 * (Grain(p * _Low.w * 3) - 0.5) + 0.004 * Grain(p * _Low.w * 11);
    return min(Bites(p, at, up, _Eaten.xyz, across + 0.004), Bites(p, at, up, _EatenFar.xyz, -across + 0.004)) + torn;
}
#endif
#if defined(_ROASTED)
float Droop(float t) { float e = saturate((t - 0.6) / 0.4); return 0.3 * t * t + 0.7 * e * e; } // as HotStone.Sag: most of it in the last third
float Lift(float t) { float e = saturate((0.2 - t) / 0.2); return e * e; } // as HotStone.Sag: the last fifth, towards the tail
float Rise(float t) { float e = saturate((t - 0.85) / 0.15); return e * e; } // the head's last part
float3 Unbent(float3 p)
{
    float t = saturate((p.z - _Low.z) * _Low.w);
    p -= _Bend.xyz * Droop(t) + _Curl.xyz * Lift(t) + _Head.xyz * Rise(t);
    float2 mid = (_Low.xy + _High.xy) * 0.5;
    p.xy = mid + (p.xy - mid) / max(1 - _Bend.w, 0.5);
    return p;
}
float _Dim;       // how much less of fire and sun a fish held before the eye keeps, as the hand that holds it (1 - Bounce.Held); 0 elsewhere
float _HeatProbe; // checks only (GrillCheck.Probe): 1 no colour, 2 no mirror either, 3 no light from round about either, 4 no coat, transmission or glow either
// What a roast fish keeps of the light as the hand holding it does (Bounce): its colour turned down, so the light from round about it was lit
// with stays; its gleam with it. And, for the checks only, what lights it taken away part by part.
void Borne(inout SurfaceData surfaceData, inout BuiltinData builtinData)
{
    surfaceData.baseColor *= 1 - _Dim;
    builtinData.bakeDiffuseLighting *= 1 - _Dim; // the light from round about too: what it is lit with by Bounce (its probe) carried the fire as well, and the eaten flesh stayed white
    surfaceData.perceptualSmoothness *= saturate((0.85 - _Dim) / 0.85);
    if (_HeatProbe > 4.5) { surfaceData.baseColor = float3(1, 0, 1); return; } // checks: is this shader what draws it
    if (_HeatProbe > 0.5) surfaceData.baseColor = 0;
    if (_HeatProbe > 1.5) { surfaceData.metallic = 1; surfaceData.specularColor = 0; } // no colour and all metal: no mirror at all
    if (_HeatProbe > 2.5) builtinData.bakeDiffuseLighting = 0;
    if (_HeatProbe > 3.5) { surfaceData.coatMask = 0; surfaceData.transmissionMask = 0; builtinData.emissiveColor = 0; }
}
#else
float3 Unbent(float3 p) { return p; }
void Borne(inout SurfaceData surfaceData, inout BuiltinData builtinData) { }
#endif // back to the straight fish all the drawing is laid on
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

AttributesMesh ApplyMeshModification(AttributesMesh input, float3 timeParameters)
{
#ifdef _CHARRED
    if (abs(_Burn.w) < 0.5)
    {
        // Fire eats the corners of a split log first: the wedge grows round, uneven along its length (z), and a little shorter at the rims of its ends.
        float3 p = input.positionOS;
        float gone = smoothstep(0.1, 0.9, _Burn.x), far = max(length(p.xy), 1e-4);
        float left = 0.056 + 0.034 * (Grain(float3(_Burn.z, 0.3, p.z * 1.6 + _Burn.z)) - 0.5) + 0.012 * (Grain(p * 5 + _Burn.z) - 0.5);
        float within = far / pow(1 + pow(far / left, 4), 0.25);
        // The ends burn first: thin, uneven tips instead of the saw's flat cut. Every third log or so is eaten through in the middle and sags there.
        float along = abs(p.z) / 0.2, ragged = Grain(p * 7 + _Burn.z) - 0.5, tip = smoothstep(0.62, 1.02, along + ragged * 0.3);
        float through = step(0.5, frac(_Burn.z * 0.5)) * smoothstep(0.45, 0.85, _Burn.x), off = (p.z - 0.03) / 0.035, waist = exp(-off * off);
        input.positionOS.xy = p.xy * lerp(1, within / far, gone) * (1 - 0.62 * gone * tip) * (1 - 0.8 * through * waist * (0.8 + ragged));
        input.positionOS.z = p.z * (1 - 0.07 * gone * saturate(far / 0.06));
        input.positionOS.xyz -= TransformWorldToObjectDir(float3(0, 1, 0)) * (0.05 * through * saturate(1 - along));
    #ifdef ATTRIBUTES_NEED_NORMAL
        input.normalOS = normalize(lerp(input.normalOS, float3(p.xy / far, input.normalOS.z * 0.5), 0.6 * gone * smoothstep(0.6, 1.2, far / left) * step(abs(input.normalOS.z), 0.8)));
    #endif
    }
#endif
#if defined(_ROASTED) && defined(ATTRIBUTES_NEED_TEXCOORD0)
    // A cut piece burnt below curls its rim up off the stone by a few millimetres, as a charred fillet does: the black edge shows from above.
    if (_Spine.x < -0.5 && _Spine.y < 0.5)
    {
        float3 upOS = TransformWorldToObjectDir(float3(0, 1, 0)); // shortcut: millimetres in object space, right while FoodBuilder makes the pieces at scale 1
        float below = smoothstep(1.3, 1.8, upOS.x > 0 ? _Left.z : _Right.z); // the side whose normal is +x shows _Right (as in the surface below)
        float rim = 1 - smoothstep(0, 0.3, SAMPLE_TEXTURE2D_LOD(_BaseColorMap, sampler_BaseColorMap, input.uv0.xy, 0).a);
        input.positionOS += upOS * 0.0015 * below * rim * rim; // at 4 mm it floated off the stone
    }
#endif
    return input;
}

void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
    LitSurface(input, V, posInput, surfaceData, builtinData);
#if defined(_ROASTED) && defined(_ALPHATEST_ON)
    float3 here = Unbent(TransformWorldToObject(posInput.positionWS));
    float left = Flesh(here);
    clip(_Eaten.w > 0.5 ? -left : left);
#endif
#if (SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD) && (defined(_CHARRED) || defined(_ROASTED))
    float3 p = Unbent(TransformWorldToObject(posInput.positionWS));
    float3 up = TransformWorldToObjectDir(float3(0, 1, 0));
    float3 side = normalize(TransformWorldToObjectDir(input.tangentToWorld[2]));
#endif

#if defined(_CHARRED) && (SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD)
    float3 was = max(surfaceData.baseColor, 0.02);
    float3 q = p + _Burn.z;
    float fine = Grain(q * 6.1) * 0.6 + Grain(q * 13) * 0.4, facing = dot(side, up);
    float breath = 0.55 + 0.9 * Grain(q * 1.1 + float3(0, -_FireTime * 0.07, _FireTime * 0.05)), heat;
    if (_Burn.w > 0.5)
    {
        // The coals carry their own checks, ash and hollows (Tools/make_coals.py); blue says where they glow: between them, in the checks, underneath.
        float glows = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, input.texCoord0.xy).b;
        heat = _Burn.y * breath * glows;
        // While something roasts over them they carry the light: brighter, and breathing slowly (fish; _Held as in Flame.shader).
        if (_Held.w > 0) heat = _Burn.y * (0.75 + 0.5 * Grain(q * 0.8 + float3(0, _FireTime * 0.03, 0))) * 1.4 * glows;
        surfaceData.baseColor *= 1 - 0.5 * saturate(heat * 2); // no ash lies where it is red hot
    }
    else
    {
        // Wood scorches brown, then chars black from its edges on, and the char splits into blocks along the grain (z). Laid on from the side the face looks to.
        float3 to = abs(side), u = to.x > to.y && to.x > to.z ? float3(0, 1, 0) : float3(1, 0, 0), v = to.z > max(to.x, to.y) ? float3(0, 1, 0) : float3(0, 0, 1);
        float2x3 lay = float2x3(u, v);
        bool end = to.z > max(to.x, to.y);
        // Long narrow pieces along the grain in one place, small square ones where it burnt hottest: the same picture drawn out or drawn together.
        float broad = Grain(q * 1.3), hottest = end ? 1 : smoothstep(0.46, 0.58, Grain(q * 0.9 + 3.7) + (fine - 0.5) * 0.15);
        float2 at = mul(lay, q), dx = mul(lay, ddx(p)), dy = mul(lay, ddy(p)), narrow = float2(8.5, 1.7), square = float2(10, 5.2);
        float4 split = lerp(SAMPLE_TEXTURE2D_GRAD(_Char, sampler_Char, at * narrow, dx * narrow, dy * narrow), SAMPLE_TEXTURE2D_GRAD(_Char, sampler_Char, at * square, dx * square, dy * square), hottest);
        // A few deep cracks run far along it, across all the pieces.
        float deep = end ? 0 : smoothstep(0.022, 0.006, abs(Grain(float3(at.x * 3.2, at.y * 0.45, _Burn.z)) - 0.5));
        split.x = max(split.x, deep);
        float gone = _Burn.x * 2.6 - broad * 0.9 - fine * 0.25;
        float black = smoothstep(0, 0.22, gone), scorched = smoothstep(-0.22, 0.06, gone) * step(0.001, _Burn.x);
        // Pale ash lies on what looks up and round the burnt tips, in flakes; the flanks stay black.
        float lies = smoothstep(-0.1, 0.75, facing) + 0.5 * smoothstep(0.13, 0.19, abs(p.z));
        float ash = smoothstep(0.62, 0.92, split.y * 0.55 + broad * 0.45 + fine * 0.35 + (_Burn.x - 0.75) * 0.5) * saturate(lies) * (1 - split.x);
        surfaceData.baseColor *= lerp(1, float3(0.42, 0.27, 0.17), scorched);
        surfaceData.baseColor = lerp(surfaceData.baseColor, lerp(float3(0.014, 0.0125, 0.012), float3(0.36, 0.35, 0.335), ash) * (1 - 0.7 * split.x), black);
        surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, lerp(0.3, 0.05, ash), black);
        surfaceData.ambientOcclusion *= 1 - 0.6 * split.x * black;
        float2 lean = (split.zw * 2 - 1) * black * (1 - 0.6 * ash);
        surfaceData.normalWS = normalize(surfaceData.normalWS + TransformObjectToWorldDir(u) * lean.x + TransformObjectToWorldDir(v) * lean.y);
        // Rain soaks split wood as it does the boat's boards (Wet.hlsl); by numbers of its own it lay bone dry on wet gravel. What burns is dry.
        UNITY_BRANCH if (_Wetness > 0)
        {
            float wet = Wet(GetAbsolutePositionWS(posInput.positionWS)) * (1 - black) * saturate(1 - 4 * _Burn.y);
            surfaceData.baseColor *= lerp(1, float3(0.62, 0.52, 0.42), wet);
            surfaceData.specularOcclusion *= lerp(1, 0.4, wet);
        }
        // The checks are dark but where the wood itself is red: softly, in patches, underneath and at the ends, next to the coals.
        heat = black * _Burn.y * breath * saturate(0.6 - facing * 0.5) * (end ? 0.08 + 0.9 * split.x : 0.1 + split.x * 0.8) * smoothstep(0.44, 1.0, Grain(q * 2.3 + 0.4) * 0.8 + fine * 0.35 - facing * 0.4);
    }
    builtinData.bakeDiffuseLighting *= surfaceData.baseColor / was * OpenNight(1); // LitSurface has already lit the raw wood with the sky: charred logs were brick red by day. In the raised light of the dusk fresh split faces glowed, four times as bright as the gravel
    float dimmed = Dimmed(GetAbsolutePositionWS(posInput.positionWS), _Hearth, 0.016);
    surfaceData.baseColor *= dimmed; surfaceData.specularColor *= dimmed;
    if (abs(_Thickness - 0.55) < 0.01) surfaceData.baseColor = ByTheLamp(surfaceData.baseColor, GetAbsolutePositionWS(posInput.positionWS));
    // Deep red at the edge of the heat, yellow in the middle of it, and no blue at all: night takes colour away, and red with a little blue turned pink.
    float hot = 1 - exp(-1.6 * heat * heat);
    builtinData.emissiveColor += float3(1, 0.03 + 0.42 * hot * hot, 0) * hot * min(Shown(9000 * hot), 3.6) * 2.2 / GetCurrentExposureMultiplier();
#endif

#if defined(_BROTH) && (SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD)
    float2 at = TransformWorldToObject(posInput.positionWS).xz;
    float far = length(at), s, c;
    sincos(_Boil.z, s, c);
    float2 q = mul(float2x2(c, -s, s, c), at);
    // No noise finer than a third of the pot (the grain's finest cells are 1/32 of a unit; the pot is 2 across): a broth is smooth.
    float roll = Grain(float3(q * 0.15, _FireTime * 0.03)), small = Grain(float3(q * 0.3 + 3.1, _FireTime * 0.05));
    // A cup or a bowl (the disc's radius: 0.1 m the pot, 0.03 a cup) is calm: no rolling shades, only a hand's tremor. Its blobs looked like jam.
    float cupSize = saturate((0.07 - length(TransformObjectToWorldDir(float3(1, 0, 0), false))) / 0.03);
    roll = lerp(roll, 0.5, cupSize);
    // Simmering starts in a ring along the wall; a rolling boil breaks everywhere.
    // Bubbles only near the wall while it simmers; everywhere only when it really boils.
    float share = saturate(_Boil.x * 1.4 - 0.2) * lerp(smoothstep(0.6, 0.95, far), 1, saturate(_Boil.x * 1.6 - 0.6));
    float3 big = Bubbles(q, 0.34, share * 0.75, 1.5), fine = Bubbles(q + 5.3, 0.11, share, 2.3);
    float3 skin = big.z > 0 ? big : fine;
    float froth = smoothstep(0.62, 0.95, far * 0.75 + small * 0.45) * smoothstep(0.12, 0.7, _Boil.x) * _Broth.a;
    // Clear water shows the brass below it, darker with depth.
    // Clear water: the dark pot floor seen through it, barely moving; broth: its own colour, nearly even (no mud of cloud shadows).
    float peak = max(max(_Broth.r, _Broth.g), _Broth.b), sat = 1 - min(min(_Broth.r, _Broth.g), _Broth.b) / max(peak, 0.01);
#ifdef _SURFACE_TYPE_TRANSPARENT
    // What the veil gives back: white daylight on a golden broth's own colour read beige; squared, a strongly coloured one stays amber.
    float3 veil = lerp(_Broth.rgb, _Broth.rgb * _Broth.rgb * 1.6, 0.5 * smoothstep(0.35, 0.7, sat)) * lerp(1, 0.35, smoothstep(0.3, 0.55, sat)); // at half: at full it was pumpkin soup; a done, clear broth gives back half as much: it is seen into, not a cream
#else
    float3 veil = _Broth.rgb;
#endif
    float3 deep = lerp(float3(0.10, 0.075, 0.05) * (0.88 + 0.14 * roll), veil * (0.94 + 0.12 * roll), _Broth.a);
#ifndef _SURFACE_TYPE_TRANSPARENT
    // A liquid, not paint: darker towards the middle, where one looks deepest into it, lighter where it thins at the wall.
    deep *= lerp(0.6, 1.05, smoothstep(0.2, 1.0, far));
#endif
    // Small golden eyes of fat on a fish broth, gathering where it is still.
    // Eyes of fat: seen by their glint and thin rim, hardly by colour.
    float3 fat = Bubbles(q + 9.3, 0.14, 0.22 * saturate(_Boil.y * 1.5) * (1 - 0.6 * saturate(_Boil.x * 2)), 0.04) * (1 - skin.z); // a quiet done broth shows its eyes of fat
    float eyes = fat.z;
    deep = lerp(deep, deep * float3(1.08, 1.05, 0.95), eyes * 0.5);
    // A bubble is a clear film: its thin rim catches the light, its middle is the broth itself. Not a pebble shaded by its dome.
    deep *= 1 + skin.z * (0.3 * smoothstep(0.8, 1.4, length(skin.xy)) - 0.05);
    surfaceData.baseColor = lerp(deep, deep * 0.6 + float3(0.3, 0.26, 0.2), froth * 0.4); // a rim of foam, not a grey skin over it all
    builtinData.bakeDiffuseLighting *= surfaceData.baseColor; // LitSurface has already lit the white material with the sky
    surfaceData.perceptualSmoothness = max(lerp(0.95, 0.7, froth), eyes); // a sharp mirror, the fat sharpest
    surfaceData.ambientOcclusion *= 0.55; // deep in a pot little sky reaches the water: it mirrors the dark wall, not a white sky
    surfaceData.metallic = 0;
    float e = 0.15, w = (0.3 + _Boil.x * 2) * lerp(1, 0.2, cupSize);
    float2 wave = float2(Grain(float3((q + float2(e, 0)) * 0.3, _FireTime * 0.3)), Grain(float3((q + float2(0, e)) * 0.3, _FireTime * 0.3))) - Grain(float3(q * 0.3, _FireTime * 0.3));
    // A rolling boil heaves in the middle: a dome wells up there, wandering and pulsing, and the broth runs off it to the wall.
    float2 well = q - 0.25 * float2(sin(_FireTime * 0.7), cos(_FireTime * 0.9));
    float heave = smoothstep(0.45, 0.85, _Boil.x) * exp(-dot(well, well) / 0.3) * (0.7 + 0.3 * sin(_FireTime * 5.3));
    float2 slope = mul(transpose(float2x2(c, -s, s, c)), (skin.z > 0 ? skin.xy * 0.12 : -wave * w + fat.xy * 0.25) + well * heave * 1.4); // a fat eye's rim bends the mirror
    float3 steep = normalize(TransformObjectToWorldDir(float3(1, 0, 0)) * slope.x + TransformObjectToWorldDir(float3(0, 1, 0)) + TransformObjectToWorldDir(float3(0, 0, 1)) * slope.y);
    // The lights see a flatter surface: a broth scatters light from inside, it is never black on the side of a wave away from the fire
    // (a rolling boil showed black streaks like oil). The steep one bends what is seen through it.
    // The eyes of fat keep their whole curve for the lights: thin round rims that shine.
    float2 fatSlope = mul(transpose(float2x2(c, -s, s, c)), fat.xy * 0.25);
    surfaceData.normalWS = normalize(lerp(TransformObjectToWorldDir(float3(0, 1, 0)), steep, 0.3) + (TransformObjectToWorldDir(float3(1, 0, 0)) * fatSlope.x + TransformObjectToWorldDir(float3(0, 0, 1)) * fatSlope.y) * 0.7);
#ifdef _SURFACE_TYPE_TRANSPARENT
    // Seen into, as the stream is (StreamWater.hlsl): floor, wall and the pieces under the line, bent a little by the waves, dimmed by what
    // the broth swallows and veiled by what it scatters. What stands in front of the water is never looked up in it.
    float own = posInput.linearDepth, ray = length(posInput.positionWS) / max(own, 0.01);
    float through = max(0, LinearEyeDepth(LoadCameraDepth(posInput.positionSS), _ZBufferParams) - own);
    float2 tilt = mul((float3x3)UNITY_MATRIX_V, steep - normalize(TransformObjectToWorldDir(float3(0, 1, 0)))).xy;
    tilt *= min(1, 0.12 / max(length(tilt), 1e-4)) * lerp(1, 0.3, cupSize); // a rolling boil bent it on to the dark undersides of the pieces, in black patches
    float2 bent = posInput.positionNDC + tilt * through * 0.25 / max(own, 0.1);
    float there = LinearEyeDepth(LoadCameraDepth(saturate(bent) * _ScreenSize.xy), _ZBufferParams) - own;
    if (there < 0.003 || there > through * 2 + 0.02) bent = posInput.positionNDC; // nor what lies beyond a cup's thin wall
    float path = through * ray; // the veil by the depth straight below; only the picture is bent
    // Swallowed by its own colour: clear water almost nothing; a tea of berries bright red where thin, deep red in the middle; a broth amber with depth.
    float3 swallow = float3(1.2, 0.6, 0.6) + _Broth.a * (40 * max(0, -log(_Broth.rgb / max(peak, 0.01) + 0.02)) + 10 * -log(max(peak, 0.05))) * (1 - 0.6 * smoothstep(0.4, 0.7, peak)); // a pale broth swallows less than a dark tea: pale straw only where it is deep
    swallow *= lerp(1, 7.5, smoothstep(0.28, 0.18, peak) * smoothstep(0.6, 0.8, sat)); // bilberries dye like ink: the centimetre left after a sip was pink milk over the sunlit bottom of the cup, and at 3.5 a neon disc
    // Veiled by what floats in it: fish and its fat (a pale colour) cloud it, one sees 2 to 3 cm in; teas of berries, mushroom or garlic stay clear;
    // golden, done broth is clearer than the cloudy one, so its amber comes from the depth.
    float cloud = 60 * smoothstep(0, 0.9, _Broth.a) * smoothstep(0.25, 0.5, peak) * lerp(1, 0.05, smoothstep(0.3, 0.55, sat)); // done, a clear fish broth: the copper wall going down and the pieces sinking into it; the cloudy one stays as it was
    float cover = saturate(max(1 - exp(-path * cloud), froth * 0.8 + skin.z * 0.3)); // foam and bubble skins stand on it
    // Where it meets the wall and the pieces: a broth draws a thin dark line, clear water a bright one (below).
    float rim = (1 - smoothstep(0.0008, 0.0025, path)) * smoothstep(0.2, 0.5, _Broth.a);
    builtinData.emissiveColor += SampleCameraColor(bent, 0) * exp(-1.6 * path * (swallow + cloud)) * (1 - cover) * (1 - 0.6 * rim) / GetCurrentExposureMultiplier(); // what lies in it was lit through it too, from above: down and up again (by firelight a brown film lay over the whole floor)
    // (A mirror of the pot's wall, followed to it in the pot's space, was tried: from the cook's eye the water mirrors the sky over the rim, and
    // the wall only in a thin band by the far side, where it drew bright cracks. The sky comes from HDRP's own reflection.)
    // Just inside it clear water curls up the wall and catches the fire's light: a thin bright line by night, lost in the day's light.
    float curl = smoothstep(0.001, 0.0025, path) * (1 - smoothstep(0.003, 0.006, path)) * (1 - smoothstep(0.3, 0.7, _Broth.a)) * smoothstep(0.86, 0.95, far); // at the wall only: round every piece it drew chalk outlines
    float3 toFire = GetAbsolutePositionWS(posInput.positionWS) - _Hearth.xyz;
    float3 fireLit = float3(1, 0.5, 0.2) * _Hearth.w / (dot(toFire, toFire) + 0.25) * 0.08 * GetCurrentExposureMultiplier();
    fireLit /= 1 + fireLit.r / 0.8;
    builtinData.emissiveColor += fireLit * curl * (0.6 + 0.4 * Grain(float3(q * 0.4, _FireTime * 0.1))) / GetCurrentExposureMultiplier();
    surfaceData.baseColor *= cover;
    builtinData.bakeDiffuseLighting *= cover;
    builtinData.opacity = 1;
#endif
#endif

#if defined(_ROASTED) && (SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD)
    if (_Eaten.w > 0.5)
    {
        // Bones with shreds of flesh on them.
        float shred = smoothstep(0.56, 0.7, Grain(p * _Low.w * 9));
        float3 meat = lerp(float3(0.80, 0.64, 0.52), float3(0.84, 0.78, 0.68), _Spine.z); // cooked flesh is moist and off-white, a trout's a little pink
        surfaceData.baseColor = lerp(float3(0.74, 0.67, 0.53), meat, shred);
        surfaceData.perceptualSmoothness = lerp(0.35, 0.5, shred);
        surfaceData.metallic = 0;
        Borne(surfaceData, builtinData);
        return;
    }
    #ifdef _DOUBLESIDED_ON
    if (!input.isFrontFace && dot(_Eaten.xyz + _EatenFar.xyz, 1) > 0 && (p.z - _Low.z) * _Low.w > 0.12 && !((1 - smoothstep(0.08, 0.2, abs((p.x - _Low.x) / (_High.x - _Low.x) * 2 - 1))) * smoothstep(0.5, 0.8, abs(side.x)) > 0.5)) // not the fins: thin sheets in the middle plane, seen from behind they drew as white triangles of flesh // the bites begin at 0.14 (Bites): the tail's other side, seen from behind, drew as pale flesh. Not by the way to the bite: the far skin lies further behind it, and showed as dark holes
    {
        // Looking past a bite at the inside of the far skin: show the bitten face of the flesh that lies in between.
        float3 ray = TransformWorldToObjectDir(V), cut = p;
        float stride = 0.01 / _Low.w;
        bool open = false;
        for (int i = 0; i < 28 && !open; i++) { cut += ray * stride; open = Flesh(cut) < 0; }
        for (int k = 0; k < 4; k++) { stride *= 0.5; cut -= ray * (Flesh(cut) < 0 ? stride : -stride); }
        float g = 0.004 / _Low.w, f = Flesh(cut);
        float3 slope = float3(Flesh(cut + float3(g, 0, 0)), Flesh(cut + float3(0, g, 0)), Flesh(cut + float3(0, 0, g))) - f;
        float3 q = (cut - _Low.xyz) * _Low.w;
        float up = q.y - lerp(_Spine.x, _Spine.y, q.z), flake = abs(frac((q.z + abs(up) * 0.8 + 0.02 * Grain(cut * _Low.w * 7)) * 42) - 0.5) * 2;
        float3 meat = lerp(float3(0.40, 0.31, 0.22), float3(0.42, 0.36, 0.27), _Spine.z); // a warm cream, darker than a page: held close the camera opens for the fish (GrillCheck.ProbeEat: the exposure went from 0.43 to 1.09 as its colour was taken away), so only its colour against the skin's tells, and at 0.56 it burnt out white beside the brown skin
        meat *= lerp(0.55, 1, smoothstep(0.05, 0.45, flake)) * (0.8 + 0.4 * Grain(cut * _Low.w * 11)); // flakes that shade one another
        float3 was = max(surfaceData.baseColor, 0.03);
        surfaceData.baseColor = open ? meat : meat * 0.75; // a ray that missed the bitten face: flesh in shadow, not black (it drew black and white teeth)
        builtinData.bakeDiffuseLighting *= min(surfaceData.baseColor / was, 3); // lit with the sky before its colour was changed; at most three times: over the dark inside of the skin it was twenty, a white bar before the eye by night
        surfaceData.normalWS = open && dot(slope, slope) > 1e-12 ? normalize(TransformObjectToWorldNormal(-slope)) : V;
        surfaceData.geomNormalWS = surfaceData.normalWS;
        surfaceData.perceptualSmoothness = 0.55; // moist
        surfaceData.metallic = 0;
        Borne(surfaceData, builtinData);
        return;
    }
    #endif
    float3 at = (p - _Low.xyz) / (_High.xyz - _Low.xyz);
    float high = at.y * 2 - 1, mottle = Grain(p * _Low.w * 5), speck = Grain(p * _Low.w * 17);
    // Which flank by place across the fish (x), not by the normal: a new mesh may face its normals either way (a whole fish's burnt side once showed
    // the other side's colours). A cut piece lies on the stone, so there the normal says it.
    float sx = lerp((at.x * 2 - 1) * 4, side.x, step(_Spine.x, -0.5));
    float3 flank = lerp(_Left.xyz, _Right.xyz, smoothstep(-0.25, 0.25, sx + (mottle - 0.5) * 0.3));
    // Fins and the tail are thin: cooked through from either side, they dry and brown with the side below (on the stone the tail stayed raw blue).
    // A fin by what it is, a thin sheet in the middle plane, not by height (by height it took the lower fifth of the belly for a fin: a silver strip).
    float finny = saturate(max((1 - smoothstep(0.08, 0.2, abs(at.x * 2 - 1))) * smoothstep(0.5, 0.8, abs(side.x)), (0.22 - at.z) * 7));
    flank = lerp(flank, max(_Left.xyz, _Right.xyz), finny * step(-0.5, _Spine.x));
    // A whole fish: the flank turned to the coals browns first, and its colour creeps round the lower edge on to the flank that is seen,
    // the higher the further it has gone, so a glance tells how the side below is doing.
    float3 under = sx > 0 ? _Left.xyz : _Right.xyz;
    float fireSide = saturate(-normalize(input.tangentToWorld[2]).y * 1.5 + 0.2); // towards the coals below (or the stone)
    float3 midW = TransformObjectToWorld((_Low.xyz + _High.xyz) * 0.5);
    float3 tallW = TransformObjectToWorldDir(float3(0, (_High.y - _Low.y) * 0.5, 0), false);
    float rise = dot(posInput.positionWS - midW, tallW) / max(dot(tallW, tallW), 1e-10); // -1 at the belly, 1 at the back
    float fromLow = 1 - (tallW.y > 0 ? -rise : rise); // 0 at the lowest edge, 2 at the highest
    float wrap = (1 - smoothstep(-0.08, 0.08, fromLow - min(saturate(under.z) * 1.1 + saturate(under.y) * 0.8, 0.8) - (mottle - 0.5) * 0.15)) * step(-0.5, _Spine.x);
    // Held flat over the coals, the side below shows all round the edge of the side above, back and belly both: from the player's eye that rim
    // is all one sees of it, and it must say "turn now" and "it is burning" (from above the fish looked pale while the side below charred).
    float flat = 1 - abs(normalize(tallW).y);
    // Burning below, black patches climb from the rim, further and more torn the longer it goes on: "too long" and "burnt" are two pictures.
    float burning = smoothstep(1.3, 1.8, under.z);
    float reach = min(saturate(under.z) * 0.5 + saturate(under.y) * 0.25, 0.42) + 0.33 * burning + (mottle - 0.5) * lerp(0.06, 0.3, burning);
    wrap = max(wrap, flat * step(-0.5, _Spine.x) * smoothstep(0.98 - reach, 1.02 - reach, abs(rise)));
    // The rim as the eye sees it: where the flank curves away from the view it is the side below that shows. The bounds' rise reached the
    // body's edge only mid-length (fins make the bounds tall), so by the head and tail no rim was seen.
    float edgeV = 1 - abs(dot(input.tangentToWorld[2], V));
    wrap = max(wrap, flat * step(-0.5, _Spine.x) * smoothstep(0.78 - reach, 0.86 - reach, edgeV + (mottle - 0.5) * 0.08));
    // A cut piece on the stone: watched from above, its flesh turns opaque from below, a pale band creeping in from the rim (its picture's alpha
    // is 0 there) as far as the side underneath has cooked; real cooks read it so, and the side below is otherwise hidden.
    float creep = min(saturate(under.y) * 0.3 + saturate(under.z) * 0.12, 0.45); // a steak: 4 or 5 mm in from the rim when the side below is done
    wrap = max(wrap, (1 - step(-0.5, _Spine.x)) * (1 - smoothstep(creep - 0.04, creep + 0.12, builtinData.opacity + (mottle - 0.5) * 0.05)) * step(0.02, creep));
    // Blended, not scaled: held half flat (wrap 0.6) the band kept 60 % of the cooking below and fell under the done line, so no rim showed.
    // On a cut piece the band from the rim only turns the flesh opaque: drawn brown and black it was a pen outline round a white board.
    flank.yz = lerp(flank.yz, max(flank.yz, under.yz * lerp(float2(1, 1.3), float2(1, 0), step(_Spine.x, -0.5))), saturate(wrap * 1.6)); // a little browner than it is, so the band is seen at a glance
    // What browns and burns is the side lying on the stone: on the cut piece's walls black only in the lowest millimetres, then brown and gold
    // fading upward over a third of its thickness to white, unevenly (the thickness runs along x; the stone is below, wherever x points).
    float3 upOS = TransformWorldToObjectDir(float3(0, 1, 0));
    float lift = saturate(abs(p.x - (upOS.x > 0 ? _Low.x : _High.x)) / max(_High.x - _Low.x, 1e-5));
    float wall = (1 - step(-0.5, _Spine.x)) * step(_Spine.y, 0.5) * (1 - smoothstep(0.5, 0.85, abs(side.x)));
    flank.yz = lerp(flank.yz, max(flank.yz, float2(under.y, saturate(under.z) * 1.2 * (1 - smoothstep(0, 0.36, lift + (Grain(p * _Low.w * 9 + 4) - 0.5) * 0.12)))), wall);
    // A cut piece seen from above turns pale and matt from below upward with the heat the stone gives it, the thin rim first: once it is brown
    // below, nothing raw is left on top (a burnt underside under raw red flesh is not how fish cooks). The top itself does not brown.
    float cutFish = (1 - step(-0.5, _Spine.x)) * step(_Spine.y, 0.5);
    // A steak is 3 cm thick: done below, its top is still raw but for the rim (above) and a little dulled; it is done through only once turned.
    flank.y = max(flank.y, cutFish * saturate(saturate(under.y) * 0.15 + saturate(under.z) * 0.1) * (0.85 + 0.15 * (1 - saturate(builtinData.opacity))));

    float3 skin = surfaceData.baseColor;
    float onStoneEarly = step(_Eaten.w, -0.5);
    float eyeMatt = 0;

    // Cooking turns the skin dull and creamy, then gold from the thin parts inwards, then black in spots that join up.
    float3 done = lerp(skin, dot(skin, 0.33) * 0.8 + float3(0.24, 0.185, 0.105), 0.65);
    // A cut piece (_Spine.x below 0, see HotStone) keeps its own drawing: the flakes, the scales, the gills. Its picture says in alpha how near the edge it is.
    float cutPiece = step(_Spine.x, -0.5);
    done = lerp(done, lerp(skin, skin * 0.5 + float3(0.33, 0.275, 0.19), 0.75), cutPiece);
    // A mushroom (_Spine.y 1 on a cut piece) gives off its juice: darker, browner, see-through at the thin parts, and wet.
    float shroom = cutPiece * step(0.5, _Spine.y);
    done = lerp(done, skin * float3(0.70, 0.55, 0.38) * (0.85 + 0.3 * mottle), shroom);
    float thin = saturate(abs(high) - 0.55) * 1.1 + saturate(abs(at.z * 2 - 1) - 0.65) * 1.4 + (1 - saturate(builtinData.opacity)) * (0.25 + 0.6 * mottle) * cutPiece;
    thin *= lerp(1, 0.5 + 0.5 * saturate(mottle * 1.6), cutPiece); // the rim of a cut piece browns first, along its length, not in rust-coloured specks
    // A whole fish browns evenly, as wood does, darker along the back, the belly, the fins and the tail.
    float brown = flank.z * lerp(0.85 + 0.3 * mottle, 0.9 + 0.2 * mottle, cutPiece) + flank.z * thin * lerp(1.5, 0.5, cutPiece); // the thin parts, fins and tail and belly edge, go first
    // On the hot stone (_Eaten.w -1, HotStone) the side that lay on it was seared by touch, not by radiant heat: once cooked it shows gold
    // although its browning (the sim's) is still low; read from above at noon it was grey dough. The look only, up to golden.
    float onStone = step(_Eaten.w, -0.5);
    // The side above has cooked 0 (the stone does not cook through), so only what lay on it turns: golden by the time the game says done (0.75).
    brown = lerp(brown, max(brown, lerp(0.4, 0.95, cutPiece) * smoothstep(0.35, 0.8, flank.y)), onStone * (1 - cutPiece * step(0.5, _Spine.y))); // a steak's face lay flat on it all over: golden brown (at 0.4 it read cream at noon)
    brown *= lerp(1, 0.86 + 0.28 * Grain(p * _Low.w * 2.2 + 3), cutPiece); // seared on the stone the crust is even, darker only at the edges: wider, the flesh went pale with black blotches like granite
    // A whole fish keeps its markings through the fire: the skin dulls to tan and the spots stay dark, then it all goes gold and brown over them.
    float whole = 1 - cutPiece;
    // Cooked, a whole fish loses its colours: the pink stripe and the spots fade into a matt, pale, opaque skin, only their shadow left.
    done = lerp(done, lerp(skin * float3(0.48, 0.46, 0.44) + float3(0.08, 0.075, 0.065), dot(skin, 0.333) * 0.4 + float3(0.15, 0.14, 0.12), 0.8), whole);
    // Raw, a whole fish is wet bright silver, a little blue.
    float3 colour = lerp(lerp(skin, skin * float3(0.72, 0.74, 0.78), whole * (1 - onStoneEarly)), done, saturate(flank.y * 1.5)); // raw silver grey: at 1.2 times its picture it was porcelain by the fire at dusk, the whitest thing in the picture, and at 1.0 still 0.59 of white // on the stone at noon, brightened, it burnt out to white paper
    // On the stick the heat comes through from below: the skin seen goes dull, its pink and its wet shine fading, from a third of the side below on
    // (by day the side seen stayed raw silver until the turn, and the cook could not see it coming).
    float through = whole * (1 - onStoneEarly) * smoothstep(0.08, 0.5, under.y) * (1 - saturate(flank.y * 1.5));
    colour = lerp(colour, lerp(colour, dot(colour, 0.333).xxx, 0.3) * float3(0.94, 0.93, 0.9), through); // dull, still silver grey with its marks: yellowed, the turn was the same gold as done by firelight
    // Gold first, then deep brown where it is thin or has lain longest, then black.
    // A whole fish goes golden brown, not salmon: the gold laid over the skin's own light and dark, so spots and scales still show.
    float lum = dot(skin, 0.333);
    // Done by the cooking alone (the game says done at cooked 0.75, browned or not): a dry pale tan, darker along the back.
    // Darker by value than the raw silver, not only warmer: by firelight, where every colour is the fire's, raw and done read apart by
    // lightness alone (a stop between them; at the same lightness they looked alike).
    colour = lerp(colour, lerp(float3(0.36, 0.27, 0.17), float3(0.23, 0.165, 0.10), smoothstep(-0.2, 0.75, high)) * (0.7 + 0.3 * lum), whole * 0.92 * smoothstep(0.45, 0.75, flank.y)); // whole by 0.75, where the game says done
    colour *= lerp(1, 0.62, whole * smoothstep(0.45, 0.75, flank.y)); // and the skin's own light and dark (the local contrast below) kept, a stop down in all
    // Golden only by the browning: clearly browner than done.
    colour = lerp(colour, lerp(float3(0.60, 0.36, 0.12), lerp(float3(0.30, 0.13, 0.02), float3(0.13, 0.045, 0.012), smoothstep(-0.2, 0.75, high)) * (0.7 + 0.3 * lum), whole), smoothstep(lerp(0.1, 0.25, whole), lerp(0.7, 0.8, whole), brown) * lerp(0.8, 0.92, whole));
    // The game says a side is done at cooked 0.75, browned or not: by then it must look done, golden, so the gold comes with the cooking too.
    // The flank line and the tail stay darker, so that it is never one even tan.
    float flankLine = whole * (1 - smoothstep(0.015, 0.05, abs(high - 0.08))) * smoothstep(0.3, 0.8, max(brown, flank.y - 0.5));
    colour *= 1 - 0.25 * flankLine - 0.3 * whole * smoothstep(0.75, 0.95, at.z) * smoothstep(0.4, 0.9, max(brown, flank.y - 0.4));
    colour = lerp(colour, lerp(float3(0.33, 0.15, 0.04), float3(0.20, 0.11, 0.04) * (0.7 + 0.6 * lum), whole), smoothstep(lerp(0.6, 0.75, whole), lerp(1.25, 1.3, whole), brown + (speck - 0.5) * 0.25) * 0.85);
    // Done through, the skin splits across the flank here and there and the pale flesh shows in the tears.
    float tear = whole * smoothstep(0.75, 0.95, flank.y) * (1 - smoothstep(1.2, 1.5, brown)) * saturate(1 - abs(high) * 1.5)
        * smoothstep(0.88, 0.95, 1 - abs(frac(at.z * 9 + Grain(p * _Low.w * 3) * 0.8) - 0.5) * 2);
    // Short splits across the body, not long pale scratches: each a few millimetres, with golden edges, the flesh in it a little lighter, not white.
    float split = smoothstep(0.66, 0.74, Grain(p * _Low.w * 6 + 7));
    colour *= 1 - 0.25 * tear * smoothstep(0.58, 0.68, Grain(p * _Low.w * 6 + 7)) * (1 - split); // the edge, crisper and darker
    colour = lerp(colour, float3(0.62, 0.48, 0.32) * (0.85 + 0.3 * mottle), tear * split * 0.85);
    colour = lerp(colour, lerp(float3(0.11, 0.04, 0.012), float3(0.09, 0.05, 0.025), whole), smoothstep(lerp(1.1, 1.3, whole), lerp(1.6, 1.6, whole), brown + (speck - 0.5) * 0.45) * 0.9); // a dark brown, never rust
    // The skin's own picture shows through the roast: its lightness against a blurred one (a high mip of the same map) keeps eye, gill cover,
    // mouth, spots and scales drawn in the gold and the brown, for any species, by its maps alone.
    float own = dot(SAMPLE_TEXTURE2D(_BaseColorMap, sampler_BaseColorMap, input.texCoord0.xy).rgb, 0.333) / max(0.02, dot(SAMPLE_TEXTURE2D_LOD(_BaseColorMap, sampler_BaseColorMap, input.texCoord0.xy, 6).rgb, 0.333));
    colour *= lerp(1, clamp(pow(own, 1.3), 0.5, 1.5), whole * smoothstep(0.2, 0.6, max(brown, flank.y - 0.4)));
    colour = lerp(colour, float3(0.2, 0.11, 0.04) * clamp(pow(own, 1.2), 0.5, 1.5), whole * finny * smoothstep(0.05, 0.45, flank.y) * 0.75); // fins and tail brown with the side below from a third on: what the cook sees change first
    colour *= lerp(1, 0.5, whole * finny * smoothstep(0.4, 0.9, flank.y)); // the fins dry and brown first: early on the stick, something has begun // cooked fins dry thin and dark brown, as on the skewered fish of the photographs (at half, one still stood pale below a fish by night)
    // Blisters: small dark raised spots in the browning skin.
    float blister = whole * smoothstep(0.78, 0.86, Grain(p * _Low.w * 9 + 2)) * smoothstep(0.5, 0.9, brown);
    colour *= 1 - 0.45 * blister * fireSide; // dark blisters only on the side the fire reached
    // A mushroom browns by darkening what it is, so that its gills and skin still show: chestnut, then nearly black.
    float3 fried = lerp(skin, done, saturate(flank.y * 1.5)) * lerp(1, float3(0.58, 0.44, 0.32), smoothstep(0.1, 0.9, brown));
    fried *= lerp(1, 0.35, smoothstep(0.9, 1.6, brown + (speck - 0.5) * 0.4));
    colour = lerp(colour, fried, shroom);
    // Golden skin keeps patches of silver low on the flank, and the back goes darkest.
    float keep = whole * smoothstep(0.55, 0.8, mottle) * saturate(-high * 1.5 + 0.3) * (1 - smoothstep(0.9, 1.4, brown)) * smoothstep(0.3, 0.7, brown);
    colour = lerp(colour, skin * float3(1.1, 1.1, 1.15) * 0.8 + float3(0.06, 0.05, 0.03), keep * 0.1);
    colour *= lerp(1, 0.8, whole * smoothstep(0.25, 0.7, high) * smoothstep(0.3, 0.9, brown)); // honey low on the flank, chestnut along the back
    // The cooked skin from the scan of real grilled trout, the fish's own light and dark (spots, side line, dark back, pale belly) multiplied in:
    // five rounds of formulas gave felt, clay, camouflage. Gold at done, the scan's char coming in with the browning; burnt goes on below.
    // Not the same two islands of char on both flanks and on every fish: the scan shifted along the fish (v) by the side and by the fish's size.
    float2 cuvS = input.texCoord0.xy + float2(0, (sx > 0 ? 0.045 : -0.035) + (frac(_Low.w * 7.31) - 0.5) * 0.05);
    float3 scanCook = SAMPLE_TEXTURE2D(_Cooked, sampler_Cooked, cuvS).rgb;
    float3 scanBase = SAMPLE_TEXTURE2D_LOD(_Cooked, sampler_Cooked, cuvS, 4).rgb;
    float useScan = whole * (1 - shroom) * step(0.02, dot(scanCook, 1));
    // Its islands of char strewn evenly read as a leopard: only about a third of them stay (by a noise of their own size), the others are lifted
    // to the skin round them; larger ones come where it lay on the stone (below, with the field).
    float3 scanWide = SAMPLE_TEXTURE2D_LOD(_Cooked, sampler_Cooked, cuvS, 6).rgb; // wider than the islands (at LOD 4 they were their own blur)
    float isle = saturate(dot(scanWide - scanCook, 0.333) * 5);
    float keepIsle = smoothstep(0.58, 0.66, Grain(p * _Low.w * 7 + 21));
    scanCook = lerp(lerp(scanCook, scanWide, isle), scanCook, keepIsle);
    scanBase = lerp(lerp(scanBase, scanWide, saturate(dot(scanWide - scanBase, 0.333) * 5)), scanBase, keepIsle);
    // Silver and bronze, not mustard: a third of the yellow out of the scan's gold, its char islands softened (brown along the back, on the ridges and
    // where it lay on the stone instead), and each fish's own silver let through on the lower flank.
    float3 scanSoft = lerp(scanBase, scanCook, 0.5);
    scanSoft = lerp(dot(scanSoft, float3(0.3, 0.59, 0.11)).xxx, scanSoft, 0.67);
    float3 scanned = lerp(max(scanBase * 1.1, scanSoft), scanSoft, smoothstep(0.2, 1.0, brown)) * clamp(own, 0.5, 1.5);
    scanned *= lerp(1, 0.82, smoothstep(0.3, 0.8, high)); // brown along the back
    // Done to a turn it is golden brown, an amber crust, not mud: the scan's browns lifted and warmed while it is not yet near burnt (at noon on
    // the stick it read as charcoal, the user: one cannot tell when it is done). Dark stays for the edges, fins and near burnt (below).
    float golden = (1 - smoothstep(0.9, 1.25, brown)) * smoothstep(0.3, 0.8, flank.y);
    // Its blotches small and along the scales and folds, not round clouds over the whole fish (camouflage, the judge): the scan's own light
    // and dark at large scale taken half out, the kind's own marks (own) and the fine grain kept, so the kinds stay apart when done too.
    float3 scanEven = lerp(scanned, scanWide * dot(scanned, 0.333) / max(dot(scanWide, 0.333), 0.02), 0.5);
    scanned = lerp(scanned, scanEven * clamp(pow(own, 0.5), 0.75, 1.25) * (1 - 0.3 * fireSide * smoothstep(0.55, 0.75, Grain(p * _Low.w * 40 + 3))), golden); // the raw marks faint once done (at a power of 1.6 every trout spot was sharpened into an even speckle), dark grain only towards the fire
    // Amber to chestnut, a clear step deeper and richer than the pale turn (by firelight both were one gold): darker, more saturated.
    scanned = lerp(scanned, scanned * float3(1.25, 0.98, 0.6) + float3(0.02, 0.008, 0.0), golden);
    scanned = lerp(scanned, skin * float3(0.75, 0.72, 0.66) * dot(scanSoft, 0.333) * 2.4, 0.35 * smoothstep(0.0, -0.6, high) * (1 - smoothstep(0.9, 1.3, brown))); // silver showing through low on the flank
    colour = lerp(colour, scanned, useScan * smoothstep(0.3, 0.8, flank.y));
    // Fried flat on the stone (photographs of whole trout fried on stone or in a pan): ONE even brown field where the flank lay flat, over the
    // widest part of the body, deepest in its middle, running out softly towards back, belly, head and tail root, where the skin stays grey-silver
    // with its spots. The place from the form (how flat the flank lies, how far from the middle line); noise only frays its edge. Its fine
    // pattern, blisters and wrinkles, is in the normal and the gloss below, not in the colour (as colour it was camouflage).
    float flatness = smoothstep(0.5, 0.9, abs(side.x));
    float mid = 1 - smoothstep(0.3, 0.8, abs(high) + (mottle - 0.5) * 0.2);
    float along = smoothstep(0.12, 0.32, at.z + (speck - 0.5) * 0.04) * (1 - smoothstep(0.7, 0.88, at.z + (speck - 0.5) * 0.04));
    float field = saturate(flatness * mid * along * 1.3);
    float onPan = onStone * whole * (1 - finny) * smoothstep(0.45, 0.8, flank.y) * (1 - smoothstep(1.3, 1.7, brown));
    float3 between = skin * float3(0.62, 0.6, 0.57); // the skin cooked dull where it did not touch, its own drawing whole
    // Linear values: (0.22, 0.11, 0.04) as written came out tan-yellow on screen; a fried skin's brown is about (0.45, 0.3, 0.15) as seen, this.
    float3 fieldBrown = lerp(float3(0.16, 0.08, 0.025), float3(0.075, 0.033, 0.011), saturate(field * (0.35 + 0.65 * (1 - saturate(abs(high) / 0.5))) * 0.55 + smoothstep(0.6, 1.2, brown) * 0.6)) * (0.85 + 0.3 * lum);
    // The fish's own drawing shows THROUGH the brown (photographs: dark back, spots, the side line, silver towards the belly): the raw skin's light
    // and dark multiplied in, not brown laid over it (laid over, it was one flat clay brown, as if painted).
    float drawing = clamp(pow(own, 1.6), 0.35, 1.8) * lerp(1, 1.45, smoothstep(-0.2, -0.75, high)) * lerp(1.15, 0.8, smoothstep(0.1, 0.7, high));
    colour = lerp(colour, lerp(between, fieldBrown * drawing, field), onPan * 0.9 * (1 - useScan)); // without the scan only
    // Where it lay flat on the stone the crust chars in one or two large soft patches, as on photographs of trout fried on a stone, not in specks.
    float patch = onPan * useScan * field * smoothstep(0.5, 0.72, Grain(p * _Low.w * 1.6 + 5) + (mottle - 0.5) * 0.15) * smoothstep(0.35, 0.8, brown);
    colour = lerp(colour, float3(0.06, 0.035, 0.018) * clamp(own, 0.6, 1.4), patch * 0.8);
    // One or two splits across the flank where it bulged most, white flesh in them; a narrow line, not a stripe.
    float splitLine = smoothstep(0.955, 0.985, 1 - abs(frac(at.z * 2.3 + 0.25 + (Grain(p * _Low.w * 2.4 + 17) - 0.5) * 0.25) - 0.5) * 2) * saturate(1.2 - abs(high) * 2.2);
    colour = lerp(colour, float3(0.62, 0.55, 0.46) * (0.9 + 0.2 * mottle), onPan * field * splitLine * smoothstep(0.85, 1.1, flank.y) * (1 - useScan)); // over the scan they looked cut out and stuck on
    colour = lerp(colour, colour * 1.2 + 0.02, onPan * smoothstep(-0.25, -0.7, high) * (1 - field)); // the belly paler
    // Ready to turn, seen from above: along the lower edge the skin goes from glossy to dull and golden, and that line climbs the side as the
    // side below cooks, a third of the way up when the game says turn (by the side's own cooked, so it climbs steadily while one waits).
    // The edge seen from above is partly the side below itself, where it curves under: there its own cooking counts (it showed as a silver strip).
    float downSide = step(0, -(p.x - (_Low.x + _High.x) * 0.5) * upOS.x);
    float band = 0.4 * saturate(max(under.y, flank.y * downSide) / 0.75); // of the half height from the edge: by the turn the lower third and more
    float ready = onStone * whole * (1 - finny) * step(0.02, band) * smoothstep(1 - band - 0.05, 1 - band + 0.03, abs(rise) + (mottle - 0.5) * 0.06);
    // Seen from above the edge is where the flank turns away from the sky: by the turn the outer third of the seen width (its normal under 0.975 of
    // straight up), climbing with the side below. By the bounds' rise alone no band showed at noon (the fins make the bounds tall).
    float ringReach = lerp(0.55, 0.94, saturate(max(under.y, flank.y * downSide) / 0.75));
    ready = max(ready, onStone * whole * (1 - finny) * step(0.02, band) * smoothstep(ringReach + 0.01, ringReach - 0.02, abs(normalize(input.tangentToWorld[2]).y) + (mottle - 0.5) * 0.03));
    // Dull gold, its drawing still in it, against the glossy raw silver above (by firelight too); from the very edge in.
    colour = lerp(colour, float3(0.36, 0.23, 0.09) * clamp(pow(own, 1.4), 0.4, 1.6), ready * 0.9 * (1 - onPan)); // dull gold, not brown: at (0.17, 0.10, 0.035) the turn measured 0.6 of raw, at (0.27, 0.165, 0.06) 0.63 by night, asked 0.75
    colour = lerp(colour, float3(0.12, 0.065, 0.022) * clamp(pow(own, 1.4), 0.4, 1.6), ready * 0.9 * onPan); // the turned fish's second side climbing its edge: browner
    // The tail's rim and the fins' edges char black and crisp once cooked.
    float crispRim = whole * max(finny * max(smoothstep(0.6, 0.85, max(_Left.y, _Right.y)) * smoothstep(0.08, 0.0, at.z), smoothstep(1.05, 1.35, max(_Left.z, _Right.z)) * saturate(max(smoothstep(0.1, 0.0, at.z), smoothstep(0.75, 0.92, abs(high))))), smoothstep(1.05, 1.35, max(_Left.z, _Right.z)) * smoothstep(0.82, 0.95, high)); // the tail's edge black from the turn on (it stands out against the stone); near burnt fins, tail and the back's edge black
    colour = lerp(colour, float3(0.03, 0.02, 0.014), crispRim * 0.85);
    // The tail's underside pale (dry skin the stone does not reach once it lifts): with its black edge it stands out against the slab.
    colour = lerp(colour, float3(0.5, 0.45, 0.36), whole * onStone * saturate((0.22 - at.z) * 7) * smoothstep(-0.1, -0.6, normalize(surfaceData.normalWS).y) * (1 - crispRim) * 0.7);
    // On the stick the change climbs from the hot side from the very first: the skin of the seen flank goes milky and dull first, then gold, brown
    // only at the very edge, and that line climbs with the side below's own doneness (raw nothing, a quarter a fifth of the height, half two
    // fifths, at the turn the middle). Three zones without a cut, its front frayed by the skin's own scales, small drops of fat standing at it.
    float hotDone = saturate(under.y);
    float reachUp = min(1, 0.3 + 0.5 * hotDone); // from both edges a third of the height by the turn (measured: by half it took the turn's flank to 0.65 of raw, not 0.75); seen from the first third on
    float lead = reachUp * 0.5 - min(fromLow, 2 - fromLow) + (own - 1) * 0.06 + (mottle - 0.5) * 0.04; // from both edges, the near one too (from the lowest alone it was out of sight)
    float climb = whole * (1 - onStone) * (1 - finny) * step(0.02, hotDone) * smoothstep(-0.04, 0.05, lead) * (1 - smoothstep(0.3, 0.7, flank.y)); // on the seen flank while it is not yet cooked itself (over a cooked one it laid milk on the scan's gold)
    colour = lerp(colour, lerp(lum.xxx, skin, 0.3) * 0.85 + 0.02, climb * (1 - smoothstep(0.03, 0.12, lead)) * 0.85); // milky and dull, the newest: duller than the wet silver above it, or at a third it was not seen
    colour = lerp(colour, float3(0.40, 0.25, 0.095) * (0.8 + 0.4 * lum) * clamp(pow(own, 1.2), 0.5, 1.5), climb * smoothstep(0.03, 0.12, lead) * 0.85); // gold, lighter than the stone or the embers (at 0.30 the turn measured 0.63 of raw, asked 0.75); from a hand's breadth behind the front
    colour = lerp(colour, float3(0.12, 0.06, 0.02) * clamp(pow(own, 1.2), 0.5, 1.5), climb * (1 - smoothstep(0.03, 0.14, fromLow)) * smoothstep(0.2, 0.6, hotDone) * 0.8); // brown only at the very edge, from a third on
    // Counted from what the cook's eye sees (the upper half of the round only): from both outlines in, where the flank turns away from the eye.
    // At a third of the side below a gold rim of a tenth of the fish's breadth along each outline, at two thirds a quarter with the first brown
    // spots in it, at the turn as above (a front climbing from the belly by the bounds lay under the edge, out of sight: a third looked raw).
    // Fusiform: a tenth of the breadth in from the outline the flank has turned to 0.51 of the way towards back or belly (its normal across the
    // fish, y), a quarter 0.25, a third 0.15. Counted on the fish, not on the view: the cook looks at it aslant, and by the view the whole flank
    // was rim. The picture runs ahead of the sim's state there; the cooking, its times and its words do not.
    float rimAt = hotDone < 0.25 ? lerp(0.9, 0.51, hotDone / 0.25) : hotDone < 0.5 ? lerp(0.51, 0.25, (hotDone - 0.25) / 0.25) : lerp(0.25, 0.15, saturate((hotDone - 0.5) / 0.25));
    float rimSeen = whole * (1 - onStone) * (1 - finny) * step(0.02, hotDone) * smoothstep(rimAt - 0.03, rimAt + 0.02, abs(side.y) + (mottle - 0.5) * 0.12 + (speck - 0.5) * 0.04) * (1 - smoothstep(0.3, 0.7, flank.y));
    float rimIn = saturate((abs(side.y) - rimAt) * 6); // paler inwards, to its frayed front: an even inner edge read as a painted band
    colour = lerp(colour, lerp(float3(0.42, 0.29, 0.13), float3(0.30, 0.18, 0.065), rimIn) * (0.8 + 0.4 * lum) * clamp(pow(own, 1.2), 0.5, 1.5), rimSeen * 0.9); // a deeper gold than the turn's climb: over the pale belly at 0.40 it was as light as the silver
    colour = lerp(colour, float3(0.12, 0.06, 0.02) * clamp(pow(own, 1.2), 0.5, 1.5), rimSeen * smoothstep(0.4, 0.6, hotDone) * smoothstep(0.62, 0.74, Grain(p * _Low.w * 14 + 3)) * 0.8); // brown spots in it from two thirds
    climb = max(climb, rimSeen);
    float gill = whole * (1 - smoothstep(0.004, 0.012, abs(at.z - 0.8 - 0.03 * high))) * smoothstep(0.6, -0.2, abs(high)); // the gill cover's edge, across behind the head
    colour *= 1 - 0.55 * gill * smoothstep(0.4, 0.8, flank.y);
    // A cut piece of fish: raw it is deeper in colour and glassy, cooked it turns opaque and pale with its flakes and their lines still drawn,
    // and the heat lays a golden, then brown crust over that, not a flat colour.
    float fishCut = cutPiece * (1 - shroom);
    float3 flesh = lerp(skin * float3(0.70, 0.72, 0.76), skin * 0.32 + float3(0.62, 0.56, 0.51), smoothstep(0.1, 0.9, flank.y)); // raw: grey and see-through-looking, cooked: white, a trout's a little pink (at 0.6 of its own colour it was cardboard tan)
    // Seared flat on the stone the whole face takes the crust at once (photographs of pan-seared fillets): golden early, the rim a shade deeper.
    // Its own colour (a trout's flesh is orange-pink, its fat lines white) only shades the crust: multiplied it came out bright orange with white
    // specks. Golden, then a deep brown, as the skewered trout and photographs of seared fillets.
    float fleshLum = dot(flesh, 0.333);
    // Seared in patches where it touched the stone (the cut face is not flat), darker at the thin edge; between them only opaque and pale.
    float touched = smoothstep(0.15, 0.85, Grain(p * _Low.w * 2.6 + 9) * 0.7 + Grain(p * _Low.w * 7 + 2) * 0.3 + (1 - saturate(builtinData.opacity)) * 0.3);
    // A steak's flakes swell between their fat lines as it cooks and touch the stone first: browner on them and on the rim, the lines paler.
    float ringLum = dot(skin, 0.333) / max(0.02, dot(SAMPLE_TEXTURE2D_LOD(_BaseColorMap, sampler_BaseColorMap, input.texCoord0.xy, 3).rgb, 0.333));
    touched = saturate(touched + fishCut * (0.5 * saturate((1.05 - ringLum) * 3) + 0.35 * (1 - smoothstep(0.03, 0.2, builtinData.opacity))));
    float seared = brown * lerp(0.7, 1.25, touched); // a shade, not two colours: wider it read as camouflage cloth in the hand
    flesh = lerp(flesh, float3(0.55, 0.32, 0.14) * (0.8 + 0.35 * fleshLum + 0.15 * mottle), smoothstep(0.05, 0.5, seared) * 0.9);
    flesh = lerp(flesh, float3(0.30, 0.17, 0.07) * (0.85 + 0.3 * mottle), smoothstep(0.6, 1.2, seared) * 0.85); // deep brown, not rust; by "about to burn" (Brown 1.25) most of the face (it read tan there)
    // Cooked, the flakes show more: their fat lines (the light ones in the picture) whiter and the gaps between a shade darker, against a blurred
    // look of the same map; matt and uneven pale pink rather than one smooth plastic white.
    float lineLight = dot(skin, 0.333) / max(0.02, dot(SAMPLE_TEXTURE2D_LOD(_BaseColorMap, sampler_BaseColorMap, input.texCoord0.xy, 4).rgb, 0.333));
    flesh *= lerp(1, clamp(pow(lineLight, 2.2), 0.7, 1.25) * (0.94 + 0.12 * mottle), smoothstep(0.3, 0.9, flank.y));
    // Its skin side (the lower half of the picture) cooks as a whole fish does: the scales and spots stay, it goes tan, then gold and brown over them.
    // Burning below, the heat comes round the edge: the top face's rim goes dark brown, then black, first (the smoke tells it no more).
    float edgeBurn = fishCut * (1 - smoothstep(0.03, 0.16, builtinData.opacity + (mottle - 0.5) * 0.05)) * smoothstep(1.15, 1.6, under.z);
    flesh = lerp(flesh, lerp(float3(0.22, 0.12, 0.05), float3(0.05, 0.035, 0.025), smoothstep(1.4, 1.8, under.z)), edgeBurn * 0.9);
    float3 crisp = lerp(skin, skin * float3(0.58, 0.42, 0.24) + 0.03, saturate(flank.y * 1.5));
    // Golden, then a deep brown, carrying the skin's own light and dark (spots, scales) but not its pink: multiplied, a trout's skin went wine red.
    float crispLum = lerp(0.3 + 1.1 * dot(crisp, 0.333), 0.65 + 0.45 * dot(crisp, 0.333), _Spine.z); // the skin's own marks stay as dark stripes and spots in the gold (photograph of a pan-fried fillet); a white fish's big scales half as strong, or they read as basket weave
    crisp = lerp(crisp, float3(0.48, 0.28, 0.10) * crispLum, smoothstep(0.1, 0.7, brown) * 0.85); // golden brown as a pan-fried skin (photo), not sand
    crisp = lerp(crisp, float3(0.30, 0.17, 0.06) * crispLum, smoothstep(0.6, 1.25, brown + (speck - 0.5) * 0.25) * 0.85);
    float skinSide = step(0.5, input.texCoord0.y);
    // Fried skin as a photograph shows it: uneven gold, darker blisters of 2 to 6 mm, tight and glossy with fat in patches. A fillet's skin spans
    // the photograph's patch once (its picture's skin half: u along its length); a whole fish's flank its mirror images, three along it.
    float2 cuv = lerp(abs(frac(input.texCoord0.xy * 1.5) * 2 - 1), float2(input.texCoord0.x, (input.texCoord0.y - 0.5) * 2), cutPiece);
    float3 fry = SAMPLE_TEXTURE2D(_Crisp, sampler_Crisp, cuv).rgb;
    float skinFried = saturate(whole + fishCut * skinSide) * (1 - shroom) * smoothstep(0.1, 0.8, max(brown, flank.y - 0.3));
    float3 blistered = (0.8 + 0.4 * fry.r) * lerp(1, float3(0.6, 0.48, 0.36), smoothstep(0.5, 0.8, fry.g) * smoothstep(0.25, 0.9, brown));
    crisp *= lerp(1, blistered, skinFried);
    // Drawn back at the edge as it cooks: a millimetre or two of white flesh shows all round the skin (its picture's alpha is 0 at the rim).
    crisp = lerp(crisp, float3(0.84, 0.79, 0.7) * (0.9 + 0.1 * mottle), fishCut * (1 - smoothstep(0.015, 0.05, builtinData.opacity)) * smoothstep(0.4, 0.85, flank.y));
    colour = lerp(colour, lerp(flesh, crisp, skinSide), fishCut);
    colour *= lerp(1, blistered, whole * skinFried);
    // Burnt: a whole fish chars black first at the belly, fins and tail, in patches that join, cracked, with brown left between them.
    // From the fins and the edge nearest the coals inwards, with soft borders: char, not rust.
    // A cut piece burns from its thin edge inward (its picture's alpha is 0 at the rim), never as dots strewn evenly over it (chipboard in the hand).
    // Wide on a cut piece: gold, then a centimetre of deepening brown, black only at the thin edge.
    float black = lerp(smoothstep(1.35, 1.95, brown + pow(1 - saturate(builtinData.opacity), 1.5) * 0.35 + (Grain(p * _Low.w * 3.5 + 6) - 0.5) * 0.1 - 0.1), smoothstep(0.3, 0.85, saturate((brown - 1.2) * 0.9) + thin * 0.75 + (1 - smoothstep(0.08, 0.3, at.z)) * 0.35 * smoothstep(1.0, 1.4, brown) + (1 - saturate(fromLow)) * 0.3 * smoothstep(1.1, 1.5, brown) + (Grain(p * _Low.w * 2.5 + 11) * 0.6 + Grain(p * _Low.w * 7 + 3) * 0.4 - 0.5) * 0.4 * smoothstep(0.9, 1.4, brown)), whole); // thin parts first (rim, fins, tail) and running together there, few patches mid-flank, of many sizes and soft-edged
    // Fins go crisp and black at the edge once the skin is golden.
    black = max(black, whole * smoothstep(0.55, 0.95, thin) * smoothstep(0.6, 1.0, brown) * 0.9);
    float cracked = whole * smoothstep(0.8, 0.95, 1 - abs(frac(at.z * 16 + at.y * 5 + Grain(p * _Low.w * 5) * 2.2) - 0.5) * 2) * smoothstep(0.4, 0.9, black);
    black *= 1 - 0.7 * cracked;
    // and a few flakes of grey ash.
    float ash = whole * smoothstep(0.95, 0.98, speck) * smoothstep(1.6, 2.0, brown);
    // A burnt fillet: dark brown between the char, not bright specks like embers (by the side's own browning: the patchy one left patches bright);
    // a dry pale bloom of ash on its high spots, and its cut edges, where it is thick, a shade lighter than the black on top: on the dark stone by
    // night it would vanish otherwise.
    float burnt = fishCut * smoothstep(1.1, 1.5, flank.z);
    colour *= lerp(1, 0.3, burnt);
    // a few large soft grey spots of ash at the raised rim only (its picture's alpha is 0 at the rim), not sesame all over; the rest reads black and dry
    ash = max(ash, burnt * smoothstep(0.8, 0.95, Grain(p * _Low.w * 2.5 + 4)) * (1 - smoothstep(0.08, 0.35, builtinData.opacity)) * smoothstep(1.5, 1.9, flank.z) * 0.12);
    ash = max(ash, burnt * (1 - smoothstep(0.015, 0.05, builtinData.opacity)) * 0.25); // the curled edge itself crumbles grey: a thin pale line the firelight finds on the dark stone
    black = max(black, burnt * 0.8);
    black *= 1 - 0.45 * burnt * (1 - abs(surfaceData.normalWS.y));
    // Burnt skin: black blisters over a dark brown, cracked, dull grey where it turns to ash; not one flat black.
    float skinBurnt = saturate(whole + fishCut * skinSide) * (1 - shroom);
    float crack = SAMPLE_TEXTURE2D(_Char, sampler_Char, (p * _Low.w).zy * 2.7).x;
    // Burnt flesh is matt black and cracked too (the char's checks, Campfire), a dark brown in the cracks.
    // On a cut piece, skin and flesh alike: matt black with thin brown cracks (the char's checks), not brown patches and black blotches (camouflage).
    float3 charred = lerp(lerp(float3(0.014, 0.012, 0.010), float3(0.06, 0.038, 0.025), smoothstep(0.62, 0.72, crack) * (1 - smoothstep(0.78, 0.9, crack))), lerp(float3(0.085, 0.05, 0.03), float3(0.012, 0.010, 0.009), max(smoothstep(0.45, 0.75, fry.g), smoothstep(0.4, 0.7, crack))), whole);
    ash = max(ash, skinBurnt * smoothstep(0.6, 0.8, fry.r) * smoothstep(1.5, 2.1, brown) * lerp(0.12, 0.25, whole)); // a burnt cut piece is matt black, not strewn with white squiggles // on a whole fish the char reads black, a little grey only where it is worst
    // Cooked, the eye turns opaque white with a grey middle (the lens sets). fish-art draws both eyes of every kind in one place of the picture:
    // centres (0.968, 0.040) and (0.968, 0.110), radius 0.030, nothing else inside (make_fish.py).
    float2 eu = input.texCoord0.xy;
    float eyeR = min(distance(eu, float2(0.968, 0.040)), distance(eu, float2(0.968, 0.110)));
    float eye = whole * (1 - shroom) * (1 - smoothstep(0.026, 0.030, eyeR)) * smoothstep(0.15, 0.55, max(flank.y, max(_Left.y, _Right.y))); // white from a third on: the heat is in the head before the side below is done
    colour = lerp(colour, lerp(float3(0.36, 0.35, 0.33) * (0.9 + 0.1 * mottle) * lerp(1, 0.55, smoothstep(0.018, 0.029, eyeR)), float3(0.16, 0.155, 0.15), 1 - smoothstep(0.009, 0.014, eyeR)), eye); // milky, its rim shaded where it sank in, a grey pupil (white it was a button)
    black *= 1 - 0.85 * eye;
    eyeMatt = eye;
    // Near burnt (either side, by the smoke and the words at 1.25) the darkest of the four on the picture: the seen flank dries and darkens with the
    // heat coming through, half as light as done (measured on the pictures, raw 1, turn 0.75, done 0.45, near burnt 0.22).
    float nearBurnt = whole * (1 - shroom) * smoothstep(1.05, 1.35, max(_Left.z, _Right.z));
    // Before it burns the edges and fins go dark brown to black first (not the whole fish red brown): from brown 0.95 on, at the rims, fins and tail.
    colour = lerp(colour, float3(0.045, 0.03, 0.02), whole * (1 - shroom) * smoothstep(0.95, 1.3, max(_Left.z, _Right.z)) * saturate(finny + smoothstep(0.6, 0.88, abs(high)) + smoothstep(0.16, 0.04, at.z)) * 0.9);
    // Near burnt the back, the fins and the tail go black and dull, by firelight too, where all else is red brown.
    colour = lerp(colour, float3(0.022, 0.018, 0.015), nearBurnt * saturate(smoothstep(0.15, 0.6, high) + finny + smoothstep(0.18, 0.05, at.z)) * 0.85);
    colour *= lerp(1, 0.9, whole * (1 - onStone) * (1 - eye) * smoothstep(0.6, 0.9, flank.y) * step(dot(_Eaten.xyz + _EatenFar.xyz, 1), 0.001)); // over the fire only: eaten by day, against the sky, it was nearly black // done on the stick a shade darker (measured 0.52 of raw at 0.75, asked 0.45)
    colour *= lerp(1, lerp(0.1, 0.25, onStone), nearBurnt * (1 - eye)); // a third as bright as done by firelight too, where all goes red
    colour *= 1 - 0.8 * nearBurnt * smoothstep(0.7, 0.85, Grain(p * _Low.w * 12 + 7)); // black blisters over it // at 0.25 it was 0.33 of raw by night on the stick, 0.24 by day on the stone; with its mirror at 0.008, at 0.15 still 0.26
    surfaceData.baseColor = lerp(colour, lerp(charred, float3(0.26, 0.25, 0.24), ash), black);
    surfaceData.baseColor *= lerp(1, lerp(0.45, 1, smoothstep(0, 0.25, lift)), wall);
    surfaceData.normalWS = normalize(lerp(surfaceData.normalWS, surfaceData.geomNormalWS, 0.7 * fishCut * black)); // char is dull and even: the flesh's fine bumps under it sparkled like wet tar // the foot of its wall in the shadow where it lies on the stone: it sits, not floats
    float oil = smoothstep(0.2, 0.9, brown) * lerp(0.35 + 0.65 * mottle, 0.25 + 0.75 * smoothstep(0.6, 0.85, Grain(p * _Low.w * 4 + 5)), whole); // fat shines in a few places
    // Fat shines in highlights, not as a mirror of the sky (that washes golden out to beige); char is dull.
    surfaceData.perceptualSmoothness = lerp(lerp(lerp(0.4, 0.25, whole), lerp(0.82, 0.86, whole), saturate(flank.x * 1.3 - 0.3)), lerp(0.72, 0.45, whole), oil * (1 - smoothstep(1.4, 1.9, brown) * whole)) * (1 - lerp(1, 0.95, whole) * black);
    surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, lerp(0.55, 0.86, smoothstep(0.35, 0.75, mottle)) * (1 - 0.7 * black), shroom * saturate(flank.y * 2));
    // Raw flesh is wet and glassy, cooked flesh dull, the crust a little greasy.
    // Raw flesh is wet, not plastic: less of a mirror, broken by its lines of fat (the light ones in its picture) and by the grain.
    float rawWet = (0.64 + 0.08 * (Grain(p * _Low.w * 6 + 2) - 0.5)) * (1 - 0.25 * smoothstep(0.62, 0.8, dot(skin, 0.333)));
    surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, lerp(lerp(lerp(rawWet, 0.8, skinSide), lerp(0.28, 0.6, skinSide), smoothstep(0.1, 0.9, flank.y)), lerp(0.36, 0.5, skinSide), smoothstep(0.2, 0.9, brown)) * (1 - 0.8 * black), fishCut); // a seared face is dry: at 0.62 the sky it mirrored, seen low in the hand, washed the brown out to beige
    // A little fat that ran out shines round its foot where it touches the stone.
    surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, 0.75, wall * (1 - smoothstep(0, 0.15, lift)) * smoothstep(0.3, 0.8, under.y) * (1 - black));
    // Cooked skin is dull: the sky it mirrors greys it over by day. A few sharp glints of fat instead of a broad sheen.
    float cookedSkin = whole * smoothstep(0.3, 0.8, flank.y);
    surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, 0.18, cookedSkin * (1 - black));
    // By firelight colour hardly tells raw from done: raw is wet, a sharp glint; done dull, but fat shines where it pressed on the stone.
    float blisters = Grain(p * _Low.w * 90 + 5);
    surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, lerp(lerp(0.86, 0.72, saturate(under.y / 0.75)), 0.25 + 0.5 * field * smoothstep(0.5, 0.75, blisters), smoothstep(0.2, 0.6, flank.y)), onStone * whole * (1 - black)); // raw wet, drying above as the side below cooks; cooked: fat shines on the blisters' ridges, dull in the folds
    // The dull band of the side below climbing the edge, with fat sizzling along it: matt, a few sharp glints.
    surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, lerp(0.5, 0.9, smoothstep(0.86, 0.92, Grain(p * _Low.w * 60 + 13))), ready * (1 - black)); // still greasy: at 0.28 it lost the cone's shine by night and the turn fell to 0.6 of raw
    float glint = whole * (1 - onStone) * smoothstep(0.82, 0.9, Grain(p * _Low.w * 6 + 9)) * smoothstep(0.3, 0.9, brown) * (1 - black); // not on the stone: its sky glints along the back looked like snow at noon
    surfaceData.perceptualSmoothness = max(surfaceData.perceptualSmoothness, 0.88 * glint);
    surfaceData.perceptualSmoothness = max(surfaceData.perceptualSmoothness, 0.8 * smoothstep(0.2, 0.6, fry.b) * skinFried * (1 - black)); // tight and glossy with fat in patches, where the photograph shines
    surfaceData.ambientOcclusion *= 1 - 0.3 * cookedSkin; // less sky in the dull skin
    // The climbing line's fat: a few drops standing at its front, shining.
    surfaceData.perceptualSmoothness = max(surfaceData.perceptualSmoothness, 0.85 * climb * (1 - smoothstep(0.0, 0.06, abs(lead))) * smoothstep(0.6, 0.8, Grain(p * _Low.w * 40 + 21)));
    // Crisp skin, stick and stone alike: fat shines in patches over the ridges of its blisters (0.55 to 0.65), dull between them (0.25).
    surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, lerp(0.25, 0.62, smoothstep(0.55, 0.75, blisters)) * (1 - 0.6 * nearBurnt), whole * smoothstep(0.5, 0.9, flank.y) * (1 - black)); // near burnt it dries dull (by night its gloss under the cone kept it as light as done)
    // Done, the skin glistens with fat where it turns away from the eye: by night that rim catches the fire and the fish stands off the dark stone.
    surfaceData.perceptualSmoothness = max(surfaceData.perceptualSmoothness, 0.74 * smoothstep(0.55, 0.85, edgeV) * whole * smoothstep(0.5, 0.9, flank.y) * (1 - black) * (1 - 0.5 * nearBurnt));
    surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, 0.05, nearBurnt); surfaceData.specularOcclusion *= 1 - 0.8 * nearBurnt * (1 - onStone); // near burnt the crust is dry and matt: by night its mirror of the flames was two thirds of all one saw of it (GrillCheck.ProbeNight: 0.13 of 0.20 with no colour at all)
    surfaceData.perceptualSmoothness *= 1 - 0.6 * saturate(through * 1.6) * (1 - black); // its wet white highlight goes first, as the heat comes through
    surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, 0.12, eyeMatt); // the cooked eye is matt: glossy it was a button
    surfaceData.metallic *= 1 - eyeMatt;
    surfaceData.metallic *= 1 - saturate(flank.y * 2);
    // Raw, a whole fish is bright silver by firelight: lit as a surface more than as a mirror of the dark round it.
    surfaceData.metallic = lerp(surfaceData.metallic, min(surfaceData.metallic, 0.2), whole);
    // On the stick by the fire raw silver is grey with a warm sheen, not a mirror of the flames and the cook's light: as a mirror (metallic 0.2,
    // wet 0.86) it was porcelain, the whitest thing in the picture at dusk.
    float rawStick = whole * (1 - onStone) * (1 - saturate(flank.y * 2));
    surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, max(surfaceData.perceptualSmoothness, 0.8), rawStick); // raw: a silver gloss, by firelight too where all colours are orange
    surfaceData.metallic *= 1 - 0.6 * onStone; // lying flat under the noon sky it mirrored it whole, a can of foil
    surfaceData.perceptualSmoothness *= 1 - 0.3 * onStone * whole;

    // Blisters as it browns.
    float e = 0.02, rough = 0.5 * saturate(brown) * (1 + 0.8 * skinSide * fishCut) * lerp(1, 0.35 + black * 1.5, whole); // a whole fish keeps its own scales in the normal; only char blisters hard // crisp skin blisters more than flesh, and char most
    float3 s = p * _Low.w * 9;
    float3 slope = float3(Grain(s + float3(e, 0, 0)), Grain(s + float3(0, e, 0)), Grain(s + float3(0, 0, e))) - Grain(s);
    surfaceData.normalWS = normalize(surfaceData.normalWS - TransformObjectToWorldDir(slope, false) * rough * 1.3 / max(length(TransformObjectToWorldDir(float3(0, 0, 1), false)), 1e-4));
    surfaceData.normalWS = normalize(lerp(surfaceData.normalWS, surfaceData.geomNormalWS, 0.5 * fishCut * skinSide * _Spine.z * saturate(flank.y))); // a white fish's cooked scales lie flatter
    // Cooked, a steak's face is not flat: its flakes swell a millimetre or two between their fat lines (the lines in its picture, against a blur).
    float hx = dot(SAMPLE_TEXTURE2D(_BaseColorMap, sampler_BaseColorMap, input.texCoord0.xy + float2(0.002, 0)).rgb, 0.333) - dot(SAMPLE_TEXTURE2D(_BaseColorMap, sampler_BaseColorMap, input.texCoord0.xy - float2(0.002, 0)).rgb, 0.333);
    float hy = dot(SAMPLE_TEXTURE2D(_BaseColorMap, sampler_BaseColorMap, input.texCoord0.xy + float2(0, 0.002)).rgb, 0.333) - dot(SAMPLE_TEXTURE2D(_BaseColorMap, sampler_BaseColorMap, input.texCoord0.xy - float2(0, 0.002)).rgb, 0.333);
    float swell = fishCut * (1 - skinSide) * smoothstep(0.3, 0.9, flank.y) * 2.2; // the light fat lines lie low
    surfaceData.normalWS = normalize(surfaceData.normalWS + (input.tangentToWorld[0] * hx + input.tangentToWorld[1] * hy) * swell);
    // Fried in the field: blisters and wrinkles of 2 to 5 mm in relief.
    float3 sb = p * _Low.w * 90 + 5; float eb = 0.05;
    float3 bumps = float3(Grain(sb + float3(eb, 0, 0)), Grain(sb + float3(0, eb, 0)), Grain(sb + float3(0, 0, eb))) - blisters;
    surfaceData.normalWS = normalize(surfaceData.normalWS - TransformObjectToWorldDir(bumps, false) * whole * smoothstep(0.5, 0.9, flank.y) * lerp(1.0, 1.6, field * onPan) / max(length(TransformObjectToWorldDir(float3(0, 0, 1), false)), 1e-4));
    // LitSurface lit the skin's own colour with the sky before it was cooked here: by day that light showed a raw trout under any roast.
    builtinData.bakeDiffuseLighting *= min(surfaceData.baseColor / max(skin, 0.02), 3); // at most three times: over the black pupil the cooked eye's sky light came out forty times, a lamp by night
    // A little cool light of the night sky on its upper side, so that by the fire raw silver stays cooler than golden brown.
    builtinData.bakeDiffuseLighting += whole * surfaceData.baseColor * float3(0.45, 0.58, 1.0) * 0.1 * saturate(surfaceData.normalWS.y * 0.6 + 0.4) / GetCurrentExposureMultiplier();
    // By firelight every colour is orange; the four stages part by their surface too: raw a silver gloss (above), turning pale and matt (through),
    // done a greasy sheen over the amber, near burnt matt black with embers glowing only along the fin edges and the tail.
    float sheen = whole * (1 - onStone * 0) * smoothstep(0.6, 0.9, flank.y) * (1 - nearBurnt) * (1 - black);
    surfaceData.perceptualSmoothness = max(surfaceData.perceptualSmoothness, 0.58 * sheen);
    // A crust about to burn is dry and porous: it mirrors the flames less than any smooth skin (F0 0.04 at least in the metallic way). By night
    // two thirds of what one saw of it was that mirror, however dull (GrillCheck.ProbeNight), so its mirror is given as a colour of its own.
    if (nearBurnt > 0.001)
    {
        float3 mirror = lerp(0.04, surfaceData.baseColor, surfaceData.metallic);
        surfaceData.baseColor *= 1 - surfaceData.metallic;
        surfaceData.specularColor = lerp(mirror, lerp(0.004, 0.04, onStone), nearBurnt); // on the stone by day the sky it mirrors is what keeps it from black (at 0.02 it was 0.16 of raw)
        surfaceData.materialFeatures |= MATERIALFEATUREFLAGS_LIT_SPECULAR_COLOR;
    }
    Borne(surfaceData, builtinData);
#endif
}
