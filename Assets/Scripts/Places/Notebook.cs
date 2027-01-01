using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Diary;

/// The player's own notebook. The first spread is what they have seen and what tomorrow may bring (Diary). The next is the map (SketchMap). Then the fish: a drawing for each kind that was landed, with what was noted about it; a kind not met yet is an empty outline.
/// Journal lifts it to the eyes.
[RequireComponent(typeof(LastPage))]
public class Notebook : MonoBehaviour
{
    public const string Told = "N  수첩   지도, 물가 그림, 장비, 물고기   휠로 갈래 넘기기";
    public static readonly string[] Kinds = { "피라미", "무지개송어", "곤들매기", Angler.Catfish, "붕어", "잉어", "빙어", "쏘가리", "산천어", "열목어", Species.Silver, Species.Eel, Angler.Old, Species.Taimen };
    static readonly float[] Long = { 560, 800, 600, 740, 520, 800, 480, 660, 600, 740, 640, 820, 800, 860 }; // of the drawings; small fish are drawn small
    /// How many stand on each page. The two that are the only ones of their kind have a page each.
    static readonly int[] Share = { 2, 2, 2, 2, 2, 2, 1, 1 };
    public const int Spreads = 15, MapAt = 1, PlacesAt = 2, GearAt = 6, SeatAt = 7, FliesAt = 8, FloatAt = 9, CastAt = 10; // the days, the map, the places on four, what can be made on two, the box of flies, the float, the casting hoop and the old float, the fish

    /// The parts of the book, each with a tab at its edge: what it is called and the spread it begins at.
    public static readonly (string name, int from)[] Parts = { ("날들", 0), ("지도", MapAt), ("물가", PlacesAt), ("장비", GearAt), ("찌, 파리", FliesAt), ("물고기", CastAt + 1) };
    public static readonly int[] Begins = System.Array.ConvertAll(Parts, p => p.from);

    /// In the order of Kinds.
    public Texture2D[] drawings, outlines;
    /// The same of the flies, in the order of FlyBox.All.
    public Texture2D[] flies, fliesOutlined;
    public Material leaf, cover;

    const float Tall = 0.262f, Page = Tall * LastPage.Wide / LastPage.High, Edge = 0.006f;

    float asked = -1;
    /// Words on screen sent one to the page of what can be made: opened within the next minute it opens there.
    public void Mention() => asked = Time.time + 60;
    public int From { get { bool there = Time.time < asked; asked = -1; return there || TryGetComponent<Tying>(out var tying) && tying.Here && TryGetComponent<Pouch>(out var pouch) && Gear.Can(pouch.Count, Angler.Catches).Count > 0 ? GearAt : 0; } }

    Renderer book;
    RenderTexture spread;

    public Transform Body => book ? book.transform : null;

    /// The open book, filled in: the days, the map, the fish.
    public Renderer Open(int at = 0)
    {
        _ = Bare;
        StopAllCoroutines();
        At = at;
        Tab(Leaves.Part(at, Begins));
        if (!inked && Application.isPlaying) StartCoroutine(WriteTabs());
        StartCoroutine(GetComponent<LastPage>().Print(spread, at == MapAt && TryGetComponent<SketchMap>(out var sketch) ? root => sketch.Fill(root, GetComponent<LastPage>()) : root => Draw(root, at)));
        return book;
    }

    /// The spread opened last.
    public int At { get; private set; }
    public RenderTexture Spread => spread;
    /// The book itself, for another to write into (Workbench).
    public Renderer Bare { get
    {
        if (!book)
        {
            spread = LastPage.Blank(LastPage.Wide * 2);
            book = Part("Notebook", Bent(Page, Tall, 0), leaf, null);
            book.material.SetTexture("_BaseColorMap", spread);
            book.material.SetTexture("_EmissiveColorMap", spread);
            tabs = Part(Tabs, new Mesh(), leaf, book.transform);
            (names = LastPage.Blank(TabWide * 2)).name = Tabs;
            tabs.material.SetTexture("_BaseColorMap", names);
            tabs.material.SetTexture("_EmissiveColorMap", names);
            Bounce.On(Part("Cover", Bent(Page + Edge, Tall + Edge * 2, 0.004f), cover, book.transform));
            book.gameObject.SetActive(false);
        }
        tabs.gameObject.SetActive(false); // only on the notebook itself (Open), not on another's page
        return book;
    } }

    // ---- the tabs, down the right edge above the thumb; the open part's is of the page's own paper and stands out further

    public const string Tabs = "Tabs";
    const int TabWide = 400;
    Renderer tabs;
    RenderTexture names;
    bool inked;

    System.Collections.IEnumerator WriteTabs()
    {
        yield return GetComponent<LastPage>().Print(names, DrawTabs);
        inked = true;
    }

