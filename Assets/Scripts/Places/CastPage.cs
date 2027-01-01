using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

/// The notebook's spread of casting: left the willow hoop at its three distances with the best round of each (Hoops), right the old float and the three fish cut into it beside one's own (OldFloat).
public static class CastPage
{
    const float Side = 100, Broad = 860;

    public static void Draw(LastPage paper, VisualElement[] sheets, List<Catch> all, Func<Food, int> have)
    {
        Hoop(paper, sheets[0], all, have);
        Float(paper, sheets[1], all);
    }

    static float Say(LastPage paper, VisualElement page, float y, string words, int size = 52, float x = Side)
    {
        foreach (var line in LastPage.Lines(FloatPage.Bound(Controls.Words(words)), size, Side + Broad - x)) { paper.Write(page, x, y, Side + Broad - x, line, size); y += size + 6; }
        return y;
    }

    static void Hoop(LastPage paper, VisualElement page, List<Catch> all, Func<Food, int> have)
    {
        paper.Write(page, Side, 50, Broad, "던지기", 76);
        if (Gear.Level(Gear.Thing.Hoop) == 0) { Say(paper, page, 170, Gear.Line(Gear.Thing.Hoop, have, all)); return; }
        float y = Say(paper, page, 160, Hoops.Learnt < 3 ? "야영지 앞 물가의 말뚝에서 E로 고리를 띄우고 다섯 번 던진다. 세 번 들어가면 더 멀리 보낸다." : "세 거리가 모두 손에 익었다. 말뚝에서 E로 언제든 다시 던져 본다.");
        // The water from the bank: the stake below, the hoop three times, smaller the further.
        float top = y + 20;
        const float high = 620;
        LastPage.Box(page, Side - 20, top, Broad, high).generateVisualContent += c =>
        {
            WorkbenchPage.Pen(c.painter2D, "s 0 92 16 89 34 93 52 90 74 93 100 89;l 9 97 11 74;l 12.5 97 14 74;l 11 74 14 74;h 4 9.6 80 9.2 84 14 80 13.6 84;s 30 80 36 79 42 80;s 62 83 69 82 76 83;s 20 60 27 59 33 60;s 72 58 79 57 85 58;s 12 36 18 35.4 24 36;s 76 34 82 33.4 88 34;s 30 14 36 13.6 42 14", Broad, high, 0.7f, 4);
            for (int i = 0; i <= Mathf.Min(Hoops.Learnt, 2); i++)
            {
                var (x, at, wide) = Where(i);
                string F(float v) => v.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
                WorkbenchPage.Pen(c.painter2D, $"o {F(x)} {F(at)} {F(wide)} {F(wide * 0.42f)};o {F(x)} {F(at)} {F(wide * 0.88f)} {F(wide * 0.33f)}", Broad, high, 1, 5);
                // A dot for each that went in, of the best round.
                for (int k = 0; k < Hoops.Best(i); k++) WorkbenchPage.Pen(c.painter2D, $"o {F(x + (k - (Hoops.Best(i) - 1) / 2f) * wide * 0.28f)} {F(at)} 0.5 0.7", Broad, high, 1, 7);
            }
        };
        for (int i = 0; i <= Mathf.Min(Hoops.Learnt, 2); i++) { var (x, at, wide) = Where(i); paper.Write(page, Side - 20 + (x + wide) / 100 * Broad + 18, top + at / 100 * high - 32, 200, $"{Hoops.Far[i]} m", 46); }
        y = top + high + 30;
        foreach (var line in Hoops.Lines()) y = Say(paper, page, y, line, 50);

        static (float x, float at, float wide) Where(int i) => i switch { 0 => (44, 68, 16), 1 => (50, 43, 12.5f), _ => (55, 22, 10) };
    }

    static void Float(LastPage paper, VisualElement page, List<Catch> all)
    {
        paper.Write(page, Side, 50, Broad, "옛 찌", 76);
        if (!OldFloat.Found) { Say(paper, page, 170, OldFloat.Drifts(Save.Clock()) ? "야영지 앞 물에 낡은 찌가 하나 떠 있다. 그 너머로 던져 천천히 감으면 걸려 올 것이다." : "물은 가끔 남이 잃은 것을 실어 온다. 며칠 더 지내며 물 위를 볼 것."); return; }
        float y = Say(paper, page, 160, $"{(int)(OldFloat.Keep().found / 24) + 1}일째에 물에서 건졌다. 먼저 여기서 낚던 이가 제일 큰 세 마리를 새겨 두었다.");
        const float wide = 250, high = 760;
        float top = y + 20;
        LastPage.Box(page, Side - 10, top, wide, high).generateVisualContent += c => WorkbenchPage.Pen(c.painter2D,
            "l 47 2 47 24;l 53 2 53 24;o 50 2 3.5 1;s 47 10 50 11 53 10;s 47 24 30 27 14 38 10 48 16 60 32 70 47 74;s 53 24 70 27 86 38 90 48 84 60 68 70 53 74;s 10 48 50 52 90 48;h 11 20 34 22 47 76 31 82 46;l 47 74 48 97;l 53 74 52 97;s 13 54 50 58 87 54;s 17 60 50 64 83 60;s 25 66 50 69 75 66;s 50 80 62 84 70 92 84 94;s 48 97 50 98.5 52 97", wide, high, 1, 5);
        for (int i = 0; i < OldFloat.Cut.Length; i++)
        {
            float notch = top + high * (0.555f + 0.055f * i), text = top + 60 + i * 235;
            string lead = FormattableString.Invariant($"s 2 {(notch - top) / high * 100} 40 {((notch - top) * 0.6f + (text + 30 - top) * 0.4f) / high * 100} 98 {(text + 30 - top) / high * 100}");
            LastPage.Box(page, Side + 210, top, 130, high).generateVisualContent += c => WorkbenchPage.Pen(c.painter2D, lead, 130, high, 0.6f, 2.5f);
            float end = Say(paper, page, text, OldFloat.Line(all, i), 50, Side + 350);
            if (!OldFloat.Passed(all, i)) continue;
            // Ticked with the pencil.
            LastPage.Box(page, Side + 350, end + 4, 70, 50).generateVisualContent += c => WorkbenchPage.Pen(c.painter2D, "s 4 50 22 66 36 94 58 44 98 4", 70, 50, 1, 7);
        }
        int n = OldFloat.Passed(all);
        Say(paper, page, top + high + 40, n == 3 ? "셋을 모두 넘어섰다. 찌를 잃은 사람도 알면 웃을 것이다." : n == 0 ? "하나씩 넘어서 볼 것." : n == 2 ? "두 마리를 넘어섰다. 하나 남았다." : "한 마리를 넘어섰다. 둘 남았다.");
    }
}
