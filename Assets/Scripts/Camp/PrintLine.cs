using System.Collections;
using System.Linq;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

/// The prints of the largest fish (FishPrint) on a line of their own by the tent, their faces to the fire: each at the fish's true size, with its kind, length, weight and day in the hand of the journal. The line is put up with the first print, in any world.
/// All sheets share one picture, drawn anew when one is hung, and one material.
public class PrintLine : MonoBehaviour
{
    // As Tools/make_fishprint.py lays them out, 2 x 6, and how much of the fish's own length a place is wide.
    static readonly string[] Kinds = { "trout", "minnow", "char", "catfish", "crucian", "carp", "smelt", "mandarin", "masu", "lenok", "taimen", "eel" };
    static readonly float[] Wider = { 1.006f, 1.040f, 1.026f, 1.016f, 1.362f, 1.027f, 1.011f, 1.027f, 1.159f, 1.031f, 1.018f, 1.028f };
    // As Tools/make_fishline.py builds it: half the line, its height and sag, a sheet's width for one of height.
    const float Half = 1.4f, High = 1.76f, Sag = 0.1f, Words = 285, Top = 45; // points of the page: what the words take at its foot, and the rim over the snout
    internal const float Wide = 512f / LastPage.High;
    const float Share = 0.8f, Shortest = 0.62f; // of the sheet's height the longest fish takes; the least sheet, whose words can still be read

    Camper camper;
    Transform line;
    readonly Transform[] sheets = new Transform[FishPrint.Most];
    Material cloth;
    Texture2D picture;
    const int Rows = LastPage.High + 3 & ~3; // compressing takes whole blocks of four
    bool stale, drawing;

    void Start()
    {
        camper = GetComponent<Camper>();
        Looks = null; // as the world loads: some 25 ms to look through all of it, which held the game still at every print
        if (Canvas() && !Looks.ContainsKey("linen") && TryGetComponent<Pouch>(out var pouch) && pouch.cloth) Looks["linen"] = pouch.cloth.GetComponentInChildren<Renderer>(true).sharedMaterial;
        Save.Part("prints", () => FishPrint.Hung.ToList(), list => { FishPrint.Read(list); Show(); }, copy: true);
        Save.Part("day cloths", () => DayCloth.All.ToList(), list => { DayCloth.Read(list); Show(); }, copy: true);
        Show();
    }
    void OnDestroy() => Pot.Discard(picture);

    /// The bench has made the next one: false when there was nothing to print.
    public bool Make(int most = FishPrint.Most)
    {
        if (FishPrint.Next(Angler.Catches, most) is not { } c) return false;
        FishPrint.Hang(c, most);
        Show();
        Hint.Say($"{c.kind} {FishPrint.Long(c) * 100:0} cm의 탁본을 천막 곁 줄에 걸었습니다. 찍은 물고기는 물로 돌려보내도 됩니다");
        return true;
    }

    /// The bench has printed the next fish on the day of its water (DayCloth).
    public void Strip(Catch c)
    {
        Hint.Say(DayCloth.Print(c));
        if (DayCloth.Open == null && Save.Open) Diary.Saw("cloth " + DayCloth.All[^1].reach, Save.Clock());
        Show();
    }

    const float Day = 1.25f; // m: the sheet of a water's day
    /// The days of waters that hang behind the prints, the last begun ones; the older lie folded.
    static System.Collections.Generic.List<DayCloth.Cloth> Days => DayCloth.All.TakeLast(Mathf.Min(2, FishPrint.Most - FishPrint.Hung.Count)).ToList();

    /// Printed, but older than those on the line: rolled up in the box by the bench (Notebook).
    internal static bool Rolled(string reach) => DayCloth.Done(reach) && !Days.Exists(d => d.reach == reach);

    static float Tall(Catch c) => Mathf.Max(Shortest, FishPrint.Long(c) / Share);

