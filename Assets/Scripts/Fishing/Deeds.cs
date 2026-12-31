using System;
using System.Collections.Generic;
using System.Linq;

/// What is worth a ring of thread on the rods (Gear.Thing.Rings, Mended): the full day of a water, an old fish landed, a fish out of foul weather. Read off the catches and the cloths, each counts once;
/// which of them has its ring is kept, in the order they were wound. It changes nothing about fish.
public static class Deeds
{
    const string Water = "water ", Old = "old ", Rain = "rain", Spated = "spate", Gift = "gift ";

    /// The threads: undyed for a water, red for an old fish, orange for the weather, yellow and jade what the trader gave (Favours): the blanks are blue, and no blue or green thread is seen on them.
    public enum Dye { Plain, Red, Orange, Yellow, Jade }

    /// Those that have their ring, from the grip on.
    public static List<string> Wound { get; private set; } = new();
    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => Wound = new();
    /// Also a save from before the rings (null).
    public static void Restore(List<string> kept) => Wound = (kept ?? new()).Where(k => Words(k) != null).Distinct().ToList();

    static IEnumerable<(string key, double hours)> All(List<Catch> all)
    {
        foreach (var cloth in DayCloth.All) if (cloth.fish.Count == DayCloth.Parts.Length) yield return (Water + cloth.reach, cloth.fish[^1].hours);
        foreach (var kind in Elders.Kinds.Append(Species.Old)) if (First(c => kind == Species.Old ? c.kind == kind : Elders.Caught(c, kind)) is { } big) yield return (Old + kind, big);
        if (First(c => Weather.At(c.hours).Rain > 0.3f) is { } wet) yield return (Rain, wet);
        if (First(c => Beats.Of(c) is Beats.Run or Beats.Bend or Beats.Pool && Spate.At(c.hours) >= Wise.Spate) is { } high) yield return (Spated, high);
        foreach (var g in Favours.Thanked) if (Words(Gift + g.key) != null) yield return (Gift + g.key, g.hours);
        double? First(Predicate<Catch> so) => all.FindIndex(so) is >= 0 and var i ? all[i].hours : null;
    }

    /// The next to have its ring, the oldest first; null when there is none.
    public static string Next(List<Catch> all) => All(all).Where(d => !Wound.Contains(d.key)).OrderBy(d => d.hours).FirstOrDefault().key;
    public static void Wind(List<Catch> all) { if (Next(all) is { } key) Wound.Add(key); }

    public static Dye Of(string key) => key == null || key.StartsWith(Water) ? Dye.Plain : key.StartsWith(Old) ? Dye.Red : key == Gift + "lenok" ? Dye.Yellow : key == Gift + "risen" ? Dye.Jade : Dye.Orange;
    public static string Thread(Dye dye) => dye switch { Dye.Red => "붉은", Dye.Orange => "주황", Dye.Yellow => "노란", Dye.Jade => "옥빛", _ => "흰" };
    /// What it remembers, null for one there is none of.
    public static string Words(string key) => key switch
    {
        null => null, Rain => "빗속의 한 마리", Spated => "불은 개울의 한 마리", Gift + "lenok" => "상인이 본 열목어", Gift + "risen" => "상인이 들은 불은 개울",
        _ when key.StartsWith(Water) => Array.Exists(Beats.All, b => b.name == key[Water.Length..]) ? key[Water.Length..] + "의 하루" : null,
        _ when key.StartsWith(Old) => key[Old.Length..] is var kind && kind == Species.Old ? kind : Elders.Is(kind) ? "큰 " + kind : null,
        _ => null,
    };
}
