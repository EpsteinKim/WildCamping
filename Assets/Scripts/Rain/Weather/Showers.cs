using System;
using UnityEngine;

/// What the weather leaves behind at the camp, read off the clock like the weather itself: so hours slept through count like hours sat out.
public static class Showers
{
    const double Step = 0.1;

    /// Earthworms lie on bare ground from first light until the sun has dried it, if it rained since the afternoon before.
    public static bool Worms(double hours)
    {
        if (hours % 24 is < 4 or > 9.3) return false;
        for (double back = 0; back <= 16; back += 0.5) if (Weather.At(hours - back).Rain > 0.2f) return true;
        return false;
    }

    /// How wet split wood is, 0 to 1. Rain soaks an open pile in an hour and a half; day by day it dries in some six hours, by night hardly.
    public static float Soak(float wet, double from, double to, bool open)
    {
        for (double h = Math.Max(from, to - 48); h < to; h += Step)
        {
            float rain = Weather.At(h).Rain, dt = (float)Math.Min(Step, to - h);
            if (rain > 0.05f) { if (open) wet += rain * dt / 1.5f; }
            else if (h % 24 is > 8 and < 19) wet -= dt / 6;
            wet = Mathf.Clamp01(wet);
        }
        return wet;
    }

    /// Share of the pot that rain fills meanwhile: larger than life, for a night of rain gives but two fingers.
    public static float Caught(double from, double to)
    {
        float full = 0;
        for (double h = Math.Max(from, to - 48); h < to; h += Step) full += Weather.At(h).Rain * (float)Math.Min(Step, to - h) * 0.15f;
        return full;
    }

    /// When in these hours the wind that runs ahead of a spell takes something light with it: with two spells out of three, and with the first of all.
    public static double? Gust(double from, double to)
    {
        for (int day = Math.Max(1, (int)(from / 24) - 1); day <= to / 24 + 1; day++)
        {
            var spell = Weather.Of(day);
            double at = spell.Start - 0.6;
            if (spell.Comes && day % 3 != 0 && at > from && at <= to) return at;
        }
        return null;
    }
}
