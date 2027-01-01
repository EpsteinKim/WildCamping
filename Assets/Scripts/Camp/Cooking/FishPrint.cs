using System;
using System.Collections.Generic;
using System.Linq;

/// Which fish of the journal are printed on cotton with charcoal ink and hang on the line by the tent (PrintLine). At the bench the next one is made: of each kind the largest, let go or kept, for a fish is printed before it swims off.
public static class FishPrint
{
    public const int Most = 5;
    /// Metres: what is smaller fills no sheet.
    public const float Least = 0.25f;
    public static readonly List<Catch> Hung = new();

    public static float Long(Catch c) => Species.Of(c.kind) is { } s ? s.lengthAtKg * MathF.Pow(c.kg, 1 / 3f) : 0;

    /// The longest fish that has a place: of a kind that hangs already only a larger one, and on a full line only one longer than the shortest there. Null when there is nothing to print.
    public static Catch? Next(IEnumerable<Catch> all, int most = Most)
    {
        Catch? best = null;
        // The one the trader asked to see comes before longer ones.
        if (Favours.Printed is { } asked && !Hung.Exists(h => h.kind == asked))
        {
            foreach (var c in all ?? Array.Empty<Catch>()) if (c.kind == asked && Long(c) >= Least && !(best?.kg >= c.kg)) best = c;
            if (best != null) return best;
        }
        foreach (var c in all ?? Array.Empty<Catch>())
        {
            float size = Long(c);
            if (size < Least || best is { } b && size <= Long(b)) continue;
            int same = Hung.FindIndex(h => h.kind == c.kind);
            if (same >= 0 ? c.kg > Hung[same].kg : Hung.Count < most || size > Hung.Min(Long)) best = c;
        }
        return best;
    }

    /// Hangs it: in the place of the smaller one of its kind, else on a free one, else instead of the shortest.
    public static void Hang(Catch c, int most = Most)
    {
        int at = Hung.FindIndex(h => h.kind == c.kind);
        if (at < 0 && Hung.Count >= most) at = Hung.FindIndex(h => Long(h) == Hung.Min(Long));
        if (at < 0) Hung.Add(c); else Hung[at] = c;
    }

    /// From a save, a file anyone can edit.
    public static void Read(List<Catch> saved)
    {
        Hung.Clear();
        foreach (var c in saved ?? new()) if (c.kg is > 0 and < 1000 && c.hours is >= 0 and < 1e9 && Long(c) >= Least && Hung.Count < Most && !Hung.Exists(h => h.kind == c.kind)) Hung.Add(c);
    }
}
