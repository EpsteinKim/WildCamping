using System;
using UnityEngine;

/// The willow trap's own dice and what is saved of it (Trap): apart from the trap itself so that the tests reach them.
public static class TrapDice
{
    public const float Soaked = 5; // hours in the water before anything is in it

    [Serializable] public struct State { public int where; public Vector3 at; public float yaw; public double laid; public bool lured; public int seed; public Vector3 bank; } // where: 0 by the fire, 1 carried, 2 in the water

    /// How many minnows are in it when lifted: none before five hours; usually two to five after a night, fewer without a scrap of fish, now and then none.
    /// The same trap laid at the same hour always gives the same number.
    public static int Caught(int seed, double laid, double lifted, bool lured)
    {
        double hours = lifted - laid;
        if (hours < Soaked) return 0;
        var dice = new System.Random(seed * 31 + (int)Math.Round(laid * 10));
        float full = Mathf.Clamp01((float)(hours - Soaked) / 5), roll = (float)dice.NextDouble(), more = (float)dice.NextDouble();
        if (roll < (lured ? 0.12f : 0.3f)) return 0;
        return Mathf.RoundToInt(Mathf.Lerp(1, lured ? 5 : 3, full * (0.4f + 0.6f * more)));
    }

}
