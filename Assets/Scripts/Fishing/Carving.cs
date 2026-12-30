using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// The lures the angler has whittled by the fire (Whittling makes them). None has a rule of its own: a light one swims and is taken as the wooden minnow, one with a pebble in it as the spoon,
/// and its colour stands for the plain or the other colour of those (Retrieve.LureLiking). Slim or stout is only seen, heard and felt.
public static class Carving
{
    [Flags] public enum Cut { Slim = 0, Stout = 1, Weighted = 2, Dark = 4, Hair = 8, Lost = 16, Sold = 32, Bars = 64, Spots = 128, Net = Bars | Spots } // saves hold the numbers; the last three are only for the eye

    /// In the order they were made. One that was lost stays, so that the others keep their numbers and the notebook knows it.
    public static readonly List<Cut> All = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => All.Clear();

    public static List<int> Kept() => All.Select(c => (int)c).ToList();
    public static void Restore(List<int> list)
    {
        All.Clear();
        if (list != null) All.AddRange(list.Select(c => (Cut)(c & 255)));
    }

    public static bool Has(this Cut cut, Cut what) => (cut & what) != 0;
    /// Whether it can be tied on.
    public static bool There(int i) => i >= 0 && i < All.Count && !All[i].Has(Cut.Lost);
    public static void Lose(int i) { if (There(i)) All[i] |= Cut.Lost; }

    /// To the trader: gone as a lost one is, but the notebook says where to.
    public static void Sell(int i) { if (There(i)) All[i] |= Cut.Lost | Cut.Sold; }

    /// Which of the standing lures it goes by: the minnow or the spoon, and whether in that one's other colour. Pale wood is the silvered minnow's day, dark wood the plain one's dusk; with a pebble, dark is the blackened spoon.
    public static (bool wooden, bool other) Rule(Cut cut) => (!cut.Has(Cut.Weighted), cut.Has(Cut.Weighted) == cut.Has(Cut.Dark));

    public static string Name(Cut cut) => $"{(cut.Has(Cut.Dark) ? "검고" : "희고")} {(cut.Has(Cut.Stout) ? "통통한" : "날씬한")} {(cut.Has(Cut.Weighted) ? "가라앉는" : "뜨는")} {(cut.Has(Cut.Net) ? Marks(cut) + " " : "")}루어";
    static string Marks(Cut cut) => (cut & Cut.Net) switch { Cut.Bars => "줄무늬", Cut.Spots => "점무늬", _ => "비늘무늬" };
    /// What its marks take: charcoal draws on pale wood; dark wood is scratched to the bare, and resin keeps the water out of it.
    public static bool Scratched(Cut cut) => cut.Has(Cut.Dark);

    /// Of Catch.by.
    public static string By(int i) => "lure:" + i;
    public static List<Catch> Of(int i, List<Catch> all) { string by = By(i); return all.FindAll(c => c.by == by); }

    /// The notebook's line on one: what it is, what took it and the largest of them.
    public static string Line(int i, List<Catch> all)
    {
        var got = Of(i, all);
        string kinds = string.Join(", ", got.GroupBy(c => c.kind).OrderByDescending(g => g.Count()).Take(3).Select(g => $"{g.Key} {g.Count()}마리"));
        return Name(All[i]) + (All[i].Has(Cut.Sold) ? ", 상인에게 넘겼다. " : All[i].Has(Cut.Lost) ? ", 물에 잃었다. " : ". ") + (got.Count == 0 ? "아직 문 물고기가 없다." : FormattableString.Invariant($"{kinds}. 가장 큰 놈은 {got.Max(c => c.kg):0.0} kg."));
    }

