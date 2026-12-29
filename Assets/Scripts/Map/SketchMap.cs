using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

/// The map the traveller draws in the notebook. Land near the way appears by itself, taken from the real terrain; a place looked at long enough from afar gets a faint sketch, and a visit its drawing and name.
/// A new place puts itself on the map with one line, from Start or Awake:
///   SketchMap.Place("산속 온천", transform.position, Marks.Spring, reach: 30, seen: 600);
public class SketchMap : MonoBehaviour
{
    struct Landmark { public string name, mark; public Vector3 at; public float reach, seen; public bool lamp; public Func<bool> been; }

    public Terrain ground;

    public Chart Chart { get; } = new();

    static readonly List<Landmark> landmarks = new();

    /// Metres to a dot and the land at the lower left corner of the spread, worked out from the places themselves when the world is built (Survey); and all of the land in faint strokes, packed.
    public float dot = 2.1f;
    public Vector2 corner = new(-2450, -990);
    public TextAsset faint;
    static float Scale = 2.1f, West, South;
    const float Margin = 46;
    const int W = LastPage.Wide * 2, H = LastPage.High;
    /// The page in dots, a place on it (y upwards), and back to the land.
    public static readonly Vector2 Size = new(W, H);
    public static Vector2 Dot(Vector3 at) => Dot(at.x, at.z);
    public static Vector3 At(Vector2 dot) => new(West + dot.x * Scale, 0, South + dot.y * Scale);

    static SketchMap self;
    /// Where a place with this name is, or null.
    public static Vector3? Where(string name) => landmarks.FindIndex(l => l.name == name) is var i and >= 0 ? landmarks[i].at : null;
    /// The places that have been seen or visited.
    public static List<Chart.Noted> Known => self ? self.Chart.Places : None;
    static readonly List<Chart.Noted> None = new();
    /// Where on the page the key to its signs stands, x and y of the lower left corner; the emptiest corner, chosen by Compose.
    public static Rect Key { get; private set; }

    const float Around = 130, First = 220, Look = 4, Beat = 0.5f; // metres of land seen around the way and at the start, seconds of looking, seconds between two glances

    readonly Dictionary<string, float> looked = new();
    readonly Queue<int> undrawn = new();
    readonly List<int> fresh = new(), near = new();
    readonly Pencil land = new(W, H), page = new(W, H);
    Texture2D shown;
    Transform eye;
    TerrainData data;
    Thicket woods;
    float wait;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => landmarks.Clear();

    /// `reach`: metres within which one has been there. `seen`: metres from which it shows over the land, 0 for a place nobody sees from afar; `at` should then be its top.
    /// `lamp`: it is seen by night and not by day. `been`: says whether it was visited in a journey saved before there was a map.
    public static void Place(string name, Vector3 at, string mark, float reach = 40, float seen = 0, bool lamp = false, Func<bool> been = null)
    {
        landmarks.RemoveAll(l => l.name == name);
        landmarks.Add(new Landmark { name = name, at = at, mark = mark, reach = reach, seen = seen, lamp = lamp, been = been });
    }

    void Start()
    {
        Begin();
        Save.Part("map", Chart.Keep, k =>
        {
            Chart.Restore(k);
            looked.Clear();
            undrawn.Clear();
            Bare();
            foreach (int cell in Chart.Land) undrawn.Enqueue(cell);
        }, k => Chart.Moved(k, p => { var to = global::Land.At(new Vector3(p.x, 0, p.y), out _); return new Vector2(to.x, to.z); }));
    }

