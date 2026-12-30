using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;

/// The fish spreads of the notebook as flat pictures, from a made-up season of catches, without play mode: Logs/notebook/NN/spread-K.png.
/// Tools/unity.sh NotebookCheck.Pages "NOTEBOOK SEEN"
public static class NotebookCheck
{
    public static void Pages()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var book = Object.FindAnyObjectByType<Notebook>();
        var paper = book.GetComponent<LastPage>();
        PlacesBuilder.Drawings(book); // the saved scene may be from before the last kind was added
        double day = 24;
        Angler.Catches.Clear();
        void Caught(string kind, float kg, double hours, string where, bool free = false, bool weak = false, string by = null) => Angler.Catches.Add(new Catch { kind = kind, kg = kg, hours = hours, where = where, released = free, weak = weak, by = by });
        Caught("무지개송어", 0.42f, day + 6.5, "동쪽 물가");
        Caught("무지개송어", 1.35f, 2 * day + 18.2, "쓰러진 전나무 끝");
        Caught("무지개송어", 0.6f, 3 * day + 7.1, "동쪽 물가", true);
        Caught("곤들매기", 0.8f, 2 * day + 5.4, "섬");
        Caught("피라미", 0.03f, day + 13, "개울", true, by: "bait:5");
        Caught("붕어", 0.35f, 4 * day + 5.2, "잠긴 나무", by: "bait:6");
        Caught("붕어", 0.52f, 4 * day + 6.0, "잠긴 나무", by: "bait:6");
        Caught("잉어", 4.6f, 5 * day + 14.5, "잠긴 나무");
        Caught("빙어", 0.015f, 3 * day + 6.2, "섬");
        Caught("빙어", 0.021f, 3 * day + 6.3, "섬");
        Caught("쏘가리", 0.7f, 6 * day + 19.4, "먼 물가");
        Caught("산천어", 0.22f, 2 * day + 10, "개울", by: "fly:0");
        Caught("열목어", 1.6f, 5 * day + 7.5, "폭포 밑", true);
        // A well-filled book: let go tired, kept in the shade, and the big ones not landed yet.
        Caught("무지개송어", 0.5f, 4 * day + 19.1, "쓰러진 전나무 끝", true, true);
        Caught("곤들매기", 0.65f, 3 * day + 5.9, "섬", true);
        Caught("곤들매기", 0.9f, 6 * day + 6.1, "섬");
        Caught("산천어", 0.3f, 4 * day + 9.4, "개울", true, true, "fly:0");
        Caught("산천어", 0.18f, 6 * day + 8.2, "폭포 턱 밑", true, by: "fly:0");
        Caught(Species.Taimen, 9.5f, 6 * day + 20.3, "호수 한가운데", true);
        Caught(Species.Eel, 0.6f, 2 * day + 0.5, "개울", by: "ledger:6");
        for (int i = 0; i < Angler.Catches.Count; i++)
        {
            var c = Angler.Catches[i];
            c.reach = c.where switch { "잠긴 나무" => Beats.Wood, "섬" => Beats.Isle, "호수 한가운데" => Beats.Drop, "폭포 밑" or "폭포 턱 밑" => Beats.Pool, "개울" => i % 2 == 0 ? Beats.Bend : null, _ => Beats.Shore };
            Angler.Catches[i] = c;
        }
        // What was seen: signs, hatches, the old fish.
        Diary.Restore(null);
        foreach (var (what, d, h) in new[] { ("spate", 1, 18.0), ("hatch", 2, 18.2), ("old 무지개송어", 2, 18.6), ("ground Mouth", 4, 21.5), ("old 무지개송어", 4, 6.3), ("old 산천어", 5, 7.2), ("old 무지개송어", 5, 18.4), ("old 무지개송어 on", 5, 18.5), ("omen rain", 7, 20.0), ("omen spawn", 8, 18.0), ("crucian spawn", 9, 6.0), ("crucian hungry", 9, 13.0), ("omen rain", 9, 20.0), ("pressure", 6, 9.5) })
            Diary.Saw(what, d * day + h);
        Wishes.Choose(Angler.Catches, 9 * day + 5);
        Retrieve.Learnt.Clear();
        foreach (var l in new[] { "무지개송어|3|1", "무지개송어|3|1", "무지개송어|1|0", "쏘가리|4|0", "곤들매기|2|0", "곤들매기|2|0", Species.Taimen + "|2|1" }) Retrieve.Learnt.Add(l);
        OldTrout.All.Clear();
        OldTrout.All.AddRange(Object.FindObjectsByType<OldTrout>(FindObjectsInactive.Include));
        if (OldTrout.All.Count == 0) // a scene from before them
            foreach (var (kind, kg, place) in new[] { ("무지개송어", 2.6f, "쓰러진 전나무 끝"), ("산천어", 0.9f, "폭포 턱 밑") })
            {
                var o = new GameObject("Old " + kind).AddComponent<OldTrout>();
                (o.kind, o.kg, o.place) = (kind, kg, place);
                OldTrout.All.Add(o);
            }
        OldTrout.Seen.Clear();
        foreach (var o in OldTrout.All) OldTrout.Seen.Add(o.kind);
        Learnt();
        try { foreach (var (stand, lands) in Object.FindAnyObjectByType<Guide>().Posts) Debug.Log($"POST {stand} lands {lands} drift {Brook.Drift(lands).magnitude:0.00} slow {Angler.Slow(lands)}"); }
        catch (System.Exception e) { Debug.Log("POST none: " + e.Message); }
        Debug.Log("NOTEBOOK old ones " + string.Join(", ", OldTrout.All.ConvertAll(o => $"{o.kind} {o.kg}kg {o.place}")));
        Save.Clock = () => 7 * day;
        // Fish held up to the camera: pictures from earlier checks stand in for the player's.
        Save.Folder = Path.GetFullPath("Logs/notebook/save");
        Directory.CreateDirectory(Path.Combine(Save.Folder, "photos"));
        Photos.All.Clear();
        foreach (var (kind, kg, picture) in new[] { ("잉어", 4.6f, "Logs/landing/16/1-carp.jpg"), ("무지개송어", 0.6f, "Logs/landing/22/dry-1-wet.jpg"), ("무지개송어", 1.35f, "Logs/landing/16/4-taimen-boat.jpg"), ("열목어", 1.6f, "Logs/landing/16/3-lenok-held-in-water.jpg") })
        {
            // In a worktree the pictures are in the main checkout's Logs.
            string from = File.Exists(picture) ? picture : Path.Combine(Path.GetFullPath("."), "../../..", picture);
            if (!File.Exists(from)) from = Directory.GetFiles("Logs", "*.jpg", SearchOption.AllDirectories).FirstOrDefault(f => !f.Contains("notebook")); // any picture: the print only has to stand where it stands
            if (from == null) { Debug.Log("NOTEBOOK no picture " + picture); continue; }
            string file = Path.GetFileName(picture).Replace(".jpg", "") + "-" + kind.GetHashCode().ToString("x") + ".jpg";
            File.Copy(from, Path.Combine(Save.Folder, "photos", file), true);
            Photos.All.Add(new Photo { file = file, hours = 3 * day, kind = kind, kg = kg });
        }
        Debug.Log($"NOTEBOOK best trout print {Photos.Best("무지개송어")?.file} (should be the 1.35 kg one), carp {Photos.Best("잉어")?.file}, char {Photos.Best("곤들매기")?.file ?? "none"}");
        Flavour.Tasted.Clear();
        foreach (var k in new[] { "무지개송어", "잉어", "쏘가리", "빙어" }) Flavour.Ate(k); // eaten, done right
        int n = 1; string folder;
        while (Directory.Exists(folder = $"Logs/notebook/{n:00}")) n++;
        Directory.CreateDirectory(folder);
        var draw = typeof(Notebook).GetMethod("Draw", BindingFlags.Instance | BindingFlags.NonPublic);
        // The first leaf again in the evening before rain and in the morning after it; then on the first evening, with nothing in it but the first fish.
        var early = Angler.Catches.Where(c => c.hours < 24).ToList();
        early.Add(new Catch { kind = "무지개송어", kg = 0.42f, hours = 18.5, where = "동쪽 물가" });
        for (int shot = 0; shot < Notebook.Spreads + 7; shot++)
        {
            int at = shot < Notebook.Spreads ? shot : 0;
            double now = shot == Notebook.Spreads ? 9 * day + 21 : shot == Notebook.Spreads + 1 ? 9 * day + 7 : 20;
            if (shot == 0) typeof(OldTrout).GetField("clues", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(OldTrout.All[0], 7);
            Save.Clock = () => shot < Notebook.Spreads ? 7 * day + 21 : now;
            if (shot == Notebook.Spreads + 2) { Diary.Restore(null); Angler.Catches.Clear(); Angler.Catches.AddRange(early); }
            // Last, the outlines of a young journey, with the kinds only glimpsed so far.
            if (shot == Notebook.Spreads + 6) { at = 0; now = 19 * day + 21.5; Crowded(); }
            else if (shot > Notebook.Spreads + 2) { at = shot - Notebook.Spreads; foreach (var k in Notebook.Kinds) Diary.Saw("glimpse " + k, 18.6); }
            int page = at;
            Picture(paper, root => { if (page == Notebook.MapAt) Everywhere(book.gameObject).Fill(root, paper); else draw.Invoke(book, new object[] { root, page }); }, $"{folder}/spread-{shot + 1}.jpg");
        }
        Debug.Log("NOTEBOOK SEEN " + Path.GetFullPath(folder));
    }