    void Show()
    {
        var hung = FishPrint.Hung.Select(Tall).Concat(Days.Select(_ => Day)).ToList(); // how tall each sheet is
        if (hung.Count > 0 && !line) PutUp();
        if (!line) return;
        line.gameObject.SetActive(hung.Count > 0);
        float all = hung.Sum(tall => tall * Wide), gap = Mathf.Min(0.1f, (2 * Half - 0.14f - all) / Mathf.Max(1, hung.Count - 1)), x = -(all + gap * (hung.Count - 1)) / 2;
        for (int i = 0; i < sheets.Length; i++)
        {
            sheets[i].gameObject.SetActive(i < hung.Count);
            if (i >= hung.Count) continue;
            float tall = hung[i], at = x + tall * Wide / 2;
            sheets[i].localPosition = new(at, High - Sag * (1 - at * at / (Half * Half)), 0);
            sheets[i].localScale = Vector3.one * tall;
            x += tall * Wide + gap;
        }
        stale = true;
        if (hung.Count > 0 && !drawing && isActiveAndEnabled && Application.isPlaying) StartCoroutine(Drawing());
    }

    static System.Collections.Generic.Dictionary<string, Material> Looks;
    /// The tent's canvas, null where none stands.
    internal static Material Canvas()
    {
        if (Looks == null || !Looks.TryGetValue("tarp", out var tarp) || !tarp) (Looks = StuffBox.Camp()).TryGetValue("tarp", out tarp);
        return tarp;
    }

    /// The cloth they are printed on, a material of one's own; null where no tent stands.
    internal static Material Sailcloth()
    {
        var tarp = Canvas();
        if (!tarp) return null;
        var camp = Looks;
        var cloth = new Material(tarp) { name = "fish prints" };
        cloth.SetTexture("_BaseColorMap", null);
        cloth.SetColor("_BaseColor", Cotton); // until it is drawn
        cloth.SetTexture("_NormalMap", camp.TryGetValue("linen", out var linen) ? linen.GetTexture("_NormalMap") : null); // the tent's has its seams
        // The tent's other two pictures have its seams and stains too: only what they are on the whole. Taking them out would ask for a shader the built game has not.
        cloth.SetVector("_ThicknessRemap", new Vector4(0.55f, 0.55f));
        foreach (var (of, all) in new[] { ("_SmoothnessRemap", 0.155f), ("_AORemap", 1), ("_MetallicRemap", 0) }) { cloth.SetFloat(of + "Min", all); cloth.SetFloat(of + "Max", all); }
        cloth.SetTextureScale("_DetailMap", new Vector2(50, 28));
        cloth.SetFloat("_Thickness", 0.25f); // for Wet.hlsl: takes back all of the raised evening sky, or it glows at dusk; and the ink's paler back
        return cloth;
    }

    /// Its sheet lying with the snout to the left (Printing): how long it is, m; where its fish is on the prints; and where on the sheet, 0 to 1. As Draw has it.
    internal static (float length, Rect place, Rect fish) On(Catch c)
    {
        int k = Mathf.Max(0, System.Array.IndexOf(Kinds, Species.Of(c.kind).model));
        float along = FishPrint.Long(c) * Wider[k] / Tall(c), across = along / 3 / Wide;
        return (Tall(c), Place(k), new Rect((Top + (LastPage.High - Words - Top) / 2) / LastPage.High - along / 2, 0.5f - across / 2, along, across));
    }
    static Rect Place(int k) => new(k % 2 * 0.5f, 1 - (k / 2 + 1) * 341 / 2048f, 0.5f, 341 / 2048f);