    public void Begin()
    {
        self = this;
        (Scale, West, South) = (dot, corner.x, corner.y);
        data = ground.terrainData;
        eye = GetComponentInChildren<Camera>().transform;
        var (names, marks, seen) = (new[] { "야영지", "잠긴 나무", "바람 고개", "거울 못", "대피소", "북벽", "정상" }, new[] { Marks.Tent, Marks.Drowned, Marks.BentTree, Marks.Pond, Marks.Hut, Marks.Wall, Marks.Cairn }, new[] { 0, 900, 1500, 0, 2500, 0, 4000f });
        foreach (var s in FindAnyObjectByType<Places>().spots)
        {
            int i = (int)s.place;
            Place(names[i], s.at + Vector3.up * (s.place == global::Place.Summit ? 2 : 5), marks[i], s.reach, seen[i], s.place == global::Place.Shelter, () => Places.Has(s.place));
        }
        Place("폭포", new Vector3(Brook.Foot.x + Brook.Face.x * 3, Brook.Lip - 4, Brook.Foot.y + Brook.Face.y * 3), Marks.Falls, 45, 1600);
        Place(Goals.Stream, On(Array.FindLast(Brook.Down, k => k.deep > 0.7f).at), Marks.Stream, 25, been: () => Angler.Catches.Exists(c => c.where == Goals.Stream)); // the pool the path leads to
        Place("섬", On(Island.Centre) + Vector3.up * 4, Marks.Island, 28, 900);
        if (GameObject.Find("Practice cliff") is { } cliff) Place("연습 절벽", cliff.transform.position + Vector3.up * 6, Marks.Crag, 16, 160);
        Bare();
    }

    /// When the world is built: which land the pages show, and all of it as one knows a country by hearsay, for `faint`. Without that a goal far off would lie on white paper.
    public byte[] Survey()
    {
        faint = null;
        Begin();
        var places = landmarks.Select(l => new Vector2(l.at.x, l.at.z)).Concat(global::Land.Small ? new Vector2[0] : new[] { Tarn.Centre, Basins.Main.At }).Append(Brook.Mouth).ToList(); // the tarn and the springs tell of themselves only in play
        (dot, corner) = Spread.Of(places, LastPage.Wide, H, Landscape.Size / 2);
        Begin();
        for (int cell = 0; cell < Chart.Side * Chart.Side; cell++) Draw(cell);
        var all = (byte[])land.Sheet.Clone();
        Array.Clear(land.Sheet, 0, land.Sheet.Length);
        // The shore and the brook stand out from the woods and slopes: by them one finds one's way.
        for (int cell = 0; cell < Chart.Side * Chart.Side; cell++) Draw(cell, true);
        for (int i = 0; i < all.Length; i++) land.Sheet[i] = (byte)Mathf.Max(all[i] * 0.24f, land.Sheet[i] * 0.55f);
        using var packed = new MemoryStream();
        using (var deflate = new DeflateStream(packed, System.IO.Compression.CompressionLevel.Optimal, true)) deflate.Write(land.Sheet, 0, land.Sheet.Length);
        return packed.ToArray();
    }

    /// The page before anything is known.
    void Bare()
    {
        Array.Clear(land.Sheet, 0, land.Sheet.Length);
        if (!faint) return;
        using var strokes = new DeflateStream(new MemoryStream(faint.bytes), CompressionMode.Decompress);
        for (int at = 0, n; at < land.Sheet.Length && (n = strokes.Read(land.Sheet, at, land.Sheet.Length - at)) > 0;) at += n;
    }

    Vector3 On(Vector2 p) => new(p.x, Height(p.x, p.y), p.y);
    float Height(float x, float z) => data.GetInterpolatedHeight(x / Landscape.Size + 0.5f, z / Landscape.Size + 0.5f) + Landscape.Bottom;

    void Update()
    {
        if (Time.timeScale == 0 || !Save.Open) return;
        if ((wait -= Time.deltaTime) < 0) { wait = Beat; Glance(); }
        // A few squares at a time, so that opening the book costs little.
        double until = Time.realtimeSinceStartupAsDouble + 0.0006;
        while (undrawn.Count > 0 && Time.realtimeSinceStartupAsDouble < until) Draw(undrawn.Dequeue());
    }

