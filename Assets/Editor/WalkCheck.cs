using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

/// The first ten minutes as a newcomer has them, played over the saved lake by the game's own Angler, Camper, Guide and Hint without play mode: a picture, the words and the seconds of every step, in Logs/walk/NN/.
/// Three runs, for the memory: Tools/unity.sh WalkCheck.Fishing "WALKED", WalkCheck.Fight and WalkCheck.Supper. Then a caption for each picture in captions.txt (name, tab, sentence), and WalkCheck.Strip "STRIP".
/// Not played: the title, walking from place to place (the player is set down there), the mouse.
public static class WalkCheck
{
    static int W = 1920, H = 1080;
    const float Dt = 1 / 60f;
    static string folder;
    static GameObject player;
    static Terrain ground;
    static Camera cam;
    static Walker walker;
    static Angler angler;
    static Camper camper;
    static Guide guide;
    static Hands hands;
    static float clock;
    static bool inHand;

    static object Of(object on, string field) => on.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(on);
    static void Call(object on, string what) => on.GetType().GetMethod(what, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(on, null);
    static Hint Words => (Hint)typeof(Hint).GetField("self", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);

    static void Begin(float hour)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        UnityEngine.Random.InitState(5);
        player = GameObject.Find("Player");
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        int k = 1;
        while (Directory.Exists(folder = $"Logs/walk/{k:00}")) k++;
        Directory.CreateDirectory(folder);
        Object.FindAnyObjectByType<Day>().Show(hour);
        Save.Clock = () => Day.Hour; // or fish are chosen for another hour than the bank
        Object.FindAnyObjectByType<Trees>().Spawn();
        Physics.SyncTransforms();
        cam = player.GetComponentInChildren<Camera>();
        (walker, angler, camper, guide, hands) = (player.GetComponent<Walker>(), player.GetComponent<Angler>(), player.GetComponent<Camper>(), player.GetComponent<Guide>(), player.GetComponent<Hands>());
        typeof(Walker).GetField("eye", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(walker, cam.transform);
        camper.fire.Begin();
        Object.FindAnyObjectByType<Pot>().Begin();
        Call(Object.FindAnyObjectByType<Boat>(), "Awake"); // the rower holds its oars
        Call(player.GetComponent<Rods>(), "Awake");
        angler.bot = true;
        Call(angler, "Start");
        typeof(Angler).GetField("life", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(angler, null); // the animals are not awake here
        inHand = true;
        camper.Begin();
        hands.Setup();
        GuideBuilder.Survey(player.GetComponent<SketchMap>());
        player.GetComponent<SketchMap>().Begin();
        Call(guide, "Start");
        Angler.Catches.Clear();
        clock = 0;
    }

    static void Play(float seconds, bool use = false, bool turn = false)
    {
        for (float t = 0; t < seconds; t += Dt, clock += Dt)
        {
            camper.fire.Tick(Dt);
            cam.transform.localRotation = Quaternion.Euler(walker.Pitch, 0, 0);
            camper.Tick(Dt, use, turn, 0, false);
            if (angler.enabled) angler.Tick(Dt);
            if (angler.enabled != inHand) Call(angler, (inHand = angler.enabled) ? "OnEnable" : "OnDisable"); // Unity does not outside play mode
            hands.Draw(Dt);
            guide.Step(Dt);
            if (Words && Words.enabled) Words.Tick(Dt);
            use = false;
        }
    }

    static bool Until(Func<bool> so, float longest)
    {
        for (float t = 0; t < longest; t += Dt) { if (so()) return true; Play(Dt * 0.5f); }
        Debug.Log("WALK not come in time");
        return so();
    }

    static void Press() { angler.Hold = true; Play(Dt * 2.5f); angler.Hold = false; Play(Dt); }

    static void Stand(Vector3 at, Vector3 to)
    {
        at.y = ground.SampleHeight(at) + ground.transform.position.y;
        player.transform.position = at;
        Look(to);
        walker.Pitch = Mathf.Max(walker.Pitch, -89);
    }

    static void Look(Vector3 at)
    {
        var d = at - (player.transform.position + Vector3.up * Camper.Standing);
        player.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0);
        walker.Pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
        cam.transform.localRotation = Quaternion.Euler(walker.Pitch, 0, 0);
        Physics.SyncTransforms();
    }

    static void Shot(string name, bool all = false)
    {
        guide.Settle(all);
        guide.Think();
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = rt;
        guide.Outline(all);
        guide.glow.enabled = Glow.Tick(1);
        if (Object.FindAnyObjectByType<Wind>().GetComponent<Volume>().profile.TryGet(out Exposure exposure)) exposure.adaptationMode.Override(AdaptationMode.Fixed); // no time passes here in which the eye could open
        MirrorBuilder.Take(cam);
        BodyCheck.Render(cam, 10);
        RenderTexture.active = rt;
        Ink.Begin(W, H);
        guide.Draw(W, H);
        if (Words && Words.enabled) Words.Draw(W, H);
        Ink.End();
        var image = new Texture2D(W, H, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        File.WriteAllBytes($"{folder}/{name}.jpg", image.EncodeToJPG(90));
        Contrast(name, "key", image, H * 0.09f, H * 0.055f + H / 40f * 1.75f, H / 40f, H / 40f);
        Contrast(name, "line", image, W / 2 - H * 0.2f, H * Hint.Line, H * 0.4f, H / 38f);
        Object.DestroyImmediate(image);
        RenderTexture.active = null;
        cam.targetTexture = null;
        rt.Release();
        Glow.Clear();
        Said(name);
    }

    /// The words (the lightest fiftieth) against what lies behind them (the middle, and the lighter quarter) in a band of the picture.
    static void Contrast(string name, string what, Texture2D image, float x, float y, float wide, float high)
    {
        if (what == "key") wide = H * 0.3f;
        var light = image.GetPixels((int)x, (int)(H - y - high / 2), (int)wide, (int)high).Select(c => c.linear).Select(c => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b).OrderBy(v => v).ToArray();
        float At(float share) => light[(int)(share * (light.Length - 1))] + 0.05f;
        Debug.Log($"WALK contrast {name} {what}: {At(0.98f) / At(0.5f):0.0} to 1, against the lighter parts {At(0.98f) / At(0.7f):0.0}");
    }

    /// The words where they are hardest to read: how to cast, with the mouse and with a pad; in a run before the low sun, on gravel at noon, at dusk, by night.
    public static void Read()
    {
        Begin(Day.Start);
        Shore();
        Shot("50-cast");
        var pad = typeof(Controls).GetField("padLast", BindingFlags.NonPublic | BindingFlags.Static);
        pad.SetValue(null, true);
        Shot("51-cast-pad");
        pad.SetValue(null, false);
        Cast();
        Play(3);
        angler.Meet(Species.Of("무지개송어"), 2.2f, 22, angler.Sim.HookPosition + new Vector3(2, -0.5f, 2));
        if (Until(() => angler.Sim.Fish == FishState.Taking, 60)) { Play(0.35f); Press(); }
        Play(1);
        angler.Reel = true;
        Until(() => angler.Sim.Worn > 0.6f || angler.Sim.Fish != FishState.Hooked, 60); Shot("52-sings");
        angler.Reel = false;
        void At(string name, float hour, float down)
        {
            Object.FindAnyObjectByType<Day>().Show(hour);
            walker.Pitch = down;
            Hint.Explain("걸렸다! 오른쪽 버튼을 눌러 감고, 세게 달아날 때는 손을 떼세요");
            Play(1);
            Shot(name);
        }
        At("53-noon", 12.5f, 25);
        At("55-dusk", 19.4f, 0);
        At("56-night", 22.5f, 10);
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    static void Said(string name)
    {
        var goal = (Goals.Goal)Of(guide, "goal");
        string says = "";
        if (Words && Words.enabled) says = (float)Of(Words, "news") > 0.5f ? $"news '{Of(Words, "note")}'" : (float)Of(Words, "key") > 0.5f ? $"offer '{Of(Words, "offer")}'" : (float)Of(Words, "taught") > 0.5f ? $"lesson '{Of(Words, "lesson")}'" : "";
        Debug.Log($"WALK {clock,5:0} s {name}: task '{goal.words}' / '{goal.keys}'; {(says == "" ? "nothing said" : says)}; fish {angler.Sim.Fish}, line {angler.Sim.LineLength:0.0} m, pull {angler.Sim.Tension:0.0} N of {angler.Sim.BreakingLoad:0.0}, worn {angler.Sim.Worn:0.00}");
    }

    static void Shore()
    {
        Until(() => guide.Where(Goals.Bank) != null, 9);
        var bank = guide.Where(Goals.Bank).Value;
        var fishable = typeof(Guide).GetMethod("Fishable", BindingFlags.NonPublic | BindingFlags.Instance);
        var out_ = Enumerable.Range(0, 16).Select(i => Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward).First(w => (bool)fishable.Invoke(guide, new object[] { bank, w }));
        var ahead = bank + out_ * 20;
        Stand(bank, ahead);
        Play(4.5f);
    }

    static void Cast() { angler.Hold = true; Play(1); angler.Hold = false; Play(3.5f); }

    /// A big fish wound in without a thought: the line sings, let go it calms, wound on it parts.
    public static void Fight()
    {
        Begin(Day.Start);
        Shore();
        Cast();
        Play(3);
        angler.Meet(Species.Of("무지개송어"), 2.2f, 22, angler.Sim.HookPosition + new Vector3(2, -0.5f, 2));
        if (Until(() => angler.Sim.Fish == FishState.Taking, 60)) { Play(0.35f); Shot("41-now"); Press(); }
        Play(1); Shot("42-hooked");
        angler.Reel = true;
        Until(() => angler.Sim.Worn > 0.6f || angler.Sim.Fish != FishState.Hooked, 60); Shot("43-sings");
        angler.Reel = false; Play(1.5f); Shot("44-let-go");
        angler.Reel = true;
        Until(() => angler.Sim.LineBroken || angler.Sim.Fish != FishState.Hooked, 90); Play(0.5f);
        angler.Reel = false; Shot("45-parted");
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    public static void Fishing()
    {
        Begin(Day.Start);
        var home = player.transform.position;
        Play(7);
        Shot("01-start");
        Shore();
        Shot("02-bank");
        Cast();
        Shot("03-float");
        Play(9);
        // Struck at the first pluck, as anyone does.
        if (Until(() => angler.Sim.Fish == FishState.Nibbling, 60)) { Play(0.3f); Shot("04-nibble"); Press(); Play(0.6f); Shot("05-too-early"); }
        if (Until(() => angler.Sim.Fish == FishState.Taking, 90)) { Until(() => angler.Sim.Fish != FishState.Taking, 9); Play(0.6f); Shot("06-too-late"); }
        if (Until(() => angler.Sim.Fish == FishState.Taking, 90)) { Play(0.35f); Shot("07-now"); Press(); }
        Play(1); Shot("08-hooked");
        // Who does not know that one has to wind: until the line hangs.
        if (Until(() => (float)Of(guide, "slack") > 1.2f || angler.Sim.Fish != FishState.Hooked, 40)) Shot("09-slack");
        angler.Reel = true;
        if (Until(() => angler.Sim.LineLength < 20 && angler.Sim.Tension > 1 || angler.Sim.Fish != FishState.Hooked, 40)) Shot("10-pull");
        Until(() => angler.Sim.Fish != FishState.Hooked, 150);
        angler.Reel = false;
        Until(() => angler.Lifted > 0.98f, 10); Play(0.5f); Shot("11-caught");
        Play(3.5f); Shot("12-choice");
        Press(); Play(1.5f); Shot("13-kept");
        Play(4); Said("later");
        Debug.Log($"WALK fish kept {camper.FishInBag}; WALKED {Path.GetFullPath(folder)}");
    }

    public static void Supper()
    {
        Begin(Day.Start + 1); // four minutes later
        typeof(Hint).GetMethod("First").Invoke(null, new object[] { "cast" });
        var fire = camper.fire.transform.position;
        var kept = Of(guide, "kept");
        kept.GetType().GetField("cast").SetValue(kept, true);
        Angler.Catches.Add(new Catch { kind = "산천어", kg = 0.4f, where = "동쪽 물가", hours = 17 });
        var bank = guide.Where(Goals.Bank) ?? player.transform.position;
        Stand(bank, fire);
        Play(1);
        camper.GiveFish(0.4f, "산천어");
        Play(4); Shot("21-to-the-camp");
        var pile = camper.woodpile.position;
        Stand(pile + (fire - pile).normalized * 1.3f, pile + Vector3.up * 0.2f); Play(1.5f); Shot("22-pile");
        Play(1, true); Look(fire); Play(0.5f); Shot("23-log-in-hand");
        var by = (pile - fire).normalized * 1.5f;
        Stand(fire + by, fire + Vector3.up * 0.2f); Play(1); Shot("24-feed");
        Play(2.5f, true); Shot("25-light");
        Play(12, true); Shot("26-roast");
        Play(2, true); Shot("27-on-the-stick");
        for (int i = 0; i < 4; i++) { Play(30); Play(1.45f, turn: true); }
        Shot("28-done");
        Look(fire + new Vector3(-6, 1.2f, -1)); Play(0.6f); Shot("29-eat");
        Play(8, true); Shot("30-after");
        // Every name at once, where they lay over each other.
        var rest = guide.Where(Goals.Rest) ?? fire;
        Object.FindAnyObjectByType<Day>().Show(22.5f);
        Stand(fire + (rest - fire).normalized * 7 + Vector3.right * 2, fire); Play(1); Shot("31-look-round", true);
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// The first ten minutes as they stand on the screen at 2560 x 1440, words, goal, marks and outlines, five pictures a run for the memory: Tools/unity.sh WalkCheck.TenDay "WALKED", then WalkCheck.TenNight (21:30).
    public static void TenDay()
    {
        (W, H) = (2560, 1440);
        Begin(Day.Start);
        Play(7); Shot("d1-start");
        Bite("d2-nibble", "d3-now");
        Play(1); angler.Reel = true;
        Until(() => Asked == Bout.Act.Let || angler.Sim.Fish != FishState.Hooked, 40); Play(0.3f); Shot("d4-runs");
        Land();
        camper.TakeFish();
        Keep("ate", "bait", "rod");
        // On the path, 90 m short of the brook.
        var there = guide.Where(Goals.Stream).Value;
        var on = Enumerable.Range(0, 9).Select(i => GameObject.Find("Path brook " + i)).Where(g => g).SelectMany(g => g.GetComponentInChildren<MeshFilter>().sharedMesh.vertices).OrderBy(p => Mathf.Abs(new Vector2(p.x - there.x, p.z - there.z).magnitude - 90)).First();
        Object.FindAnyObjectByType<Day>().Show(18.4f);
        Stand(on, there + Vector3.up);
        Until(() => Reads("어두운 숲"), 30); Shot("d5-half-way");
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    public static void TenNight()
    {
        (W, H) = (2560, 1440);
        Begin(21.5f);
        Bite("n1-nibble", null);
        Play(1); angler.Reel = true;
        ByTheWords(() => Asked == Bout.Act.Again || angler.Sim.Fish != FishState.Hooked, 60); Play(0.3f); Shot("n2-stopped");
        Land();
        Vector3 fire = camper.fire.transform.position, pile = camper.woodpile.position;
        // The brook first, as if the fish had been eaten: with the stick in the hand there is no way back.
        var (kg, kind) = camper.TakeFish();
        Keep("ate", "bait", "rod");
        var bank = guide.Where(Goals.Stream).Value;
        Stand(bank + (fire - bank).normalized * 9, bank + Vector3.up * 0.3f); Lamp();
        Until(() => Reads("개울에 닿았다"), 30); Shot("n5-brook");
        Of(guide, "kept").GetType().GetField("ate").SetValue(Of(guide, "kept"), false);
        camper.GiveFish(kg, kind);
        Stand(pile + (fire - pile).normalized * 1.3f, pile + Vector3.up * 0.2f); Play(1.5f); Play(1, true); Play(1);
        Stand(fire + (pile - fire).normalized * 1.5f, fire + Vector3.up * 0.2f); Play(1); Play(2.5f, true); Play(25, true); Shot("n3-burns");
        Play(2, true); Shot("n4-roasts");
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// The lantern on the ground at the right, a step ahead.
    static void Lamp()
    {
        var lantern = player.GetComponent<Lantern>();
        var at = player.transform.TransformPoint(1.3f, 0, 1.8f);
        at.y = ground.SampleHeight(at) + ground.transform.position.y;
        lantern.lantern.position = at;
        typeof(Lantern).GetMethod("Light", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(lantern, new object[] { true });
    }

    static Bout.Act Asked => (Bout.Act)Of(guide, "act");
    static bool Reads(string start) => Words && (float)Of(Words, "taught") > 0.9f && ((string)Of(Words, "lesson")).StartsWith(start);
    static void Keep(params string[] done) { var kept = Of(guide, "kept"); foreach (var d in done) kept.GetType().GetField(d).SetValue(kept, true); }

    static void Bite(string nibble, string take)
    {
        Shore(); if (Day.Hour > 20) Lamp();
        Cast(); Play(3);
        angler.Meet(Species.Of("무지개송어"), 2.2f, 22, angler.Sim.HookPosition + new Vector3(2, -0.5f, 2));
        if (Until(() => angler.Sim.Fish == FishState.Nibbling, 60)) { Play(0.3f); Shot(nibble); }
        if (!Until(() => angler.Sim.Fish == FishState.Taking, 60)) return;
        Play(0.35f);
        if (take != null) Shot(take);
        Press();
    }

    /// The reel as the words on the screen ask for it.
    static bool ByTheWords(Func<bool> so, float longest) => Until(() => { if (Asked != Bout.Act.None) angler.Reel = Asked is not (Bout.Act.Let or Bout.Act.Stay); return so(); }, longest);

    static void Land()
    {
        ByTheWords(() => angler.Sim.Fish != FishState.Hooked, 200);
        Said("by the words");
        angler.Reel = false;
        Until(() => angler.Lifted > 0.98f, 10); Play(4); Press(); Play(2.5f);
        Debug.Log($"WALK in the bag {camper.FishInBag}");
    }

    /// One picture of them all with a sentence under each: Logs/walk/captions.txt holds lines of a picture's path in Logs/walk, a tab and the sentence.
    public static void Strip()
    {
        var rows = File.ReadAllLines("Logs/walk/captions.txt").Select(l => l.Split('\t')).Where(l => l.Length == 2).ToArray();
        Ink.Paint = Shader.Find("Hidden/WildCamping/Ink") ?? Ink.Paint;
        const int across = 3, w = 1000, h = w * 9 / 16, under = 96;
        int down = (rows.Length + across - 1) / across;
        var rt = new RenderTexture(across * w, down * (h + under), 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        RenderTexture.active = rt;
        GL.Clear(true, true, new Color(0.02f, 0.02f, 0.02f));
        for (int i = 0; i < rows.Length; i++)
        {
            var image = new Texture2D(2, 2);
            image.LoadImage(File.ReadAllBytes("Logs/walk/" + rows[i][0]));
            int x = i % across * w, y = i / across * (h + under);
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, rt.width, rt.height, 0);
            Graphics.DrawTexture(new Rect(x + 6, y + 6, w - 12, h - 6), image);
            GL.PopMatrix();
            Ink.Begin(rt.width, 720);
            Ink.End();
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, rt.width, rt.height, 0);
            string words = rows[i][1];
            int cut = Ink.Wide(words, 27) > w - 40 ? words.LastIndexOf(' ', words.Length * 55 / 100) : -1;
            Ink.Text(cut < 0 ? words : words[..cut], new Vector2(x + 20, y + h + 26), 27, Ink.White);
            if (cut > 0) Ink.Text(words[(cut + 1)..], new Vector2(x + 20, y + h + 64), 27, Ink.White);
            GL.PopMatrix();
            Object.DestroyImmediate(image);
        }
        var all = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        all.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        File.WriteAllBytes("Logs/walk/strip.jpg", all.EncodeToJPG(88));
        Debug.Log("STRIP " + Path.GetFullPath("Logs/walk/strip.jpg"));
    }
}
