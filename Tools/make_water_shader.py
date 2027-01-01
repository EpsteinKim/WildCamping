"""Writes Assets/Shaders/WaterLighting.compute: HDRP's own water lighting, looking up the sky and the mirror probe straight along the reflected ray.
HDRP tilts that ray 11 degrees upwards to keep it off the ground below the horizon, which puts every mountain at the wrong height.
And Assets/Shaders/ScreenSpaceReflections.compute: HDRP's own, without the rays that come back towards the eye. Looking steeply down on water they met the hands and the line from behind and left black scraps of them.
And Assets/Shaders/VolumetricCloudsTrace.compute: HDRP's own, with closed cloud lit from above. HDRP lights its underside by what the ground throws up, a ground on which the clear sun shines although the cloud is before it:
under a low sun the whole land lay in blood red light. And with rolls and bellies under it: evenly lit it was one grey. `_Overcast` comes from Day.cs, and so does `_CloudGlow`, what the stars above it leave in it by night: with the moon down it was black, and so was all the land.
Run again after an HDRP upgrade."""
import glob
hdrp = glob.glob('Library/PackageCache/com.unity.render-pipelines.high-definition@*/Runtime/')[0]
water = open(hdrp + 'Material/Water/Water.hlsl').read()
old = 'R += preLightData.upDirection * WATER_NORMAL_REDIRECTION_FACTOR;'
assert water.count(old) == 1
# A ray that dips below the horizon would bounce off the water once more.
water = water.replace(old, 'R -= preLightData.upDirection * min(0.0, 2.0 * RdotUp);')
# Light turns by a quarter of a wave's slope where it enters water (1 - 1 / 1.33). HDRP shifts what lies below by the whole slope: a boulder at one's feet was folded into swirls like oil paint.
old = '''        bsdfData.normalWS, bsdfData.lowFrequencyNormalWS, bsdfData.frontFace,
        preLightData.disableIOR,'''
assert water.count(old) == 1
water = water.replace(old, old.replace('bsdfData.normalWS', 'bends', 1))
# By the true way through the water, and never quite still: as if everything near the eye lay 28 cm down, a hand 8 cm under was a lump without fingers.
old = 'ComputeWaterRefractionParams(positionWS, posInput.positionNDC, V,'
assert water.count(old) == 1
water = water.replace(old, '''float3 bends = 0.25 * bsdfData.normalWS;
    float under = 0;
    if (bsdfData.frontFace)
    {
        under = length(ComputeWorldSpacePosition(posInput.positionNDC, LoadCameraDepth(posInput.positionSS), UNITY_MATRIX_I_VP) - positionWS);
        bends *= max(1, 0.015 * smoothstep(0, 0.015, under) / max(under, 0.001));
    }
    else bends *= 4;
    ''' + old)
