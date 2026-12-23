using UnityEngine;

/// How the right hand lies on each thing, in that thing's own space, +z along it on the index finger's side. The numbers are solved against the skin of the
/// hand by Tools/make_hands.sh grips and written here by its stage code. HandPose.Set mirrors them for the left hand.
public static class Grips
{
    /// In the space of a rod: the reel's stem between middle and ring finger, or the cork of a fly rod, the thumb on top. Butt: the other hand, about z = 0.
    public static readonly HandPose
        Spin = Made(new(0.0191f, 0.0628f, 0.0837f), new(0.1544f, -0.6536f, 0.7409f), new(0.9734f, 0.229f, -0.0009f), new(0.26f, -0.235f, 0.937f), 0f, -2.9f, -6.1f, 7.4f, -0.6f, 0.1f, -3.9f, -19.2f, 3.9f, 81.9f, 52.3f, 5.8f, 90.6f, 45.2f, 83.1f, 77.5f, 39.3f, 82.9f, 69.7f, 34.2f),
        Fly = Made(new(0.0322f, 0.0483f, 0.0495f), new(0.0133f, -0.5127f, 0.8585f), new(0.9952f, 0.0896f, 0.0381f), new(0.118f, -0.267f, 0.956f), 0f, 13.2f, 5.8f, 7f, 1f, 0.4f, -7.4f, -19.2f, 3.7f, 75f, 50.5f, 38.3f, 96.9f, 52.9f, 75f, 74.5f, 41.1f, 83.7f, 75.2f, 34.1f),
        Butt = Made(new(0.0574f, 0.03f, -0.0356f), new(-0.3777f, -0.6085f, 0.6979f), new(0.861f, -0.5081f, 0.0231f), new(0.29f, -0.437f, 0.851f), 0f, -4.8f, -3.4f, 3.2f, -1.9f, -9.9f, -3.4f, -5.8f, 16.6f, 98.5f, 50.1f, 61.8f, 93.4f, 51.1f, 82.3f, 71.7f, 42f, 83.3f, 70f, 32.8f);

    /// Between the pads: +z sticks out, the thumb lies on the +y side. A hook or line; the knob of a spinning reel; that of a fly reel.
    public static readonly HandPose
        Pinch = Made(new(-0.0583f, 0.1079f, -0.0365f), new(0.1184f, -0.9491f, -0.2919f), new(-0.3329f, 0.239f, -0.9122f), new(0.099f, -0.599f, 0.795f), 0f, -0.1f, 1.7f, 0f, -0.5f, -7.8f, 18.1f, 5.8f, 52.7f, 41.1f, 22.6f, 43.1f, 62f, 31.7f, 50.5f, 58.9f, 29.5f, 53f, 54.9f, 26.5f),
        Knob = Made(new(0.0303f, 0.041f, -0.1134f), new(0.3048f, -0.7777f, 0.5497f), new(0.7451f, -0.1647f, -0.6462f), new(0.062f, -0.858f, 0.511f), 0f, -0.7f, 1.2f, 0.6f, -0.5f, -7.7f, 10.6f, -12.1f, 55.1f, 39.5f, 20.7f, 58.7f, 46.3f, 23f, 51.4f, 58.1f, 28.3f, 53f, 54.8f, 26.4f),
        FlyKnob = Made(new(0.0225f, 0.0652f, -0.1078f), new(0.1582f, -0.9026f, 0.4004f), new(0.5628f, -0.2508f, -0.7876f), new(-0.029f, -0.675f, 0.738f), 0f, 5.7f, 2.5f, -0.1f, -0.6f, -1.3f, 7.7f, -1.8f, 52.5f, 31.6f, 19.2f, 42f, 57.6f, 32.9f, 50.2f, 58.6f, 29.5f, 52.7f, 54.7f, 26.4f);

