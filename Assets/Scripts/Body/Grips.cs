using UnityEngine;

/// How the right hand lies on each thing, in that thing's own space, +z along it on the index finger's side. The numbers are solved against the skin of the
/// hand by Tools/make_hands.sh grips and written here by its stage code. HandPose.Set mirrors them for the left hand.
public static class Grips
{
    /// In the space of a rod: the reel's stem between middle and ring finger, or the cork of a fly rod, the thumb on top. Butt: the other hand, about z = 0.
    public static readonly HandPose
        Spin = Made(new(0.0339f, 0.0542f, 0.0924f), new(0.0408f, -0.7544f, 0.6552f), new(0.9955f, -0.0257f, -0.0915f), new(0.222f, -0.661f, 0.716f), 0f, -0.1f, -7.6f, 9.7f, 10.3f, -23.4f, -4f, 3.1f, 36f, 82.4f, 60.1f, 52.1f, 88.7f, 62.2f, 78.2f, 72.8f, 36.2f, 92.9f, 53.3f, 33.3f),
        Fly = Made(new(0.0322f, 0.0563f, 0.0965f), new(0.0537f, -0.7754f, 0.6292f), new(0.9985f, 0.0358f, -0.0411f), new(0.377f, -0.386f, 0.842f), 0f, 15.6f, 8.5f, 9.9f, 9.1f, -18.5f, 12.4f, 23.5f, 51.4f, 94.9f, 51.2f, 71.5f, 93.4f, 42.3f, 88.8f, 65.9f, 40.1f, 95.5f, 50.4f, 31.3f),
        Butt = Made(new(0.0574f, 0.03f, -0.0356f), new(-0.3777f, -0.6085f, 0.6979f), new(0.861f, -0.5081f, 0.0231f), new(0.29f, -0.437f, 0.851f), 0f, -4.8f, -3.4f, 3.2f, -1.9f, -9.9f, -3.4f, -5.8f, 16.6f, 98.5f, 50.1f, 61.8f, 93.4f, 51.1f, 82.3f, 71.7f, 42f, 83.3f, 70f, 32.8f);

    /// Between the pads: +z sticks out, the thumb lies on the +y side. A hook or line; the knob of a spinning reel; that of a fly reel.
    public static readonly HandPose
        Pinch = Made(new(-0.0583f, 0.1079f, -0.0365f), new(0.1184f, -0.9491f, -0.2919f), new(-0.3329f, 0.239f, -0.9122f), new(0.099f, -0.599f, 0.795f), 0f, -0.1f, 1.7f, 0f, -0.5f, -7.8f, 18.1f, 5.8f, 52.7f, 41.1f, 22.6f, 43.1f, 62f, 31.7f, 50.5f, 58.9f, 29.5f, 53f, 54.9f, 26.5f),
        Knob = Made(new(-0.0557f, 0.0495f, -0.0782f), new(0.6072f, -0.7876f, 0.1051f), new(0.09f, -0.0632f, -0.9939f), new(0.472f, -0.289f, 0.833f), 0f, 0.7f, 2.6f, 0.4f, -0.4f, 9.4f, 49.6f, 20.5f, 40.1f, 74.7f, 31.2f, 48.4f, 71.8f, 34.3f, 52.3f, 61.4f, 31.4f, 53.7f, 55.5f, 27f),
        FlyKnob = Made(new(0.009f, 0.0731f, -0.0982f), new(0.2497f, -0.9444f, 0.214f), new(0.4701f, -0.075f, -0.8794f), new(0.339f, -0.154f, 0.928f), 0f, 3.7f, 1.4f, 0.3f, -0.5f, 30.9f, 25.9f, 8.1f, 63.8f, 28.7f, 11.2f, 50.1f, 58.5f, 28.3f, 51.1f, 59f, 29.3f, 53.1f, 54.9f, 26.5f);