# HDRP takes all bending away where the water is nearer than a metre, most of all towards the edges of the picture, and one kneels nearer than that. Its function once more, without it: only the outermost tenth lies still, where there is nothing beyond to look up.
tools = open(hdrp + 'Water/Shaders/WaterUtilities.hlsl').read()
own = tools[tools.index('void ComputeWaterRefractionParams('):]
own = own[:own.index('\n}\n') + 3]
old = 'EdgeBlendingFactor(positionNDC, length(waterPosRWS))'
assert own.count(old) == 1
own = own.replace(old, 'EdgeBlendingFactor(positionNDC, 9)').replace('ComputeWaterRefractionParams(', 'BentLook(')
assert water.count('    ComputeWaterRefractionParams(positionWS') == 1
water = water.replace('    ComputeWaterRefractionParams(positionWS', '    BentLook(positionWS')
# A look that starts for the bed and meets a hand before it is bent only as far as the hand lies (FirstMet in LightNet.hlsl): bent as far as the bed, it gave the hand a second edge.
old = '''        refractedWaterPosRWS, distortedWaterNDC, absorptionTint);
'''
assert water.count(old) == 1
water = water.replace(old, old + '''    UNITY_BRANCH if (bsdfData.frontFace && posInput.linearDepth < 8 && under > 0.05)
    {
        distortedWaterNDC = FirstMet(posInput.positionNDC, distortedWaterNDC, posInput.linearDepth, Behind(posInput.positionNDC, posInput.linearDepth));
        refractedWaterPosRWS = ComputeWorldSpacePosition(distortedWaterNDC, SampleCameraDepth(distortedWaterNDC), UNITY_MATRIX_I_VP);
        absorptionTint = exp(-length(refractedWaterPosRWS - positionWS) * preLightData.extinction);
    }
    // One look a pixel cannot bend a thing thinner than the bend itself: the landing net's cords broke into flickering dots and the sunk half of its hoop was gone. Round it one looks straight down.
    UNITY_BRANCH if (bsdfData.frontFace && _NetAt.w > 0 && distance(GetAbsolutePositionWS(positionWS).xz, _NetAt.xz) < 2 * _NetAt.w)
    {
        distortedWaterNDC = lerp(posInput.positionNDC, distortedWaterNDC, smoothstep(1.4, 2, distance(GetAbsolutePositionWS(positionWS).xz, _NetAt.xz) / _NetAt.w));
        refractedWaterPosRWS = ComputeWorldSpacePosition(distortedWaterNDC, SampleCameraDepth(distortedWaterNDC), UNITY_MATRIX_I_VP);
        absorptionTint = exp(-length(refractedWaterPosRWS - positionWS) * preLightData.extinction);
    }
''')
line = '#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Water/Shaders/WaterUtilities.hlsl"\n'
assert water.count(line) == 1
water = water.replace(line, line + own)
# The net of light that ripples gather lies on whatever is seen through the water, on a hand and a fish as well as on the bed: so the water draws it, not each of them.
old = 'lighting.specularTransmitted = (cameraColor * bsdfData.caustics) *'
assert water.count(old) == 1
water = '#include "Assets/Shaders/LightNet.hlsl"\n#include "Assets/Shaders/RainCloud.hlsl"\n#include "Assets/Shaders/Polar.hlsl"\nstatic float polarHere = 1; // of this pixel\nreal3 EvaluateAmbientProbe(real3 normalWS); // HDRP\'s, included further down\nfloat _Overcast; // see Day.cs\nfloat4 _SunWay; // see Campfire.cs\nfloat4 _NetAt; // hoop of the sunk landing net, w its radius (Netting.cs)\n' + water.replace(old, 'lighting.specularTransmitted = cameraColor * NetLight(GetAbsolutePositionWS(refractedWaterPosRWS).xz, posInput.positionWS.y - refractedWaterPosRWS.y, length(refractedWaterPosRWS)) *')
# Closed cloud spreads the sun over the whole sky. What light still comes from its side drew a white glitter on the lake that no sky above it had.
old = '''    DirectLighting directLighting = ShadeSurface_Directional(lightLoopContext, posInput, builtinData, preLightData, lightData, bsdfData, V);
'''
assert water.count(old) == 1
# And sparks of the sun near by (Sparks in LightNet.hlsl): the crests that would throw them are too small and steep for the ripples drawn, so each counts as two and a half times as steep. Not under a low sun, whose own track on the water needs no help.
water = water.replace(old, old + '''    // The road of a low sun on the water: HDRP loses the slope of every ripple finer than a pixel, and between the far shore and one's feet nothing was left of it. As Cox and Munk found it on the sea: how many ripples lean just so
    // that they throw the sun into the eye. Near by they are drawn one by one, farther off only their number counts. A twelfth of its true strength, which would hide the float.
    float3 half_ = normalize(V - lightData.forward);
    float2 want = half_.xz / max(half_.y, 0.01);
    float near = smoothstep(6, 2.5, posInput.linearDepth), sparks = near * smoothstep(0.3, 0.6, -lightData.forward.y);
    // The moon keeps only an eighth of its sparks by one's feet, for Day.cs lights the ground three times as strongly by a full one: HDRP's own smooth ripples drew it there in thick white threads and rings beside the lantern's light.
    // A high moon is mirrored at one's feet and has no road: its threads reached twice as far out.
    if (dot(-lightData.forward, _SunWay.xyz) < 0.999) { directLighting.specular *= smoothstep(2.5, 6, posInput.linearDepth * lerp(1, 0.4, smoothstep(0.3, 0.6, -lightData.forward.y))); sparks *= 0.12; }
    UNITY_BRANCH if (sparks > 0) directLighting.specular += directLighting.diffuse * 60 * sparks * Sparks(GetAbsolutePositionWS(posInput.positionWS).xz, 2.5 * bsdfData.normalWS.xz / max(bsdfData.normalWS.y, 0.1), want, 2 * posInput.linearDepth / (_ScreenSize.y * abs(UNITY_MATRIX_P._m11)));
    UNITY_BRANCH if (bsdfData.frontFace && lightData.forward.y > -0.6 && dot(want, want) < 0.12 && dot(-lightData.forward, _SunWay.xyz) > 0.999)
    {
        float wide = 0.7 * length(posInput.positionWS) / (_ScreenSize.y * abs(UNITY_MATRIX_P._m11) * max(V.y, 0.01));
        want -= bsdfData.normalWS.xz / max(bsdfData.normalWS.y, 0.1) + 0.7 * Rippled(GetAbsolutePositionWS(posInput.positionWS).xz, wide, 0);
        float lost = lerp(0.0012, 0.003 + 0.0025 * _Wind.z, saturate(wide / 0.05));
        float3 sun = directLighting.diffuse * PI / max(ComputeWrappedDiffuseLighting(dot(bsdfData.lowFrequencyNormalWS, -lightData.forward), 1.2), 0.1);
        directLighting.specular += sun * smoothstep(0.6, 0.3, -lightData.forward.y) * min(2, 0.08 * F_Schlick(bsdfData.fresnel0, dot(V, half_)) * exp(-dot(want, want) / lost) / (PI * lost * 4 * max(V.y, 0.12)));
    }
    directLighting.specular *= 1 - smoothstep(0.1, 0.4, _Overcast); // before Day.cs spreads it: half covered it lay over the lake as a brown film with a white rim
    UNITY_BRANCH if (_Polar > 0) directLighting.specular *= Polarised(half_, V).x;
''')
# The cloud that brings the rain is drawn over the finished picture (Veil.shader), so the lake mirrored the bright sky behind it, in white floes brighter than any sky above. What it mirrors from there is held to the cloud's own grey; hills are darker anyway.
old = '    // Evaluate the total diffuse and specular terms\n'
assert water.count(old) == 1
water = water.replace(old, '''    UNITY_BRANCH if (_Spell.z > 0 && _Spell.x > -3 && bsdfData.frontFace)
    {
        float4 cloud = CloudAt(_WorldSpaceCameraPos, preLightData.iblR);
        float3 grey = 0.65 * Luminance(EvaluateAmbientProbe(float3(0, 1, 0)) * 0.4 + EvaluateAmbientProbe(float3(0, -1, 0)) * 0.25) * float3(0.88, 1, 1.17) * (1 + 0.9 * saturate(cloud.w));
        lighting.indirect.specularReflected = lerp(lighting.indirect.specularReflected, min(lighting.indirect.specularReflected, preLightData.specularFGD * grey), 0.9 * Covered(cloud.z, cloud.w, 0));
    }
    // Pocked by rain and seen aslant, water shows the near side of every ripple, which mirrors half of the sky at best: flat as HDRP draws it far off, it was brighter than the sky over it.
    lighting.indirect.specularReflected *= 1 - 0.4 * saturate(4 * _Rain.x) * smoothstep(0.25, 0.05, V.y);
    // Under closed cloud Day.cs gives the land a third less light (`closed`) and opens the eye, for a white sky: the bed had the less, the mirror over it all of that sky, and lay on it in flat white. Looking down it has the same third less.
    // Far out it stays the sky one sees over it.
    lighting.indirect.specularReflected *= 1 - 0.4 * _Overcast * smoothstep(0.25, 0.55, V.y);
    UNITY_BRANCH if (_Polar > 0 && bsdfData.frontFace)
    {
        float2 polar = Polarised(bsdfData.normalWS, V);
        polarHere = polar.x;
        lighting.indirect.specularReflected *= polar.x;
        lighting.indirect.specularTransmitted *= polar.y;
    }

''' + old)
src = open(hdrp + 'Water/Shaders/WaterLighting.compute').read()
line = '#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Water/Water.hlsl"'
assert src.count(line) == 1
src = src.replace(line, water)
# The lake is a plane and the shore flat triangles: where they met the water ended in straight pieces with corners. In its last few centimetres it now runs round bumps the ground has no triangles for, and round what stands out:
# the lighter things in the picture behind, as the ground's own heights are not known here.
line = 'void WATER_DEFERRED_LIGHTING(uint2 groupThreadId'
bumps = '''float Bumps(float2 p)
{
    float2 i = floor(p), f = p - i;
    f *= f * (3 - 2 * f);
    uint2 k = (uint2)((int2)i + 65536);
    return lerp(lerp(GenerateHashedRandomFloat(k), GenerateHashedRandomFloat(k + uint2(1, 0)), f.x), lerp(GenerateHashedRandomFloat(k + uint2(0, 1)), GenerateHashedRandomFloat(k + 1), f.x), f.y);
}

// The picture behind the water, blurred, about a pixel. Not by SampleCameraColor: at this point of the frame its scale is not yet this picture's. Once a larger one had been drawn (a mirror) it read past the edge,
// black from two thirds of the screen on, and the lake's edge had an upright step there.
float3 Around(uint2 at)
{
    uint wide, high, eyes;
    _ColorPyramidTexture.GetDimensions(wide, high, eyes);
    return SAMPLE_TEXTURE2D_X_LOD(_ColorPyramidTexture, s_trilinear_clamp_sampler, (at + 0.5) / float2(wide, high), 5).rgb;
}

'''
at = src.index('#if defined (USE_INDIRECT)', src.rindex('}', 0, src.index(line)))
src = src[:at] + bumps + src[at:]
line = '''    // Output to the color buffer
    _CameraColorTextureRW[COORD_TEXTURE2D_X(currentCoord)] = float4(finalColor, 1.0);'''
