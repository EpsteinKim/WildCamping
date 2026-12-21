/// One old fish that keeps a lie of its own: it feeds there only at dawn and dusk, a clumsy cast puts it down for hours,
/// and once hooked it has learnt enough to stay away two days. The game's one fish worth going back for.
public static class Wise
{
    public const float Reach = 1.8f;  // metres from its lie that a fly or lure must come to be seen by it
    public const float Down = 2;      // hours it stays down after a fright
    public const float Learnt = 48;   // hours it stays away after it was hooked, caught or not

    /// Feeding at its lie: not frightened or taught off it, and the hour of the hatch.
    public static bool About(double clock, double away) => clock >= away && Rises.Hatch(clock);

    /// A fly or lure that lands right on it, or somebody wading close, puts it down.
    public static bool Frightened(float landed, float walker) => landed < 0.7f || walker < 6;
}