    /// All the tabs, brown on the left for a part that is shut, pale on the right for the open one.
    void DrawTabs(UnityEngine.UIElements.VisualElement root)
    {
        var paper = GetComponent<LastPage>();
        float high = LastPage.High / (float)Parts.Length;
        for (int i = 0; i < Parts.Length * 2; i++)
        {
            var (part, open) = (i / 2, i % 2 == 1);
            var tab = LastPage.Box(root, open ? TabWide : 0, part * high, TabWide, high);
            tab.style.backgroundColor = open ? new Color(0.9f, 0.87f, 0.78f) : new Color(0.8f, 0.69f, 0.52f);
            LastPage.Box(tab, 0, high - 5, TabWide, 5).style.backgroundColor = new Color(0.1f, 0.08f, 0.05f, 0.5f);
            int size = 130;
            while (LastPage.Long(Parts[part].name, size) * 0.85f > TabWide - 115) size -= 4;
            paper.Write(tab, 95, high / 2 - size * 0.62f, TabWide * 2, Parts[part].name, size);
        }
    }

    void Tab(int open)
    {
        tabs.gameObject.SetActive(true);
        const float step = 0.0285f, tall = 0.0265f, under = 0.004f;
        int n = Parts.Length;
        var (points, uvs, tris) = (new Vector3[n * 4], new Vector2[n * 4], new int[n * 6]);
        for (int i = 0; i < n; i++)
        {
            float far = Page + Edge + (i == open ? 0.044f : 0.036f), top = -Tall / 2 + 0.008f + i * step;
            for (int k = 0; k < 4; k++)
            {
                points[i * 4 + k] = new Vector3(k < 2 ? -(Page - under) : -far, -0.0015f, k % 2 == 0 ? top + tall : top);
                uvs[i * 4 + k] = new Vector2((k < 2 ? 0 : 0.5f) + (i == open ? 0.5f : 0), 1 - (i + (k % 2 == 0 ? 1f : 0)) / n);
            }
            new[] { 0, 1, 2, 2, 1, 3 }.Select(t => i * 4 + t).ToArray().CopyTo(tris, i * 6);
        }
        var mesh = tabs.GetComponent<MeshFilter>().sharedMesh;
        mesh.Clear();
        (mesh.vertices, mesh.uv, mesh.triangles) = (points, uvs, tris);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
    }