assert src.count(line) == 1
src = src.replace(line, '''    float over = posInput.positionWS.y - ComputeWorldSpacePosition(posInput.positionNDC, LoadCameraDepth(currentCoord), UNITY_MATRIX_I_VP).y;
    // The ground's mark, see Ground.shader: a hull, a hand and the back of a fish keep their waterline.
    UNITY_BRANCH if (bsdfData.frontFace && over < 0.06 && (stencilValue & 64) != 0)
    {
        float2 p = GetAbsolutePositionWS(posInput.positionWS).xz;
        float3 bed = LoadCameraColor(currentCoord);
        float stands = saturate(0.5 * Luminance(bed) / max(Luminance(Around(currentCoord)), 1e-5));
        finalColor = lerp(bed, finalColor, smoothstep(0, 0.006, over - 0.018 * stands - 0.022 * Bumps(p * 2.3) - 0.012 * Bumps(p * 7.1)));
    }
    // Round what one holds in the water at arm's length: the film that climbs it, a line of sky 2 to 3 mm high, broken as the water moves, and the shade under its bend. A sleeve goes in away from the eye, its dry part lies below or
    // beside the line in the picture, so all four sides are looked at. Only where something dry is next to it: a fish just under the surface gets none.
    UNITY_BRANCH if (bsdfData.frontFace && posInput.linearDepth < 2.2 && over > 0 && over < 0.014 && (stencilValue & 64) == 0)
    {
        int wide = clamp((int)(0.004 * _ScreenSize.y * abs(UNITY_MATRIX_P._m11) / posInput.linearDepth), 3, 14);
        bool dry = false;
        for (int side = 0; side < 4; side++)
        {
            int2 at = int2(currentCoord) + (side < 2 ? int2(side * 2 - 1, 0) : int2(0, side * 2 - 5)) * wide;
            float deep = LoadCameraDepth(at);
            dry = dry || abs(LinearEyeDepth(deep, _ZBufferParams) - posInput.linearDepth) < 0.06 && ComputeWorldSpacePosition((at + 0.5) * _ScreenSize.zw, deep, UNITY_MATRIX_I_VP).y > posInput.positionWS.y;
        }
        float nearby = smoothstep(2.2, 1.4, posInput.linearDepth);
        finalColor *= 1 - 0.4 * nearby * smoothstep(0.014, 0.004, over);
        if (dry) finalColor += 0.17 * nearby * smoothstep(0.0025, 0.001, over) * (0.15 + 0.85 * Bumps(GetAbsolutePositionWS(posInput.positionWS).xz * 60)) * EvaluateAmbientProbe(float3(0, 1, 0)) * GetCurrentExposureMultiplier();
    }
    // And at those the water climbs a few millimetres: a thin line of the sky just under what stands out of it. Not at stems and lines, which are thinner than the three points looked at.
    UNITY_BRANCH if (bsdfData.frontFace && posInput.linearDepth < 8)
    {
        // The pale sky on the slopes that lean away, half as strong again as real: under closed cloud, without the net, water at one's knees has no other sign.
        // It goes as what such a slope mirrors: an even eighth of the sky lay over the stones straight below in opaque white rags; on photographs the bed shows through it, and the mirror grows only farther off.
        finalColor += min(0.12, 0.5 * F_Schlick(0.02, saturate(dot(bsdfData.normalWS, V)))) * EvaluateAmbientProbe(float3(0, 1, 0)) * GetCurrentExposureMultiplier() * smoothstep(6, 2.5, posInput.linearDepth) * smoothstep(0.06, 0.3, dot(bsdfData.normalWS.xz, normalize(posInput.positionWS.xz))) * polarHere;
        int up = clamp((int)(3.5 / posInput.linearDepth), 1, 4);
        int2 above = int2(currentCoord) - int2(0, up), aside = int2(2 * up + 2, -up);
        float rim = LoadCameraDepth(above);
        float3 off = abs(float3(LinearEyeDepth(rim, _ZBufferParams), LinearEyeDepth(LoadCameraDepth(above + aside), _ZBufferParams), LinearEyeDepth(LoadCameraDepth(above - int2(aside.x, up)), _ZBufferParams)) - posInput.linearDepth);
        if (max(off.x, max(off.y, off.z)) < 0.12 && (GetStencilValue(LOAD_TEXTURE2D_X(_StencilTexture, above)) & 64) == 0
            && ComputeWorldSpacePosition((above + 0.5) * _ScreenSize.zw, rim, UNITY_MATRIX_I_VP).y > posInput.positionWS.y)
            finalColor += (0.22 * EvaluateAmbientProbe(float3(0, 1, 0)) * GetCurrentExposureMultiplier() + 0.8 * Around(currentCoord)) * smoothstep(1, 1.6, posInput.linearDepth); // not on a sleeve at arm's length: there it was a white cut four pixels wide
    }

''' + line)
open('Assets/Shaders/WaterLighting.compute', 'w').write('// Generated by Tools/make_water_shader.py\n' + src)
src = open(hdrp + 'Lighting/ScreenSpaceLighting/ScreenSpaceReflections.compute').read()
line = '#define SSR_TRACE_TOWARDS_EYE\n'
assert src.count(line) == 1
src = src.replace(line, '')
def swap(old, new):
    global src
    assert src.count(old) == 1, old
    src = src.replace(old, new)
