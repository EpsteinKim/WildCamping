using System;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

/// The bench's sheet: on the left what can be made of one kind, on the right the one picked out, with its drawing, what it brings, and what it takes of what one has.
public static class WorkbenchPage
{
    const float Side = 100, Broad = 860;
    static readonly Color Ink = new(0.04f, 0.04f, 0.08f);

    public static void Draw(LastPage paper, VisualElement root, Recipes.Board board, Func<Food, int> have)
    {
        var (left, right) = (paper.Sheet(root, 0, true), paper.Sheet(root, LastPage.Wide, false));
        Head(paper, left, "작업대", Recipes.Groups, (int)board.group);
        for (int i = 0; i < board.rows.Count; i++)
        {
            var (r, y) = (board.rows[i], 280 + i * Mathf.Min(108, 800f / Mathf.Max(1, board.rows.Count - 1))); // the last one above the thumb
            var row = LastPage.Box(left, 0, y, LastPage.Wide, 90);
            if (!r.learnt || r.Finished) row.style.opacity = r.learnt ? 0.9f : 0.8f;
            if (i == board.at) LastPage.Box(left, Side - 34, y + 12, 11, 62).style.backgroundColor = Ink;
            paper.Write(row, Side, 0, 560, r.name, 68);
            Steps(row, 650 - Mathf.Max(0, r.most - 4) * 40, 30, r.level, r.most); // more than four grow to the left, clear of the word
            if (r.can) paper.Write(row, 820, 10, 200, "지금", 54);
        }
        if (board.note != null) paper.Write(left, Side + 110, 1210, Broad - 90, board.note, 48); // clear of the thumb
        Keys(paper, left, Side + 110, 1290, "휠  고르기     F  갈래     " + Closes("N"), 64);
        if (board.Picked is not { } it) return;
        LastPage.Box(right, 330, 40, 374, 340).generateVisualContent += c => Sketch(c.painter2D, it.key, 374, 340, it.learnt ? 1 : 0.8f);
        paper.Write(right, Side, 390, 640, it.name, 88);
        Steps(right, 750, 440, it.level, it.most);
        // As large as the paper allows: twice what it was, but for the few things that take four sorts.
        var said = new List<string>();
        void Say(string words) { if (words != "") said.Add(Controls.Words(words)); }
        string does = null;
        Tell();
        int size = 84;
        while (size > 52 && said.Sum(s => LastPage.Height(s, size, Broad) + 8) > (does != null ? 660 : 800)) size -= 4;
        float down = 520;
        foreach (var words in said) down += paper.Write(right, Side, down, Broad, words, size) + 8;
        if (does != null) Keys(paper, right, Side, Mathf.Min(down + 20, 1230), $"E  {(it.can ? "지금 " : "")}{does}", 84);

        void Tell()
        {
            if (!it.learnt) { Say("아직 모른다. " + it.hint + "."); return; }
            if (it.gain != "") Say((it.most > 0 && !it.Finished ? "만들면: " : "") + it.gain + ".");
            if (it.Finished) return;
            foreach (var need in it.needs.GroupBy(f => f))
            {
                int own = Mathf.Min(have(need.Key), need.Count());
                Say($"{Pouch.Name(need.Key)} {own}/{need.Count()}" + (own < need.Count() ? "   " + Lies(need.Key) : ""));
            }
            if (it.way == Recipes.Way.Stuff && it.needs.Length == 0 && it.can) Say("모닥불 속의 식은 재에서 골라낸다.");
            if (!it.can && it.hint != "" && it.lacks == null) Say(it.hint + ".");
            does = Workbench.Does(it);
        }
    }

    /// The title and the names of the parts, the open one underlined.
    static void Head(LastPage paper, VisualElement left, string title, string[] names, int at)
    {
        paper.Write(left, Side, 50, Broad, title, 76);
        float x = Side;
        int size = Fit(paper, string.Concat(names), 64, Broad + 20 - 60 * (names.Length - 1)); // as large as the list, where they all fit
        for (int g = 0; g < names.Length; g++)
        {
            string name = names[g];
            bool here = g == at;
            float wide = Inked(paper.hand, name, size);
            var tab = LastPage.Box(left, x, 218 - size, wide + 20, size * 1.3f);
            if (!here) tab.style.opacity = 0.85f;
            paper.Write(tab, 0, 0, 600, name, size);
            if (here) LastPage.Box(left, x, 244, wide, 6).style.backgroundColor = Ink;
            x += wide + 60;
        }
    }

