using UnityEngine;

/// One rule for the rare small sounds of a place (a bee, a raven, the rod creaking, an owl): never two within a few seconds of each
/// other, and none while a fish is at the bait or for a while after, so that plucks, bell and take always stand alone.
public static class Lull
{
    const float Gap = 6, After = 8;
    static float last = -99, engaged = -99;
    static Angler angler;

    /// A fish is at the bait or was a moment ago.
    public static bool Busy
    {
        get
        {
            if (!angler) angler = Object.FindAnyObjectByType<Angler>();
            if (angler && angler.Sim != null && angler.Sim.Fish is FishState.Nibbling or FishState.Taking or FishState.Hooked) engaged = Time.time;
            return Time.time - engaged < After;
        }
    }

    /// May a rare sound be made now? If so its moment is taken; if not, the caller tries again a little later.
    public static bool Take()
    {
        if (Busy || Time.time - last < Gap) return false;
        last = Time.time;
        return true;
    }
}
