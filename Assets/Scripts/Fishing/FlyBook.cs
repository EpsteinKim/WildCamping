using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// The flies tied after what a fish of that day had been eating: each has its day, its fish and the colour the insect had, and the notebook knows what it caught.
/// Whether a fly is taken goes by its insect alone, as before (Hatches, FlyBox): the colour is that day's and for the eye.
public static class FlyBook
{
    [Serializable] public class Note { public string key, kind, reach; public double hours; } // of FlyBox; the fish that showed it, and when it was caught

    /// In the order they were tied; a catch names the fly by its place here ("tied:shade:size:place"), so none is ever taken out.
    public static readonly List<Note> All = new();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => All.Clear();
    /// A spoilt line keeps its place, or the ones after it would change their names.
    public static void Restore(List<Note> kept) { All.Clear(); if (kept != null) All.AddRange(kept.Select(n => n != null && Array.Exists(FlyBox.All, f => f.key == n.key) && Species.Of(n.kind) != null && n.hours is >= 0 and < 1e9 ? n : null)); }
    public static Note At(int i) => i >= 0 && i < All.Count ? All[i] : null;

    static int Day(double hours) => (int)(hours / 24);
    static FlyBox.Fly Fly(string key) => Array.Find(FlyBox.All, f => f.key == key);

    /// What a fish caught within the last day had been eating of this insect; null when none did, or when a fly was tied after that day's already.
    public static Note Fresh(string key, List<Catch> all, double clock)
    {
        var shows = Array.Find(Openings.All, o => o.key == key).by;
        int i = all.FindLastIndex(c => c.hours <= clock && clock - c.hours < 24 && Species.Of(c.kind) is { } who && who.Taste(Offer.Caddis) >= 0.5f && shows(c));
        return i < 0 || All.Exists(n => n != null && n.key == key && Day(n.hours) == Day(all[i].hours)) ? null : new() { key = key, kind = all[i].kind, reach = Beats.Of(all[i]), hours = all[i].hours };
    }
    /// The latest of them all.
    public static Note Fresh(List<Catch> all, double clock) => FlyBox.All.Select(f => Fresh(f.key, all, clock)).Where(n => n != null).OrderByDescending(n => n.hours).FirstOrDefault();

    // ---- the colour of the day

    static readonly Dictionary<string, (string word, Color32 paint)[]> tints = new()
    {
        [Openings.Midge] = new (string, Color32)[] { ("검은", new(16, 16, 18, 255)), ("검붉은", new(56, 15, 12, 255)), ("짙은 풀빛", new(30, 36, 14, 255)), ("잿빛", new(50, 50, 53, 255)) },
        [Openings.Mayfly] = new (string, Color32)[] { ("크림빛", new(219, 206, 152, 255)), ("연둣빛", new(166, 178, 104, 255)), ("살굿빛", new(212, 156, 118, 255)), ("흰", new(228, 227, 214, 255)) },
        [Openings.Larva] = new (string, Color32)[] { ("풀빛", new(78, 108, 54, 255)), ("누런", new(140, 118, 66, 255)), ("흙빛", new(82, 62, 41, 255)) },
        [Openings.Caddis] = new (string, Color32)[] { ("흙빛", new(66, 43, 25, 255)), ("계핏빛", new(112, 60, 25, 255)), ("잿빛", new(72, 67, 59, 255)) },
        [Openings.Moth] = new (string, Color32)[] { ("흰", new(212, 209, 198, 255)), ("잿빛", new(148, 143, 134, 255)), ("누런", new(198, 172, 112, 255)) },
    };

    static (string word, Color32 paint) Tint(Note n)
    {
        var some = tints[n.key];
        unchecked { uint x = (uint)(Day(n.hours) * 31 + Array.FindIndex(FlyBox.All, f => f.key == n.key)) * 0x9E3779B1u; x ^= x >> 15; x *= 0x85EBCA77u; x ^= x >> 13; return some[x % (uint)some.Length]; }
    }
    public static Color Paint(Note n) => Tint(n).paint;

