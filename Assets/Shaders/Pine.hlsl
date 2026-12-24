#ifndef WILDCAMPING_PINE
#define WILDCAMPING_PINE
// The bark of the old bent pine (Tools/make_bent_tree.py, Forest.BentBark): the firs' small scales lie in layers on plates, as they do on a real one, and long furrows part the plates.
// The mesh winds its UV round the lean and narrows it with the girth, so plates 7 cm wide at breast height are 2 cm wide under the crown. Whole turns: 24 plates round the trunk.
#define PLATES 24
float2 PinePlate(float2 cell)
{
    cell.x -= floor(cell.x / PLATES) * PLATES;
    return frac(sin(float2(dot(cell, float2(127.1, 311.7)), dot(cell, float2(269.5, 183.3)))) * 43758.5453);
}

// From a place in its cell to the middle of a plate.
float2 PineWay(float2 cell, float2 from)
{
    return float2(2, 1) * (float2(0.5, PinePlate(float2(cell.x, 7)).x) + float2(0.5, 0.45) * (PinePlate(cell) - 0.5) + float2(0, 0.5) - from);
}

void Pine(FragInputs input, inout SurfaceData surfaceData, inout BuiltinData builtinData)
{
    float2 uv = input.texCoord0.xy, p = uv * float2(PLATES / 3.0, PLATES / 7.5); // two and a half times as long as wide
    float2 pixel = fwidth(p);
    float3 was = max(surfaceData.baseColor, 0.002);
    float scales = Luminance(was) / 0.066, sky = 1;
    if (uv.x > 50) surfaceData.baseColor = lerp(was, Luminance(was), 0.75) * float3(1.75, 1.68, 1.6); // dead boughs: no bark left, silvery
    else
    {
        // What the plates come to on the whole (Tools/pine_flat.py). It takes over where one is 4 to 3 pixels wide, some 20 to 28 m off, and nothing is searched there.
        float high = smoothstep(4, 14, uv.y), deep = lerp(0.19, 0.09, high), near = saturate(3.5 - 10 * pixel.x);
        float3 bark = lerp(float3(1.5, 1.36, 1.22), float3(2.3, 1.42, 0.95), high), fallen = float3(1.75, 1.15, 0.8), tone = lerp(bark, fallen, 0.13) * lerp(0.95, 1, high);
        UNITY_BRANCH if (near > 0)
        {
            // Nothing here may break where the trunk's UV closes: every wave goes round in whole numbers.
            float turn = p.x * TWO_PI / PLATES;
            p += float2(0.13 * sin(p.y * 2.9 + 2 * sin(turn * 5)) + 0.07 * sin(p.y * 9.7 + turn * 11), 0.06 * sin(turn * 19 + p.y * 1.7)); // up and down only a little, or the cracks across end in hooks
            // Plates stand in columns, each column begun at its own height: long furrows along the grain, short cracks between one plate and the next above. Breadth counts double, or the plates end in points.
            float2 cell = floor(p), f = p - cell, middle = 0, plate = 0, down = 0;
            float least = 99, furrow = 0;
            int x, y;
            for (y = -2; y <= 1; y++) for (x = -1; x <= 1; x++)
            {
                float2 to = PineWay(cell + float2(x, y), f - float2(x, y));
                if (dot(to, to) < least) { least = dot(to, to); middle = to; plate = cell + float2(x, y); }
            }
            // How deep in a furrow, and which way it goes down.
            for (y = -2; y <= 1; y++) for (x = -1; x <= 1; x++)
            {
                float2 to = PineWay(cell + float2(x, y), f - float2(x, y)), across = to - middle;
                if (dot(across, across) < 1e-4) continue;
                across = normalize(across);
                // Some neighbours have not parted yet: plates of all lengths, furrows of all depths.
                float along = smoothstep(0.35, 0.85, abs(across.x)), parted = PinePlate(plate + cell + float2(x, y)).x, wide = lerp(0.09, 0.22 + 0.4 * parted, along);
                float d = dot(0.5 * (middle + to), across) + lerp(0.1, 0.16, along) * (scales - 1), blur = max(wide, dot(abs(across), pixel * float2(2, 1)) * 1.5);
                float here = lerp(0.65 * smoothstep(0.45, 0.9, parted), 0.5 + 0.5 * parted, along) * saturate(1 - d / blur) * wide / blur;
                if (here > furrow) { furrow = here; down = normalize(across * float2(5, 1)); }
            }
            furrow *= lerp(1, 0.45, high); // young bark peels in paper, it does not crack
            surfaceData.normalWS = normalize(surfaceData.normalWS + (input.tangentToWorld[0] * down.x + input.tangentToWorld[1] * down.y) * 1.3 * near * sin(PI * saturate(furrow)));
            float2 own = PinePlate(plate + 31);
            float3 seen = lerp(bark * lerp(0.78, 1.22, own.x), fallen, 0.7 * smoothstep(0.72, 0.9, own.y)); // where scales have just fallen
            seen *= lerp(1, float3(0.33, 0.25, 0.2), smoothstep(0.15, 0.9, furrow));
            tone = lerp(tone, seen, near);
            deep = lerp(deep, furrow, near);
        }
        surfaceData.baseColor = was * tone;
        sky = 1 - 0.55 * deep;
    }
    builtinData.bakeDiffuseLighting *= surfaceData.baseColor / was * sky; // LitSurface has already lit it with the sky
}
#endif
