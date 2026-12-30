using UnityEngine;

/// Where the campfire's light goes, by the slope (sine, up is positive). `goes`: the slopes down and up from which its share falls, times as much straight down, the most that goes out level (Campfire).
/// The same in Hearth.hlsl: change both.
public static class FireLight
{
    static float Open(float rise, Vector4 g) => Mathf.Min(1, Mathf.Pow((rise < 0 ? g.x : g.y) / Mathf.Max(Mathf.Abs(rise), 0.01f), 1.6f));
    static float Level(float rise, Vector4 g) => Mathf.Lerp(1, g.w, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-0.22f, -0.08f, rise)));
    /// The share of its light that goes out at this slope.
    public static float Share(float rise, Vector4 goes) => Mathf.Min(Open(rise, goes), Level(rise, goes)) * Mathf.Lerp(1, goes.z, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.15f, 0.7f, -rise)));
    /// What the cut of its level light leaves at this slope.
    public static float Left(float rise, Vector4 goes) => Mathf.Min(1, Level(rise, goes) / Open(rise, goes));
}