    /// What one has (Belongings): on the left a part of it, on the right the one picked out.
    public static void Draw(LastPage paper, VisualElement root, Belongings all)
    {
        const int Shown = 9; // rows; more roll by with the choice
        var (left, right) = (paper.Sheet(root, 0, true), paper.Sheet(root, LastPage.Wide, false));
        Head(paper, left, "가진 것", Belongings.Groups, (int)all.At);
        int from = Mathf.Clamp(all.Row - Shown / 2, 0, Mathf.Max(0, all.Rows.Count - Shown));
        for (int i = from; i < Mathf.Min(all.Rows.Count, from + Shown); i++)
        {
            var (it, y) = (all.Rows[i], 280 + (i - from) * 100);
            if (i == all.Row) LastPage.Box(left, Side - 34, y + 12, 11, 62).style.backgroundColor = Ink;
            LastPage.Box(left, Side, y + 4, 84, 78).generateVisualContent += c => Sketch(c.painter2D, it.key, 84, 78, 1, 2.5f);
            paper.Write(left, Side + 110, y, 560, it.name, LastPage.Long(it.name, 64) > 520 ? 46 : 64);
            if (it.most > 0) Steps(left, 800 - Mathf.Max(0, it.most - 4) * 40, y + 30, it.level, it.most); else paper.Write(left, 800, y + 4, 200, it.many, 58);
        }
        if (from > 0) paper.Write(left, 940, 236, 60, "↑", 44);
        if (from + Shown < all.Rows.Count) paper.Write(left, 940, 1160, 60, "↓", 44);
        if (all.Rows.Count == 0) paper.Write(left, Side, 300, Broad, all.At == Belongings.Group.Pouch ? "비어 있다. 숲과 물가에서 주운 것이 여기에 담긴다." : all.At == Belongings.Group.Gear ? "아직 손본 것이 없다. 불가의 작업대에서 만든다." : "아직 모아 둔 것이 없다.", 64);
        paper.Write(left, Side + 110, 1196, 1200, all.Note, Fit(paper, all.Note, 60, Broad - 110)); // clear of the thumb
        Keys(paper, left, Side + 110, 1290, "휠  고르기     F  갈래     " + Closes("I"), 64);
        if (all.Picked is not { } one) return;
        LastPage.Box(right, 330, 40, 374, 340).generateVisualContent += c => Sketch(c.painter2D, one.key, 374, 340, 1);
        paper.Write(right, Side, 390, Broad, one.name + (one.many == "" ? "" : $" ({one.many})"), LastPage.Long(one.name + one.many, 88) > 800 ? 64 : 88);
        string says = Controls.Words(one.says);
        int size = 76;
        while (size > 48 && LastPage.Height(says, size, Broad) > 600) size -= 4;
        float down = 540 + paper.Write(right, Side, 540, Broad, says, size);
        if (one.does != null) Keys(paper, right, Side, Mathf.Min(down + 30, 1230), "E  " + one.does, 76);
    }

    /// How wide the font itself sets it: LastPage.Long only guesses, by a third too much for Korean.
    static float Inked(Font font, string words, int size)
    {
        font.RequestCharactersInTexture(words, size);
        float wide = 0;
        foreach (char c in words) if (font.GetCharacterInfo(c, out var sign, size)) wide += sign.advance;
        return wide;
    }

    /// The size at which the words take no more than so much of the line, at most `size`.
    static int Fit(LastPage paper, string words, int size, float wide) => Mathf.Min(size, (int)(size * wide / Mathf.Max(1, Inked(paper.hand, words, size))));

    /// On the pad the button of Tab closes both sheets too, and its name is one letter where those of N and I take half the line.
    static string Closes(string key) => (Controls.PadLast ? "Tab" : key) + "  덮기";

    /// One line with the keys, as large as the sheet has room for, at most `size`.
    static void Keys(LastPage paper, VisualElement on, float x, float y, string text, int size)
    {
        var line = LastPage.Box(on, 0, 0, LastPage.Wide, LastPage.High);
        float wide = Line(paper, line, x, y, text, size) - x, room = Side + Broad - x;
        if (wide <= room) return;
        line.Clear();
        Line(paper, line, x, y, text, (int)(size * room / wide));
    }

    /// The keys drawn as they are on the screen (Ink.Line): a letter in its cap, the mouse with its button dark. Where it ends.
    static float Line(LastPage paper, VisualElement on, float x, float y, string text, int size)
    {
        string signs = Controls.Signs(text);
        VisualElement Framed(float wide, float high, float round)
        {
            var box = LastPage.Box(on, x, y + size * 0.6f - high / 2, wide, high);
            (box.style.borderLeftWidth, box.style.borderRightWidth, box.style.borderTopWidth, box.style.borderBottomWidth) = (4, 4, 4, 4);
            (box.style.borderLeftColor, box.style.borderRightColor, box.style.borderTopColor, box.style.borderBottomColor) = (Ink, Ink, Ink, Ink);
            (box.style.borderTopLeftRadius, box.style.borderTopRightRadius, box.style.borderBottomLeftRadius, box.style.borderBottomRightRadius) = (round, round, round, round);
            return box;
        }
        for (int i = 0; i < signs.Length;)
        {
            if (signs[i] == PadMap.Cap)
            {
                int end = signs.IndexOf(PadMap.Uncap, i);
                string name = signs[(i + 1)..end];
                float broad = Inked(paper.hand, name, size), wide = Mathf.Max(size * 1.1f, broad + size * 0.5f);
                Framed(wide, size * 1.15f, size * 0.22f);
                paper.Write(on, x + (wide - broad) / 2, y, 600, name, size);
                (x, i) = (x + wide + size * 0.12f, end + 1);
            }
            else if (signs[i] == PadMap.Mouse)
            {
                float wide = size * 0.8f, high = size * 1.15f;
                var body = Framed(wide, high, wide * 0.45f);
                char part = signs[i + 1];
                void Dark(float at, float broad, float tall) => LastPage.Box(body, at, 4, broad, tall).style.backgroundColor = Ink;
                if (part is 'L' or 'B') Dark(4, wide / 2 - 10, high * 0.38f);
                if (part is 'R' or 'B') Dark(wide / 2 - 2, wide / 2 - 10, high * 0.38f);
                if (part == 'W') Dark(wide / 2 - 9, 10, high * 0.32f);
                (x, i) = (x + wide + size * 0.12f, i + 2);
                // The picture says which button: its name after it would only make the line long.
                int word = signs.IndexOf("  ", i);
                if (word > 0) i = word;
            }
            else
            {
                int to = signs.IndexOfAny(new[] { PadMap.Cap, PadMap.Mouse }, i);
                string piece = signs[i..(to < 0 ? signs.Length : to)], words = piece.Trim();
                x += (piece.Length - piece.TrimStart().Length) * size * 0.16f;
                if (words != "") { paper.Write(on, x, y, 900, words, size); x += Inked(paper.hand, words, size); }
                x += (piece.Length - piece.TrimEnd().Length) * size * 0.16f;
                i += piece.Length;
            }
        }
        return x;
    }

