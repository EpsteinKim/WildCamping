using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

/// The notebook's page of one place to fish (Beats): the place from above in ink, north up, taken once from the land, the brook, its stones and what grows and lies in the water; on it a small fish wherever one's own was hooked,
/// and under it what is known of the place and what those that lie together have in common (Spots). It never says where fish are, only where some were.
public static class WaterPage
{
    const float Side = 82, Wide = 860, High = 800, Top = 130; // of the drawing on the page
    const int NameSize = 54, LineSize = 62;
    /// How long a fish is drawn: smaller where many lie.
    static float Long(int many) => many > 12 ? 40 : 52;

    const string Deep = "깊은 물";
    static readonly Color Ink = new(0.07f, 0.07f, 0.11f);

    struct Stroke { public Vector2[] line; public float strong, thick; }
    struct Name { public string words; public Vector2 at; }

    /// A place once drawn: only the fish on it change.
    class Sheet
    {
        public Vector2 centre;
        public float metres; // from side to side
        public Func<Vector2, float> height;
        public readonly List<Stroke> strokes = new();
        public readonly List<(Vector2 a, Vector2 b)> guess = new(); // m: the deep lines as the eye guesses them from the bank; they give way where it was sounded
        public readonly List<Name> names = new();
        public readonly List<Vector2> shore = new(); // m, every few steps along it: depth 0 in the lines drawn from soundings
        float Scale => Wide / metres;
        public Vector2 On(Vector2 p) => new((p.x - centre.x) * Scale + Wide / 2, (centre.y - p.y) * Scale + High / 2);
        public Vector2 Back(Vector2 p) => new((p.x - Wide / 2) / Scale + centre.x, centre.y - (p.y - High / 2) / Scale);
        public bool Holds(Vector2 p) => On(p) is var at && In(at, 14);
        public static bool In(Vector2 at, float rim = 0) => at.x >= rim && at.y >= rim && at.x <= Wide - rim && at.y <= High - rim;
        public void Add(float strong, float thick, params Vector2[] line) => strokes.Add(new Stroke { line = line, strong = strong, thick = thick });
    }

    static readonly Dictionary<string, Sheet> drawn = new();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => drawn.Clear();

    /// Where the drawing of a place lies, and how many metres it shows from side to side.
    static (Vector2 centre, float metres) Lies(string reach) => reach switch
    {
        Beats.Wood => (Sites.Bay, 130),
        Beats.Pool => (Brook.Place(0, Brook.PoolOut - 1), 32),
        Beats.Run => (Brook.Down[Brook.Quick].at, 44),
        Beats.Bend => (Brook.Down[Brook.Bend].at, 44),
        Beats.Mouth => (Grounds.Where(Feeding.Ground.Mouth), 80),
        Beats.Drop => (Vector2.Lerp(Camp, Island.Centre, 0.34f), 260),
        Beats.Isle => (Island.Centre, 140),
        _ => (Camp + new Vector2(-40, -10), 150),
    };
    static Vector2 Camp => SketchMap.Where("야영지") is { } at ? new(at.x, at.z) : Grounds.Where(Feeding.Ground.Downwind);

    /// Two places, from Beats.All[first] on.
    public static void Draw(LastPage paper, VisualElement[] sheets, int first, List<Catch> all, SketchMap map)
    {
        for (int i = 0; i < 2 && first + i < Beats.All.Length; i++) One(paper, sheets[i], Beats.All[first + i], all, map);
    }

