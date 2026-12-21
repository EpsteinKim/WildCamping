/// What the moon's phase does to fish at night: a nocturnal kind feeds the more readily the darker it is, and fish in the shallows see a walker the sooner the brighter.
/// Both are exactly 1 at the half moon (Moon.Calm either side), and by day nothing.
public static class Moonlit
{
    public const float Dark = 0.9f;    // a nocturnal kind's chance: 1.45 times at the new moon, 0.55 at the full
    public const float Seen = 0.6f;    // fish in the shallows: 0.7 times as wary at the new moon, 1.3 at the full

    public static bool Night(float hour) => hour >= 20.5f || hour < 4.5f;

    /// Times the chance of `who` at `spot` (Spot.clock 0: no moon to read, nothing changes).
    public static float Bites(Species who, in Spot spot) => who.nocturnal && spot.clock > 0 && Night(spot.hour) ? Bite(Moon.Lit(spot.clock)) : 1;
    public static float Bite(float lit) => 1 - Dark * Moon.Off(lit);

    /// Times how quickly fish in the shallows take fright at a walker, by night.
    public static float Wary(float lit, bool night) => night ? 1 + Seen * Moon.Off(lit) : 1;
}