    void Learn(Vector3 at, float reach)
    {
        fresh.Clear();
        Chart.See(at.x, at.z, reach, fresh);
        foreach (int cell in fresh) undrawn.Enqueue(cell);
    }

    /// What is around now, and what is being looked at.
    public void Glance()
    {
        var p = transform.position;
        Learn(p, Chart.Empty ? First : Around);
        Chart.Walk(p.x, p.z, Save.Clock());
        foreach (var l in landmarks)
        {
            if (Chart.Visited(l.name)) continue;
            if ((p - l.at).sqrMagnitude < l.reach * l.reach) { if (Chart.Note(l.name, true, When())) Arrived(l.name); }
            else if (l.been != null && l.been()) { Chart.Note(l.name, true); Learn(l.at, First); }
            else if (!Chart.Seen(l.name) && InView(l))
            {
                looked.TryGetValue(l.name, out float so);
                looked[l.name] = so + Beat;
                // Before the first fish the words belong to the fishing: the place is drawn all the same, and its mark shows it.
                if (so + Beat >= Look && Chart.Note(l.name, false) && Angler.Catches.Count > 0) Hint.Once("saw " + l.name, $"저기 보이는 곳, {l.name}. 지도에 옅게 그려 두었다   M  지도");
            }
        }
    }

    void Arrived(string name)
    {
        if (name is "야영지" or Goals.Stream) return; // where every journey begins; and where Goals.Beside has the words, for the rod in the hand
        var (words, next) = Goals.Onward.TryGetValue(name, out var told) ? told : ($"{name}에 닿았다", null);
        Hint.Once("at " + name, words);
        if (next != null && TryGetComponent<Guide>(out var guide)) guide.Hear(next);
    }

    bool InView(Landmark l)
    {
        var to = l.at - eye.position;
        float clear = l.seen * (1 - 0.7f * Weather.Now.Rain) * (1 - 0.8f * Day.Mist);
        if (l.lamp != Day.IsNight || to.magnitude > clear || Vector3.Angle(eye.forward, to) > 13) return false;
        // The last metres are the place itself.
        return !Physics.Raycast(eye.position + to.normalized, to, to.magnitude - 25, ~0, QueryTriggerInteraction.Ignore);
    }

    static string When()
    {
        double hours = Save.Clock();
        var sky = Weather.Now;
        string weather = sky.Rain > 0.5f ? "비" : sky.Rain > 0.05f ? "이슬비" : Day.Mist > 0.4f ? "안개" : sky.Steam > 0.3f ? "비 갠 뒤" : sky.Cloud > 0.5f ? "흐림" : Day.IsNight ? "별 많음" : "맑음";
        return $"{(int)(hours / 24) + 1}일째 {Diary.PartOf(hours)}, {weather}";
    }

    // --- the drawing

    static Vector2 Dot(float x, float z) => new((x - West) / Scale, (z - South) / Scale);

    /// The hand shakes: the same amount at the same spot, so that lines still meet.
    static Vector2 Shake(Vector2 p, float by, float seed) => p + new Vector2(Mathf.PerlinNoise(p.x / 23 + seed, p.y / 23 + 40) - 0.5f, Mathf.PerlinNoise(p.x / 23 + 90, p.y / 23 + seed) - 0.5f) * by;

    public static bool Inside(Vector2 p) => p.x > Margin && p.x < W - Margin && p.y > Margin && p.y < H - Margin;