    static void One(LastPage paper, VisualElement page, Beats.Reach reach, List<Catch> all, SketchMap map)
    {
        paper.Write(page, Side + 10, 40, Wide, reach.name + (DayCloth.Done(reach.name) ? ", 하루를 천에 찍음" : ""), 76);
        var (centre, metres) = Lies(reach.name);
        bool known = map && map.Chart.KnowsAt(centre.x, centre.y);
        var said = new List<(string words, int size, string letter)>();
        void Say(string words, int size, string letter = null) => said.Add((FloatPage.Bound(words).Replace(" 마리", "\u00a0마리"), size, letter));
        // Written smaller when there is more to say than room for it. The hand is narrower than Lines takes it for, hence the 1000.
        void Write(float y)
        {
            float less = 1;
            List<string> Broken((string words, int size, string letter) s) => LastPage.Lines(s.words, (int)(s.size * less), 1000 - (s.letter == null ? 0 : 70));
            while (less > 0.6f && y + said.Sum(s => Broken(s).Count * ((int)(s.size * less) + 5)) > LastPage.High - 45) less -= 0.05f;
            foreach (var s in said)
            {
                float from = Side + 10 + (s.letter == null ? 0 : 60);
                int size = (int)(s.size * less);
                if (s.letter != null) paper.Write(page, Side + 10, y, 60, s.letter, size);
                foreach (var line in Broken(s)) { paper.Write(page, from, y, 1000, line, size); y += size + 5; }
            }
        }
        string more = PrintLine.Rolled(reach.name) ? " 찍은 천은 말아서 작업대 옆 상자에 두었다." : "";
        void Tale() { if (Favours.Story(reach.name) is { } story) Say(story, 54); }
        if (!known) { Say(Beats.Line(reach, all) + more, 66); Say("아직 가까이 가 보지 못했다. 가서 보면 여기에 그린다.", 60); Tale(); Write(Top + 30); return; }

        if (!drawn.TryGetValue(reach.name, out var sheet)) drawn[reach.name] = sheet = Survey(centre, metres, map.ground);
        static bool InBrook(string name) => name is Beats.Run or Beats.Bend; // the two pictures of the brook lie side by side: a fish on both is drawn on both
        var here = all.Where(c => Spots.Noted(c) && (Beats.Of(c) is { } of && (of == reach.name || InBrook(of) && InBrook(reach.name))) && sheet.Holds(new Vector2(c.x, c.z))).ToList();
        var groups = Spots.Gathered(here, metres / 9);
        var field = LastPage.Box(page, Side, Top, Wide, High);
        field.generateVisualContent += c => { foreach (var kind in sheet.strokes.GroupBy(s => (s.strong, s.thick))) Pen(c.painter2D, kind.Select(s => s.line), kind.Key.strong, kind.Key.thick); };
        float fish = Long(here.Count);
        var marks = Marks(here, sheet, fish);
        // Each of its own, or the painter's triangles for all of it would be more than one drawing may have.
        LastPage.Box(page, Side, Top, Wide, High).generateVisualContent += c =>
        {
            for (int i = 0; i < marks.Count; i++) Swims(c.painter2D, marks[i], here[i].hours, here[i].kg, fish);
            foreach (var g in groups) Pen(c.painter2D, new[] { Round(g, here, marks) }, 0.8f, 3);
        };
        // What was seen through the box: how deep it was there, and a fish left hollow for one only seen.
        var bare = new HashSet<Beds.Look>(); // no room for their figure: a cross alone would tell nothing
        var looked = Beds.All.Where(l => sheet.Holds(new Vector2(l.x, l.z))).ToList();
        LastPage.Box(page, Side, Top, Wide, High).generateVisualContent += c => { foreach (var l in looked) { var at = sheet.On(new Vector2(l.x, l.z)); if (bare.Contains(l)) continue; if (l.kind != null) Swims(c.painter2D, at, l.hours, 0.5f, fish * 1.1f, false); else Pen(c.painter2D, new[] { new[] { at - new Vector2(5, 5), at + new Vector2(5, 5) }, new[] { at - new Vector2(5, -5), at + new Vector2(5, -5) } }, 0.9f, 3.5f); } };
        var (contour, guess) = Soundings(sheet, looked);
        LastPage.Box(page, Side, Top, Wide, High).generateVisualContent += c => { Pen(c.painter2D, guess, 0.45f, 2.2f); Pen(c.painter2D, contour, 0.85f, 3); };
        var taken = marks.Select(m => new Rect(m.x - fish / 2, m.y - fish / 3, fish, fish * 0.66f)).ToList();
        // A word stands on the side of its thing where it covers least: never another word or a fish.
        bool Put(string words, float w, float h, int size, IEnumerable<Vector2> spots)
        {
            Rect? best = null;
            float least = float.MaxValue;
            foreach (var at in spots)
            {
                var spot = new Rect(at, new Vector2(w, h));
                if (!Sheet.In(spot.min) || !Sheet.In(spot.max) || taken.Exists(t => t.Overlaps(spot))) continue;
                float over = sheet.strokes.Sum(s => s.line.Count(spot.Contains) * s.strong) + contour.Sum(s => s.Count(spot.Contains));
                if (over < least - 0.5f) (best, least) = (spot, over);
            }
            if (best is not { } to) return false;
            taken.Add(size == NameSize ? new Rect(to.x - 16, to.y, to.width + 32, to.height) : to); // two names side by side read as one
            paper.Write(field, to.x, to.y, w * 1.5f, words, size); // in one line: Write takes the hand for wider than it is
            return true;
        }
        for (int i = 0; i < groups.Count; i++)
        {
            var ring = Round(groups[i], here, marks);
            var mid = (ring[0] + ring[15]) / 2;
            Put(Letter(i), 44, 60, 64, ring.Select(p => p + (p - mid).normalized * 36 - new Vector2(20, 34)));
        }
        foreach (var l in looked) { var half = l.kind != null ? new Vector2(fish / 2, fish / 3) : new Vector2(12, 12); taken.Add(new Rect(sheet.On(new Vector2(l.x, l.z)) - half, half * 2)); }
        foreach (var l in looked) { var at = sheet.On(new Vector2(l.x, l.z)); string deep = Beds.Figure(l); float w = LastPage.Long(deep, 44) * 0.9f; if (!Put(deep, w, 44, 44, new Vector2[] { new(-w / 2, 16), new(-w / 2, -60), new(l.kind != null ? fish * 0.7f : 26, -22), new(-w - (l.kind != null ? fish * 0.7f : 26), -22), new(14, 10), new(-w - 14, 10), new(14, -54), new(-w - 14, -54) }.Select(o => at + o)) && l.kind == null) bare.Add(l); }
        foreach (var name in sheet.names)
        {
            float w = LastPage.Long(name.words, NameSize) * 0.85f;
            if (name.words == Deep) { Put(Deep, w, 58, NameSize, new Vector2[] { new(0, 0), new(0, 45), new(0, -45), new(0, 90), new(0, -90) }.Select(o => name.at + o).Where(o => sheet.height(sheet.Back(o)) < -4).Select(o => o - new Vector2(w / 2, 29))); continue; } // it names the water it stands on
            Put(name.words, w, 58, NameSize, new Vector2[] { new(20, -29), new(-w - 20, -29), new(-w / 2, -82), new(-w / 2, 26), new(28, -88), new(-w - 28, -88), new(28, 34), new(-w - 28, 34), new(66, -29), new(-w - 66, -29) }.Select(o => name.at + o));
        }
        // How far that is, on foot.
        bool brook = metres < 60;
        float bar = (brook ? 7 : 35) * Wide / metres;
        LastPage.Box(page, Side + Wide - bar - 8, Top + High + 18, bar, 16).generateVisualContent += c => Pen(c.painter2D, new[] { new Vector2[] { new(0, 8), new(bar, 8) }, new Vector2[] { new(0, 0), new(0, 16) }, new Vector2[] { new(bar, 0), new(bar, 16) } }, 0.7f, 2.5f);
        paper.Write(page, Side + Wide - bar - 158, Top + High - 6, 260, brook ? "열 걸음" : "쉰 걸음", 50);

        Say(Beats.Line(reach, all) + more, LineSize);
        for (int i = 0; i < groups.Count; i++) Say(Spots.Line(groups[i]), LineSize, Letter(i));
        if (Beds.Line(looked) is { } seen) Say(seen, 56);
        if (Beds.Plumbed(looked, contour.Count > 0) is { } sounded) Say(sounded, 56);
        var own = all.Where(c => Beats.Of(c) == reach.name).ToList();
        int old = own.Count(c => !Spots.Noted(c)), off2 = own.Count(c => Spots.Noted(c) && !here.Contains(c));
        if (here.Count == 0) Say("여기서 낚으면 문 자리마다 물고기를 하나씩 그려 넣는다.", 56);
        if (old > 0) Say($"먼저 낚은 {Diary.Many(old)}는 자리를 적어 두지 않았다.", 54);
        if (off2 > 0) Say($"{Diary.Many(off2)}는 이 그림 밖에서 물었다.", 54);
        Tale();
        Write(Top + High + 64);
    }

