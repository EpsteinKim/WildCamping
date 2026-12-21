using UnityEngine;

/// Not every take is a splash or a jolt. A wary fish, cold water at dawn or night, and a fly or lure that comes slowly bring soft takes:
/// the fly stops and goes under without a ring, the line tip twitches, a slow lure just goes heavy. Struck in time they hook as any other.
public static class SoftTakes
{
    /// The share of takes that are soft. `shy` 0 to 1 as Species.shy; `hugs` a fish of the ground; `speed` how fast the fly or lure is moving, m/s.
    public static float Chance(float shy, bool hugs, double clock, Waters waters, float speed)
    {
        float hour = (float)(clock % 24);
        bool cold = hour is < 8.5f or > 21 || (waters & (Waters.Tarn | Waters.Fall)) != 0; // the water has not warmed yet, or never does
        float slow = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(0.15f, 0.6f, speed));
        return Mathf.Clamp(0.1f + (cold ? 0.3f : 0) + 0.25f * shy + (hugs ? 0.2f : 0) + 0.2f * slow, 0, 0.8f);
    }
}
