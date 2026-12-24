TEXTURE2D(_RockD); TEXTURE2D(_RockN); TEXTURE2D(_RockM); TEXTURE2D(_CliffD); TEXTURE2D(_CliffN); TEXTURE2D(_CliffM);
TEXTURE2D(_HoldD); TEXTURE2D(_HoldN); TEXTURE2D(_HoldM); // weathered rock without beds, Tools/make_hold.py: the long climb within reach of the hands
SAMPLER(sampler_RockD);
TEXTURE2D(_GroundShape);
float4 _SunLight, _SunWay; // set by Campfire.cs
#define STONE_SAMPLER sampler_RockD
#include "Assets/Shaders/Stone.hlsl"
#include "Assets/Shaders/Rain.hlsl"
#include "Assets/Shaders/Among.hlsl"

// One picture laid on the plane that looks along `d`.
Look Laid(Texture2D colour, Texture2D normal, Texture2D mask, float tile, float3 p, float3 dx, float3 dy, float3 d)
{
    float3 t = normalize(cross(abs(d.y) > 0.9 ? float3(0, 0, 1) : float3(0, 1, 0), d)), b = cross(d, t);
    float2 slope;
    Look k = Tile(colour, normal, mask, tile, 0, float2(dot(p, t), dot(p, b)) + dot(d, float3(1.3, 2.9, 0.7)), float2(dot(dx, t), dot(dx, b)), float2(dot(dy, t), dot(dy, b)), false, slope);
    k.slope = t * slope.x + b * slope.y;
    return k;
}

// As Wall, but besides the three axes also the planes halfway between them: on a slab at 45 degrees the pattern was drawn out into hair.
Look Hold(Texture2D colour, Texture2D normal, Texture2D mask, float tile, float3 p, float3 dx, float3 dy, float3 n)
{
    float3 a = abs(n) * 1.2, own = step(0.5, a), off = abs(a - 0.5), way = n < 0 ? -1 : 1;
    int i = off.x < off.y && off.x < off.z ? 0 : off.y < off.z ? 1 : 2;
    float3 other = abs(own - float3(i == 0, i == 1, i == 2)); // the neighbour across the nearest border
    Look k = Laid(colour, normal, mask, tile, p, dx, dy, normalize(own * way));
    float t = 0.5 * saturate(1 - off[i] / 0.12);
    UNITY_BRANCH if (t > 0.01)
    {
        Look o = Laid(colour, normal, mask, tile, p, dx, dy, normalize(other * way));
        k = Mix(k, o, saturate(t + (o.mask.b - k.mask.b) * 4 * t * (1 - t)));
    }
    return k;
}

