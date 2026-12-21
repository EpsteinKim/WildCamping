/// What hatches off the water at dawn and dusk: on some days dark midges, on others pale mayflies, never in rain. During a hatch
/// the fish rise to that and look hard at a fly: one like it they take gladly, another they come up to and refuse.
public enum Insect { None, Midge, Mayfly }

public static class Hatches
{
    /// The angler's flies, in the order the wheel goes through them.
    public static readonly string[] Flies = { "갈색 파리", "검은 깔따구 파리", "흰 하루살이 파리" };

    public static Insect Now(double clock, float rain)
    {
        if (rain > 0.12f || !Rises.Hatch(clock)) return Insect.None;
        unchecked
        {
            uint x = (uint)(int)(clock / 24) * 0x9E3779B1u;
            x ^= x >> 15; x *= 0x85EBCA77u; x ^= x >> 13;
            return x % 2 == 0 ? Insect.Midge : Insect.Mayfly;
        }
    }

    /// Whether a fly passes for what is on the water. Out of a hatch any of them will do.
    public static bool Matches(int fly, Insect on) => on switch { Insect.Midge => fly == 1, Insect.Mayfly => fly == 2, _ => true };
}
