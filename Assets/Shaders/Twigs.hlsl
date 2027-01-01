// Dead branches one to three centimetres thick are thinner than a pixel from about 20 m on: a line was then drawn only where a pixel's middle happened to hit it, and fell apart into dashes.
// The second UV holds a branch's radius in the model's metres (0: leave alone) and the radius where it begins (Tools/make_dead_firs.py; 0: never left out, as the cords of the landing net, make_tackle.py).
// A branch is never drawn thinner than a pixel; one that would have to grow much for that is left out whole, the thinnest first, until from 150 m on hardly more than the trunk stands. Kept, they made white combs of the far trees.
// Coming nearer it grows out of the trunk while it needs 1.6 to 1.3 of its thickness: whole at once, it caught the eye. The third UV holds where it begins (x and z).
AttributesMesh ApplyMeshModification(AttributesMesh input, float3 timeParameters)
{
#if SHADERPASS != SHADERPASS_SHADOWS
    if (input.uv1.x > 0 && IsPerspectiveProjection())
    {
        // Measured at the tree's foot, so that all corners of a branch go together. 0.55: a three-sided branch shows at least 1.5 radii.
        float least = 0.55 * 2 * length(TransformObjectToWorld(float3(0, 0, 0)) - GetPrimaryCameraPosition()) / (abs(UNITY_MATRIX_P._m11) * _ScreenSize.y);
        float3x3 turn = (float3x3)GetObjectToWorldMatrix();
        float grown = input.uv1.y > 0 ? saturate(5.333 - least / (0.3 * input.uv1.y * length(turn._m00_m10_m20))) : 1;
        if (grown == 0) input.positionOS = 0;
        else
        {
            input.positionOS.xz = lerp(input.uv2.xy, input.positionOS.xz, grown);
            float grow = least / (input.uv1.x * length(mul(turn, input.normalOS)));
            input.positionOS += input.normalOS * input.uv1.x * (max(1, grow) - 1);
            // Within one pixel lie the bright top and the dark underside, and the pixels of a line caught now one, now the other: the thinner, the more of it is lit as one, facing the eye and the sky.
            float3 eye = GetPrimaryCameraPosition() - TransformObjectToWorld(float3(0, 0, 0));
            float3 one = TransformWorldToObjectNormal(normalize(float3(normalize(eye.xz + 1e-4), 0.6).xzy));
            float thin = saturate(1.5 * grow - 0.5);
            input.normalOS = normalize(lerp(input.normalOS, one, thin));
#ifdef ATTRIBUTES_NEED_COLOR
            input.color.r = lerp(1, 0.6, thin) * clamp(1 / grow, 0.5, 1); // the underside's share, and what it grew; Wet.hlsl darkens by it
#endif
        }
    }
#endif
#ifdef ATTRIBUTES_NEED_COLOR
    // The drowned firs' own (deadwood.mat): their trunks still carry how far the living fir swayed, nothing at the foot, and by it stood coal black in the water. Slimed brown under the lake's level, as sunken wood is.
    if (abs(_Thickness - 1) < 0.01 && _BaseColor.r > 0.99)
    {
        if (input.uv1.x <= 0) input.color.r = 1;
        input.color.r *= lerp(0.5, 1, smoothstep(-0.25, 0.1, GetAbsolutePositionWS(TransformObjectToWorld(input.positionOS)).y));
    }
#endif
    return input;
}
