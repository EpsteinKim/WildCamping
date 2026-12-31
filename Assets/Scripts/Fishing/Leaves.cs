using System;

/// Which spread of a book with tabs is turned to: a leaf on or back, or the beginning of the part below or above. Round at the ends.
public static class Leaves
{
    /// `from`: the spread each part begins at, in order.
    public static int Part(int at, int[] from) => Array.FindLastIndex(from, f => f <= at);

    /// From the one that lies open, or -1 when nothing is asked. The wheel goes down and up the tabs as it does the bench's list.
    public static int Asked(int at, int spreads, int[] from, bool on, bool back, bool part, int wheel)
    {
        if (on || back) return (at + (on ? 1 : spreads - 1)) % spreads;
        int way = part || wheel < 0 ? 1 : wheel > 0 ? -1 : 0;
        return way == 0 ? -1 : from[(Part(at, from) + way + from.Length) % from.Length];
    }
}
