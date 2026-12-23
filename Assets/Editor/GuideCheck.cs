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

        var cam = player.GetComponentInChildren<Camera>();
        var guide = player.GetComponent<Guide>();
        var camper = player.GetComponent<Camper>();
        camper.fire.Begin();
        var forage = player.GetComponent<Forage>();
        forage.Begin(camper);
        forage.Follow(int.MaxValue);
        player.GetComponent<SketchMap>().Begin();
        Object.FindAnyObjectByType<Trees>()?.Spawn();
        guide.Begin();
        guide.Think();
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
            Stand(player.transform.position, guide.Where(Goals.Bank) ?? fire);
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

        // As after words about the brook and the island.
        foreach (string said in new[] { "비로 개울이 불고 흐려졌다", "섬에서 큰 곤들매기가 솟았다" }) typeof(Guide).GetMethod("Listen", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(guide, new object[] { said });
        guide.Think();
        // The page: paper, the drawing, then the red pencil.
        var map = player.GetComponent<SketchMap>();
        map.Glance();
        map.Compose();
        var ink = (Texture2D)typeof(SketchMap).GetField("shown", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(map);
        var a = ink.GetRawTextureData();
        var paper = a.Select(d => (Color32)Color.Lerp(new Color(0.86f, 0.82f, 0.73f), new Color(0.13f, 0.125f, 0.13f), d / 255f)).ToArray();
        var sheet = new Texture2D(ink.width, ink.height);
        sheet.SetPixels32(paper);
        sheet.Apply();
        var page = new RenderTexture(ink.width, ink.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(sheet, page);
        RenderTexture.active = page;
        Ink.Begin(ink.width, ink.height);
        foreach (var (icon, dot, size, words, turn) in guide.OnMap())
        {
            var p = new Vector2(dot.x, ink.height - dot.y);
            Ink.Mark(icon, p, size, Guide.Red, turn);
            Ink.Text(words, p + new Vector2(size * 0.6f, 0), 52, Guide.Red);
        }
        Ink.End();
        var drawn = new Texture2D(ink.width, ink.height, TextureFormat.RGB24, false);
        drawn.ReadPixels(new Rect(0, 0, ink.width, ink.height), 0, 0);
        File.WriteAllBytes($"{folder}/map.jpg", drawn.EncodeToJPG(90));
        RenderTexture.active = null;
        Debug.Log((good ? "GUIDE CHECKED " : "GUIDE TESTS FAILED ") + Path.GetFullPath(folder));
    }

    /// What it costs at 2560 x 1440: thinking and words on the processor, and the pictures with the outlines against those without. Tools/unity.sh GuideCheck.Cost "GUIDE COST"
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
        void Shine(bool all) { Glow.Clear(); guide.Outline(all); Glow.Tick(1); guide.glow.enabled = true; }
        Costs("nothing against nothing", () => guide.glow.enabled = false, () => guide.glow.enabled = false);
        Costs("the pass with nothing to draw", () => { Glow.Clear(); guide.glow.enabled = true; }, () => guide.glow.enabled = false);
        Costs("near by", () => Shine(false), () => guide.glow.enabled = false);
        Costs("looking round", () => Shine(true), () => guide.glow.enabled = false);
        RenderTexture.active = small;
        double draw = Took(50, () => { Ink.Begin(W, H); guide.Draw(W, H); Ink.End(); });
        Debug.Log($"GUIDE COST processor: think {Took(50, guide.Think):0.000} ms four times a second, outline {Took(50, () => guide.Outline(false)):0.000} ms ten times a second, words {draw:0.000} ms a frame");
        RenderTexture.active = null;
        cam.targetTexture = null;
    }
}
