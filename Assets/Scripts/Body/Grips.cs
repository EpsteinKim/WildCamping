using UnityEngine;

/// How the right hand lies on each thing, in that thing's own space, +z along it on the index finger's side. The numbers are solved against the skin of the
/// hand by Tools/make_hands.sh grips and written here by its stage code. HandPose.Set mirrors them for the left hand.
public static class Grips
{
    /// In the space of a rod: the reel's stem between middle and ring finger, or the cork of a fly rod, the thumb on top. Butt: the other hand, about z = 0.
    public static readonly HandPose
        Spin = Made(new(0.0357f, 0.0349f, 0.0979f), new(-0.0859f, -0.7135f, 0.6954f), new(0.9766f, -0.1985f, -0.0829f), new(0.46f, -0.35f, 0.816f), 14.5f, 10.2f, 3.3f, 5.8f, 2.9f, -0.5f, 0.9f, -3.6f, 52.1f, 99.1f, 52.6f, 71f, 93.2f, 40.5f, 94.8f, 69f, 38.9f, 94.8f, 61.2f, 20.4f),
        Fly = Made(new(0.0297f, 0.0391f, 0.0498f), new(0.0357f, -0.709f, 0.7043f), new(0.9981f, -0.0104f, -0.0611f), new(0.441f, -0.339f, 0.831f), 39.1f, 21.6f, 21.7f, 21.9f, 17.5f, -2f, -0.5f, -4.5f, 69.4f, 96.3f, 48.3f, 88.1f, 86.6f, 42.6f, 93.7f, 71.7f, 24.8f, 96.7f, 61.9f, 15.5f),
        Butt = Made(new(0.0524f, 0.0103f, -0.0389f), new(-0.5391f, -0.5736f, 0.6167f), new(0.6859f, -0.724f, -0.0739f), new(0.533f, -0.359f, 0.766f), 31f, -1.5f, 5.8f, 5.8f, 1.9f, 1.4f, 1.9f, -2.9f, 65.1f, 93.6f, 53.1f, 81.1f, 82.8f, 49.9f, 90.4f, 74.7f, 43.7f, 92.7f, 69.2f, 31.2f);

    /// Between the pads: +z sticks out, the thumb lies on the +y side. A hook; the knob of a spinning reel; that of a fly reel; a fly line, drawn through between thumb and forefinger (these two from photographs).
    public static readonly HandPose
        Pinch = Made(new(-0.0568f, 0.1032f, -0.0273f), new(-0.0518f, -0.9471f, -0.3169f), new(-0.4808f, 0.3017f, -0.8233f), new(0.153f, -0.639f, 0.754f), 0f, 4.1f, 1.1f, -0.4f, -1.3f, -2.1f, 4.2f, 16.8f, 65.8f, 36.2f, 22.5f, 47.9f, 64.3f, 32.4f, 51.5f, 60.1f, 30.7f, 51.1f, 51.8f, 23.9f),
        Knob = Made(new(-0.0249f, 0.0635f, -0.094f), new(0.3227f, -0.9127f, 0.2507f), new(0.2306f, -0.1811f, -0.956f), new(0.35f, -0.292f, 0.89f), 0f, 7.2f, 0.1f, -1.5f, 0.3f, 15.4f, 29.8f, 6.4f, 37.2f, 67.5f, 34.5f, 40.1f, 73.2f, 36.7f, 56.4f, 82.3f, 41.9f, 69.7f, 81.3f, 40.6f),
        Crank = Made(new(-0.0249f, 0.0635f, -0.094f), new(0.3227f, -0.9127f, 0.2507f), new(0.2306f, -0.1811f, -0.956f), new(0.35f, -0.292f, 0.89f), 0f, 7.2f, 7f, 3f, 4f, 15.4f, 29.8f, 6.4f, 37.2f, 67.5f, 34.5f, 46f, 73f, 30f, 53f, 77f, 40f, 60f, 82f, 30f),
        FlyKnob = Made(new(0.014f, 0.0042f, -0.1306f), new(0.3613f, -0.2621f, 0.8949f), new(0.9158f, -0.0807f, -0.3934f), new(0.049f, -0.33f, 0.943f), -6.4f, 14.5f, -9.5f, -0.6f, -2.8f, 1.9f, 6.4f, 14f, 18.5f, 72.6f, 29.1f, 70.7f, 73.7f, 33.5f, 77f, 44.7f, 24.3f, 88.1f, 16.2f, 10.2f),
        Line = Made(new(0.1124f, 0.0206f, -0.0387f), new(-0.49f, -0.5927f, 0.6392f), new(0.8507f, -0.1651f, 0.4991f), new(0.27f, -0.498f, 0.824f), 10.8f, 10.2f, 0.6f, 0.1f, -1.5f, 3.9f, 8.9f, 8.2f, 50.4f, 60.1f, 30.3f, 66.6f, 42.4f, 23.4f, 79.8f, 23.8f, 14.1f, 88.1f, 9.7f, 7f);

