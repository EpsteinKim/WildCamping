#include "Assets/Shaders/Gust.hlsl"

// Heavy wool over a rope (Tools/make_airer.py): the rope holds it, and below that it leans before the gusts that bend the trees and swings back as a pendulum of its length, a few centimetres at the hem.
#define ROPE 1.66 // metres above the foot of the poles, where the rope sags
AttributesMesh ApplyMeshModification(AttributesMesh input, float3 timeParameters)
{
    float time = timeParameters.x;
    float3 root = GetAbsolutePositionWS(TransformObjectToWorld(float3(0, 0, 0))), here = GetAbsolutePositionWS(TransformObjectToWorld(input.positionOS));
    float hang = max(0, root.y + ROPE - here.y), reach = hang * hang / (hang + 0.25);
    float2 across = normalize(TransformObjectToWorldDir(float3(1, 0, 0)).xz), along = float2(-across.y, across.x);
    float y = dot(here.xz - root.xz, along), force = _Wind.z / 8, gust = Gust(root.xz, time);
    float lean = dot(across, _Wind.xy) * (0.02 + 0.09 * gust * gust);
    float swing = (0.012 + 0.035 * gust) * sin(time * 3.7 + y * 0.6) + 0.012 * sin(time * 5.9 - y * 4 - hang * 3); // the second runs along the hem
    float move = force * reach * (lean + swing);
    here.xz += across * move;
    here.y += move * move / max(2 * hang, 0.1);
    input.positionOS = TransformWorldToObject(GetCameraRelativePositionWS(here));
    return input;
}
