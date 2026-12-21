/// The moon's phase, read off the clock alone as the weather is: it waxes and wanes every 29.5 days, and the first night is a half moon (as the game always had it).
/// Its effects count from its distance to the half (Off): a night or so either side of a half moon is exactly as the game was.
/// 0 a new moon, dark; 1 full. Where the moon stands in the sky is Day's: it keeps its hour so that its path lies on the lake around midnight.
public static class Moon
{
    public const double Month = 29.53; // days
    const double FirstAge = Month / 4 - 20.0 / 24;  // half lit, waxing, at eight on the first evening

    /// Days since the last new moon.
    public static double Age(double clock) { double a = (clock / 24 + FirstAge) % Month; return a < 0 ? a + Month : a; }

    /// The share of its face that is lit.
    public static float Lit(double clock) => (float)((1 - System.Math.Cos(2 * System.Math.PI * Age(clock) / Month)) / 2);

    /// Light on the ground against a half moon: 1 at the half, near nothing at the new, about twice at the full.
    public static float Light(float lit) => 0.15f + 1.7f * lit;

    public const float Calm = 0.05f; // either side of the half, in lit share: no effect
    /// From -0.5 (new) through 0 (around the half) to 0.5 (full), for what the moon does.
    public static float Off(float lit) { float d = lit - 0.5f, a = System.Math.Max(0, System.Math.Abs(d) - Calm) / (0.5f - Calm) * 0.5f; return d < 0 ? -a : a; }

    /// Of the night's moon, in words for signs: "그믐" in the darkest nights, "보름" in the brightest, else null.
    public static string Named(double clock) { float lit = Lit(clock); return lit < 0.06f ? "그믐" : lit > 0.94f ? "보름" : null; }
}
