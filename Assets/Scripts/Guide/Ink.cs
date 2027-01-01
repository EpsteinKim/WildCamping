using System;
using System.Collections.Generic;
using UnityEngine;

/// Words and small marks on the screen, in pixels from the upper left, for OnGUI's repaint and for pictures of the editor checks alike: Begin, then draw, then End.
public static class Ink
{
    public enum Icon { Back, Diamond, Arrow, Tick, Ring, Cross, Dash, Cap, Mouse, MouseL, MouseR, MouseW, MouseB }

    /// Set by the Guide, whose reference keeps the shader in the build. Without it words stand alone.
    public static Shader Paint;
    public static readonly Color White = new(1, 0.98f, 0.94f), Warm = new(1, 0.8f, 0.42f);
    static readonly Color Dark = new(0.004f, 0.003f, 0.002f); // so dark that it stays so where the screen takes it for light and not for paint: 0.03 came out grey, and was lost on stones at dusk

    /// How dark it is behind words that must be read (Back): 4.5 to 1 and more even before the sun.
    public const float Behind = 0.72f;

    class Words { public readonly List<UIVertex> corners = new(); public float wide; }

    static readonly Dictionary<(string, int, bool), Words> known = new();
    static readonly Texture2D[] icons = new Texture2D[13];
    static readonly TextGenerator gen = new();
    static Font font;
    static Material paint;
    static float edge;
    static bool srgb;

    static Font Hand
    {
        get
        {
            if (font) return font;
            font = Resources.Load<Font>("GowunBatang");
            Font.textureRebuilt += f => { if (f == font) known.Clear(); };
            return font;
        }
    }

    public static void Begin(float wide, float high)
    {
        edge = high / 720;
        srgb = GL.sRGBWrite;
        GL.sRGBWrite = false;
        GL.PushMatrix();
        GL.LoadPixelMatrix(0, wide, high, 0);
    }

    public static void End() { GL.PopMatrix(); GL.sRGBWrite = srgb; }

    static Words Of(string text, int size, bool bold = false)
    {
        if (known.TryGetValue((text, size, bold), out var w)) return w;
        if (known.Count > 600) known.Clear();
        gen.Populate(text, new TextGenerationSettings
        {
            font = Hand, fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, lineSpacing = 1, scaleFactor = 1, color = Color.white, textAnchor = TextAnchor.MiddleLeft, generationExtents = new Vector2(4000, 200), pivot = new Vector2(0, 0.5f),
            horizontalOverflow = HorizontalWrapMode.Overflow, verticalOverflow = VerticalWrapMode.Overflow,
        });
        w = new Words();
        gen.GetVertices(w.corners);
        foreach (var c in w.corners) w.wide = Mathf.Max(w.wide, c.position.x);
        return known[(text, size, bold)] = w;
    }

    public static float Wide(string text, float size) => Of(text, (int)size).wide;

    /// `at` is the middle of the line's height; `side` 0 begins there, 0.5 is centred on it, 1 ends there.
    public static void Text(string text, Vector2 at, float size, Color colour, float side = 0)
    {
        if (colour.a <= 0.01f || string.IsNullOrEmpty(text)) return;
        var w = Of(text, (int)size);
        float x = Mathf.Round(at.x - w.wide * side), y = Mathf.Round(at.y);
        Hand.material.SetPass(0);
        GL.Begin(GL.QUADS);
        Letters(new Color(Dark.r, Dark.g, Dark.b, colour.a * 0.5f), edge, edge);
        Letters(new Color(Dark.r, Dark.g, Dark.b, colour.a * 0.5f), -edge * 0.7f, edge * 0.4f);
        Letters(colour, 0, 0);
        GL.End();
        void Letters(Color c, float dx, float dy) => Ink.Letters(w, x + dx, y + dy, c);
    }

