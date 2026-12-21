using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// The player's own notebook. One spread for the fish: a drawing for each kind that was landed, with what was noted about it; a kind not met yet is an empty outline.
/// The next spread is the map (SketchMap).
/// Journal lifts it to the eyes.
[RequireComponent(typeof(LastPage))]
public class Notebook : MonoBehaviour
{
    public static readonly string[] Kinds = { "피라미", "무지개송어", "곤들매기", Angler.Catfish, "붕어", "잉어", "빙어", "쏘가리", "산천어", "열목어", Species.Silver, Angler.Old, Species.Taimen };
    static readonly float[] Long = { 560, 800, 600, 740, 520, 800, 480, 660, 600, 740, 640, 800, 860 }; // of the drawings; small fish are drawn small
    /// How many stand on each page. The two that are the only ones of their kind have a page each.
    static readonly int[] Share = { 2, 3, 3, 3, 1, 1 };
    public const int Spreads = 3;

    /// In the order of Kinds.
    public Texture2D[] drawings, outlines;
    public Material leaf, cover;

    const float Tall = 0.262f, Page = Tall * LastPage.Wide / LastPage.High, Edge = 0.006f;

    Renderer book;
    RenderTexture spread;

    public Transform Body => book ? book.transform : null;

    /// The open book, filled in. After the fish comes the map.
    public Renderer Open(int at = 0)
    {
        if (!book)
        {
            spread = LastPage.Blank(LastPage.Wide * 2);
            book = Part("Notebook", Bent(Page, Tall, 0), leaf, null);
            book.material.SetTexture("_BaseColorMap", spread);
            book.material.SetTexture("_EmissiveColorMap", spread);
            Bounce.On(Part("Cover", Bent(Page + Edge, Tall + Edge * 2, 0.004f), cover, book.transform));
            book.gameObject.SetActive(false);
        }
        StopAllCoroutines();
        StartCoroutine(GetComponent<LastPage>().Print(spread, at == Spreads && TryGetComponent<SketchMap>(out var sketch) ? root => sketch.Fill(root, GetComponent<LastPage>()) : root => Draw(root, at)));
        return book;
    }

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

    void OnDestroy() { foreach (var t in prints.Values) if (t) Destroy(t); }

    /// The picture of the biggest fish of that kind held up to the camera, loaded once.
    Texture2D Print(int k)
    {
        if (Photos.Best(Kinds[k]) is not { } best) return null;
        if (!prints.TryGetValue(best.file, out var look)) prints[best.file] = look = Photos.Load(best);
        return look;
    }

    float InkTop(int k) => inkTop != null && k < inkTop.Length ? inkTop[k] : 0.15f;
    float InkBottom(int k) => inkBottom != null && k < inkBottom.Length ? inkBottom[k] : 0.85f;