    static string Lies(Food f) => f switch { Food.Scrap => "챙긴 물고기에서", Food.Feather => "물가에서", Food.Hair => "숲의 낮은 가지에서", Food.Resin => "길가 가문비 줄기에서", >= Food.Tar => "상인에게서", >= Food.Cord => "작업대에서", _ => "숲 바닥에서" };

    static void Steps(VisualElement on, float x, float y, int level, int most)
    {
        for (int k = 0; k < most; k++)
        {
            var mark = LastPage.Box(on, x + k * 40, y, 26, 26);
            (mark.style.borderLeftWidth, mark.style.borderRightWidth, mark.style.borderTopWidth, mark.style.borderBottomWidth) = (4, 4, 4, 4);
            (mark.style.borderLeftColor, mark.style.borderRightColor, mark.style.borderTopColor, mark.style.borderBottomColor) = (Ink, Ink, Ink, Ink);
            if (k < level) mark.style.backgroundColor = Ink;
        }
    }

    public static bool Drawn(string key) => drawings.ContainsKey(key);

    /// Pen drawings on a field of 100 by 100, x to the right and y down. Strokes parted by ; each a letter and numbers:
    /// s a soft line through points, l a straight one, o a round (x y, half its width and height), h so many short lines (first number) between the edge x y x y and the edge x y x y.
    static readonly Dictionary<string, string> drawings = new()
    {
        ["Line"] = "o 50 26 26 8;o 50 74 26 8;l 24 26 24 32 32 36 32 66 24 70 24 74;l 76 26 76 32 68 36 68 66 76 70 76 74;h 9 32 38 32 65 68 38 68 65;o 50 26 7 2.5;s 68 58 80 64 84 78 94 84 98 78",
        ["Reel"] = "o 50 44 24 24;o 50 44 18 18;o 50 44 5 5;l 50 20 50 10;s 28 9 50 5 72 9;l 50 44 74 74;l 47 47 70 77;o 75 79 8 5;s 26 44 14 40 8 26 4 8;h 6 38 34 34 50 62 34 66 50",
        ["Grip"] = "l 4 82 58 44;l 10 92 64 54;s 4 82 2 90 10 92;h 14 14 75 50 50 20 85 56 60;l 58 44 98 12;l 64 54 98 14;o 58 72 11 11;o 58 72 4 4;l 58 61 58 55;l 58 72 72 84;o 74 86 4 3",
        ["Float"] = "l 50 4 50 26;s 50 26 60 36 61 50 56 66 50 76 44 66 39 50 40 36 50 26;l 50 76 50 90;s 39 48 50 52 61 48;s 40 40 50 44 60 40;s 50 90 44 95 50 99;s 4 62 14 59 24 62 34 59;s 66 59 76 62 86 59 96 62",
        ["Rest"] = "l 50 98 50 48;l 54 98 54 48;s 50 48 40 36 34 16;s 54 48 64 36 70 16;s 52 44 46 34 40 14;s 52 44 58 34 64 14;l 2 46 98 24;l 2 50 98 26;s 30 98 42 94 60 95 76 98;h 3 50 60 50 86 54 62 54 88",
        ["Loops"] = "s 6 30 50 26 94 30;s 6 46 50 42 94 46;l 6 30 6 46;l 94 30 94 46;s 18 45 14 62 24 64 26 44;s 44 43 40 60 50 62 52 42;s 70 44 66 61 76 63 78 45;s 22 60 22 82 14 88 10 78;s 47 58 47 80 39 86 35 76;s 73 59 73 81 65 87 61 77",
        ["Cloth"] = "s 10 26 34 18 62 24 88 18;s 88 18 92 44 86 66 92 84;s 92 84 62 80 36 88 12 82;s 12 82 8 60 14 44 10 26;l 66 23 68 80;h 10 64 24 66 80 70 24 72 80;s 26 46 34 40 40 48;s 34 62 42 58 48 66",
        ["Lantern"] = "s 32 30 28 6 72 6 68 30;l 38 24 62 24 66 32 34 32 38 24;s 36 32 28 50 36 70;s 64 32 72 50 64 70;l 30 70 70 70 74 90 26 90 30 70;s 50 66 42 56 50 42 58 56 50 66;l 30 32 26 72;l 70 32 74 72;s 84 30 92 26;s 86 48 96 48;s 16 30 8 26;s 14 48 4 48",
        ["Seat"] = "o 50 44 32 10;s 20 40 26 26 50 30 74 25 80 40;l 18 46 18 86;l 82 46 82 86;s 18 86 34 96 66 96 82 86;h 7 26 54 74 54 24 86 76 86;s 34 34 40 30;s 56 33 62 29;s 46 37 50 33",
        ["Crook"] = "l 26 98 40 26;l 30 98 43 27;s 40 26 34 14 26 8;s 43 27 54 14 66 10;s 60 14 60 24 54 30;s 72 30 60 20 50 30;l 52 34 72 34 74 40 50 40 52 34;s 52 40 48 52 53 62;s 72 40 76 52 71 62;l 50 62 74 62 76 72 48 72 50 62;s 62 58 58 52 62 45 66 52 62 58;s 6 98 26 95 48 98",
        ["Trap"] = "s 88 34 66 24 38 28 16 44 8 50;s 88 76 66 84 38 78 16 58 8 50;s 88 34 80 44 80 66 88 76;s 88 34 97 44 97 66 88 76;s 90 40 74 48 62 53;s 90 70 74 60 62 57;s 86 45 60 38 34 42 10 50;s 82 55 58 52 34 51 10 51;s 86 66 60 68 34 62 10 52;s 70 26 63 40 63 66 70 82;s 50 26 43 40 43 64 50 81;s 32 32 27 44 27 60 32 74;s 18 43 15 50 18 58;s 8 50 4 60 8 74 2 90;s 18 92 34 88 50 93 68 88 84 92",
        ["Resin"] = "s 60 6 56 30 62 50 54 74 58 96;s 92 6 90 34 94 60 88 96;h 5 64 18 72 82 74 20 80 84;s 58 34 46 38 42 48 50 54 60 50;s 48 54 44 62 46 72 40 76 38 70 42 62 46 54;s 40 80 34 88 38 94 44 90 40 80;s 52 40 50 46 53 49;s 66 28 72 34 68 40;l 14 66 30 60;l 14 66 12 72;s 6 92 20 88 34 98",
        ["Leather"] = "s 12 40 22 20 46 14 70 22 84 40 72 60 46 68 22 60 12 40;s 84 40 96 22 94 42 97 60 84 40;s 22 24 30 40 22 57;h 6 34 26 74 30 34 52 74 50;h 6 34 38 72 40 40 60 70 58;l 40 14 40 4;l 62 18 62 7;l 40 68 40 80;l 62 63 62 76;l 6 6 96 4;l 6 80 96 76",
        ["Rack"] = "l 14 96 18 8;l 86 96 82 8;l 6 18 94 16;l 8 56 92 54;s 34 17 27 28 30 42 34 48 38 42 41 28 34 17;s 62 17 55 28 58 42 62 48 66 42 69 28 62 17;s 34 56 28 66 30 78 34 84 38 78 40 66 34 56;s 62 55 56 65 58 77 62 83 66 77 68 65 62 55;l 30 52 34 47 38 52;l 58 52 62 47 66 52",
        ["Oar"] = "l 6 10 60 62;l 10 6 64 58;s 60 62 66 78 86 94 94 94 94 84 78 66 64 58;l 64 62 90 90;h 7 10 14 28 32 14 10 32 28;s 4 88 14 85 24 88 34 85;s 14 96 24 93 34 96 44 93",
        ["Hull"] = "s 4 44 24 60 50 65 76 60 96 40;s 4 44 14 72 34 84 62 84 84 70 96 40;s 9 58 30 72 60 74 90 56;s 4 44 26 38 52 38 76 36 96 40;l 30 41 32 61;l 60 40 62 64;l 66 96 78 76;l 71 98 83 78;l 60 92 76 100;s 26 12 34 20 32 28 24 30 18 24 20 16 26 12;s 24 30 24 36 27 40",
        ["Cradle"] = "s 2 70 30 76 66 76 98 68;s 2 80 30 86 66 86 98 78;l 48 84 46 40;l 53 84 51 40;s 46 40 38 32 34 18;s 51 40 60 32 64 18;s 48 36 44 28 41 17;s 50 36 54 28 57 17;l 4 40 98 18;l 4 44 98 20;h 3 44 74 55 72 44 80 55 78;h 2 45 52 53 50 45 56 53 54",
        ["Bowlamp"] = "s 2 72 30 80 62 78 96 58;s 8 86 34 94 62 92 82 82 96 58;l 74 72 66 6;l 78 70 70 6;l 68 10 40 14;l 40 14 40 24;s 32 34 34 24 46 24 48 34;l 30 34 50 34 52 38 28 38 30 34;s 30 38 26 48 30 58;s 50 38 54 48 50 58;l 28 58 52 58 54 66 26 66 28 58;s 40 56 36 50 40 43 44 50 40 56;s 20 44 12 42;s 20 52 12 54;h 3 70 62 78 60 71 68 79 66",
        ["Bell"] = "s 8 14 30 18 52 16 70 20;s 8 20 30 24 52 22 70 25;s 60 22 62 30 60 36;s 60 36 50 40 46 54 42 66 36 74;s 60 36 70 40 74 54 78 66 86 74;o 61 75 25 6;o 61 84 4 4;l 61 72 61 81;s 47 58 60 62 75 58;h 4 16 11 28 13 16 25 28 27;s 96 50 100 60 96 70;s 24 50 20 60 24 70",
        ["Cord"] = "s 12 60 30 34 58 30 82 44 80 66 56 78 30 74 18 58;s 20 62 36 42 58 38 74 48 72 62 54 70 36 66 28 56;s 28 62 42 50 58 46 66 54 54 62 40 60;s 80 62 90 74 86 86 98 92;l 36 28 44 80;l 42 26 50 80;h 12 24 44 70 34 27 52 74 42",
        ["Oil"] = "l 40 14 60 14;l 40 14 42 28;l 60 14 58 28;s 42 28 26 42 24 64 28 90 50 94 72 90 76 64 74 42 58 28;s 26 60 38 56 50 60 62 56 75 60;l 43 8 57 8;l 43 8 42 14;l 57 8 58 14;h 5 34 68 62 68 32 84 60 84;s 90 40 84 52 90 58 96 52 90 40",
        ["Coal"] = "s 8 70 14 50 34 44 52 52 54 70 38 80 16 80 8 70;s 44 48 54 28 74 24 90 36 90 56 72 66 54 60;h 7 16 56 44 54 14 72 40 74;h 7 58 34 84 36 60 54 82 56;s 60 78 74 74 88 80 84 90 66 90 60 78;h 4 66 78 82 79 66 86 80 88",
        ["Band"] = "l 50 2 50 22;s 50 22 66 34 70 50 62 70 50 84;s 50 22 34 34 30 50 38 70 50 84;l 50 84 50 98;s 32 40 50 44 68 40;s 31 52 50 57 69 52;s 31 55 50 60 69 55;s 34 63 50 68 66 63;s 35 66 50 71 65 66;s 80 60 90 54 96 62 88 70 80 60",
        ["Fly"] = "l 24 52 74 52;s 74 52 92 54 90 74 74 74 66 70;l 66 70 70 64;h 12 30 49 60 49 30 55 60 55;s 36 49 40 22 60 12 58 34 46 49;s 42 49 54 26 72 22 66 38 52 49;h 7 28 46 38 40 22 66 36 70;s 62 52 78 40 90 40;s 62 50 78 34 88 32;o 21 52 3 3",
        ["Lure"] = "s 14 48 30 34 54 34 80 46;s 14 48 30 60 54 60 80 46;o 26 46 3 3;s 36 36 32 47 36 58;l 14 50 6 66 12 68 20 54;s 80 46 88 38 98 34;s 80 46 90 48 99 46;s 80 46 88 54 96 58;s 48 60 48 72 40 78 34 70;s 48 72 56 78 60 70;h 5 46 40 66 42 46 54 66 52",
        ["Sign"] = "l 2 24 98 24;l 2 72 98 72;s 2 24 5 48 2 72;s 98 24 95 48 98 72;s 84 48 74 39 56 35 38 41 28 44 16 34;s 84 48 74 56 56 60 38 54 28 51 16 62;s 16 34 21 48 16 62;s 66 38 61 48 65 57;s 58 35 48 28 40 32 38 41;o 75 45 2 2;h 6 8 27 88 27 12 31 92 31;h 5 10 67 84 67 14 70 90 70;l 60 98 78 78;l 66 98 82 80;l 78 78 82 80;s 78 78 77 68 74 60;s 82 80 80 70 74 60",
        ["Rings"] = "l 2 30 40 34;l 2 70 40 66;s 40 34 44 50 40 66;l 42 41 98 45;l 42 59 98 55;l 52 40 52 60;l 55 40 55 60;l 58 40 58 60;l 61 41 61 59;l 68 41 68 59;l 71 41 71 59;l 74 41 74 59;l 77 42 77 58;l 84 42 84 58;l 87 42 87 58;l 90 42 90 58;s 77 58 84 76 72 88 60 82;h 6 6 34 34 38 6 60 34 60",
        ["Hoop"] = "o 50 46 42 24;o 50 46 37 20;h 9 14 36 30 24 18 40 33 28;h 9 70 24 86 36 67 28 82 40;h 8 84 56 66 66 81 52 64 62;h 8 34 66 18 58 36 62 22 54;l 22 60 16 82;l 28 63 24 86;s 2 78 14 72 26 78 38 72;s 62 78 74 72 86 78 98 72;s 30 90 42 84 56 90 68 84",
        ["Window"] = "l 12 30 62 40;l 62 40 94 24;l 94 24 46 15;l 46 15 12 30;l 12 30 16 80;l 62 40 62 94;l 94 24 90 74;l 16 80 62 94;l 62 94 90 74;l 19 33 61 42;l 61 42 86 29;l 86 29 46 20;l 46 20 19 33;s 30 52 30 66 46 70 46 56;s 74 50 75 62 86 55 85 43;l 46 20 47 31;h 7 20 46 58 56 18 72 58 88;h 5 66 50 88 38 66 84 86 70;s 2 94 14 90 26 95 40 99;s 84 88 92 85 99 88",
        ["Woodfish"] = "s 6 40 20 26 46 20 72 32 80 36;s 6 40 20 54 46 56 70 46 80 42;s 80 36 88 28 97 22;s 80 42 88 50 97 56;s 97 22 91 39 97 56;s 42 20 50 6 58 8 62 26;s 24 25 30 38 24 53;o 15 37 2 2;s 9 43 12 45 17 44;s 58 53 64 64 70 62 68 48;h 5 32 30 34 48 72 34 72 43;l 41 56 41 76;l 45 56 45 76;o 43 78 20 6;l 23 78 23 90;l 63 78 63 90;s 23 90 43 98 63 90;h 8 28 85 58 85 28 93 58 93",
        ["Spoon"] = "s 60 40 66 24 80 14 94 20 96 36 84 50 70 52 60 40;s 66 38 70 27 80 20 89 24 90 34 82 44 73 46 66 38;s 60 40 40 58 20 78 6 90;s 66 50 46 66 26 86 10 97;l 6 90 10 97;h 6 72 40 84 44 78 24 89 28;h 4 24 80 40 66 28 82 44 68;s 20 30 30 26 36 32 28 36;s 34 16 44 14 48 20 40 24",
        ["Marks"] = "s 8 44 28 26 58 26 90 40;s 8 44 28 60 58 58 90 40;o 22 40 3 3;s 32 30 29 42 33 56;s 90 40 97 32 100 28;s 90 40 97 46 100 52;s 40 27 43 38 41 48;s 45 26 47 36 41 48;s 53 26 56 36 54 47;s 58 26 60 36 54 47;s 66 28 68 36 67 44;s 70 30 72 36 67 44;s 78 34 79 38 78 42;l 58 62 76 90;l 65 58 84 85;l 76 90 84 85;l 58 62 65 58;l 58 62 57 55;l 65 58 57 55;h 7 60 64 66 60 78 88 84 84",
        ["Print"] = "l 4 8 4 98;l 96 8 96 98;s 4 14 50 20 96 14;s 24 17 23 50 25 84;s 76 17 77 50 75 84;s 25 84 50 87 75 84;l 34 14 34 22;l 66 14 66 22;s 32 50 44 38 58 41 68 50;s 32 50 44 62 58 59 68 50;s 68 50 72 46 74 42;s 68 50 72 54 74 58;l 74 42 74 58;o 38 48 1.5 1.5;s 43 40 46 50 43 61;h 5 50 44 62 46 48 58 60 56;l 34 72 66 72;l 34 77 56 77",
        ["DayCloth"] = "l 18 8 18 98;l 82 8 82 98;l 10 8 90 8;l 18 98 82 98;l 26 36 74 36;l 26 66 74 66;s 30 22 42 14 56 16 66 22;s 30 22 42 30 56 28 66 22;l 66 22 74 16;l 66 22 74 28;l 74 16 74 28;s 34 51 44 44 56 46 64 51;s 34 51 44 58 56 56 64 51;l 64 51 72 45;l 64 51 72 57;l 72 45 72 57;o 36 21 1.5 1.5;o 40 50 1.5 1.5;l 44 82 56 82;h 4 42 16 56 18 46 28 58 24",
        ["Roast"] = "l 2 40 98 24;s 24 36 36 18 60 16 78 27 60 42 38 44 24 36;l 24 36 12 28 13 46 24 36;o 70 27 2 2;h 4 38 27 60 24 40 36 62 32;s 34 94 26 76 40 62 42 72 50 52 60 70 66 64 72 80 64 94;s 44 94 42 82 50 74 56 84 54 94;l 18 96 82 90;l 18 88 82 97",
        ["Soup"] = "s 14 46 18 84 34 92 66 92 82 84 86 46;o 50 46 36 9;s 14 44 26 18 50 8 74 18 86 44;s 38 42 34 32 42 26 38 16;s 52 40 48 30 56 24 52 14;s 64 42 60 32 68 26;s 30 46 36 40 44 46;l 37 46 37 50;o 60 47 5 2",
        ["Dried"] = "l 4 14 96 12;s 50 13 44 20 48 26;s 50 26 32 40 34 66 50 84 66 66 68 40 50 26;l 40 20 50 28 60 20;h 6 40 40 40 66 60 44 60 70;o 50 76 2 2;s 50 32 48 50 50 70",
        ["Smoked"] = "l 4 14 96 12;s 50 13 44 20 48 26;s 50 26 32 40 34 66 50 84 66 66 68 40 50 26;l 40 20 50 28 60 20;h 6 40 40 40 66 60 44 60 70;o 50 76 2 2;s 18 96 12 84 20 72 14 58 20 46;s 82 96 88 84 80 72 86 58 80 46",
        // What one has (Belongings).
        ["Mushroom"] = "s 12 46 20 22 50 10 80 22 88 46;s 12 46 50 54 88 46;s 40 52 36 72 32 86 50 94 68 86 64 72 60 52;h 7 26 49 74 49 30 42 70 42;s 42 66 44 76 42 86;s 54 62 56 74 55 86",
        ["Berries"] = "o 32 62 16 16;o 62 68 17 17;o 50 40 14 14;o 32 58 5 3;o 62 63 5 3;o 50 36 5 3;s 50 26 54 14 66 6;s 32 46 40 30 54 14;s 66 8 82 8 92 22 76 26 62 14;l 64 12 84 20",
        ["Garlic"] = "s 48 96 30 66 28 36 50 4 68 36 64 66 48 96;l 49 94 50 10;s 42 84 36 58 42 26;s 56 84 61 58 57 26;s 48 96 72 78 92 50 88 30 72 44",
        ["Twigs"] = "l 4 78 94 30;l 6 84 96 36;l 10 30 90 82;l 8 36 88 88;l 20 96 74 8;l 26 97 79 10;l 34 62 24 48;l 66 45 72 26;l 60 62 78 62",
        ["Fish"] = "s 8 54 26 30 58 24 90 40;s 90 40 92 56 70 72 34 76 8 54;s 24 54 34 46 32 64;s 42 42 54 52 42 66;s 60 38 72 50 60 62;s 8 54 12 66 36 86 70 82 92 56",
        ["Kept"] = "s 6 50 24 30 52 26 78 44;s 6 50 24 70 52 72 78 54;s 78 44 88 34 96 28;s 78 54 88 62 96 70;s 96 28 90 49 96 70;o 18 46 2 2;s 28 34 34 49 28 64;s 44 27 54 14 62 30;s 48 72 54 82 60 68;h 6 40 42 70 47 44 52 72 51",
        ["Caddis"] = "s 20 38 50 30 84 36;s 20 62 50 68 84 64;s 84 36 90 50 84 64;s 20 38 16 50 20 62;h 7 28 37 78 36 34 64 82 63;s 16 42 6 44 4 54 16 58;l 10 44 4 34;l 12 58 4 68;l 16 58 10 72;o 8 49 1.5 1.5",
        ["Worm"] = "s 8 74 18 50 34 46 46 62 60 72 74 58 76 36 90 22;s 14 82 26 60 34 56 42 70 60 82 82 66 86 42 96 28;s 8 74 8 82 14 82;s 90 22 97 20 96 28;h 5 22 50 34 47 27 62 36 57;h 4 66 69 75 54 72 78 84 60",
        ["Hopper"] = "s 10 46 20 34 34 40 62 42 94 56;s 10 46 14 60 34 62 64 62 94 56;o 18 45 3 3;s 46 56 58 14 64 12 70 30 82 88;l 82 88 94 90;l 30 62 22 84;l 38 62 42 84;s 16 36 8 22 2 20;s 20 35 18 18 10 10;h 5 40 44 76 50 42 60 78 58",
        ["Scrap"] = "l 14 44 40 28 56 46 30 64 14 44;l 52 66 76 54 90 72 64 86 52 66;s 62 30 76 20 88 34 74 44 62 30;h 4 24 44 42 34 32 56 48 46;h 4 60 68 76 60 68 80 84 72",
        ["Feather"] = "s 10 96 34 62 60 34 90 6;s 30 68 22 44 44 18 90 6;s 30 68 56 72 80 46 90 6;h 9 34 62 80 15 28 46 66 11;h 9 36 62 82 16 54 68 88 20",
        ["Hair"] = "s 40 94 34 60 18 34 8 8;s 44 94 40 58 32 30 26 4;s 48 94 48 56 48 28 46 2;s 52 94 56 58 64 30 70 4;s 56 94 64 60 80 36 92 10;s 46 94 44 60 40 36 36 8;s 50 94 52 60 56 32 58 4;l 36 74 62 74;l 36 79 62 79",
        ["Tar"] = "o 50 24 30 9;s 20 24 16 54 22 86;s 80 24 84 54 78 86;s 22 86 50 96 78 86;s 18 42 50 52 82 42;s 18 66 50 76 82 66;s 38 31 40 52 46 54 48 33;l 60 22 84 2;l 65 24 90 5",
        ["Brass"] = "o 34 36 24 24;o 34 36 9 9;o 74 72 18 18;o 74 72 6 6;l 14 78 42 90;l 16 72 44 84;l 14 78 16 72;l 42 90 44 84;h 5 22 20 46 20 20 27 50 27",
        ["Nails"] = "l 12 20 62 78;l 16 16 62 78;l 8 24 20 12;l 34 8 74 62;l 38 5 74 62;l 29 12 43 1;o 74 78 18 18;o 74 78 12 12",
        ["Thread"] = "o 50 18 28 8;o 50 84 28 8;l 30 24 30 80;l 70 24 70 80;h 9 30 32 30 74 70 27 70 69;s 70 66 86 70 84 88 96 94",
        ["Sheet"] = "s 8 30 50 20 92 28;s 92 28 94 54 90 80;s 90 80 50 88 10 82;s 10 82 6 56 8 30;s 8 48 50 40 92 46;s 8 64 50 56 92 62;h 9 14 26 86 24 14 33 86 31",
        ["Wick"] = "s 36 96 30 70 42 50 38 24 42 6;s 58 96 54 70 64 50 60 24 62 6;l 42 6 62 6;l 36 96 58 96;h 8 40 16 36 88 61 16 56 88",
        ["Glass"] = "s 38 6 36 26 20 50 30 78 34 94;s 62 6 64 26 80 50 70 78 66 94;o 50 6 12 3;o 50 94 16 4;s 30 42 26 52 32 68;s 36 40 33 50 37 62",
        ["Pane"] = "l 14 18 82 10 88 80 20 90 14 18;l 20 24 77 17 82 75 25 84 20 24;l 34 62 58 30;l 42 68 70 32",
        ["Lead"] = "l 10 54 34 30 90 38 70 64 10 54;l 10 54 14 78 68 88 70 64;l 90 38 90 62 68 88;h 6 18 60 62 68 20 74 62 82",
        ["Rod"] = "l 4 94 40 54;l 9 98 45 59;s 40 54 66 26 96 4;o 46 66 9 9;o 46 66 3 3;l 52 72 60 80;o 62 82 3 3;o 60 37 3 3;o 76 22 2.5 2.5;o 88 12 2 2;s 50 60 62 42 78 26 96 4 97 50;l 4 94 9 98",
        ["FlyRod"] = "l 4 92 34 64;l 10 98 40 70;s 34 64 64 32 97 4;o 22 88 12 12;o 22 88 7 7;o 22 88 2 2;l 22 88 30 94;o 50 52 2 2;o 64 36 2 2;o 80 19 2 2;s 97 4 99 28 80 42 62 60 76 78 96 74;l 96 74 90 69;l 96 74 91 80",
        ["Glasses"] = "o 28 52 20 17;o 72 52 20 17;s 47 48 50 44 53 48;s 8 48 4 38 14 30;s 92 48 96 38 86 30;h 5 18 42 34 42 14 58 30 62;h 5 62 42 78 42 58 58 74 62",
        ["Tea"] = "l 18 34 24 92;l 24 92 76 92;l 76 92 82 34;s 18 34 34 26 50 36 66 26 82 34;s 30 30 40 12 60 10 70 28;s 38 62 50 48 64 60 50 74 38 62;l 38 62 62 60",
        ["Salt"] = "s 34 28 14 56 18 88 50 94 82 88 86 56 66 28;s 34 28 50 34 66 28;s 34 28 26 10 42 16 50 6 60 16 74 10 66 28;s 30 30 50 38 70 30;o 42 62 1.5 1.5;o 56 58 1.5 1.5;o 50 72 1.5 1.5;o 62 74 1.5 1.5;o 36 76 1.5 1.5",
        ["Blanket"] = "s 8 42 30 34 70 34 92 42;l 8 42 8 80;l 92 42 92 80;s 8 80 50 90 92 80;s 8 54 50 62 92 54;s 8 66 50 75 92 66;h 9 14 82 86 82 14 92 86 92;h 7 22 38 78 38 22 54 78 54",
        ["Flask"] = "l 32 30 32 92;l 68 30 68 92;s 32 92 50 97 68 92;l 36 12 36 28;l 64 12 64 28;o 50 12 14 4;l 32 30 68 30;s 32 44 50 48 68 44;s 32 78 50 82 68 78;s 68 46 82 50 82 72 68 76;h 4 38 52 48 54 38 72 48 74",
        ["Smoker"] = "l 10 96 56 6;l 90 96 44 6;l 50 96 50 12;l 24 66 76 66;s 34 50 26 72 18 88;s 66 50 74 72 82 88;s 34 50 50 46 66 50;s 40 66 36 72 40 80 44 72 40 66;s 60 66 56 72 60 80 64 72 60 66;s 40 96 46 90 54 90 60 96;s 50 4 46 0 52 -4",
    };

