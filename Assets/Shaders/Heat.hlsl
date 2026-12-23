#include "Assets/Shaders/Fire.hlsl"

#ifdef _CHARRED
// x: burnt 0..1, y: glow 0..1, z: own offset into the noise, w: 1 for the loose coals
float4 _Burn;
float4 _Held; // a fish roasting before the fire (Camper, as in Flame.shader): the flames are low then and the coals carry the light
#endif
#ifdef _ROASTED
// Per flank: x wet, y cooked through, z browned. Low and High: corners of the mesh.
float4 _Left, _Right, _Low, _High;
// Eaten: how far each of three bites has come (the back behind the head, the back towards the tail, the belly); w 1 on the skeleton, which shows only where the flesh is gone.
// Spine: height of the backbone at the tail and at the snout, in fish lengths above Low; z 1 for white flesh, 0 for a trout's.
float4 _Eaten, _Spine;

// How far inside the flesh that is left, in fish lengths. Below 0 it has been eaten. Head and tail stay.
float Flesh(float3 p)
{
    float3 at = (p - _Low.xyz) * _Low.w;
    float up = at.y - lerp(_Spine.x, _Spine.y, at.z);
    float3 away = float3(max(max(0.44 - at.z, at.z - 0.80), -up), max(max(0.14 - at.z, at.z - 0.47), -up), max(max(0.14 - at.z, at.z - 0.80), up)) - 0.004;
    away += (1 - _Eaten.xyz) * 0.5 + step(_Eaten.xyz, 0);
    // Teeth leave small hollows side by side, and the flesh tears along its flakes.
    float teeth = 0.007 * abs(sin(at.z * 60 + at.y * 25)) + 0.02 * (Grain(p * _Low.w * 3) - 0.5) + 0.003 * Grain(p * _Low.w * 13);
    return min(away.x, min(away.y, away.z)) + teeth;
}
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
#if defined(_ROASTED) && defined(_ALPHATEST_ON)
    float3 here = TransformWorldToObject(posInput.positionWS);
    float left = Flesh(here);
    clip(_Eaten.w > 0.5 ? -left : left);
#endif
#if (SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD) && (defined(_CHARRED) || defined(_ROASTED))
    float3 p = TransformWorldToObject(posInput.positionWS);
    float3 up = TransformWorldToObjectDir(float3(0, 1, 0));
    float3 side = normalize(TransformWorldToObjectDir(input.tangentToWorld[2]));
#endif

