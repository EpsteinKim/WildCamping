using System;
using System.Collections.Generic;
using UnityEngine;

/// Words and small marks on the screen, in pixels from the upper left, for OnGUI's repaint and for pictures of the editor checks alike: Begin, then draw, then End.
public static class Ink
{
    public enum Icon { Back, Diamond, Arrow, Tick, Ring, Cross, Dash }

    /// Set by the Guide, whose reference keeps the shader in the build. Without it words stand alone.
    public static Shader Paint;
    public static readonly Color White = new(1, 0.98f, 0.94f), Warm = new(1, 0.8f, 0.42f);
    static readonly Color Dark = new(0.004f, 0.003f, 0.002f); // so dark that it stays so where the screen takes it for light and not for paint: 0.03 came out grey, and was lost on stones at dusk

    class Words { public readonly List<UIVertex> corners = new(); public float wide; }

    static readonly Dictionary<(string, int), Words> known = new();
    static readonly Texture2D[] icons = new Texture2D[7];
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

    static Words Of(string text, int size)
    {
        if (known.TryGetValue((text, size), out var w)) return w;
        if (known.Count > 600) known.Clear();
        gen.Populate(text, new TextGenerationSettings
        {
            font = Hand, fontSize = size, lineSpacing = 1, scaleFactor = 1, color = Color.white, textAnchor = TextAnchor.MiddleLeft, generationExtents = new Vector2(4000, 200), pivot = new Vector2(0, 0.5f),
            horizontalOverflow = HorizontalWrapMode.Overflow, verticalOverflow = VerticalWrapMode.Overflow,
        });
        w = new Words();
        gen.GetVertices(w.corners);
        foreach (var c in w.corners) w.wide = Mathf.Max(w.wide, c.position.x);
        return known[(text, size)] = w;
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
        void Letters(Color c, float dx, float dy)
        {
            GL.Color(c);
            foreach (var v in w.corners) { GL.TexCoord2(v.uv0.x, v.uv0.y); GL.Vertex3(x + v.position.x + dx, y - v.position.y + dy, 0); }
        }
    }

    /// Soft dark behind a line of words `wide` and `high` whose middle is there.
    public static void Back(Vector2 middle, float wide, float high, float alpha)
    {
        if (alpha <= 0.01f || !Ready(Icon.Back)) return;
        float cap = high * 0.9f, x = middle.x - wide / 2, y = middle.y - high * 0.9f, tall = high * 1.8f;
        GL.Begin(GL.QUADS);
        GL.Color(new Color(Dark.r, Dark.g, Dark.b, Mathf.Min(1, alpha * 1.25f)));
        Part(x - cap, x, 0, 0.5f);
        Part(x, x + wide, 0.5f, 0.5f);
        Part(x + wide, x + wide + cap, 0.5f, 1);
        GL.End();
        void Part(float from, float to, float u0, float u1)
        {
            GL.TexCoord2(u0, 0); GL.Vertex3(from, y, 0);
            GL.TexCoord2(u1, 0); GL.Vertex3(to, y, 0);
            GL.TexCoord2(u1, 1); GL.Vertex3(to, y + tall, 0);
            GL.TexCoord2(u0, 1); GL.Vertex3(from, y + tall, 0);
        }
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
                    _ => 0,
                };
                float a = icon == Icon.Back ? Mathf.SmoothStep(1, 0, Mathf.InverseLerp(0.3f, 1, p.magnitude)) : Mathf.Clamp01(0.5f - far * n / 2);
                dots[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        look.SetPixels32(dots);
        look.Apply();
        return look;
    }

    static float Line(Vector2 p, Vector2 a, Vector2 b) => (p - a - (b - a) * Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude)).magnitude;
}