// Where the eye, looking along a face, meets its relief: seen from the side real rock hides itself behind its own knobs, while a flat picture was only squeezed together, into hair.
// `deep`: metres from the highest knob to the deepest pit; w: how deep the eye got, 0 to 1. The height is that of Hold's picture on the plane it uses there.
float4 Met(Texture2D mask, float tile, float deep, float3 p, float3 dx, float3 dy, float3 n, float3 V)
{
    float up = dot(V, n);
    float3 d = normalize(step(0.5, abs(n) * 1.2) * (n < 0 ? -1 : 1)), t = normalize(cross(abs(d.y) > 0.9 ? float3(0, 0, 1) : float3(0, 1, 0), d)), b = cross(d, t);
    float3 run = (n * up - V) * deep / max(up, 0.2); // along the face, from where the ray enters to where it reaches the deepest pit
    float2 at = (float2(dot(p, t), dot(p, b)) + dot(d, float3(1.3, 2.9, 0.7))) / tile, way = float2(dot(run, t), dot(run, b)) / tile;
    float2 gx = float2(dot(dx, t), dot(dx, b)) * 2 / tile, gy = float2(dot(dy, t), dot(dy, b)) * 2 / tile;
    float many = floor(lerp(16, 6, up)), before = 0, last = 0, gap = 0;
    for (float i = 0; i <= many; i++)
    {
        float down = i / many;
        gap = down - 1 + SAMPLE_TEXTURE2D_GRAD(mask, STONE_SAMPLER, at + way * down, gx, gy).b;
        if (gap >= 0) { last = i > 0 ? lerp(last, down, before / (before - gap)) : 0; break; }
        before = gap; last = down;
    }
    return float4(p + run * last, last);
}

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Filtering.hlsl"
float Lump(float2 at) { return SAMPLE_TEXTURE2D_LOD(_HoldM, STONE_SAMPLER, at / 64, 5).b; } // that picture is 64 points wide
// How high snow lies within reach, seen from above: lumps a hand wide, and crumbs. Between the points of so blurred a picture only a curve will do: straight lines showed on the snow as slanting stripes.
float Lumps(float2 p)
{
    float2 at = p / 2.6 * 64 + 0.5, i = floor(at), w[2], o[2];
    BicubicFilter(at - i, w, o);
    float lump = w[0].y * (w[0].x * Lump(i + float2(o[0].x, o[0].y) - 0.5) + w[1].x * Lump(i + float2(o[1].x, o[0].y) - 0.5)) + w[1].y * (w[0].x * Lump(i + float2(o[0].x, o[1].y) - 0.5) + w[1].x * Lump(i + float2(o[1].x, o[1].y) - 0.5));
    return (lump - 0.5) * 2.4 + (SAMPLE_TEXTURE2D_LOD(_HoldM, STONE_SAMPLER, p / 0.9, 3).b - 0.5) * 0.5;
}

// A scanned face of the long climb, covered with the same rock as the mountain around it. The scan only gives the shape between that of the triangles and that
// of the rock's grain, and only where it is sharp (vertex colour, see Rind.cs: red is how sharp, green is 0 in corners and 1 on edges).
void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
    LitSurface(input, V, posInput, surfaceData, builtinData);
#if SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD
    ApplyDoubleSidedFlipOrMirror(input, _DoubleSidedConstants.xyz); // LitSurface turned only its own copy: where a sheet shows its back, the rock was lit from within, navy at dusk
    float3 p = GetAbsolutePositionWS(posInput.positionWS), n = normalize(input.tangentToWorld[2]);
    float away = distance(p, _WorldSpaceCameraPos);
    float3 sx = ddx(posInput.positionWS), sy = ddy(posInput.positionWS), lie = normalize(cross(sy, sx) + n * 1e-9); // the triangle itself
    lie = Lay(n, dot(lie, n) < 0 ? -lie : lie);
    float2 q = Spread(p);
    float4 wide = Cloud(q / 2300), near = Cloud(q / 210);
    float3 seat = Seat(p, q), tint = RockTint(p, normalize(float3(n.x, max(n.y, 0.1), n.z)), wide, near);
    float level = RockLevel(away), open = SAMPLE_TEXTURE2D(_GroundShape, s_linear_clamp_sampler, p.xz / 4096 + 0.5).r;

    // Brightness as on the terrain's layers.
    Look k = (Look)0;
    float home = input.color.b * step(0.01, input.color.r); // the practice cliff
    float crumbs = Crumbs(_RockM, p.xz), hold = 0, lumps = 0, shaded = 0;
#ifndef NO_HOLD // the wall of the fall and the stones of the spring are nobody's to climb
    hold = saturate((10 - away) / 3);