    /// The picture of one: bare wood under ash or soot, resin over the pebble, and the scratches of so many fish through it all. `layers` as Tools/make_carved.py lays them, rows of `wide`; painted up to `done` from the tail;
    /// one with marks is painted already, and `done` is how far those are drawn, the rest only sketched.
    public static Color32[] Painted(Color32[] wood, Color32[] layers, int wide, Cut cut, int fish, float done = 1, bool resin = true)
    {
        var made = new Color32[wood.Length];
        Color32 paint = cut.Has(Cut.Dark) ? new(56, 52, 49, 255) : new(195, 188, 172, 255), gum = new(111, 78, 41, 255);
        int bare = 255 - Math.Min(fish, 15) * 16 + 8; // a layer's blue at and over this is scratched
        float skin = 0.78f * wide, from = skin * (1 - done);
        bool marked = cut.Has(Cut.Net), scratched = Scratched(cut);
        int half = wide / 2;
        for (int i = 0; i < made.Length; i++)
        {
            var l = layers[i];
            float much = !marked && i % wide < from || fish > 0 && l.b >= bare ? 0 : (cut.Has(Cut.Dark) ? l.g : l.r) / 255f;
            var c = Color32.Lerp(wood[i], paint, much);
            if (marked && much > 0 && i / wide >= half && i % wide < skin)
            {
                float mark = Mark(cut, i % wide / skin, (i / wide - half + 0.5f) / half) * much * (i % wide < from ? 0.3f : 0.92f);
                c = Color32.Lerp(c, scratched ? Color32.Lerp(wood[i], gum, 0.3f) : new Color32(44, 40, 37, 255), mark);
            }
            made[i] = resin && cut.Has(Cut.Weighted) ? Color32.Lerp(c, gum, l.a / 255f) : c;
        }
        return made;
    }

    /// 0 to 1: how much of a mark is at t from nose to tail and a round the body (0 and 1 the belly's seam, 0.5 the back). By hand: no two alike, the head left free, fading out over the flanks.
    static float Mark(Cut cut, float t, float a)
    {
        static float Chance(int i, int j) => Mathf.Repeat(Mathf.Sin(i * 12.99f + j * 78.23f) * 4375.85f, 1);
        float s = Math.Abs(a - 0.5f) * 2, x = t * 70, y = s * 15, best = 0; // x, y: mm along and down from the back
        int side = a < 0.5f ? 0 : 50;
        if ((cut & Cut.Net) == Cut.Bars)
            for (int k = 0; k < 7; k++)
            {
                float down = y / (8.5f + 3 * Chance(k, side + 1)), mid = 16.5f + 7.4f * k + 1.6f * (Chance(k, 9) - 0.5f) + 2.2f * (Chance(k, side + 2) - 0.2f) * down * down;
                if (down < 1) best = Math.Max(best, (1.1f + 0.8f * Chance(k, 6)) * Mathf.Pow(1 - down, 0.7f) + 0.1f * Mathf.Sin(y * 1.1f + 2 * k) + 0.05f * Mathf.Sin(y * 4.3f + k) - Math.Abs(x - mid));
            }
        else if ((cut & Cut.Net) == Cut.Spots)
            for (int k = 0; k < 11; k++)
                for (int row = 0; row < 3; row++)
                {
                    int j = side + 10 * row;
                    float dx = x - (15.5f + 4.7f * (k + 0.5f * (row & 1)) + 1.4f * (Chance(k, j + 3) - 0.5f)), dy = y - (2 + 3.6f * row + 1.2f * (Chance(k, j + 4) - 0.5f));
                    best = Math.Max(best, 0.72f + 0.45f * Chance(k, j + 5) - 0.12f * row - Mathf.Sqrt(dx * dx + dy * dy));
                }
        else if (x is > 15 and < 64 && y < 11)
        {
            float u = x / 3.3f + 0.05f * Mathf.Sin(y * 1.7f), v = y / 2.9f + 0.05f * Mathf.Sin(x * 1.3f);
            float line = Math.Min(Math.Abs(Mathf.Repeat(u + v, 1) - 0.5f), Math.Abs(Mathf.Repeat(u - v, 1) - 0.5f)) * 2.2f; // mm to the nearest line
            best = (0.32f - line) * Mathf.Clamp01((11 - y) / 3) * Mathf.Clamp01(Math.Min(x - 15 - 0.25f * y, 64 - x) / 4);
        }
        return Mathf.Clamp01(best / 0.25f);
    }

