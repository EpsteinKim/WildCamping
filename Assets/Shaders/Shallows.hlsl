#ifndef WILDCAMPING_SHALLOWS
#define WILDCAMPING_SHALLOWS

// The gusts of Wind.hlsl, with a movement of our own for plants that stand in water.
#define STANDS_IN_WATER
#define ApplyMeshModification FoliageMeshModification
#include "Assets/Shaders/Wind.hlsl"
#undef ApplyMeshModification

// Set by Shallows.cs. Hull: middle (xz) and heading (zw) of the boat, far away when there is none. Float: its place, and in w how hard it stirs the water.
float4 _ShallowsHull;
float4 _ShallowsFloat;

// How far and which way something at `at` is pushed aside, in metres on the water.
float2 Parted(float2 at, float y)
{
    float2 off = at - _Walker.xz;
    float apart = length(off), near = saturate(1 - apart / 0.75) * step(abs(_Walker.y - y), 3);
    float2 push = off / max(apart, 0.05) * near * near * 0.55;

    // The hull is an ellipse; what it meets is laid over towards the nearer side.
    off = at - _ShallowsHull.xy;
    float2 ahead = _ShallowsHull.zw, side = float2(ahead.y, -ahead.x);
    float2 local = float2(dot(off, side), dot(off, ahead)) / float2(0.95, 2.3);
    float hull = saturate(1 - length(local));
    push += side * (local.x < 0 ? -1 : 1) * hull * 1.1;

    off = at - _ShallowsFloat.xz;
    apart = length(off);
    near = saturate(1 - apart / 0.3);
    return push + off / max(apart, 0.02) * near * near * 0.12 * _ShallowsFloat.w;
}

AttributesMesh ApplyMeshModification(AttributesMesh input, float3 timeParameters)
{
    float time = timeParameters.x;
    float3 here = GetAbsolutePositionWS(TransformObjectToWorld(input.positionOS));
    // Many stems share one mesh; the second picture coordinates hold where each one stands.
    float3 root = GetAbsolutePositionWS(TransformObjectToWorld(float3(input.uv1.x, 0, input.uv1.y)));
    float own = WindHash(root.xz) * 6.283, gust = Gust(root.xz, time), force = _Wind.z / 8;
    float2 push = Parted(root.xz, root.y);

#if defined(_WATER_PAD)
    // Leaves on the water rock on what is left of the waves, slide aside and are pulled back by their stalks.
    float swell = sin(time * 1.1 + dot(here.xz, _Wind.xy) * 1.9) * 0.5 + sin(time * 1.9 + dot(here.xz, float2(1.7, -2.3)) + own) * 0.3;
    here.y += swell * 0.006 * (0.4 + force);
    here.xz += push * 0.8 + _Wind.xy * 0.03 * force * (gust + 0.4 * sin(time * 0.7 + own));
    here.y -= saturate(length(push) * 1.5) * 0.04;
#elif defined(_WATER_WEED)
    // Under water nothing flutters: long slow waves run up the stems.
    float tall = max(here.y - root.y, 0), bend = tall * tall / (tall + 0.4);
    here.xz += bend * (float2(sin(time * 0.6 + own + tall * 1.7), cos(time * 0.47 + own * 1.7 + tall * 1.3)) * 0.16 + _Wind.xy * 0.12 * force);
    here.xz += push * saturate(tall * 1.5);
#else
    // Reeds bend like rods from the mud, shiver at the tips and rustle leaf by leaf.
    float tall = max(here.y - root.y, 0), bend = tall * tall / (tall + 1.2);
    float sway = force * (0.05 + 0.24 * gust * gust + 0.05 * gust * sin(time * 1.9 + own) + 0.02 * sin(time * 3.7 + own * 2));
    float shake = force * (0.2 + gust) * 0.014 * sin(time * 7.1 + own + dot(here, float3(5.1, 3.3, 4.7)));
    float2 lean = _Wind.xy * sway * bend + float2(-_Wind.y, _Wind.x) * force * 0.03 * bend * sin(time * 1.3 + own * 3);
    lean += push * saturate(tall) * (0.5 + 0.5 * tall);
    here.xz += lean + shake * saturate(tall);
    here.y -= dot(lean, lean) / max(2 * tall, 0.3);
#endif
    input.positionOS = TransformWorldToObject(GetCameraRelativePositionWS(here));
    return input;
}
#endif
