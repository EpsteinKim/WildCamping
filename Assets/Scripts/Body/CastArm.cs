using UnityEngine;

/// Where the hand goes in a cast, from where it holds the rod at rest: out to the side, up and back beside the ear, over the top, and slowly down again.
/// Taken from the motion capture of a person who casts and reels (CMU 79_35, the cast at 5.4 to 7.4 s; Tools/hands/mocap.py), for an arm of our length. The way back is cut short:
/// a real hand goes behind the ear, out of the player's sight, who then could not see how far the rod is drawn.
public class CastArm
{
    // Right, up, ahead. Back: by how far the rod is drawn, in quarters. Over: the same on the way forward, in which the hand stays high.
    static readonly Vector3[] back = { default, new(0.08f, 0.04f, 0.02f), new(0.17f, 0.1f, 0), new(0.23f, 0.22f, -0.04f), new(0.25f, 0.31f, -0.1f) }; // well out to the right, as filmed (xbeaWxipvXg 23.9 to 24.4 s): over the middle the rod stood before the eyes like a mast
    // Through to the end of the throw the hand comes forward and down to the shoulder's height, reaching after the lure, the elbow under it in
    // front of the ribs: kept up at 0.33 (the capture's head height) the elbow stood over the hand and the sleeve lay across the corner of the
    // view for half a second (Logs/tackle-edit/04-rods-throw).
    static readonly Vector3[] over = { new(0.03f, 0.12f, 0.07f), new(0.06f, 0.17f, 0.04f), new(0.07f, 0.24f, 0.06f), new(0.07f, 0.28f, 0.07f), new(0.07f, 0.3f, 0.07f) }; // high and well ahead, then down with the lure: TSUUmWgg2oA, 42.7 to 43.1 s
    /// Seconds from the throw until the hand is down again.
    const float Settles = 1.1f, Blend = 0.16f;
    float since = 9, waits;
    Vector3 shown, speed;

    public void Throw() => since = 0;

    public void Step(float dt) { since += dt; waits += dt; }

    /// The hand has weight and hangs on a chest that turns first (Trunk): in a throw it comes some 0.06 s after what is asked of it, else at once.
    public Vector3 Heavy(Vector3 to)
    {
        if ((to - shown).sqrMagnitude > 0.16f) (shown, speed) = (to, default);
        if (waits > 0) Trunk.Spring(ref shown, ref speed, to, Mathf.Lerp(20, 90, Mathf.InverseLerp(0.3f, 0.7f, since)), waits);
        waits = 0;
        return shown;
    }

    /// `drawn`: 0 at rest, 1 with the rod all the way back.
    public Vector3 At(float drawn)
    {
        float high = Mathf.SmoothStep(0, 1, since / Blend) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.25f, Settles, since)));
        return Vector3.Lerp(On(back, drawn), On(over, drawn), high);
    }

    static Vector3 On(Vector3[] way, float t)
    {
        t = Mathf.Clamp01(t) * (way.Length - 1);
        int k = Mathf.Min((int)t, way.Length - 2);
        Vector3 a = way[Mathf.Max(0, k - 1)], b = way[k], c = way[k + 1], d = way[Mathf.Min(way.Length - 1, k + 2)];
        t -= k;
        return 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t); // through the keys, without corners
    }
}