    /// The traveller's own depth lines, from three soundings on, between them, the beds seen and the shore; only over water. The one of two metres stands there already. And what is left of the guess beyond them.
    static (List<Vector2[]> own, List<Vector2[]> guess) Soundings(Sheet sheet, List<Beds.Look> looked)
    {
        List<Vector2[]> On(IEnumerable<(Vector2 a, Vector2 b)> lines) => lines.Select(s => new[] { sheet.On(s.a), sheet.On(s.b) }).ToList();
        if (looked.Count(l => l.foot != null) < 3) return (new(), On(sheet.guess));
        var points = looked.Select(l => (new Vector2(l.x, l.z), l.deep)).Concat(sheet.shore.Select(p => (p, 0f))).ToList();
        var sounded = DepthLines.Sounded(points, 45);
        return (On(DepthLines.Between(sounded, Beds.First, Beds.Step).Where(s => sheet.height((s.a + s.b) / 2) < 0).Select(s => (s.a, s.b))), On(sheet.guess.Where(s => !DepthLines.Holds(sounded, (s.a + s.b) / 2))));
    }

    static string Letter(int i) => i == 0 ? "ㄱ" : "ㄴ";

    // ---- the fish

    /// Where each is drawn: on its spot, or beside it in the water when another lies there already.
    static List<Vector2> Marks(List<Catch> here, Sheet sheet, float fish)
    {
        var marks = new List<Vector2>();
        bool Wet(Vector2 at) { var p = sheet.Back(at); float y = sheet.height(p); return y < 0 || !float.IsNaN(Brook.Level(new Vector3(p.x, y + 0.3f, p.y))); }
        foreach (var c in here)
        {
            var spot = sheet.On(new Vector2(c.x, c.z));
            var (best, least) = (spot, float.MaxValue);
            for (int i = 0; i < 40 && least > 0; i++)
            {
                var at = spot + new Vector2(Mathf.Cos(i * 2.4f), Mathf.Sin(i * 2.4f)) * (6 * Mathf.Sqrt(i) * 1.6f);
                // How much it lies on others. On land is worse than on any fish.
                float over = marks.Sum(m => Mathf.Max(0, 1 - Mathf.Abs(m.x - at.x) / (fish * 0.95f)) * Mathf.Max(0, 1 - Mathf.Abs(m.y - at.y) / (fish * 0.5f)));
                foreach (float end in new[] { -0.4f * fish, 0, 0.4f * fish }) if (!Wet(at + new Vector2(end, 0))) over += 100;
                if (over < least) (best, least) = (at, over);
            }
            marks.Add(best);
        }
        return marks;
    }

