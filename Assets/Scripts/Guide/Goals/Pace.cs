using System;

/// One new thing at a time: what can as well be learned later waits until the last explanation is a while past. What the moment itself asks for never waits.
public static class Pace
{
    public const float Pause = 120; // s of play after any explanation

    static readonly string[] later =
    {
        "look round", "run", "map", "hatch", "notebook", "catch photo", "tying stuff", "ledger rig", "silver lure", "dark lure", "retrieve", "got away", "saw ", "lie-", "ground ",
        "bell", "vigil", "stool", "drying", "whittle", "soup", "chum how", "nap", "gear", "cord", "worms out", "rain water", "craft ", "ready ", "day cloth",
    };

    /// Its moment comes again: not told now, it is told another time.
    public static bool Later(string key) => Array.Exists(later, k => k[^1] is ' ' or '-' || k == "retrieve" ? key.StartsWith(k, StringComparison.Ordinal) : key == k);

    /// `quiet`: seconds since something was explained last; `waiting`: something else is about to be.
    public static bool May(string key, float quiet, bool waiting) => !Later(key) || quiet >= Pause && !waiting;
}