    void PutUp()
    {
        var shape = Resources.Load<GameObject>("fishline");
        if (!shape || !camper || !camper.fire || !camper.ground) return;
        line = Instantiate(shape).transform;
        line.name = "Fish prints";
        // The camp's own materials by the names of the model's slots; the sheets are the tent's canvas with a picture of their own.
        var camp = StuffBox.Camp();
        cloth = Sailcloth();
        var parts = line.GetComponentsInChildren<MeshRenderer>();
        foreach (var r in parts)
        {
            r.sharedMaterials = r.sharedMaterials.Select(m => m.name.Split(' ', '.')[0] is var n && n == "fishcloth" && cloth ? cloth : camp.TryGetValue(n, out var own) ? own : m).ToArray();
            r.shadowCastingMode = r.name.EndsWith("near") ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }
        Transform Pair(string name, Transform to)
        {
            Renderer Of(string end) => System.Array.Find(parts, r => r.name == name + end);
            foreach (var end in new[] { "_near", "_far" }) Of(end).transform.SetParent(to, false);
            to.gameObject.AddComponent<LODGroup>().SetLODs(new[] { new LOD(0.18f, new[] { Of("_near") }), new LOD(0.012f, new[] { Of("_far") }) });
            return to;
        }
        for (int i = 0; i < sheets.Length; i++)
        {
            sheets[i] = new GameObject("Print " + i).transform;
            sheets[i].SetParent(line, false);
            Pair("sheet" + i, sheets[i]);
        }
        Pair("line", new GameObject("Line").transform).SetParent(line, false);
        foreach (int side in new[] { -1, 1 })
        {
            var stake = line.gameObject.AddComponent<CapsuleCollider>();
            (stake.center, stake.radius, stake.height) = (new(side * (Half + 0.02f), 0.95f, 0), 0.03f, 1.9f);
        }
        var cloths = line.gameObject.AddComponent<BoxCollider>();
        (cloths.center, cloths.size) = (new(0, 1.25f, 0), new(2 * Half - 0.4f, 0.95f, 0.08f));
        Place();
    }

