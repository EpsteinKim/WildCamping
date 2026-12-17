using System;
using UnityEngine;

/// A soft pencil on a sheet of ink values, 0 bare paper to 255 black, rows from the bottom up.
public class Pencil
{
    public readonly int Wide, High;
    public readonly byte[] Sheet;
    static float[] grain;

    public Pencil(int wide, int high) => (Wide, High, Sheet) = (wide, high, new byte[wide * high]);

    /// One pull of the pencil, pressed harder at the start by `taper` (1 ends in nothing).
    public void Line(Vector2 a, Vector2 b, float thick, float dark, float taper = 0)
    {
        grain ??= Tooth();
        float r = thick / 2 + 1;
        int x0 = Mathf.Max(0, (int)(Mathf.Min(a.x, b.x) - r)), x1 = Mathf.Min(Wide - 1, (int)(Mathf.Max(a.x, b.x) + r) + 1);
        int y0 = Mathf.Max(0, (int)(Mathf.Min(a.y, b.y) - r)), y1 = Mathf.Min(High - 1, (int)(Mathf.Max(a.y, b.y) + r) + 1);
        float dx = b.x - a.x, dy = b.y - a.y, length = Mathf.Max(dx * dx + dy * dy, 1e-6f);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float t = Mathf.Clamp01(((x - a.x) * dx + (y - a.y) * dy) / length), ox = x - a.x - dx * t, oy = y - a.y - dy * t;
                float press = 1 - taper * t, cover = thick * (0.5f + 0.5f * press) / 2 + 0.5f - Mathf.Sqrt(ox * ox + oy * oy);
                if (cover <= 0) continue;
                float ink = Mathf.Min(cover, 1) * dark * press * grain[(y & 127) * 128 + (x & 127)];
                ref byte was = ref Sheet[y * Wide + x];
                was = (byte)(255 - (255 - was) * (1 - ink));
            }
    }

    /// A drawing in words: points "x,y" in order, strokes parted by ";", y upwards.
    public void Draw(string strokes, Vector2 at, float dark, float scale = 1)
    {
        int n = 0;
        foreach (var stroke in strokes.Split(';'))
        {
            Vector2? last = null;
            foreach (var point in stroke.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var c = point.Split(',');
                static float Number(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
                // Never quite where it was meant to go.
                var p = at + new Vector2(Number(c[0]) + Roll(++n, 1) - 0.5f, Number(c[1]) + Roll(n, 2) - 0.5f) * scale;
                if (last is { } from) { Line(from, p, 2.1f, dark); Line(from + Vector2.one * 0.8f, p + new Vector2(-0.6f, 0.5f), 1.2f, dark * 0.5f); }
                last = p;
            }
        }
    }

    /// Goes over a patch with the eraser, softly at its rim, so that what comes there can be read.
    public void Rub(Rect patch, float left)
    {
        const float soft = 12;
        for (int y = Mathf.Max(0, (int)(patch.yMin - soft)); y < Mathf.Min(High, patch.yMax + soft); y++)
            for (int x = Mathf.Max(0, (int)(patch.xMin - soft)); x < Mathf.Min(Wide, patch.xMax + soft); x++)
            {
                float ox = Mathf.Max(0, patch.xMin - x, x - patch.xMax), oy = Mathf.Max(0, patch.yMin - y, y - patch.yMax);
                float k = Mathf.Clamp01(1 - Mathf.Sqrt(ox * ox + oy * oy) / soft);
                ref byte ink = ref Sheet[y * Wide + x];
                ink = (byte)(ink * Mathf.Lerp(1, left, k));
            }
    }

    /// The same number for the same two, 0 to 1.
    public static float Roll(int n, int what)
    {
        unchecked
        {
            uint h = (uint)n * 0x9E3779B1u ^ (uint)what * 0x85EBCA77u;
            h = (h ^ h >> 15) * 0x2C1B3C6Du;
            h = (h ^ h >> 12) * 0x297A2D39u;
            return ((h ^ h >> 15) >> 8) / 16777216f;
        }
    }

    static float[] Tooth()
    {
        var t = new float[128 * 128];
        for (int i = 0; i < t.Length; i++) t[i] = Mathf.Lerp(0.55f, 1, Roll(i, 3));
        return t;
    }
}
