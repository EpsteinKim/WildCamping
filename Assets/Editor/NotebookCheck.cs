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
        // What was seen: signs, hatches, the old fish.
        Diary.Restore(null);
        foreach (var (what, d, h) in new[] { ("spate", 1, 18.0), ("hatch", 2, 18.2), ("old 무지개송어", 2, 18.6), ("ground Mouth", 4, 21.5), ("old 무지개송어", 4, 6.3), ("old 산천어", 5, 7.2), ("old 무지개송어", 5, 18.4), ("old 무지개송어 on", 5, 18.5), ("omen rain", 7, 20.0), ("omen spawn", 8, 18.0), ("crucian spawn", 9, 6.0), ("crucian hungry", 9, 13.0), ("omen rain", 9, 20.0), ("pressure", 6, 9.5) })
            Diary.Saw(what, d * day + h);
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
        var runtime = System.Type.GetType("UnityEngine.UIElements.UIElementsRuntimeUtility, UnityEngine.UIElementsModule");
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
            var spread = LastPage.Blank(LastPage.Wide * 2);
            int page = at;
            var print = paper.Print(spread, root => { if (page == Notebook.MapAt) Everywhere(book.gameObject).Fill(root, paper); else draw.Invoke(book, new object[] { root, page }); });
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
            File.WriteAllBytes($"{folder}/spread-{shot + 1}.jpg", image.EncodeToJPG(88));
            RenderTexture.active = null;
        }
        Debug.Log("NOTEBOOK SEEN " + Path.GetFullPath(folder));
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
        Is("손수 맨 흰 큰 파리를 흘려서 물었다 (2번).", C("tied:1:1.3"), C("tied:1:1.3"), C("fly:0"));
        Retrieve.Took("산천어", Style.Twitch); Retrieve.Took("산천어", Style.Twitch);
        Is("스푼으로 톡톡 채며 감기에 물었다 (2번).", C("bait:6"), C(null));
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
