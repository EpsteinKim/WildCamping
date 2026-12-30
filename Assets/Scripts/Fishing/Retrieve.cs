using UnityEngine;

/// How a lure is worked, read from the last few seconds of the hands: reeled on without a break, in bursts with stops between,
/// jerked with the rod as it comes, or reeled slowly with the lure close over the bed. Each kind of fish answers some better than others.
public enum Style { None, Steady, StopGo, Twitch, SlowRoll }

public static class Retrieve
{
    public static readonly string[] Names = { "", "꾸준히 감기", "멈췄다 감기", "톡톡 튕기며 감기", "바닥 가까이 천천히 감기" };

    /// `reeled`: share of the last 3 s the reel turned; `starts`: times it began again after a stop; `twitches`: rod jerks; `aboveBed`: metres.
    public static Style Of(float reeled, int starts, int twitches, float aboveBed)
    {
        if (reeled < 0.15f) return Style.None;
        if (twitches >= 2) return Style.Twitch;
        if (aboveBed < 0.6f) return Style.SlowRoll; // kept low, however the reel goes: a spoon reeled on climbs, so it takes stops to keep it down
        return starts >= 2 && reeled < 0.8f ? Style.StopGo : Style.Steady;
    }

    /// The stops of the last few seconds: 6 s of memory keep two of them in mind at a slow rhythm, up to 3 s from one stop to the next.
    public static float Starts(float starts, bool began, float dt) => starts * Mathf.Exp(-dt / 6) + (began ? 1 : 0);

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

    /// The lure itself: a floating wooden minnow that swims just under the top is for low light, when the hunters of the upper water feed;
    /// the sinking spoon flashes down deep in bright light, and is what the fish of the bed and the deep go for. 1.3 for the right one, 0.85 for the other.
    /// `other`: the spoon blackened, a shadow against the night sky and little by day; or the minnow silvered as the fry are, which the hunters of the upper water chase in any light but the night.
    public static float LureLiking(string kind, bool wooden, double clock, float cloud, bool other = false)
    {
        float hour = (float)(clock % 24);
        bool dim = hour is < 8.5f or > 17.5f || cloud > 0.6f;
        bool upper = kind is "무지개송어" or "산천어" or "열목어" or Species.Taimen;
        bool wantsMinnow = upper && dim;
        if (other) return (wooden ? upper && !Openings.Night(clock) : Openings.Night(clock)) ? 1.3f : 0.85f;
        return wooden == wantsMinnow ? 1.3f : 0.85f;
    }

    // ---- what the angler has learnt: the style each kind was hooked on, for the notebook

    public static readonly System.Collections.Generic.List<string> Learnt = new(); // "kind|style|lure", one per fish hooked on a worked lure; the lure 0 the spoon, 1 the minnow, 2 one carved by the fire

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => Learnt.Clear();

    public static void Took(string kind, Style style, bool wooden = false, bool carved = false) { if (style != Style.None) Learnt.Add(kind + "|" + (int)style + "|" + (carved ? 2 : wooden ? 1 : 0)); }

    /// The notebook's line for a kind: the lure and the way of working it that it was hooked on most often, or null when none.
    public static string Note(string kind) => Note(kind, out _);

    public static string Note(string kind, out int most)
    {
        most = 0;
        var times = new int[Names.Length, 3];
        foreach (var l in Learnt)
        {
            var p = l.Split('|');
            if (p.Length < 2 || p[0] != kind || !int.TryParse(p[1], out int st) || st <= 0 || st >= Names.Length) continue;
            times[st, p.Length > 2 && p[2] is "1" or "2" ? p[2][0] - '0' : 0]++; // saves from before the lure was kept read as the spoon
        }
        (int st, int w, int n) best = (0, 0, 0);
        for (int i = 1; i < Names.Length; i++) for (int w = 0; w < 3; w++) if (times[i, w] > best.n) best = (i, w, times[i, w]);
        if (best.n == 0) return null;
        most = best.n;
        return $"{(best.w == 2 ? "손수 깎은 루어로" : best.w == 1 ? "나무 루어로" : "스푼으로")} {Names[best.st]}에 물었다" + (best.n > 1 ? $" ({best.n}번)." : ".");
    }
}
