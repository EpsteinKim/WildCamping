using System.Collections.Generic;
using UnityEngine;

/// Fish remember where their fellows were taken: every fish landed at a place makes the rest there warier for some hours.
/// Fishing one spot all evening pays less and less; another bay, or the same one tomorrow, is fresh. Released fish count too: they were caught.
public static class Pressure
{
    public const float Reach = 25, Fades = 6.2f; // metres round a catch; game hours after which it is about a third of what it was (14 when a day lasted 40 minutes: the same real wait)
    const int Kept = 48;

    [System.Serializable] public struct Taken { public Vector3 at; public double hours; public bool released; }
    public static List<Taken> All { get; private set; } = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => All = new();

    /// A fish let go frightens the rest half as much as one kept.
    public static void Add(Vector3 at, double clock, bool released = false)
    {
        All.Add(new Taken { at = at, hours = clock, released = released });
        if (All.Count > Kept) All.RemoveAt(0);
    }

    /// How readily fish come here now, 1 untouched; each fish landed close by lately takes a share of it, down to a half.
    /// The first day has none: a newcomer learns at the camp shore.
    public static float Factor(Vector3 p, double clock)
    {
        if (clock < 24) return 1;
        float load = 0;
        foreach (var t in All)
        {
            double ago = clock - t.hours;
            if (ago < 0) continue;
            float near = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(Reach * 0.4f, Reach, new Vector2(p.x - t.at.x, p.z - t.at.z).magnitude));
            load += near * Mathf.Exp(-(float)ago / Fades) * (t.released ? 0.5f : 1);
        }
        return Mathf.Max(0.5f, 1 / (1 + 0.35f * load));
    }
}
