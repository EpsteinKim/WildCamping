/// What hatches off the water at dawn and dusk: on some days dark midges, on others pale mayflies, never in rain. During a hatch
/// the fish rise to that and look hard at a fly: one like it they take gladly, another they come up to and refuse.
public enum Insect { None, Midge, Mayfly }

/// How a fly is dressed: its shade from black (0) to pale (1), and its size against the brown fly's (1). What a fish in a hatch looks at.
[System.Serializable]
public struct Dressing
{
    public float shade, size;
    public Dressing(float shade, float size) => (this.shade, this.size) = (shade, size);
}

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

    /// The three flies in the box, as dressed: the brown, the black midge, the pale mayfly.
    public static readonly Dressing[] Patterns = { new(0.35f, 1), new(0, 0.7f), new(1, 1.3f) };
    /// What was chosen from when tying one's own, before each fly had its insect (FlyBox): three shades and three sizes. Flies tied then are kept.
    public static readonly float[] Shades = { 0, 0.35f, 1 }, Sizes = { 0.7f, 1, 1.3f };
    /// Shades beyond pale: not a colour but another creature, tied once a catch has shown it (Openings): the hopper of the banks, the caddis larva, fished deep as a nymph, the moth and the grown caddis. On the water the last two count as the brown fly does, by their size.
    public const float Hopper = 2, Larva = 3, Moth = 4, Caddis = 5;
    public static readonly string[] ShadeWords = { "검은", "갈색", "흰" }, SizeWords = { "작은", "보통", "큰" };

    /// Whether a fly passes for what is on the water: dark and small in a midge hatch, pale and large in a mayfly hatch. Out of a hatch any will do.
    public static bool Matches(Dressing fly, Insect on) => on switch { Insect.Midge => fly.shade < 0.2f && fly.size < 0.85f, Insect.Mayfly => fly.shade is > 0.8f and < Hopper && fly.size > 1.15f, _ => true };
    public static bool Matches(int fly, Insect on) => fly >= 0 && fly < Patterns.Length ? Matches(Patterns[fly], on) : on == Insect.None;

    /// How much a tied fly is seen in water this muddy: by its size, a little by its shade. The moth and the caddis count as the brown fly of their size.
    public static float Seen(Dressing fly, float muddy) => 1 + (fly.size - 1) * 1.6f * muddy - (1 - System.Math.Min(fly.shade >= Moth ? Patterns[0].shade : fly.shade, 1)) * 0.1f * muddy;

    /// The name of a fly tied at camp, as the hint and the notebook say it.
    public static string Name(Dressing d) => $"손수 맨 " + Choice(d);
    static string Mixed(Dressing d) => $"{(d.shade >= Hopper ? "" : ShadeWords[Nearest(Shades, d.shade)] + " ")}{(Nearest(Sizes, d.size) == 1 ? "" : SizeWords[Nearest(Sizes, d.size)] + " ")}{Sort(d.shade)}";
    static string Sort(float shade) => shade == Larva ? "날도래 님프" : shade == Hopper ? "메뚜기 파리" : "파리";
    /// The same while it is tied.
    public static string Choice(Dressing d) => FlyBox.Name(d) ?? Mixed(d);
    static int Nearest(float[] of, float v) { int best = 0; for (int i = 1; i < of.Length; i++) if (System.Math.Abs(of[i] - v) < System.Math.Abs(of[best] - v)) best = i; return best; }
}
