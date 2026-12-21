/// What tomorrow will be, as the game has already decided it: for the evening signs that tell it, and for anyone who wants to read it.
public static class Tomorrow
{
    static int Day(double clock) => (int)(clock / 24) + 1;

    /// Rain comes tomorrow.
    public static bool Rain(double clock) => Weather.Of(Day(clock)) is { Comes: true, Strength: > 0 };

    /// What hatches at tomorrow's dawn.
    public static Insect Hatch(double clock) { double dawn = Day(clock) * 24 + 6; return Hatches.Now(dawn, Weather.At(dawn).Rain); }

    /// Where the lake's fish will feed tomorrow morning.
    public static Feeding.Ground Ground(double clock) { double morning = Day(clock) * 24 + 9; var sky = Weather.At(morning); return Feeding.Today(Day(clock), sky.Wet, sky.Wind); }

    /// 0 to 1 in the evening: thin mist settling on still water before a midge morning.
    public static float Mist(double clock)
    {
        float hour = (float)(clock % 24);
        float Ease(float a, float b) => UnityEngine.Mathf.SmoothStep(0, 1, UnityEngine.Mathf.InverseLerp(a, b, hour));
        return Hatch(clock) == Insect.Midge ? 0.55f * Ease(19.8f, 21.5f) * (1 - Ease(22.5f, 23.8f)) : 0; // gone before midnight, where the day turns
    }
}