    /// Behind the fire as seen from the log, beside the tent's open end; where a rock or a tree stands, the next free place to either side.
    void Place()
    {
        var fire = camper.fire.transform.position;
        (Vector3 at, Quaternion turn) best = default;
        for (int i = 0; i < 15; i++)
        {
            float bearing = (90 + (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 6) * Mathf.Deg2Rad;
            var at = fire + new Vector3(Mathf.Cos(bearing), 0, Mathf.Sin(bearing)) * 4.8f;
            at.y = camper.ground.SampleHeight(at) + camper.ground.transform.position.y;
            var turn = Quaternion.LookRotation(Vector3.ProjectOnPlane(fire - at, Vector3.up));
            if (i == 0) best = (at, turn);
            if (Physics.CheckBox(at + Vector3.up * 1.2f, new Vector3(Half + 0.15f, 0.8f, 0.35f), turn, ~0, QueryTriggerInteraction.Ignore)) continue;
            best = (at, turn);
            break;
        }
        line.SetPositionAndRotation(best.at, best.turn);
    }

    IEnumerator Drawing()
    {
        drawing = true;
        var page = GetComponent<LastPage>();
        while (page && stale)
        {
            stale = false;
            var drawn = new RenderTexture(512 * FishPrint.Most, Rows, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            yield return page.Print(drawn, root => Paint(page, root));
            Resources.UnloadAsset(ink);
            // shortcut: left behind if the scene is unloaded within these few frames; free it in OnDestroy once worlds are reloaded in play.
            var shown = new NativeArray<Color32>(drawn.width * drawn.height, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            var read = AsyncGPUReadback.RequestIntoNativeArray(ref shown, drawn, 0, TextureFormat.RGBA32);
            while (!read.done) yield return null;
            drawn.Release();
            Destroy(drawn);
            if (read.hasError) { shown.Dispose(); Debug.LogWarning("the fish prints could not be read back"); continue; }
            var texels = new Color32[shown.Length];
            for (int at = 0, part = texels.Length / 8; at < texels.Length; at += part) // an eighth a frame: all 15 MB at once held it up 8 ms
            {
                NativeArray<Color32>.Copy(shown, at, texels, at, part);
                yield return null;
            }
            shown.Dispose();
            var packing = Task.Run(() => Packed.Dxt1(texels, 512 * FishPrint.Most, Rows));
            while (!packing.IsCompleted) yield return null;
            Hold(packing.Result);
        }
        drawing = false;
    }

    /// What was drawn, kept in an eighth of its size.
    void Hold(byte[] packed)
    {
        var old = picture;
        picture = new(512 * FishPrint.Most, Rows, TextureFormat.DXT1, true) { name = "Fish prints", wrapMode = TextureWrapMode.Clamp, anisoLevel = 8 };
        picture.LoadRawTextureData(packed);
        picture.Apply(false, true);
        if (cloth) { cloth.SetTexture("_BaseColorMap", picture); cloth.SetColor("_BaseColor", Color.white); }
        Pot.Discard(old);
    }

    static readonly Color Cotton = new(0.62f, 0.57f, 0.47f); // unbleached; paler it shone at dusk, brighter than the tent
    Texture2D ink;
    void Paint(LastPage page, VisualElement root)
    {
        ink = Resources.Load<Texture2D>("fishprints");
        root.style.height = Rows;
        root.style.backgroundColor = Cotton;
        for (int i = 0; i < FishPrint.Hung.Count; i++) Draw(page, LastPage.Box(root, i * 512, 0, 512, LastPage.High), FishPrint.Hung[i], ink);
        var days = Days;
        for (int i = 0; i < days.Count; i++) DrawDay(page, LastPage.Box(root, (FishPrint.Hung.Count + i) * 512, 0, 512, LastPage.High), days[i], ink);
    }

    /// The name of the water, and under it dawn, evening and night, each fish lying as it was printed, at its true size as far as the cloth is wide; an empty place has only its hour.
    static void DrawDay(LastPage page, VisualElement sheet, DayCloth.Cloth cloth, Texture2D ink)
    {
        sheet.style.overflow = Overflow.Hidden;
        void Middle(string text, float y, int size) { float wide = LastPage.Long(text, size); page.Write(sheet, 256 - wide / 2, y, wide + 60, text, size); }
        Middle(cloth.reach, 40, 96);
        for (int i = 0; i < DayCloth.Parts.Length; i++)
        {
            float y = Head + i * Lane;
            var rule = LastPage.Box(sheet, 60, y, 392, 4);
            rule.style.backgroundColor = new Color(0.1f, 0.09f, 0.08f, 0.55f);
            Middle(DayCloth.Parts[i], y + 14, 70);
            if (DayCloth.In(cloth, DayCloth.Parts[i]) is not { } c) continue;
            var (k, at) = Lies(c, i);
            if (k >= 0 && ink) LastPage.Box(sheet, at.x, at.y, at.width, at.height).Add(new Image { image = ink, uv = Place(k), tintColor = Color.white, scaleMode = ScaleMode.StretchToFill, style = { width = at.width, height = at.height } });
            string words = $"{c.kind} {FishPrint.Long(c) * 100:0} cm, {(int)(c.hours / 24) + 1}일째";
            Middle(words, y + Fish, Mathf.Min(58, (int)(470 / LastPage.Long(words, 1))));
        }
    }

    const float Head = 180, Lane = 415, Fish = 330; // points: where dawn begins, how high each hour is, and how much of that its name and the fish take
    /// The picture of a fish in its hour, points from the sheet's upper left corner. One longer than the cloth is wide runs off it with its tail, as on real prints: made smaller, a large one looked like a small one.
    static (int kind, Rect at) Lies(Catch c, int hour)
    {
        int k = System.Array.IndexOf(Kinds, Species.Of(c.kind).model);
        float wide = Mathf.Min(870, FishPrint.Long(c) * Wider[Mathf.Max(0, k)] * LastPage.High / Day), high = wide / 3; // over 75 cm it would cover the words
        return (k, new Rect(Mathf.Max(20, 256 - wide / 2), Head + hour * Lane + 84 + (246 - high) / 2, wide, high));
    }

    /// The day's cloth as it lies while the next fish is printed on it (Printing): folded so that the hour of this one and the nearest one printed are to be seen. `bands`: those parts of it, points from its top, the far one first; `size`: how long the fish is drawn, m; the rest as On.
    internal static (float length, float wide, Rect place, Rect fish, float size, (float from, float to)[] bands) OnDay(Catch c)
    {
        int hour = System.Array.IndexOf(DayCloth.Parts, DayCloth.Part(c.hours));
        float Top(int i) => Head + i * Lane;
        var bands = new System.Collections.Generic.List<(float from, float to)> { (Top(hour), Top(hour) + Fish) };
        if (DayCloth.Open is { } open)
        {
            int near = Enumerable.Range(0, DayCloth.Parts.Length).Where(i => DayCloth.In(open, DayCloth.Parts[i]) != null).OrderBy(i => Mathf.Abs(i - hour)).First();
            if (near < hour) bands.Insert(0, (Top(near) + 84, Top(near + 1))); else bands.Add((Top(near), Top(near) + Fish));
            // An hour skipped: its name still looks out from under the fold, or it seemed cut out of the day.
            if (Mathf.Abs(near - hour) > 1) { bands.Insert(1, (Top(1), Top(1) + 100)); bands[2] = (bands[2].from + 8, bands[2].to); } // without its rule, which lay beside the fold like a second one
        }
        var (k, at) = Lies(c, hour);
        int own = bands.FindIndex(b => b.from - Top(hour) is >= 0 and < Fish);
        float all = bands.Sum(b => b.to - b.from), over = bands.Take(own).Sum(b => b.to - b.from) - (bands[own].from - Top(hour)), scale = Day / LastPage.High;
        return (512 * scale, all * scale, Place(Mathf.Max(0, k)), new Rect(at.x / 512, 1 - (over + at.yMax - Top(hour)) / all, at.width / 512, at.height / all), at.width * scale / Wider[Mathf.Max(0, k)], bands.ToArray());
    }

    /// Those parts of the open cloth as it hangs, drawn on `onto`; false while there is nothing on it.
    internal bool Already(RenderTexture onto, (float from, float to)[] bands)
    {
        if (!picture || DayCloth.Open == null) return false;
        float all = bands.Sum(b => b.to - b.from), down = 0;
        int column = FishPrint.Hung.Count + Days.Count - 1;
        foreach (var (from, to) in bands)
        {
            int y = Mathf.RoundToInt(down / all * onto.height), high = Mathf.RoundToInt((down + to - from) / all * onto.height) - y;
            var part = RenderTexture.GetTemporary(onto.width, high, 0, onto.format, RenderTextureReadWrite.sRGB);
            Graphics.Blit(picture, part, new Vector2(1f / FishPrint.Most, (to - from) / Rows), new Vector2((float)column / FishPrint.Most, 1 - to / Rows));
            Graphics.CopyTexture(part, 0, 0, 0, 0, onto.width, high, onto, 0, 0, 0, onto.height - y - high);
            RenderTexture.ReleaseTemporary(part);
            down += to - from;
        }
        return true;
    }

    static void Draw(LastPage page, VisualElement sheet, Catch c, Texture2D ink)
    {
        int k = System.Array.IndexOf(Kinds, Species.Of(c.kind).model);
        if (k >= 0 && ink)
        {
            // Upright, the snout at the top: the picture lies on its side.
            float room = LastPage.High - Words - Top, scale = LastPage.High / Tall(c), wide = FishPrint.Long(c) * Wider[k] * scale, high = wide / 3;
            var fish = new Image { image = ink, uv = Place(k), tintColor = Color.white, scaleMode = ScaleMode.StretchToFill };
            LastPage.Box(sheet, 256 - wide / 2, Top + (room - high) / 2, wide, high).Add(fish);
            (fish.style.width, fish.style.height, fish.style.rotate) = (wide, high, new Rotate(90));
        }
        float y = LastPage.High - Words;
        foreach (var (text, size) in new[] { (c.kind, 104), ($"{FishPrint.Long(c) * 100:0} cm  {c.kg:0.0} kg", 74), ($"{(int)(c.hours / 24) + 1}일째", 74) })
        {
            float wide = LastPage.Long(text, size);
            page.Write(sheet, 256 - wide / 2, y, wide + 60, text, size);
            y += size * 0.92f;
        }
    }

    /// They stir on their cord with the wind.
    void Update()
    {
        if (!line || !line.gameObject.activeSelf || (line.position - transform.position).sqrMagnitude > 20 * 20) return;
        for (int i = 0; i < sheets.Length; i++)
        {
            if (!sheets[i].gameObject.activeSelf) break;
            float blow = Wind.Force * (0.5f + Wind.Gust(sheets[i].position)), t = Time.time * 1.7f + i * 1.9f;
            sheets[i].localRotation = Quaternion.Euler(Mathf.Clamp(blow * 1.5f, 0, 9) * (0.6f + 0.4f * Mathf.Sin(t)), (i * 37 % 11 - 5) * 1.2f + Mathf.Sin(t * 0.6f) * 1.5f, 0);
        }
    }
}
