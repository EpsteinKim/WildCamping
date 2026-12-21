using System.Collections.Generic;
using UnityEngine;

/// Fish remember where their fellows were taken: every fish landed at a place makes the rest there warier for half a day or so.
/// Fishing one spot all evening pays less and less; another bay, or the same one tomorrow, is fresh. Released fish count too: they were caught.
public static class Pressure
{
    public const float Reach = 25, Fades = 14; // metres round a catch; hours after which it is about a third of what it was
    const int Kept = 48;

    [System.Serializable] public struct Taken { public Vector3 at; public double hours; }
    public static List<Taken> All { get; private set; } = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => All = new();

    public static void Add(Vector3 at, double clock)
    {
        All.Add(new Taken { at = at, hours = clock });
        if (All.Count > Kept) All.RemoveAt(0);
    }

    /// How readily fish come here now, 1 untouched; each fish landed close by lately takes a share of it, down to a quarter.
    public static float Factor(Vector3 p, double clock)
    {
        float load = 0;
        foreach (var t in All)
        {
            double ago = clock - t.hours;
            if (ago < 0) continue;
            float near = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(Reach * 0.4f, Reach, new Vector2(p.x - t.at.x, p.z - t.at.z).magnitude));
            load += near * Mathf.Exp(-(float)ago / Fades);
        }
        return Mathf.Max(0.25f, 1 / (1 + 0.35f * load));
    }
}
