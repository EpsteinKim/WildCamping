using System;
using System.Collections.Generic;
using System.Linq;

/// What one has seen of the lake's bed through the glass-bottomed box (Gear.Thing.Window, Peering), written down where it was: how deep, what lies there, and which fish stood there then.
/// Only what has been seen; nothing here is asked by a fish.
public static class Beds
{
    [Serializable] public class Look { public float x, z, deep; public string bed, kind; public int many; public double hours; } // kind: null while no fish was seen there

    public static List<Look> All = new();
    const float Apart = 7; // metres: nearer than that it is the same place

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => All = new();

    /// How deep one sees through it: with the bare wood inside, and with the inside blacked.
    public static float Sight(int level) => level switch { 0 => 0, 1 => 3, _ => 8 };

    public static Look At(float x, float z) => All.Find(l => (l.x - x) * (l.x - x) + (l.z - z) * (l.z - z) < Apart * Apart);

    /// Notes a place looked at. True when that is news: a new place, or the first fish seen at one.
    public static bool Note(float x, float z, float deep, string bed, string kind, int many, double hours)
    {
        var was = At(x, z);
        if (was == null) { All.Add(new Look { x = x, z = z, deep = deep, bed = bed, kind = kind, many = many, hours = hours }); return true; }
        if (kind == null || kind == was.kind && many <= was.many) return false;
        bool news = kind != was.kind;
        (was.kind, was.many, was.hours) = (kind, many, hours);
        return news;
    }

    /// As one guesses it by eye: to half a metre.
    public static string Deep(float metres) => (Math.Max(1, Math.Round(metres * 2)) / 2).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " m";
    public static string Fish(string kind, int many) => $"{kind} {Diary.Many(many)}";

    /// The notebook's line under the drawing of a place, for what was seen there; null for nothing.
    public static string Line(List<Look> here)
    {
        if (here.Count == 0) return null;
        string fish = string.Join(", ", here.Where(l => l.kind != null).Select(l => l.kind).Distinct().Take(3));
        return $"창경으로 바닥을 {(here.Count < 5 ? new[] { "", "한", "두", "세", "네" }[here.Count] : here.Count.ToString())} 군데 보았다. 가장 깊은 데가 {Deep(here.Max(l => l.deep))}쯤." + (fish == "" ? "" : $" 속이 빈 물고기는 물속에서 본 것: {fish}.");
    }

    public static void Restore(List<Look> list) => All = list?.Where(l => l != null && float.IsFinite(l.x + l.z + l.deep) && l.bed != null).ToList() ?? new();
}