    void Draw(int cell, bool water = false)
    {
        const float part = Chart.Cell / 4;
        float x0 = cell % Chart.Side * Chart.Cell - Chart.Half, z0 = cell / Chart.Side * Chart.Cell - Chart.Half;
        var middle = Dot(x0 + Chart.Cell / 2, z0 + Chart.Cell / 2);
        if (!Inside(middle)) return;

        // The shore twice, as one feels for a line, and two fainter ones that follow it under the water.
        var h = new float[25];
        for (int i = 0; i < 25; i++) h[i] = Height(x0 + i % 5 * part, z0 + i / 5 * part);
        for (int i = 0; i < 16; i++)
        {
            int c = i / 4 * 5 + i % 4;
            float x = x0 + i % 4 * part, z = z0 + i / 4 * part;
            void Edge(float level, float thick, float dark, float shake, float seed)
            {
                Span<Vector2> cut = stackalloc Vector2[4];
                int n = 0;
                void Side(ref Span<Vector2> cut, float a, float b, float ax, float az, float bx, float bz)
                {
                    if (a < level == b < level) return;
                    float t = (level - a) / (b - a);
                    cut[n++] = Shake(Dot(Mathf.Lerp(ax, bx, t), Mathf.Lerp(az, bz, t)), shake, seed);
                }
                Side(ref cut, h[c], h[c + 1], x, z, x + part, z);
                Side(ref cut, h[c + 1], h[c + 6], x + part, z, x + part, z + part);
                Side(ref cut, h[c + 6], h[c + 5], x + part, z + part, x, z + part);
                Side(ref cut, h[c + 5], h[c], x, z + part, x, z);
                for (int k = 0; k + 1 < n; k += 2) land.Line(cut[k], cut[k + 1], thick, dark);
            }
            Edge(0, 2.3f, 0.85f, 3, 7);
            Edge(0, 1.3f, 0.45f, 5, 31);
            if (Mathf.PerlinNoise(x / 70, z / 70 + 9) > 0.42f) Edge(-4, 1.2f, 0.34f, 5, 3);
            if (Mathf.PerlinNoise(x / 60 + 5, z / 60) > 0.5f) Edge(-13, 1.1f, 0.22f, 6, 3);
        }

        if (!water) Country(cell, x0, z0, middle);

        foreach (var run in new[] { Brook.Up, Brook.Down })
            for (int i = 0; i + 10 < run.Length; i += 10)
            {
                var p = run[i].at;
                if (p.x < x0 || p.x >= x0 + Chart.Cell || p.y < z0 || p.y >= z0 + Chart.Cell) continue;
                Vector2 a = Dot(p.x, p.y), b = Dot(run[i + 10].at.x, run[i + 10].at.y), off = new Vector2(-(b - a).y, (b - a).x).normalized * 1.9f;
                land.Line(Shake(a + off, 3, 5), Shake(b + off, 3, 5), 1.5f, 0.75f);
                land.Line(Shake(a - off, 3, 5), Shake(b - off, 3, 5), 1.2f, 0.5f);
            }
    }

