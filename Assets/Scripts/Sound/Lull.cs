using UnityEngine;

/// One rule for the rare small sounds of a place (a bout of birdsong, a bee, a raven, the rod creaking, an owl): never two within
/// 15 s of each other (counted from the last call of a bout), after three in a minute a rest of 30 s, and none while a fish is at the bait or for a while after, so that
/// plucks, bell and take always stand alone. By loud water (Spacing over 1) the rests are longer still: there the water is the place.
public static class Lull
{
    const float Gap = 15, Rest = 30, After = 8;
    static readonly float[] recent = { -999, -999, -999 }; // the last three taken, oldest first
    static float engaged = -99;
    static Angler angler;

    /// How much longer than usual the rests are here; set by Waterside (the plunge pool).
    public static float Spacing { get; set; } = 1;

    /// A fish is at the bait or was a moment ago.
    public static bool Busy
    {
        get
        {
            if (!angler) angler = Object.FindAnyObjectByType<Angler>();
            // Fighting: a lure or a fly in the mouth counts too.
            if (angler && (angler.Fighting || angler.Sim?.Fish == FishState.Nibbling)) engaged = Time.time;
            return Time.time - engaged < After;
        }
    }

    /// May a rare sound (or a bout of them) begin now? If so its moment is taken; if not, the caller tries again a little later.
    public static bool Take()
    {
        float now = Time.time, since = now - recent[2];
        if (Busy || since < Gap * Spacing) return false;
        if (now - recent[0] < 60 && since < Rest * Spacing) return false;
        (recent[0], recent[1], recent[2]) = (recent[1], recent[2], now);
        return true;
    }

    /// A bout goes on (another song of it): the rest is counted from here.
    public static void Still() => recent[2] = Mathf.Max(recent[2], Time.time);
}