    /// A small fish, filled, longer for a heavy one.
    static void Swims(Painter2D pen, Vector2 at, double hours, float kg, float fish, bool full = true)
    {
        float half = fish * Mathf.Lerp(0.38f, 0.6f, Mathf.InverseLerp(0.1f, 3, kg)), turn = (Pencil.Roll((int)(hours * 60), 7) - 0.5f) * 0.7f;
        Vector2 P(float x, float y) => at + new Vector2(x * Mathf.Cos(turn) - y * Mathf.Sin(turn), x * Mathf.Sin(turn) + y * Mathf.Cos(turn)) * half;
        if (!full) // point by point: a stroke that begins with a curve is drawn from the corner of the sheet
        {
            Vector2 Side(int i, int s) => P(-1 + 1.6f * i / 8, s * 0.31f * Mathf.Sin(Mathf.PI * i / 8));
            Pen(pen, new[] { Enumerable.Range(0, 9).Select(i => Side(i, -1)).Concat(new[] { P(1.05f, -0.42f), P(1.05f, 0.42f) }).Concat(Enumerable.Range(0, 9).Select(i => Side(8 - i, 1))).ToArray() }, 1, 3.5f);
            return;
        }
        pen.fillColor = Ink;
        pen.BeginPath();
        pen.MoveTo(P(-1, 0));
        pen.QuadraticCurveTo(P(-0.3f, -0.62f), P(0.6f, 0));
        pen.LineTo(P(1.05f, -0.42f));
        pen.LineTo(P(1.05f, 0.42f));
        pen.LineTo(P(0.6f, 0));
        pen.QuadraticCurveTo(P(-0.3f, 0.62f), P(-1, 0));
        pen.ClosePath();
        pen.Fill();
    }