    /// Round a bar along z, the back of the hand at +y. The pole of the net with the thumb along it; whole fists for bars of the radii below.
    public static readonly HandPose Net = Made(new(-0.0435f, 0.0291f, -0.0603f), new(0.7796f, 0.0473f, 0.6245f), new(0f, 0.9971f, -0.0755f), new(0.604f, -0.399f, 0.69f), 58.7f, 9.3f, 7.3f, 6.9f, 2.5f, 2.7f, 3.3f, -3.4f, 65.5f, 88f, 48f, 83f, 77.5f, 43.4f, 91.5f, 68.2f, 31f, 96.7f, 56.7f, 24.5f);
    static readonly float[] radii = { 0.004f, 0.01f, 0.018f, 0.03f, 0.045f, 0.06f };
    static readonly HandPose[] fists =
    {
        Made(new(-0.0593f, 0.0277f, 0.0087f), new(0.8554f, 0.0517f, 0.5154f), new(0f, 0.995f, -0.0998f), new(0.443f, -0.813f, 0.378f), 50f, -1.8f, -0.5f, 0.8f, 0.2f, 1.6f, 71.5f, 37f, 88.8f, 111.4f, 65f, 86.8f, 111.8f, 68.9f, 89.8f, 111.1f, 65.1f, 87.9f, 108.9f, 63.5f),
        Made(new(-0.0519f, 0.0296f, -0.0297f), new(0.8616f, 0.038f, 0.5062f), new(0f, 0.9972f, -0.0748f), new(0.687f, -0.709f, 0.161f), 36.2f, 0.3f, 3.4f, -1.2f, -1.3f, 22f, 62.5f, 44.6f, 84.1f, 97.7f, 45.5f, 90.6f, 92.6f, 40.1f, 81.6f, 92.8f, 51.3f, 85f, 98.5f, 48f),
        Made(new(-0.063f, 0.0408f, -0.029f), new(0.9503f, 0.0309f, 0.3099f), new(0f, 0.9951f, -0.0994f), new(0.433f, -0.73f, 0.528f), 53.1f, 0.1f, 0.5f, 0.7f, -0.3f, -4f, 26.9f, 27.3f, 68.2f, 68f, 33.3f, 75.4f, 69.9f, 32.6f, 76.7f, 60.2f, 33.6f, 76.5f, 46.5f, 27.4f),
        Made(new(-0.0387f, 0.0659f, 0.0154f), new(0.823f, -0.1202f, 0.5551f), new(0f, 0.9773f, 0.2116f), new(0.641f, -0.69f, 0.335f), 49.2f, 4.9f, 2.1f, 4.1f, -0.4f, -12.1f, 32f, 32f, 62.3f, 47.2f, 27.9f, 78.7f, 34.9f, 19.4f, 88.7f, 13.9f, 8f, 90.6f, 12.3f, 2.5f),
        Made(new(-0.0678f, 0.0872f, 0.0007f), new(0.8975f, -0.1263f, 0.4226f), new(0f, 0.9581f, 0.2863f), new(0.13f, -0.564f, 0.816f), -43.9f, 10.4f, 3.5f, 0.1f, -6.7f, 37f, 12.6f, 10.8f, 30.1f, 32.1f, 19.2f, 46.2f, 26.3f, 15.3f, 57.6f, 4.4f, 4f, 59.3f, -0.5f, -5.2f),
        Made(new(0.0114f, 0.0798f, -0.0452f), new(0.9928f, -0.0049f, -0.12f), new(0f, 0.9992f, -0.0405f), new(0.718f, -0.65f, 0.249f), 11.3f, -3.3f, 0.9f, 0.3f, 3.5f, -20.1f, 35.6f, 33.2f, 91.8f, 46.9f, 20.6f, 91f, 32.4f, 16.4f, 90.6f, 32.2f, 13.3f, 87.8f, 46.2f, 21.1f)
    };

