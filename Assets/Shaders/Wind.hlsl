#ifndef WILDCAMPING_WIND
#define WILDCAMPING_WIND

// xy: direction on the ground, z: speed in m/s. Set by Wind.cs.
float4 _Wind;

float WindHash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

float WindNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(WindHash(i), WindHash(i + float2(1, 0)), f.x), lerp(WindHash(i + float2(0, 1)), WindHash(i + 1), f.x), f.y);
}

// 0..1: gusts about 70 m across that travel with the wind.
float Gust(float2 at, float time)
{
    float2 p = at - _Wind.xy * _Wind.z * time;
    return WindNoise(p / 70) * 0.7 + WindNoise(p / 23) * 0.3;
}

AttributesMesh ApplyMeshModification(AttributesMesh input, float3 timeParameters)
{
    float time = timeParameters.x;
    float3 root = GetAbsolutePositionWS(TransformObjectToWorld(float3(0, 0, 0)));
    float3 here = GetAbsolutePositionWS(TransformObjectToWorld(input.positionOS));
    float3 arm = here - root;
    float own = WindHash(root.xz) * 6.283, force = _Wind.z / 8;
    float gust = Gust(root.xz, time);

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

    input.positionOS = TransformWorldToObject(GetCameraRelativePositionWS(here + move));
    return input;
}
#endif