    /// A spread drawn as the game draws it, and written to a file.
    internal static void Picture(LastPage paper, System.Action<UnityEngine.UIElements.VisualElement> fill, string file, RenderTexture onto = null)
    {
        var runtime = System.Type.GetType("UnityEngine.UIElements.UIElementsRuntimeUtility, UnityEngine.UIElementsModule");
        var spread = onto ? onto : LastPage.Blank(LastPage.Wide * 2);
        var print = paper.Print(spread, fill);
        // Outside play mode nothing updates the panel: do it between the steps of the printing.
        for (int step = 0; step < 6 && Step(print); step++)
        {
            runtime.GetMethod("UpdatePanels", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(null, null);
            foreach (var m in runtime.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                if (m.Name == "RepaintPanels" && m.GetParameters().Length == 1) m.Invoke(null, new object[] { false });
            runtime.GetMethod("RenderOffscreenPanels", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(null, null);
        }
        RenderTexture.active = spread;
        var image = new Texture2D(spread.width, spread.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, spread.width, spread.height), 0, 0);
        File.WriteAllBytes(file, image.EncodeToJPG(88));
        RenderTexture.active = null;
    }

    /// A long journey: day 60 with 120 and then 1500 catches of every kind at every water, and as many sights as are kept. The words of the map lie clear of each other and on the page,
    /// how long each spread takes, and how big and how slow the save is. Pictures as for Pages. Logs LONG OK or LONG WRONG.
    public static void Long()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var book = Object.FindAnyObjectByType<Notebook>();
        var paper = book.GetComponent<LastPage>();
        PlacesBuilder.Drawings(book);
        int wrong = 0;
        void Must(bool so, string what) { if (!so) wrong++; Debug.Log($"{(so ? "ok   " : "WRONG")} {what}"); }
        double now = 59 * 24 + 21;
        Save.Clock = () => now;
        int n = 1; string folder;
        while (Directory.Exists(folder = $"Logs/notebook/long-{n:00}")) n++;
        Directory.CreateDirectory(folder);
        Save.Folder = Path.GetFullPath(folder) + "/save";
        OldTrout.All.Clear();
        OldTrout.All.AddRange(Object.FindObjectsByType<OldTrout>(FindObjectsInactive.Include));
        foreach (var o in OldTrout.All) { OldTrout.Seen.Add(o.kind); typeof(OldTrout).GetField("clues", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(o, 7); }
        foreach (var k in Notebook.Kinds) Flavour.Ate(k);
        Save.Part("caught", () => Angler.Catches.ToList(), list => { Angler.Catches.Clear(); Angler.Catches.AddRange(list); });
        Save.Part("diary", () => Diary.Seen, Diary.Restore);
        Save.Restart();
        var draw = typeof(Notebook).GetMethod("Draw", BindingFlags.Instance | BindingFlags.NonPublic);
        var waters = new[] { "동쪽 물가", "쓰러진 전나무 끝", "잠긴 나무", "먼 물가", "호수 한가운데", "섬", "개울", "폭포 밑", "폭포 턱 밑", "산정 호수", "거울 못" };
        var ways = new[] { "bait:5", "bait:6", "bait:7", "bait:8", "ledger:6", "fly:1", "nymph", "tied:0.5:1.3", "lure" };
        var map = Everywhere(book.gameObject);
        var clock = new System.Diagnostics.Stopwatch();
        foreach (int many in new[] { 120, 1500 })
        {
            Angler.Catches.Clear();
            Diary.Restore(null);
            var dice = new System.Random(5);
            for (int i = 0; i < many; i++)
            {
                double hours = 24 + (now - 24) * i / many;
                var kind = Species.Of(Notebook.Kinds[dice.Next(Notebook.Kinds.Length)]);
                Angler.Catches.Add(new Catch { kind = kind.name, kg = Mathf.Lerp(kind.haunts[0].small, kind.haunts[0].large, (float)dice.NextDouble()), hours = hours, where = waters[dice.Next(waters.Length)], released = dice.Next(2) == 0, weak = dice.Next(6) == 0, by = ways[dice.Next(ways.Length)] });
            }
            for (int d = 0; d < 60; d++)
                foreach (var (what, h) in new[] { ("cast", 5.0), ("old 무지개송어", 5.5), ("spate", 7.0), ("ground Mouth", 8.0), ("ground Downwind", 8.1), ("glimpse " + Species.Taimen, 8.2), ("hatch", 18.0), ("omen rain", 20.1) }) Diary.Saw(what, d * 24 + h);
            // The map's words.
            clock.Restart();
            var words = map.Compose();
            Debug.Log($"LONG {many} catches, {Diary.Seen.Count} sights: the map in {clock.ElapsedMilliseconds} ms");
            var all = words.Select(w => (w.name, w.at)).ToList();
            foreach (var row in (System.Collections.IEnumerable)typeof(SketchMap).GetMethod("Beside", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null)) { var (text, at, _) = ((string, Rect, int))row; all.Add((text, at)); }
            for (int i = 0; i < all.Count; i++)
            {
                var a = all[i].at;
                if (a.yMin < 0 || a.yMax > LastPage.High || a.xMin < 0 || a.xMax > LastPage.Wide * 2) Must(false, $"\"{all[i].Item1}\" runs off the page: {a}");
                for (int j = 0; j < i; j++) if (all[j].at.Overlaps(a) && Mathf.Min(a.xMax, all[j].at.xMax) - Mathf.Max(a.xMin, all[j].at.xMin) > 6 && Mathf.Min(a.yMax, all[j].at.yMax) - Mathf.Max(a.yMin, all[j].at.yMin) > 6) Must(false, $"\"{all[i].Item1}\" lies over \"{all[j].Item1}\": {a} and {all[j].at}");
            }
            Must(words.Count >= 9, $"{words.Count} places on the map, {all.Count - words.Count} rows beside it");
            for (int at = 0; at < Notebook.Spreads; at++)
            {
                clock.Restart();
                long filled = 0;
                Picture(paper, root => { clock.Restart(); if (at == Notebook.MapAt) map.Fill(root, paper); else draw.Invoke(book, new object[] { root, at }); filled = clock.ElapsedMilliseconds; }, $"{folder}/{many}-{at + 1}.jpg");
                Must(filled < 150, $"spread {at + 1} is filled in {filled} ms"); // the map's first is part of what a page's turn may cost
            }
            clock.Restart(); bool wrote = Save.Write(); long writes = clock.ElapsedMilliseconds;
            clock.Restart(); bool read = Save.Continue(); long reads = clock.ElapsedMilliseconds;
            Must(wrote && read && Angler.Catches.Count == many && reads < 200 && writes < 200, $"{new FileInfo(Save.Folder + "/save.json").Length / 1024} kB, written in {writes} ms, read in {reads} ms, {Angler.Catches.Count} catches");
        }
        Debug.Log((wrong == 0 ? "LONG OK " : $"LONG WRONG {wrong} ") + Path.GetFullPath(folder));
    }

    /// The fullest leaf there can be: twenty days on which everything happened, both old fish lost, on the evening with the most signs.
    static void Crowded()
    {
        Diary.Restore(null);
        Angler.Catches.Clear();
        foreach (var o in OldTrout.All) typeof(OldTrout).GetField("clues", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(o, 7);
        for (int d = 0; d < 20; d++)
        {
            foreach (var (what, h) in new[] { ("cast", 5.0), ("old 무지개송어", 5.5), ("old 산천어", 6.0), ("crucian spawn", 6.5), ("spate", 7.0), ("pressure", 7.5), ("ground Mouth", 8.0), ("ground Downwind", 8.1), ("glimpse 열목어", 8.2), ("crucian hungry", 12.0), ("hatch", 18.0), ("old 무지개송어 on", 18.2), ("old 산천어 on", 18.4), ("omen spawn", 20.0), ("omen rain", 20.1), ("omen mist", 21.0) })
                Diary.Saw(what, d * 24 + h);
            foreach (var (kind, where, h) in new[] { (Notebook.Kinds[d % 11], "호수 한가운데", 9.0), ("무지개송어", "쓰러진 전나무 끝", 6.0), ("은곤들매기", "산정 호수", 17.0), ("메기", "잠긴 나무", 22.0), (Species.Eel, "개울", 23.0) })
                if (h < 21.5 || d < 19) Angler.Catches.Add(new Catch { kind = kind, kg = 0.1f + d * 0.05f, hours = d * 24 + h, where = where, by = "fly:" + (1 + d % 2) });
            var rain = Weather.Of(d);
            if (rain.Comes && rain.Strength > 0) for (int i = 0; i < 2; i++) { Angler.Catches.Add(new Catch { kind = "산천어", kg = 0.2f, hours = rain.Start - 0.8, where = "개울" }); Angler.Catches.Add(new Catch { kind = "산천어", kg = 0.2f, hours = rain.Start + rain.Long + 0.2, where = "개울" }); }
        }
    }

    /// The map of somebody who has been to every place.
    static SketchMap Everywhere(GameObject player)
    {
        if (!player.TryGetComponent<SketchMap>(out var map)) { MapBuilder.Add(player, GameObject.Find("Ground").GetComponent<Terrain>()); map = player.GetComponent<SketchMap>(); }
        map.Begin();
        var home = player.transform.position;
        var way = new[] { new Vector2(home.x, home.z), Sites.Bay, Sites.Pass, Sites.Pond, Sites.Hut, Sites.Foot, Sites.Summit, Sites.Hut, new Vector2(home.x, home.z), Brook.Mouth, new Vector2(Brook.Pool.x, Brook.Pool.z), Brook.Mouth, Island.Centre, new Vector2(home.x, home.z) };
        for (int i = 1; i < way.Length; i++)
            for (float t = 0; t < 1; t += 10 / (way[i] - way[i - 1]).magnitude)
            {
                var p = Vector2.Lerp(way[i - 1], way[i], t);
                player.transform.position = new Vector3(p.x, Mathf.Max(0, map.ground.SampleHeight(new Vector3(p.x, 0, p.y)) + Landscape.Bottom), p.y);
                map.Glance();
            }
        player.transform.position = home;
        return map;
    }

    /// The learnt line, second under the name: the method it took most often. Notebook is outside the tested assemblies, so it is checked here.
    static void Learnt()
    {
        var keep = Retrieve.Learnt.ToList();
        Retrieve.Learnt.Clear();
        Catch C(string by) => new Catch { kind = "산천어", kg = 0.2f, hours = 30, where = "개울", by = by };
        void Is(string want, params Catch[] met)
        {
            string got = Notebook.Notes(met.ToList()).ElementAt(1);
            if (!got.StartsWith(want)) throw new System.Exception($"NOTEBOOK learnt line: {got} (wanted {want})");
        }
        Is("갈색 파리를 흘려서 물었다 (3번).", C("fly:0"), C("fly:0"), C("fly:0"), C("bait:6"));
        Is("지렁이로 찌낚시 (2번).", C("bait:6"), C("bait:6"), C("fly:1"));
        Is("생선 조각으로 찌낚시.", C("bait:8"));
        Is("지렁이로 바닥낚시 (2번).", C("ledger:6"), C("ledger:6"), C("bait:6"));
        Is("봉돌로 바닥낚시.", C("ledger"));
        Is("손수 맨 하루살이 파리를 흘려서 물었다 (2번).", C("tied:1:1.3"), C("tied:1:1.3"), C("fly:0"));
        Retrieve.Took("산천어", Style.Twitch); Retrieve.Took("산천어", Style.Twitch);
        Is("스푼으로 톡톡 튕기며 감기에 물었다 (2번).", C("bait:6"), C(null));
        Retrieve.Learnt.Clear();
        Is("개울에서", C(null), C(null)); // catches from old saves: no learnt line
        Retrieve.Learnt.AddRange(keep);
        Debug.Log("NOTEBOOK learnt lines right");
        // The big one's line leaves out the place the line above it has named.
        var old = OldTrout.All.Find(o => o.kind == "무지개송어");
        if (old)
        {
            OldTrout.Seen.Add(old.kind);
            var lines = Notebook.Notes(new[] { new Catch { kind = old.kind, kg = 0.5f, hours = 30, where = old.place }, new Catch { kind = old.kind, kg = 0.4f, hours = 31, where = old.place } }.ToList()).ToList();
            if (!lines.Contains("저녁마다 크게 구르는 놈이 있다.")) throw new System.Exception("NOTEBOOK big one line: " + string.Join(" / ", lines));
        }
    }

    static bool Step(IEnumerator e) { try { return e.MoveNext(); } catch (System.Exception x) { Debug.Log("NOTEBOOK step " + x.Message); return false; } }
}