    /// Round a bar along z, the back of the hand at +y. The pole of the net with the thumb along it; whole fists for bars of the radii below.
    public static readonly HandPose Net = Made(new(-0.0529f, 0.0378f, -0.0438f), new(0.6959f, -0.0046f, 0.7181f), new(0f, 1f, 0.0064f), new(0.338f, -0.414f, 0.845f), 0f, 3.7f, 2.2f, 5.3f, -1.5f, -5.1f, -6.4f, -10.4f, 21f, 84.8f, 48.8f, 57.6f, 85.9f, 44.4f, 83f, 60.9f, 34f, 83f, 59.7f, 30.4f);
    static readonly float[] radii = { 0.004f, 0.01f, 0.018f, 0.03f, 0.045f, 0.06f };
    static readonly HandPose[] fists =
    {
        Made(new(-0.0627f, 0.0216f, -0.0393f), new(0.8803f, 0.1062f, 0.4623f), new(0f, 0.9746f, -0.2238f), new(0.644f, -0.74f, 0.195f), 44.7f, 2.1f, -3f, 0.2f, 0.6f, 22.8f, 64.1f, 32f, 88.9f, 112.5f, 66f, 86f, 114.3f, 66.4f, 89.5f, 111.1f, 65.9f, 88.2f, 108.2f, 61.4f),
        Made(new(-0.0519f, 0.0081f, -0.0554f), new(0.8682f, 0.076f, 0.4903f), new(0f, 0.9882f, -0.1532f), new(0.388f, -0.854f, 0.347f), 54.2f, 3.4f, -2.5f, 0.2f, 3.2f, 2.8f, 63.9f, 33.9f, 92f, 106.1f, 53.8f, 87.3f, 105.8f, 57.3f, 88.4f, 101.8f, 52.7f, 90f, 98.5f, 42.5f),
        Made(new(-0.0727f, 0.0352f, -0.0353f), new(0.964f, 0.0291f, 0.2644f), new(0f, 0.994f, -0.1092f), new(0.599f, -0.596f, 0.536f), 44f, 1.4f, -1.4f, -0.2f, 0.2f, 0f, 29.4f, 37.6f, 53f, 83.3f, 38f, 60.5f, 86.5f, 32.8f, 67.9f, 73.4f, 33.2f, 75.1f, 58.2f, 29.8f),
        Made(new(-0.0624f, 0.0504f, -0.0338f), new(0.9183f, -0.002f, 0.3958f), new(0f, 1f, 0.0051f), new(-0.097f, -0.551f, 0.829f), 0f, 6.6f, 2.9f, 0.7f, 1.3f, -48.2f, 32.9f, 15.3f, 45.1f, 59.5f, 25.4f, 58.8f, 52.5f, 31.4f, 71.2f, 35.6f, 21.7f, 78.8f, 14.8f, 9.6f),
        Made(new(-0.0717f, 0.0644f, -0.0401f), new(0.939f, 0.0228f, 0.3433f), new(0f, 0.9978f, -0.0663f), new(0.896f, -0.333f, 0.293f), 0f, 6.6f, 5.5f, -0.2f, -3.6f, 4.3f, 41.9f, 27.5f, 32.3f, 32.8f, 19.6f, 42.8f, 31.9f, 19.3f, 51.5f, 22.1f, 15f, 50f, 14.7f, 8.8f),
        Made(new(-0.0873f, 0.0745f, -0.0639f), new(0.8774f, 0.0229f, 0.4792f), new(0f, 0.9989f, -0.0478f), new(0.719f, -0.563f, 0.407f), 0f, 4f, 1.7f, 0.9f, -6.5f, 12.6f, 28f, 6.4f, 4.9f, 23.3f, 12.6f, 15.8f, 23.3f, 16.5f, 23f, 21.9f, 13.7f, 18.8f, 18.8f, 7.6f)
    };

