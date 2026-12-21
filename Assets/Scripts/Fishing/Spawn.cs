/// The crucian spawn, read off the weather alone like everything in Weather: after the first warm rain, a steady rain by day,
/// the crucians crowd into the thick reeds at first light, splashing with their backs out, and take nothing until late morning.
/// Spent, they feed hard in the shallows for two days. It comes again after a later warm rain, but not within six days of the last.
public static class Spawn
{
    public enum Phase { None, Spawning, Hungry }

    public const string Kind = "붕어";
    public const float From = 4.5f, Until = 11; // hours of the spawning morning
    public const float HungryDays = 2;
    public const float Hunger = 1.8f;           // times the crucian's chance while it is hungry, never above Most
    public const float Most = 0.95f;
    const int Apart = 6, FirstDay = 2;          // the first day's rain is the camp's welcome, not yet the warm one

    /// A steady rain that ends by day: the warm one.
    public static bool WarmRain(int day) => Weather.Of(day) is { Comes: true, Strength: >= 0.7f } s && (s.Start + s.Long) % 24 is >= 10 and <= 19 && (int)((s.Start + s.Long) / 24) == day;

    /// The latest day, not after `day`, whose morning had a spawn; -1 if none yet.
    public static int Last(int day)
    {
        if (day == askedDay) return answer;
        int last = -1;
        for (int d = FirstDay; d < day; d++) // the rain of day d spawns on the morning of d + 1
            if (WarmRain(d) && (last < 0 || d + 1 - last >= Apart)) last = d + 1;
        (askedDay, answer) = (day, last);
        return last;
    }
    static int askedDay = -1, answer = -1; // asked every frame by Signs: the same day gives the same answer

    public static Phase Now(double clock)
    {
        if (clock <= 0) return Phase.None;
        int day = (int)(clock / 24), last = Last(day);
        if (last < 0) return Phase.None;
        double since = clock - last * 24.0;
        if (since >= From && since < Until) return Phase.Spawning;
        if (since >= Until && since < 24 * (1 + HungryDays)) return Phase.Hungry;
        return Phase.None;
    }

    /// The chance of a kind at a spot, as the spawn changes it: nothing from the crucian while it spawns, more while it is hungry; every other kind and every other time as it was.
    public static float Chance(string kind, double clock, float chance)
    {
        if (kind != Kind) return chance;
        return Now(clock) switch { Phase.Spawning => 0, Phase.Hungry => System.Math.Min(Most, System.Math.Max(chance, chance * Hunger)), _ => chance };
    }

    /// The evening of a warm rain, before the spawn: for the sign that tells it.
    public static bool Tomorrow(double clock) { int day = (int)(clock / 24); return Last(day + 1) == day + 1 && clock % 24 >= 17; }
}