    static Vector2[] Round(List<Catch> some, List<Catch> here, List<Vector2> marks)
    {
        var at = some.Select(c => marks[here.IndexOf(c)]).ToList();
        Vector2 low = new(at.Min(p => p.x), at.Min(p => p.y)), high = new(at.Max(p => p.x), at.Max(p => p.y)), mid = (low + high) / 2, half = (high - low) * 0.62f + new Vector2(30, 24);
        return Enumerable.Range(0, 31).Select(i => mid + new Vector2(Mathf.Cos(i * 0.215f) * half.x, Mathf.Sin(i * 0.215f) * half.y) * (1 + i * 0.002f)).ToArray(); // the hand comes round a little outside where it began
    }

    // ---- the pen

    static void Pen(Painter2D pen, IEnumerable<Vector2[]> lines, float strong, float thick)
    {
        (pen.strokeColor, pen.lineWidth, pen.lineCap, pen.lineJoin) = (new Color(Ink.r, Ink.g, Ink.b, strong), thick, LineCap.Round, LineJoin.Round);
        static Vector2 Hand(Vector2 p) => p + new Vector2(1.7f * Mathf.Sin(p.y * 0.055f) + 0.7f * Mathf.Sin(p.x * 0.19f), 1.7f * Mathf.Sin(p.x * 0.049f) + 0.7f * Mathf.Sin(p.y * 0.17f)); // no ruler
        pen.BeginPath();
        foreach (var line in lines) for (int i = 0; i < line.Length; i++) if (i == 0) pen.MoveTo(Hand(line[i])); else pen.LineTo(Hand(line[i]));
        pen.Stroke();
    }

    // ---- the place, once

