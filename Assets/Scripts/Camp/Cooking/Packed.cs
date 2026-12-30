using System;
using UnityEngine;

/// A picture drawn in the game packed as DXT1 with all its smaller sizes, an eighth of the memory. Texture2D.Compress does it on the main thread and holds the frame up; this is run beside it (PrintLine).
public static class Packed
{
    /// Rows from the bottom, both sides multiples of four; what LoadRawTextureData takes.
    public static byte[] Dxt1(Color32[] from, int wide, int high)
    {
        int size = 0;
        for (int w = wide, h = high; ; (w, h) = (Math.Max(1, w / 2), Math.Max(1, h / 2))) { size += (w + 3) / 4 * ((h + 3) / 4) * 8; if (w == 1 && h == 1) break; }
        var to = new byte[size];
        var block = new Color32[16];
        for (int at = 0; ;)
        {
            for (int y = 0; y < high; y += 4)
                for (int x = 0; x < wide; x += 4, at += 8)
                {
                    for (int i = 0; i < 16; i++) block[i] = from[Math.Min(y + i / 4, high - 1) * wide + Math.Min(x + i % 4, wide - 1)];
                    Block(block, to, at);
                }
            if (wide == 1 && high == 1) return to;
            int w = Math.Max(1, wide / 2), h = Math.Max(1, high / 2);
            var half = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int l = Math.Min(2 * x, wide - 1), r = Math.Min(2 * x + 1, wide - 1), b = Math.Min(2 * y, high - 1) * wide, t = Math.Min(2 * y + 1, high - 1) * wide;
                    Color32 p = from[b + l], q = from[b + r], u = from[t + l], v = from[t + r];
                    half[y * w + x] = new((byte)((p.r + q.r + u.r + v.r + 2) / 4), (byte)((p.g + q.g + u.g + v.g + 2) / 4), (byte)((p.b + q.b + u.b + v.b + 2) / 4), 255);
                }
            (from, wide, high) = (half, w, h);
        }
    }

    static int Light(Color32 c) => 2 * c.r + 5 * c.g + c.b;
    static int Short(Color32 c) => (c.r * 31 + 127) / 255 << 11 | (c.g * 63 + 127) / 255 << 5 | (c.b * 31 + 127) / 255;
    static (int r, int g, int b) Long(int c) => ((c >> 11) * 255 / 31, (c >> 5 & 63) * 255 / 63, (c & 31) * 255 / 31);

    /// shortcut: its lightest and darkest texel are the ends, enough for ink on cloth where all colours lie on one line; for photographs fit the ends.
    static void Block(Color32[] of, byte[] to, int at)
    {
        Color32 light = of[0], dark = of[0];
        foreach (var c in of) { if (Light(c) > Light(light)) light = c; if (Light(c) < Light(dark)) dark = c; }
        int a = Short(light), b = Short(dark);
        if (a < b) (a, b) = (b, a);
        uint picks = 0;
        if (a != b) // the larger first: four steps, none clear
        {
            var (p, q) = (Long(a), Long(b));
            int x = p.r - q.r, y = p.g - q.g, z = p.b - q.b, far = x * x + y * y + z * z;
            for (int i = 0; i < 16; i++)
            {
                int step = Math.Clamp((3 * ((of[i].r - q.r) * x + (of[i].g - q.g) * y + (of[i].b - q.b) * z) + far / 2) / far, 0, 3);
                picks |= (step switch { 3 => 0u, 2 => 2u, 1 => 3u, _ => 1u }) << 2 * i;
            }
        }
        (to[at], to[at + 1], to[at + 2], to[at + 3]) = ((byte)a, (byte)(a >> 8), (byte)b, (byte)(b >> 8));
        for (int i = 0; i < 4; i++) to[at + 4 + i] = (byte)(picks >> 8 * i);
    }
}
