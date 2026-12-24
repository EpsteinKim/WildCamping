#ifndef WILDCAMPING_SIFT
#define WILDCAMPING_SIFT
// Where a leaf covers only part of a pixel, that part of the frames shows it, and the temporal antialiasing makes an even veil of them. One hard limit made far needles either vanish or run together.
float Sift(float limit, float2 pixel)
{
#if SHADERPASS == SHADERPASS_SHADOWS
    int frame = 0; // a shadow that is kept for some frames must not flicker
#else
    int frame = (int)_TaaFrameInfo.z;
#endif
    float noise = InterleavedGradientNoise(pixel, frame);
#if SHADERPASS == SHADERPASS_SHADOWS
    if (noise < 1.5 * (0.6 - _Thickness)) return 2; // thin leaves let a part of the sun through, so a crown has greens between sunlit and black
#endif
    return limit * (0.4 + 1.5 * noise);
}
// Two levels of a tree melt into one another by a grain that moves as well. HDRP's own stands still, and black specks stayed on boughs before a bright cloud. 37: not the leaves' own pixels, or one level would keep all the thin ones.
void Melt(float2 pixel, float share)
{
#if SHADERPASS == SHADERPASS_SHADOWS
    int frame = 0;
#else
    int frame = (int)_TaaFrameInfo.z;
#endif
    clip(share - CopySign(InterleavedGradientNoise(pixel + 37, frame), share));
}
#define ComputeFadeMaskSeed(V, pixel) (pixel)
#define LODDitheringTransition(pixel, share) Melt(pixel, share)
#undef GENERIC_ALPHA_TEST
#define GENERIC_ALPHA_TEST(alpha, limit) DoAlphaTest(alpha, Sift(limit, posInput.positionSS));
#endif
