using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// The guide as the player sees it, over the saved lake, without play mode: the line, marks, compass, outlines and the map, by day and by night at 2560 x 1440. Logs/guide/NN/.
/// Tools/unity.sh GuideCheck.Run "GUIDE CHECKED"
public static class GuideCheck
{
    const int W = 2560, H = 1440;

    /// The line round a trout on a stick, the rod rest and the boat from 5 and 20 m, and the hearth. It must not break into dashes, nor run round the chinks between the stones. Logs/guide/edge-*.jpg
    /// Tools/unity.sh GuideCheck.Edge "EDGE SHOT"
    public static void Edge()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        Object.FindAnyObjectByType<Day>().Show(12);
        var player = GameObject.Find("Player");
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        var cam = player.GetComponentInChildren<Camera>();
        var guide = player.GetComponent<Guide>();
        foreach (var r in player.GetComponentsInChildren<Renderer>()) r.enabled = false;
        guide.Begin();
        guide.glow.enabled = true;
        // As over the fire: aslant, the stick through it from mouth to tail.
        var held = new GameObject("held").transform;
        held.SetPositionAndRotation(cam.transform.TransformPoint(0.05f, 0, 0.8f), cam.transform.rotation * Quaternion.Euler(0, 0, 35) * Quaternion.Euler(0, 90, 0));
        var fish = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Fish/trout.prefab"), held, false);
        fish.transform.localScale *= 0.55f;
        var stick = GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform;
        stick.SetParent(held, false);
        stick.localRotation = Quaternion.Euler(90, 0, 0);
        stick.localScale = new Vector3(0.012f, 0.6f, 0.012f);
        stick.GetComponent<Renderer>().sharedMaterial = player.GetComponent<Camper>().stickShape.GetComponentInChildren<Renderer>().sharedMaterial;
        Physics.SyncTransforms();
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var image = new Texture2D(W, H, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        void Shot(string name, Component thing, float strong)
        {
            Glow.Clear();
            Glow.Eye = cam.transform.position;
            Glow.Show(thing, new Color(Glow.Bright.r, Glow.Bright.g, Glow.Bright.b, strong), 99);
            Glow.Tick(1);
            for (int i = 0; i < 20; i++) cam.Render();
            RenderTexture.active = rt;
            image.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            Directory.CreateDirectory("Logs/guide");
            File.WriteAllBytes($"Logs/guide/edge-{name}.jpg", image.EncodeToJPG(94));
            RenderTexture.active = null;
            Debug.Log($"EDGE {name}: {Glow.Shapes.Count} shapes");
        }
        Shot("fish", fish.transform, 0.5f);
        held.gameObject.SetActive(false);
        var rest = Object.FindObjectsByType<CampSpot>(FindObjectsInactive.Include).First(s => s.kind == CampSpot.Kind.Rod).transform.parent;
        foreach (var (name, thing) in new[] { ("rest", rest), ("boat", Object.FindAnyObjectByType<Boat>().transform), ("hearth", player.GetComponent<Camper>().fire.transform) })
            foreach (float far in name == "hearth" ? new[] { 3f } : new[] { 5f, 20f })
            {
                var from = thing.position + new Vector3(0.8f, 0, 0.6f) * far; // from the land
                from.y = ground.SampleHeight(from) + ground.transform.position.y + Camper.Standing;
                cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(thing.position + Vector3.up * 0.4f - from));
                Shot($"{name}-{far:0}m", thing, 1);
            }
        Glow.Clear();
        Debug.Log("EDGE SHOT");
    }

    /// The tests of the goals, without a scene. Tools/unity.sh GuideCheck.Logic "LOGIC CHECKED"
    public static void Logic() => Debug.Log(MapCheck.Tests("LOGIC", "GoalTests") ? "LOGIC CHECKED" : "LOGIC FAILED");

    public static void Run()
    {
        bool good = MapCheck.Tests("GUIDE", "GoalTests");
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var player = GameObject.Find("Player");
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        if (!player.GetComponent<Guide>()) GuideBuilder.Add(player, ground);
        int k = 1; string folder;
        while (Directory.Exists(folder = $"Logs/guide/{k:00}")) k++;
        Directory.CreateDirectory(folder);

        var home = player.transform.position;
        var cam = player.GetComponentInChildren<Camera>();
        var guide = player.GetComponent<Guide>();
        var camper = player.GetComponent<Camper>();
        camper.fire.Begin();
        var forage = player.GetComponent<Forage>();
        forage.Begin(camper);
        forage.Follow(int.MaxValue);
        GuideBuilder.Trails(guide);
        GuideBuilder.Survey(player.GetComponent<SketchMap>());
        player.GetComponent<SketchMap>().Begin();
        Object.FindAnyObjectByType<Trees>()?.Spawn();
        guide.Begin();
        guide.Think();
        // The bank of the first task: the shore on every side of the tent, and how deep it is under a short, a middling and a long cast.
        {
            var tent = guide.Where("야영지").Value;
            float High(Vector3 p) => ground.SampleHeight(p) + ground.transform.position.y;
            for (int way = 0; way < 360; way += 15)
            {
                var over = Quaternion.Euler(0, way, 0) * Vector3.forward;
                float r = 0;
                while (r < 60 && High(tent + over * r) > -0.1f) r += 0.5f;
                if (r < 60) Debug.Log($"GUIDE shore at {way} degrees: {r:0} m from the tent, depth {string.Join(" / ", new[] { 6, 11, 14, 17 }.Select(m => (-High(tent + over * (r + m))).ToString("0.0")))} m");
            }
            // How far a cast goes, by the game's own line: held for so many seconds of the 1.1 that load it fully.
            foreach (float held in new[] { 0.3f, 0.55f, 0.8f, 1.1f })
            {
                var tip = new Vector3(0, 2.6f, 1.2f); // from the water's edge
                var sim = new FishingSim(tip, 0, 1);
                for (int i = 0; i < 60; i++) sim.Tick(1 / 60f, tip, 0, 0);
                sim.Cast((Vector3.forward + Vector3.up * 0.65f).normalized * Mathf.Lerp(7, 19, held / 1.1f));
                for (int i = 0; i < 480; i++) sim.Tick(1 / 60f, tip, 0, 0);
                float far = sim.FloatPosition.z;
                Debug.Log($"GUIDE cast held {held:0.00} s lies {far:0.0} m out: depth there west of the tent {string.Join(" / ", new[] { 225, 240, 255, 270 }.Select(w => { var o = Quaternion.Euler(0, w, 0) * Vector3.forward; float r = 0; while (High(tent + o * r) > -0.1f) r += 0.5f; return (-High(tent + o * (r + far))).ToString("0.0"); }))} m");
            }
            if (guide.Where(Goals.Bank) is { } at) Debug.Log($"GUIDE bank {at}, {Vector3.Distance(at, tent):0} m from the tent, {Vector3.Distance(at, player.transform.position):0} m from the player");
        }
        var goal = (Goals.Goal)typeof(Guide).GetField("goal", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(guide);
        Debug.Log($"GUIDE goal {goal.key} '{goal.words}' at {guide.Where(goal.where)}, player {player.transform.position}");
        foreach (var name in new[] { "야영지", Goals.Fire, Goals.Pile, Goals.Bed, Goals.Rest, Goals.Boat, Goals.Stream, Goals.Bank, Goals.Bait, Goals.Ground, "거울 못", "섬", "산속 온천", "폭포" })
            Debug.Log($"GUIDE place {name}: {(guide.Where(name) is { } at ? $"{at}, {Vector3.Distance(at, player.transform.position):0} m" : "NONE")}");

        void Shot(string name, bool all)
        {
            guide.Settle(all);
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;
            guide.Outline(all);
            Glow.Tick(1);
            guide.glow.enabled = true;
            for (int i = 0; i < 14; i++) cam.Render();
            RenderTexture.active = rt;
            Ink.Begin(W, H);
            guide.Draw(W, H);
            Ink.End();
            var image = new Texture2D(W, H, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            File.WriteAllBytes($"{folder}/{name}.jpg", image.EncodeToJPG(90));
            RenderTexture.active = null;
            cam.targetTexture = null;
            rt.Release();
            Debug.Log($"GUIDE {name}: {Glow.Shapes.Count} shapes");
            Glow.Clear();
        }
        var fire = camper.fire.transform.position;
        void Stand(Vector3 at, Vector3 to)
        {
            at.y = ground.SampleHeight(at) + ground.transform.position.y;
            player.transform.position = at;
            cam.transform.position = at + Vector3.up * Camper.Standing;
            cam.transform.LookAt(to);
            player.transform.rotation = Quaternion.Euler(0, cam.transform.eulerAngles.y, 0);
            cam.transform.LookAt(to);
            Physics.SyncTransforms();
            forage.Follow(int.MaxValue);
            guide.Think();
        }
        var rest = guide.Where(Goals.Rest) ?? fire;
        foreach (var (hour, when) in new[] { (11f, "day"), (22.5f, "night") })
        {
            Object.FindAnyObjectByType<Day>()?.Show(hour);
            Stand(home, guide.Where(Goals.Bank) ?? fire);
            Shot($"{when}-1-lake", false);
            Stand(rest + (fire - rest).normalized * 2.4f, rest + Vector3.up * 0.7f);
            Shot($"{when}-2-rods", false);
            Stand(fire + (rest - fire).normalized * 7 + Vector3.right * 2, fire);
            Shot($"{when}-3-look-around", true);
            // A swarm and a rise, as the wildlife tells of them.
            var bank = guide.Where(Goals.Bank) ?? fire;
            var out_ = (bank - fire).normalized;
            Glow.Note("날벌레 떼", new Vector3(bank.x, 1.2f, bank.z) + out_ * 7, 0.8f, 99);
            Glow.Note("물고기", new Vector3(bank.x, 0.05f, bank.z) + out_ * 14 + Vector3.right * 5, 0.5f, 99);
            Stand(bank, bank + out_ * 12);
            Shot($"{when}-4-water", true);
        }

        // The page: paper, the drawing and its words, then the red pencil. At the start, and later with the goal and marks far away.
        var map = player.GetComponent<SketchMap>();
        void Page(string name) => GuideCheck.Page(map, guide, $"{folder}/{name}.jpg");
        Stand(home, guide.Where(Goals.Bank) ?? fire);
        map.Glance();
        Page("map-1-start");
        // As after words about the brook and the island, a mark of one's own, and the way to the brook to be found.
        foreach (string said in new[] { "비로 개울이 불고 흐려졌다", "섬에서 큰 곤들매기가 솟았다" }) typeof(Guide).GetMethod("Listen", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(guide, new object[] { said });
        var kept = typeof(Guide).GetField("kept", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(guide);
        void Keep(string what, object now) => kept.GetType().GetField(what).SetValue(kept, now);
        foreach (string done in new[] { "cast", "ate", "bait", "rod", "slept", "marked" }) Keep(done, true);
        Keep("x", home.x + 60); Keep("z", home.z + 320);
        Angler.Catches.Add(new Catch { kind = "무지개송어", kg = 0.6f, where = "동쪽 물가", hours = 21 });
        for (float t = 0; t <= 1; t += 0.05f) { Stand(Vector3.Lerp(home, home + new Vector3(40, 0, 260), t), fire); map.Glance(); }
        Page("map-2-to-the-brook");
        Angler.Catches.Clear();
        Debug.Log((good ? "GUIDE CHECKED " : "GUIDE TESTS FAILED ") + Path.GetFullPath(folder));
    }

    /// The spread as the notebook shows it, with the red pencil of the guide, in the hand of the notebook: the screen's letters are a third wider, and words lay over each other that do not in the game.
    internal static void Page(SketchMap map, Guide guide, string file)
    {
        guide.Think();
        var written = map.Compose();
        var ink = (Texture2D)typeof(SketchMap).GetField("shown", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(map);
        var sheet = new Texture2D(ink.width, ink.height);
        sheet.SetPixels32(ink.GetRawTextureData().Select(d => (Color32)Color.Lerp(new Color(0.86f, 0.82f, 0.73f), new Color(0.13f, 0.125f, 0.13f), d / 255f)).ToArray());
        sheet.Apply();
        var page = new RenderTexture(ink.width, ink.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(sheet, page);
        RenderTexture.active = page;
        var font = typeof(Ink).GetField("font", BindingFlags.NonPublic | BindingFlags.Static);
        void Letters(Font hand) { font.SetValue(null, hand); ((System.Collections.IDictionary)typeof(Ink).GetField("known", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null)).Clear(); }
        Letters(map.GetComponent<LastPage>().hand);
        Ink.Begin(ink.width, ink.height);
        foreach (var (title, note, at) in written)
        {
            float y = ink.height - at.yMax + 37;
            Ink.Text(title, new Vector2(at.x, y), 62, new Color(0.1f, 0.1f, 0.14f));
            foreach (var row in note.Split('\n')) Ink.Text(row, new Vector2(at.x, y += 44), 44, new Color(0.1f, 0.1f, 0.14f));
        }
        foreach (var (icon, dot, size, words, turn) in guide.OnMap())
        {
            var p = new Vector2(dot.x, ink.height - dot.y);
            Ink.Mark(icon, p, size, Guide.Red, turn);
            Ink.Text(words, p + new Vector2(size * 0.6f + 6, 0), Guide.Letters(size), Guide.Red);
        }
        Ink.End();
        Letters(null);
        var drawn = new Texture2D(ink.width, ink.height, TextureFormat.RGB24, false);
        drawn.ReadPixels(new Rect(0, 0, ink.width, ink.height), 0, 0);
        File.WriteAllBytes(file, drawn.EncodeToJPG(90));
        RenderTexture.active = null;
    }

    /// What it costs at 2560 x 1440: thinking and words on the processor, and the pictures with the outlines against those without. Tools/unity.sh GuideCheck.Cost "GUIDE COST"
    static byte[] pixels;
    public static void Cost()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var player = GameObject.Find("Player");
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        if (!player.GetComponent<Guide>()) GuideBuilder.Add(player, ground);
        var (cam, guide, fire) = (player.GetComponentInChildren<Camera>(), player.GetComponent<Guide>(), player.GetComponent<Camper>().fire.transform.position);
        player.GetComponent<SketchMap>().Begin();
        Object.FindAnyObjectByType<Trees>()?.Spawn();
        guide.Begin();
        Object.FindAnyObjectByType<Day>()?.Show(11);
        var rest = guide.Where(Goals.Rest) ?? fire;
        var at = rest + (fire - rest).normalized * 2.4f;
        at.y = ground.SampleHeight(at) + ground.transform.position.y;
        player.transform.position = at;
        cam.transform.position = at + Vector3.up * Camper.Standing;
        cam.transform.LookAt(rest + Vector3.up * 0.7f);
        guide.Think();
        guide.Settle(false);

        var clock = System.Diagnostics.Stopwatch.StartNew();
        double Took(int times, System.Action what) { clock.Restart(); for (int i = 0; i < times; i++) what(); return clock.Elapsed.TotalMilliseconds / times; }
        var small = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = small;
        var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
        void Frame() { cam.Render(); RenderTexture.active = small; pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); }
        for (int i = 0; i < 20; i++) Frame();
        // One picture without and one with, over and over: the machine is never quiet, so only the middle of the differences says anything.
        void Costs(string name, System.Action on, System.Action off)
        {
            var more = new System.Collections.Generic.List<double>();
            for (int i = 0; i < 44; i++)
            {
                bool first = i % 2 == 0; // neither always goes first
                double One(bool with) { if (with) on(); else off(); return Took(1, Frame); }
                double a = One(first), b = One(!first);
                if (i > 3) more.Add(first ? a - b : b - a);
            }
            more.Sort();
            Debug.Log($"GUIDE COST {name}: {more[20]:0.00} ms, half of them {more[10]:0.00} to {more[30]:0.00}, {Glow.Shapes.Count} outlines");
        }
        // The pictures are made 21 times over in one frame against once: what one of them costs, clear of the noise.
        void Once(string name, bool all)
        {
            var more = new System.Collections.Generic.List<double>();
            for (int i = 0; i < 24; i++)
            {
                Shine(all);
                double One(int times) { GlowPass.Times = times; return Took(1, Frame); }
                double a = One(i % 2 == 0 ? 21 : 1), b = One(i % 2 == 0 ? 1 : 21);
                if (i > 3) more.Add((i % 2 == 0 ? a - b : b - a) / 20);
            }
            GlowPass.Times = 1;
            more.Sort();
            Debug.Log($"GUIDE COST one drawing {name}: {more[10]:0.000} ms, half of them {more[5]:0.000} to {more[15]:0.000}, {Glow.Shapes.Count} outlines");
        }
        void Shine(bool all) { Glow.Clear(); guide.Outline(all); Glow.Tick(1); guide.glow.enabled = true; }
        Costs("nothing against nothing", () => guide.glow.enabled = false, () => guide.glow.enabled = false);
        Costs("the pass with nothing to draw", () => { Glow.Clear(); guide.glow.enabled = true; }, () => guide.glow.enabled = false);
        Costs("near by", () => Shine(false), () => guide.glow.enabled = false);
        Costs("looking round", () => Shine(true), () => guide.glow.enabled = false);
        Once("near by", false);
        // The whole camp before the eyes: the most there is to outline.
        var back = fire + (rest - fire).normalized * 7 + Vector3.right * 2;
        back.y = ground.SampleHeight(back) + ground.transform.position.y + Camper.Standing;
        cam.transform.position = back;
        cam.transform.LookAt(fire);
        Once("looking round", true);
        RenderTexture.active = small;
        for (int i = 0; i < 5; i++) { Ink.Begin(W, H); guide.Draw(W, H); Ink.End(); }
        double draw = Took(50, () => { Ink.Begin(W, H); guide.Draw(W, H); Ink.End(); });
        Debug.Log($"GUIDE COST processor: think {Took(50, guide.Think):0.000} ms four times a second, outline {Took(50, () => guide.Outline(false)):0.000} ms ten times a second, words {draw:0.000} ms a frame");
        // Garbage, once everything has been drawn before.
        void Garbage(string name, System.Action what)
        {
            for (int i = 0; i < 5; i++) what();
            // Counted by the profiler's own mark, as Unity's tests do; the bytes by how the heap grows. (GetAllocatedBytesForCurrentThread always says 0 here.)
            var marks = UnityEngine.Profiling.Recorder.Get("GC.Alloc");
            marks.FilterToCurrentThread();
            marks.enabled = false; marks.enabled = true;
            for (int i = 0; i < 100; i++) what();
            marks.enabled = false;
            System.GC.Collect();
            long before = System.GC.GetTotalMemory(false);
            for (int i = 0; i < 400; i++) what();
            Debug.Log($"GUIDE COST garbage {name}: {marks.sampleBlockCount / 100f:0.00} pieces a time, {(System.GC.GetTotalMemory(false) - before) / 400} bytes");
        }
        Garbage("of a thousand bytes, to see that they are counted", () => pixels = new byte[1000]);
        foreach (bool all in new[] { false, true })
        {
            guide.Settle(all);
            Garbage("outline" + (all ? " all" : ""), () => guide.Outline(all));
            Garbage("words" + (all ? " all" : ""), () => { Ink.Begin(W, H); guide.Draw(W, H); Ink.End(); });
        }
        Garbage("think", guide.Think);
        RenderTexture.active = null;
        cam.targetTexture = null;
    }
}