    static void Letters(Words w, float x, float y, Color c)
    {
        GL.Color(c);
        foreach (var v in w.corners) { GL.TexCoord2(v.uv0.x, v.uv0.y); GL.Vertex3(x + v.position.x, y - v.position.y, 0); }
    }

    /// A key's name on its light cap: bold, and without the dark rim of Text, which smeared dark letters to grey; twice, for strokes thinner than a pixel.
    static void Name(string text, Vector2 middle, float size, float alpha)
    {
        var w = Of(text, (int)size, true);
        float x = Mathf.Round(middle.x - w.wide / 2), y = Mathf.Round(middle.y);
        Hand.material.SetPass(0);
        GL.Begin(GL.QUADS);
        for (int i = 0; i < 2; i++) Letters(w, x, y, new Color(Dark.r, Dark.g, Dark.b, alpha));
        GL.End();
    }
    const float Named = 0.95f; // the letters on a cap to those beside it

    /// A piece of a line: words, a key's name, or the picture of a mouse; and the room before it.
    struct Run { public string words; public Icon icon; public float gap; }
    static readonly Dictionary<string, Run[]> lines = new();

    static Run[] Runs(string signs)
    {
        if (lines.TryGetValue(signs, out var known)) return known;
        if (lines.Count > 300) lines.Clear();
        var all = new List<Run>();
        float gap = 0;
        // Room on both sides of a sign, and for every space of the text.
        void Add(string words, Icon icon) { all.Add(new Run { words = words, icon = icon, gap = gap }); gap = icon >= Icon.Mouse ? 0.32f : 0.18f; }
        for (int i = 0; i < signs.Length;)
        {
            if (signs[i] == PadMap.Cap) { int end = signs.IndexOf(PadMap.Uncap, i); Add(signs[(i + 1)..end], Icon.Cap); i = end + 1; continue; }
            if (signs[i] == PadMap.Mouse) { Add(null, signs[i + 1] switch { 'L' => Icon.MouseL, 'R' => Icon.MouseR, 'W' => Icon.MouseW, 'B' => Icon.MouseB, _ => Icon.Mouse }); i += 2; continue; }
            int to = signs.IndexOfAny(Signs, i);
            if (to < 0) to = signs.Length;
            string piece = signs[i..to], words = piece.Trim(' ');
            i = to;
            gap += 0.27f * (piece.Length - piece.TrimStart(' ').Length);
            if (words == "") continue;
            Add(words, Icon.Back);
            gap = 0.12f + 0.27f * (piece.Length - piece.TrimEnd(' ').Length);
        }
        return lines[signs] = all.ToArray();
    }
    static readonly char[] Signs = { PadMap.Cap, PadMap.Mouse };

    static float Wide(in Run r, float size) => r.icon switch { Icon.Back => Wide(r.words, size), Icon.Cap => Mathf.Max(size * 1.25f, Of(r.words, (int)(size * Named), true).wide + size * 0.6f), _ => size };

    /// How wide words from Controls.Signs come out.
    public static float LineWide(string signs, float size)
    {
        float wide = 0;
        foreach (var r in Runs(signs)) wide += (wide > 0 ? r.gap * size : 0) + Wide(r, size);
        return wide;
    }

    /// Words from Controls.Signs: as Text, with the keys drawn as keys and the mouse as a mouse whose button is lit.
    public static void Line(string signs, Vector2 at, float size, Color colour, float side = 0)
    {
        if (colour.a <= 0.01f || string.IsNullOrEmpty(signs)) return;
        float x = at.x - LineWide(signs, size) * side, start = x;
        foreach (var r in Runs(signs))
        {
            if (x > start) x += r.gap * size;
            float w = Wide(r, size);
            if (r.icon == Icon.Back) Text(r.words, new Vector2(x, at.y), size, colour);
            else if (r.icon == Icon.Cap)
            {
                if (Ready(Icon.Cap)) Stretch(x, w, at.y, size * 1.25f, colour);
                Name(r.words, new Vector2(x + w / 2, at.y), size * Named, colour.a);
            }
            else Mark(r.icon, new Vector2(x + w / 2, at.y), size * 1.35f, colour);
            x += w;
        }
    }

