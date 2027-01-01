using System;
using System.Collections.Generic;
using System.Linq;

/// What one has seen of the lake's bed through the glass-bottomed box (Gear.Thing.Window, Peering) or found with the sounding lead (Gear.Thing.Plumb, Sounding), written down where it was: how deep, what lies there, and which fish stood there then.
/// Only what has been seen; nothing here is asked by a fish.
public static class Beds
{
    [Serializable] public class Look { public float x, z, deep; public string bed, kind, foot; public int many; public double hours; public bool over; } // bed: "" while only sounded; kind: null while no fish was seen there; foot: what stuck to the lead, null while not sounded; over: the line ended before the bed, and `deep` is its length

    public static List<Look> All = new();
    const float Apart = 7; // metres: nearer than that it is the same place

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => All = new();

    /// How deep one sees through it: with the bare wood inside, and with the inside blacked.
    public static float Sight(int level) => level switch { 0 => 0, 1 => 4, _ => 8 };

    public static Look At(float x, float z) => All.Find(l => (l.x - x) * (l.x - x) + (l.z - z) * (l.z - z) < Apart * Apart);

    /// Notes a place looked at. True when that is news: a new place, or the first fish seen at one.
    public static bool Note(float x, float z, float deep, string bed, string kind, int many, double hours)
    {
        var was = At(x, z);
        if (was == null) { All.Add(new Look { x = x, z = z, deep = deep, bed = bed, kind = kind, many = many, hours = hours }); return true; }
        if (string.IsNullOrEmpty(was.bed)) { (was.bed, was.kind, was.many, was.hours) = (bed, kind, many, hours); return true; }
        if (kind == null || kind == was.kind && many <= was.many) return false;
        bool news = kind != was.kind;
        (was.kind, was.many, was.hours) = (kind, many, hours);
        return news;
    }

    /// How much line is on the lead: marks of cloth, and twice as long with marks of leather.
    public static float Reach(int level) => level switch { 0 => 0, 1 => 10, _ => 20 };
    public static int Sounded => All.Count(l => l.foot != null);

    /// Notes what the lead found there. False where it has been sounded before, unless the line was too short then.
    public static bool Sound(float x, float z, float deep, string foot, float line, double hours)
    {
        var was = At(x, z);
        if (was is { foot: not null } && (!was.over || line <= was.deep)) return false;
        if (was == null) All.Add(was = new Look { bed = "" });
        (was.x, was.z, was.over, was.deep, was.foot, was.hours) = (x, z, deep > line, Math.Min(deep, line), foot, hours);
        return true;
    }

    /// The figure on the drawing.
    public static string Figure(Look l) => l.over ? $"{l.deep:0}+" : Deep(l.deep).Replace(" m", "");

    /// As one guesses it by eye: to half a metre.
    public static string Deep(float metres) => (Math.Max(1, Math.Round(metres * 2)) / 2).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " m";
    public static string Fish(string kind, int many) => $"{kind} {Diary.Many(many)}";

    /// The notebook's line under the drawing of a place, for what was seen there; null for nothing.
    public static string Line(List<Look> here)
    {
        here = here.Where(l => !string.IsNullOrEmpty(l.bed)).ToList();
        if (here.Count == 0) return null;
        string fish = string.Join(", ", here.Where(l => l.kind != null).Select(l => l.kind).Distinct().Take(3));
        return $"창경으로 바닥을 {Count(here.Count)} 군데 보았다. 가장 깊은 데가 {Deep(here.Max(l => l.deep))}쯤." + (fish == "" ? "" : $" 속이 빈 물고기는 물속에서 본 것: {fish}.");
    }

    static string Count(int n) => n < 5 ? new[] { "", "한", "두", "세", "네" }[n] : n.ToString();

    /// The line for what was sounded there; `drawn`: depth lines stand on the drawing.
    public static string Plumbed(List<Look> here, bool drawn)
    {
        here = here.Where(l => l.foot != null).ToList();
        if (here.Count == 0) return null;
        var most = here.OrderByDescending(l => l.deep).First();
        string foot = here.Where(l => !l.over).GroupBy(l => l.foot).OrderByDescending(g => g.Count()).FirstOrDefault()?.Key;
        return $"수심추로 {Count(here.Count)} 군데를 쟀다. 가장 깊은 데는 {(most.over ? $"{most.deep:0} m가 넘는다" : Deep(most.deep) + "쯤이다")}." + (foot == null ? "" : $" 추에는 주로 {foot}{(foot == Bare ? "이 났다" : foot == Weed ? "이 걸렸다" : foot == Silt ? "이 묻었다" : "가 묻었다")}.")
            + (drawn ? " 잰 데를 이어 두 미터마다 선을 그었다. 선이 몰린 데가 턱이고, 옅은 선은 아직 짐작이다." : here.Count < 3 ? " 세 군데를 재면 깊이를 선으로 잇는다." : "");
    }
    public const float First = 3, Step = 2; // m: the first line sounded, and from line to line, as Plumbed says it; so the guessed ones of five and nine go on as firm ones
    public const string Silt = "앙금", Grit = "굵은 모래", Weed = "물풀 한 가닥", Bare = "긁힌 자국";

    public static void Restore(List<Look> list)
    {
        All = list?.Where(l => l != null && float.IsFinite(l.x + l.z + l.deep) && l.bed != null).ToList() ?? new();
        // JsonUtility writes "" for null. A foot of "" is a sounding only where the line was too short.
        foreach (var l in All) { if (l.kind == "") l.kind = null; if (l.foot == "" && !l.over) l.foot = null; }
    }
}