    /// The open hand under a fish, by half its width at the belly: +z along it on the index finger's side, its lowest point at the origin, the back of the hand at +y.
    static readonly float[] widths = { 0.0075f, 0.013f, 0.017f, 0.022f, 0.042f, 0.062f };
    static readonly HandPose[] palms =
    {
        Made(new(-0.0445f, 0.0493f, -0.047f), new(0.8913f, -0.4509f, 0.0477f), new(0.451f, 0.871f, -0.1946f), new(0.671f, -0.623f, 0.403f), 0f, 2.9f, -1.8f, 1.1f, 2.4f, -9.6f, 19.1f, 31.6f, 66.2f, 84f, 44.8f, 72.9f, 93.5f, 51f, 77.9f, 83.4f, 44.9f, 81.2f, 76.2f, 40.3f),
        Made(new(-0.0723f, 0.0307f, -0.0256f), new(0.9906f, -0.1297f, 0.0431f), new(0.1351f, 0.977f, -0.1649f), new(0.739f, -0.477f, 0.477f), 0f, 0.1f, 0.7f, 0.5f, -1.5f, 7.4f, 21.9f, -16.5f, 68.3f, 30.3f, 20.7f, 64.6f, 44.6f, 28.2f, 70.3f, 31.1f, 18.7f, 63.1f, 25.1f, 13.7f),
        Made(new(-0.0719f, 0.025f, -0.0249f), new(0.9841f, -0.0787f, 0.1592f), new(0.1176f, 0.9604f, -0.2525f), new(0.639f, -0.553f, 0.535f), 0f, 0.4f, 4.3f, 0f, -2.7f, 8.9f, 24.3f, -17.9f, 61.6f, 23.7f, 10.8f, 67.5f, 20.1f, 16.6f, 72.8f, 13.2f, 10.7f, 67.3f, 14.6f, 7.3f),
        Made(new(-0.076f, 0.0239f, -0.0386f), new(0.9938f, -0.0181f, 0.1101f), new(0.0353f, 0.9871f, -0.1563f), new(0.42f, -0.853f, 0.311f), 0f, 3.9f, 5.6f, -0.3f, -3.9f, -15.6f, 13.3f, -13.9f, 58.9f, 24.2f, 14.6f, 64.4f, 19.2f, 11.9f, 68.5f, 13.2f, 8.1f, 60.2f, 17.6f, 8.3f),
        Made(new(-0.065f, 0.0337f, -0.021f), new(0.9901f, -0.0923f, 0.1061f), new(0.1251f, 0.9226f, -0.3649f), new(0.185f, -0.98f, 0.069f), 0f, 4.9f, 5.7f, -1.3f, -7.2f, -3.4f, 0.6f, -6.2f, 56.6f, 7.8f, 4.3f, 58.7f, 8.5f, 6.8f, 58f, 9.9f, 6.3f, 43f, 21.3f, 9.9f),
        Made(new(-0.0774f, 0.0044f, 0.018f), new(0.9055f, 0.3936f, 0.1588f), new(-0.3477f, 0.9025f, -0.254f), new(0.52f, -0.853f, 0.052f), 0f, 2.4f, 4.6f, -0.7f, -4.4f, -44.5f, 33.5f, 15.7f, 66.5f, 1.4f, 3.4f, 70.2f, 0.9f, 4.8f, 72.9f, 0f, -1.1f, 67.2f, 0.3f, 0.8f)
    };

    /// The fist over the root of a tail, by half its height: +z towards the head, the fish's middle at the origin and its back 35 degrees round from +y, where the back of the hand looks.
    static readonly float[] heights = { 0.02f, 0.033f, 0.046f };
    static readonly HandPose[] tails =
    {
        Made(new(-0.0678f, 0.0226f, -0.0303f), new(0.9533f, 0.1121f, 0.2806f), new(-0.0071f, 0.9367f, -0.3501f), new(0.501f, -0.705f, 0.501f), 31.4f, 2.8f, -2.7f, 0.5f, 1.9f, -2.7f, 27.8f, 35.5f, 57.5f, 86.6f, 44.7f, 75.1f, 87.3f, 43.3f, 90.6f, 75.5f, 39.2f, 90.3f, 73.3f, 37.3f),
        Made(new(-0.0698f, 0.0299f, -0.0772f), new(0.8897f, 0.1819f, 0.4188f), new(-0.0946f, 0.9708f, -0.2207f), new(0.605f, -0.713f, 0.356f), 29.8f, -4.7f, -5.4f, -5.6f, 0.1f, 12.9f, 21.6f, 34.4f, 28.3f, 84.6f, 43.8f, 46.2f, 81f, 42.1f, 63.4f, 72.1f, 34.8f, 79.9f, 54.1f, 27.9f),
        Made(new(-0.0592f, 0.0526f, 0.0039f), new(0.9302f, 0.093f, 0.355f), new(-0.0492f, 0.9902f, -0.1307f), new(0.056f, -0.912f, 0.406f), -14.4f, -2.1f, -2.1f, -1f, 2.7f, 39f, -0.8f, -18.7f, 41.4f, 71.7f, 37.2f, 59.4f, 60.9f, 25.3f, 75.3f, 43.1f, 19.8f, 83.2f, 29f, 14f)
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