    /// Slopes and woods.
    void Country(int cell, float x0, float z0, Vector2 middle)
    {
        var mid = new Vector3(x0 + Chart.Cell / 2, 0, z0 + Chart.Cell / 2);
        woods ??= FindAnyObjectByType<Wildlife>()?.Woods ?? new Thicket(ground);
        woods.Near(mid, Chart.Cell * 0.56f, near);
        int firs = near.Count(k => woods.IsTree(k));

        // Hachures run down the slope, the closer and heavier the steeper it is, and darker on the side away from the light in the upper left.
        float steepest = 0;
        for (int i = 0; i < 6; i++)
        {
            float x = x0 + (i % 3 + Pencil.Roll(cell, 10 + i)) / 3 * Chart.Cell, z = z0 + (i / 3 + Pencil.Roll(cell, 20 + i)) / 2 * Chart.Cell;
            if (Height(x, z) < 0.8f) continue;
            var down = new Vector2(Height(x - 9, z) - Height(x + 9, z), Height(x, z - 9) - Height(x, z + 9)) / 18;
            float slope = down.magnitude, steep = Mathf.InverseLerp(0.25f, 1.3f, slope);
            steepest = Mathf.Max(steepest, steep);
            if (steep <= 0 || Pencil.Roll(cell, 30 + i) > 0.25f + steep * 1.3f) continue;
            down /= slope;
            float shade = 0.5f + 0.5f * Vector2.Dot(down, new Vector2(0.7f, -0.7f)), dark = Mathf.Lerp(0.2f, 0.85f, steep * (0.3f + 0.7f * shade) + 0.25f * shade);
            var from = Dot(x, z);
            var to = from + down * Mathf.Lerp(6, 14, steep);
            var bend = (from + to) / 2 + new Vector2(-down.y, down.x) * (Pencil.Roll(cell, 40 + i) - 0.5f) * 3;
            land.Line(from, bend, 1.1f + 0.9f * steep * shade, dark);
            land.Line(bend, to, 1.1f + 0.7f * steep * shade, dark, 0.8f);
        }

        // One small fir stands for a dozen.
        if (firs > 5 && steepest < 0.75f && Pencil.Roll(cell, 50) < firs / 16f)
        {
            var foot = middle + new Vector2(Pencil.Roll(cell, 51) - 0.5f, Pencil.Roll(cell, 52) - 0.8f) * 11;
            float s = 0.8f + 0.5f * Pencil.Roll(cell, 53);
            land.Draw("0,-1 0,14;-1,12 -4,8;1,12 4,8;-1,8 -5,3;1,8 5,3", foot, 0.6f, s);
        }
    }

    /// The whole map, filled in up to now, on a spread of the notebook.
    public void Fill(VisualElement root, LastPage paper)
    {
        var words = Compose();
        var sheets = new[] { paper.Sheet(root, 0, true), paper.Sheet(root, LastPage.Wide, false) };
        var ink = LastPage.Box(root, 0, 0, W, H);
        ink.style.backgroundImage = shown;
        ink.style.unityBackgroundImageTintColor = new Color(0.13f, 0.125f, 0.13f);
        paper.Write(sheets[0], 100, 70, 800, "걸어 본 땅", 72);
        foreach (var (text, at, size) in Beside()) paper.Write(root, at.x, H - at.yMax, 900, text, size);
        foreach (var (name, note, at) in words)
        {
            const float whole = 900; // each row stays one line: Compose has made room for it
            float y = H - at.yMax;
            paper.Write(root, at.x, y, whole, name, NameSize);
            y += NameSize * 0.95f;
            if (note != "") foreach (var row in note.Split('\n')) { paper.Write(root, at.x, y, whole, row, NoteSize); y += NoteSize; }
        }
        if (TryGetComponent<Guide>(out var guide)) Guide.Mark(root, paper, guide.OnMap());
    }

    const int NameSize = 62, NoteSize = 44;

    /// The waters without a drawing, row by row under the heading, over mountains few will walk.
    static List<(string text, Rect at, int size)> Beside()
    {
        var rows = new List<(string, Rect, int)>();
        float y = 200;
        void Row(string text, int size, float high) { rows.Add((text, new Rect(100, H - y - high, Length(text) * size * 0.9f + 12, high), size)); y += high; }
        foreach (var (water, notes) in Diary.Undrawn(Angler.Catches))
        {
            Row(water, NameSize, NameSize * 1.1f);
            foreach (var note in notes) foreach (var line in LastPage.Lines(note, NoteSize, 820)) Row(line, NoteSize, NoteSize * 1.1f);
            y += 34;
        }
        return rows;
    }

