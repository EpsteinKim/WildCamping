TEXTURE2D(_RockD); TEXTURE2D(_RockN); TEXTURE2D(_RockM); TEXTURE2D(_CliffD); TEXTURE2D(_CliffN); TEXTURE2D(_CliffM);
SAMPLER(sampler_RockN);
#define STONE_SAMPLER sampler_RockN
#include "Assets/Shaders/Stone.hlsl"
#include "Assets/Shaders/Rain.hlsl"
#include "Assets/Shaders/Land.hlsl"
#include "Assets/Shaders/Spray.hlsl"

// boulder_grain.jpg on the two planes that face the surface most: its slope, and how bright it is beside its middle in w.
float4 Speck(float tile, float3 p, float3 dx, float3 dy, float3 n)
{
    float3 a = abs(n), w = max(0.001, a - min(a.x, min(a.y, a.z)) - 0.1); // never nothing at all: a face that looks along none of the axes was divided by it and stood black, like a hole
    w /= w.x + w.y + w.z;
    float4 k = 0;
    for (int axis = 0; axis < 3; axis++)
    {
        UNITY_BRANCH if (w[axis] > 0.02)
        {
            float3 g = SAMPLE_TEXTURE2D_GRAD(_RockN, sampler_RockN, Across(p, axis) / tile + axis * 0.37, Across(dx, axis) / tile, Across(dy, axis) / tile).rgb;
            float2 slope = g.xy * 2 - 1;
            k.xyz += w[axis] * Back(-slope / sqrt(max(0.05, 1 - dot(slope, slope))), axis);
            k.w += w[axis] * g.b * 2;
        }
    }
    return k;
}

float4 _StillPond, _StillTarn; // x, z, how far its shore reaches, height of its water. Set by WaterLevel.cs

// A loose stone of the valley. The scan gives its form, two pictures the ground has loaded anyway its grain, and where it lies gives the rest: soil at the foot, a dark band and
// a brown film at the water, moss on the shaded side, lichen where it is dry.
// Stones of the stream carry colours (StreamBuilder.Boulders): red how pale, green 0, blue up to a half how wet and from there how deep under water, alpha how much moss, and under water silt.
void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
    LitSurface(input, V, posInput, surfaceData, builtinData);
