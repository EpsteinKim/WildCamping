/// One old fish that keeps a lie of its own: it feeds there only at dawn and dusk, a clumsy cast puts it down for hours,
/// and once hooked it has learnt enough to stay away two days. The game's one fish worth going back for.
public static class Wise
{
    public const float Reach = 1.8f;  // metres from its lie that a fly or lure must come to be seen by it
    public const float Down = 2;      // hours it stays down after a fright
    public const float Learnt = 48;   // hours it stays away after it was hooked, caught or not
    public const float Spate = 0.35f; // a brook risen and coloured this much (Spate.At) feeds an old fish of running water at any hour
    public const float Back = 30;     // days a released old fish keeps away, then it is at its lie again
    public const float Grows = 1.12f; // times its weight each time it comes back

    /// Feeding at its lie: not frightened or taught off it, and the hour of the hatch; in running water also any hour of a spate (`spate`, Spate.At; 0 for still water).
    public static bool About(double clock, double away, float spate = 0) => clock >= away && (Rises.Hatch(clock) || spate >= Spate);

    /// Where it is when it was let go `released` hours since the first midnight (below 0: never): back after Back days, and how heavy, from its first weight.
    public static bool Home(double clock, double released) => released < 0 || clock >= released + Back * 24;

    /// The notebook's hints, as they are earned. Each tells a little of the rule above.
    public enum Clue { Spooked = 1, WrongHour = 2, Lost = 4, Returned = 8 }

    /// A fly or lure that lands right on it, or somebody wading close, puts it down.
    public static bool Frightened(float landed, float walker) => landed < 0.7f || walker < 6;
}