    static void Sketch(Painter2D pen, string key, float wide, float high, float strong, float thick = 7)
    {
        if (drawings.TryGetValue(key, out var all)) Pen(pen, all, wide, high, strong, thick);
    }

    /// The strokes of such a drawing, on a field of 100 by 100 laid over wide by high.
    internal static void Pen(Painter2D pen, string all, float wide, float high, float strong = 1, float thick = 7)
    {
        (pen.strokeColor, pen.lineWidth, pen.lineCap, pen.lineJoin) = (new Color(Ink.r, Ink.g, Ink.b, strong), thick, LineCap.Round, LineJoin.Round);
        Vector2 P(float x, float y) => new(x / 100 * wide + 1.6f * Mathf.Sin(y * 0.35f), y / 100 * high + 1.6f * Mathf.Sin(x * 0.31f)); // no ruler
        foreach (var stroke in all.Split(';'))
        {
            var n = stroke[2..].Split(' ').Select(v => float.Parse(v, CultureInfo.InvariantCulture)).ToArray();
            pen.BeginPath();
            if (stroke[0] == 'h')
                for (int i = 0; i < n[0]; i++)
                {
                    float u = i / (n[0] - 1);
                    pen.MoveTo(P(Mathf.Lerp(n[1], n[3], u), Mathf.Lerp(n[2], n[4], u)));
                    pen.LineTo(P(Mathf.Lerp(n[5], n[7], u), Mathf.Lerp(n[6], n[8], u)));
                }
            else if (stroke[0] == 'o')
                for (int i = 0; i <= 28; i++) { float a = i * Mathf.PI / 14; var p = P(n[0] + n[2] * Mathf.Cos(a), n[1] + n[3] * Mathf.Sin(a)); if (i == 0) pen.MoveTo(p); else pen.LineTo(p); }
            else
            {
                Vector2 At(int i) { i = Mathf.Clamp(i, 0, n.Length / 2 - 1); return new(n[2 * i], n[2 * i + 1]); }
                pen.MoveTo(P(n[0], n[1]));
                for (int i = 0; i < n.Length / 2 - 1; i++)
                    for (int k = stroke[0] == 'l' ? 6 : 1; k <= 6; k++) // through each point, softly (Catmull and Rom)
                    {
                        float t = k / 6f;
                        Vector2 a = At(i - 1), b = At(i), c = At(i + 1), d = At(i + 2);
                        var p = t == 1 ? c : 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
                        pen.LineTo(P(p.x, p.y));
                    }
            }
            pen.Stroke();
        }
    }
}
