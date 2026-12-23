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
    return limit * (0.4 + 1.5 * InterleavedGradientNoise(pixel, frame));
}
#undef GENERIC_ALPHA_TEST
#define GENERIC_ALPHA_TEST(alpha, limit) DoAlphaTest(alpha, Sift(limit, posInput.positionSS));
#endif
