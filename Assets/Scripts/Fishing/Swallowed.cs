using System;

/// A fish that took a bait now and then has it deep, where fingertips hardly reach: read off the catch itself, so nothing more is saved. It changes nothing about the bite or the fight, only how long the hook takes to come out.
public static class Swallowed
{
    /// Seconds more in the fingers without a disgorger (Gear.Thing.Disgorger).
    public const float Fumbles = 2.6f;

    /// One in four on a bait under a float or on the bottom, from the second day on, of those small enough to be freed in one hand. Flies and lures catch in the lip.
    public static bool Deep(Catch c)
    {
        if (c.hours < 24 || c.kg >= 0.5f || c.kind == Species.Eel || c.by == null || !(c.by.StartsWith("bait:") || c.by.StartsWith("ledger:"))) return false;
        double roll = Math.Sin(Math.Floor(c.hours * 60) * 12.9898) * 43758.5453;
        return roll - Math.Floor(roll) < 0.25;
    }
}