    /// How large its tail may be drawn far off, m: no wider than the body is high and six tenths of its length.
    public static (float wide, float tall) Tail(bool stout, float wide, float tall) => stout ? (Math.Min(wide, 0.0176f), Math.Min(tall, 0.037f)) : (Math.Min(wide, 0.0112f), Math.Min(tall, 0.042f));

    /// Its hooks come from a spare lure, never from the last.
    public static bool Enough(int spares) => spares > 1;

    // ---- the work: a choice, then the hands do it, then the next

    public enum Step { Shape, Carve, Weight, Load, Colour, Paint, Dress, Seen, Done, Mark, Draw } // the last two: marks on one that is made already, then Seen

    public class Work
    {
        public Step Step { get; private set; }
        public float T { get; private set; } // seconds into the step
        public Cut Cut { get; private set; }
        public Work(Cut tail) => Cut = tail & Cut.Hair;
        /// Marks for this one; if it has some, others.
        public static Work On(Cut cut) { var w = new Work(0) { Cut = cut, Step = Step.Mark }; w.Turn(); return w; }

        /// Seconds the hands need; endless while it is to be chosen.
        public static float Long(Step s) => s switch { Step.Carve => 6.6f, Step.Load => 2.2f, Step.Paint or Step.Draw => 3.3f, Step.Dress => 2.4f, Step.Seen => 2, _ => float.PositiveInfinity };
        public bool Choosing => Step is Step.Shape or Step.Weight or Step.Colour or Step.Mark;
        public float Share => Choosing ? 0 : Math.Min(1, T / Long(Step));
        /// The hooks are on it: it can no longer be put back as twigs.
        public bool Made => Step is Step.Seen or Step.Done;

        public void Turn() { if (Step == Step.Mark) Cut = Cut & ~Cut.Net | (Cut)(((int)(Cut & Cut.Net) / 64 % 3 + 1) * 64); else if (Choosing) Cut ^= Step switch { Step.Shape => Cut.Stout, Step.Weight => Cut.Weighted, _ => Cut.Dark }; }
        public void Next() { if (Choosing) Go(Step == Step.Weight && !Cut.Has(Cut.Weighted) ? Step.Colour : Step + 1); } // nothing to load
        public void Tick(float dt) { T += dt; if (Step != Step.Done && T >= Long(Step)) Go(Step == Step.Draw ? Step.Seen : Step + 1); }
        void Go(Step to) => (Step, T) = (to, 0);

        public string Says => Step switch
        {
            Step.Shape => Cut.Has(Cut.Stout) ? "통통하게   크게 흔들리며 헤엄친다   휠  날씬하게   E  깎기" : "날씬하게   잘게 떨며 헤엄친다   휠  통통하게   E  깎기",
            Step.Weight => Cut.Has(Cut.Weighted) ? "조약돌 넣기   멈추면 가라앉는다   휠  가볍게 두기   E  넣기" : "가볍게 두기   멈추면 떠오른다   휠  조약돌 넣기   E  이대로",
            Step.Colour => Cut.Has(Cut.Dark) ? Cut.Has(Cut.Weighted) ? "검댕으로 검게   밤에 좋다   휠  재로 희게   E  칠하기" : "검댕으로 검게   어둑할 때 좋다   휠  재로 희게   E  칠하기" : "재로 희게   낮에 좋다   휠  검댕으로 검게   E  칠하기",
            Step.Mark => $"{Marks(Cut)}   입질은 그대로다   휠  다른 무늬   E  {(Scratched(Cut) ? "긁어 내기" : "그리기")}",
            Step.Draw => Scratched(Cut) ? "긁어 내고 송진을 바르는 중" : "숯으로 그리는 중",
            Step.Carve => "깎는 중", Step.Load => "조약돌을 넣는 중", Step.Paint => "칠하는 중", Step.Dress => "바늘과 꼬리를 다는 중", _ => "",
        } + (Made ? "" : "   Tab  그만두기");
    }
}