#endif
    UNITY_BRANCH if (away < 150 && hold < 1) // farther off only Crag is left
    {
        // Near by the rock without beds is read from the side it faces: from the side of a sloping hold it was drawn out to twice its length.
        float close = saturate((12 - away) / 6) * (1 - home);
        k = Wall(_RockD, _RockN, _RockM, 4, level, seat, sx, sy, lie, false, lerp(Lying, 1, close));
        Look b = Wall(_CliffD, _CliffN, _CliffM, 5, level, seat, sx, sy, lie);
        k.colour *= 0.5; b.colour *= 1.6;
        // The beds show on what stands, not on top of a ledge.
        k = Mix(k, b, smoothstep(lerp(0.9, 0.78, close), lerp(0.65, 0.5, close), lie.y) * saturate(0.5 + ((b.mask.b - k.mask.b) * 0.55 + (near.r - near.b) * 0.25) / 0.14));
    }
    UNITY_BRANCH if (away > 8) k = Afar(k, Crag(p, sx, sy, lie, Broken(p, wide, near), away), 0.25 * SAMPLE_TEXTURE2D_LOD(_RockD, STONE_SAMPLER, 0.5, 12).rgb + 0.8 * SAMPLE_TEXTURE2D_LOD(_CliffD, STONE_SAMPLER, 0.5, 12).rgb, away, 8);
    float4 seen = float4(p, 0);
    float broad = 0.5, slant = 0; // slant: 1 where a face is seen nearly along itself: there even the relief ran together into strands, and the pattern fades
    // The mountain's two pictures are soft in one and drawn out along the beds in the other: under the hands they were hair and smoke.
    UNITY_BRANCH if (hold > 0)
    {
        float up = dot(V, lie), pit = 1, deep = 0.04 * saturate(up / 0.25) * saturate((5 - away) / 2) * saturate((0.9 - up) / 0.2);
        UNITY_BRANCH if (deep > 0 && up > 0) seen = Met(_HoldM, 1.8, deep, p, sx, sy, lie, V);
        pit = lerp(1, 1.3 - 0.75 * seen.w, saturate(deep / 0.03)); // the knobs stand in the light, between them it is dark
        Look h = Hold(_HoldD, _HoldN, _HoldM, 1.8, seen.xyz, sx, sy, lie), large = Hold(_HoldD, _HoldN, _HoldM, 6.7, seen.xyz + 2.3, sx, sy, lie); // the large one breaks up how often the small one repeats
        slant = saturate((0.34 - up) / 0.24);
        h.colour = lerp(h.colour, float3(0.29, 0.28, 0.25), 0.6 * slant); h.slope *= 1 - 0.5 * slant;
        h.colour *= 0.5 * lerp(1, large.colour / float3(0.29, 0.28, 0.25), 0.9);
        h.colour *= lerp(1, float3(0.85, 0.5, 0.36), saturate((0.48 - large.mask.b + (near.r - near.b) * 0.5) * 3.5) * 0.8); // iron and dirt gather where it is low, as red as the mountain beside it
        broad = large.mask.b;
        h.slope += large.slope * 0.6; h.mask.g *= large.mask.g * min(1, pit); h.colour *= pit;
        // Near by the snow ends in lumps a hand wide with a few crumbs, not along the grain of the rock, which frayed it into hair. It lies only on what is nearly level, so from above is right.
        float2 sunward = p.xz + _SunWay.xz / max(_SunWay.y, 0.35) * 0.045;
        lumps = Lumps(p.xz); shaded = saturate(_SunWay.y * 4) * (Lumps(sunward) - lumps);
        crumbs = lerp(crumbs, lumps, hold);
        k = Mix(k, h, hold);
    }
    k.colour = lerp(Grey(k.colour).xxx, k.colour, lerp(0.45, 0.8, hold)) * tint;
    // The scan's white crusts, brightened with the rest, stood on dark stone like flakes of paint.
    k.colour /= 1 + max(0, Grey(k.colour) - lerp(0.2, 0.13, home)) * lerp(3, 7, home);
    // The practice cliff is of the same stone as the boulders at its foot (blue; make_cliff_back.py).
    k.colour = lerp(k.colour, Grey(k.colour) * float3(1.09, 1.07, 1.03), 0.95 * home);
    // One picture's dark spots, equally thick everywhere, were a printed cloth: the crust stands thick here and is gone three steps on, and water has drawn dark bands down what is steep.
    UNITY_BRANCH if (home > 0)
    {
        float bald = smoothstep(0.44, 0.62, Cloud(q / 14).r + (k.mask.b - 0.5) * 0.25), runs = Cloud(float2((p.x + p.z * 0.8) / 6, p.y / 70)).b + (k.mask.b - 0.5) * 0.15;
        k.colour = lerp(k.colour, 0.16 * Grey(tint) * float3(1.12, 1.07, 1), 0.6 * bald * home);
        k.colour *= lerp(1, 0.55, smoothstep(0.55, 0.7, runs) * saturate((0.6 - n.y) / 0.4) * home);
    }
    // The practice cliff's own scan is soft and blotched seen from near: the relief of the stone gives it its edges back.
    float practice = home * saturate((16 - away) / 8) * (1 - hold);
    UNITY_BRANCH if (practice > 0)
    {
        float4 g = Grain(_CliffN, _CliffM, 1.3, p, sx, sy, lie);
        k.slope += g.xyz * practice;
        k.colour = lerp(k.colour, 0.2 * float3(1.08, 1, 0.9), 0.35 * practice) * (1 + (g.w - 0.5) * 0.7 * practice);
    }
    // Within arm's reach the grain of the stone itself.
    float grain = saturate((2.6 - away) / 1.6);
    UNITY_BRANCH if (grain > 0 && hold > 0)
    {
        // The same picture at a quarter of its size: crystals and the rims of the lichen.
        Look f = Hold(_HoldD, _HoldN, _HoldM, 0.47, seen.xyz + 0.7, sx, sy, lie);
        k.slope += f.slope * grain;
        k.colour *= lerp(1, Grey(f.colour) / 0.28, 0.75 * grain * (1 - 0.7 * slant)) * (1 + (f.mask.b - 0.5) * 0.4 * grain);
        k.mask.b = lerp(k.mask.b, (k.mask.b + f.mask.b) * 0.5, 0.6 * grain);
    }
    else UNITY_BRANCH if (grain > 0)
    {
        float4 g = Grain(_CliffN, _CliffM, 0.37, p, sx, sy, lie);
        k.slope += g.xyz * grain;
        k.colour *= 1 + (g.w - 0.5) * 0.9 * grain;
    }

    // From afar a face would look like masonry: its treads and gaps catch light that the plain mountain beside it does not. There it takes its light as one wall.
    float far = saturate((away - 20) / 100);
    float3 whole = normalize(TransformObjectToWorldDir(float3(0, 0.22, 1)));
    // Worked out at the corners of the triangles, the way from a dark fold to a worn edge was a soft shadow as from an airbrush: the grain of the stone breaks it up.
    float sharp = input.color.r * (1 - far), edge = saturate(input.color.g + (k.mask.b - 0.5) * 0.9 * (1 - home) * (1 - far));
    float own = Grey(SAMPLE_TEXTURE2D(_BaseColorMap, sampler_BaseColorMap, input.texCoord0.xy).rgb) / max(0.02, Grey(SAMPLE_TEXTURE2D_LOD(_BaseColorMap, sampler_BaseColorMap, input.texCoord0.xy, 7).rgb));
    k.colour *= lerp(1, clamp(own, lerp(0.45, 0.75, home), lerp(1.5, 1.2, home)), sharp * 0.6);
    // Corners hold dirt, edges are worn bright.
    k.colour *= lerp(lerp(0.62, 0.8, home), lerp(1.2, 1.1, home), saturate(lerp(edge, 0.62, far * 0.8) + (k.mask.b - 0.5) * 0.3));
    // Earth gathers in the hollows on top of the practice cliff.
    // Not on the back of a sheet: turned to the eye it passed for the floor of a hollow, and every slit between two scans was black with earth and moss.
    bool back = !input.isFrontFace;
    float hollow = back ? 0 : home * smoothstep(0.62, 0.4, edge + (k.mask.b - 0.5) * 0.5 + (near.r - 0.5) * 0.4) * smoothstep(0.5, 0.8, n.y);
    k.colour = lerp(k.colour, float3(0.052, 0.041, 0.028) * (0.5 + k.mask.b), 0.8 * hollow);
    float3 rough = normalize(lerp(lerp(n, surfaceData.normalWS, sharp * 0.85), whole, far * 0.7));
    float3 facing = normalize(rough - (k.slope - rough * dot(rough, k.slope)) * 1.2);
    if (!back) Grow(k, 0.35 + 0.6 * hollow, facing, n, p, near, open);

    // Where two scans run through each other (vertex alpha, see Joints in Rind.cs) the rock is cracked: a dark joint, now a finger wide, now a hair, instead of a cut.
    UNITY_BRANCH if (hold > 0 && home == 0 && input.color.a < 0.99)
    {
        float off = (input.color.a - 0.5) * 0.32, steep = length(float2(ddx(off), ddy(off)) / max(1e-6, float2(length(sx), length(sy)))); // how fast the two part: where they run side by side whole faces were black
        off = off / max(steep, 0.2) + (k.mask.b - 0.5) * 0.016;
        float wide = lerp(-0.012, 0.007, smoothstep(0.35, 0.65, broad)), open_ = smoothstep(wide + 0.014, wide, off) * smoothstep(0.2, 0.45, steep) * hold;
        k.colour *= lerp(1, 0.3, open_); k.mask.g *= lerp(1, 0.4, open_);
    }
    // Within reach snow has a body: it covers the grain of the rock under it, ends in a rounded rim and not in the rock's own crumbs, and takes light from the stone beside it. Before, it was white paint.
    float snow = smoothstep(540, 900, p.y + (near.r - 0.5) * 160), up = lerp(n.y, facing.y, lerp(0.4, 0.03, hold));
    float lies = snow * 0.42 + up - 1.02 + crumbs * lerp(0.35, 0.25, hold) - k.mask.b * lerp(0.1, 0.02, hold) - 0.5 * hold * saturate(input.color.g - 0.6);
    float white = smoothstep(0, lerp(0.16, clamp(fwidth(lies) * 1.5, 0.008, 0.08), hold), lies) * step(0.01, snow), thick = sqrt(saturate(lies / 0.3)) * white * hold; // round at the rim, as melting leaves it
    float over = hold * step(0.01, snow) * smoothstep(0, 0.03, lies + shaded * 0.25) * (1 - white); // the snow on the side of the sun throws its shadow on the rock
    float high = 0.035 * thick; // metres
    float3 rx = cross(sy, n), ry = cross(n, sx); float turned = dot(sx, rx);
    float3 rim = (ddx(high) * rx + ddy(high) * ry) * sign(turned) / max(abs(turned), 1e-9); rim /= max(1, length(rim) / 1.2);
    surfaceData.baseColor = lerp(saturate(k.colour * lerp(0.72, 1, open)), lerp(0.82, lerp(0.5, 0.66, thick) + 0.06 * (k.mask.b - 0.5), hold), white);
    surfaceData.baseColor *= 1 - 0.5 * over;
    surfaceData.perceptualSmoothness = lerp(k.mask.r * 0.35, 0.3, white);
    surfaceData.ambientOcclusion = lerp(k.mask.g * saturate(0.55 + edge), 1, white) * lerp(0.45, 1, open) * (1 - 0.45 * hold * step(0.01, snow) * smoothstep(-0.12, 0, lies) * (1 - white));
    surfaceData.normalWS = normalize(lerp(facing, n, white * lerp(0.7, lerp(0.4, 0.95, thick), hold)) - rim);
    Soak(Wet(p), surfaceData.normalWS.y, 1 - white, surfaceData.baseColor, surfaceData.perceptualSmoothness);
    // The practice cliff stands in the wood.
    UNITY_BRANCH if (SkyShare() < 1 && input.color.b * input.color.r > 0) Shade(input.color.b * step(0.01, input.color.r) * Among(p.xz, 4).x, surfaceData);
    // The light of the sky was already taken up with the scan's own colour and normal; take it again with those above.
    GetBuiltinData(input, V, posInput, surfaceData, 1, surfaceData.normalWS, 0, builtinData);
    // In its folds the sun comes back from the rock and the ground around: without that a face was a black square in the lit mountain.
    builtinData.bakeDiffuseLighting += surfaceData.baseColor * _SunLight.rgb * (0.07 + 0.07 * home) * saturate(_SunWay.y * 4) * (1 - far) * saturate(0.4 + edge);
#endif
}