#if SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD
    float3 p = GetAbsolutePositionWS(posInput.positionWS), n = normalize(input.tangentToWorld[2]), facing = surfaceData.normalWS, colour = surfaceData.baseColor;
    float away = distance(p, _WorldSpaceCameraPos), scan = Grey(colour);
    bool stream = input.color.g < 0.5;
    // Seen near, the scan has some 2 px a centimetre: its blots are held back and the grain below carries the stone.
    colour = lerp(0.2 * float3(1.04, 1, 0.93), colour, 0.6) * 0.62;

    // In metres of the stone's own space, so that the grain stays on one that is carried.
    float4x4 to = GetWorldToObjectMatrix();
    float3x3 from = (float3x3)GetObjectToWorldMatrix();
    float3 size = float3(length(from._m00_m10_m20), length(from._m01_m11_m21), length(from._m02_m12_m22));
    float3 own = mul(to, float4(posInput.positionWS, 1)).xyz * size, ox = ddx(own), oy = ddy(own), lie = normalize(mul((float3x3)to, n) * size);
    float rough = saturate((60 - away) / 30), grain = saturate((7 - away) / 4), height = 0.5;
    UNITY_BRANCH if (rough > 0)
    {
        float4 g = Speck(1.5, own, ox, oy, lie);
        float3 slope = g.xyz * rough;
        colour *= lerp(1, g.w, rough);
        height = lerp(0.5, saturate(g.w * 0.5), rough);
        UNITY_BRANCH if (grain > 0)
        {
            g = Speck(0.37, own.yzx, ox.yzx, oy.yzx, lie.yzx);
            slope += g.zxy * grain * 0.6;
            colour *= lerp(1, g.w, grain * 0.6);
        }
        slope = mul(from, slope / size);
        facing = normalize(facing - (slope - facing * dot(facing, slope)));
    }

    float4 wide = Cloud(p.xz / 47 + p.y / 61), near = Cloud(own.xz / 9.1 + own.y * float2(0.13, -0.09) + wide.rg), small = Cloud(own.zx / 2.3 + own.y * float2(-0.31, 0.37));
    // One valley, one stone: a little paler or darker, warmer or cooler from place to place.
    colour *= lerp(0.82, 1.18, wide.r) * lerp(float3(0.96, 1, 1.05), float3(1.06, 1, 0.92), saturate(near.r * 2 - 0.5));
    if (stream) colour *= input.color.r * 2;

    float still = distance(p.xz, _StillPond.xy) < _StillPond.z ? _StillPond.w : distance(p.xz, _StillTarn.xy) < _StillTarn.z ? _StillTarn.w : 0, over = p.y - still;
    float wet = smoothstep(0.3, 0.1, over + (near.b - 0.5) * 0.25), under = smoothstep(0, 0.35, -over), stain = smoothstep(0.75, 0.3, over + (near.g - 0.5) * 0.5), dry = smoothstep(0.5, 1.2, over);
    if (stream) { wet = saturate(input.color.b * 2); under = saturate(input.color.b * 2 - 1); stain = saturate(wet * 1.5); dry = 1 - stain; }
    float foot = _GroundPlace.z > 0 ? p.y - Land(p.xz) : 1;

    // Lichen: pale crusts on what sees the sky and is seldom wet, a few of them ochre.
    float crust = dry * smoothstep(0.54, 0.6, small.r * 0.6 + near.a * 0.4 + (height - 0.5) * 0.12) * smoothstep(-0.3, 0.5, facing.y);
    colour = lerp(colour, lerp(float3(0.36, 0.37, 0.31), float3(0.29, 0.21, 0.1), smoothstep(0.64, 0.8, small.b)) * (0.6 + 0.8 * height), crust * 0.5);
    // Black weathering runs down from the top where rain runs.
    colour *= lerp(1, 0.55, dry * smoothstep(0.52, 0.68, Cloud(float2(own.x + own.z * 0.8, own.y * 0.12) / 3.7).g) * 0.7);

    // Waves scour what they reach; above, water leaves a dark rim, below a brown film grows in the light.
    colour *= lerp(1, float3(0.58, 0.56, 0.5), stain * (1 - under));
    colour = lerp(colour, colour * float3(0.85, 0.62, 0.32) + float3(0.012, 0.012, 0), under * 0.85);

    surfaceData.normalWS = facing;
    surfaceData.baseColor = colour;
    surfaceData.perceptualSmoothness = 0.1 + 0.15 * height;
    // Earth is splashed up its foot and the light of the sky hardly reaches there.
    float low = 1 - smoothstep(0, 0.16, foot + (small.g - 0.5) * 0.16);
    surfaceData.baseColor = lerp(surfaceData.baseColor, float3(0.1, 0.08, 0.055) * (0.6 + 0.8 * height), low * 0.7 * (1 - under));
    surfaceData.ambientOcclusion = lerp(0.45, 1, smoothstep(-0.02, 0.3, foot)) * lerp(1, 0.6 + 0.8 * height, 0.5 * rough);

    // Moss sits in cushions on the shaded side and in the damp near the ground, never where waves scour.
    float damp = 0.32 + 0.3 * n.z + 0.35 * (wide.g - 0.5) + 0.25 * smoothstep(0.7, 0.1, foot);
    float moss = stream ? input.color.a * (1 - under) : dry * saturate(damp) * smoothstep(-0.2, 0.6, n.y + 0.3) * saturate((700 - p.y) / 300);
    Overgrow(moss * smoothstep(0.4, 0.58, small.g * 0.45 + near.r * 0.4 + scan * 0.3), 0.5, small.b, surfaceData);

    Soak(Wet(p) * (1 - under), surfaceData.normalWS.y, 1, surfaceData.baseColor, surfaceData.perceptualSmoothness);
    Drench(wet * (1 - under), 1 - height, surfaceData);
    // Under water no film of it shines. Silt settles on top and in the gaps.
    UNITY_BRANCH if (under > 0)
    {
        surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, 0.1, saturate(under * 6));
        float silt = smoothstep(0.35, 0.8, (stream ? input.color.a : saturate(-over / 2.2)) + (n.y - 0.6) * 0.6 + (near.r - height) * 0.5) * under;
        surfaceData.baseColor = lerp(surfaceData.baseColor, float3(0.25, 0.215, 0.15) * (0.75 + 0.5 * near.r), silt * 0.8);
    }
    // The light of the sky was already taken up with the scan's own normal; take it again with the one above.
    GetBuiltinData(input, V, posInput, surfaceData, 1, surfaceData.normalWS, 0, builtinData);
#endif
}