    /// The open hand under a fish, by half its width at the belly: +z along it on the index finger's side, its lowest point at the origin, the back of the hand at +y.
    static readonly float[] widths = { 0.0075f, 0.013f, 0.017f, 0.022f, 0.042f, 0.062f };
    static readonly HandPose[] palms =
    {
        Made(new(-0.0445f, 0.0493f, -0.047f), new(0.8913f, -0.4509f, 0.0477f), new(0.451f, 0.871f, -0.1946f), new(0.671f, -0.623f, 0.403f), 0f, 2.9f, -1.8f, 1.1f, 2.4f, -9.6f, 19.1f, 31.6f, 66.2f, 84f, 44.8f, 72.9f, 93.5f, 51f, 77.9f, 83.4f, 44.9f, 81.2f, 76.2f, 40.3f),
        Made(new(-0.0723f, 0.0307f, -0.0256f), new(0.9906f, -0.1297f, 0.0431f), new(0.1351f, 0.977f, -0.1649f), new(0.739f, -0.477f, 0.477f), 0f, 0.1f, 0.7f, 0.5f, -1.5f, 7.4f, 21.9f, -16.5f, 68.3f, 30.3f, 20.7f, 64.6f, 44.6f, 28.2f, 70.3f, 31.1f, 18.7f, 63.1f, 25.1f, 13.7f),
        Made(new(-0.0543f, 0.0578f, 0.0482f), new(0.9322f, -0.345f, -0.1095f), new(0.357f, 0.9263f, 0.1204f), new(0.406f, -0.827f, 0.388f), 0f, 4.6f, 0.5f, -2.3f, -6.8f, -11.7f, 14.7f, -19.7f, 70.1f, 0.4f, 3.2f, 72.4f, -0.2f, -1.5f, 64.8f, 1.1f, 3.2f, 55.5f, 0.5f, 0.2f),
        Made(new(-0.0701f, 0.0396f, 0.0025f), new(0.996f, -0.0616f, 0.0644f), new(0.049f, 0.9821f, 0.182f), new(0.491f, -0.818f, 0.298f), 0f, 3.6f, 1.3f, -1f, -4.6f, -15.8f, 5.4f, -17.4f, 69.8f, 12.2f, 6.8f, 77.5f, 2.3f, 2.3f, 72.2f, 5.1f, 2.8f, 68f, -0.4f, -4.7f),
        Made(new(-0.0605f, 0.0506f, -0.0349f), new(0.9798f, -0.1988f, 0.0193f), new(0.1968f, 0.9773f, 0.0787f), new(0.273f, -0.957f, 0.102f), 0f, 8.1f, 2.9f, -2.4f, -7.1f, -10.7f, -4.5f, -17.3f, 55.6f, 6.5f, 6.6f, 62.7f, 0.6f, 1.1f, 57.5f, 1.4f, 3.4f, 50.8f, -0.3f, -4.5f),
        Made(new(-0.0717f, 0.0386f, 0.0257f), new(0.9941f, -0.0928f, 0.0561f), new(0.0706f, 0.9463f, 0.3154f), new(0.935f, -0.336f, 0.115f), 0f, 7.1f, 1.8f, -4.2f, -9.2f, -17.7f, 10.1f, 15f, 38.7f, 17.9f, 12.6f, 52.2f, 4.8f, 1.6f, 51.1f, 0.1f, 2.2f, 47.6f, -0.3f, -5f)
    };

