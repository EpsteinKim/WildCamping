using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// What the traveller knows of the land, apart from how it is drawn: squares of ground walked past, places seen or visited, and the way of the last day.
public class Chart
{
    public const int Side = 128;
    public const float Cell = 32, Half = Side * Cell / 2;
    const float Stride = 12, Break = 60, Lasts = 24; // metres between two points of the way, a gap that is no walk, hours

    /// Visited: 1 been there, 0 only seen from afar. Words: the day and the weather, or nothing when that is not known.
    [Serializable] public struct Noted { public string name, words; public bool visited; }
    [Serializable] public struct Step { public float x, z; public double hours; }
    [Serializable] public struct Kept { public string land; public List<Noted> places; public List<Step> way; }

    readonly byte[] land = new byte[Side * Side / 8];
    public readonly List<Noted> Places = new();
    public readonly List<Step> Way = new();

    public bool Empty => Array.TrueForAll(land, b => b == 0);
    public bool Knows(int cell) => (land[cell >> 3] >> (cell & 7) & 1) != 0;
    /// Whether the ground at a point is known.
    public bool KnowsAt(float x, float z) => Mathf.Abs(x) < Half && Mathf.Abs(z) < Half && Knows((int)((z + Half) / Cell) * Side + (int)((x + Half) / Cell));
    public IEnumerable<int> Land => Enumerable.Range(0, Side * Side).Where(Knows);

    /// The ground around a point; what was not known before goes into `fresh`.
    public void See(float x, float z, float reach, List<int> fresh)
    {
        static int At(float v) => Mathf.Clamp(Mathf.FloorToInt((v + Half) / Cell), 0, Side - 1);
        for (int j = At(z - reach); j <= At(z + reach); j++)
            for (int i = At(x - reach); i <= At(x + reach); i++)
            {
                float dx = (i + 0.5f) * Cell - Half - x, dz = (j + 0.5f) * Cell - Half - z;
                int cell = j * Side + i;
                if (dx * dx + dz * dz > reach * reach || Knows(cell)) continue;
                land[cell >> 3] |= (byte)(1 << (cell & 7));
                fresh.Add(cell);
            }
    }

    public void Walk(float x, float z, double hours)
    {
        Way.RemoveAll(s => s.hours < hours - Lasts);
        if (Way.Count == 0 || Far(Way[^1], new Step { x = x, z = z }) >= Stride) Way.Add(new Step { x = x, z = z, hours = hours });
    }

    static float Far(Step a, Step b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

    /// The way as lines. It stops short of where the traveller stands, so that it does not say "here".
    public IEnumerable<(Vector2 from, Vector2 to)> Trail(int held = 8)
    {
        for (int i = 1; i < Way.Count - held; i++)
            if (Far(Way[i - 1], Way[i]) < Break) yield return (new(Way[i - 1].x, Way[i - 1].z), new(Way[i].x, Way[i].z));
    }

    public bool Visited(string name) => Places.Exists(p => p.name == name && p.visited);
    public bool Seen(string name) => Places.Exists(p => p.name == name);

    /// True when this is news. A visit replaces the sketch made from afar.
    public bool Note(string name, bool visited, string words = "")
    {
        if (Visited(name) || !visited && Seen(name)) return false;
        Places.RemoveAll(p => p.name == name);
        Places.Add(new Noted { name = name, visited = visited, words = words });
        return true;
    }

    public Kept Keep() => new() { land = Convert.ToBase64String(land), places = Places.ToList(), way = Way.ToList() };

    /// What was known of the first land, on the one it has become: `to` says where a point went.
    public static Kept Moved(Kept k, Func<Vector2, Vector2> to)
    {
        Chart from = new(), now = new();
        from.Restore(k);
        foreach (int cell in from.Land)
            for (int i = 0; i < 16; i++) // sixteen points of a square, so that none is left out between two
            {
                var p = to(new Vector2((cell % Side + (i % 4 + 0.5f) / 4) * Cell - Half, (cell / Side + (i / 4 + 0.5f) / 4) * Cell - Half));
                int at = Mathf.Clamp(Mathf.FloorToInt((p.y + Half) / Cell), 0, Side - 1) * Side + Mathf.Clamp(Mathf.FloorToInt((p.x + Half) / Cell), 0, Side - 1);
                now.land[at >> 3] |= (byte)(1 << (at & 7));
            }
        now.Places.AddRange(from.Places);
        now.Way.AddRange(from.Way.Select(s => { var p = to(new Vector2(s.x, s.z)); return new Step { x = p.x, z = p.y, hours = s.hours }; }));
        return now.Keep();
    }

    public void Restore(Kept k)
    {
        Array.Clear(land, 0, land.Length);
        Places.Clear();
        Way.Clear();
        var bytes = new byte[land.Length]; // whatever a damaged file holds, it must not stop the game
        if (Convert.TryFromBase64String(k.land ?? "", bytes, out int n) && n == land.Length) bytes.CopyTo(land, 0);
        foreach (var p in k.places ?? new()) if (!string.IsNullOrEmpty(p.name)) Note(p.name, p.visited, p.words);
        Way.AddRange((k.way ?? new()).Where(s => float.IsFinite(s.x) && float.IsFinite(s.z) && double.IsFinite(s.hours)));
    }
}