    /// Puts the land, the way and the places together, and says where which words go.
    public List<(string name, string note, Rect at)> Compose()
    {
        while (undrawn.Count > 0) Draw(undrawn.Dequeue());
        land.Sheet.CopyTo(page.Sheet, 0);

        float gone = 0;
        foreach (var (a, b) in Chart.Trail())
        {
            Vector2 from = Dot(a.x, a.y), to = Dot(b.x, b.y);
            float far = (to - from).magnitude;
            for (; gone < far; gone += 7) if (Inside(Vector2.Lerp(from, to, gone / far))) page.Line(Vector2.Lerp(from, to, gone / far), Vector2.Lerp(from, to, gone / far), 2.4f, 0.8f);
            gone -= far;
        }

        var words = new List<(string, string, Rect)>();
        var marks = new List<(Landmark mark, Chart.Noted noted, Rect box)>();
        foreach (var noted in Chart.Places)
        {
            int i = landmarks.FindIndex(l => l.name == noted.name);
            if (i < 0) continue; // a place this version of the game does not have
            var at = Dot(landmarks[i].at.x, landmarks[i].at.z);
            marks.Add((landmarks[i], noted, new Rect(at.x - 22, at.y - 20, 44, 42)));
        }
        foreach (var (mark, noted, box) in marks)
        {
            page.Rub(box, noted.visited ? 0.2f : 0.5f);
            page.Draw(mark.mark, box.center, noted.visited ? 0.9f : 0.36f);
        }

        // Beside each drawing its words, where nothing else is and the fold does not run through them. Three rounds, so that the first placed make room for the last.
        var labels = marks.Where(m => m.noted.visited).Select(m =>
        {
            string note = m.noted.words ?? "";
            if (m.noted.name == "야영지") note = "낚싯대 받침" + (Moored(m.box.center) ? ", 배" : "") + (note == "" ? "" : "\n" + note);
            string fish = Diary.At(m.noted.name, Angler.Catches);
            if (fish != null) note += (note == "" ? "" : "\n") + fish;
            return (m.noted.name, note, m.box);
        }).ToList();
        // The key goes to the corner that is asked for least; the upper left has the heading.
        float Asked(Rect r) => marks.Sum(m => m.box.Overlaps(new Rect(r.x - 160, r.y - 60, r.width + 320, r.height + 120)) ? 1 : 0) + (Away is { } goal && r.Contains(goal) ? 4 : 0);
        Key = new[] { new Rect(W - KeyWide - 70, 70, KeyWide, KeyHigh), new Rect(70, 70, KeyWide, KeyHigh), new Rect(W - KeyWide - 70, H - KeyHigh - 70, KeyWide, KeyHigh) }.OrderBy(Asked).First();
        page.Rub(Key, 0.15f);
        // The red words of the guide keep their room as well.
        var red = new List<Rect>();
        if (TryGetComponent<Guide>(out var pencil))
            foreach (var (_, at, size, said, _) in pencil.OnMap())
                if (said != null && !Key.Contains(at)) red.Add(new Rect(at.x - size / 2, at.y - 30, size * 1.1f + 6 + Length(said) * Guide.Letters(size), 60));
        foreach (var r in red) page.Rub(new Rect(r.x + r.height, r.y, r.width - r.height, r.height), 0.15f);
        var places = new Rect[labels.Count];
        var notes = new string[labels.Count];
        for (int round = 0; round < 3; round++)
            for (int i = 0; i < labels.Count; i++)
            {
                var (name, whole, box) = labels[i];
                Rect best = default;
                float least = float.MaxValue;
                for (int k = 0; k < 32; k++)
                {
                    var c = box.center;
                    // In a tight spot the weather goes under the day.
                    int comma = whole.IndexOf(", ");
                    string note = k < 16 || comma < 0 ? whole : whole[..comma] + ",\n" + whole[(comma + 2)..];
                    var rows = note.Split('\n');
                    float wide = Mathf.Max(Length(name) * NameSize, rows.Max(Length) * NoteSize) * 0.9f + 12, high = note == "" ? NameSize * 1.1f : NameSize * 0.95f + NoteSize * (0.2f + rows.Length);
                    float y = (k % 8) switch { 0 => c.y - high / 2, 1 => c.y - high - 24, 2 => c.y + 26, 3 => c.y - high / 2 - 50, 4 => c.y - high / 2 + 25, 5 => c.y - high / 2 - 25, 6 => c.y - high / 2 + 50, _ => c.y - high / 2 + 75 };
                    var at = new Rect(k % 16 < 8 ? c.x + 32 : c.x - 32 - wide, y, wide, high);
                    float bad = k * 0.01f + (k < 16 ? 0 : 4000);
                    for (int j = 0; j < places.Length; j++) if (j != i) bad += Shared(at, places[j]) * 20;
                    bad += Shared(at, Key) * 20;
                    foreach (var r in red) bad += Shared(at, r) * 20;
                    foreach (var m in marks) bad += Shared(at, m.box) * 20 + (m.box != box && Off(at, m.box.center) < Off(at, c) + 30 ? 3000 : 0); // nearer to another drawing it would name that one
                    for (float u = at.xMin; u < at.xMax; u += 8) for (float v = at.yMin; v < at.yMax; v += 8) if (Inside(new Vector2(u, v))) bad += page.Sheet[(int)v * W + (int)u] * 0.05f;
                    bad += Shore(at) * 400; // by the shore and the brook one finds one's way: words are not to cut it
                    if (at.xMin < LastPage.Wide + 24 && at.xMax > LastPage.Wide - 24 || at.xMin < Margin || at.xMax > W - Margin || at.yMin < Margin || at.yMax > H - Margin) bad += 1e7f;
                    if (bad < least) (least, best, notes[i]) = (bad, at, note);
                }
                places[i] = best;
            }
        foreach (var (_, at, _) in Beside()) page.Rub(at, 0.2f);
        for (int i = 0; i < labels.Count; i++)
        {
            page.Rub(places[i], 0.2f);
            words.Add((labels[i].name, notes[i], places[i]));
        }
        // Where the mountains leave no room, words may lie close over a drawing: it is not rubbed out with the land.
        foreach (var (mark, noted, box) in marks) if (places.Any(r => r.Overlaps(box))) page.Draw(mark.mark, box.center, noted.visited ? 0.9f : 0.36f);

        if (!shown) shown = new Texture2D(W, H, TextureFormat.Alpha8, false);
        shown.LoadRawTextureData(page.Sheet);
        shown.Apply(false);
        return words;
    }