    /// Round a bar along z, the back of the hand at +y. The pole of the net with the thumb along it; whole fists for bars of the radii below.
    public static readonly HandPose Net = Made(new(-0.0529f, 0.0378f, -0.0438f), new(0.6959f, -0.0046f, 0.7181f), new(0f, 1f, 0.0064f), new(0.338f, -0.414f, 0.845f), 0f, 3.7f, 2.2f, 5.3f, -1.5f, -5.1f, -6.4f, -10.4f, 21f, 84.8f, 48.8f, 57.6f, 85.9f, 44.4f, 83f, 60.9f, 34f, 83f, 59.7f, 30.4f);
    static readonly float[] radii = { 0.004f, 0.01f, 0.018f, 0.03f, 0.045f, 0.06f };
    static readonly HandPose[] fists =
    {
        Made(new(-0.0685f, 0.0257f, -0.0255f), new(0.9384f, -0.0008f, 0.3455f), new(0f, 1f, 0.0023f), new(0.515f, -0.313f, 0.798f), 0f, 0.8f, -4.9f, -1.1f, 0.5f, -13.3f, -0.6f, 41.1f, 76.4f, 109.2f, 72.2f, 73.1f, 109.7f, 71.1f, 83.1f, 108.2f, 56.1f, 82.8f, 90.2f, 46.6f),
        Made(new(-0.0655f, 0.0279f, -0.0461f), new(0.9345f, -0.0044f, 0.356f), new(0f, 0.9999f, 0.0124f), new(0.765f, 0.011f, 0.644f), 0f, 3.7f, -2.3f, 0.3f, 0f, 4f, 17.2f, -15f, 62.3f, 107.5f, 55.7f, 83.4f, 108.6f, 47.6f, 83.1f, 85.6f, 45.6f, 82.9f, 76.3f, 39.7f),
        Made(new(-0.0689f, 0.0363f, -0.0412f), new(0.9224f, 0.0143f, 0.3859f), new(0f, 0.9993f, -0.0371f), new(0.681f, -0.35f, 0.643f), 0f, -2f, -2.3f, -0.1f, 1.9f, 0.6f, -4.7f, -9.1f, 41.3f, 87.7f, 43.5f, 66f, 81.5f, 48.1f, 78.6f, 63.3f, 38.4f, 83.1f, 48.1f, 23.3f),
        Made(new(-0.063f, 0.0506f, -0.003f), new(0.938f, 0.0081f, 0.3467f), new(0f, 0.9997f, -0.0233f), new(0.466f, -0.793f, 0.394f), 0f, 1.5f, 0.7f, 0.5f, 0.1f, -54.3f, 35.3f, -15f, 49.9f, 53f, 29.6f, 60.5f, 50.1f, 31.8f, 71.4f, 34.4f, 23f, 78f, 14.5f, 9.4f),
        Made(new(-0.0661f, 0.0655f, -0.031f), new(0.8876f, 0.0093f, 0.4605f), new(0f, 0.9998f, -0.0202f), new(0.888f, -0.083f, 0.452f), 0f, 5.4f, 2.7f, -0.7f, -2.8f, 5.1f, 34f, -14.4f, 27.5f, 34.2f, 21.2f, 40.3f, 33.6f, 21.3f, 53.6f, 21.4f, 15.1f, 59.3f, 7.8f, 3.2f),
        Made(new(-0.0746f, 0.0789f, -0.0007f), new(0.9029f, 0.0168f, 0.4294f), new(0f, 0.9992f, -0.0392f), new(0.742f, -0.541f, 0.397f), 0f, 6.8f, 4.5f, 1f, -6.3f, -17.3f, 23.5f, -17.2f, 18.4f, 24.9f, 15.1f, 31.1f, 20.8f, 14.9f, 39.8f, 14.6f, 10f, 38.3f, 8f, 5.3f)
    };

    public static void Fist(HandPose to, int side, float radius)
    {
        int k = 0;
        while (k < radii.Length - 2 && radius > radii[k + 1]) k++;
        HandPose a = fists[k], b = fists[k + 1];
        float t = Mathf.InverseLerp(radii[k], radii[k + 1], radius);
        to.Set(a, side);
        to.Fingers(a, b, t);
        var wrist = Vector3.Lerp(a.Wrist, b.Wrist, t) + Vector3.up * Mathf.Max(0, radius - radii[^1]);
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