    /// How anglers hold a fish, taken joint by joint from photographs (Tools/hands/trace.py, held.py), by half the height of its body where the hand is: +z to its head, +y its back,
    /// the middle of the body at the origin. Across the fingers of one hand, their tips up its near side, which is -x; under the belly, the near side at +x; round the root of the tail, near side -x.
    static readonly float[] lyingHigh = { 0.0121f, 0.02f, 0.028f, 0.034f }, undersHigh = { 0.034f, 0.04f, 0.051f, 0.0685f, 0.085f }, tailsHigh = { 0.017f, 0.022f, 0.027f, 0.034f, 0.046f };
    static readonly HandPose[] lying =
    {
        Made(new(0.0629f, 0.0326f, -0.0655f), new(-0.2148f, -0.8363f, 0.5045f), new(0.7249f, -0.4826f, -0.4915f), new(0.263f, -0.773f, 0.577f), 41.8f, -12.6f, -14.1f, 4.1f, 14.2f, 21f, -7.6f, -24.2f, 74.4f, 6.8f, 3.2f, 64.1f, 52.7f, 29f, 72.2f, 56.6f, 32.9f, 87.9f, 44.1f, 28.9f),
        Made(new(0.0703f, 0.0368f, -0.0576f), new(-0.2633f, -0.883f, 0.3887f), new(0.786f, -0.4299f, -0.4442f), new(0.263f, -0.835f, 0.483f), 31.2f, -10.9f, -14.2f, 3f, 14f, 15.4f, -10.4f, -24.8f, 68.2f, 6.2f, 3.9f, 60f, 51.3f, 28.3f, 66.8f, 52.9f, 31.6f, 77.9f, 39.4f, 27.3f),
        Made(new(0.0744f, 0.0367f, -0.0702f), new(-0.3087f, -0.9056f, 0.291f), new(0.7902f, -0.4144f, -0.4514f), new(0.224f, -0.919f, 0.324f), 25.3f, -10.4f, -14.1f, 2.6f, 14.1f, 11.3f, -12f, -25f, 65f, 5.5f, 3.9f, 56.7f, 50.8f, 28.3f, 63.8f, 51.3f, 31.2f, 72.7f, 38.8f, 27.4f),
        Made(new(0.0752f, 0.0362f, -0.0935f), new(-0.3305f, -0.912f, 0.2431f), new(0.7767f, -0.4091f, -0.4788f), new(0.254f, -0.913f, 0.319f), 26.3f, -9.4f, -14.1f, 2.4f, 14.1f, 5.5f, -12.2f, -25f, 63.1f, 4.8f, 3.7f, 55.6f, 50.2f, 28.1f, 63.2f, 50.9f, 31.1f, 71.9f, 38.9f, 27.5f)
    };
    static readonly float[] stoutsHigh = { 0.0121f, 0.02f, 0.028f, 0.034f };
    static readonly HandPose[] stouts =
    {
        Made(new(0.0644f, 0.0331f, -0.0647f), new(-0.2308f, -0.8372f, 0.4959f), new(0.7485f, -0.4784f, -0.4592f), new(0.264f, -0.767f, 0.585f), 40.4f, -11.6f, -14.2f, 3.7f, 14.2f, 20.1f, -8.1f, -24.4f, 72.1f, 7.5f, 4f, 64.1f, 52.4f, 28.5f, 71.8f, 55.2f, 32.4f, 86.8f, 43.6f, 28.7f),
        Made(new(0.0716f, 0.0376f, -0.067f), new(-0.2732f, -0.8847f, 0.3778f), new(0.8192f, -0.4198f, -0.3907f), new(0.271f, -0.838f, 0.474f), 29.7f, -10.6f, -14.2f, 2.2f, 14f, 13.6f, -11.4f, -24.9f, 67.2f, 6.5f, 4f, 60.1f, 49.7f, 27.6f, 67.2f, 50.2f, 30.2f, 77.6f, 37.4f, 26f),
        Made(new(0.0754f, 0.0421f, -0.0896f), new(-0.3336f, -0.9113f, 0.2416f), new(0.8131f, -0.4078f, -0.4153f), new(0.248f, -0.905f, 0.346f), 27.4f, -9.5f, -14.1f, 2.3f, 14.1f, 9.4f, -12.1f, -25f, 62.5f, 6.6f, 4.4f, 56.1f, 49.9f, 27.8f, 63.4f, 49.8f, 30.4f, 73.6f, 37.3f, 26.8f),
        Made(new(0.0768f, 0.0414f, -0.111f), new(-0.3407f, -0.9147f, 0.2177f), new(0.8267f, -0.4016f, -0.394f), new(0.205f, -0.94f, 0.272f), 27.2f, -9.6f, -14.1f, 2f, 14.1f, 8.2f, -12.1f, -25f, 60.8f, 7.4f, 4.5f, 55.9f, 48.1f, 27f, 62.6f, 48.7f, 30f, 71f, 37.1f, 26.6f)
    };
    static readonly HandPose[] unders =
    {
        Made(new(0.0842f, -0.058f, 0.0185f), new(-0.9928f, -0.1129f, -0.04f), new(0.1025f, -0.9736f, 0.204f), new(0.706f, -0.63f, 0.324f), 29.3f, -5.9f, -0.9f, 5f, 5.4f, 1.3f, 2.9f, 2.6f, 65.8f, 28.9f, 15.2f, 69.2f, 25.7f, 13.5f, 62.6f, 24.1f, 13f, 55.8f, 17.7f, 8.9f),
        Made(new(0.0869f, -0.0666f, 0.0194f), new(-0.9931f, -0.0477f, -0.107f), new(0.0239f, -0.9767f, 0.2132f), new(0.619f, -0.7f, 0.357f), 30.6f, -4.2f, -0.1f, 3.5f, 2f, -1.6f, 1.2f, 1.8f, 57.2f, 30.1f, 15.4f, 61.6f, 24.8f, 13.5f, 53.8f, 24.2f, 13.3f, 46.7f, 15.5f, 8.1f),
        Made(new(0.087f, -0.0837f, 0.0194f), new(-0.9929f, 0.0358f, -0.1136f), new(-0.0517f, -0.9887f, 0.1407f), new(0.596f, -0.718f, 0.359f), 28.8f, -2.3f, 0.4f, 2.6f, 0.6f, -0.1f, 2.1f, 2.2f, 49.4f, 29.2f, 14.9f, 54.3f, 24.2f, 12.9f, 46.3f, 24.4f, 13.3f, 37.3f, 17.9f, 9.3f),
        Made(new(0.091f, -0.1119f, 0.0191f), new(-0.9754f, 0.1897f, -0.1126f), new(-0.1944f, -0.9804f, 0.0323f), new(0.577f, -0.748f, 0.327f), 27.9f, 2.5f, 2.2f, 0.8f, -3.2f, 0.3f, 2.4f, 2.4f, 19.2f, 31.4f, 16f, 26.7f, 28f, 14.5f, 20.6f, 24.6f, 13.3f, 13.8f, 15.2f, 7.3f),
        Made(new(0.0958f, -0.1249f, 0.0188f), new(-0.9847f, 0.1547f, -0.0801f), new(-0.1602f, -0.9848f, 0.0672f), new(0.678f, -0.679f, 0.28f), 25.8f, 2.8f, 2.2f, 0.6f, -3.2f, 2.3f, 3.7f, 3.1f, 14.1f, 31.4f, 16f, 23.4f, 26.9f, 14.2f, 19f, 22.9f, 12.4f, 14f, 13.9f, 6.1f)
    };
    static readonly HandPose[] tails =
    {
        Made(new(-0.0295f, 0.0419f, -0.0802f), new(0.7526f, -0.1516f, 0.6407f), new(0.5052f, 0.757f, -0.4145f), new(0.267f, -0.621f, 0.737f), 54.6f, 14.5f, 5.2f, 3.3f, -0.8f, 7.6f, -11.8f, -25.1f, 60.1f, 13.9f, 9.8f, 62.7f, 69.2f, 43.1f, 78.7f, 78.2f, 43.5f, 84f, 73.3f, 41.2f),
        Made(new(-0.028f, 0.0426f, -0.0989f), new(0.7639f, -0.2043f, 0.6122f), new(0.5409f, 0.72f, -0.4347f), new(0.276f, -0.645f, 0.713f), 53.4f, 14.4f, 5.5f, 2.2f, -0.6f, 6.3f, -12.1f, -25.1f, 62.1f, 14.4f, 10.2f, 63.7f, 67.5f, 42.4f, 77.3f, 74.1f, 41.9f, 79.6f, 65.8f, 35.9f),
        Made(new(-0.0279f, 0.043f, -0.1267f), new(0.699f, -0.1528f, 0.6987f), new(0.5397f, 0.7536f, -0.3753f), new(0.241f, -0.587f, 0.773f), 60.6f, 15.5f, 7.1f, 0.1f, -6.5f, 9.9f, -9.9f, -25f, 54.1f, 11.2f, 8.9f, 56f, 60.1f, 39.1f, 68.7f, 65f, 37.6f, 66.2f, 67.7f, 34.6f),
        Made(new(-0.0196f, 0.0673f, -0.0767f), new(0.637f, -0.3112f, 0.7053f), new(0.4619f, 0.8865f, -0.0262f), new(0.274f, -0.617f, 0.738f), 52.3f, 14.3f, 5.8f, -5.6f, 0.6f, 6.5f, -11.2f, -25f, 49.7f, 18.5f, 10.1f, 59.2f, 43.1f, 27.7f, 68.8f, 44f, 25.1f, 78.7f, 51.2f, 27.9f),
        Made(new(-0.0682f, 0.0799f, -0.0451f), new(0.8265f, 0.0692f, 0.5586f), new(0.1318f, 0.941f, -0.3117f), new(0.238f, -0.633f, 0.737f), 58.1f, 13.4f, 9.2f, 1.3f, -6.2f, 10.5f, -12.5f, -25.2f, 41.8f, 10.5f, 7f, 51.4f, 17.6f, 11.6f, 54.8f, 18.7f, 11.4f, 55.6f, 20.7f, 11.9f)
    };

