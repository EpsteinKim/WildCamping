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

    /// Between the pads: +z sticks out, the thumb lies on the +y side. A hook or line; the knob of a spinning reel; that of a fly reel.
    public static readonly HandPose
        Pinch = Made(new(-0.0568f, 0.1032f, -0.0273f), new(-0.0518f, -0.9471f, -0.3169f), new(-0.4808f, 0.3017f, -0.8233f), new(0.153f, -0.639f, 0.754f), 0f, 4.1f, 1.1f, -0.4f, -1.3f, -2.1f, 4.2f, 16.8f, 65.8f, 36.2f, 22.5f, 47.9f, 64.3f, 32.4f, 51.5f, 60.1f, 30.7f, 51.1f, 51.8f, 23.9f),
        Knob = Made(new(-0.0415f, -0.0093f, -0.1071f), new(0.7751f, -0.1318f, 0.6179f), new(0.6199f, 0.3481f, -0.7033f), new(0.426f, -0.265f, 0.865f), 0f, -1.6f, 0f, 0f, 0.2f, -8.8f, 18.2f, 16.6f, 57.4f, 87.6f, 43.6f, 61.6f, 87.1f, 43.6f, 68.4f, 84.1f, 42.1f, 73.2f, 79.5f, 39.7f),
        FlyKnob = Made(new(0.0436f, 0.0271f, -0.0963f), new(0.0259f, -0.7951f, 0.6059f), new(0.7253f, -0.4022f, -0.5588f), new(0.349f, -0.294f, 0.89f), 0f, 1.6f, 2.5f, 0.3f, -0.9f, 22.6f, 28.4f, 31.4f, 54.2f, 59.6f, 23.6f, 56.5f, 68.5f, 32.6f, 54f, 62.8f, 32.2f, 52.9f, 53.3f, 25.1f);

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

    /// The fist over the root of a tail, by half its height: +z towards the head, the fish's middle at the origin and its back 35 degrees round from +y, where the back of the hand looks.
    static readonly float[] heights = { 0.02f, 0.033f, 0.046f };
    static readonly HandPose[] tails =
    {
        Made(new(-0.0759f, 0.0434f, -0.0241f), new(0.9282f, -0.0722f, 0.3649f), new(0.0265f, 0.9913f, 0.1288f), new(0.462f, -0.471f, 0.752f), 49.4f, 16f, 3.2f, 2.5f, -1.2f, 3.3f, 8.6f, 30.9f, 57.8f, 83.5f, 64.3f, 70f, 84.8f, 41.6f, 63.4f, 73.1f, 38.2f, 47.1f, 74.8f, 45.5f),
        Made(new(-0.0334f, 0.069f, 0.0118f), new(0.7777f, -0.147f, 0.6112f), new(0.0476f, 0.9833f, 0.1759f), new(0.713f, -0.604f, 0.357f), 12.6f, -0.2f, -0.2f, 2.6f, -4.7f, 23.1f, 4.9f, 29.7f, 61.3f, 65.7f, 35.3f, 78.2f, 51.7f, 23.9f, 90.3f, 35f, 17.7f, 90.6f, 42f, 16.7f),
        Made(new(-0.0146f, 0.0836f, 0.0187f), new(0.7464f, -0.2176f, 0.6289f), new(0.2131f, 0.9734f, 0.0839f), new(0.866f, 0.03f, 0.499f), -6.2f, 4f, -1.4f, 4.2f, 6f, 41.9f, 21.8f, 26.3f, 64.9f, 42.3f, 19.3f, 82.3f, 30.6f, 13.7f, 90.7f, 22.1f, 6.5f, 90.9f, 29.8f, 9.1f)
    };

    public static void Fist(HandPose to, int side, float radius) => Between(to, side, radii, fists, radius, true);
    public static void Palm(HandPose to, int side, float wide) => Between(to, side, widths, palms, wide);
    public static void Tail(HandPose to, int side, float high) => Between(to, side, heights, tails, high, true);

    /// `grows`: beyond the largest the hand goes out with the thing.
    static void Between(HandPose to, int side, float[] sizes, HandPose[] made, float size, bool grows = false)
    {
        int k = 0;
        while (k < sizes.Length - 2 && size > sizes[k + 1]) k++;
        HandPose a = made[k], b = made[k + 1];
        float t = Mathf.InverseLerp(sizes[k], sizes[k + 1], size);
        to.Set(a, side);
        to.Fingers(a, b, t);
        var wrist = Vector3.Lerp(a.Wrist, b.Wrist, t) + Vector3.up * (grows ? Mathf.Max(0, size - sizes[^1]) : 0);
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
