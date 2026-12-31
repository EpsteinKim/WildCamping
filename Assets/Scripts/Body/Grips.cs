using UnityEngine;

/// How the right hand lies on each thing, in that thing's own space, +z along it on the index finger's side. The numbers are solved against the skin of the
/// hand by Tools/make_hands.sh grips and written here by its stage code. HandPose.Set mirrors them for the left hand.
public static class Grips
{
    /// In the space of a rod: the reel's stem between middle and ring finger, or the cork of a fly rod, the thumb on top. Butt: the other hand, about z = 0.
    public static readonly HandPose
        Spin = Made(new(0.0357f, 0.0349f, 0.0979f), new(-0.0859f, -0.7135f, 0.6954f), new(0.9766f, -0.1985f, -0.0829f), new(0.476f, -0.393f, 0.787f), 21.7f, 3.9f, 2.4f, 0.8f, -4.4f, 1.6f, 13f, 22.1f, 44.3f, 100.8f, 58.2f, 83.8f, 85.9f, 39.6f, 98.7f, 65.6f, 36.3f, 104.3f, 57.5f, 23.6f),
        Fly = Made(new(0.0299f, 0.0313f, 0.0372f), new(0.0412f, -0.5593f, 0.828f), new(0.9982f, -0.0131f, -0.0585f), new(0.484f, -0.177f, 0.857f), 38.3f, 29.2f, 28.1f, 28.1f, 22.6f, 1.1f, 9.1f, 22.2f, 46.5f, 98.4f, 53.8f, 77.9f, 90.7f, 40.3f, 92.2f, 71.5f, 29.1f, 101.4f, 58.3f, 10.9f),
        Butt = Made(new(0.0524f, 0.0103f, -0.0389f), new(-0.5391f, -0.5736f, 0.6167f), new(0.6859f, -0.724f, -0.0739f), new(0.583f, -0.301f, 0.755f), 18f, -1.5f, 5.8f, 5.8f, 1.9f, -0.1f, 11.3f, 28.8f, 65.1f, 93.6f, 53.1f, 81.1f, 82.8f, 49.9f, 90.4f, 74.7f, 43.7f, 92.7f, 69.2f, 31.2f);

    /// Between the pads: +z sticks out, the thumb lies on the +y side. A hook; the hook in a fish's mouth, the forearm in line with the hand; the knob of a spinning reel; that of a fly reel; a fly line, drawn through between thumb and forefinger (these two from photographs).
    public static readonly HandPose
        Pinch = Made(new(-0.0568f, 0.1032f, -0.0273f), new(-0.0518f, -0.9471f, -0.3169f), new(-0.4808f, 0.3017f, -0.8233f), new(0.118f, -0.702f, 0.702f), 0f, 4.1f, 1.1f, -0.4f, -1.3f, 0.1f, 5.8f, 22f, 65.8f, 36.2f, 22.5f, 47.9f, 64.3f, 32.4f, 51.5f, 60.1f, 30.7f, 51.1f, 51.8f, 23.9f),
        Take = Made(new(-0.0462f, -0.0083f, -0.1083f), new(0.3822f, -0.6028f, 0.7004f), new(0.1294f, -0.7156f, -0.6864f), new(0.157f, -0.469f, 0.869f), 0f, 2.5f, -1.5f, -0.4f, 0.4f, 12.8f, 6.8f, 21.9f, 47.5f, 60.3f, 25.3f, 52.8f, 72.3f, 38.2f, 61.8f, 75f, 37.8f, 66.1f, 70.8f, 35.1f),
        Knob = Made(new(-0.0249f, 0.0635f, -0.094f), new(0.3227f, -0.9127f, 0.2507f), new(0.2306f, -0.1811f, -0.956f), new(0.344f, -0.292f, 0.892f), 0f, 7.2f, 0.1f, -1.5f, 0.3f, 15.1f, 28.1f, 21.9f, 37.2f, 67.5f, 34.5f, 40.1f, 73.2f, 36.7f, 56.4f, 82.3f, 41.9f, 69.7f, 81.3f, 40.6f),
        Crank = Made(new(-0.0274f, -0.0071f, -0.1108f), new(0.4015f, -0.6523f, 0.6429f), new(0.3687f, -0.5274f, -0.7654f), new(0.438f, -0.607f, 0.663f), 0f, 1.9f, -1.3f, 0.4f, 0.5f, 19.2f, 9.6f, 21.9f, 53.4f, 60.4f, 31.4f, 60.1f, 81.5f, 41.6f, 69.2f, 84.1f, 42f, 72.6f, 82.6f, 41.3f),
        FlyKnob = Made(new(-0.0085f, 0.0097f, -0.1092f), new(0.1165f, -0.7699f, 0.6274f), new(0.2798f, -0.5807f, -0.7645f), new(0.365f, -0.499f, 0.786f), 0f, -0.5f, -1.2f, 0.4f, 0.5f, 13.2f, 18.4f, 21.9f, 52.8f, 64.5f, 24.3f, 60.4f, 81.6f, 41.5f, 69.4f, 84.1f, 42.1f, 72.6f, 82.7f, 41.3f),
        Line = Made(new(0.1124f, 0.0206f, -0.0387f), new(-0.49f, -0.5927f, 0.6392f), new(0.8507f, -0.1651f, 0.4991f), new(0.165f, -0.491f, 0.855f), 10.8f, 10.2f, 0.6f, 0.1f, -1.5f, 3f, 2.4f, 22f, 51.9f, 60.1f, 32.8f, 66.6f, 88f, 44f, 79.8f, 84f, 41f, 88.1f, 80f, 38f);

