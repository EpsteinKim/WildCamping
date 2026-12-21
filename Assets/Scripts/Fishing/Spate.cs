using UnityEngine;

/// The brook after rain: it rises and colours while it rains and for some hours after, then clears over a day and a half.
/// 0 is a dry day's brook, 1 the brown water after a long, heavy rain.
public static class Spate
{
    public const float Clears = 36; // hours from the end of the rain until it runs clear again

    /// From one spell of rain: how much it brings, `t` hours after it began.
    public static float Of(double t, float hours, float strength)
    {
        if (strength <= 0 || t < 0) return 0;
        float most = strength * Mathf.Clamp01(hours / 4); // a shower hardly stirs it; four hours of rain fill it
        float rising = Mathf.SmoothStep(0, 1, (float)(t / Mathf.Max(1.5f, hours * 0.8f))); // the side streams take their time
        float since = (float)(t - hours);
        float falling = since <= 0 ? 1 : Mathf.Exp(-3 * since / Clears) * Mathf.SmoothStep(1, 0, since / Clears);
        return most * rising * falling;
    }

    /// Now, from the spells of the last three days.
    public static float At(double clock)
    {
        float most = 0;
        for (int d = (int)(clock / 24) - 2; d <= (int)(clock / 24); d++)
        {
            var s = Weather.Of(d);
            if (s.Comes) most = Mathf.Max(most, Of(clock - s.Start, (float)s.Long, s.Strength));
        }
        return most;
    }
}