swap('''    float3 rayPos;

    int  mipLevel  = 0;
''', '''    // Ours: things close by are taken for 35 cm thick. HDRP's hundredth of the distance is 4 cm at a boat's side, and rays that went on behind it brought back the sky, in blue saw teeth under the hull.
    // Not farther off, where twigs would mirror as curtains.
    float away = LinearEyeDepth(deviceDepth, _ZBufferParams), thickness = min(0.1, 0.35 / away);
    float thickScale = min(_SsrThicknessScale, rcp(1 + thickness));
    float thickBias = min(_SsrThicknessBias, -_ProjectionParams.y / (_ProjectionParams.z - _ProjectionParams.y) * thickness * rcp(1 + thickness));
    // And what is wide, close by, is a solid body 1.6 m deep: a ray that starts under a hull never comes out behind it. Wide: 12 cm to both sides and on along the ray there is still something before the ray.
    float deep = 1.6 / away, deepScale = rcp(1 + deep), deepBias = -_ProjectionParams.y / (_ProjectionParams.z - _ProjectionParams.y) * deep * deepScale;
    int2 wide = (int2)(0.06 / away * _ScreenSize.y * abs(UNITY_MATRIX_P._m11) * normalize(rayDir.xy));

    float3 rayPos;

    int  mipLevel  = 0;
''')
swap('bounds.z * _SsrThicknessScale + _SsrThicknessBias', 'bounds.z * thickScale + thickBias')
swap('''        belowMip0 = (mipLevel == 0) && belowFloor;

''', '''        belowMip0 = (mipLevel == 0) && belowFloor;
        UNITY_BRANCH if (belowMip0 && away < 12 && (miss || !hit))
        {
            float3 there = float3(LOAD_TEXTURE2D_X(_CameraDepthTexture, mipCoord + wide).r, LOAD_TEXTURE2D_X(_CameraDepthTexture, mipCoord + int2(-wide.y, wide.x)).r, LOAD_TEXTURE2D_X(_CameraDepthTexture, mipCoord + int2(wide.y, -wide.x)).r);
            float4 all_ = float4(there, bounds.z);
            if (all(all_ > rayPos.z && all_ * deepScale + deepBias <= rayPos.z)) { hit = true; miss = false; rayPos.z = bounds.z; break; }
        }

''')
# Haze does not reach what the screen mirrors: in rain a mountain stood black in the lake, cut off where the screen's share ends. Far things come from Mirror's picture then, which has the haze. Not near ones: a pool before a cliff has no such picture and stood white.
swap('''#ifdef DEBUG
    RW_TEXTURE2D(float4, _SsrDebugTexture);''', '''float4 _Rain; // see Rain.hlsl

#ifdef DEBUG
    RW_TEXTURE2D(float4, _SsrDebugTexture);''')