    public const float KeyWide = 520, KeyHigh = 290;
    Vector2? Away => TryGetComponent<Guide>(out var guide) && guide.GoalAt is { } at ? Dot(at) : null;
    /// The boat lies where the camp is drawn already.
    bool Moored(Vector2 camp) => TryGetComponent<Guide>(out var guide) && guide.Where(Goals.Boat) is { } at && (Dot(at) - camp).magnitude < Guide.Together;

    static float Length(string text) => text.Sum(c => c == ' ' ? 0.3f : c < 128 ? 0.42f : 0.72f);
    static float Off(Rect a, Vector2 p) => new Vector2(Mathf.Max(0, a.xMin - p.x, p.x - a.xMax), Mathf.Max(0, a.yMin - p.y, p.y - a.yMax)).magnitude;
    /// How much of the shore and the brook runs under the words, counted in cells of the page.
    int Shore(Rect r)
    {
        const int cell = 16;
        int wide = W / cell + 1, count = 0;
        if (line == null)
        {
            line = new bool[wide * (H / cell + 1)];
            var low = line.Select((_, i) => { var p = At(new Vector2(i % wide, i / wide) * cell); return Height(p.x, p.z) < 0; }).ToArray();
            for (int i = 0; i + wide + 1 < line.Length; i++) line[i] = low[i] != low[i + 1] || low[i] != low[i + wide];
            foreach (var k in Brook.Down) if (Dot(k.at.x, k.at.y) is var p && Inside(p)) line[(int)p.y / cell * wide + (int)p.x / cell] = true;
        }
        for (int y = Mathf.Max(0, (int)r.yMin / cell); y < Mathf.Min(H / cell, r.yMax / cell); y++)
            for (int x = Mathf.Max(0, (int)r.xMin / cell); x < Mathf.Min(wide - 1, r.xMax / cell); x++)
                if (line[y * wide + x]) count++;
        return count;
    }
    bool[] line;

