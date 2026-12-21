using UnityEngine;

/// How a lure is worked, read from the last few seconds of the hands: reeled on without a break, in bursts with stops between,
/// jerked with the rod as it comes, or reeled slowly with the lure close over the bed. Each kind of fish answers some better than others.
public enum Style { None, Steady, StopGo, Twitch, SlowRoll }

public static class Retrieve
{
    public static readonly string[] Names = { "", "꾸준히 감기", "멈췄다 감기", "톡톡 채며 감기", "바닥 가까이 천천히 감기" };

    /// `reeled`: share of the last 3 s the reel turned; `starts`: times it began again after a stop; `twitches`: rod jerks; `aboveBed`: metres.
    public static Style Of(float reeled, int starts, int twitches, float aboveBed)
    {
        if (reeled < 0.15f) return Style.None;
        if (twitches >= 2) return Style.Twitch;
        if (aboveBed < 0.6f) return Style.SlowRoll; // kept low, however the reel goes: a spoon reeled on climbs, so it takes stops to keep it down
        return starts >= 2 && reeled < 0.8f ? Style.StopGo : Style.Steady;
    }

    /// The style each kind of fish answers best, and how that shifts with the water: cold water wants it slow and low.
    public static Style Liked(string kind, bool cold) => kind switch
    {
        "쏘가리" or Species.Catfish => Style.SlowRoll, // ambushers on the ground
        "무지개송어" => cold ? Style.SlowRoll : Style.StopGo,
        "산천어" or "열목어" => Style.Twitch, // the quick fish of running water strike at a darting thing
        "곤들매기" or Species.Silver or Species.Old => cold ? Style.SlowRoll : Style.Twitch,
        Species.Taimen => Style.Steady,
        _ => Style.Steady,
    };

    /// How much a fish following the lure warms to it: more for the style it likes, less for one it does not, as before when nothing is known.
    public static float Liking(string kind, bool cold, Style style) => style == Style.None ? 1 : style == Liked(kind, cold) ? 1.8f : 0.7f;

    // ---- what the angler has learnt: the style each kind was hooked on, for the notebook

    public static readonly System.Collections.Generic.List<string> Learnt = new(); // "kind|style", one per fish hooked on a worked lure

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => Learnt.Clear();

    public static void Took(string kind, Style style) { if (style != Style.None) Learnt.Add(kind + "|" + (int)style); }

    /// The notebook's line for a kind: the way of working a lure it was hooked on most often, or null when none.
    public static string Note(string kind)
    {
        int[] times = new int[Names.Length];
        foreach (var l in Learnt) { var p = l.Split('|'); if (p.Length == 2 && p[0] == kind && int.TryParse(p[1], out int st) && st > 0 && st < times.Length) times[st]++; }
        int best = 0;
        for (int i = 1; i < times.Length; i++) if (times[i] > times[best]) best = i;
        return times[best] == 0 ? null : $"루어는 {Names[best]}에 물었다" + (times[best] > 1 ? $" ({times[best]}번)." : ".");
    }
}
