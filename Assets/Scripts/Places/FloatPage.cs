using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

/// The notebook's page of the float (FloatBook): for each way it has told of a fish, three small drawings and a line, the moment to strike marked; then one's own float with its bands and whose each is, and the full ones laid by.
public static class FloatPage
{
    const float Side = 100, Broad = 860;
    const int Left = 5; // of the entries

    public static void Draw(LastPage paper, VisualElement[] sheets, List<Catch> all, Func<Food, int> have)
    {
        var told = FloatBook.Told(all);
        paper.Write(sheets[0], Side, 50, Broad, "찌가 한 말", 76);
        foreach (var (line, i) in LastPage.Lines(told.Count > 0 ? "흔들리면 기다리고, 마지막 그림이면 챈다." : "찌로 물고기를 낚으면, 그때 찌가 어떻게 움직였는지 여기에 그려 둔다.", 48, Broad).Select((l, i) => (l, i)))
            paper.Write(sheets[0], Side, 148 + i * 54, Broad, line, 48);
        for (int i = 0; i < told.Count; i++) Entry(paper, sheets[i / Left], i < Left ? 225 + i * 238 : 50 + (i - Left) * 238, told[i].how, told[i].kinds);
        Own(paper, sheets[1], 50 + Mathf.Max(0, told.Count - Left) * 238 + (told.Count > Left ? 20 : 0), have);
    }

    static void Entry(LastPage paper, VisualElement page, float y, (FloatBook.Touch touch, FloatBook.Take take) how, List<string> kinds)
    {
        const float each = 150, high = 190;
        var frames = new List<string> { Stands(0) };
        if (how.touch != FloatBook.Touch.None) frames.Add(Touched(how.touch));
        frames.Add(Taken(how.take));
        for (int i = 0; i < frames.Count; i++)
        {
            string strokes = frames[i];
            LastPage.Box(page, Side - 20 + i * each, y, each, high).generateVisualContent += c => WorkbenchPage.Pen(c.painter2D, strokes, each, high, 1, 4);
        }
        paper.Write(page, Side - 20 + (frames.Count - 1) * each + 28, y + high - 42, 140, "챈다", 38);
        float x = Side + 3 * each + 10, down = y;
        foreach (var line in LastPage.Lines(string.Join(", ", kinds), 52, 1000 - x)) { paper.Write(page, x, down, 1000 - x, line, 52); down += 56; }
        foreach (var line in LastPage.Lines(Bound(FloatBook.Words(how) + "."), 46, 1000 - x)) { paper.Write(page, x, down, 1000 - x, line, 46); down += 50; }
    }

    // ---- the pen: fields of 100 by 100, the water at 60; what stands above it is the dome and the antenna, as from the bank

    static string F(FormattableString s) => s.ToString(CultureInfo.InvariantCulture);
    const string Water = "s 2 60 14 58 26 61 36 60;s 64 60 76 58 88 61 98 60";
    /// The float standing, `down` lower than at rest.
    static string Stands(float down) => Water + Floats(50, 60 + down, 60);
    static string Floats(float x, float at, float water)
    {
        float top = at - 46, dome = at - 14;
        string s = F($";l {x} {top} {x} {Mathf.Min(dome, water)};o {x} {top} 2.5 3");
        return dome < water ? s + F($";s {x - 13} {water} {x - 10} {(dome + water) / 2} {x} {dome} {x + 10} {(dome + water) / 2} {x + 13} {water};h 4 {x - 6} {water - 7} {x + 6} {water - 7} {x - 8} {water} {x + 8} {water}") : s;
    }

    static string Touched(FloatBook.Touch touch) => Stands(5) + touch switch
    {
        // Short strokes beside the tip, as many as it is touched often; rings on the water round it.
        FloatBook.Touch.Faint => ";s 62 30 65 34 62 38",
        FloatBook.Touch.Light => ";s 62 28 66 33 62 38;s 38 28 34 33 38 38",
        FloatBook.Touch.Shiver => ";s 60 22 64 25 60 28 64 31 60 34 64 37 60 40;s 40 22 36 25 40 28 36 31 40 34 36 37 40 40;s 28 68 50 72 72 68",
        FloatBook.Touch.Long => ";s 61 26 66 33 61 40;s 69 24 75 33 69 42;s 78 22 85 33 78 44;s 39 26 34 33 39 40;s 31 24 25 33 31 42;s 22 22 15 33 22 44;s 28 68 50 73 72 68;s 20 74 50 81 80 74",
        _ => ";s 61 26 66 33 61 40;s 69 24 75 33 69 42;s 39 26 34 33 39 40;s 31 24 25 33 31 42;s 28 68 50 73 72 68",
    };