    void Draw(UnityEngine.UIElements.VisualElement root, int at)
    {
        var paper = GetComponent<LastPage>();
        var sheets = new[] { paper.Sheet(root, 0, true), paper.Sheet(root, LastPage.Wide, false) };
        for (int side = 0; side < 2; side++)
        {
            int many = Share[at * 2 + side], first = Share.Take(at * 2 + side).Sum();
            // Three on a page stand closer together and in a smaller hand.
            bool close = many == 3;
            var page = sheets[side];
            float Top(int i) => close ? 35 + i * 468 : many == 1 ? 330 : 55 + i * 695;
            float BoxTop(int i) => Top(i) + (close ? 105 : 150) - Long[first + i] / 4;
            for (int i = 0; i < many; i++)
            {
                int k = first + i;
                var met = Angler.Catches.Where(c => c.kind == Kinds[k]).ToList();
                float high = Long[k] / 2, left = i % 2 == 0 ? 90 : 954 - Long[k];
                var picture = LastPage.Box(page, left, BoxTop(i), Long[k], high);
                picture.style.backgroundImage = met.Count > 0 ? drawings[k] : outlines[k];
                if (met.Count == 0) continue;
                // The print of the biggest one held up to the camera, taped over the tail end of the drawing on the right, its foot level with the name: the notes below keep the whole width.
                const float wide = 850;
                float under = 0, beside = wide; // lines above the foot of the print end before it
                if (Print(k) is { } look)
                {
                    float pw = close ? 270 : 320, ph = pw * 2 / 3 + 30, px = 1024 - pw - 50;
                    float py = Mathf.Max(Top(i) + (close ? 195 : 285), BoxTop(i) + high * InkBottom(k) + 12) + (close ? 70 : 85) - ph;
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
                float y = Mathf.Max(Top(i) + (close ? 195 : 285), ruler + 4);
                float end = i + 1 < many ? BoxTop(i + 1) + Long[k + 1] / 2 * InkTop(k + 1) - 12 : LastPage.High - 30;
                var lines = Notes(met).ToList();
                int name = close ? 78 : 92, size = close ? 50 : 58;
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

    static string Sky(double hours)
    {
        var sky = Weather.At(hours);
        return sky.Rain > 0.5f ? "비 오는" : sky.Rain > 0.1f ? "이슬비 내리는" : sky.Cloud > 0.5f ? "흐린" : sky.Wind > 1.6f ? "바람 부는" : sky.High > 0.5f ? "엷게 흐린" : "맑은";
    }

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
        string usual = Parts.OrderByDescending(p => met.Count(c => PartOf(c.hours) == p.name)).First().name;
        // The best one where and when they usually come: one line says both, and the first need not tell its day.
        bool together = met.Count > 1 && places.Length == 1 && places[0] == best.where && met.All(c => PartOf(c.hours) == usual);
        yield return met.Count == 1 ? $"한 마리, {Angler.Weight(best.kg)}{size}." : $"모두 {Many(met.Count)}. 가장 큰 것은 {Angler.Weight(best.kg)}{size}" + (together ? "." : $", {Sky(best.hours)} {PartOf(best.hours)} {Clock(best.hours)}시.");
        if (Learnt(met) is { } way) yield return way;
        yield return together ? $"{places[0]}에서, {Sky(best.hours)} {usual} {Clock(best.hours)}시 무렵." : (places.Length > 0 ? string.Join(", ", places) + "에서. " : "") + Hours(met) + ".";
        // The big one's place is left out when the line above has just named it.
        if (OldTrout.Note(met[0].kind, met) is { } old) yield return places.FirstOrDefault(p => old.StartsWith(p + "에서 ")) is { } named ? old[(named + "에서 ").Length..] : old;
        foreach (var clue in OldTrout.Clues(met[0].kind)) yield return clue;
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
        foreach (var g in met.Where(c => c.by != null && (c.by.StartsWith("fly:") || c.by == "nymph" || c.by.StartsWith("tied:") || c.by.StartsWith("bait:") || c.by.StartsWith("ledger"))).GroupBy(c => c.by).OrderByDescending(g => g.Count()))
        {
            if (g.Count() <= most) break;
            var (way, n) = (g.Key.Split(':'), g.Count());
            if (way[0] == "nymph") { (line, most) = ("님프를 깊이 흘려서 물었다" + (n > 1 ? $" ({n}번)." : "."), n); continue; }
            if (way[0] == "tied") // a fly tied at camp, named by how it was dressed
            {
                if (way.Length < 3 || !float.TryParse(way[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float shade) || !float.TryParse(way[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float size)) continue;
                (line, most) = (Hatches.Name(new Dressing(shade, size)) + "를 흘려서 물었다" + (n > 1 ? $" ({n}번)." : "."), n);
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

    static string Many(int n) => n < 5 ? new[] { "", "한", "두", "세", "네" }[n] + " 마리" : $"{n}마리";

    static readonly (string name, int from, int to)[] Parts = { ("새벽", 4, 8), ("아침", 8, 11), ("낮", 11, 17), ("저녁", 17, 21), ("밤", 21, 24), ("한밤", 0, 4) };

    public static string PartOf(double hours) => Parts.First(p => hours % 24 >= p.from && hours % 24 < p.to).name;

    /// The two parts of the day they came most, each with the hour they came most often.
    static string Hours(List<Catch> met) => string.Join(", ", Parts.OrderByDescending(p => met.Count(c => c.hours % 24 >= p.from && c.hours % 24 < p.to)).Take(2).Select(p =>
    {
        var hours = met.Select(c => (int)(c.hours % 24)).Where(h => h >= p.from && h < p.to).ToArray();
        return hours.Length == 0 ? null : $"{p.name} {Clock(hours.GroupBy(h => h).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).First().Key)}시";
    }).Where(t => t != null)) + " 무렵";
}