    static float Shared(Rect a, Rect b) => Mathf.Max(0, Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin)) * Mathf.Max(0, Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin));

    void OnDestroy() { if (shown) Destroy(shown); }
}

/// Small drawings for places: strokes of points "x,y" about the middle, within some 22 dots to each side.
public static class Marks
{
    public const string
        Tent = "-19,-12 0,15 19,-12 -19,-12;0,15 4,-12;-3,19 0,15 3,19;-24,-14 -19,-12;24,-15 19,-12",
        Drowned = "-14,-9 -13,16;-13,6 -19,11;-13,1 -8,5;1,-12 0,20;0,9 6,14;0,3 -5,7;13,-9 14,13;14,5 19,9;-22,-11 -10,-10;-6,-14 8,-13;9,-10 21,-11;-14,-18 0,-17",
        BentTree = "-9,-17 -7,-6 -1,4 9,11;9,11 22,12;3,8 16,17;-3,2 12,4;12,4 20,7;7,10 18,9;-18,-17 -4,-18 8,-17",
        Pond = "-20,0 -13,8 1,10 14,7 21,0 13,-7 -1,-9 -14,-7 -20,0;-8,1 6,2;-3,-3 10,-2",
        Tarn = "-19,-9 -11,-3 2,-2 13,-4 20,-9 11,-15 -3,-17 -14,-14 -19,-9;-9,-9 3,-8;1,-12 11,-11;-22,0 -13,10 -7,6 1,19 7,11 12,13 22,-1;1,19 -1,8;12,13 11,4",
        Hut = "-16,-13 -16,3 16,3 16,-13 -16,-13;-20,2 0,17 20,2;-4,-13 -4,-3 4,-3 4,-13;9,10 9,18;10,20 14,23 11,26",
        Wall = "-21,-18 -18,4 -11,1 -9,15 -2,12 2,20 8,10 14,13 17,-2 22,-18;-11,1 -12,-14;-2,12 -4,-10;8,10 7,-12;2,4 1,-16;14,3 13,-15",
        Crag = "-14,-12 -12,2 -7,9 0,12 8,8 12,0 14,-12 -14,-12;-7,9 -6,-6;3,11 1,-2 5,-12;-12,-2 -6,-1;1,-2 13,-4",
        Cairn = "-22,-14 -9,0 0,-3 10,1 22,-15;-8,0 -7,5 7,5 8,0;-5,5 -4,10 5,10 5,5;-3,10 -2,14 3,14 3,10;-1,14 0,18 2,14",
        Falls = "-9,17 -9,-11;-5,18 -4,-13;0,17 0,-12;5,18 4,-13;9,17 9,-11;-19,19 -9,17;9,17 20,20;-16,-13 -9,-17 0,-15 9,-18 17,-13;-20,18 -18,-9;20,19 18,-9",
        Stream = "-22,9 -14,12 -7,8 0,3 8,4 15,0 22,-7;-22,-1 -14,2 -8,-2 0,-8 8,-7 14,-11 20,-17;-13,7 -7,3;0,-2 6,-2;12,-5 17,-10",
        Island = "-21,-4 -17,-11 -5,-15 9,-14 20,-8 21,0 15,4;-21,-4 -16,2;-8,-5 -8,12;-8,11 -13,5;-8,11 -3,5;-8,6 -14,-1;-8,6 -2,-1;7,-5 7,17;7,16 2,9;7,16 12,9;7,9 0,1;7,9 14,1",
        Spring = "-17,-8 -8,-3 8,-3 17,-8 8,-14 -8,-14 -17,-8;-8,2 -11,7 -6,12 -9,18;0,2 -3,8 2,13 -1,20;8,2 5,7 10,12 7,18";
}