    static Sheet Survey(Vector2 centre, float metres, Terrain ground)
    {
        var s = new Sheet { centre = centre, metres = metres };
        var data = ground.terrainData;
        var origin = ground.transform.position;
        float Height(Vector2 p) => data.GetInterpolatedHeight((p.x - origin.x) / data.size.x, (p.y - origin.z) / data.size.z) + origin.y;
        s.height = Height;
        float scale = Wide / metres;
        var full = new HashSet<Vector2Int>(); // squares of the paper with something in them
        bool Free(Vector2 at, float cell) => Sheet.In(at, 10) && full.Add(new Vector2Int((int)(at.x / cell), (int)(at.y / cell)) + new Vector2Int((int)cell * 1000, 0));
        var named = new Dictionary<string, Vector2>();
        void Call(string words, Vector2 at) // the one nearest the middle gets the name
        {
            if (!Sheet.In(at, 30)) return;
            var mid = new Vector2(Wide, High) / 2;
            if (!named.TryGetValue(words, out var was) || (at - mid).sqrMagnitude < (was - mid).sqrMagnitude) named[words] = at;
        }

        // The lake: its shore, and the lines where it is two, five and nine metres deep: the deeper two only guessed, till the traveller sounds there (Soundings).
        const int Nx = 86, Ny = 72;
        var h = new float[Nx + 1, Ny + 1];
        Vector2 Knot(float i, float j) => new(i * Wide / Nx, j * High / Ny);
        for (int i = 0; i <= Nx; i++) for (int j = 0; j <= Ny; j++) h[i, j] = Height(s.Back(Knot(i, j)));
        foreach (var (level, strong, thick) in new[] { (0f, 1f, 5f), (-2f, 0.7f, 3.2f), (-5f, 0, 0), (-9f, 0, 0) })
            for (int i = 0; i < Nx; i++)
                for (int j = 0; j < Ny; j++)
                {
                    var cut = new List<Vector2>();
                    void Edge(int a, int b, int c, int d) { float p = h[a, b] - level, q = h[c, d] - level; if (p > 0 != q > 0) cut.Add(Vector2.Lerp(Knot(a, b), Knot(c, d), p / (p - q))); }
                    Edge(i, j, i + 1, j); Edge(i + 1, j, i + 1, j + 1); Edge(i + 1, j + 1, i, j + 1); Edge(i, j + 1, i, j);
                    for (int k = 0; k + 1 < cut.Count; k += 2)
                    {
                        var up = new Vector2(h[i + 1, j] - h[i, j], h[i, j + 1] - h[i, j]).normalized;
                        if (level < 0) { if (strong > 0) { if ((i + j) % 4 != 3) s.Add(strong, thick, cut[k], cut[k + 1]); } else if ((i + j) % 4 < 2) s.guess.Add((s.Back(cut[k]), s.Back(cut[k + 1]))); if (level == -5) Call(Deep, cut[k] - up * 70); continue; }
                        var p = s.Back((cut[k] + cut[k + 1]) / 2);
                        if (!float.IsNaN(Brook.Level(new Vector3(p.x, 0.1f, p.y)))) continue; // where the brook runs in there is no shore across it
                        s.Add(strong, thick, cut[k], cut[k + 1]);
                        if (!s.shore.Exists(q => (q - p).sqrMagnitude < 36)) s.shore.Add(p);
                        s.Add(0.45f, 2.5f, cut[k] + up * 7, cut[k] + up * Mathf.Lerp(12, 26, Pencil.Roll(i * 97 + j, 1))); // the bank, in strokes that run up it
                    }
                }

        // The brook: its banks, the way it runs, long strokes where it is quick, and its stones.
        void Bank(Brook.Node[] run, int side)
        {
            var line = new List<Vector2>();
            void End() { if (line.Count > 1) s.Add(1, 5, line.ToArray()); line.Clear(); }
            foreach (var k in run)
            {
                var p = k.at + new Vector2(k.along.y, -k.along.x) * (k.half * side);
                var at = s.On(p);
                if (!Sheet.In(at) || k.fan > 0.99f && Height(p) < -0.1f || Brook.InPool(new Vector3(p.x, k.level, p.y))) End(); else line.Add(at);
            }
            End();
        }
        foreach (var run in new[] { Brook.Down, Brook.Up }) if (run == Brook.Down || metres > 60) { Bank(run, 1); Bank(run, -1); }
        const float Gap = 40;
        for (float x = Gap / 2; x < Wide; x += Gap / 2)
            for (float y = Gap / 2; y < High; y += Gap / 2)
            {
                var at = new Vector2(x + (Pencil.Roll((int)(x + y * 7), 3) - 0.5f) * 14, y + (Pencil.Roll((int)(x + y * 7), 4) - 0.5f) * 14);
                var p = s.Back(at);
                float high = Height(p);
                if (high < 0.05f) continue;
                var run = Brook.Drift(new Vector3(p.x, high + 0.3f, p.y)) / Mathf.Max(0.1f, Stream.Flow);
                if (run.magnitude < 0.1f || !Free(at, Gap)) continue;
                var way = new Vector2(run.x, -run.z).normalized;
                float far = Mathf.Lerp(7, 46, run.magnitude / 1.5f);
                var tip = at + way * far;
                s.Add(0.75f, 3.6f, at, tip);
                if (run.magnitude > 0.45f) { var aside = new Vector2(-way.y, way.x); s.Add(0.75f, 3.6f, tip - way * 9 + aside * 6, tip, tip - way * 9 - aside * 6); }
            }
        void Stone(Vector2 at, float r, int n)
        {
            s.Add(0.75f, 4, Enumerable.Range(0, 10).Select(i => at + new Vector2(Mathf.Cos(i * 0.698f), Mathf.Sin(i * 0.698f)) * (r * (0.82f + 0.36f * Pencil.Roll(n, i % 9)))).ToArray());
            s.Add(0.5f, 2.5f, at + new Vector2(-r * 0.1f, r * 0.6f), at + new Vector2(r * 0.6f, r * 0.05f));
        }
        if (UnityEngine.Object.FindAnyObjectByType<Stream>() is { rocks: not null } stream)
            for (int i = 0; i < stream.rocks.Length; i++)
            {
                var r = stream.rocks[i];
                var at = s.On(new Vector2(r.x, r.z));
                if (r.y * scale < 5 || !Sheet.In(at, 12)) continue;
                Stone(at, r.y * scale, i);
                if (r.y > 0.35f) Call("바위", at);
            }
        // The pool under the fall: its rim, and the wall the water comes down.
        if (metres < 60 || s.Holds(Brook.Place(0, Brook.PoolOut)))
        {
            var rim = new List<Vector2>();
            Vector2 middle = Brook.Place(0, Brook.PoolOut);
            for (int i = 0; i <= 60; i++)
            {
                var way = new Vector2(Mathf.Cos(i * Mathf.PI / 30), Mathf.Sin(i * Mathf.PI / 30));
                float r = 1;
                while (r < 16 && Brook.InPool(new Vector3(middle.x + way.x * r, Brook.Floor, middle.y + way.y * r))) r += 0.1f;
                if (s.On(middle + way * r) is var at && Sheet.In(at)) rim.Add(at);
                else { if (rim.Count > 1) s.Add(1, 5, rim.ToArray()); rim.Clear(); }
            }
            if (rim.Count > 1) s.Add(1, 5, rim.ToArray());
            for (float a = -9; a <= 9; a += 0.6f)
            {
                Vector2 foot = s.On(Brook.Place(a, Brook.WallAt(a))), back = s.On(Brook.Place(a + 0.5f, Brook.WallAt(a) - (Mathf.Abs(a) < 1.5f ? 3 : 1.6f)));
                if (Sheet.In(foot) && Sheet.In(back)) s.Add(0.6f, 3, foot, back);
            }
            Call("폭포", s.On(Brook.Place(0, -2.5f)));
        }

        // What grows and lies in the water, and the firs on the land.
        if (UnityEngine.Object.FindAnyObjectByType<Shallows>() is { } shallows)
        {
            foreach (var h2 in shallows.haunts ?? Array.Empty<Shallows.Haunt>())
            {
                Vector2 a = s.On(h2.from), b = s.On(h2.to);
                if (!Sheet.In(a, 10) || !Sheet.In(b, 10)) continue;
                var along = (b - a).normalized;
                var aside = new Vector2(-along.y, along.x);
                switch (h2.kind)
                {
                    case Shallows.Holds.Timber when (b - a).magnitude < 12: // a trunk that stands, with its stubs
                        for (int i = 0; i < 3; i++) { var way = new Vector2(Mathf.Cos(i * 1.05f + 0.3f), Mathf.Sin(i * 1.05f + 0.3f)) * 11; s.Add(0.8f, 3.5f, a - way, a + way); }
                        Call("물에 선 나무", a);
                        break;
                    case Shallows.Holds.Timber:
                        s.Add(0.8f, 6, a, b);
                        for (float d = 0.3f; d < 1; d += 0.17f) { var on = Vector2.Lerp(a, b, d); float out2 = 20 * (1.3f - d); s.Add(0.6f, 3, on + (along * 0.6f + aside) * out2, on, on + (along * 0.6f - aside) * out2); }
                        Call("쓰러진 나무", (a + b) / 2);
                        break;
                    case Shallows.Holds.Stones:
                        for (int i = 0; i < 3; i++) Stone(Vector2.Lerp(a, b, i / 2f) + aside * ((i % 2 - 0.5f) * 8), 9 + 4 * (i % 2), i);
                        Call("큰 바위", (a + b) / 2);
                        break;
                    default:
                        s.Add(0.7f, 3.5f, a, b);
                        // Short strokes down the deep side.
                        if (Height(s.Back(a + aside * 10)) > Height(s.Back(a - aside * 10))) aside = -aside;
                        for (float d = 5; d < (b - a).magnitude; d += 11) s.Add(0.6f, 3, a + along * d, a + along * d + aside * 11);
                        Call("깊어지는 턱", (a + b) / 2);
                        break;
                }
            }
            foreach (var plant in shallows.stands ?? Array.Empty<Shallows.Stand>())
            {
                var at = s.On(new Vector2(plant.at.x, plant.at.z));
                if (!Free(at, 30)) continue;
                var kind = shallows.plants[plant.plant].kind;
                if (kind <= Shallows.Kind.Sedge) { s.Add(0.65f, 3, at + new Vector2(-7, -9), at + new Vector2(-6, 5)); s.Add(0.65f, 3, at + new Vector2(0, -18), at + new Vector2(0, 5)); s.Add(0.65f, 3, at + new Vector2(7, -13), at + new Vector2(6, 5)); }
                else if (kind == Shallows.Kind.Lily) s.Add(0.65f, 3, Enumerable.Range(0, 8).Select(i => at + new Vector2(Mathf.Cos(i * 0.8f) * 9, Mathf.Sin(i * 0.8f) * 6)).Append(at).ToArray());
                else s.Add(0.55f, 3, at + new Vector2(-8, 4), at + new Vector2(-3, -4), at + new Vector2(2, 4), at + new Vector2(8, -4));
                Call(kind <= Shallows.Kind.Sedge ? "갈대" : kind == Shallows.Kind.Lily ? "연잎" : "물풀", at);
            }
        }
        {
            var woods = UnityEngine.Object.FindAnyObjectByType<Wildlife>()?.Woods ?? new Thicket(ground);
            var near = new List<int>();
            woods.Near(new Vector3(centre.x, 0, centre.y), metres * 0.66f, near);
            foreach (int i in near)
            {
                var at = s.On(new Vector2(woods.At(i).x, woods.At(i).z));
                if (!woods.IsTree(i) || !Sheet.In(at, 24) || !Free(at, 62)) continue;
                s.Add(0.4f, 2.5f, at + new Vector2(0, 14), at + new Vector2(0, -16), at + new Vector2(-9, 6));
                s.Add(0.4f, 2.5f, at + new Vector2(0, -16), at + new Vector2(9, 6));
                s.Add(0.4f, 2.5f, at + new Vector2(-8, -1), at + new Vector2(0, -8), at + new Vector2(8, -1));
            }
        }
        foreach (var mouth in Rill.Mouths) { var at = s.On(new Vector2(mouth.x, mouth.z)); if (Sheet.In(at, 20)) { s.Add(0.7f, 3.5f, at + new Vector2(-8, -8), at + new Vector2(0, -2), at + new Vector2(8, -8)); Call("물줄기", at); } }
        if (s.On(Camp) is var tent && Sheet.In(tent, 30))
        {
            s.Add(0.9f, 4, tent + new Vector2(-20, 13), tent + new Vector2(0, -15), tent + new Vector2(20, 13), tent + new Vector2(-20, 13));
            s.Add(0.9f, 4, tent + new Vector2(0, -15), tent + new Vector2(5, 13));
            Call("야영지", tent);
        }
        s.names.AddRange(named.Select(n => new Name { words = n.Key, at = n.Value }));
        return s;
    }
}