    /// The eating bowl standing on the open hand, its foot at the origin and its rim towards -y: the thumb comes over the rim, the fingers up the far wall.
    public static readonly HandPose Bowl = Made(new(-0.0785f, 0.0378f, 0.0246f), new(0.9907f, -0.0312f, -0.1322f), new(0.0518f, 0.9864f, 0.156f), new(0.423f, -0.894f, 0.146f), 0f, 6.2f, 1.5f, -3.9f, -8.8f, 3.8f, 0.1f, -17.4f, 43.3f, -0.2f, -2.9f, 46.6f, 0f, 2.7f, 44.8f, -0.3f, -2.6f, 46.1f, 0f, 0.7f);

    /// Round a bar along z, the back of the hand at +y. The pole of the net with the thumb along it; whole fists for bars of the radii below.
    /// A roasting stick along z, the thumb on top of it towards the fire (+z).
    public static readonly HandPose Stick = Made(new(0.0271f, 0.041f, -0.0584f), new(0.0822f, -0.7043f, 0.7052f), new(0.9966f, 0.0556f, -0.0607f), new(0.412f, -0.031f, 0.91f), -29.9f, 16.7f, 18.8f, 19.5f, 16.5f, 1.9f, 12.1f, 29.7f, 76.5f, 103.1f, 51.8f, 91.3f, 94.1f, 47.7f, 94.7f, 78.9f, 26.3f, 97.1f, 59.4f, 17.6f);
    /// Whittling: the wood in the left hand, the thumb along it towards the cut; the knife's handle, the thumb along the back of the blade.
    public static readonly HandPose Wood = Made(new(0.028f, 0.0405f, -0.058f), new(0.0633f, -0.7072f, 0.7042f), new(0.9979f, 0.0331f, -0.0565f), new(0.48f, 0.001f, 0.877f), -17.1f, 17.7f, 19.5f, 20.1f, 15.8f, 4.5f, 11.7f, 28.9f, 72.8f, 100.6f, 49.1f, 90.5f, 92.1f, 43.5f, 94.3f, 77.3f, 22.6f, 96.8f, 61.3f, 20f);
    /// The butt of the float rod held for the knife from beneath (Engraving): as the wood, on thicker cork.
    public static readonly HandPose Cork = Made(new(0.0278f, 0.0406f, -0.0477f), new(0.071f, -0.7088f, 0.7018f), new(0.997f, 0.0282f, -0.0724f), new(0.585f, -0.066f, 0.809f), 11.2f, 19.4f, 20.4f, 20.6f, 17.2f, 2.4f, 10.2f, 28.6f, 68.8f, 96.4f, 46.6f, 87.1f, 86.8f, 43.6f, 93.8f, 73.3f, 24.1f, 95.9f, 63.4f, 14.9f);
    public static readonly HandPose Knife = Made(new(0.0301f, 0.0387f, -0.0518f), new(0.0316f, -0.7102f, 0.7032f), new(0.9981f, -0.0152f, -0.0602f), new(0.524f, -0.182f, 0.832f), 14.4f, 17.9f, 19.8f, 20.2f, 16.5f, -5f, 9.8f, 28.6f, 71f, 96f, 51.7f, 89.4f, 88.6f, 41.5f, 94.2f, 74.4f, 22.4f, 96.2f, 59.1f, 17.4f);
    /// The same knife as a pencil, for lines cut into cork (Engraving): +y the thumb's side, the origin between the pads, the rest of the handle over the web of the thumb.
    public static readonly HandPose Pencil = Made(new(-0.0978f, 0.0317f, -0.073f), new(0.6996f, -0.7036f, 0.1246f), new(-0.2157f, -0.3742f, -0.9019f), new(0.353f, -0.311f, 0.883f), 0f, 4.6f, -2f, -1.4f, 0.1f, 20.8f, 15.4f, -12.1f, 34.3f, 57f, 29.5f, 39.7f, 68.2f, 34.7f, 55.8f, 74.4f, 38.1f, 61.5f, 68.1f, 33.5f);
    /// A bare blank turned between thumb and two fingers (Winding), its short end back past the web of the thumb.
    public static readonly HandPose Twirl = Made(new(-0.0105f, 0.014f, -0.1239f), new(0.3187f, -0.6282f, 0.7098f), new(0.5355f, -0.4986f, -0.6817f), new(0.171f, -0.465f, 0.869f), 0f, 0.1f, 9.3f, 2.6f, 0f, 0.1f, 14.3f, 21.3f, 46.2f, 24.6f, 22.6f, 63.8f, 100.5f, 48.4f, 61.3f, 82.8f, 43.9f, 63.8f, 71.1f, 35.6f);
    public static readonly HandPose Net = Made(new(-0.0435f, 0.0291f, -0.0603f), new(0.7796f, 0.0473f, 0.6245f), new(0f, 0.9971f, -0.0755f), new(0.684f, -0.318f, 0.657f), 46.6f, 9.3f, 7.3f, 6.9f, 2.5f, -0.2f, 11f, 28.6f, 65.5f, 88f, 48f, 83f, 77.5f, 43.4f, 91.5f, 68.2f, 31f, 96.7f, 56.7f, 24.5f);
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
        Made(new(0.0367f, 0.0576f, -0.0866f), new(-0.0135f, -0.5073f, 0.8617f), new(0.9754f, 0.1828f, 0.123f), new(0.397f, -0.264f, 0.879f), 60f, 6.1f, 3.5f, -13.7f, 1f, 7.3f, 39.8f, -19.1f, 3.7f, 54.7f, 31.9f, 33.1f, 52.4f, 23.3f, 35.8f, 98.1f, 46.7f, 88.8f, 61.7f, 28.5f),
        Made(new(0.0451f, 0.0453f, -0.067f), new(-0.0109f, -0.4762f, 0.8793f), new(0.973f, 0.1977f, 0.1191f), new(0.465f, -0.407f, 0.786f), 50f, 5.6f, 2.5f, -14.5f, 2.9f, 4.5f, 38.4f, -18.4f, 6f, 58.1f, 32.9f, 43f, 47.4f, 21.4f, 44f, 83.6f, 41.4f, 85.9f, 50.1f, 24f),
        Made(new(0.0413f, 0.0379f, -0.0643f), new(0.0387f, -0.4433f, 0.8955f), new(0.9519f, 0.2891f, 0.102f), new(0.571f, -0.377f, 0.729f), 52.3f, 8f, 3f, -14.6f, 2.9f, -1.5f, 37.6f, -16.9f, 4f, 57f, 32.8f, 43.4f, 47.3f, 21.4f, 45.2f, 82.7f, 40.9f, 85.9f, 50.1f, 24f),
        Made(new(0.0446f, 0.0346f, -0.0736f), new(0.0174f, -0.4888f, 0.8722f), new(0.961f, 0.249f, 0.1204f), new(0.66f, -0.324f, 0.678f), 58.7f, 8.7f, 3.7f, -14.5f, 2.7f, -7.6f, 35.7f, -18.2f, 3.6f, 56.4f, 32.6f, 42.5f, 46.7f, 21.2f, 44.8f, 80.8f, 40.3f, 84.3f, 49.5f, 23.8f)
    };
    static readonly float[] stoutsHigh = { 0.0121f, 0.02f, 0.028f, 0.034f };
    static readonly HandPose[] stouts =
    {
        Made(new(0.046f, 0.0588f, -0.0771f), new(-0.0317f, -0.5569f, 0.83f), new(0.9851f, 0.1229f, 0.1201f), new(0.451f, -0.271f, 0.85f), 60f, 4.2f, 2.2f, -14.2f, 3.2f, 4.2f, 42.8f, -16.3f, 10.8f, 57f, 32.2f, 41.4f, 47.6f, 21.5f, 41.8f, 85.8f, 42.6f, 86.3f, 50.6f, 24.2f),
        Made(new(0.0512f, 0.0481f, -0.0743f), new(-0.0521f, -0.5328f, 0.8447f), new(0.9794f, 0.1381f, 0.1476f), new(0.533f, -0.28f, 0.798f), 59.4f, 6.5f, 2.5f, -14.4f, 2.8f, 0.1f, 39.6f, -18.2f, 4.9f, 57.5f, 32.8f, 43f, 46.3f, 21f, 43.8f, 80.4f, 40.3f, 83.8f, 49.5f, 23.9f),
        Made(new(0.0525f, 0.0372f, -0.074f), new(-0.0221f, -0.5056f, 0.8625f), new(0.9813f, 0.1542f, 0.1155f), new(0.611f, -0.309f, 0.729f), 58f, 7.1f, 2.6f, -14.6f, 5.1f, -4.3f, 35.7f, -20f, 4.9f, 57.3f, 32.7f, 43.5f, 46.6f, 21.1f, 45.8f, 79.3f, 39.7f, 84.3f, 46.2f, 21.7f),
        Made(new(0.0564f, 0.0303f, -0.0801f), new(-0.0368f, -0.5211f, 0.8527f), new(0.9894f, 0.1008f, 0.1043f), new(0.674f, -0.232f, 0.701f), 60.1f, 7.5f, 3.2f, -14.6f, 5.7f, -8.2f, 35.5f, -19.4f, 5.7f, 56.1f, 32.1f, 43.2f, 45.9f, 20.8f, 45.8f, 77.4f, 38.7f, 83.2f, 44.2f, 20.5f)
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

    /// Palm down over small slim things, the fingers laid along them and the thumb brought under; and the same hand before it closes. In the space of what lies under forefinger and middle finger, +z along it
    /// to the fingertips, +y to the back of the hand. Reckoned by Tools/hands/gather.py.
    public static readonly HandPose Gathering = Made(new(0.0114f, -0.0455f, -0.1165f), new(0, 0.669f, 0.743f), new(0, 0.743f, -0.669f), new(0.22f, -0.28f, 0.94f), 28, 0, 0, 0, 0, 7, 26, 10, 27, 15, 8, 31, 17, 9, 33, 18, 10, 32, 19, 12),
        Gaping = Made(default, Vector3.forward, Vector3.up, new(0.4f, -0.3f, 0.87f), 15, -3, 0, 2, 5, 0, 10, 8, 12, 16, 9, 14, 19, 10, 17, 21, 12, 20, 23, 14);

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
