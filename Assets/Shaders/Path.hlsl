TEXTURE2D(_PebbleD); TEXTURE2D(_PebbleN); TEXTURE2D(_PebbleM); TEXTURE2D(_GrassD); TEXTURE2D(_GrassM); TEXTURE2D(_NeedleD); TEXTURE2D(_NeedleN); TEXTURE2D(_NeedleM);
SAMPLER(sampler_PebbleM); // the one picture that every pass reads
#define STONE_SAMPLER sampler_PebbleM
#include "Assets/Shaders/Stone.hlsl"
#include "Assets/Shaders/Rain.hlsl"
#include "Assets/Shaders/SkyShare.hlsl"
float _Overcast; // how closed the clouds are by day, set by Day.cs
float4 _SunWay; // set by Campfire.cs

// The shore's pebbles in the tone Ground.hlsl gives them (its looks[3] below the scree, number by number: change both). The path had kept their picture's own, four times as bright. `gaps`: how much of the shade between them there is, 0 where dust fills them.
float3 Shingle(float3 c, float high, float y, float away, float gaps)
{
    float3 own = c * float3(0.86, 1, 1.24);
    own = max(0, lerp(Grey(own).xxx, own, 1.5)) * pow(min(1, 0.17 / max(Grey(own), 0.01)), 0.55);
    c = lerp(c, own, smoothstep(-0.3, 0.3, y)) * lerp(0.75, 0.5, saturate((y - 8) / 6)) * lerp(0.72, float3(0.58, 0.54, 0.48) * (1 - 0.3 * _Wetness), smoothstep(0.7, 1.6, y));
    return c * (1 - gaps * 0.6 * (1 - 0.5 * _Wetness) * lerp(smoothstep(0.36, 0.1, high), 0.2, smoothstep(6, 20, away)));
}

// A trodden path. Vertex colour red: how much feet have trodden (1 in the middle, 0 where the strip ends), green: gravel under it instead of a meadow's soil, blue: snow, alpha: how much needles of firs fall on it.
// Over gravel it is laid exactly as the ground lays its pebbles: the same stones run on under the path, their gaps filled with what feet ground small, the larger ones still sticking out.
void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
    LitSurface(input, V, posInput, surfaceData, builtinData);
    float3 p = GetAbsolutePositionWS(posInput.positionWS);
    float away = distance(p, _WorldSpaceCameraPos);
    float2 q = Spread(p);
    float3 bent = Seat(p, q), sx = ddx(posInput.positionWS), sy = ddy(posInput.positionWS), dx = sx + ddx(bent - p), dy = sy + ddy(bent - p);
    Look stones = Flat(_PebbleD, _PebbleN, _PebbleM, 3, min(max(0, 0.5 * log2(max(away, 1) / 14)), 1), bent, dx, dy); // as in Ground.hlsl

    float scree = saturate((p.y - 6) / 20);
    stones.colour = lerp(Shingle(stones.colour, stones.mask.b, p.y, away, 1), Grey(stones.colour) * float3(0.52, 0.5, 0.47) * 0.75, scree);

    float earth = Grey(surfaceData.baseColor), gravel = smoothstep(0.3, 0.7, input.color.g + (stones.mask.b - 0.5) * 0.4);
    float meadow = (1 - gravel) * (1 - input.color.a), blades = 0;
    UNITY_BRANCH if (meadow > 0.01) // the turf beside it, laid as the ground lays it (Tile in Stone.hlsl, level 0): it is that turf's own tufts the earth ends at
    {
        const float2x2 turned = float2x2(0.955336, -0.295520, 0.295520, 0.955336);
        blades = smoothstep(0.2, 0.8, SAMPLE_TEXTURE2D_GRAD(_GrassM, STONE_SAMPLER, mul(turned, bent.xz) / 2.4, mul(turned, dx.xz) / 2.4, mul(turned, dy.xz) / 2.4).b);
    }
    float waves = ((Cloud(p.xz / 5.3).r - 0.5) * 0.7 + (Cloud(p.zx / 1.7).b - 0.5) * 0.8 * saturate(1.6 - input.color.r * 1.6)) * saturate(input.color.r * 4), trod = input.color.r + waves * (1 - 0.6 * meadow), tall = lerp(lerp(saturate(earth * 2.2), stones.mask.b, gravel), blades, meadow); // its wide bays and islands were torn paper in the short turf
    float rim = trod * 1.5 - 0.35 - tall * lerp(0.5, 0.15, smoothstep(600, 800, p.y)); // by the tarn it has no gaps; towards the rim only the gaps between stones and tufts are left of it
    // Under firs feet push the needles aside: they lie heaped along both rims and thin out into the wood's own.
    float fir = input.color.a * (1 - gravel);
    Look needles = (Look)0;
    UNITY_BRANCH if (fir > 0.01)
    {
        needles = Flat(_NeedleD, _NeedleN, _NeedleM, 2.2, 0, p, sx * 0.6, sy * 0.6);
        float2 open = Nested(_NeedleM, 2.2, p.xz, sx.xz * 0.6, sy.xz * 0.6, needles.mask.b, _LightWay.xyz); // as on the floor (Ground.hlsl)
        needles.colour *= lerp(lerp(0.35, 1.1, open.x) * lerp(1, 0.45, (1 - open.y) * ByDay() * (1 - _Overcast)), 1, smoothstep(9, 16, away));
        rim = lerp(rim, (trod - 0.7 * waves) * 1.5 - 0.08 - (1 - needles.mask.b) * 0.4, fir); // only the bare middle winds: where the heaped rim did, and where crumbs were missing from it, it had black holes
    }
    // It frays over a hand or two into what lies beside it: crumbs of it, then ever fewer pixels, which the frames that follow one another blend.
    float crumbs = Spots(p.zx, 0.06, 2.5 * sqrt(length(sx) * length(sy))) - 0.5;
    clip((rim + crumbs * lerp(0.25, 0.7, gravel)) / 0.1 - InterleavedGradientNoise(posInput.positionSS, (int)_TaaFrameInfo.z));