    public static void Fist(HandPose to, int side, float radius) => Between(to, side, radii, fists, radius, 1);
    /// Bends to add to a fist of about 2 cm, finger by finger from the index: closed all alike, the hand read as a mitten.
    static readonly float[] ease = { -13, -6, -7, -4, -6, -3, 1, 6, 1, 4, 26, 10 };
    public static void Ease(HandPose to)
    {
        for (int k = 0; k < 12; k++) to.Bend[1 + k / 3, k % 3] += ease[k];
        to.Splay[1] -= 6; to.Splay[2] += 2;
    }
    public static void Palm(HandPose to, int side, float wide) => Between(to, side, widths, palms, wide);
    /// `lying` is fitted to a fish half as wide as high, `stouts` to one three quarters as wide: see Stout.
    public static void Lying(HandPose to, int side, float high) => Between(to, side, lyingHigh, lying, high);
    public static void Stouts(HandPose to, int side, float high) => Between(to, side, stoutsHigh, stouts, high);
    /// 0 to 1: how far a body goes over from the one to the other; over 1 it is rounder still, like a catfish. Fish.belly leaves out the widest tenth, where the fingertips are.
    public static float Stout(float high, float wide)
    {
        float slim = Mathf.Lerp(0.58f, 0.485f, Mathf.InverseLerp(lyingHigh[0], lyingHigh[^1], high));
        return Mathf.Clamp((1.1f * wide / high - slim) / (0.75f - slim), 0, 1.5f);
    }
    public static void Under(HandPose to, int side, float high) => Between(to, side, undersHigh, unders, high, -1);
    public static void Tail(HandPose to, int side, float high) => Between(to, side, tailsHigh, tails, high, 1);