#if defined(_CHARRED) && (SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD)
    // Wood chars into "alligator" scales: blocks 1.5 to 2.5 cm cracked along and across the grain (the length is z), black, with grey ash on
    // their edges and upper faces and the glow only down in the cracks and underneath. Loose coals crack the same, finer. No swirls: the
    // pattern is cells, and the only smooth noise left is the broad front of the char and the breathing of the glow, both far larger than a hand.
    float3 q = p + _Burn.z;
    float3 size = lerp(float3(0.017, 0.017, 0.028), float3(0.016, 0.016, 0.016), _Burn.w); // metres
    size *= lerp(1, 0.75 + 0.7 * saturate(1 - abs(p.z) / 0.2), 1 - _Burn.w) * (0.8 + 0.45 * Grain(q * 2.3 + 17)); // larger in the middle of a log, uneven
    float3 g = p / size + _Burn.z * 3.1 + (float3(Grain(q * 23), Grain(q * 23 + 4.1), Grain(q * 23 + 8.3)) - 0.5) * 0.7; // walls bent a little, never round
    g.xy += floor(g.z) * float2(0.37, 0.61); // each row shifted, so the cracks do not run on in straight lines
    g.z += floor(g.x) * 0.43 + floor(g.y) * 0.29;
    float3 id = floor(g);
    float3 h = frac(sin(float3(dot(id, float3(12.9898, 78.233, 37.719)), dot(id, float3(39.346, 11.135, 83.155)), dot(id, float3(73.156, 52.235, 9.151)))) * 43758.5453);
    // Metres to the walls of the cell; walls that lie flat in the surface would draw a whole face as crack, so those are left out.
    float3 wall = min(frac(g), 1 - frac(g)) * size + abs(side) * size;
    float edge = min(wall.x, min(wall.y, wall.z));
    float broad = Grain(q * 1.3);
    float black = smoothstep(0, 0.3, _Burn.x * 2.6 - broad * 0.9 - h.y * 0.3);
    // The ends char too, darkest of all where the flame licks round them: a pale sawn end in the fire reads as a lit card.
    black = max(black, smoothstep(0.75, 0.95, abs(side.z)) * (1 - _Burn.w) * saturate(_Burn.x * 4));
    float opens = lerp(0.0025, 0.004, h.x) * saturate(_Burn.x * 1.6) * black; // cracks open as it chars
    float crack = 1 - smoothstep(opens * 0.5, opens + 1e-5, edge);
    float rim = (1 - smoothstep(opens, opens * 2.6 + 1e-5, edge)) * (1 - crack);
    float upper = saturate(dot(side, up) * 0.7 + 0.3);
    // Ash gathers on the rims of the scales and, as it burns on, on their upper faces; most of the char stays black.
    float ash = smoothstep(0.45, 0.95, _Burn.x + h.z * 0.3 - 0.2) * saturate(rim * 0.25 + upper * upper * 0.3 * smoothstep(0.6, 0.95, h.y));
    float3 coal = lerp(float3(0.012, 0.011, 0.010) * (0.8 + 0.6 * h.x), float3(0.30, 0.29, 0.27), ash);
    coal = lerp(coal, float3(0.004, 0.003, 0.003), crack);
    // Here and there a scale has fallen off and the wood under it glows.
    float fallen = step(0.93, h.z) * smoothstep(0.6, 0.9, _Burn.x) * (1 - _Burn.w) * (1 - crack);
    coal = lerp(coal, float3(0.05, 0.015, 0.005), fallen);
    surfaceData.baseColor = lerp(surfaceData.baseColor, coal, black);
    surfaceData.perceptualSmoothness = lerp(lerp(surfaceData.perceptualSmoothness, 0.14, black), 0.04, _Burn.w); // charcoal is dull, never foil
    surfaceData.metallic *= 1 - max(black, _Burn.w);
    surfaceData.ambientOcclusion *= 1 - 0.6 * crack * black;
    // Each scale sits a little askew.
    surfaceData.normalWS = normalize(surfaceData.normalWS + TransformObjectToWorldDir(h - 0.5, false) * 0.35 * black * (1 - crack));
    float breath = 0.55 + 0.9 * Grain(q * 1.1 + float3(0, -_FireTime * 0.07, _FireTime * 0.05));
    float below = saturate(0.2 - dot(side, up) * 0.8);
    float heat = black * _Burn.y * breath * (crack * (0.6 + 0.4 * below) + rim * 0.1 * below + below * 0.16 * (1 - ash) + fallen * 0.55);
    // Loose coals glow as lumps, deepest in their cracks and on their undersides, under a skin of ash.
    // While something roasts over them they carry the light, deep orange and breathing slowly.
    float slow = 0.75 + 0.5 * Grain(q * 0.8 + float3(0, _FireTime * 0.03, 0));
    heat = lerp(heat, _Burn.y * lerp(breath, slow * 1.5, step(0.001, _Held.w)) * (0.04 + crack * 0.6 + below * 0.4 * (1 - ash) + rim * 0.08), _Burn.w);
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
    builtinData.bakeDiffuseLighting *= surfaceData.baseColor; // LitSurface has already lit the white material with the sky
    surfaceData.perceptualSmoothness = lerp(0.95, 0.7, froth);
    surfaceData.metallic = 0;
    float e = 0.03, w = 0.15 + _Boil.x * 1.3;
    float2 wave = float2(Grain(float3((q + float2(e, 0)) * 1.7, _FireTime * 0.3)), Grain(float3((q + float2(0, e)) * 1.7, _FireTime * 0.3))) - Grain(float3(q * 1.7, _FireTime * 0.3));
    float2 slope = mul(transpose(float2x2(c, -s, s, c)), skin.z > 0 ? skin.xy : -wave * w);
    surfaceData.normalWS = normalize(TransformObjectToWorldDir(float3(1, 0, 0)) * slope.x + TransformObjectToWorldDir(float3(0, 1, 0)) + TransformObjectToWorldDir(float3(0, 0, 1)) * slope.y);
#endif