#if SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD
    float3 n = normalize(input.tangentToWorld[2]);
    float day = saturate(SkyShare() * 2.5 - 1.5), late = _Overcast * smoothstep(0.35, 0.1, _LightWay.y) * lerp(0.4, 1, smoothstep(-0.1, 0, _LightWay.y)); // a grey evening; less once the sun is down, or the way was lost in the pale needles
    float twilight = saturate(1 - 2 * _Overcast) * smoothstep(0.02, -0.06, _LightWay.y) * smoothstep(-0.32, -0.2, _LightWay.y); // a clear sky after sunset: _LightWay is the sun's until it is 19 degrees down (Day.cs), and the moon's never lies as low
    // In a meadow bare dark earth, and at the rim grass lying flat and dead.
    float3 straw = Grey(SAMPLE_TEXTURE2D(_GrassD, STONE_SAMPLER, p.xz / 2.7).rgb) * float3(1.15, 0.9, 0.5);
    float3 soil = lerp(straw, surfaceData.baseColor * float3(0.47, 0.43, 0.37) * lerp(1, 0.72, day), smoothstep(0.4, 0.75, trod + (earth - 0.25) * 0.6));
    // Under firs it is brown with rotten needles. By day the hollow and its rims show the way and it is hardly paler than the floor; by little light it stays as pale as it was, for then nothing else is seen.
    float middle = smoothstep(0.45, 0.8, trod + (earth - 0.25) * 0.5 - (needles.mask.b - 0.45) * 0.5);
    // Feet grind it fine: crumbs and grit of one tone, where the floor beside it is needles and twigs.
    float3 rotten = lerp(surfaceData.baseColor, Grey(surfaceData.baseColor) * 0.5 + float3(0.105, 0.098, 0.088), 0.45) * lerp(float3(0.21, 0.165, 0.13), float3(0.25, 0.21, 0.175), smoothstep(0.45, 0.95, trod + (earth - 0.25) * 0.8)) * lerp(1, float3(0.74, 0.7, 0.66), day);
    float3 heaped = Lifted(needles.colour * (0.25 + 1.75 * needles.mask.b) * float3(0.52, 0.45, 0.35) * float3(0.88, 0.83, 0.76), needles.mask.b); // the floor's own tone under the crowns (`fallen` and what is added for its glow, Ground.hlsl)
    soil *= 1 - 0.6 * meadow * smoothstep(0.4, 0.05, rim); // it lies a thumb lower than the turf, whose edge shades it
    soil = lerp(soil, lerp(heaped, rotten, middle), input.color.a);
    // Its colour goes by night, not its light; under firs it stays earth, or the moon made blue gravel of it, and its rims are the floor, which loses both.
    soil = lerp(ByNight(soil) / lerp(lerp(0.85, 1, SkyShare()), 1, input.color.a * (1 - middle)), soil * float3(1.1, 1, 0.86), 0.7 * input.color.a * middle * (1 - SkyShare()));
    float foot = input.color.a * (1 - gravel) * (smoothstep(0.38, 0.55, trod) * smoothstep(0.8, 0.6, trod) - 0.5 * smoothstep(0.5, 0.3, trod)); // the rim's inner foot lies in its own shade, its crest catches the sky: so the hollow is seen under cloud too
    fir *= 1 - middle;
    // Over gravel feet press the stones flat and grind small ones between them; the larger look out of it, and lie pushed aside along it. On photographs of ways over shingle these are the same stones, finer, 1.1 to 1.3 times as bright and a little warmer: one sees them by their grain.
    float fill = smoothstep(0.1, -0.1, stones.mask.b - (0.2 + lerp(lerp(0.47, 0.7, scree), 1, smoothstep(600, 800, p.y)) * trod));
    Look grit = Flat(_PebbleD, _PebbleN, _PebbleM, 0.8, 0, p, sx, sy);
    float3 small = Shingle(grit.colour, grit.mask.b, p.y, away, 0);
    grit.colour = lerp(grit.colour, Grey(grit.colour) * float3(0.52, 0.5, 0.47), scree) * 0.75;
    // High up feet have worn the lichen off and crushed what they press flat: there it is the paler line. Snow is trodden grey, with grit in it.
    float height = smoothstep(600, 800, p.y);
    float3 worn = lerp(stones.colour * 0.9, lerp(grit.colour, lerp(surfaceData.baseColor, Grey(surfaceData.baseColor), 0.8 * height), 0.35) * lerp(0.7, 1.25, height), fill);
    float3 fines = Grey(grit.colour) * (0.5 + 0.9 * grit.mask.b) * lerp(float3(1.16, 1, 0.74), float3(1.06, 1, 0.9), _Wetness) * lerp(0.8, 1.9, smoothstep(0.35, 0.75, trod));
    // Those are for the night, when nothing else is seen of the way. By day small stones of the shore's own colours, bedded in dust that is never as pale as its palest pebble.
    float3 bedded = lerp(float3(0.106, 0.095, 0.079) * (1 - 0.3 * _Wetness) * lerp(1.3, 1, smoothstep(0.7, 1.6, p.y)), small, smoothstep(0.15, 0.4, grit.mask.b));
    fines = lerp(fines, bedded, ByDay() * (1 - scree));
    worn = lerp(lerp(worn, fines, fill * (1 - height)), worn * lerp(0.8, 0.55, scree), (1 - height) * (1 - fill) * smoothstep(0.62, 0.35, trod) * smoothstep(0.6, 0.25, stones.mask.b));
    // Up there it is grit and dust of the brown rock it lies on, with every splinter to be seen: blended into one grey it was cement.
    float3 dust = lerp(Grey(grit.colour), 0.1, 0.4) * (0.5 + 1.1 * grit.mask.b) * lerp(2.1, 2.7, Cloud(p.xz / 5.3).b) * lerp(1.5, 1, ByDay()) * float3(1.08, 0.98, 0.86); // paler by lamp, which shows no more of it than its brightness
    worn = lerp(worn, lerp(stones.colour * float3(1, 0.93, 0.82), dust, smoothstep(0.1, -0.1, stones.mask.b - (0.1 + 0.95 * trod))), height); // only the largest stones look out of it: with all of them it was one more patch of rubble
    worn *= lerp(1, float3(1.05, 0.96, 0.82) * lerp(1.6, 1.1, _LightNet * (1 - _Overcast)), height); // paler where no sun shows it; brown as the rubble: neutral, it was a brook of slate under cloud
    worn = lerp(worn, float3(0.4, 0.41, 0.43) * (0.6 + 0.6 * grit.mask.b), input.color.b * smoothstep(0.75, 0.45, stones.mask.b));
    float3 slope = lerp(stones.slope, grit.slope * 0.7, fill);
    surfaceData.baseColor = lerp(soil, worn, gravel);
    surfaceData.normalWS = normalize(lerp(surfaceData.normalWS, n - (slope - n * dot(n, slope)) * 1.2, gravel));
    surfaceData.normalWS = normalize(surfaceData.normalWS - (needles.slope - n * dot(n, needles.slope)) * fir);
    surfaceData.perceptualSmoothness = lerp(0.12, lerp(stones.mask.r * 0.7, 0.12, fill), gravel);
    surfaceData.ambientOcclusion = lerp(1 - 0.35 * day * input.color.a * (1 - middle), lerp(stones.mask.g, grit.mask.g, fill), gravel); // its rims lie in the hollows of their needles like the floor; trodden earth has none, which shows the way in the shade
    // The lake's waves wet it as they do the stones beside it, see Ground.hlsl.
    float damp = Cloud(q / 210).b - 0.5, high = stones.mask.b * (1 - fill);
    float wet = max(smoothstep(0.68, 0.46, p.y + damp * 0.35 + high * 0.1), 0.6 * smoothstep(1.15, 0.5, p.y + damp * 0.6 + high * 0.3));
    surfaceData.baseColor *= lerp(1, 0.38, wet);
    surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, 0.8, wet * (1 - 0.5 * fill));
    float rain = Wet(p), sinks = lerp(0.3, 1, day); // by night it darkens little: black between pale grass, it was lost in the rain
    float soaked = rain * gravel * (1 - wet) * sinks * (1 - 0.35 * fill * (1 - height)); // the pressed fines stay duller and paler than wet stones, or in the rain nobody found the way; the gravel by the same numbers as the ground's pebbles beside it: half as bright, its colours stronger; not those of the fines, a strip of gold in all the grey
    surfaceData.baseColor = max(0, lerp(Grey(surfaceData.baseColor).xxx, surfaceData.baseColor, 1 + 0.5 * soaked * (1 - fill))) * lerp(1, 0.5 * Porous(surfaceData.baseColor), soaked);
    Soak(rain, surfaceData.normalWS.y, sinks * (1 - gravel), surfaceData.baseColor, surfaceData.perceptualSmoothness, lerp(0.5, 0.75, gravel * (1 - 0.8 * fill))); // trodden grit is rough: as smooth as the pebbles it was a pale band of mirrored sky
    surfaceData.specularOcclusion *= Film(rain, surfaceData.normalWS, -posInput.positionWS, surfaceData.perceptualSmoothness);
    surfaceData.specularOcclusion *= 1 - 0.45 * rain * input.color.a; // under firs it mirrors dark boughs, not the white sky; with less the way was lost in the rain
    float matt = input.color.a * (1 - gravel) * (1 - wet) * (1 - rain) * ByDay(); // as the needles beside it, see groundMatt in Ground.hlsl: with its gloss it shone orange in the low sun, and they did not
    surfaceData.baseColor += float3(0.0146, 0.0127, 0.0108) * lerp(float3(0.92, 0.74, 0.63), 1, middle) * matt;
    surfaceData.materialFeatures |= MATERIALFEATUREFLAGS_LIT_SPECULAR_COLOR; surfaceData.specularColor = Sheen(soaked * ByDay(), surfaceData.normalWS, -posInput.positionWS, input.color.a, _SunWay.xz) * (1 - matt);
    surfaceData.specularOcclusion *= 1 - 0.85 * max(day, input.color.a * (1 - middle)) * (1 - gravel) * (1 - wet); // earth mirrors no sky, as in Ground.hlsl: in the shade the path shone blue. In the rain too: what it mirrored filled up again what the water had darkened. Puddles do mirror it
    GetBuiltinData(input, V, posInput, surfaceData, 1, surfaceData.normalWS, 0, builtinData);
    builtinData.bakeDiffuseLighting *= lerp(1, lerp(FloorGlow(), lerp(1, lerp(0.75, 0.5, saturate(2 * dot(n, V))), rain), lerp(0.65, 0.4, rain) * _Overcast * middle), input.color.a) * (1 - lerp(0.28, 0.4, rain) * foot * ByDay()) * lerp(BlueHour(), 1, _Overcast) * OpenNight(lerp(lerp(0.58, 0.35, input.color.a), 0.75, gravel * (1 - height))) // as the floor beside it, and by night a little paler than the gravel, to show the way; in the open with as little taken as under firs it was a white ribbon after sunset
        * lerp(1, float3(0.8, 0.75, 0.6), max(max(DUSK, twilight), late) * lerp(0.8, middle, input.color.a)); // towards evening, and in a grey one, the crowns keep the blue sky from it as from the needles: it lay there blue and more than twice as bright as they; a little brighter it stays, to be found
#endif
}