    /// `grows`: beyond the largest the hand goes out with the thing, up or down.
    static void Between(HandPose to, int side, float[] sizes, HandPose[] made, float size, int grows = 0)
    {
        int k = 0;
        while (k < sizes.Length - 2 && size > sizes[k + 1]) k++;
        HandPose a = made[k], b = made[k + 1];
        float t = Mathf.InverseLerp(sizes[k], sizes[k + 1], size);
        to.Set(a, side);
        to.Fingers(a, b, t);
        var wrist = Vector3.Lerp(a.Wrist, b.Wrist, t) + Vector3.up * (grows * Mathf.Max(0, size - sizes[^1]));
        to.Wrist = new Vector3(wrist.x * side, wrist.y, wrist.z);
        to.Rotation = Quaternion.Slerp(to.Rotation, HandPose.Own(b.Rotation, side), t);
    }

    static HandPose Made(Vector3 wrist, Vector3 ahead, Vector3 up, Vector3 thumb, params float[] fingers) // five splays, then the bends
    {
        var made = new HandPose { Wrist = wrist, Rotation = Quaternion.LookRotation(ahead, up), Thumb = thumb };
        for (int f = 0; f < 5; f++) { made.Splay[f] = fingers[f]; for (int j = 0; j < 3; j++) made.Bend[f, j] = fingers[5 + f * 3 + j]; }
        return made;
    }
}