#if defined(_ROASTED) && (SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD)
    if (_Eaten.w > 0.5)
    {
        // Bones with shreds of flesh on them.
        float shred = smoothstep(0.56, 0.7, Grain(p * _Low.w * 9));
        float3 meat = lerp(float3(0.62, 0.36, 0.24), float3(0.68, 0.60, 0.48), _Spine.z);
        surfaceData.baseColor = lerp(float3(0.74, 0.67, 0.53), meat, shred);
        surfaceData.perceptualSmoothness = lerp(0.35, 0.5, shred);
        surfaceData.metallic = 0;
        return;
    }
    #ifdef _DOUBLESIDED_ON
    if (!input.isFrontFace && dot(_Eaten.xyz, 1) > 0)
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
        float3 meat = lerp(float3(0.66, 0.38, 0.25), float3(0.66, 0.60, 0.48), _Spine.z);
        meat *= lerp(0.72, 1, smoothstep(0.05, 0.45, flake)) * (0.85 + 0.3 * Grain(cut * _Low.w * 11));
        float3 was = max(surfaceData.baseColor, 0.03);
        surfaceData.baseColor = open ? meat : meat * 0.3;
        builtinData.bakeDiffuseLighting *= surfaceData.baseColor / was; // lit with the sky before its colour was changed
        surfaceData.normalWS = open && dot(slope, slope) > 1e-12 ? normalize(TransformObjectToWorldNormal(-slope)) : V;
        surfaceData.geomNormalWS = surfaceData.normalWS;
        surfaceData.perceptualSmoothness = 0.45;
        surfaceData.metallic = 0;
        return;
    }
    #endif
    float3 at = (p - _Low.xyz) / (_High.xyz - _Low.xyz);
    float high = at.y * 2 - 1, mottle = Grain(p * _Low.w * 5), speck = Grain(p * _Low.w * 17);
    float3 flank = lerp(_Left.xyz, _Right.xyz, smoothstep(-0.25, 0.25, side.x + (mottle - 0.5) * 0.3));
    // A whole fish: the flank turned to the coals browns first, and its colour creeps round the lower edge on to the flank that is seen,
    // the higher the further it has gone, so a glance tells how the side below is doing.
    float3 under = side.x > 0 ? _Left.xyz : _Right.xyz;
    float3 midW = TransformObjectToWorld((_Low.xyz + _High.xyz) * 0.5);
    float3 tallW = TransformObjectToWorldDir(float3(0, (_High.y - _Low.y) * 0.5, 0), false);
    float rise = dot(posInput.positionWS - midW, tallW) / max(dot(tallW, tallW), 1e-10); // -1 at the belly, 1 at the back
    float fromLow = 1 - (tallW.y > 0 ? -rise : rise); // 0 at the lowest edge, 2 at the highest
    float wrap = (1 - smoothstep(-0.08, 0.08, fromLow - min(saturate(under.z) * 1.1 + saturate(under.y) * 0.8, 0.8) - (mottle - 0.5) * 0.15)) * step(-0.5, _Spine.x);
    flank.yz = max(flank.yz, under.yz * wrap * float2(1, 1.3)); // a little browner than it is, so the band is seen at a glance

    float3 skin = surfaceData.baseColor;

    // Cooking turns the skin dull and creamy, then gold from the thin parts inwards, then black in spots that join up.
    float3 done = lerp(skin, dot(skin, 0.33) * 0.8 + float3(0.24, 0.185, 0.105), 0.65);
    // A cut piece (_Spine.x below 0, see HotStone) keeps its own drawing: the flakes, the scales, the gills. Its picture says in alpha how near the edge it is.
    float cutPiece = step(_Spine.x, -0.5);
    done = lerp(done, lerp(skin, skin * 0.5 + float3(0.33, 0.275, 0.19), 0.75), cutPiece);
    // A mushroom (_Spine.y 1 on a cut piece) gives off its juice: darker, browner, see-through at the thin parts, and wet.
    float shroom = cutPiece * step(0.5, _Spine.y);
    done = lerp(done, skin * float3(0.70, 0.55, 0.38) * (0.85 + 0.3 * mottle), shroom);
    float thin = saturate(abs(high) - 0.55) * 1.1 + saturate(abs(at.z * 2 - 1) - 0.65) * 1.4 + (1 - saturate(builtinData.opacity)) * (0.25 + 1.2 * mottle) * cutPiece;
    thin *= lerp(1, saturate(mottle * 1.6), cutPiece);
    // A whole fish browns evenly, as wood does, darker along the back, the belly, the fins and the tail.
    float brown = flank.z * lerp(0.85 + 0.3 * mottle, 0.74 + 0.5 * mottle, cutPiece) + flank.z * thin * lerp(0.7, 0.5, cutPiece);
    brown *= lerp(1, 0.72 + 0.6 * Grain(p * _Low.w * 2.2 + 3), cutPiece);
    // A whole fish keeps its markings through the fire: the skin dulls to tan and the spots stay dark, then it all goes gold and brown over them.
    float whole = 1 - cutPiece;
    done = lerp(done, skin * float3(0.48, 0.46, 0.44) + float3(0.08, 0.075, 0.065), whole); // matt, pale and opaque; the spots and the scales still show
    // Raw, a whole fish is wet bright silver, a little blue.
    float3 colour = lerp(lerp(skin, skin * float3(1.6, 1.75, 1.95) + float3(0.05, 0.06, 0.08), whole), done, saturate(flank.y * 1.5));
    // Gold first, then deep brown where it is thin or has lain longest, then black.
    colour = lerp(colour, lerp(float3(0.60, 0.36, 0.12), colour * float3(0.88, 0.46, 0.18) + float3(0.21, 0.075, 0.008), whole), smoothstep(0.1, 0.7, brown) * 0.8); // gold shows on the dark back too
    colour = lerp(colour, lerp(float3(0.33, 0.15, 0.04), colour * float3(0.55, 0.32, 0.14), whole), smoothstep(lerp(0.6, 0.85, whole), lerp(1.25, 1.45, whole), brown + (speck - 0.5) * 0.25) * 0.85);
    colour = lerp(colour, float3(0.11, 0.04, 0.012), smoothstep(lerp(1.1, 1.3, whole), lerp(1.6, 1.6, whole), brown + (speck - 0.5) * 0.45) * 0.9);
    // A mushroom browns by darkening what it is, so that its gills and skin still show: chestnut, then nearly black.
    float3 fried = lerp(skin, done, saturate(flank.y * 1.5)) * lerp(1, float3(0.58, 0.44, 0.32), smoothstep(0.1, 0.9, brown));
    fried *= lerp(1, 0.35, smoothstep(0.9, 1.6, brown + (speck - 0.5) * 0.4));
    colour = lerp(colour, fried, shroom);
    // Golden skin keeps patches of silver low on the flank, and the back goes darkest.
    float keep = whole * smoothstep(0.55, 0.8, mottle) * saturate(-high * 1.5 + 0.3) * (1 - smoothstep(0.9, 1.4, brown)) * smoothstep(0.3, 0.7, brown);
    colour = lerp(colour, skin * float3(1.1, 1.1, 1.15) * 0.8 + float3(0.06, 0.05, 0.03), keep * 0.7);
    colour *= lerp(1, 0.55, whole * smoothstep(0.25, 0.7, high) * smoothstep(0.3, 0.9, brown));
    // Where the browned skin has split along the flank the pale flesh shows.
    float split = whole * smoothstep(0.55, 0.9, brown) * (1 - smoothstep(1.5, 1.8, brown)) * smoothstep(0.9, 0.97, 1 - abs(frac(at.z * 4.5 + Grain(p * _Low.w * 3.1) * 1.4) - 0.5) * 2) * smoothstep(0.3, 0.6, Grain(p * _Low.w * 1.7 + 7));
    colour = lerp(colour, float3(0.72, 0.64, 0.50), split * 0.85);
    // A cut piece of fish: raw it is deeper in colour and glassy, cooked it turns opaque and pale with its flakes and their lines still drawn,
    // and the heat lays a golden, then brown crust over that, not a flat colour.
    float fishCut = cutPiece * (1 - shroom);
    float3 flesh = lerp(skin * float3(0.70, 0.72, 0.76), skin * 0.6 + float3(0.38, 0.35, 0.31), smoothstep(0.1, 0.9, flank.y)); // raw: grey and see-through-looking, cooked: white
    flesh = lerp(flesh, flesh * float3(0.92, 0.62, 0.30) + float3(0.05, 0.02, 0), smoothstep(0.1, 0.8, brown) * 0.85);
    flesh = lerp(flesh, flesh * float3(0.42, 0.24, 0.10), smoothstep(0.75, 1.35, brown + (speck - 0.5) * 0.25) * 0.85);
    // Its skin side (the lower half of the picture) cooks as a whole fish does: the scales and spots stay, it goes tan, then gold and brown over them.
    float3 crisp = lerp(skin, skin * float3(0.60, 0.50, 0.38) + 0.03, saturate(flank.y * 1.5));
    crisp = lerp(crisp, crisp * float3(0.85, 0.55, 0.28) + float3(0.04, 0.02, 0), smoothstep(0.1, 0.7, brown) * 0.85);
    crisp = lerp(crisp, crisp * float3(0.55, 0.32, 0.14), smoothstep(0.6, 1.25, brown + (speck - 0.5) * 0.25) * 0.85);
    float skinSide = step(0.5, input.texCoord0.y);
    colour = lerp(colour, lerp(flesh, crisp, skinSide), fishCut);
    // Burnt: a whole fish chars black first at the belly, fins and tail, in patches that join, cracked, with brown left between them.
    float black = lerp(smoothstep(1.35, 2.0, brown + (speck - 0.5) * 1.1), smoothstep(0.45, 0.65, saturate((brown - 1.4) * 0.6) + thin * 0.25 + (Grain(p * _Low.w * 2.5 + 11) - 0.5) * 0.9), whole); // in patches, brown left between them
    float cracked = whole * smoothstep(0.8, 0.95, 1 - abs(frac(at.z * 16 + at.y * 5 + Grain(p * _Low.w * 5) * 2.2) - 0.5) * 2) * smoothstep(0.4, 0.9, black);
    black *= 1 - 0.7 * cracked;
    // and a few flakes of grey ash.
    float ash = whole * smoothstep(0.95, 0.98, speck) * smoothstep(1.6, 2.0, brown);
    surfaceData.baseColor = lerp(colour, lerp(float3(0.012, 0.010, 0.009), float3(0.26, 0.25, 0.24), ash), black);
    float oil = smoothstep(0.2, 0.9, brown) * lerp(0.35 + 0.65 * mottle, 0.85 + 0.15 * mottle, whole); // the wet shine of fat
    surfaceData.perceptualSmoothness = lerp(lerp(0.4, 0.82, saturate(flank.x * 1.3 - 0.3)), lerp(0.72, 0.82, whole), oil) * (1 - 0.8 * black);
    surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, lerp(0.55, 0.86, smoothstep(0.35, 0.75, mottle)) * (1 - 0.7 * black), shroom * saturate(flank.y * 2));
    // Raw flesh is wet and glassy, cooked flesh dull, the crust a little greasy.
    surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, lerp(lerp(0.8, lerp(0.45, 0.6, skinSide), smoothstep(0.1, 0.9, flank.y)), 0.62, smoothstep(0.2, 0.9, brown)) * (1 - 0.8 * black), fishCut);
    surfaceData.metallic *= 1 - saturate(flank.y * 2);
    // Raw, a whole fish is bright silver by firelight: lit as a surface more than as a mirror of the dark round it.
    surfaceData.metallic = lerp(surfaceData.metallic, min(surfaceData.metallic, 0.15), whole);

    // Blisters as it browns.
    float e = 0.02, rough = 0.5 * saturate(brown) * (1 + 0.8 * skinSide * fishCut) * (1 + whole * black * 1.2); // crisp skin blisters more than flesh, and char most
    float3 s = p * _Low.w * 9;
    float3 slope = float3(Grain(s + float3(e, 0, 0)), Grain(s + float3(0, e, 0)), Grain(s + float3(0, 0, e))) - Grain(s);
    surfaceData.normalWS = normalize(surfaceData.normalWS - TransformObjectToWorldDir(slope, false) * rough * 1.3 / max(length(TransformObjectToWorldDir(float3(0, 0, 1), false)), 1e-4));
    // A little cool light of the night sky on its upper side, so that by the fire raw silver stays cooler than golden brown.
    builtinData.bakeDiffuseLighting += whole * surfaceData.baseColor * float3(0.45, 0.58, 1.0) * 0.06 * saturate(surfaceData.normalWS.y * 0.6 + 0.4) / GetCurrentExposureMultiplier();
#endif
}