    /// Where a point of the open spread is, x and y from 0 to 1 from the lower left.
    public Vector3 On(Vector2 at) => book.transform.TransformPoint((0.5f - at.x) * 2 * Page, 0.012f * Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Abs(at.x * 2 - 1), 0.45f)), (0.5f - at.y) * Tall);

    static Renderer Part(string name, Mesh mesh, Material skin, Transform parent)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = skin;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return r;
    }

    /// Two pages that rise from the fold and fall to the outer edge, lying like the sheets of the journal: face up, the top towards -z, the left towards +x.
    static Mesh Bent(float page, float tall, float below)
    {
        const int n = 40;
        var points = new Vector3[(n + 1) * 2];
        var uvs = new Vector2[points.Length];
        var tris = new List<int>();
        for (int i = 0; i <= n; i++)
        {
            float u = i / (float)n, side = Mathf.Abs(u * 2 - 1), rise = 0.011f * Mathf.Sin(Mathf.PI * Mathf.Pow(side, 0.45f)) - below;
            for (int j = 0; j < 2; j++)
            {
                points[i * 2 + j] = new Vector3((0.5f - u) * 2 * page, rise, (0.5f - j) * tall);
                uvs[i * 2 + j] = new Vector2(u, j);
            }
            if (i < n) tris.AddRange(new[] { i * 2, i * 2 + 1, i * 2 + 2, i * 2 + 2, i * 2 + 1, i * 2 + 3 });
        }
        var mesh = new Mesh { vertices = points, uv = uvs, triangles = tris.ToArray() };
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        return mesh;
    }

    /// Where the ink of each drawing begins and ends, top to bottom, as shares of its height (PlacesBuilder reads them off the pictures). Missing: the usual margins.
    public float[] inkTop, inkBottom;

    readonly Dictionary<string, Texture2D> prints = new();

    void OnDestroy() { Hint.Met -= Saw; foreach (var t in prints.Values) if (t) Destroy(t); }

    /// The picture of the biggest fish of that kind held up to the camera, loaded once.
    Texture2D Print(int k)
    {
        if (Photos.Best(Kinds[k]) is not { } best) return null;
        if (!prints.TryGetValue(best.file, out var look)) prints[best.file] = look = Photos.Load(best);
        return look;
    }

    float InkTop(int k) => inkTop != null && k < inkTop.Length ? inkTop[k] : 0.15f;
    float InkBottom(int k) => inkBottom != null && k < inkBottom.Length ? inkBottom[k] : 0.85f;

    void Start()
    {
        Hint.Met += Saw;
        Save.Part("diary", () => Seen, Restore);
    }

    /// A sign of a kind on the water, as seen by somebody who may not know yet what made it.
    public static void Glimpsed(string kind, Vector3 at, float wide = 0.9f)
    {
        if (Save.Open) Diary.Saw("glimpse " + kind, Save.Clock(), at.x, at.z);
        // What it was is said while it can still be seen, what to do about it when there is time to read.
        if (Quarry.Told(kind, Angler.Catches) is not { } words || !Hint.Told("notebook")) return; // nothing is said of it before the first fish
        Glow.Note(Quarry.Name(kind), at, wide, 6, 0, 0.8f);
        if (Hint.Told("sign " + kind)) return;
        Hint.Say(words);
        Hint.Once("sign " + kind, "방금 본 놈을 언제 무엇으로 노릴지 N을 눌러 수첩에서 보세요");
    }

    /// For the day's note: whether a line was cast, and a big fish lost. The angler tells every turn of the fishing.
    /// `kind`, `reach`, `way` and `bait` are the fish that is on, where it was hooked and on what (Returns).
    public static void Fished(FishingEvent e, float kg, float line, string kind, string reach, string way, string bait)
    {
        if (e == FishingEvent.Splash) Saw("cast");
        bool was = on, lost = on && e is (FishingEvent.LineBroke or FishingEvent.ThrewHook);
        if (e == FishingEvent.Hooked) on = true;
        else if (e is not (FishingEvent.Leapt or FishingEvent.FellBack)) on = false;
        if (Save.Open && (lost || was && e == FishingEvent.Snagged)) Returns.Lost(kind, reach, way, bait, kg, e == FishingEvent.Snagged ? Returns.How.Rocks : line < 5 ? Returns.How.Near : e == FishingEvent.LineBroke ? Returns.How.Broke : Returns.How.Threw, Angler.Catches, Save.Clock());
        if (lost && kg >= 1) Saw(line < 5 ? "lost near" : e == FishingEvent.LineBroke ? "lost broke" : "lost threw");
    }

    static bool on; // a fish is hooked: a line that parts on a snag loses nobody

    /// The waters among the drawings of the map.
    static readonly string[] Pools = Land.Small ? new[] { "섬", "폭포", "잠긴 나무" } : new[] { "섬", "폭포", "거울 못", "잠긴 나무", "산정 호수" };

    static void Saw(string what) { if (Save.Open) Diary.Saw(what, Save.Clock()); }

    const float Side = 100, Broad = 980; // of the writing on the first spread; LastPage.Lines counts letters wider than they are, so it ends well inside the page

    /// A count stays with its fish at the end of a line.
    static string Bound(string note) => Widow(note).Replace(" 마리", "\u00a0마리");

    /// Left the last days and what they taught, right what comes and the old fish (left on its own day). A full left page loses its oldest days down to three, then the last of what is known, then more days.
    void DrawDays(UnityEngine.UIElements.VisualElement left, UnityEngine.UIElements.VisualElement right)
    {
        var paper = GetComponent<LastPage>();
        const int title = 76, size = 56, pitch = 60, gap = 26, headed = 104, between = 30;
        const float foot = LastPage.High - 90;
        float Tall(IEnumerable<string> lines) => lines.Sum(l => LastPage.Lines(Bound(l), size, Broad).Count * pitch + gap);
        float Write(UnityEngine.UIElements.VisualElement page, float y, string head, List<string> lines)
        {
            if (lines.Count == 0) return y;
            paper.Write(page, Side, y, Broad, head, title);
            y += headed;
            foreach (var note in lines)
            {
                foreach (var line in LastPage.Lines(Bound(note), size, Broad)) { paper.Write(page, Side, y, Broad, line, size); y += pitch; }
                y += gap;
            }
            return y + between;
        }
        double now = Save.Clock();

        var days = Days(Angler.Catches, now, 8);
        var known = Diary.Learnt(Angler.Catches, Hint.Told);
        // An old fish that is today's or was just lost, when and how to try it again: under the past days, which make room for it, so that nothing of what comes falls off the other page.
        var today = Wishes.Of((int)(now / 24), Angler.Catches);
        var big = today.Find(w => w.wish.Old).wish.kind ?? OldTrout.All.Find(o => Elders.Down(o.kind, now))?.kind;
        var trail = big == null ? new() : OldTrout.Trails(Angler.Catches, big).ToList();
        float Section(List<string> lines) => lines.Count == 0 ? 0 : headed + Tall(lines) + between;
        while (70 + Section(days) + Section(trail) + Section(known) - between > foot)
            if (days.Count > 3) days.RemoveAt(0);
            else if (known.Count > 1) known.RemoveAt(known.Count - 1);
            else if (days.Count > 1) days.RemoveAt(0);
            else break;
        float y = Write(left, 70, "지난 며칠", days.Count > 0 ? days : new() { "아직 적을 것이 없다. 물가에 오래 앉아 있어 볼 것." });
        y = Write(left, y, "큰 놈", trail);
        Write(left, y, "물가에서 알게 된 것", known);

        var ahead = Ahead(Angler.Catches, now, Hint.Told);
        if (Visits.Ahead(now, OfTomorrow(now)) is { } visit) ahead.Insert(0, visit); // first: fish should be ready for it
        if (!Visits.Here(now) && Trade.Next is { } wish) ahead.Insert(System.Math.Min(1, ahead.Count), $"상인이 다음에 올 때 {wish}{(wish.EndsWith("하나") ? "를" : "을")} 찾는다. 값을 두 배로 쳐 준다.");
        if (OldFloat.Drifts(now)) ahead.Insert(0, "야영지 앞 물에 옛 찌가 떠 있다. 그 너머로 던져 감으면 걸려 올 것이다.");
        if (Gear.Level(Gear.Thing.Hoop) > 0 && Hoops.Ahead is { } hoop) ahead.Add(hoop);
        if (FlyBook.Ahead(Angler.Catches, now) is { } fly) ahead.Add(fly);
        if (DayCloth.Open is { } cloth) ahead.Add($"{cloth.reach}의 하루를 찍는 천에 {DayCloth.Words(DayCloth.Empty(cloth))}이 비어 있다.");
        if (ahead.Count < 3 && Idea(Angler.Catches, now, Hint.Told, Pools.Where(w => TryGetComponent<SketchMap>(out var map) && map.Chart.Visited(w))) is { } idea) ahead.Add(idea);
        if (trail.Count > 0) ahead.RemoveAll(s => s.StartsWith($"놓친 큰 {big}")); // "큰 놈" says it better
        // What one would like to do today stands above all; done, it says so. What the trader asked for has its own words below.
        var wishes = today.Where(w => !w.wish.Asked || Favours.Open == null).Select(w => w.done ? w.wish.Plan + ". 했다." : w.wish.Old && Elders.Over(w.wish.kind, now) is { } over ? $"{w.wish.Plan}. {over}." : w.wish.Words + ".").ToList();
        var favour = Favours.Lines(Trader.Has(gameObject), Angler.Catches, now);
        // The first of each, then more of them while the page holds it.
        var signs = ahead; ahead = new();
        List<string> away = new(), old = new(), lost = Returns.Open(Angler.Catches, now).Select(a => a.Line).Concat(Quarry.Open(Angler.Catches, now).Take(2).SelectMany(q => q.Lines(now))).ToList(), trails = trail.Count > 0 ? new() : OldTrout.Trails(Angler.Catches).ToList();
        void Add(List<string> to, IEnumerable<string> some)
        {
            foreach (var line in some)
            {
                to.Add(line);
                if (70 + Section(wishes) + Section(favour) + Section(ahead) + Section(away) + Section(old) - between > foot) to.RemoveAt(to.Count - 1);
            }
        }
        Add(ahead, signs.Take(1)); Add(away, lost.Take(1)); Add(old, trails.Take(1));
        Add(ahead, signs.Skip(1)); Add(away, lost.Skip(1)); if (old.Count > 0) Add(old, trails.Skip(1));
        y = Write(right, 70, "오늘 해 볼 것", wishes);
        y = Write(right, y, "상인의 부탁", favour);
        y = Write(right, y, OfTomorrow(now) ? "내일" : "오늘", ahead);
        y = Write(right, y, "다시 만날 놈", away);
        Write(right, y, "큰 놈", old);
    }

    /// The i-th of eight on the two pages: a name and its line under it.
    static void Entry(LastPage paper, UnityEngine.UIElements.VisualElement[] sheets, int i, string name, string text)
    {
        float y = 90 + i % 4 * 330;
        paper.Write(sheets[i / 4], Side, y, Broad, name, 76);
        y += 104;
        foreach (var line in LastPage.Lines(Widow(text), 56, Broad)) { paper.Write(sheets[i / 4], Side, y, Broad, line, 56); y += 60; }
    }

    static readonly Gear.Thing[] InOrder = { Gear.Thing.Reel, Gear.Thing.Grip, Gear.Thing.Line, Gear.Thing.Float, Gear.Thing.Rest, Gear.Thing.Loops, Gear.Thing.Disgorger, Gear.Thing.Cloth, Gear.Thing.Lantern, Gear.Thing.Seat, Gear.Thing.Crook, Gear.Thing.Rack, Gear.Thing.Oar, Gear.Thing.Hull, Gear.Thing.Cradle, Gear.Thing.Bowlamp, Gear.Thing.Window, Gear.Thing.Plumb };

    /// All the gear at a look, from the left page on to the right: how far each has come, what the next step brings in figures, what it takes and what of that is in the pouch.
    void DrawGear(UnityEngine.UIElements.VisualElement[] sheets)
    {
        var paper = GetComponent<LastPage>();
        var pouch = GetComponent<Pouch>();
        int Have(Food f) => pouch ? pouch.Count(f) : 0;
        paper.Write(sheets[0], Side, 50, Broad, "장비", 76);
        paper.Write(sheets[0], Side + 190, 78, Broad - 190, Controls.Words("불가의 작업대를 보고 E로 만든다."), 42);
        var all = InOrder.Concat(((Gear.Thing[])System.Enum.GetValues(typeof(Gear.Thing))).Except(InOrder)).Where(t => Gear.Most(t) > 0).ToArray();
        bool brief = all.Length > 16; // then what each takes stands only with what can be made now: the bench tells the rest
        bool Open(Gear.Thing t) => Gear.Next(t) is { } next && next.Learnt(Angler.Catches);
        bool Can(Gear.Thing t) => Open(t) && Gear.Missing(Gear.Next(t).Value.needs, Have).Count == 0;
        float High(Gear.Thing t) => Open(t) && (!brief || Can(t)) ? 160 : 118;
        const float from = 135, thumb = LastPage.ThumbFrom, next = 50; // the left page ends above the thumb that holds it, the right one begins at its head
        float y = from;
        float tight = Mathf.Min(1, (thumb - from + LastPage.High - 8 - next) / (all.Sum(High) + 160)); // closer together, or the last ones run off the paper; 160: the row that no longer fits on the left
        int side = 0;
        for (int i = 0; i < all.Length; i++)
        {
            var thing = all[i];
            bool can = Can(thing);
            float high = High(thing) * tight;
            if (side == 0 && y + high > thumb) (side, y) = (1, next);
            var page = sheets[side];
            float top = y;
            y += high;
            paper.Write(page, Side, top, 400, Gear.Name(thing), 54);
            for (int k = 0, most = Gear.Most(thing); k < most; k++)
            {
                var mark = LastPage.Box(page, Side + 345 + k * 40, top + 22, 26, 26);
                (mark.style.borderLeftWidth, mark.style.borderRightWidth, mark.style.borderTopWidth, mark.style.borderBottomWidth) = (3, 3, 3, 3);
                (mark.style.borderLeftColor, mark.style.borderRightColor, mark.style.borderTopColor, mark.style.borderBottomColor) = (Ink, Ink, Ink, Ink);
                if (k < Gear.Level(thing)) mark.style.backgroundColor = Ink;
            }
            void Note(float down, string words, float wide = Broad)
            {
                int size = tight < 1 ? 38 : 42;
                while (size > 32 && LastPage.Lines(words, size, wide).Count > 1) size -= 2;
                foreach (var line in LastPage.Lines(words, size, wide)) { paper.Write(page, Side, down, wide, line, size); down += size + 4; }
            }
            if (Gear.Next(thing) is not { } step) { Note(top + 68 * tight, Gear.Now(thing) is { Length: > 0 } now ? now + "." : "더 손볼 데가 없다."); continue; }
            if (!step.Learnt(Angler.Catches)) { Note(top + 68 * tight, step.wonder != "" ? step.wonder + "." : step.does + "."); continue; }
            if (can) paper.Write(page, Side + 505, top + 12, Broad - 505, "작업대에서 지금", 42);
            Note(top + 66 * tight, "다음: " + Gear.Gain(thing));
            if (!brief || can) Note(top + 112 * tight, Gear.Takes(step.needs, Have));
        }
    }

    /// The rest of it: what one waits with at the water, on a page of its own, and the carved lure.
    void DrawSeat(UnityEngine.UIElements.VisualElement[] sheets)
    {
        var paper = GetComponent<LastPage>();
        var pouch = GetComponent<Pouch>();
        int Have(Food f) => pouch ? pouch.Count(f) : 0;
        Entry(paper, sheets, 0, "물가 자리", TryGetComponent<Stool>(out var stool) && stool.There ? "통나무를 세워 두었다. 앉아서 방울을 기다린다. 통나무를 보고 F를 누르면 들고 옮긴다." : "도끼 곁의 통나무를 보고 F로 하나 들어, 물가에 세우면 앉아서 방울을 기다릴 수 있다.");
        // What one takes along to it.
        int fish = Have(Food.Dried), cups = TryGetComponent<Flask>(out var flask) ? flask.Left : 0;
        Entry(paper, sheets, 4, "말린 생선", fish > 0 ? $"{Many(fish)} 있다. 밤 물가에서 Tab으로 꺼내 뜯어 먹으면 몸이 천천히 식는다." : "작은 물고기를 불가 장대에 하루 걸어 둘 것. 밤 물가에서 먹으면 몸이 천천히 식는다.");
        Entry(paper, sheets, 5, "보온병", cups > 0 ? $"{(flask.Soup ? "국" : "차")} {(cups == 1 ? "한" : cups == 2 ? "두" : "세")} 잔이 들어 있다. 물가에서 기다리며 T로 마신다." : "국이나 차를 끓여 T로 담아 갈 것. 국을 마시면 속이 오래 든든하다.");
        // The one on the line, or else the last that was made; before the first, what it takes.
        var angler = GetComponent<Angler>();
        int one = angler && angler.Carved >= 0 ? angler.Carved : Carving.All.Count - 1;
        Entry(paper, sheets, 1, "깎은 루어", one >= 0 ? Carving.Line(one, Angler.Catches)
            : angler && !Carving.Enough(angler.Spares) ? "바늘은 여벌 루어를 헐어 쓰는데, 마지막 하나는 남겨 둔다. 낚싯대 받침에서 루어를 바꿔 달며 여벌을 채울 것." : Gear.Says("나무 루어 깎기", new[] { Food.Twigs, Have(Food.Hair) > 0 ? Food.Hair : Food.Feather }, Have));
    }

    /// The box of flies, two to a page: each insect with where and when it is about, and under it the fly that is like it, once a fish has shown it; until then an empty outline.
    void DrawFlies(UnityEngine.UIElements.VisualElement[] sheets)
    {
        var paper = GetComponent<LastPage>();
        var pouch = GetComponent<Pouch>();
        Food[] needs = { Food.Feather, Food.Hair };
        for (int i = 0; i < FlyBox.All.Length; i++)
        {
            // Two on the left page; three on the right, smaller, the name beside the drawing.
            bool small = i > 1;
            var (fly, page) = (FlyBox.All[i], sheets[small ? 1 : 0]);
            bool known = Openings.Open(fly.key, Angler.Catches);
            float y = small ? 40 + (i - 2) * 465 : 60 + i * 690;
            if (flies != null && i < flies.Length) (small ? LastPage.Box(page, Side, y, 400, 200) : LastPage.Box(page, i % 2 == 0 ? 130 : 270, y, 680, 340)).style.backgroundImage = known ? flies[i] : fliesOutlined[i];
            if (small && known) paper.Write(page, Side + 440, y + 60, Broad - 440, fly.name, 68);
            y += small ? 210 : 350;
            if (known && !small) { paper.Write(page, Side, y, Broad, fly.name, 68); y += 86; }
            string words = known && FlyBook.Story(fly.key, Angler.Catches) is { } story ? fly.does.Split(". ")[0] + ". " + story : known ? Gear.Says(fly.does, needs, f => pouch ? pouch.Count(f) : 0) : fly.flies + ".";
            // One with two records to tell is written smaller, or it runs into the next.
            int size = LastPage.Lines(Widow(words), 56, Broad).Count > 3 ? 44 : 56;
            foreach (var line in LastPage.Lines(Widow(words), size, Broad)) { paper.Write(page, Side, y, Broad, line, size); y += size + 4; }
        }
        if (FlyBook.All.Count > 0) paper.Write(sheets[1], Side, LastPage.High - 80, Broad, FlyBook.Honest, 44);
    }

    void Draw(UnityEngine.UIElements.VisualElement root, int at)
    {
        var paper = GetComponent<LastPage>();
        var sheets = new[] { paper.Sheet(root, 0, true), paper.Sheet(root, LastPage.Wide, false) };
        if (at == 0) { DrawDays(sheets[0], sheets[1]); return; }
        if (at is >= PlacesAt and < GearAt) { WaterPage.Draw(paper, sheets, (at - PlacesAt) * 2, Angler.Catches, GetComponent<SketchMap>()); return; }
        if (at == GearAt) { DrawGear(sheets); return; }
        if (at == SeatAt) { DrawSeat(sheets); return; }
        if (at == FliesAt) { DrawFlies(sheets); return; }
        if (at == FloatAt) { FloatPage.Draw(paper, sheets, Angler.Catches, f => TryGetComponent<Pouch>(out var pouch) ? pouch.Count(f) : 0); return; }
        if (at == CastAt) { CastPage.Draw(paper, sheets, Angler.Catches, f => TryGetComponent<Pouch>(out var pouch) ? pouch.Count(f) : 0); return; }
        at -= CastAt + 1;
        for (int side = 0; side < 2; side++)
        {
            int many = Share[at * 2 + side], first = Share.Take(at * 2 + side).Sum();
            var page = sheets[side];
            float Top(int i) => many == 1 ? 330 : 55 + i * 695;
            float BoxTop(int i) => Top(i) + 150 - Long[first + i] / 4;
            for (int i = 0; i < many; i++)
            {
                int k = first + i;
                var met = Angler.Catches.Where(c => c.kind == Kinds[k]).ToList();
                float high = Long[k] / 2, left = i % 2 == 0 ? 90 : 954 - Long[k];
                var picture = LastPage.Box(page, left, BoxTop(i), Long[k], high);
                picture.style.backgroundImage = met.Count > 0 ? drawings[k] : outlines[k];
                if (met.Count == 0)
                {
                    float below = BoxTop(i) + high * InkBottom(k) + 30;
                    if (Glimpse(Kinds[k]) is { } glimpse)
                        foreach (var line in LastPage.Lines(Widow(glimpse), 56, 980)) { paper.Write(page, 100, below, 980, line, 56); below += 60; }
                    continue;
                }
                // The print of the biggest one held up to the camera, taped over the tail end of the drawing on the right, its foot level with the name: the notes below keep the whole width.
                const float wide = 850;
                float under = 0, beside = wide; // lines above the foot of the print end before it
                if (Print(k) is { } look)
                {
                    const float pw = 320;
                    float ph = pw * 2 / 3 + 30, px = 1024 - pw - 50;
                    float py = Mathf.Max(Top(i) + 285, BoxTop(i) + high * InkBottom(k) + 12) + 85 - ph;
                    var card = LastPage.Box(page, px, py, pw, pw * 2 / 3 + 30);
                    (under, beside) = (py + ph + 10, px - 100 - 30);
                    card.style.backgroundColor = new Color(0.94f, 0.93f, 0.89f);
                    card.style.rotate = new UnityEngine.UIElements.Rotate(i % 2 == 0 ? 3 : -3);
                    var shot = LastPage.Box(card, 10, 10, pw - 20, (pw - 20) * 2 / 3);
                    (shot.style.backgroundImage, shot.style.unityBackgroundScaleMode) = (look, ScaleMode.ScaleAndCrop);
                    foreach (float tx in new[] { pw * 0.1f, pw * 0.7f })
                    {
                        var tape = LastPage.Box(card, tx, -14, pw * 0.22f, 28);
                        tape.style.backgroundColor = new Color(0.86f, 0.82f, 0.68f, 0.7f);
                        tape.style.rotate = new UnityEngine.UIElements.Rotate(tx < pw / 2 ? -8 : 6);
                    }
                }
                // The ruler under the lowest fin, the name under the ruler, and the notes in a hand small enough to end before the next drawing begins.
                float ruler = BoxTop(i) + high * InkBottom(k) + 8;
                Ruler(page, left, ruler, Long[k], met);
                float y = Mathf.Max(Top(i) + 285, ruler + 4);
                float end = i + 1 < many ? BoxTop(i + 1) + Long[k + 1] / 2 * InkTop(k + 1) - 12 : LastPage.High - 30;
                var lines = Notes(met).ToList();
                int name = 92, size = 58;
                float Tall(int n, int s) => LastPage.Height(Kinds[k], n, wide) - 30 + lines.Sum(l => LastPage.Height(l, s, wide) - 18);
                while (size > 32 && y + Tall(name, size) > end) { size -= 3; name = Mathf.Max(60, name - 4); }
                while (lines.Count > 3 && y + Tall(name, size) > end) lines.RemoveAt(lines.Count - 1); // the taste or the remark gives way before it runs into the next drawing
                y += paper.Write(page, 100, y, wide, Kinds[k], name) - 30;
                foreach (var line in lines) y += paper.Write(page, 100, y, y < under ? beside : wide, Widow(line), size) - 18;
            }
        }
    }

    /// The last two words held together, so that a line never ends with one word alone below it.
    static string Widow(string line) => line.LastIndexOf(' ') is var i and > 0 ? line[..i] + "\u00a0" + line[(i + 1)..] : line;

    static readonly Color Ink = new(0.1f, 0.1f, 0.14f, 0.75f);

    /// A ruler laid along the drawing, as long as the biggest one was: a tick every 5 cm, longer every 10.
    static void Ruler(UnityEngine.UIElements.VisualElement page, float left, float y, float drawn, List<Catch> met)
    {
        float cm = Length(met.OrderByDescending(c => c.kg).First());
        if (cm <= 0) return;
        float from = left + drawn * 0.06f, wide = drawn * 0.88f;
        void Line(float x, float top, float w, float h) => LastPage.Box(page, x, top, w, h).style.backgroundColor = Ink;
        Line(from, y, wide, 2);
        float step = cm > 25 ? 5 : 1;
        for (float c = 0; c <= cm + 0.01f; c += step)
        {
            bool big = Mathf.Abs(c % (step * 2)) < 0.01f;
            Line(from + wide * c / cm - 1, y - (big ? 16 : 9), 2, big ? 16 : 9);
        }
        Line(from - 1, y - 22, 2, 22); // at the snout
    }

    /// Centimetres from snout to tail, as the model of its kind has it at that weight.
    static float Length(Catch c) => Species.Of(c.kind) is { } kind ? kind.lengthAtKg * Mathf.Pow(c.kg, 1 / 3f) * 100 : 0;

    static int Clock(double hours) => ((int)(hours % 24) + 11) % 12 + 1;

    /// What was learnt first: how big, what it took, where and when, the big one still there; then how they went back, and the taste or a remark.
    public static IEnumerable<string> Notes(List<Catch> met)
    {
        int free = met.Count(c => c.released);
        var best = met.OrderByDescending(c => c.kg).First();
        float cm = Length(best);
        string size = cm > 0 ? $",\u00a0{Mathf.RoundToInt(cm)}cm" : ""; // weight and length stay on one line
        // Where it was met most; more would not fit under the drawing.
        var places = met.Select(c => c.where).Where(w => !string.IsNullOrEmpty(w)).GroupBy(w => w).OrderByDescending(g => g.Count()).Select(g => g.Key).Take(2).ToArray();
        string usual = PartNames.OrderByDescending(p => met.Count(c => PartOf(c.hours) == p)).First();
        // The best one where and when they usually come: one line says both, and the first need not tell its day.
        bool together = met.Count > 1 && places.Length == 1 && places[0] == best.where && met.All(c => PartOf(c.hours) == usual);
        yield return met.Count == 1 ? $"한 마리, {Angler.Weight(best.kg)}{size}." : $"모두 {Many(met.Count)}. 가장 큰 것은 {Angler.Weight(best.kg)}{size}" + (together ? "." : $", {Sky(best.hours)} {PartOf(best.hours)} {Clock(best.hours)}시.");
        if (Learnt(met) is { } way) yield return way;
        yield return together ? $"{places[0]}에서, {Sky(best.hours)} {usual} {Clock(best.hours)}시 무렵." : (places.Length > 0 ? string.Join(", ", places) + "에서. " : "") + Hours(met) + ".";
        // The big one's place is left out when the line above has just named it.
        if (OldTrout.Note(met[0].kind, met) is { } old) yield return places.FirstOrDefault(p => old.StartsWith(p + "에서 ")) is { } named ? old[(named + "에서 ").Length..] : old;
        if (BaitTime(met) is { } hours) yield return hours;
        if (MoonTime(met) is { } moon) yield return moon;
        var kind = Species.Of(met[0].kind);
        // How they went: only a fish spent from too long in the air is worth a word.
        int weak = met.Count(c => c.released && c.weak);
        string went = weak == 0 ? "" : weak == free ? (free == 1 ? " 지쳐서 비틀거리며 돌아갔다." : " 모두 지쳐서 비틀거렸다.") : $" {Many(weak)}는 지쳐서 비틀거렸다.";
        if (free > 1 && kind is { spared: true }) yield return $"{Many(free)}를 만나 모두 물로 돌려보냈다.{went}";
        else if (free == 1 && kind is { spared: true } && weak > 0) yield return went.Trim();
        if (free > 0 && kind is not { spared: true }) yield return (met[0].kind == Angler.Old && free == met.Count ? "놓아주었다. 또 만날지도 모른다." : met.Count == 1 ? "놓아주었다." : free == met.Count ? "모두 놓아주었다." : $"{Many(free)}는 놓아주었다.") + went;
        if (Flavour.Tasted.Contains(met[0].kind)) yield return Flavour.For(met[0].kind).line + ".";
        else if (kind?.remark != null) yield return kind.remark;
    }

    /// What it took most often: the lure and how it was worked, the fly drifted, or the bait under the float.
    /// A nocturnal kind caught two or more times on dark nights, or never yet on a bright one after trying: the moon's part is learnt.
    static string MoonTime(List<Catch> met)
    {
        if (Species.Of(met[0].kind) is not { nocturnal: true }) return null;
        int dark = met.Count(c => Moonlit.Night((float)(c.hours % 24)) && Moon.Lit(c.hours) < 0.3f), bright = met.Count(c => Moonlit.Night((float)(c.hours % 24)) && Moon.Lit(c.hours) > 0.7f);
        return dark >= 2 && dark > 2 * bright ? "달 없는 어두운 밤에 잘 물었다. 보름 무렵에는 뜸했다." : null;
    }

    /// Two or more of this kind on a natural bait in its hour (BaitHours): the angler has learnt when that bait works.
    static string BaitTime(List<Catch> met)
    {
        int On(Food bait, Offer offer, Waters waters) => met.Count(c => (c.by == "bait:" + (int)bait || c.by == "ledger:" + (int)bait) && BaitHours.InItsHour(offer, waters, (float)(c.hours % 24)));
        if (On(Food.Hopper, Offer.Hopper, Waters.Lake) >= 2) return "메뚜기는 오후 늦게부터 저녁까지 잘 먹었다. 그때 풀숲에서 물로 떨어진다.";
        if (On(Food.Caddis, Offer.Caddis, Waters.Stream) >= 2) return "해 질 녘 개울에서는 날도래에 잘 물었다. 그 무렵 날도래가 물에서 날아오른다.";
        return null;
    }

    static string Learnt(List<Catch> met)
    {
        string line = Retrieve.Note(met[0].kind, out int most);
        foreach (var g in met.Where(c => c.by != null && (c.by.StartsWith("fly:") || c.by == "nymph" || c.by.StartsWith("tied:") || c.by.StartsWith("bait:") || c.by.StartsWith("ledger"))).GroupBy(c => FlyBook.Plain(c.by)).OrderByDescending(g => g.Count()))
        {
            if (g.Count() <= most) break;
            var (way, n) = (g.Key.Split(':'), g.Count());
            if (way[0] == "nymph") { (line, most) = ("님프를 깊이 흘려서 물었다" + (n > 1 ? $" ({n}번)." : "."), n); continue; }
            if (way[0] == "tied") // a fly tied at camp, named by how it was dressed
            {
                if (Fly(g.Key) is not { } fly) continue;
                (line, most) = (Hatches.Name(fly) + "를 흘려서 물었다" + (n > 1 ? $" ({n}번)." : "."), n);
                continue;
            }
            int i = -1;
            if (way.Length > 1 && !int.TryParse(way[1], out i)) continue;
            string how = way[0] == "ledger" ? " 바닥낚시" : " 찌낚시";
            string what = way[0] == "fly" ? (i >= 0 && i < Hatches.Flies.Length ? Hatches.Flies[i] + "를 흘려서 물었다" : null)
                : way.Length == 1 ? "봉돌로" + how
                : i >= 0 && i < System.Enum.GetValues(typeof(Food)).Length ? Pouch.Name((Food)i) + Ro(Pouch.Name((Food)i)) + how : null;
            if (what == null) continue;
            (line, most) = (what + (n > 1 ? $" ({n}번)." : "."), n);
        }
        return line;
    }

    /// 로 after a vowel or ㄹ, 으로 after any other last sound.
    static string Ro(string word)
    {
        int last = word[^1] - 0xAC00;
        return last < 0 || last > 11171 || last % 28 == 0 || last % 28 == 8 ? "로" : "으로";
    }

    /// The two parts of the day they came most, each with the hour they came most often.
    static string Hours(List<Catch> met) => string.Join(", ", PartNames.OrderByDescending(p => met.Count(c => PartOf(c.hours) == p)).Take(2).Select(p =>
    {
        var hours = met.Where(c => PartOf(c.hours) == p).Select(c => (int)(c.hours % 24)).ToArray();
        return hours.Length == 0 ? null : $"{p} {Clock(hours.GroupBy(h => h).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).First().Key)}시";
    }).Where(t => t != null)) + " 무렵";
}
