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
        Made(new(-0.0656f, 0.0235f, -0.0158f), new(0.8685f, 0.1442f, 0.4742f), new(0f, 0.9567f, -0.291f), new(0.232f, -0.804f, 0.548f), 60.7f, 3.5f, 2.8f, 3.8f, 4.9f, -10.7f, 58.8f, 10.2f, 64.1f, 110f, 61.9f, 71.2f, 88.7f, 58.9f, 82.9f, 104.4f, 62.8f, 83.6f, 96.5f, 43.3f),
        Made(new(-0.0708f, 0.0214f, -0.0413f), new(0.914f, 0.0995f, 0.3932f), new(0f, 0.9695f, -0.2453f), new(0.265f, -0.918f, 0.294f), 70.1f, 4.9f, 2.5f, 3.4f, 0.9f, 6f, 55.3f, 8.6f, 57.3f, 106f, 51.6f, 71.5f, 98.5f, 65.4f, 84f, 100.8f, 37.1f, 83.2f, 92.2f, 40.4f),
        Made(new(-0.0683f, 0.0356f, -0.0279f), new(0.9538f, 0.0077f, 0.3004f), new(0f, 0.9997f, -0.0256f), new(0.513f, -0.588f, 0.626f), 41.8f, 4f, -2.2f, -0.4f, 1.4f, -16.1f, 26.8f, 40.1f, 52.1f, 86.9f, 45.3f, 70.2f, 83.1f, 43.8f, 81.1f, 63.7f, 37.4f, 83f, 49.4f, 23.9f),
        Made(new(-0.0624f, 0.0504f, -0.0338f), new(0.9183f, -0.002f, 0.3958f), new(0f, 1f, 0.0051f), new(-0.097f, -0.551f, 0.829f), 0f, 6.6f, 2.9f, 0.7f, 1.3f, -48.2f, 32.9f, 15.3f, 45.1f, 59.5f, 25.4f, 58.8f, 52.5f, 31.4f, 71.2f, 35.6f, 21.7f, 78.8f, 14.8f, 9.6f),
        Made(new(-0.0717f, 0.0644f, -0.0401f), new(0.939f, 0.0228f, 0.3433f), new(0f, 0.9978f, -0.0663f), new(0.896f, -0.333f, 0.293f), 0f, 6.6f, 5.5f, -0.2f, -3.6f, 4.3f, 41.9f, 27.5f, 32.3f, 32.8f, 19.6f, 42.8f, 31.9f, 19.3f, 51.5f, 22.1f, 15f, 50f, 14.7f, 8.8f),
        Made(new(-0.0873f, 0.0745f, -0.0639f), new(0.8774f, 0.0229f, 0.4792f), new(0f, 0.9989f, -0.0478f), new(0.719f, -0.563f, 0.407f), 0f, 4f, 1.7f, 0.9f, -6.5f, 12.6f, 28f, 6.4f, 4.9f, 23.3f, 12.6f, 15.8f, 23.3f, 16.5f, 23f, 21.9f, 13.7f, 18.8f, 18.8f, 7.6f)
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