    // ---- words

    static string Insect(Note n) => $"{Tint(n).word} {n.key switch { Openings.Midge => "깔따구", Openings.Mayfly => "하루살이", Openings.Larva => "날도래 애벌레", Openings.Caddis => "날도래", _ => "나방" }}";
    public static string Name(Note n) => $"{Day(n.hours) + 1}일째 {Tint(n).word} {Fly(n.key).name}";
    /// What the bench and the vice say of one that can be tied now.
    public static string Eaten(Note n) => $"{n.kind}가 먹던 {Insect(n)}";
    static string When(Note n) => n.key switch { Openings.Midge => "깔따구가 떼로 날 때", Openings.Mayfly => "하루살이가 떼로 날 때", Openings.Larva => "낮에 개울 바닥으로", Openings.Caddis => "밤 아홉 시부터 개울에", _ => "밤에" };

    /// Of Catch.by, for the fly of this place; and without it, for what goes by the insect alone.
    public static string By(int i) => At(i) == null ? "" : ":" + i;
    public static string Plain(string by) => by != null && by.StartsWith("tied:") ? string.Join(":", by.Split(':').Take(3)) : by;
    static int Place(string by) => by != null && by.StartsWith("tied:") && by.Split(':') is { Length: 4 } p && int.TryParse(p[3], out int i) ? i : -1;
    public static List<Catch> Of(int i, List<Catch> all) => all.FindAll(c => Place(c.by) == i);

    static string Got(int i, List<Catch> all)
    {
        var got = Of(i, all);
        if (got.Count == 0) return "아직 문 물고기가 없다";
        return FormattableString.Invariant($"{string.Join(", ", got.GroupBy(c => c.kind).OrderByDescending(g => g.Count()).Take(2).Select(g => $"{g.Key} {Diary.Many(g.Count())}"))}, 가장 큰 놈 {got.Max(c => c.kg):0.0} kg");
    }

    /// At the foot of that page, or somebody would fish by the colours.
    public const string Honest = "물고기는 벌레를 보고 문다. 빛깔은 그날의 기념이다.";

    /// For the page of the flies: the latest of this insect, and the one that caught most when that is another. Null when none was tied after a fish.
    public static string Story(string key, List<Catch> all)
    {
        var some = Enumerable.Range(0, All.Count).Where(i => All[i]?.key == key).ToList();
        if (some.Count == 0) return null;
        int last = some[^1], best = some.OrderByDescending(i => Of(i, all).Count).First();
        string One(int i) => $"{Day(All[i].hours) + 1}일째 {Tint(All[i]).word} 것: {Got(i, all)}.";
        return One(last) + (best != last && Of(best, all).Count > 0 ? " " + One(best) : "");
    }

    /// For the note of a day: the first fish on such a fly, else that one was tied after that day's fish.
    public static string On(int day, List<Catch> all)
    {
        for (int i = All.Count - 1; i >= 0; i--)
            if (All[i] != null && Of(i, all) is { Count: > 0 } got && Day(got[0].hours) == day) return $"{Name(All[i])}에 {got[0].kind}가 처음 물었다.";
        return All.FindLast(n => n != null && Day(n.hours) == day) is { } tied ? $"{Eaten(tied)}를 닮은 파리를 맸다." : null;
    }

    /// For tonight and tomorrow: a fly there is to tie after today's fish, or the last one tied, not yet proven, and when it is its time.
    public static string Ahead(List<Catch> all, double clock)
    {
        if (Fresh(all, clock) is { } fresh) return $"{Eaten(fresh)}를 닮은 파리를 불가에서 깃털과 사슴 털로 맬 수 있다.";
        int i = All.Count - 1;
        return At(i) is { } n && clock - n.hours is >= 0 and < 72 && Of(i, all).Count == 0 ? $"{Name(n)}를 {When(n)} 써 볼 것." : null;
    }
}
