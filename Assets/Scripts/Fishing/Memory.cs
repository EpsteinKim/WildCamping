using System.Collections.Generic;
using UnityEngine;

/// What the fish one can see remember: a place where one of them was hooked and let go, or where they all bolted. There they are wary the rest of that day,
/// and forget slowly after it. Only the fish in sight read this; the float's bites have Pressure and nothing else.
public static class Memory
{
    public const float Reach = 15, Forgets = 18; // metres round the place; hours after that day until it is about a third
    const int Kept = 40;

    [System.Serializable] public struct Fright { public Vector3 at; public double hours; public float weight; }
    public static List<Fright> All { get; set; } = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => All = new();

    /// `weight`: 1 for a fish hooked and let go, less for a shoal that only bolted.
    public static void Add(Vector3 at, double clock, float weight)
    {
        All.Add(new Fright { at = at, hours = clock, weight = weight });
        if (All.Count > Kept) All.RemoveAt(0);
    }

    /// 0 untroubled to 1 very wary.
    public static float Wariness(Vector3 p, double clock)
    {
        float sum = 0;
        foreach (var f in All)
        {
            float away = new Vector2(p.x - f.at.x, p.z - f.at.z).magnitude;
            if (away > Reach || clock < f.hours) continue;
            double midnight = (System.Math.Floor(f.hours / 24) + 1) * 24;
            float fade = clock < midnight ? 1 : Mathf.Exp(-(float)(clock - midnight) / Forgets);
            sum += f.weight * fade * (1 - away / Reach * 0.5f);
        }
        return Mathf.Clamp01(sum);
    }
}