    /// A round-ended picture drawn long: its halves at the ends, its middle between them.
    static void Stretch(float x, float wide, float y, float tall, Color colour)
    {
        GL.Begin(GL.QUADS);
        GL.Color(colour);
        Piece(x, x + tall / 2, 0, 0.5f);
        Piece(x + tall / 2, x + wide - tall / 2, 0.5f, 0.5f);
        Piece(x + wide - tall / 2, x + wide, 0.5f, 1);
        GL.End();
        void Piece(float from, float to, float u0, float u1)
        {
            GL.TexCoord2(u0, 0); GL.Vertex3(from, y - tall / 2, 0);
            GL.TexCoord2(u1, 0); GL.Vertex3(to, y - tall / 2, 0);
            GL.TexCoord2(u1, 1); GL.Vertex3(to, y + tall / 2, 0);
            GL.TexCoord2(u0, 1); GL.Vertex3(from, y + tall / 2, 0);
        }
    }

    /// Soft dark behind a line of words `wide` and `high` whose middle is there.
    public static void Back(Vector2 middle, float wide, float high, float alpha)
    {
        if (alpha <= 0.01f || !Ready(Icon.Back)) return;
        float tall = high * 1.8f;
        Stretch(middle.x - wide / 2 - tall / 2, wide + tall, middle.y, tall, new Color(Dark.r, Dark.g, Dark.b, Mathf.Min(1, alpha * 1.25f)));
    }

    /// `turn` in degrees, clockwise.
    public static void Mark(Icon icon, Vector2 middle, float size, Color colour, float turn = 0)
    {
        if (colour.a <= 0.01f || !Ready(icon)) return;
        GL.Begin(GL.QUADS);
        Square(size * 0.5f + edge * 1.6f, new Color(Dark.r, Dark.g, Dark.b, colour.a * 0.55f));
        Square(size * 0.5f, colour);
        GL.End();
        void Square(float half, Color c)
        {
            GL.Color(c);
            var way = Quaternion.Euler(0, 0, turn);
            for (int i = 0; i < 4; i++)
            {
                float u = i is 1 or 2 ? 1 : 0, v = i > 1 ? 1 : 0;
                var p = way * new Vector3((u - 0.5f) * 2 * half, (v - 0.5f) * 2 * half);
                GL.TexCoord2(u, 1 - v);
                GL.Vertex3(middle.x + p.x, middle.y + p.y, 0);
            }
        }
    }

    /// A line through the points, whole or in pieces `piece` long with as much between them.
    public static void Stroke(IReadOnlyList<Vector2> points, float thick, Color colour, float piece = 0)
    {
        if (colour.a <= 0.01f || points.Count < 2 || !Ready(Icon.Dash)) return;
        GL.Begin(GL.QUADS);
        Whole(thick + edge * 2, new Color(Dark.r, Dark.g, Dark.b, colour.a * 0.6f));
        Whole(thick, colour);
        GL.End();
        void Whole(float w, Color c)
        {
            GL.Color(c);
            float gone = 0;
            for (int i = 1; i < points.Count; i++)
            {
                var (from, way) = (points[i - 1], points[i] - points[i - 1]);
                float far = way.magnitude;
                if (far < 0.01f) continue;
                way /= far;
                var side = new Vector2(-way.y, way.x) * w;
                for (float a = 0; a < far;)
                {
                    float into = piece > 0 ? Mathf.Repeat(gone + a, piece * 2) : 0, b = piece > 0 ? Mathf.Min(far, a + Mathf.Max((into < piece ? piece : piece * 2) - into, 0.1f)) : far;
                    if (into < piece || piece <= 0)
                    {
                        // Across the middle of the picture of a dash, whose rim is soft.
                        Vector2 p = from + way * a, q = from + way * b;
                        Corner(p - side, 0.34f); Corner(p + side, 0.66f); Corner(q + side, 0.66f); Corner(q - side, 0.34f);
                    }
                    a = b;
                }
                gone += far;
            }
        }
        void Corner(Vector2 p, float u) { GL.TexCoord2(u, 0.5f); GL.Vertex3(p.x, p.y, 0); }
    }

