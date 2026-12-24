using UnityEngine;

/// What the sky does, read off the saved clock alone: the same hour always has the same weather, and nothing about it is saved.
/// At most one spell of cloud or rain comes over in a day, up the wind from the far shore.
public static class Weather
{
    public struct Sky
    {
        public float High, Cloud;   // thin high cloud, heavy low cloud
        public float Rain;          // 0 dry, 0.25 drizzle, 1 steady rain
        public float Wet, Puddles;  // how wet open ground is, and how full its hollows
        public float Drip;          // branches letting go of their water, some time after the rain too
        public float Steam;         // mist rising from the woods once it has stopped
        public float Wind;          // times the wind of the hour
        /// Share of the sun that gets through.
        public float Sun => (1 - 0.3f * High) * (1 - 0.996f * Cloud);
        /// The share the picture shows. Under a sky grey from end to end an eighth of the sun still came through, three times the sky's own light. Fish and their appetite go by `Sun`.
        public float Shine => Sun * (1 - 0.98f * Cloud);
    }

    /// A spell over the camp, in hours since the first midnight. Strength 0 is cloud that brings no rain.
    public struct Spell { public double Start; public float Long, Strength; public bool Comes; }

    /// Where the player is, right now. Day sets this.
    public static Sky Now = new() { Wind = 1 };

    /// How slippery rock is, 0 dry to 1 soaked. Climbing holds lose up to a third of what they carry.
    public static float Slick => Now.Wet;

    static float Roll(int day, int what)
    {
        unchecked
        {
            uint h = (uint)day * 0x9E3779B1u ^ (uint)what * 0x85EBCA77u;
            h = (h ^ h >> 15) * 0x2C1B3C6Du;
            h = (h ^ h >> 12) * 0x297A2D39u;
            return ((h ^ h >> 15) >> 8) / 16777216f;
        }
    }

    static float Ease(double from, double to, double x) { float t = Mathf.Clamp01((float)((x - from) / (to - from))); return t * t * (3 - 2 * t); }

    public static Spell Of(int day)
    {
        if (day < 1) return default; // the first evening stays clear
        // The first whole day brings rain in the afternoon that clears into a low sun.
        if (day == 1) return new Spell { Start = 24 + 12.9, Long = 4.2f, Strength = 1, Comes = true };
        float kind = Roll(day, 0), when = Roll(day, 1), at = Roll(day, 2);
        // Into a low sun in the evening or morning, or on through dusk for a night by the fire.
        float end = when < 0.4f ? Mathf.Lerp(16.4f, 17.8f, at) : when < 0.6f ? Mathf.Lerp(6.6f, 9.5f, at) : when < 0.88f ? Mathf.Lerp(20.5f, 23.5f, at) : Mathf.Lerp(10, 15, at);
        float length = Mathf.Lerp(2.6f, 5.5f, Roll(day, 3)), strong = Roll(day, 4);
        return new Spell { Start = day * 24.0 + end - length, Long = length, Strength = kind < 0.6f ? strong < 0.3f ? 0.35f : Mathf.Lerp(0.7f, 1, strong) : 0, Comes = kind < 0.8f };
    }

    /// The spell that is over the camp, or else the one nearest in time.
    public static Spell Near(double hours)
    {
        int day = (int)(hours / 24);
        Spell best = default;
        double least = double.MaxValue;
        for (int d = day - 1; d <= day + 1; d++)
        {
            var s = Of(d);
            double away = System.Math.Max(s.Start - hours, hours - s.Start - s.Long);
            if (s.Comes && away < least) (best, least) = (s, away);
        }
        return best;
    }

    /// `late`: hours by which weather reaches a place after the camp. Veil.hlsl has the same curve for rain.
    public static Sky At(double hours, float late = 0)
    {
        hours -= late;
        var sky = new Sky { Wind = 1 };
        int day = (int)System.Math.Max(0, hours / 24);
        for (int d = day - 1; d <= day + 1; d++)
        {
            var s = Of(d);
            if (!s.Comes) continue;
            double t = hours - s.Start, left = s.Long - t;
            if (t < -4.5 || left < -12) continue;
            float over = Ease(-1.9, -0.3, t) * Ease(-0.75, 0.3, left);
            sky.High = Mathf.Max(sky.High, Ease(-4.2, -2, t) * Ease(-1.8, -0.2, left));
            sky.Cloud = Mathf.Max(sky.Cloud, over * (s.Strength > 0 ? 1 : 0.75f));
            sky.Wind *= 1 + 0.5f * Ease(-1.2, -0.25, t) * Ease(-0.5, 0.1, 0.5 - t) - 0.3f * Ease(0.3, 1, t) * Ease(-3, 0, left);
            if (s.Strength == 0) continue;
            sky.Rain = Mathf.Max(sky.Rain, s.Strength * Fall(t, s.Long));
            float soaked = Mathf.Lerp(0.6f, 1, s.Strength);
            sky.Wet = Mathf.Max(sky.Wet, soaked * Ease(0, 0.6, t) * Ease(-6, -0.4, left));
            sky.Puddles = Mathf.Max(sky.Puddles, s.Strength * Ease(0.6, 0.6 + s.Long * 0.5, t) * Ease(-11, -1, left));
            sky.Drip = Mathf.Max(sky.Drip, soaked * Ease(0.15, 0.7, t) * Ease(-1.5, 0, left));
            sky.Steam = Mathf.Max(sky.Steam, soaked * Ease(-0.45, 0.5, -left) * Ease(-3.4, -1.4, left));
        }
        // The evening before a day of rain, thin high cloud spreads over the sunset: the old sign, read by anglers (Tomorrow.Rain).
        // It thickens towards dusk and lasts the night, then gives way to the rain's own cloud; never on the first evening, which stays clear.
        float first = Ease(30, 34, hours); // the first evening and night stay clear
        if (first > 0)
            for (int d = day - 1; d <= day + 2; d++) // every spell that could be within reach, so none appears at midnight
            {
                var next = Of(d);
                if (!next.Comes || next.Strength <= 0) continue;
                double until = next.Start - hours, h = hours % 24;
                float evening = h >= 12 ? Ease(17, 19.5, h) : 1 - Ease(5, 9, h);
                sky.High = Mathf.Max(sky.High, 0.55f * first * evening * Ease(34, 28, until) * Ease(1.5, 5, until));
            }
        return sky;
    }

    /// A shower comes with the front, eases into drizzle, turns to steady rain, and thins out again.
    static float Fall(double t, float length) =>
        Ease(0, 0.12, t) * Ease(0, 0.15, length - t) * (0.25f + 0.6f * (1 - Ease(0.12, 0.4, t)) + 0.75f * Ease(length * 0.15f, length * 0.35f, t) * Ease(length * 0.08f, length * 0.25f, length - t));
}
