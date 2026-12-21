using UnityEngine;

/// Where the lake's fish feed together today. Weather chooses first: water still wet from rain sends them to where the brook brings its food in,
/// a strong wind to the shore it blows onto; otherwise the day itself picks, so no two days need be fished the same way.
public static class Feeding
{
    public enum Ground { Mouth, Downwind, Bay, Island }
    const int Grounds = 4;

    public static Ground Today(int day, float wet, float wind)
    {
        if (wet > 0.5f) return Ground.Mouth;
        if (wind > 1.15f || day == 0) return Ground.Downwind; // and the first day near the camp, for someone new to it
        int today = Roll(day);
        return (Ground)(today == Roll(day - 1) ? (today + 1) % Grounds : today); // seldom the same place two days running
    }

    static int Roll(int day)
    {
        unchecked
        {
            uint x = (uint)day * 0x9E3779B1u;
            x ^= x >> 15; x *= 0x85EBCA77u; x ^= x >> 13;
            return (int)(x % Grounds);
        }
    }

    /// 1 inside the ground, falling to 0 between 25 and 50 m from its middle.
    public static float Near(float far) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(50, 25, far));
}