    static bool Ready(Icon icon)
    {
        if (!paint) { if (!Paint) return false; paint = new Material(Paint) { hideFlags = HideFlags.DontSave }; }
        paint.mainTexture = Picture(icon);
        return paint.SetPass(0);
    }

    /// The mark as a picture, white with its shape in the alpha; up is up.
    public static Texture2D Picture(Icon icon)
    {
        ref var look = ref icons[(int)icon];
        if (look) return look;
        const int n = 64;
        look = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        var dots = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                var p = new Vector2((x + 0.5f) / n * 2 - 1, (y + 0.5f) / n * 2 - 1);
                // How far outside the shape, in halves of the picture.
                float far = icon switch
                {
                    Icon.Diamond => (Mathf.Abs(p.x) + Mathf.Abs(p.y) - 0.86f) * 0.7f,
                    Icon.Arrow => Mathf.Max(-p.y - 0.62f + Mathf.Max(0, 0.42f - Mathf.Abs(p.x) * 0.9f), Mathf.Abs(p.x) * 0.87f + (p.y - 0.85f) * 0.45f),
                    Icon.Tick => Mathf.Min(Line(p, new(-0.7f, 0), new(-0.2f, -0.55f)), Line(p, new(-0.2f, -0.55f), new(0.75f, 0.6f))) - 0.13f,
                    Icon.Ring => Mathf.Abs(p.magnitude - 0.74f) - 0.12f,
                    Icon.Cross => Mathf.Min(Line(p, new(-0.6f, -0.6f), new(0.6f, 0.6f)), Line(p, new(-0.6f, 0.6f), new(0.6f, -0.6f))) - 0.14f,
                    Icon.Dash => Line(p, new(0, -0.6f), new(0, 0.6f)) - 0.16f,
                    Icon.Cap => Box(p, new(0.98f, 0.98f), 0.36f),
                    >= Icon.Mouse => Rat(p, icon is Icon.MouseL or Icon.MouseB, icon is Icon.MouseR or Icon.MouseB, icon == Icon.MouseW),
                    _ => 0,
                };
                float a = icon == Icon.Back ? Mathf.SmoothStep(1, 0, Mathf.InverseLerp(0.3f, 1, p.magnitude)) : Mathf.Clamp01(0.5f - far * n / 2);
                dots[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        look.SetPixels32(dots);
        look.Apply();
        return look;
    }

    static float Box(Vector2 p, Vector2 half, float round)
    {
        var out_ = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - half + new Vector2(round, round);
        return Vector2.Max(out_, Vector2.zero).magnitude + Mathf.Min(0, Mathf.Max(out_.x, out_.y)) - round;
    }

    /// A mouse from above: its rim, the seam under the buttons, the wheel, and what is pressed filled in.
    static float Rat(Vector2 p, bool left, bool right, bool wheel)
    {
        float body = Box(p, new(0.62f, 0.94f), 0.58f), wheelAt = Line(p, new(0, 0.42f), new(0, 0.62f)) - (wheel ? 0.17f : 0.07f);
        float far = Mathf.Min(Mathf.Abs(body + 0.06f) - 0.06f, Mathf.Max(body, Mathf.Abs(p.y - 0.12f) - 0.05f), wheelAt);
        float lit = Mathf.Max(body + 0.1f, 0.12f - p.y, 0.09f - Mathf.Abs(p.x));
        return p.x < 0 && left || p.x >= 0 && right ? Mathf.Min(far, lit) : far;
    }

    static float Line(Vector2 p, Vector2 a, Vector2 b) => (p - a - (b - a) * Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude)).magnitude;
}