    static string Taken(FloatBook.Take take) => take switch
    {
        // Risen and laid flat along the water, all of it to be seen, the pale belly to one side; an arrow up.
        FloatBook.Take.Lifts => "s 2 64 14 61 26 63 38 64;s 88 63 93 61 98 62;o 9 54 3 2.5;l 12 54 46 54;s 46 54 56 46 68 43 80 46 86 54 80 61 68 64 56 61 46 54;s 66 43 63 53 66 64;h 4 52 50 62 45 52 58 62 62;s 46 71 64 74 84 70;l 68 34 68 10;l 68 10 61 19;l 68 10 75 19",
        // The tip still out, a long soft arrow.
        FloatBook.Take.Slow => Stands(30) + ";s 74 20 78 32 73 44 76 54;l 76 54 68 46;l 76 54 82 45;s 30 68 50 72 70 68",
        // Nothing left but the rings.
        FloatBook.Take.Gone => "s 2 60 14 58 22 61;s 78 60 88 58 98 60;o 50 60 9 3;o 50 60 26 9;l 50 14 50 46;l 50 46 41 34;l 50 46 59 34;l 38 16 38 32;l 62 16 62 32",
        _ => "s 2 60 14 58 26 61;s 74 60 86 58 98 60;o 50 60 20 6;l 50 52 50 60;o 50 50 2.5 3;l 50 14 50 38;l 50 38 42 28;l 50 38 58 28",
    };

    // ---- one's own float

    static void Own(LastPage paper, VisualElement page, float y, Func<Food, int> have)
    {
        paper.Write(page, Side, y, Broad, "내 찌", 76);
        y += 110;
        void Say(string words) { foreach (var line in LastPage.Lines(words, 50, Broad)) { paper.Write(page, Side, y, Broad, line, 50); y += 56; } }
        if (Gear.Level(Gear.Thing.Float) == 0)
        {
            Say("깃대로 찌를 하나 만들면, 찌로 낚은 날마다 그 물고기의 띠를 두를 수 있다. " + Gear.Line(Gear.Thing.Float, have, Angler.Catches));
            return;
        }
        var on = FloatBook.Now;
        const float wide = 170, high = 500;
        Box(page, Side - 10, y, wide, high, on);
        if (on.Count == 0) paper.Write(page, Side + 210, y + 170, 620, "아직 띠가 없다. 찌로 낚은 날, 불가의 작업대에서 하나씩 두른다.", 50);
        for (int i = 0; i < on.Count; i++)
        {
            float at = y + high * Row(i) / 100, text = y + 10 + i * 100;
            string lead = F($"s 2 {(at - y) / high * 100} 40 {((at - y) * 0.6f + (text + 26 - y) * 0.4f) / high * 100} 98 {(text + 26 - y) / high * 100}");
            LastPage.Box(page, Side + 122, y, 84, high).generateVisualContent += c => WorkbenchPage.Pen(c.painter2D, lead, 84, high, 0.6f, 2.5f);
            foreach (var line in LastPage.Lines(Bound(FloatBook.Line(on[i])), 44, 690)) { paper.Write(page, Side + 215, text, 690, line, 44); text += 48; }
        }
        // The full ones, the last four, small under it.
        int laid = FloatBook.Floats - 1;
        y += high + 25;
        if (laid <= 0 || y > LastPage.High - 210) return;
        for (int k = 0; k < Mathf.Min(4, laid); k++)
        {
            int n = laid - 1 - k;
            Box(page, Side + k * 215, y, 48, 175, FloatBook.On(n));
            paper.Write(page, Side + k * 215 + 52, y + 60, 160, FloatBook.Days(n), 34);
        }
    }

    /// The last two words stay together.
    internal static string Bound(string s) { int i = s.LastIndexOf(' '); return s[..i] + "\u00a0" + s[(i + 1)..]; }

    static float Row(int band) => 49 + band * 7;

    /// The whole float upright, its belly larger than life so that the bands have room.
    static void Box(VisualElement page, float x, float y, float wide, float high, List<FloatBook.Band> on)
    {
        float thick = wide > 100 ? 5 : 2.5f;
        LastPage.Box(page, x, y, wide, high).generateVisualContent += c =>
        {
            WorkbenchPage.Pen(c.painter2D, "l 47 4 47 28;l 53 4 53 28;o 50 4 3.5 1.2;l 47 11 53 11;l 47 15 53 15;s 47 28 40 30 20 36 12 44 14 58 26 72 42 84 48 88;s 53 28 60 30 80 36 88 44 86 58 74 72 58 84 52 88;l 50 88 50 99;s 12 43 50 45.5 88 43;s 12 44 50 46.5 88 44;h 5 30 34 70 34 20 41 80 41", wide, high, 1, thick);
            for (int i = 0; i < on.Count; i++)
            {
                float at = Row(i), half = Mathf.Lerp(36, 17, Mathf.InverseLerp(49, 77, at));
                var pen = c.painter2D;
                pen.strokeColor = FloatBook.Brown(on[i]) ? new Color(0.42f, 0.2f, 0.06f) : new Color(0.05f, 0.05f, 0.06f);
                pen.lineWidth = high * 0.018f;
                pen.lineCap = LineCap.Butt;
                pen.BeginPath();
                pen.MoveTo(new Vector2((50 - half) / 100 * wide, at / 100 * high));
                pen.QuadraticCurveTo(new Vector2(wide / 2, (at + 3.5f) / 100 * high), new Vector2((50 + half) / 100 * wide, at / 100 * high));
                pen.Stroke();
            }
        };
    }
}