swap('''                    * PerceptualRoughnessFade(perceptualRoughness, _SsrRoughnessFadeRcpLength, _SsrRoughnessFadeEndTimesRcpLength);
''', '''                    * PerceptualRoughnessFade(perceptualRoughness, _SsrRoughnessFadeRcpLength, _SsrRoughnessFadeEndTimesRcpLength);
    opacity *= exp(-_Rain.x / 400 * LinearEyeDepth(LOAD_TEXTURE2D_X(_CameraDepthTexture, (uint2)(hitPositionNDC * _ScreenSize.xy)).r, _ZBufferParams));
''')
open('Assets/Shaders/ScreenSpaceReflections.compute', 'w').write('// Generated by Tools/make_water_shader.py\n' + src)
src = open(hdrp + 'Lighting/VolumetricClouds/VolumetricCloudsTrace.compute').read()
line = '#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Lighting/VolumetricClouds/VolumetricCloudsUtilities.hlsl"'
swap(line, 'float _Overcast, _CloudGlow, _HighSun, _CloudDusk; // see Day.cs\nfloat4 _Rain; // see Rain.hlsl\nstatic float cloudTone = 1;\n' + open(hdrp + 'Lighting/VolumetricClouds/VolumetricCloudsUtilities.hlsl').read())
line = '                float3 ambient = max(0, lerp(ambientTermBottom, ambientTermTop, relativeHeight));\n'
swap(line, line + '''                ambient = lerp(ambient, max(0, Luminance(ambientTermTop)) * float3(0.93, 1, 1.1), _Overcast) + _CloudGlow * float3(1.4, 1.2, 1.25); // the night's scatteringTint makes it grey again
                #ifndef TRACE_FOR_SKY // what is seen only: the light on the ground stays even
                // Closed cloud from below: broad rolls across the wind, dark where they are thick and pale between, lighter towards the sun and low over the land's end. Read once a ray, where it enters the cloud.
                cloudTone = 1 + 1.6 * _HighSun; // HDRP's fair weather clouds were greyer than old snow; in photographs they are the brightest thing there is
                UNITY_BRANCH if (_Overcast > 0)
                {
                    float3 at = AnimateShapeNoisePosition(rayMarchStartPS + float3(_WorldSpaceCameraPos.x, 0, _WorldSpaceCameraPos.z) * _CameraSpace), look = cloudRay.direction;
                    float3 roll = float3(dot(at.xz, _WindDirection), 0.65 * dot(at.xz, float2(-_WindDirection.y, _WindDirection.x)), at.y) / 12000; // longer, and they ran together over the ridges like rays of the sun
                    float finer = log2(1 + rayMarchRange.start * 3e-5 / max(look.y, 0.03)); // far off a pixel holds many of them
                    float thick = SAMPLE_TEXTURE3D_LOD(_Worley128RGBA, s_trilinear_repeat_sampler, roll, finer) + 0.35 * SAMPLE_TEXTURE3D_LOD(_Worley128RGBA, s_trilinear_repeat_sampler, roll * 3.4, 1 + finer) - 0.99; // 0.73 is the mean of that noise
                    float low = lerp(1, lerp(0.3, 2.5, saturate(4 * _Overcast - 3)), smoothstep(0.3, 0.06, cloudRay.envLighting.sunDirection.y)); // on photographs grass lies 3 stops under the sky: a broken deck was lit by the bare low sun and stood white over black hills, a closed one got nearly none and was as dark as the shore
                    cloudTone = lerp(cloudTone, low * (0.94 - 1.7 * thick + 0.12 * exp(-8 * max(look.y, 0)) + 0.15 * Pow4(saturate(0.5 + 0.5 * dot(look, cloudRay.envLighting.sunDirection)))), _Overcast * (1 - 0.6 * saturate(_Rain.x)));
                }
                #endif
''')
# The setting sun still reaches the clouds when the land has none, with nothing but red left in it and no limit: a round one stood behind the ridge like a planet.
line = '                volumetricRay.scattering = sunColor * volumetricRay.scattering;\n'
swap(line, line + '''                #ifndef TRACE_FOR_SKY // the light on the ground stays as it was: without this one cloud's red the evening's grass turned blue
                float lit = Luminance(volumetricRay.scattering), most = 0.9 * Luminance(ambientTermTop) * (1 - volumetricRay.transmittance); // on photographs such a cloud is no brighter than the sky behind it, its rim a pale pink, its body grey
                volumetricRay.scattering = lerp(volumetricRay.scattering, lit * most / max(lit + most, 1e-6) * float3(1.25, 0.95, 0.82), _CloudDusk);
                ambient = lerp(ambient, Luminance(ambient) * float3(0.95, 1, 1.1), 0.7 * _CloudDusk);
                #endif
''')
line = '    // Output the result\n'
swap(line, '    result.scattering *= cloudTone; // over the haze before the cloud too: under it nothing was left of the rolls\n\n' + line)
open('Assets/Shaders/VolumetricCloudsTrace.compute', 'w').write('// Generated by Tools/make_water_shader.py\n' + src)
