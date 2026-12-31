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
public static partial class WalkCheck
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
        Shader.SetGlobalTexture("_Cooked", UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Camp/cooked_skin_d.png")); // HotStone sets it in the game
        (walker, angler, camper, guide, hands) = (player.GetComponent<Walker>(), player.GetComponent<Angler>(), player.GetComponent<Camper>(), player.GetComponent<Guide>(), player.GetComponent<Hands>());
        typeof(Walker).GetField("eye", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(walker, cam.transform);
        camper.fire.Begin();
        Object.FindAnyObjectByType<Pot>().Begin();
        Fit();
        Call(Object.FindAnyObjectByType<Boat>(), "Awake"); // the rower holds its oars
        Call(player.GetComponent<Rods>(), "Awake");
        angler.bot = true;
        (angler.lureSkin, angler.lipSkin) = (TackleBuilder.Lure(false), TackleBuilder.Lure(true)); angler.flySkin = TackleBuilder.Fly(); TackleBuilder.Carved(angler); // a world built before 2026-12-24 has none
        Call(angler, "Start");
        typeof(Angler).GetField("life", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(angler, null); // the animals are not awake here
        inHand = true;
        camper.Begin();
        hands.Setup();
        GuideBuilder.Trails(guide);
        GuideBuilder.Survey(player.GetComponent<SketchMap>());
        player.GetComponent<SketchMap>().Begin();
        Call(guide, "Start");
        Call(Object.FindAnyObjectByType<Stream>(), "Start"); // which way the fall looks: its rock's shader asks
        Angler.Catches.Clear();
        clock = 0;
    }

    static float wheel; // one notch, for the next frame
    static void Play(float seconds, bool use = false, bool turn = false)
    {
        for (float t = 0; t < seconds; t += Dt, clock += Dt)
        {
            camper.fire.Tick(Dt);
            cam.transform.localRotation = Quaternion.Euler(walker.Pitch, 0, 0);
            if (rower) { rower.boat.Tick(Dt); rower.Move(Dt, drive, steer); }
            camper.Tick(Dt, use, turn, wheel, false); wheel = 0;
            if (life) life.transform.Find("Spray").GetComponent<ParticleSystem>().Simulate(Dt, true, false); // the splash of a take: without it the words spoke of water that never moved
            if (camper.Cooking != null) camper.steam.Simulate(Dt, true, false); // what the words of the roast speak of
            if (angler.enabled != inHand) Call(angler, (inHand = angler.enabled) ? "OnEnable" : "OnDisable"); // Unity does not outside play mode, where it comes at once: a rod shown a step too late fell out of the boat's cradle
            if (angler.enabled) angler.Tick(Dt);
            hands.Draw(Dt);
            guide.Step(Dt);
            if (Words && Words.enabled) Words.Tick(Dt);
            Pass();
            Follow();
            Film();
            use = false;
        }
    }

    static double hours; // above 0 the day goes on while it is played, and the animals live
    static float since, lived;
    static Wildlife life;
    static void Pass()
    {
        if (hours <= 0) return;
        if ((lived += Dt) > 0.045f) { life.Tick(lived); lived = 0; }
        if ((since += Dt) < 1) return;
        var day = Object.FindAnyObjectByType<Day>();
        FieldInfo left = typeof(Day).GetField("skipLeft", BindingFlags.NonPublic | BindingFlags.Static), to = typeof(Day).GetField("skipTo", BindingFlags.NonPublic | BindingFlags.Static);
        if (Day.Skipping) { hours = (double)to.GetValue(null); left.SetValue(null, 0f); }
        else hours += since * 24 / (Day.Minutes * 60);
        since = 0;
        day.Show(hours);
        typeof(Lamplight).GetField("checkedAt", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, -9f); // the engine's clock stands still here
    }

    static string line = "";
    static float lineFor;
    static string told; // in the corner
    /// The line of words by the second: what stands there, and how long nothing did.
    static void Follow()
    {
        if ((Goals.Goal)Of(guide, "goal") is { keys: { } keys } corner && Settings.Now.guide > 0 && keys != told) Debug.Log($"WALK corner {clock,6:0.0} s: {corner.words} / {told = keys}");
        string now = "";
        if (Words && Words.enabled) now = (float)Of(Words, "news") > 0.5f ? (string)Of(Words, "note") : (float)Of(Words, "key") > 0.5f ? (string)Of(Words, "offer") : (float)Of(Words, "taught") > 0.5f ? (string)Of(Words, "lesson") : "";
        lineFor += Dt;
        if (now == line) return;
        Debug.Log($"WALK line {clock - lineFor,6:0.0} s for {lineFor,5:0.0} s: {(line == "" ? "-" : line)}" + (angler.Loop is { Casting: true } l ? $" [line {l.Length:0.0} m]" : ""));
        (line, lineFor) = (now, 0);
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

    // A film for one who knows nothing of the game: a picture a moment after each word that has not been read before, in the line or alone in the corner; four to a run, the others only told in the log.
    static int film = -1, frames; // which four; -1: no film
    static bool filming;
    static float newAt = -1;
    static string saying;
    static string[] only; // parts of the words to be photographed, null: all
    static readonly System.Collections.Generic.HashSet<string> read = new();
    static void Film()
    {
        if (film < 0 || filming) return;
        string says = line == "" ? told : line;
        if (says != saying) (saying, newAt) = (says, clock);
        if (clock - newAt < (line == "" ? 1.5f : 0.3f) || !read.Add(says ?? "") || only != null && !only.Any(says.Contains)) return;
        Still();
    }

    static void Still()
    {
        if (film < 0) return;
        filming = true;
        var luck = UnityEngine.Random.state; // the same story in every run, whichever four are drawn
        if (frames / 4 == film) Shot($"n{frames:00}"); else Said($"n{frames:00}");
        UnityEngine.Random.state = luck;
        frames++; filming = false;
    }

    static double shown; // the hour of the last picture
    static void Shot(string name, bool all = false)
    {
        if (film >= 0 && !filming) { Said(name); return; }
        guide.Settle(all);
        guide.Think();
        if (life) life.water.decalRegionAnchor = cam.transform; // only play mode follows the camera by itself: without it no ring of a fish was ever in these pictures
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = rt;
        guide.Outline(all); guide.Aim();
        guide.glow.enabled = Glow.Tick(1);
        if (Object.FindAnyObjectByType<Wind>().GetComponent<Volume>().profile.TryGet(out Exposure exposure)) exposure.adaptationMode.Override(AdaptationMode.Fixed); // no time passes here in which the eye could open
        // Clouds remember earlier pictures, and in the gaps between trees on a ridge only a sixteenth of that goes with each: after a leap in the hours the evening's sky burnt there by night as white squares. The game never leaps with open eyes.
        if (System.Math.Abs(Day.Clock - shown) > 0.1) HDCamera.GetOrCreate(cam).Reset();
        shown = Day.Clock;
        if (Object.FindAnyObjectByType<Stream>() is { } stream) typeof(Stream).GetMethod("Light", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(stream, new object[] { true }); // as its Update does: the fall's wall kept the noon's sun it woke with and burnt white by night
        MirrorBuilder.Take(cam);
        System.Action each = hours > 0 ? () => { life.Tick(0.001f); ReadingCheck.RainFrame(); } : null;
        if (player.TryGetComponent<Bounce>(out var back)) for (int i = 0; i < 3; i++) { BodyCheck.Render(cam, 3, each); back.Refresh(); } // the light thrown back on the hands goes by the sky and the eye of a picture before: without it they were black before the fire
        BodyCheck.Render(cam, 10, each); // the midges and the rain draw themselves anew for every frame
        RenderTexture.active = rt;
        Ink.Begin(W, H);
        if (Settings.Now.guide > 0 && !walker.HandsFull) guide.Draw(W, H); // as Guide.Quiet has it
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
        ByPad(true); Shot("51-cast-pad"); ByPad(false);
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
        var bank = guide.Where(Goals.Bank) ?? ((Vector3?)typeof(Guide).GetMethod("Bank", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(guide, null)).Value;
        var fishable = typeof(Guide).GetMethod("Fishable", BindingFlags.NonPublic | BindingFlags.Instance);
        var out_ = Enumerable.Range(0, 16).Select(i => Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward).First(w => (bool)fishable.Invoke(guide, new object[] { bank, w }));
        var ahead = bank + out_ * 20;
        Stand(bank, ahead);
        Play(4.5f);
    }

    static void Cast() { angler.Hold = true; Play(1.6f); angler.Hold = false; Play(3.5f); } // the full throw since 030f1173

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
        // On the path, 90 m short of the brook and some 170 m from its first deep pool.
        var there = guide.Where(Goals.Stream).Value;
        var on = Enumerable.Range(0, 9).Select(i => GameObject.Find("Path brook " + i)).Where(g => g).SelectMany(g => g.GetComponentInChildren<MeshFilter>().sharedMesh.vertices).OrderBy(p => Mathf.Abs(new Vector2(p.x - there.x, p.z - there.z).magnitude - 170)).First();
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

    /// The first three minutes of one who has never held a rod: the start, the way to the water, the bank, a throw that is far too short. Tools/unity.sh WalkCheck.FirstWay "WALKED", then WalkCheck.FirstFish. WayAlone: with the guide switched off.
    public static void WayAlone() { Settings.Now.guide = 0; FirstWay(); Settings.Now.guide = 2; } // in memory only
    public static void FirstWay()
    {
        (W, H) = (2560, 1440);
        Begin(Day.Start);
        Play(7); Shot("a1-start");
        // The key is known from other games: thrown from the tent, onto the gravel.
        Press(); Play(6); Said("thrown at the tent"); angler.Reel = true; Play(5); angler.Reel = false; Play(1);
        // Turned the wrong way, as one does who looks about first.
        player.transform.Rotate(0, 150, 0); Play(4); Shot("a2-turned");
        Vector3 from = player.transform.position, bank = guide.Where(Goals.Bank).Value;
        for (float far = 0; far < (bank - from).magnitude - 0.5f; far += 2.4f * 0.25f) { Stand(Vector3.MoveTowards(from, bank, far), bank + (bank - from).normalized * 20); Play(0.25f); }
        Said("at the bank"); Play(1.5f); Said("a moment there"); Play(3); Shot("a3-bank");
        // Only a click, as in any other game.
        Press(); Play(4); Said("after a click"); Play(4); Press(); Play(1); Said("clicked again"); Play(3); Shot("a4-short"); Play(12); Said("left alone");
        Object.FindAnyObjectByType<Day>().Show(21.2); Play(3); Said("after sunset");
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// What the first look shows, guide off: by night, half an hour earlier and later, and turned to where one fishes. Tools/unity.sh WalkCheck.FirstView "WALKED".
    public static void FirstView()
    {
        (W, H) = (2560, 1440);
        Settings.Now.guide = 0; // in memory only
        Begin(Day.Start);
        Play(1);
        Vector3 at = player.transform.position, bank = guide.Where(Goals.Bank).Value;
        void Lies(string what, Vector3 p) { var d = p - at; Debug.Log($"WALK view {what}: {new Vector2(d.x, d.z).magnitude:0} m, {Vector3.SignedAngle(player.transform.forward, new Vector3(d.x, 0, d.z), Vector3.up):0} degrees from the first look, {p}"); }
        Lies("bank", bank); Lies("sun", at + Day.ToSun(Day.Start) * 100);
        foreach (var name in new[] { "Forked stick", "Stringer stake", "Blanket", "camp_lantern" }) foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name == name) Lies(name, t.position);
        Lies("boat", guide.Where(Goals.Boat).Value); Lies("fire", camper.fire.transform.position);
        var first = player.transform.rotation;
        void Look(float hour, float turn, string name) { Object.FindAnyObjectByType<Day>().Show(hour); HDCamera.GetOrCreate(cam).Reset(); /* as TreeCheck.Eyes */ player.transform.rotation = first * Quaternion.Euler(0, turn, 0); Play(4); Shot(name); }
        Look(Day.Start - 0.5f, 0, "v1-earlier"); Look(Day.Start + 0.5f, 0, "v2-later"); Look(Day.Start, -30, "v3-turned"); Look(21, 0, "v4-night");
        Settings.Now.guide = 2;
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// The ring where the throw would come down: at the mark before the tent, in the wood behind the brook, over its pool by night. Then the direction from the bank in which most far names stand together. Tools/unity.sh WalkCheck.Ring "WALKED".
    public static void Ring()
    {
        (W, H) = (2560, 1440);
        Begin(12); Play(1);
        Vector3 bank = guide.Where(Goals.Bank).Value, mark = (Vector3)Of(guide, "lands");
        float Off(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
        void Throw(string name, Vector3 from, Vector3 to, Func<Vector3, bool> there)
        {
            Stand(from, to + Vector3.up); Play(3); Soon(99);
            float t = clock; Vector3 said = default;
            angler.Hold = true;
            bool came = Until(() => { if (angler.Lands is { } at) said = at; return angler.Lands != null && there(said); }, 3);
            float held = clock - t;
            Shot(name);
            angler.Hold = false; Play(3);
            Debug.Log($"WALK {name}: {(came ? "let go" : "never there, let go")} after {held:0.0} s, the ring {Off(said, from):0.0} m off, down {Off(angler.Sim.FloatPosition, from):0.0} m off, the water {WaterLevel.Still(said) - ground.SampleHeight(said) - ground.transform.position.y:0.0} m deep there");
            angler.Reel = true; Until(() => angler.Sim.LineLength < 1.15f, 60); Play(0.3f); angler.Reel = false; Play(1);
        }
        Throw("n1-noon", bank, mark, at => Off(at, mark) < 1.5f);
        Object.FindAnyObjectByType<Day>().Show(9); HDCamera.GetOrCreate(cam).Reset();
        var (_, foot, pool) = Pool()[0];
        Stand(foot, pool); TakeRod(2); Play(4);
        Throw("n2-wood", foot, pool, _ => false);
        Object.FindAnyObjectByType<Day>().Show(21); HDCamera.GetOrCreate(cam).Reset();
        angler.TakeUp(Tackle.Float, true); angler.TakeUp(Tackle.Lure, true); // it hangs in the wood
        Throw("n3-pool-night", foot, pool, at => Off(at, pool) < 1);
        Object.FindAnyObjectByType<Day>().Show(12); HDCamera.GetOrCreate(cam).Reset();
        var all = new[] { "개울", "폭포", "산속 온천", "잠긴 나무", "바람 고개", "거울 못", "대피소", "산정 호수", "북벽", "섬" };
        foreach (var name in all) guide.Hear(name);
        Stand(bank, mark); Play(30); // what has just been heard stands out at first
        float Turn(string name) { var d = guide.Mark(name) is { } at ? at - bank : Vector3.zero; return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
        float most = Enumerable.Range(0, 72).Select(i => i * 5f).OrderByDescending(a => all.Count(n => Mathf.Abs(Mathf.DeltaAngle(Turn(n), a)) < 20)).First();
        Debug.Log($"WALK names: {string.Join(", ", all.Where(n => Mathf.Abs(Mathf.DeltaAngle(Turn(n), most)) < 20).Select(n => $"{n} {Mathf.DeltaAngle(most, Turn(n)):0}"))}");
        Stand(bank, bank + Quaternion.Euler(0, most, 0) * Vector3.forward * 100 + Vector3.up * 8); Play(1); Shot("n4-names");
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// Where to throw, as the mark and the ring on the water say it, at noon, in the evening and by night; how far presses of about a second really go; the spoon under the open sky. Tools/unity.sh WalkCheck.FirstFloat "WALKED".
    public static void FirstFloat()
    {
        (W, H) = (2560, 1440);
        Begin(12); Play(1);
        Vector3 bank = guide.Where(Goals.Bank).Value, mark = (Vector3)Of(guide, "lands");
        foreach (var (hour, name) in new[] { (12f, "h1-noon"), (18f, "h2-evening"), (21f, "h3-night") })
        {
            Object.FindAnyObjectByType<Day>().Show(hour); HDCamera.GetOrCreate(cam).Reset();
            Stand(bank, mark + Vector3.up); Play(5); Shot(name);
        }
        Object.FindAnyObjectByType<Day>().Show(12); HDCamera.GetOrCreate(cam).Reset();
        foreach (float press in new[] { 0.8f, 1, 1.2f })
        {
            angler.TakeUp(Tackle.Lure, true); angler.TakeUp(Tackle.Float, true);
            Stand(bank, mark + Vector3.up); Play(3); Soon(99);
            angler.Hold = true; Play(press); angler.Hold = false; Play(8);
            var at = angler.Sim.FloatPosition;
            Debug.Log($"WALK press {press:0.0} s: float {Vector3.ProjectOnPlane(at - bank, Vector3.up).magnitude:0.0} m from the bank, {Vector3.ProjectOnPlane(at - mark, Vector3.up).magnitude:0.0} m from the mark");
        }
        angler.TakeUp(Tackle.Lure, true, false); Play(2);
        angler.Hold = true; Play(0.2f); angler.Hold = false; Play(2); angler.Sim.Break(); Play(0.6f); wheel = 1; Play(0.1f);
        var knot = player.GetComponent<Knotting>();
        Until(() => knot.Busy, 5); Until(() => (float)Of(knot, "t") > 2.9f, 5); Shot("h4-spoon");
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    public static void FirstFish()
    {
        (W, H) = (2560, 1440);
        Begin(Day.Start);
        var stringer = Object.FindAnyObjectByType<Stringer>();
        Call(stringer, "Start"); Call(stringer, "Update");
        Play(7); Shore(); Play(3); Cast(); Play(2); Shot("b1-float");
        angler.Meet(Species.Of("무지개송어"), 0.6f, 12, angler.Sim.HookPosition + new Vector3(2, -0.5f, 2));
        if (Until(() => angler.Sim.Fish == FishState.Taking, 60)) { Play(0.35f); Press(); }
        Land();
        Said("kept"); Play(4); Shot("b2-kept");
        Vector3 fire = camper.fire.transform.position, at = player.transform.position;
        Stand(at, fire + Vector3.up); Play(3); Shot("b3-next"); Play(20); Said("left alone");
        // The stake with the fish, there now that nobody has looked.
        Call(stringer, "Update"); Stand(at, stringer.stake.position); Play(1); Call(stringer, "Update"); Shot("b4-stake");
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// The first casts with the lure rod and then the fly rod by one who has fished only with the float, at 2560 x 1440: Tools/unity.sh WalkCheck.FirstRods "WALKED". The line of words by the second is in the log ("WALK line").
    public static void FirstRods()
    {
        (W, H) = (2560, 1440);
        Begin(Day.Start);
        Play(7);
        Known();
        TakeRod(2);
        Shore(); Play(6);
        // Thrown, and nothing more done until it is asked for.
        Cast(); Soon(99); Play(10);
        angler.Reel = true; Until(() => angler.Sim.LineLength < 1.6f, 60); angler.Reel = false; Play(3); Said("almost in"); angler.Reel = true; Play(1); angler.Reel = false; Play(9);
        if (Taken()) { Play(0.35f); Shot("r1-lure-takes"); }
        Until(() => angler.Pursuit == null, 5); angler.Reel = false; Play(3);
        if (Taken()) { Play(0.4f); Press(); Play(1); Land(); camper.TakeFish(); }
        TakeRod(1);
        Shore(); Play(4); Soon(99);
        // As the words say, and pressed again when they say so.
        angler.Hold = true; Play(0.7f); Said("back");
        Until(() => Beat == Stroke.Act.Loose, 4); Play(0.25f); Said("let go");
        angler.Hold = false; Until(() => Beat == Stroke.Act.Again, 4); Play(0.25f); Shot("r4-again");
        angler.Hold = true; Play(0.5f); Until(() => Beat == Stroke.Act.Loose, 4); Play(0.25f); angler.Hold = false; Down(); Play(24);
        // Shaken to and fro, as one does who does not know.
        for (int i = 0; i < 3; i++) { Back(i == 0 ? 0.9f : 0.4f); if (i < 2) Play(0.4f); }
        Down(); Said("heap"); Play(6);
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// Whether one who does what the words say casts well: pressed again and let go so many seconds after the word, on the lake and at the brook. Tools/unity.sh WalkCheck.FlyWords "WALKED". No pictures.
    public static void FlyWords()
    {
        Begin(18.4f);
        Known();
        angler.TakeUp(Tackle.Fly, true);
        var bank = guide.Where(Goals.Stream).Value;
        foreach (bool brook in new[] { false, true })
        {
            if (brook) { Stand(bank, bank + (bank - camper.fire.transform.position).normalized * 8); Play(1); } else Shore();
            foreach (float late in new[] { 0.2f, 0.35f, 0.5f, 0.8f })
                foreach (bool again in new[] { false, true })
                {
                    angler.TakeUp(Tackle.Fly, true);
                    Of(guide, "kept").GetType().GetField("stroke").SetValue(Of(guide, "kept"), new Stroke());
                    Play(1); Soon(99);
                    string beats = "";
                    float low = 9;
                    angler.Hold = true;
                    float waited = 0, all = 0;
                    var last = Stroke.Act.None;
                    for (; all < 20 && (all < 1 || angler.Loop.Casting || angler.Hold); all += Dt)
                    {
                        Play(Dt * 0.5f);
                        if (Beat != last) beats += $" {all:0.0} {last = Beat}";
                        bool want = angler.Hold ? Beat == Stroke.Act.Loose : again && Beat == Stroke.Act.Again;
                        waited = want ? waited + Dt : 0;
                        if (waited > late) { angler.Hold = !angler.Hold; waited = 0; }
                        if (angler.Loop.Back) low = Mathf.Min(low, angler.Loop.Fly.y - ground.SampleHeight(angler.Loop.Fly) - ground.transform.position.y);
                    }
                    var l = angler.Loop;
                    var off = l.Fly - player.transform.position;
                    Debug.Log($"WALK {(brook ? "brook" : "lake ")} late {late:0.00} {(again ? "again" : "once ")}: {Vector3.Dot(off, player.transform.forward):0.0} m ahead, {Vector3.Dot(off, player.transform.right):0.0} aside, length {l.Length:0.0}, straight {l.Straight:0.00}, loaded {l.Loaded:0.00}, wet {l.Wet}, lowest behind {low:0.0};{beats}");
                    Play(1); Said("then");
                }
        }
        Debug.Log("WALKED words");
    }

    /// The fly taken, too late and in time, and a line across the brook that drags it: Tools/unity.sh WalkCheck.FirstFly "WALKED".
    public static void FirstFly()
    {
        (W, H) = (2560, 1440);
        Begin(18.4f);
        Known(); Keep("rod");
        angler.TakeUp(Tackle.Lure, true);
        // Where the path to the falls passes the first deep pool (PlacesBuilder.Stands), looking up along it.
        Shore(); Play(2);
        if (Taken()) { Play(0.35f); Shot("y2-lure-takes"); }
        Until(() => angler.Pursuit == null, 5); angler.Reel = false; Play(3);
        if (Taken()) { Play(0.4f); Press(); Play(1); Land(); camper.TakeFish(); }
        var pool = Brook.Down.Last(k => k.deep > 0.7f);
        var side = new Vector2(-pool.along.y, pool.along.x);
        side *= Mathf.Sign(Vector2.Dot(side, new Vector2(1033, 60) - pool.at)) * (pool.half + 1.1f);
        var mouth = Brook.Mouth;
        Stand(new Vector3(mouth.x + 6, 0, mouth.y), new Vector3(pool.at.x, pool.level, pool.at.y)); Play(9); Said("at the mouth");
        Vector3 On(float up, float wide) => new(pool.at.x + side.x * wide - pool.along.x * up, pool.level, pool.at.y + side.y * wide - pool.along.y * up);
        var tail = guide.Where(Goals.Stream).Value; // where the mark leads
        Stand(new Vector3(tail.x, 0, tail.z) + new Vector3(side.x, 0, side.y) * 0.8f, On(3, 0)); Play(9); Shot("y1-pool");
        angler.Hold = true; Play(0.2f); angler.Hold = false; Play(0.6f);
        angler.Reel = true; Until(() => angler.Sim.Stuck || angler.Sim.LineLength < 1.15f, 30); Said("wound at once in the pool"); for (int i = 0; i < 2 && !angler.Sim.Stuck; i++) { Play(0.4f); angler.Reel = false; Play(1); angler.Hold = true; Play(0.2f); angler.Hold = false; Play(0.6f); angler.Reel = true; Until(() => angler.Sim.Stuck || angler.Sim.LineLength < 1.15f, 30); Said("and again"); } Play(0.2f); angler.Reel = false; Play(3);
        angler.TakeUp(Tackle.Fly, true);
        Stand(On(-5, 1), On(4, 0)); Play(2); Soon(99);
        Stroked(); Said("fly on the pool"); Play(24);
        angler.Tie((int)Hatches.Now(Save.Clock(), Weather.Now.Rain)); // as the words said
        if (Taken()) { Play(0.5f); Shot("y3-fly-takes"); }
        Until(() => angler.Pursuit == null, 5); Play(4);
        if (Taken()) { Press(); Play(3); } // before it has closed its mouth
        if (Taken()) { Play(0.6f); Press(); Play(2); Land(); camper.TakeFish(); }
        // Straight across the current, the line lying over the fast water.
        var fast = Brook.Down.Last(k => k.deep > 0.35f && k.speed > 0.7f && k.level < pool.level);
        Vector2 over = new Vector2(-fast.along.y, fast.along.x);
        over *= Mathf.Sign(Vector2.Dot(over, new Vector2(1033, 60) - fast.at));
        Stand(new Vector3(fast.at.x + over.x * 5, 0, fast.at.y + over.y * 5), new Vector3(fast.at.x - over.x * 2, fast.level, fast.at.y - over.y * 2)); Play(3); Soon(99);
        Stroked(); if (Until(() => (float)Of(guide, "dragged") > 1.7f, 25)) Said("drags");
        Play(20);
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    static bool Is(string what) => (bool)Of(angler, what);

    /// Where one stands at the brook's first pool, and what one looks at.
    static (string, Vector3, Vector3)[] Pool()
    {
        var pool = Brook.Down.Last(k => k.deep > 0.7f);
        var side = new Vector2(-pool.along.y, pool.along.x);
        side *= Mathf.Sign(Vector2.Dot(side, new Vector2(1033, 60) - pool.at)) * (pool.half + 1.1f);
        Vector3 On(float up, float wide) => new(pool.at.x + side.x * wide - pool.along.x * up, pool.level, pool.at.y + side.y * wide - pool.along.y * up);
        var (stand, lands) = guide.Posts.OrderBy(p => (p.stand - guide.Where(Goals.Stream).Value).sqrMagnitude).First();
        return new[] { ("where one is told to stand", stand, lands), ("beside the pool", On(-2, 1), On(5, 0)) };
    }

    /// Every pool's place to stand and ring to throw at, told; one of them as a beginner comes to it and stands there. Tools/unity.sh WalkCheck.PostDay "WALKED"; Lit: by the lantern.
    public static void PostDay() => Posted(9, 2);
    public static void PostFly() => Posted(9, 1);
    public static void PostLit() => Posted(21.5f, 2);
    /// Where the fly's ring said it would come down and where it did, let go after so many seconds: thrown first, then picked up again. No pictures. Tools/unity.sh WalkCheck.FlyRing "WALKED".
    public static void FlyRing()
    {
        Begin(9); Known(); Keep("rod", "slept"); TakeRod(1);
        var (stand, lands) = guide.Posts.OrderBy(p => (p.stand - player.transform.position).sqrMagnitude).First();
        foreach (float hold in new[] { 0.3f, 0.5f, 0.7f, 0.9f, 1.1f, 1.4f, 1.8f, 2.4f })
        {
            angler.TakeUp(Tackle.Lure, true); angler.TakeUp(Tackle.Fly, true); Stand(stand, lands); Play(2); Soon(99);
            for (int i = 0; i < 2; i++)
            {
                angler.Hold = true; Play(hold + (i > 0 ? 0.5f : 0)); var said = angler.Lands; bool ripe = angler.Loop.Ripe; float straight = angler.Loop.Straight; angler.Hold = false; Play(0.1f); var after = angler.Lands;
                float loaded = angler.Loop.Loaded; Until(() => !angler.Loop.Casting, 8);
                var to = Vector3.ProjectOnPlane(lands - stand, Vector3.up).normalized; var fly = angler.Loop.Fly - stand; float side = Vector3.Dot(fly, Vector3.Cross(Vector3.up, to));
                float Far(Vector3? p) => p is { } at ? Vector3.Dot(at - stand, to) : float.NaN;
                Debug.Log($"WALK ring {(i > 0 ? "again" : "first")} held {hold + (i > 0 ? 0.5f : 0):0.0} s: said {Far(said):0.0}, let go {Far(after):0.0}, came down {Far(angler.Loop.Fly):0.0} m, {side:0.0} aside; line {angler.Loop.Length:0.0}, straight {straight:0.00}, loaded {loaded:0.00}, ripe {ripe}");
                Play(4);
            }
        }
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// Does the fly of one who does as told lie in the ring: three pools, thrown and thrown again, let go after "one, two", quick and slow, and a breath after the line lies straight. No pictures. Tools/unity.sh WalkCheck.FlyCount "WALKED".
    public static void FlyCount()
    {
        Begin(9); Known(); Keep("rod", "slept"); TakeRod(1);
        var all = guide.Posts;
        foreach (int n in new[] { 0, all.Count / 2, all.Count - 1 })
            foreach (float count in new[] { 0.3f, 1.7f, 2.1f })
            {
                var (stand, lands) = all[n];
                angler.TakeUp(Tackle.Lure, true); angler.TakeUp(Tackle.Fly, true); Stand(stand, lands); Play(2); guide.Think(); Look(guide.Mark("던질 곳").Value); Soon(99);
                for (int i = 0; i < 2; i++)
                {
                    angler.Hold = true; if (count < 1) Until(() => angler.Loop.Ripe, 4); Play(count); var said = angler.Lands ?? default;
                    angler.Hold = false; Play(0.1f); Until(() => !angler.Loop.Casting, 8);
                    var off = angler.Loop.Fly - lands; var to = Vector3.ProjectOnPlane(lands - stand, Vector3.up).normalized;
                    float side = Vector3.Dot(off, Vector3.Cross(Vector3.up, to)), beyond = Vector3.Dot(off, to), missed = new Vector2(off.x, off.z).magnitude;
                    Debug.Log($"WALK count pool {n}, {(count > 1 ? $"one, two in {count:0.0} s" : "as told")}, {(i > 0 ? "again" : "first")}: {beyond:+0.0;-0.0} on, {side:+0.0;-0.0} right, {missed:0.0} m from the middle (ring said {new Vector2(said.x - lands.x, said.z - lands.z).magnitude:0.0}) {(missed < Guide.Spread ? "IN" : "OUT")}, line {angler.Loop.Length:0.0}, wet {angler.Loop.Wet}, bites {Species.Bites(new Spot { waters = Waters.Stream, depth = Brook.Level(angler.Loop.Fly) + Brook.Dip(angler.Loop.Fly) - ground.SampleHeight(angler.Loop.Fly) - ground.transform.position.y, hour = Day.Hour, clock = Save.Clock() })}");
                    Play(4);
                }
            }
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// Is the fly, or the lure under the water, found inside the white circle: thrown some 6, 10 and 14 m out on the lake, towards the sun if it is up. Three pictures each. Tools/unity.sh WalkCheck.SeenFly "WALKED"; SeenFlyLate, SeenLure.
    public static void SeenFly() => Seen(8.5f, 1);
    public static void SeenFlyLate() => Seen(19.5f, 1);
    public static void SeenLure() => Seen(9, 2);
    public static void SeenLureNight() => Seen(21.5f, 2);
    static void Seen(float hour, int rod)
    {
        (W, H) = (2560, 1440);
        Begin(hour); Known(); Keep("rod", "slept", "bait"); TakeRod(rod); Shore();
        var awake = Object.FindAnyObjectByType<Wildlife>(); var from = player.transform.position; var ahead = player.transform.forward;
        if (awake.Sunward is var sun && sun != Vector3.zero) for (int a = 0; a <= 60; a += 10) foreach (int s in new[] { -a, a }) // as near to the sun's road as the water lets one throw
        {
            var way = Quaternion.Euler(0, s, 0) * ahead; float Off(Vector3 w) => Vector3.Angle(Vector3.ProjectOnPlane(sun, Vector3.up), w);
            bool wet = true; for (int m = 5; m < 18; m++) wet &= WaterLevel.Still(from + way * m) - ground.SampleHeight(from + way * m) - ground.transform.position.y > 0.4f;
            if (wet && Off(way) < Off(player.transform.forward)) player.transform.rotation = Quaternion.LookRotation(way);
        }
        var out_ = player.transform.forward;
        if (rod == 1) // as in the hand, some 7 cm from the eye
        {
            var held = angler.FlyCopy(angler.Dressed, cam.transform); held.localPosition = new Vector3(0, -0.02f, 0.3f); held.localRotation = Quaternion.Euler(0, 60, 0); held.localScale *= 4; Shot("hand"); Object.DestroyImmediate(held.gameObject);
        }
        foreach (float far in new[] { 6f, 10f, 14f })
        {
            angler.TakeUp(Tackle.Float, true); angler.TakeUp(rod == 1 ? Tackle.Fly : Tackle.Lure, true);
            Stand(from, from + out_ * far); Play(2); Soon(99);
            float Off(Vector3 p) => Vector3.ProjectOnPlane(p - from, Vector3.up).magnitude;
            if (rod == 1) Look(from + out_ * far + Vector3.up * 0.6f); // turned afterwards, the short line is lifted off by the tip
            angler.Hold = true;
            if (rod == 1)
            {
                Play(far < 8 ? 1.05f : 2.1f); angler.Hold = false; Play(0.1f);
                if (far > 12) { Until(() => Beat == Stroke.Act.Again, 4); Play(0.3f); angler.Hold = true; Play(0.5f); Until(() => Beat == Stroke.Act.Loose, 4); Play(0.3f); angler.Hold = false; Play(0.1f); }
                Until(() => !angler.Loop.Casting, 8); Play(1.2f);
            }
            else { Until(() => angler.Lands is { } at && Off(at) > far, 6); angler.Hold = false; Play(0.1f); Until(() => angler.InWater, 5); angler.Reel = true; Play(0.8f); }
            var it = rod == 1 ? angler.Loop.Fly : angler.Sim.FloatPosition; if (rod != 1) { Look(it + Vector3.up * 0.8f); Play(0.02f); }
            Shot($"{far:00}"); var v = cam.WorldToViewportPoint(rod == 1 ? angler.Loop.Fly : angler.Sim.FloatPosition);
            Debug.Log($"WALK seen {far:0}: {Off(it):0.0} m off, {WaterLevel.Still(it) - it.y:0.00} under, at {v.x:0.000} {1 - v.y:0.000}; wet {angler.Loop?.Wet}");
            angler.Reel = false;
        }
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// The lures in their other colours, and the flies a catch has shown, held to the eye; the corner's line with a wish; how fast the water is at the places to stand. Tools/unity.sh WalkCheck.Shown "WALKED"
    public static void Shown()
    {
        Begin(9); Known(); Keep("rod", "slept", "bait");
        foreach (var (stand, lands) in guide.Posts) Debug.Log($"POST {lands} drift {Brook.Drift(lands).magnitude:0.00} flow {Stream.Flow:0.00} slow {Angler.Slow(lands)}");
        TakeRod(2); Shore();
        var others = typeof(Angler).GetField("others", BindingFlags.NonPublic | BindingFlags.Instance); var paint = typeof(Angler).GetMethod("PaintLures", BindingFlags.NonPublic | BindingFlags.Instance);
        var row = new System.Collections.Generic.List<GameObject>();
        void Put(Transform t, float x, float y, float large) { t.SetParent(cam.transform, false); t.localPosition = new Vector3(x, y, 0.3f); t.localRotation = Quaternion.Euler(0, 75, 0); t.localScale *= large; row.Add(t.gameObject); }
        foreach (int other in new[] { 0, 3 })
        {
            others.SetValue(angler, other); paint.Invoke(angler, null);
            foreach (bool wooden in new[] { false, true })
            {
                angler.TakeUp(Tackle.Float, true); angler.TakeUp(Tackle.Lure, true, wooden); Play(0.2f);
                var copy = angler.LureCopy(cam.transform);
                foreach (var r in copy.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => new Material(m)).ToArray();
                Put(copy, wooden ? 0.06f : -0.06f, other == 0 ? 0.06f : 0.02f, 1);
            }
        }
        foreach (var (shade, x) in new[] { (0.35f, -0.08f), (Hatches.Hopper, 0f), (Hatches.Larva, 0.08f) }) Put(angler.FlyCopy(new Dressing(shade, 1), cam.transform), x, -0.03f, 2.5f);
        Shot("colours"); row.ForEach(Object.DestroyImmediate);
        Angler.Catches.Add(new Catch { kind = "무지개송어", kg = 0.4f, hours = Save.Clock() - 1, where = "동쪽 물가", reach = Beats.Shore, by = "bait:6" });
        guide.Think(); foreach (var (w, done) in Wishes.Of((int)(Save.Clock() / 24), Angler.Catches)) Debug.Log($"WALK wish {w.Words} {done} at {guide.Where(w.place)}");
        Play(1); Shot("corner");
        Close();
    }

    /// The work on the gear by the fire, each in the middle of a stroke. Tools/unity.sh WalkCheck.Mends "WALKED"
    public static void Mends()
    {
        Begin(9); Known(); Keep("rod", "slept", "bait");
        var pouch = player.GetComponent<Pouch>(); Call(pouch, "Awake");
        var making = player.GetComponent<Making>(); Call(making, "Awake"); making.Begin(camper);
        typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        var fire = camper.fire.transform.position;
        Stand(fire + new Vector3(1.6f, 0, 0), fire); Play(0.5f); Look(fire + Vector3.up * 0.3f);
        foreach (Gear.Thing t in System.Enum.GetValues(typeof(Gear.Thing)))
        {
            making.Begin(Gear.Next(t).Value); Play(2.6f); if (t is Gear.Thing.Lantern or Gear.Thing.Float) Shot(t.ToString()); Play(8.2f); if (t == Gear.Thing.Line) Shot("done");
            Debug.Log($"WALK made {t}: level {Gear.Level(t)}, busy {making.Busy}");
        }
        Gear.Restore(null);
        Diary.Restore(null); Hint.First("woke"); Stand(fire + new Vector3(4, 0, 0), fire + new Vector3(12, 0, 0)); Play(3); Call(guide, "Risen"); Play(2.5f); Shot("morning"); Debug.Log("WALK wishes " + string.Join(" / ", Wishes.Of((int)(Save.Clock() / 24), Angler.Catches).Select(w => w.wish.Words + w.done)));
        Close();
    }

    /// What is made better, before and after, and its page. Tools/unity.sh WalkCheck.Upgrades "WALKED"
    public static void Upgrades()
    {
        Begin(10); Known(); Keep("rod", "slept", "bait");
        const BindingFlags any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        var pouch = player.GetComponent<Pouch>(); Call(pouch, "Awake");
        var making = player.GetComponent<Making>(); Call(making, "Awake"); making.Begin(camper); pouch.Begin(camper); Call(player.GetComponent<Baiting>(), "Awake");
        void Part(string what, System.Action run) { try { run(); } catch (System.Exception e) { Debug.Log($"WALK {what} failed: {e.InnerException ?? e}"); } }
        var dry = player.GetComponent<Drying>(); dry.Begin(camper);
        typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        var book = player.GetComponent<Notebook>();
        void Page(string name) => NotebookCheck.Picture(player.GetComponent<LastPage>(), root => typeof(Notebook).GetMethod("Draw", any).Invoke(book, new object[] { root, Notebook.GearAt }), $"{folder}/{name}.jpg");
        void Close_(string name, Vector3 at, Vector3 from)
        {
            var (stood, turned) = (cam.transform.position, cam.transform.rotation);
            var made = angler.GetComponentInChildren<RodModel>().transform; var lies = new Pose(made.position, made.rotation);
            cam.transform.position = from; cam.transform.LookAt(at); made.SetPositionAndRotation(lies.position, lies.rotation); Shot(name);
            (cam.transform.position, cam.transform.rotation) = (stood, turned); made.SetPositionAndRotation(lies.position, lies.rotation);
        }
        var fire = camper.fire.transform.position;
        Gear.Restore(null);
        for (int i = 0; i < 3; i++) Angler.Catches.Add(new Catch { kind = "붕어", kg = 0.6f, hours = 12 + i, where = "호숫가", by = "float" });
        pouch.Put(Food.Scrap); pouch.Put(Food.Feather); pouch.Put(Food.Hair); pouch.Put(Food.Hair);
        Stand(fire + new Vector3(1.6f, 0, 0), fire); Play(0.5f);
        Debug.Log($"WALK notebook opens at {book.From}, gear at {Notebook.GearAt}");
        Part("page", () => Page("page-early"));
        for (int turn = 0; turn < 2; turn++)
        {
            string when = turn == 0 ? "before" : "after";
            Stand(fire + new Vector3(1.6f, 0, 0), fire); Play(1);
            Part("rack", () => Close_("rack-" + when, dry.rack.position + Vector3.up * 0.95f, dry.rack.position + (cam.transform.position - dry.rack.position).normalized * 1.9f + Vector3.up * 0.2f));
            Part("cloth", () => { pouch.Tick(0.02f, new Chore.Press { pouch = true }); Play(1.5f); Look(pouch.cloth.position); Play(0.6f); Shot("cloth-" + when); pouch.Tick(0.02f, new Chore.Press { pouch = true }); Play(1); });
            Part("rod", () =>
            {
            Shore(); Play(1); Shot("hand-" + when);
            Cast(); Play(2); angler.Reel = true; float t0 = clock; Play(1.6f); Shot("wind-" + when);
            var made = angler.GetComponentInChildren<RodModel>();
            Close_("reel-" + when, made.transform.TransformPoint(new Vector3(-0.02f, -0.06f, 0.14f)), made.transform.TransformPoint(new Vector3(-0.42f, 0.06f, 0.02f)));
            Debug.Log($"WALK home {Until(() => angler.Sim.LineLength < 1.2f, 40)} in {clock - t0:0.0} s, level {Gear.Level(Gear.Thing.Reel)}: {line}"); angler.Reel = false; Play(1);
            });
            if (turn == 1) break;
            Stand(fire + new Vector3(1.6f, 0, 0), fire); Play(0.5f); Look(fire + Vector3.up * 0.3f);
            foreach (Gear.Thing t in System.Enum.GetValues(typeof(Gear.Thing)))
                while (Gear.Next(t) is { } step) { int level = Gear.Level(t); Part("making " + t, () => { making.Begin(step); Play(2.6f); if (t is Gear.Thing.Rack or Gear.Thing.Grip && Gear.Level(t) == 0) Shot("making-" + t); Play(8.4f); Debug.Log($"WALK made {t} {Gear.Level(t)}, busy {making.Busy}: {line}"); if (t == Gear.Thing.Reel && Gear.Level(t) == 3) { Shot("making-done"); Page("page-mid"); } }); if (Gear.Level(t) == level) break; }
        }
        Page("page-full");
        Gear.Restore(null); Close();
    }

    /// The bench by the fire: where it stands, its sheet in the hands by noon and evening beside the notebook, its pages; cord, oil and charcoal made, the bell for the rod rests made of them, and that bell at the water. Tools/unity.sh WalkCheck.Benched "WALKED"
    public static void Benched()
    {
        const BindingFlags any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        void Part(string what, System.Action run) { try { run(); } catch (System.Exception e) { Debug.Log($"WALK {what} failed: {e.InnerException ?? e}"); } }
        Begin(12); Known(); Keep("rod", "slept", "bait", "ate");
        var (pouch, rests) = (player.GetComponent<Pouch>(), player.GetComponent<Rests>());
        Call(pouch, "Awake"); var making = player.GetComponent<Making>(); Call(making, "Awake"); making.Begin(camper); pouch.Begin(camper); Call(player.GetComponent<Baiting>(), "Awake");
        Gear.Restore(null); Stuff.Restore(null);
        var bench = player.AddComponent<global::Workbench>(); bench.Begin(camper);
        typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        Transform at = GameObject.Find("Bench").transform, block = GameObject.Find("Chopping block").transform; var spot = at.GetComponent<CampSpot>();
        var fire = camper.fire.transform.position; var (paper, book) = (player.GetComponent<LastPage>(), player.GetComponent<Notebook>());
        Debug.Log($"WALK bench {Vector3.Distance(at.position, fire):0.00} m from the fire, {Vector3.Distance(at.position, block.position):0.00} m from the block");
        void Page(string name) => NotebookCheck.Picture(paper, root => WorkbenchPage.Draw(paper, root, bench.Board, pouch.Count), $"{folder}/{name}.jpg");
        void Into(string name) { var print = new Texture2D(2, 2); print.LoadImage(File.ReadAllBytes($"{folder}/{name}.jpg")); Graphics.Blit(print, book.Spread); Object.DestroyImmediate(print); }
        void Raise() { for (float t = 0; t < 1; t += 0.1f) typeof(global::Workbench).GetMethod("Hold", any).Invoke(bench, new object[] { 0.1f }); }
        void By(float off) { Stand(at.position + (at.position - fire).normalized * off, fire); Look(at.position + Vector3.up * 0.33f); Play(1); }
        void Do(string what) { Debug.Log($"WALK {what}: {bench.Board.Picked.key}, E {(global::Workbench.Does(bench.Board.Picked))}"); bench.Read(0, false, true, false); }
        void Pick(string key) { for (int g = 0; g < 6; g++) { for (int k = 0; k < bench.Board.rows.Count; k++) { if (bench.Board.Picked.key == key) return; bench.Read(-1, false, false, false); } bench.Read(0, true, false, false); } Debug.Log("WALK no row " + key); }
        void Make(string key) { bench.Use(spot); Pick(key); Page("row-" + key); Do("making " + key); bench.Shut(); Play(2.7f); Shot("making-" + key); Play(9.3f); Shot("made-" + key); Debug.Log($"WALK made {key}, busy {making.Busy}: {line}"); Play(2); }
        NotebookCheck.Picture(paper, root => typeof(Notebook).GetMethod("Draw", any).Invoke(book, new object[] { root, Notebook.GearAt }), $"{folder}/page-first.jpg");
        foreach (string when in new[] { "noon", "evening" })
        {
            if (when == "evening") { Object.FindAnyObjectByType<Day>().Show(19.2f); Play(1); }
            Part("bench " + when, () => { Stand(fire + (fire - at.position).normalized * 2.6f, at.position); Look(at.position); Play(1); Shot("camp-" + when); By(1.3f); Shot("bench-" + when); });
            Part("sheet " + when, () =>
            {
                By(1.1f); bench.Use(spot); Page("sheet-" + when); Raise();
                Into("sheet-" + when); Play(0.6f); Shot("held-" + when);
                Journal.Lit(book.Bare, new MaterialPropertyBlock(), camper.fire); Into("page-first"); Play(0.1f); Shot("notebook-" + when);
                bench.Shut();
            });
            if (when == "evening") break;
            for (int i = 0; i < 3; i++) Angler.Catches.Add(new Catch { kind = "붕어", kg = 1.2f, hours = 22 + 24 * i, where = "호수 한가운데", by = "float" });
            for (int i = 0; i < 2; i++) foreach (var f in new[] { Food.Hair, Food.Scrap, Food.Twigs }) pouch.Put(f);
            Part("the bell without cord", () => { bench.Use(spot); Pick("Bell"); Page("row-Bell-lacks"); Do("what it is made of"); Page("sheet-Stuff"); bench.Shut(); });
            Stuff.Ash = true;
            By(1.1f);
            foreach (var key in new[] { "Cord", "Oil", "Coal", "Bell" }) Part(key, () => Make(key));
            NotebookCheck.Picture(paper, root => typeof(Notebook).GetMethod("Draw", any).Invoke(book, new object[] { root, Notebook.GearAt }), $"{folder}/page-open.jpg");
            Part("the bell at the water", () =>
            {
                Shore(); Vector3 way = player.transform.forward, p = player.transform.position + way * 0.9f + player.transform.right * 0.35f; p.y = camper.ground.SampleHeight(p) + camper.ground.transform.position.y + 0.45f;
                var rest = rests.Plant(p, player.transform.eulerAngles.y); rests.Used = rest; rests.Rings = 2; for (int i = 0; i < 40; i++) rests.Tick(1 / 60f, default);
                Look(p); Play(0.5f); Shot("rest-bell");
                var (stood, turned) = (cam.transform.position, cam.transform.rotation); cam.transform.position = p - way * 0.42f + Vector3.up * 0.12f; cam.transform.LookAt(p - Vector3.up * 0.08f); Shot("rest-bell-close"); (cam.transform.position, cam.transform.rotation) = (stood, turned);
            });
        }
        Gear.Restore(null); Stuff.Restore(null); Close();
    }

    /// Resin, leather and the trader's parts: the bench's rows, the sheet held at noon, cord, resin and leather in the making, the seconds to the island with each hull, the reel's ring, the tarred boat by day and its brass shade by night. Tools/unity.sh WalkCheck.Parts "WALKED"
    public static void Parts()
    {
        const BindingFlags any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        void Part(string what, System.Action run) { try { run(); } catch (System.Exception e) { Debug.Log($"WALK {what} failed: {e.InnerException ?? e}"); } }
        Begin(12); Known(); Keep("rod", "slept", "bait", "ate");
        for (int hull = 0; hull < 3; hull++) for (int oar = 0; oar < 3; oar++)
        {
            var s = new HullSim { Crew = true, Firm = Gear.Firm(oar), Rough = Gear.Rough(hull) }; s.Put(Vector3.zero, 0); s.Row(1, 1); float t = 0, deep = 0;
            for (; s.At.z < 387 && t < 200; t += 1 / 60f) { s.Pace(1, 0, false, 1 / 60f); s.Tick(1 / 60f); if (s.At.z < 82) deep = t; }
            Debug.Log($"WALK hull {hull} oars {oar}: island {t:0.0}, deep {deep:0.0}; told {Gear.Trip(oar, hull)}");
        }
        var pouch = player.GetComponent<Pouch>(); Call(pouch, "Awake"); var making = player.GetComponent<Making>(); Call(making, "Awake"); making.Begin(camper); pouch.Begin(camper); Call(player.GetComponent<Baiting>(), "Awake");
        Gear.Restore(null); Stuff.Restore(null);
        var bench = player.AddComponent<global::Workbench>(); bench.Begin(camper);
        typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        Transform at = GameObject.Find("Bench").transform; var spot = at.GetComponent<CampSpot>(); var fire = camper.fire.transform.position;
        var (paper, book) = (player.GetComponent<LastPage>(), player.GetComponent<Notebook>());
        void Page(string name) => NotebookCheck.Picture(paper, root => WorkbenchPage.Draw(paper, root, bench.Board, pouch.Count), $"{folder}/{name}.jpg");
        void Pick(string key) { for (int g = 0; g < 6; g++) { for (int k = 0; k < bench.Board.rows.Count; k++) { if (bench.Board.Picked.key == key) return; bench.Read(-1, false, false, false); } bench.Read(0, true, false, false); } Debug.Log("WALK no row " + key); }
        void Beside() { Stand(at.position + (at.position - fire).normalized * 1.1f, fire); Look(at.position + Vector3.up * 0.33f); Play(0.6f); }
        Beside();
        Part("sheet", () =>
        {
            bench.Use(spot); Page("sheet");
            for (float t = 0; t < 1; t += 0.1f) typeof(global::Workbench).GetMethod("Hold", any).Invoke(bench, new object[] { 0.1f });
            var print = new Texture2D(2, 2); print.LoadImage(File.ReadAllBytes($"{folder}/sheet.jpg")); Graphics.Blit(print, book.Spread); Object.DestroyImmediate(print);
            Play(0.6f); Shot("held-noon"); bench.Shut();
        });
        for (int i = 0; i < 16; i++) Angler.Catches.Add(new Catch { kind = "붕어", kg = 1.6f, hours = 22 + 6 * i, where = "호수 한가운데", by = "float" });
        for (int i = 0; i < 2; i++) foreach (var f in new[] { Food.Hair, Food.Scrap, Food.Twigs, Food.Hair }) pouch.Put(f);
        Stuff.Put(Food.Oil);
        foreach (var key in new[] { "Cord", "Resin", "Leather" }) Part(key, () =>
        {
            Beside(); bench.Use(spot); Pick(key); Page("row-" + key); bench.Read(0, false, true, false); bench.Shut();
            Play(1.2f); Shot("making-" + key); Play(1.1f); Shot("making2-" + key); for (int i = 0; i < 12 && (bool)making.Busy && !typeof(Making).GetField("done", any).GetValue(making).Equals(true); i++) Play(1); Play(0.8f); Shot("made-" + key); Debug.Log($"WALK made {key}: {line}"); Play(2.5f);
        });
        for (int i = 0; i < 3; i++) Gear.Made(Gear.Thing.Reel);
        foreach (var t in new[] { Gear.Thing.Oar, Gear.Thing.Hull, Gear.Thing.Cloth, Gear.Thing.Lantern, Gear.Thing.Lantern, Gear.Thing.Bowlamp }) Gear.Made(t);
        foreach (var f in new[] { Food.Brass, Food.Tar, Food.Wick }) Stuff.Put(f);
        Part("rows", () => { bench.Use(spot); foreach (var key in new[] { "Reel", "Hull", "Oar", "Cloth", "Lantern", "Bowlamp" }) { Pick(key); Page("row-" + key); } bench.Shut(); });
        foreach (Gear.Thing t in System.Enum.GetValues(typeof(Gear.Thing))) while (Gear.Next(t) != null) Gear.Made(t);
        Part("page", () => NotebookCheck.Picture(paper, root => typeof(Notebook).GetMethod("Draw", any).Invoke(book, new object[] { root, Notebook.GearAt }), $"{folder}/page-full.jpg"));
        void From(string name, Vector3 from, Vector3 to)
        {
            var (stood, turned) = (cam.transform.position, cam.transform.rotation); var rod = (Transform)Of(angler, "rod"); var lies = new Pose(rod.position, rod.rotation);
            cam.transform.position = from; cam.transform.LookAt(to); rod.SetPositionAndRotation(lies.position, lies.rotation); Shot(name);
            (cam.transform.position, cam.transform.rotation) = (stood, turned); rod.SetPositionAndRotation(lies.position, lies.rotation);
        }
        Part("reel", () => { Call(angler, "ShowGear"); Shore(); Play(1); var crank = angler.GetComponentInChildren<RodModel>().crank; From("reel", crank.position - player.transform.right * 0.28f + Vector3.up * 0.05f - player.transform.forward * 0.08f, crank.position); });
        Part("boat", () =>
        {
            var boat = player.GetComponent<Rower>().boat; Call(boat, "Bind"); Transform b = boat.transform;
            From("boat", b.TransformPoint(2.6f, 1.5f, -1.6f), b.TransformPoint(0, 0.1f, 0.2f)); From("shade", b.TransformPoint(0.1f, 1.25f, 2.9f), b.TransformPoint(-0.52f, 0.95f, 1.6f));
            Object.FindAnyObjectByType<Day>().Show(22); typeof(Lamplight).GetField("checkedAt", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, -9f);
            boat.Crewed = true; var lamp = player.GetComponent<Lantern>(); typeof(Lantern).GetMethod("Board", any).Invoke(lamp, new object[] { boat }); typeof(Lantern).GetMethod("Light", any).Invoke(lamp, new object[] { true });
            Play(1.5f); From("shade-close", b.TransformPoint(0.2f, 1.1f, 2.2f), b.TransformPoint(-0.52f, 0.92f, 1.66f)); From("shade-night", b.TransformPoint(0.05f, 1.15f, -0.6f), b.TransformPoint(-0.35f, 0.75f, 1.8f)); From("boat-night", b.TransformPoint(2.3f, 1.1f, 2.6f), b.TransformPoint(0, 0.35f, 1.1f));
        });
        Part("paper by the fire", () =>
        {
            foreach (var log in camper.fire.Sim.Logs) (log.Burnt, log.Caught) = (0.5f, 1);
            camper.fire.Sim.Light(); Beside(); Play(5); bench.Use(spot);
            for (float t = 0; t < 1; t += 0.1f) typeof(global::Workbench).GetMethod("Hold", any).Invoke(bench, new object[] { 0.1f });
            var print = new Texture2D(2, 2); print.LoadImage(File.ReadAllBytes($"{folder}/sheet.jpg")); Graphics.Blit(print, book.Spread); Object.DestroyImmediate(print); Play(0.5f);
            foreach (float glow in new[] { 0.5f, 1, 2, 4 })
            {
                var block = new MaterialPropertyBlock();
                block.SetColor("_EmissiveColor", new Color(1, 0.62f, 0.32f) * glow); block.SetColor("_BaseColor", Color.white); block.SetFloat("_Smoothness", 0);
                book.Bare.SetPropertyBlock(block); Play(0.4f); Shot("fire-" + glow);
            }
            bench.Shut();
        });
        Gear.Restore(null); Stuff.Restore(null); Close();
    }

    /// The paper in the hands with several strengths of its own glow and of its white, at noon, in the evening, at night by the lantern and by the fire; the trap's row, the boat's and the full page of gear. Tools/unity.sh WalkCheck.Papers "WALKED"
    public static void Papers()
    {
        const BindingFlags any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        void Part(string what, System.Action run) { try { run(); } catch (System.Exception e) { Debug.Log($"WALK {what} failed: {e.InnerException ?? e}"); } }
        Begin(12); Known(); Keep("rod", "slept", "bait", "ate");
        Vector3 fire = camper.fire.transform.position, pile = camper.woodpile.position;
        if (camper.fire.Sim.Logs.Count == 0) Part("wood", () =>
        {
            Walk(pile, 1.3f); Look(pile + Vector3.up * 0.2f); Await("장작 들기", 20); Play(0.1f, true); Play(1.5f);
            Walk(fire, 1.5f); Look(fire + Vector3.up * 0.2f); Await("장작 넣기", 20); Play(0.1f, true); Play(3);
        });
        Debug.Log($"WALK logs in the fire: {camper.fire.Sim.Logs.Count}");
        var pouch = player.GetComponent<Pouch>(); Call(pouch, "Awake"); pouch.Begin(camper);
        Gear.Restore(null); Stuff.Restore(null);
        var bench = player.AddComponent<global::Workbench>(); bench.Begin(camper);
        Transform at = GameObject.Find("Bench").transform; var spot = at.GetComponent<CampSpot>();
        var (paper, book) = (player.GetComponent<LastPage>(), player.GetComponent<Notebook>());
        for (int i = 0; i < 3; i++) Angler.Catches.Add(new Catch { kind = "붕어", kg = 1.2f, hours = 22 + 24 * i, where = "호수 한가운데", by = "float" });
        void Pick(string key) { for (int g = 0; g < 6; g++) { for (int k = 0; k < bench.Board.rows.Count; k++) { if (bench.Board.Picked.key == key) return; bench.Read(-1, false, false, false); } bench.Read(0, true, false, false); } Debug.Log("WALK no row " + key); }
        void Page(string name) => NotebookCheck.Picture(paper, root => WorkbenchPage.Draw(paper, root, bench.Board, pouch.Count), $"{folder}/{name}.jpg");
        void Into(string name) { var print = new Texture2D(2, 2); print.LoadImage(File.ReadAllBytes($"{folder}/{name}.jpg")); Graphics.Blit(print, book.Spread); Object.DestroyImmediate(print); }
        Part("pages", () =>
        {
            Stand(at.position + (at.position - fire).normalized * 1.1f, fire); bench.Use(spot); Page("sheet"); Pick("Trap"); Page("row-Trap"); Pick("Hull"); Page("row-Hull"); bench.Shut();
            foreach (Gear.Thing t in System.Enum.GetValues(typeof(Gear.Thing))) for (int i = 0; i < 3; i++) Gear.Made(t);
            NotebookCheck.Picture(paper, root => typeof(Notebook).GetMethod("Draw", any).Invoke(book, new object[] { root, Notebook.GearAt }), $"{folder}/page-full.jpg");
            Gear.Restore(null);
            Debug.Log($"WALK things on the full page: {System.Enum.GetValues(typeof(Gear.Thing)).Length}");
        });
        void Held(string when, params (float glow, float white, float gloss)[] ways)
        {
            Look(at.position + Vector3.up * 0.33f); Play(1); bench.Use(spot);
            for (float t = 0; t < 1; t += 0.1f) typeof(global::Workbench).GetMethod("Hold", any).Invoke(bench, new object[] { 0.1f });
            Into("sheet"); Play(0.6f); Shot("held-" + when + "-now");
            foreach (var (glow, white, gloss) in ways)
            {
                var block = new MaterialPropertyBlock();
                block.SetColor("_EmissiveColor", Color.white * glow); block.SetColor("_BaseColor", Color.white * white); block.SetFloat("_Smoothness", gloss);
                book.Bare.SetPropertyBlock(block); Play(0.1f); Shot(System.FormattableString.Invariant($"held-{when}-{glow}-{white}-{gloss}"));
            }
            bench.Shut();
        }
        void Beside(float off) => Stand(at.position + (at.position - fire).normalized * off, fire);
        Part("noon", () => { Beside(1.1f); Held("noon", (0, 1, 0.12f), (0, 0.8f, 0.12f), (0, 0.8f, 0), (0.1f, 0.7f, 0), (0.2f, 0.7f, 0)); });
        var day = Object.FindAnyObjectByType<Day>();
        Part("evening", () => { day.Show(19.2f); Beside(1.1f); Held("evening", (0, 1, 0), (0.2f, 1, 0), (0.35f, 1, 0)); });
        Part("night by the lantern", () => { day.Show(22.5f); Beside(1.1f); Lamp(); Play(2); Held("lantern", (0, 1, 0), (0.1f, 1, 0), (0.3f, 1, 0)); });
        Part("night by the fire", () =>
        {
            typeof(Lantern).GetMethod("Light", any).Invoke(player.GetComponent<Lantern>(), new object[] { false });
            foreach (var log in camper.fire.Sim.Logs) (log.Burnt, log.Caught) = (0.5f, 1);
            camper.fire.Sim.Light(); Beside(1.1f); Play(6); Held("fire", (0, 1, 0), (0.1f, 1, 0), (0.3f, 1, 0));
        });
        Gear.Restore(null); Stuff.Restore(null); Close();
    }

    /// The sheet of the bench in the hands as the game lights it, and the same view before it is taken up: by the moon, by the fire, 6 m from it, by a lamp on the ground and one in the hand. Tools/unity.sh WalkCheck.NightPaper "WALKED"
    public static void NightPaper()
    {
        const BindingFlags any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        void Part(string what, System.Action run) { try { run(); } catch (System.Exception e) { Debug.Log($"WALK {what} failed: {e.InnerException ?? e}"); } }
        Begin(12); Known(); Keep("rod", "slept", "bait", "ate");
        Vector3 fire = camper.fire.transform.position, pile = camper.woodpile.position;
        if (camper.fire.Sim.Logs.Count == 0) Part("wood", () =>
        {
            Walk(pile, 1.3f); Look(pile + Vector3.up * 0.2f); Await("장작 들기", 20); Play(0.1f, true); Play(1.5f);
            Walk(fire, 1.5f); Look(fire + Vector3.up * 0.2f); Await("장작 넣기", 20); Play(0.1f, true); Play(3);
        });
        var pouch = player.GetComponent<Pouch>(); Call(pouch, "Awake"); pouch.Begin(camper);
        Gear.Restore(null); Stuff.Restore(null);
        var bench = player.AddComponent<global::Workbench>(); bench.Begin(camper);
        Transform at = GameObject.Find("Bench").transform; var spot = at.GetComponent<CampSpot>();
        var (paper, book, day) = (player.GetComponent<LastPage>(), player.GetComponent<Notebook>(), Object.FindAnyObjectByType<Day>());
        void Page(string name) => NotebookCheck.Picture(paper, root => WorkbenchPage.Draw(paper, root, bench.Board, pouch.Count), $"{folder}/{name}.jpg");
        { Stand(at.position + (at.position - fire).normalized * 1.1f, fire); bench.Use(spot); Page("sheet"); bench.Shut(); }
        // The middle one of 255 in a part of the picture (shares of it, from its top left corner).
        float Seen(string name, float x0, float y0, float x1, float y1)
        {
            var image = new Texture2D(2, 2); image.LoadImage(File.ReadAllBytes($"{folder}/{name}.jpg"));
            var of = image.GetPixels((int)(x0 * image.width), (int)((1 - y1) * image.height), (int)((x1 - x0) * image.width), (int)((y1 - y0) * image.height)).Select(c => c.grayscale * 255).OrderBy(v => v).ToList();
            Object.DestroyImmediate(image);
            return of[of.Count / 2] * 0.5f + of.Average() * 0.5f;
        }
        string Told(string name) => $"page {Seen(name, 0.55f, 0.75f, 0.75f, 0.9f):0}, ground left {Seen(name, 0.02f, 0.3f, 0.15f, 0.9f):0.0}, right {Seen(name, 0.85f, 0.3f, 0.98f, 0.9f):0.0}, hands {Seen(name, 0.17f, 0.82f, 0.2f, 0.95f):0.0} and {Seen(name, 0.795f, 0.85f, 0.82f, 0.95f):0.0}";
        // Outside play mode HDRP lets the eye follow at once, whatever its speed (HDRenderPipeline.PostProcess, animateMaterials), so what Day's speed of 0.001 does in the game is set here by hand: the exposure of the picture before.
        Object.FindAnyObjectByType<Wind>().GetComponent<Volume>().profile.TryGet(out Exposure eye); var free = eye.mode.value;
        float Ev()
        {
            const BindingFlags own = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            var of = typeof(HDCamera).GetProperty("currentExposureTextures", own).GetValue(HDCamera.GetOrCreate(cam));
            var now = (UnityEngine.Rendering.RTHandle)of.GetType().GetField("current", own).GetValue(of);
            var pixel = new Texture2D(1, 1, TextureFormat.RGFloat, false); var was = RenderTexture.active; RenderTexture.active = now.rt; pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = was;
            float ev = pixel.GetPixel(0, 0).g; Object.DestroyImmediate(pixel); return ev;
        }
        void Held(string when, double hour, float off, bool unlit = false)
        {
            if (off > 0) Stand(fire + (at.position - fire).normalized * off, fire);
            Look(fire + Vector3.up * 0.3f); Play(1);
            eye.mode.value = free; day.Show(hour);
            Shot(when + "-before"); float ev = Ev(); Debug.Log($"WALK {when} before: {Told(when + "-before")}, eye at {ev:0.00} between {eye.limitMin.value:0.00} and {eye.limitMax.value:0.00}");
            bench.Use(spot);
            var print = new Texture2D(2, 2); print.LoadImage(File.ReadAllBytes($"{folder}/sheet.jpg")); Graphics.Blit(print, book.Spread); Object.DestroyImmediate(print);
            var hold = typeof(global::Workbench).GetMethod("Hold", any);
            for (float t = 0; t < 1; t += 0.1f) hold.Invoke(bench, new object[] { 0.1f });
            day.Show(hour); Debug.Log($"WALK {when}: Day holds the eye at speeds {eye.adaptationSpeedLightToDark.value} and {eye.adaptationSpeedDarkToLight.value}");
            (eye.mode.value, eye.fixedExposure.value, eye.compensation.value) = (ExposureMode.Fixed, ev, 0);
            (eye.mode.overrideState, eye.fixedExposure.overrideState, eye.compensation.overrideState) = (true, true, true);
            hold.Invoke(bench, new object[] { 0.1f }); Play(0.2f); Shot(when + "-page");
            Debug.Log($"WALK {when} page, fire {camper.fire.Lit:0} cd at {(book.Bare.transform.position - fire).magnitude:0.0} m: {Told(when + "-page")}");
            if (unlit)
            {
                var block = new MaterialPropertyBlock(); book.Bare.GetPropertyBlock(block);
                block.SetColor("_EmissiveColor", Color.black); book.Bare.SetPropertyBlock(block); Shot(when + "-unlit"); Debug.Log($"WALK {when} unlit: {Told(when + "-unlit")}");
            }
            bench.Shut(); eye.mode.value = free;
        }
        void Out() { var s = camper.fire.Sim.Keep(); (s.lit, s.flame, s.coals) = (false, 0, 0); camper.fire.Sim.Restore(s); Play(2); Debug.Log($"WALK the fire is out: {camper.fire.Lit:0.0} cd"); }
        Part("dusk", () => { day.Show(19.2f); Held("dusk", 19.2, 2); });
        Part("moon", () => { day.Show(22.5f); Held("moon", 22.5, 2); });
        Part("fire", () =>
        {
            foreach (var log in camper.fire.Sim.Logs) (log.Burnt, log.Caught) = (0.5f, 1);
            camper.fire.Sim.Light(); Play(6); Held("fire", 22.5, 2, true); Held("far", 22.5, 6); Out();
        });
        Part("lamp", () =>
        {
            Stand(fire + (at.position - fire).normalized * 2, fire); Lamp(); Play(1); Held("lamp", 22.5, 2, true);
            var lantern = player.GetComponent<Lantern>(); lantern.Use(lantern.lantern.GetComponentInChildren<CampSpot>()); Play(2); Debug.Log($"WALK lamp in the hand: {lantern.Busy}"); Held("hand", 22.5, 2, true);
        });
        // From the rower's seat by night, the lantern on its pole at the bow without the brass dish and with it.
        for (int dish = 0; dish < 2; dish++) Part("dish " + dish, () =>
        {
            Gear.Made(Gear.Thing.Bowlamp);
            var boat = player.GetComponent<Rower>().boat; Call(boat, "Bind"); var b = boat.transform; day.Show(22.5f);
            typeof(Lamplight).GetField("checkedAt", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, -9f);
            boat.Crewed = true; var lamp = player.GetComponent<Lantern>(); typeof(Lantern).GetMethod("Board", any).Invoke(lamp, new object[] { boat }); typeof(Lantern).GetMethod("Light", any).Invoke(lamp, new object[] { true });
            Play(1); var (stood, turned) = (cam.transform.position, cam.transform.rotation);
            cam.transform.position = b.TransformPoint(0.05f, 1.15f, -0.6f); cam.transform.LookAt(b.TransformPoint(-0.1f, 0.45f, 1.8f)); Shot("bow-" + dish);
            (cam.transform.position, cam.transform.rotation) = (stood, turned);
            Debug.Log($"WALK dish {dish}: level {Gear.Level(Gear.Thing.Bowlamp)}, beam {lamp.beam.intensity:0.0} cd, cookie {lamp.beam.cookie}, ahead of the boat {Vector3.Dot(lamp.beam.transform.forward, b.forward):0.00}");
        });
        Gear.Restore(null); Stuff.Restore(null); Close();
    }

    /// What Upgrades left unseen: six fish on the two poles, the pad once and twice stuffed, the wooden knob, by day and in the evening, and the words at the first use. Tools/unity.sh WalkCheck.Upgraded "WALKED"
    public static void Upgraded()
    {
        const BindingFlags any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        void Part(string what, System.Action run) { try { run(); } catch (System.Exception e) { Debug.Log($"WALK {what} failed: {e.InnerException ?? e}"); } }
        Begin(12); Known(); Keep("rod", "slept", "bait");
        var (pouch, stool, dry) = (player.GetComponent<Pouch>(), player.GetComponent<Stool>(), player.GetComponent<Drying>());
        Call(pouch, "Awake"); var making = player.GetComponent<Making>(); Call(making, "Awake"); making.Begin(camper); pouch.Begin(camper); Call(player.GetComponent<Baiting>(), "Awake"); dry.Begin(camper); stool.Begin(camper);
        typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        void Seen(string name, Vector3 at, Vector3 from) { var (stood, turned) = (cam.transform.position, cam.transform.rotation); cam.transform.position = from; cam.transform.LookAt(at); Shot(name); (cam.transform.position, cam.transform.rotation) = (stood, turned); }
        foreach (float firm in new[] { 1, 1.07f })
        {
            var s = new HullSim { Crew = true, Firm = firm }; s.Put(Vector3.zero, 0); s.Row(1, 1); float t = 0;
            for (; s.At.z < 387 && t < 200; t += 1 / 60f) { s.Pace(1, 0, false, 1 / 60f); s.Tick(1 / 60f); }
            Debug.Log($"WALK the island with the hands at {firm}: {t:0.0} s");
        }
        Gear.Restore(null);
        var fire = camper.fire.transform.position;
        Angler.Catches.Clear(); Gear.Restore(null);
        for (int i = 0; i < 4; i++) Gear.Made(i < 3 ? Gear.Thing.Reel : Gear.Thing.Rack);
        for (int i = 0; i < 3; i++) Gear.Made(i < 2 ? Gear.Thing.Grip : Gear.Thing.Seat);
        var kinds = new[] { ("무지개송어", 1.4f), ("붕어", 0.5f), ("산천어", 0.2f), ("무지개송어", 0.4f), ("붕어", 0.3f), ("산천어", 0.3f) };
        Part("fish", () => dry.Restore(kinds.Select((k, i) => new Drying.Hung { kind = k.Item1, kg = k.Item2, slot = i, from = Save.Clock() - i }).ToList()));
        var rack = dry.rack;
        Shore(); Vector3 bank = player.transform.position, out_ = player.transform.forward;
        Part("seat", () => { Call(stool, "Build"); typeof(Stool).GetMethod("Set", any).Invoke(stool, new object[] { bank + out_ * 0.4f, player.transform.eulerAngles.y }); Call(stool, "Dress"); });
        for (int turn = 0; turn < 2; turn++)
        {
            string when = turn == 0 ? "noon" : "evening";
            if (turn == 1) { Object.FindAnyObjectByType<Day>().Show(19.2f); Play(1); }
            Part("rack", () => { Stand(rack.TransformPoint(0.2f, 0, 1.7f), rack.position); Look(rack.TransformPoint(0, 1, 0)); Play(0.6f); Shot("rack-" + when); });
            if (turn == 0) Part("rack side", () => Seen("rack-side", rack.TransformPoint(0.2f, 0.95f, 0), rack.TransformPoint(1.3f, 1.1f, 0.7f)));
            Part("seat", () =>
            {
                Stand(bank - out_ * 0.9f, stool.At); Play(0.5f); if (turn == 0) Shot("pad-1"); if (Gear.Level(Gear.Thing.Seat) == 1) Gear.Made(Gear.Thing.Seat); Play(0.5f); Shot("pad-2-" + when);
                Seen("pad-side-" + when, stool.At + Vector3.up * 0.3f, stool.At + Vector3.Cross(Vector3.up, out_) * 0.7f + Vector3.up * 0.5f);
            });
            Part("rod", () =>
            {
                Stand(bank - out_ * 0.3f + Vector3.Cross(Vector3.up, out_) * 1.5f, bank + out_ * 20); Play(1); Shot("rod-" + when);
                for (int haul = 0; haul < (turn == 0 ? 2 : 1); haul++)
                {
                    Cast(); Play(2); angler.Reel = true; Play(1.6f); if (haul == 0) Shot("wind-" + when);
                    float far = angler.Sim.LineLength, t0 = clock; string said = null;
                    Until(() => { if (line.Contains("보람")) said = line; return angler.Sim.LineLength < 1.2f; }, 40); Debug.Log($"WALK haul {haul} {when}: the last {far:0.0} m in {clock - t0:0.0} s, said: {said}");
                    if (said != null) Shot("words"); angler.Reel = false; Play(1.5f);
                }
            });
        }
        foreach (Gear.Thing t in System.Enum.GetValues(typeof(Gear.Thing))) while (Gear.Next(t) != null) Gear.Made(t);
        Part("page", () => NotebookCheck.Picture(player.GetComponent<LastPage>(), root => typeof(Notebook).GetMethod("Draw", any).Invoke(player.GetComponent<Notebook>(), new object[] { root, Notebook.GearAt }), $"{folder}/page-full.jpg"));
        Gear.Restore(null); Close();
    }

    /// The spool as it is held up when it is made, and the camp by the lantern at night: before, after step one, after step two; and how far the throws go. Tools/unity.sh WalkCheck.StepsHeld "WALKED", WalkCheck.StepsLit.
    public static void StepsHeld() => StepsSeen(9);
    public static void StepsLit() => StepsSeen(22);
    static void StepsSeen(float hour)
    {
        Begin(hour); Known(); Keep("rod", "slept", "bait");
        var pouch = player.GetComponent<Pouch>(); Call(pouch, "Awake");
        var making = player.GetComponent<Making>(); Call(making, "Awake"); making.Begin(camper);
        var lamp = player.GetComponent<Lantern>();
        typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        var fire = camper.fire.transform.position;
        for (int level = 0; level < 3; level++)
        {
            Gear.Restore(new() { level, level, level, 0 });
            if (hour < 12)
            {
                Shore();
                foreach (var way in new[] { Tackle.Float, Tackle.Lure })
                {
                    angler.TakeUp(way == Tackle.Float ? Tackle.Lure : Tackle.Float, true); angler.TakeUp(way, true); Play(1.5f);
                    foreach (float load in new[] { 0.3f, 0.9f, 1.5f, 1.6f })
                    {
                        typeof(Angler).GetField("load", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(angler, load);
                        if (angler.Lands is { } at) Debug.Log($"WALK {way} step {level}, load {load}: {new Vector2(at.x - player.transform.position.x, at.z - player.transform.position.z).magnitude:0.0} m");
                    }
                    typeof(Angler).GetField("load", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(angler, -1f);
                }
                Stand(fire + new Vector3(1.6f, 0, 0), fire); Play(0.5f); Look(fire + Vector3.up * 0.3f);
                making.Begin(Gear.Steps[2]); Play(1.2f);
                Shot("held-" + level);
                typeof(Making).GetMethod("End", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(making, null);
            }
            else
            {
                if (level == 0) typeof(Lantern).GetMethod("Light", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(lamp, new object[] { true });
                var at = lamp.lantern.position; var off = Vector3.ProjectOnPlane(at - fire, Vector3.up).normalized;
                Stand(at + off * 2.6f, at + Vector3.up); Play(0.6f); Shot("lit-" + level);
            }
        }
        Gear.Restore(null); Close();
    }

    /// Opened, chosen and begun from the pouch: the reel, then the lantern. Tools/unity.sh WalkCheck.FromPouch "WALKED".
    public static void FromPouch()
    {
        Begin(9); Known(); Keep("rod", "slept", "bait");
        var pouch = player.GetComponent<Pouch>(); Call(pouch, "Awake");
        var making = player.GetComponent<Making>(); Call(making, "Awake");
        typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        making.Begin(camper); Call(player.GetComponent<Baiting>(), "Awake");
        int rubs = 0; making.Stroked += _ => rubs++;
        Angler.Catches.Add(new Catch { kind = "무지개송어", kg = 0.6f, hours = 1, where = "동쪽 물가", reach = Beats.Shore, by = "bait:6" });
        var fire = camper.fire.transform.position;
        Stand(fire + new Vector3(1.6f, 0, 0), fire); Play(1);
        foreach (var (name, thing) in new[] { ("reel", Gear.Thing.Reel), ("lantern", Gear.Thing.Lantern) })
        {
            foreach (var f in Gear.Next(thing).Value.needs.Reverse()) pouch.Put(f); // the last is the one picked out: the feather for the reel, a scrap alone would go on the line
            camper.Tick(Dt, false, false, 0, false, true); Play(1); // Tab, handed on as LateUpdate does
            Debug.Log($"WALK {name}: open {pouch.Open}, offer {pouch.Offer(null)}");
            // The press itself is only seen in play mode (InputPlay, grease and grease-pad): here what F does is called.
            typeof(Pouch).GetMethod("Make", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(pouch, new object[] { typeof(Pouch).GetProperty("Makes", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(pouch) });
            Debug.Log($"WALK {name}: making {making.Busy}, left in the pouch {pouch.Count(Food.Scrap) + pouch.Count(Food.Twigs)}");
            Play(3.8f); Shot(name + "-rubbing"); Play(7.2f); Shot(name + "-done"); Play(2);
            Debug.Log($"WALK {name}: level {Gear.Level(thing)}, busy {making.Busy}, strokes {rubs}");
        }
        Gear.Restore(null); Close();
    }

    /// What is said with the lure at the brook while nothing has taken it, and the moment one has. Tools/unity.sh WalkCheck.LureWords "WALKED".
    public static void LureWords()
    {
        (W, H) = (2560, 1440);
        Begin(9); Known(); Keep("rod", "slept", "bait"); TakeRod(2);
        var (stand, lands) = guide.Posts.OrderBy(p => (p.stand - player.transform.position).sqrMagnitude).First();
        for (int i = 0; i < 12; i++)
        {
            angler.TakeUp(Tackle.Float, true); angler.TakeUp(Tackle.Lure, true); Stand(stand, lands); Play(1); Soon(i == 0 ? 99 : 0);
            angler.Hold = true; Until(() => angler.Lands is { } at && new Vector2(at.x - lands.x, at.z - lands.z).magnitude < 0.8f, 2); angler.Hold = false; Until(() => angler.InWater, 4);
            bool taken = false;
            for (float t = 0; t < 8 && angler.Sim.LineLength > 1.5f && !taken; t += Dt)
            {
                angler.Reel = true; angler.Hold = t % 0.8f < 0.1f; Play(Dt * 0.5f); taken = angler.Pursuit is { State: ChaseState.Taken };
                if (i == 0 && t is > 1.2f and < 1.2f + Dt) Shot("1-winds");
            }
            angler.Hold = false; if (!taken) continue;
            Play(0.1f); Step("taken"); Shot("2-taken"); break;
        }
        Close();
    }

    /// Why no trout takes the lure at the brook: casts into the ring of the first pool, wound in different ways, with a fish that comes at once and with the game's own waiting. What became of each fish, where. No pictures. Tools/unity.sh WalkCheck.LureWhy "WALKED".
    public static void LureWhy()
    {
        Begin(9); Known(); Keep("rod", "slept"); TakeRod(2);
        var (stand, lands) = guide.Posts.OrderBy(p => (p.stand - player.transform.position).sqrMagnitude).First();
        object Its(string field) => typeof(Chase).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(angler.Pursuit);
        foreach (var (way, on, off, soon, many) in new[] { ("steady", 9f, 0f, true, 10), ("stops 0.4 s", 1f, 0.4f, true, 10), ("twitched", 9f, 0f, true, 10), ("twitched, own time at 9", 9f, 0f, false, 40), ("twitched, own time at 18:30", 9f, 0f, false, 40) })
        {
            if (way.EndsWith("18:30")) Object.FindAnyObjectByType<Day>().Show(18.5f);
            angler.TakeUp(Tackle.Float, true); angler.TakeUp(Tackle.Lure, true);
            int came = 0, near = 0, took = 0; float wound = 0;
            var ends = new System.Collections.Generic.List<string>();
            for (int i = 0; i < many; i++)
            {
                if (soon || angler.Bare || angler.Sim.Stuck) { angler.TakeUp(Tackle.Float, true); angler.TakeUp(Tackle.Lure, true); } // its own time runs on from cast to cast
                Stand(stand, lands); Play(1);
                angler.Hold = true; Until(() => angler.Lands is { } at && new Vector2(at.x - lands.x, at.z - lands.z).magnitude < 0.8f, 2); angler.Hold = false;
                Until(() => angler.InWater, 4); if (soon) Soon(0); Play(0.3f);
                float t = 0; bool seen = false, beside = false, taken = false; string last = null;
                for (; t < 25 && angler.Sim.LineLength > 1.5f && !taken; t += Dt)
                {
                    angler.Reel = t % (on + off) < on; angler.Hold = way.StartsWith("twitched") && t % 0.8f < 0.1f;
                    if (angler.Pursuit is { } fish)
                    {
                        seen = true; beside |= fish.State == ChaseState.Near; taken = fish.State == ChaseState.Taken;
                        var bait = angler.Sim.HookPosition;
                        last = $"{fish.State} at {t:0.0} s, line {angler.Sim.LineLength:0.0} m, lure {bait.y - ground.SampleHeight(bait) - ground.transform.position.y:0.00} m over the bed, mood {(float)Its("mood"):0.0} of {(float)Its("keen"):0.0}, liking {fish.Liking:0.0}, still {(float)Its("still"):0.0}, beside {(float)Its("alongside"):0.0} s";
                    }
                    Play(Dt * 0.5f);
                }
                angler.Hold = false; if (!soon) { angler.Reel = true; Until(() => angler.Sim.LineLength < 1.15f, 8); } angler.Reel = false; wound += t; came += seen ? 1 : 0; near += beside ? 1 : 0; took += taken ? 1 : 0;
                if (last != null) ends.Add($"cast {i + 1}, {last}");
            }
            Debug.Log($"WALK lure {way}: {many} casts of {wound / many:0.0} s, a fish came to {came}, was beside it in {near}, took it in {took}");
            foreach (var e in ends) Debug.Log($"WALK lure    {way}: {e}");
        }
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// How soon a fish takes each rod's bait at the brook, by day and at dusk: 40 casts each, one pool after the other, as the words say, with the game's own waiting. A drift ends where nothing bites any more or the fly drags. No pictures. Tools/unity.sh WalkCheck.RodCount "WALKED".
    public static void RodCount()
    {
        Begin(9); Known(); Keep("rod", "slept", "bait");
        var patience = typeof(Angler).GetField("patience", BindingFlags.NonPublic | BindingFlags.Instance);
        foreach (float hour in new[] { 9f, 18.5f })
            foreach (var (name, way, bait) in new[] { ("lure", Tackle.Lure, Angler.None), ("fly", Tackle.Fly, Angler.None), ("float, bare hook", Tackle.Float, Angler.None), ("float, worm", Tackle.Float, Food.Worm) })
            {
                Object.FindAnyObjectByType<Day>().Show(hour); angler.TakeUp(way, true); var all = guide.Posts;
                int came = 0, took = 0, refused = 0, dragged = 0, hung = 0; float fished = 0, good = 0; string first = null; object left = null;
                for (int i = 0; i < 40; i++)
                {
                    var (stand, lands) = all[i % all.Count];
                    angler.TakeUp(way == Tackle.Float ? Tackle.Lure : Tackle.Float, true); angler.TakeUp(way, true); if (way == Tackle.Float) angler.PutOn(bait);
                    if (way == Tackle.Fly && Hatches.Now(Save.Clock(), 0) is not Insect.None and var on) angler.Tie((int)on); // as the words by the swarm say
                    if (left != null) patience.SetValue(angler, left); // its own time runs on from cast to cast
                    Stand(stand, lands); Play(1);
                    if (way == Tackle.Fly) { guide.Think(); Look(guide.Mark("던질 곳").Value); angler.Hold = true; Play(2.1f); angler.Hold = false; Play(0.1f); Until(() => !angler.Loop.Casting, 8); Until(() => angler.LineOut, 2); }
                    else { angler.Hold = true; Until(() => angler.Lands is { } at && new Vector2(at.x - lands.x, at.z - lands.z).magnitude < 0.8f, 2); angler.Hold = false; Until(() => angler.InWater, 4); }
                    float t = 0, off = 0; bool taken = false; Chase fish = null; bool seen = false;
                    for (; t < 60 && !taken && !angler.Sim.Stuck && (off < 2 || angler.Pursuit != null) && (way != Tackle.Lure || angler.Sim.LineLength > 1.5f); t += Dt)
                    {
                        if (way == Tackle.Lure) { angler.Reel = true; angler.Hold = t % 0.8f < 0.1f; }
                        var at = way == Tackle.Fly ? angler.Loop.Fly : angler.Sim.FloatPosition;
                        bool fishes = way == Tackle.Lure || Species.Bites(new Spot { waters = Waters.Stream, depth = Brook.Level(at) + Brook.Dip(at) - ground.SampleHeight(at) - ground.transform.position.y, hour = Day.Hour, clock = Save.Clock() }) && (way != Tackle.Fly || angler.LineOut && angler.Dragging < 0.35f);
                        off = fishes ? 0 : off + Dt; if (fishes) good += Dt;
                        fish = angler.Pursuit ?? fish; seen |= fish != null || way == Tackle.Float && angler.Sim.Fish != FishState.None;
                        taken = way == Tackle.Float ? angler.Sim.Fish == FishState.Taking : angler.Pursuit?.State == ChaseState.Taken;
                        Play(Dt * 0.5f);
                    }
                    angler.Reel = angler.Hold = false; hung += angler.Sim.Stuck ? 1 : 0;
                    fished += t; came += seen ? 1 : 0;
                    if (taken) { took++; first ??= $"cast {i + 1}, after {fished:0} s"; } else if (fish != null) { refused += fish.Refused ? 1 : 0; dragged += !fish.Refused && fish.Dragged ? 1 : 0; }
                    left = way == Tackle.Float || seen ? null : patience.GetValue(angler);
                }
                Debug.Log($"WALK rod {name} at {Day.Hour:0.0}: 40 casts over {all.Count} pools, {fished / 40:0.0} s each in the water, {good / 40:0.0} s of them where a fish can come; a fish came to {came}, looked and refused {refused}, put off by the drag {dragged}, took it in {took}; hung {hung}; the first {first ?? "never"}");
            }
        Debug.Log($"WALK hatch at 9: {Hatches.Now(9, 0)}, at 18.5: {Hatches.Now(18.5, 0)}");
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// Whoever stands at the pool with the lure by day, and changes to the float: what is said, and the bite. Then the fly's own place. Tools/unity.sh WalkCheck.DayLead "WALKED".
    public static void DayLead()
    {
        (W, H) = (2560, 1440);
        Begin(9); Known(); Keep("rod", "slept", "bait"); TakeRod(2);
        (Vector3 stand, Vector3 lands) First() => guide.Posts.OrderBy(p => (p.stand - guide.Where(Goals.Stream).Value).sqrMagnitude).First();
        var (stand, lands) = First();
        Stand(stand, lands); Must(Until(() => Reads("개울에서는 루어보다"), 30), "the float is named"); Play(0.5f); Step("with the lure"); Shot("1-lure");
        var rods = player.GetComponent<Rods>(); Debug.Log($"WALK on the back {rods.Slung}");
        typeof(Rods).GetField("spare", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(rods, 2); angler.TakeUp(Tackle.Float, true); Play(3);
        angler.Hold = true; Until(() => angler.Lands is { } at && new Vector2(at.x - lands.x, at.z - lands.z).magnitude < 0.6f, 2); angler.Hold = false; Play(3); Step("thrown with the float");
        Must(Until(() => angler.Sim.Fish == FishState.Taking, 60), "a fish takes the float"); Play(0.2f); Step("takes"); Shot("2-float");
        angler.TakeUp(Tackle.Fly, true); (stand, lands) = First(); Stand(stand, lands); Play(4); Shot("3-fly");
        guide.Think(); Look(guide.Mark("던질 곳").Value); angler.Hold = true; Play(2.1f); angler.Hold = false; Play(0.1f); Until(() => !angler.Loop.Casting, 8); Play(5); Shot("4-drifts");
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// At dusk with the brown fly in a hatch: what is said and when, over four drifts, and after the wheel. Tools/unity.sh WalkCheck.DuskFly "WALKED".
    public static void DuskFly()
    {
        (W, H) = (2560, 1440);
        Begin(18.5f); Known(); Keep("rod", "slept", "bait"); TakeRod(1); Play(8);
        var (stand, lands) = guide.Posts.OrderBy(p => (p.stand - guide.Where(Goals.Stream).Value).sqrMagnitude).First();
        string Corner() => ((Goals.Goal)Of(guide, "goal")).keys;
        Debug.Log($"WALK dusk {guide.Posts.Count} places, hatch {Hatches.Now(Save.Clock(), 0)}, tied on {angler.FlyName}");
        void Throw() { guide.Think(); Look(guide.Mark("던질 곳") ?? lands); angler.Hold = true; Play(2.1f); angler.Hold = false; Play(0.1f); Until(() => !angler.Loop.Casting, 8); }
        Stand(stand, lands); Play(4); Step($"stands there; corner: {Corner()}"); Shot("1-there");
        for (int i = 0; i < 4; i++) { Throw(); Play(6); Step($"drift {i + 1}; corner: {Corner()}"); if (i == 0) Shot("2-drifts"); }
        angler.Reel = true; Until(() => angler.Loop.Out < FlyLine.Least + 0.1f, 20); angler.Reel = false; Play(1); Step($"wound in; corner: {Corner()}");
        angler.Tie((int)Hatches.Now(Save.Clock(), 0)); // the wheel itself is tried by InputPlay's "hatch"
        Play(1); Step($"corner: {Corner()}"); Shot("3-changed"); Throw(); Play(4); Step($"with the right fly; corner: {Corner()}");
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// Whether the swarm the corner speaks of is seen from where one is led with the fly: two seconds after coming there, and by night with the lantern. Tools/unity.sh WalkCheck.SwarmDusk "WALKED"; SwarmNight.
    public static void SwarmDusk() => Swarms(18.5f);
    public static void SwarmNight() => Swarms(20.7f, Insect.Mayfly);
    public static void SwarmLate() => Swarms(20.7f);
    static void Swarms(float hour, Insect which = Insect.Midge)
    {
        (W, H) = (2560, 1440);
        Begin(hour); Known(); Keep("rod", "slept", "bait");
        Save.Clock = () => Day.Clock; Wildlife.Hour = () => Day.Hour; life = Object.FindAnyObjectByType<Wildlife>(); life.Begin(); hours = 24 + hour;
        while (Hatches.Now(hours, Weather.At(hours).Rain) != which) hours += 24;
        typeof(Angler).GetField("life", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(angler, life);
        TakeRod(1); Play(8);
        var midges = life.Get<Midges>();
        void Where(string what)
        {
            var middle = (Vector3[])Of(midges, "middle"); var shown = (float[])Of(midges, "shown"); var drowned = (bool[])Of(midges, "drowned");
            for (int i = 0; i < 3; i++) Debug.Log($"WALK swarm {what} {i}: {(shown[i] > 0 ? $"{Vector3.ProjectOnPlane(middle[i] - player.transform.position, Vector3.up).magnitude:0.0} m off at {cam.WorldToViewportPoint(middle[i] + Vector3.up * 0.8f)}, shown {shown[i]:0.00}, drowned {drowned[i]}" : "none")}; in sight {Midges.InSight}");
        }
        int n = 0;
        foreach (var (stand, lands) in guide.Posts)
        {
            Stand(stand, lands); Soon(99); Play(2); Where($"post {n}, 2 s"); Play(3); Where($"post {n}, 5 s"); Step($"hatch {Hatches.Now(Save.Clock(), 0)} at {Day.Hour:0.0}, corner {told}");
            if (n < 2) Shot($"{n}-there");
            n++;
        }
        Close();
    }

    /// The guide off at 20:42 with mayflies: what the world itself shows at the brook's three places and at the lake, and how high the skyline stands. Tools/unity.sh WalkCheck.SwarmBare "WALKED".
    public static void SwarmBare() => Bare(Insect.Mayfly);
    public static void SwarmBareMidge() => Bare(Insect.Midge);
    static void Bare(Insect which)
    {
        (W, H) = (2560, 1440);
        const float hour = 20.7f;
        Begin(hour); Known(); Keep("rod", "slept", "bait");
        Save.Clock = () => Day.Clock; Wildlife.Hour = () => Day.Hour; life = Object.FindAnyObjectByType<Wildlife>(); life.Begin(); hours = 24 + hour; while (Hatches.Now(hours, Weather.At(hours).Rain) != which) hours += 24;
        TakeRod(1); Play(8);
        var places = guide.Posts.ToList(); int n = 0;
        void See(string what)
        {
            Play(5); var midges = life.Get<Midges>(); var middle = (Vector3[])Of(midges, "middle"); var eye = cam.transform.position;
            Debug.Log($"WALK bare {what}: " + string.Join("; ", middle.Select(m => $"{Vector3.ProjectOnPlane(m - eye, Vector3.up).magnitude:0.0} m off, {m.y - Wildlife.Still(m):0.0}/{m.y - eye.y:0.0} over water/eye at {cam.WorldToViewportPoint(m)}")));
            string sky = ""; for (int a = -60; a <= 60; a += 10) { int up = 0; while (up < 70 && Physics.Raycast(eye, Quaternion.Euler(-up, cam.transform.eulerAngles.y + a, 0) * Vector3.forward, 6000)) up++; sky += $" {a}:{up}"; }
            Debug.Log($"WALK skyline {what}, degrees aside:up {sky}");
            Settings.Now.guide = 0; Shot($"{n}-{what}"); Settings.Now.guide = 2; n++;
        }
        foreach (var (stand, lands) in places) { Stand(stand, lands); Soon(99); See("brook"); }
        Shore(); See("lake");
        Close();
    }
    /// Eight moments of the mayflies 0.1 s apart from the brook's first place, cut out of small pictures side by side. Tools/unity.sh WalkCheck.SwarmStrip "WALKED".
    public static void SwarmStrip()
    {
        (W, H) = (1280, 720); const float hour = 20.7f;
        Begin(hour); Known(); Keep("rod", "slept", "bait");
        Save.Clock = () => Day.Clock; Wildlife.Hour = () => Day.Hour; life = Object.FindAnyObjectByType<Wildlife>(); life.Begin(); hours = 24 + hour; while (Hatches.Now(hours, Weather.At(hours).Rain) != Insect.Mayfly) hours += 24;
        TakeRod(1); Play(8); var (stand, lands) = guide.Posts[0]; Stand(stand, lands); Play(5);
        var swarm = ((Vector3[])Of(life.Get<Midges>(), "middle"))[0]; var away = Vector3.ProjectOnPlane(stand - swarm, Vector3.up).normalized;
        player.transform.position = swarm + away * 4.5f + Vector3.up * 0.1f; Look(swarm + Vector3.up * 1.1f); Settings.Now.guide = 0; angler.enabled = false;
        foreach (var r in player.GetComponentsInChildren<Renderer>()) r.enabled = false;
        var strip = new Texture2D(8 * 300, 560, TextureFormat.RGB24, false); var path = new System.Collections.Generic.List<Vector2>();
        void Dot(int left, Vector2 p, int r) { for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++) if (x * x + y * y <= r * r && p.x + x is >= 0 and < 298 && p.y + y is >= 0 and < 560) strip.SetPixel(left + (int)p.x + x, (int)p.y + y, Color.red); }
        Shader.SetGlobalFloat("_SwarmMark", 0);
        int marked = -1; Color[] last = null;
        for (int m = 0; m < 12 && marked < 0; m++) // one near the middle of the picture
        {
            Shader.SetGlobalFloat("_SwarmMark", m + 1); if (Red() is { } p && p.x is > 90 and < 208 && p.y is > 180 and < 380) marked = m;
        }
        Vector2? Red()
        {
            Shot("s"); var one = new Texture2D(2, 2); one.LoadImage(File.ReadAllBytes($"{folder}/s.jpg")); var all = one.GetPixels((W - 298) / 2, 80, 298, 560); Object.DestroyImmediate(one);
            var sum = Vector2.zero; int many = 0;
            for (int i = 0; i < all.Length; i++) if (all[i].r > 0.35f && all[i].r > 2.2f * all[i].g && all[i].r > 2.2f * all[i].b) { sum += new Vector2(i % 298, i / 298); many++; }
            last = all; return many > 0 ? sum / many : null;
        }
        for (int i = 0; i < 8; i++)
        {
            var at = Red(); strip.SetPixels(i * 300, 0, 298, 560, last);
            if (at is { } p) { path.Add(p); Debug.Log($"WALK insect {marked} at {i * 0.1f:0.0} s: {p.x:0}, {p.y:0}"); }
            foreach (var was in path) Dot(i * 300, was, 1);
            if (at is { } now) Dot(i * 300, now, 4);
            life.Tick(0.1f);
        }
        Shader.SetGlobalFloat("_SwarmMark", 0); foreach (var r in player.GetComponentsInChildren<Renderer>()) r.enabled = true;
        File.WriteAllBytes($"{folder}/strip.jpg", strip.EncodeToJPG(92)); Settings.Now.guide = 2;
        Close();
    }

    /// The word of the new rod, still waiting when a throw begins: unsaid, and the Q in it told later, once. No pictures. Tools/unity.sh WalkCheck.RodWord "WALKED".
    public static void RodWord()
    {
        Begin(9); foreach (var key in new[] { "cast", "cast lure", "float", "hooked", "release", "notebook", "walk", "bait", "woke", "fed", "look round", "run", "map" }) Hint.First(key); Keep("rod", "slept", "bait");
        Hint.Explain("시험: 앞의 말이 오래 서 있어서 뒤의 말이 기다린다. 앞의 말이 오래 서 있어서 뒤의 말이 기다린다");
        var rods = player.GetComponent<Rods>(); var rest = rods.resting[2]; Stand(rest.transform.position + Vector3.right * 1.3f, rest.transform.position); rods.Use(rest.GetComponent<CampSpot>());
        Must(Until(() => Hint.Told("rods"), 5), "the word waits its turn"); Until(() => angler.Idle, 5);
        var (stand, lands) = guide.Posts[0]; Stand(stand, lands); angler.Hold = true; Play(0.3f); Must(!Hint.Told("rods"), "a throw begins: unsaid and owed");
        angler.Hold = false; Play(6); Must(!Hint.Told("rods"), "not while the line is out");
        angler.Reel = true; Until(() => angler.Sim.LineLength < 1.15f, 60); angler.Reel = false; Must(Until(() => line.Contains("등에 메고"), 60), $"told at a quiet moment: \"{line}\"");
        Play(20); Must(Hint.Told("rods") && !line.Contains("등에 메고"), "and only once"); Close();
    }

    /// The float every tenth of a second from the bite on, and when "지금!" comes; how it goes with other fish in numbers. Tools/unity.sh WalkCheck.FloatNow "WALKED".
    public static void FloatNow()
    {
        (W, H) = (2560, 1440);
        Begin(9); Known(); Keep("rod", "slept"); Shore();
        foreach (var name in new[] { "무지개송어", "붕어", "메기", "잉어", "배스" })
        {
            if (Species.Of(name) is not { } who) continue;
            angler.TakeUp(Tackle.Lure, true); angler.TakeUp(Tackle.Float, true); Play(1); Cast(); Play(3); Soon(99);
            angler.Meet(who, 0.8f, 14, angler.Sim.HookPosition + new Vector3(2, -0.5f, 2));
            float Off() => (angler.Sim.FloatPosition.y - Wildlife.Still(angler.Sim.FloatPosition)) * 100;
            float before = Off();
            if (!Until(() => { if (angler.Sim.Fish != FishState.Taking) before = Off(); return angler.Sim.Fish == FishState.Taking; }, 60)) continue;
            var log = new System.Text.StringBuilder(); var from = angler.Sim.FloatPosition;
            for (int i = 0; i < 14 && angler.Sim.Fish == FishState.Taking; i++)
            {
                log.Append($" {Off():0}/{Vector3.ProjectOnPlane(angler.Sim.FloatPosition - from, Vector3.up).magnitude * 100:0}/{angler.Sim.Raised:0.0}");
                if (name == "무지개송어" && i is > 0 and < 5) Shot($"now-{i}");
                Play(0.099f);
            }
            Debug.Log($"WALK float {name}: cm over the water / cm aside / raised, every 0.1 s from the bite, before it {before:0}:{log}");
            Until(() => angler.Sim.Fish == FishState.None, 10);
        }
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// The marks at the rod's tip in a fight, float and lure rod: the fish ahead, to the left and right of where one looks, and crossing. Tools/unity.sh WalkCheck.FightMarksFloat "WALKED"; Lure.
    public static void FightMarksFloat() => FightMarks(Tackle.Float);
    public static void FightMarksLure() => FightMarks(Tackle.Lure);
    static void FightMarks(Tackle way)
    {
        (W, H) = (2560, 1440);
        Begin(9); Known(); Keep("rod", "slept"); if (way == Tackle.Lure) TakeRod(2); Shore();
        const BindingFlags inside = BindingFlags.NonPublic | BindingFlags.Instance;
        void Put(string field, object value) => typeof(FishingSim).GetField(field, inside).SetValue(angler.Sim, value);
        Cast(); Soon(99); Play(2);
        var who = Species.Of("무지개송어"); var sim = angler.Sim;
        Must(sim.SendFish(sim.HookPosition + new Vector3(0.3f, -0.3f, 0.3f), 1.2f, 16, who.nature), "a fish is there"); typeof(Angler).GetMethod("Be", inside).Invoke(angler, new object[] { who, 1.2f });
        typeof(FishingSim).GetProperty("Fish").SetValue(sim, FishState.Taking); Put("timer", 3f); Play(0.4f); if (way == Tackle.Float) Press(); if (sim.Fish == FishState.Taking) sim.Strike();
        void Run(string name, float aside, bool across)
        {
            var off = Vector3.ProjectOnPlane(sim.FishPosition - player.transform.position, Vector3.up).normalized;
            Look(player.transform.position + Quaternion.Euler(0, -aside, 0) * off * 14); walker.Pitch = 4;
            for (float t = 0; t < 1.6f && sim.Fish == FishState.Hooked; t += 0.1f)
            {
                off = Vector3.ProjectOnPlane(sim.FishPosition - player.transform.position, Vector3.up).normalized;
                var to = across ? Vector3.Cross(Vector3.up, off) : off * 0.5f; Put("wanted", to.normalized); Put("heading", to.normalized); Put("running", across || t > 0.8f); Put("timer", 1f); Put("leaping", 0f);
                angler.Reel = !across && t <= 0.8f; Play(0.099f);
            }
            var points = sim.Line; Debug.Log($"WALK fight {way} {name}: {sim.Fish}, tip at {cam.WorldToViewportPoint(points[0])}, fish at {cam.WorldToViewportPoint(sim.FishPosition)} {off.magnitude:0.0}, asks {Asked}, line {sim.LineLength:0.0} m, pull {sim.Tension:0.0}");
            Shot(name);
        }
        Run("1-ahead", 0, false); Run("2-right", 35, false); Run("3-left", -35, false); Run("4-crosses", 0, true);
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// How long the fly drifts at each pool before the line draws it. No pictures. Tools/unity.sh WalkCheck.FlyDrift "WALKED".
    public static void FlyDrift()
    {
        Begin(9); Known(); Keep("rod", "slept", "bait"); TakeRod(1);
        float all = 0;
        Brook.Node At(Vector3 p) => Brook.Down.OrderBy(k => (k.at - new Vector2(p.x, p.z)).sqrMagnitude).First();
        foreach (var (stand, lands) in guide.Posts)
        {
            float sum = 0;
            for (int i = 0; i < 3; i++)
            {
                angler.TakeUp(Tackle.Lure, true); angler.TakeUp(Tackle.Fly, true); Stand(stand, lands); Play(1); guide.Think(); Look(guide.Mark("던질 곳").Value); Soon(99);
                angler.Hold = true; Play(2.1f); angler.Hold = false; Play(0.1f); Until(() => !angler.Loop.Casting, 8); Play(0.3f);
                for (float t = 0, off = 0; t < 30 && off < 1; t += Dt) { bool good = angler.LineOut && angler.Dragging < 0.35f; if (good) sum += Dt; off = good ? 0 : off + Dt; Play(Dt * 0.5f); }
            }
            all += sum / 3;
            var (a, b) = (At(lands), At(stand));
            Debug.Log($"WALK drift ring {a.s:0} m, feet {b.s:0} m from the fall, throw {new Vector2(lands.x - stand.x, lands.z - stand.z).magnitude:0.0} m: drifts {sum / 3:0.0} s; quickest under the line {Brook.Down.Where(k => k.s >= a.s && k.s <= b.s).Max(k => k.speed):0.00}, in the ring {a.speed:0.00}");
        }
        Debug.Log($"WALK drift all: {all / guide.Posts.Count:0.0} s over {guide.Posts.Count}");
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// How often the first casts hang at each pool one is led to: four with the lure into the ring, wound in and twitched as told. No pictures. Tools/unity.sh WalkCheck.PostHang "WALKED".
    public static void PostHang()
    {
        Begin(9); Known(); Keep("rod", "slept"); TakeRod(2);
        foreach (var (stand, lands) in guide.Posts)
        {
            int hung = 0, wet = 0;
            for (int i = 0; i < 4; i++)
            {
                angler.TakeUp(Tackle.Float, true); angler.TakeUp(Tackle.Lure, true); Stand(stand, lands); Play(1); Soon(99);
                angler.Hold = true; Until(() => angler.Lands is { } at && new Vector2(at.x - lands.x, at.z - lands.z).magnitude < 0.8f, 2); angler.Hold = false;
                if (Until(() => angler.InWater, 4)) wet++;
                for (float t = 0; t < 25 && angler.Sim.LineLength > 1.5f && !angler.Sim.Stuck; t += Dt) { angler.Reel = true; angler.Hold = t % 0.8f < 0.1f; Play(Dt * 0.5f); }
                if (angler.Sim.Stuck) hung++;
                angler.Reel = angler.Hold = false;
            }
            Debug.Log($"WALK hang {Brook.Down.OrderBy(k => (k.at - new Vector2(lands.x, lands.z)).sqrMagnitude).First().s:0} m from the fall: {wet} of 4 in the water, {hung} hung");
        }
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// The same at a pool far down the brook and at one in the middle, with the pad. Tools/unity.sh WalkCheck.PostMore "WALKED"
    public static void PostMore()
    {
        (W, H) = (2560, 1440);
        Begin(9); ByPad(true); Known(); Keep("rod", "slept"); TakeRod(2);
        float S((Vector3 stand, Vector3 lands) p) => Brook.Down.OrderBy(k => (k.at - new Vector2(p.lands.x, p.lands.z)).sqrMagnitude).First().s;
        foreach (float s in new[] { 400f, 270f })
        {
            var (stand, lands) = guide.Posts.OrderBy(p => Mathf.Abs(S(p) - s)).First();
            Stand(stand + Quaternion.Euler(0, 25, 0) * Vector3.ProjectOnPlane(stand - lands, Vector3.up).normalized * 6, lands); Play(3); Shot($"{s:0}-coming");
            Stand(stand, lands); Play(3); Shot($"{s:0}-there");
        }
        ByPad(false);
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    static void Posted(float hour, int rod)
    {
        (W, H) = (2560, 1440);
        Begin(hour);
        Known(); Keep("rod", "slept"); TakeRod(rod); // the fly has places of its own
        var took = System.Diagnostics.Stopwatch.StartNew(); var all = guide.Posts; Debug.Log($"WALK {all.Count} posts found in {took.Elapsed.TotalMilliseconds:0.0} ms");
        foreach (var (s, l) in all)
        {
            float deep = Brook.Level(l) + Brook.Dip(l) - ground.SampleHeight(l) - ground.transform.position.y;
            Debug.Log($"WALK post {s.x:0.0} {s.z:0.0}, {Brook.Down.OrderBy(k => (k.at - new Vector2(l.x, l.z)).sqrMagnitude).First().s:0} m from the fall, throws {new Vector2(l.x - s.x, l.z - s.z).magnitude:0.0} m, {s.y - l.y:0.00} m over the water, {deep:0.00} m deep");
            Must(Species.Bites(new Spot { waters = Waters.Stream, depth = deep, hour = Day.Hour, clock = Save.Clock() }), "something bites in the ring");
        }
        var (stand, lands) = all.OrderBy(p => (p.stand - player.transform.position).sqrMagnitude).First(); // the one whoever comes from the camp is led to
        var back = Quaternion.Euler(0, 25, 0) * Vector3.ProjectOnPlane(stand - lands, Vector3.up).normalized;
        Stand(stand + back * 6, lands); if (hour > 20) Lamp(); Play(3); if (rod != 1) Shot("1-coming"); else { angler.Hold = true; Play(1.6f); Shot("1-thrown-from-elsewhere"); angler.Hold = false; Play(6); }
        Stand(stand, lands); if (hour > 20) Lamp(); Play(3); if (rod == 1) Shot("2-there"); else { Hint.Say("시험: 앞의 말"); Play(1); angler.Hold = true; Until(() => { guide.Aim(); return angler.Lands != null; }, 2); Play(0.35f); guide.Aim(); Shot("2-pressed"); angler.Hold = false; Play(3); angler.TakeUp(Tackle.Float, true); angler.TakeUp((Tackle)rod, true); Play(2); }
        if (rod == 1)
        {
            Soon(99); Look(guide.Mark("던질 곳").Value); angler.Hold = true; Until(() => Beat == Stroke.Act.Loose, 4); Play(0.3f); Shot("3-behind"); angler.Hold = false; Down(); var fly = angler.Loop.Fly; Step($"the fly {new Vector2(fly.x - lands.x, fly.z - lands.z).magnitude:0.0} m from the middle of the ring"); Shot("4-down");
            Debug.Log($"WALKED {Path.GetFullPath(folder)}"); return; }
        angler.Hold = true; Must(Until(() => { guide.Aim(); return angler.Lands is { } at && new Vector2(at.x - lands.x, at.z - lands.z).magnitude < 0.6f; }, 2), "the throw's ring comes into it"); Shot("3-now"); angler.Hold = false;
        Play(3); Shot("4-thrown"); Step($"lies {new Vector2(angler.Sim.FloatPosition.x - lands.x, angler.Sim.FloatPosition.z - lands.z).magnitude:0.0} m from the middle of the ring");
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// A lure and a float dropped on boulders of the pool: do they lie, slide or sink in, and do they come in again. Then a lure that hangs: shaken, pulled from another side, hauled until the line parts. Tools/unity.sh WalkCheck.Hung "WALKED".
    public static void Hung()
    {
        Begin(18.4f);
        Known(); Keep("rod");
        var (_, from, to) = Pool()[1];
        void Out(Tackle way)
        {
            angler.TakeUp(way == Tackle.Lure ? Tackle.Float : Tackle.Lure, true); angler.TakeUp(way, true);
            Stand(from, to); Play(1); Soon(99);
            angler.Hold = true; Play(0.2f); angler.Hold = false;
        }
        void Close(string name)
        {
            var at = angler.Sim.FloatPosition;
            var (stood, turned) = (cam.transform.position, cam.transform.rotation);
            cam.transform.position = at + (stood - at).normalized * 0.6f + Vector3.up * 0.3f; cam.transform.LookAt(at);
            Shot(name); cam.transform.SetPositionAndRotation(stood, turned);
        }
        string Under() { var at = angler.Sim.FloatPosition; return Physics.Raycast(at + Vector3.up * 0.6f, Vector3.down, out var h, 3, ~(1 << Bather.Water), QueryTriggerInteraction.Ignore) ? $"{(at.y - h.point.y) * 100:0} cm over {h.collider.name}" : "over nothing"; }
        void Set(string field, object value) => typeof(Angler).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(angler, value);
        var found = new System.Collections.Generic.Dictionary<string, Vector3>();
        for (float x = -9; x <= 9; x += 0.15f)
            for (float z = -9; z <= 9; z += 0.15f)
            {
                var p = to + new Vector3(x, 0, z);
                if ((p - from).magnitude is < 3 or > 9 || !Physics.Raycast(p + Vector3.up * 3, Vector3.down, out var h, 6, ~(1 << Bather.Water), QueryTriggerInteraction.Ignore) || h.collider.name != "rock stones") continue;
                float over = h.point.y - to.y;
                string kind = over > 0.1f ? h.normal.y > 0.93f ? "dry and flat" : h.normal.y is > 0.4f and < 0.65f ? "dry and steep" : null : over < -0.12f && h.normal.y > 0.9f ? "under water" : null;
                if (kind != null) found.TryAdd(kind, h.point);
            }
        foreach (var (kind, at) in found)
            foreach (var way in new[] { Tackle.Lure, Tackle.Float })
            {
                Out(way); Play(0.4f);
                angler.Sim.Carry(at + Vector3.up, (Vector3)Of(angler, "tip"), to.y);
                Set("rigAt", at + Vector3.up); // or it is stopped by what stands between
                string path = "";
                for (int i = 0; i < 8; i++) { Play(0.5f); path += $" {(angler.Sim.FloatPosition - at).magnitude * 100:0}/{Under()}"; }
                Debug.Log($"WALK every half second, cm from there:{path}");
                string lies = $"{Under()}, {(angler.Sim.FloatPosition - at).magnitude:0.00} m from where it fell, {(Is("splashed") ? "wet" : "dry")}, says '{line}'";
                if (way == Tackle.Lure && kind != "dry and steep") Close("h-" + kind.Replace(' ', '-'));
                float began = clock;
                angler.Reel = true; Until(() => !Is("thrown") || angler.Sim.Stuck, 40); angler.Reel = false;
                Debug.Log($"WALK boulder {kind} ({at.y - to.y:0.00} m), {way}: {lies}; wound {clock - began:0.0} s to {angler.Sim.LineLength:0.00} m{(angler.Sim.Stuck ? ", STUCK" : "")}{(Is("thrown") ? ", STILL OUT" : "")}");
                angler.Sim.Stuck = false;
            }
        Vector3 Way() => Vector3.ProjectOnPlane((Vector3)Of(angler, "tip") - angler.Sim.FloatPosition, Vector3.up);
        void Hang(int on)
        {
            Out(Tackle.Lure); Until(() => Is("splashed"), 4); Play(1);
            Set("hold", Enum.ToObject(typeof(Angler).GetNestedType("Grab", BindingFlags.NonPublic), on)); Set("warned", false); Set("shakes", 0); Set("caughtWay", Way());
            angler.Sim.Stuck = true; Play(1);
        }
        foreach (int on in new[] { 2, 2, 2, 2, 0, 0, 0 })
        {
            Hang(on);
            float began = clock; int clicks = 0;
            while (angler.Sim.Stuck && clicks < 40) { angler.Hold = true; Play(0.1f); angler.Hold = false; Play(0.5f); clicks++; }
            Debug.Log($"WALK hangs on {(on == 0 ? "wood" : "stone")}: shaken loose after {clicks} clicks, {clock - began:0.0} s");
        }
        for (int i = 0; i < 6; i++) // the seventh in vain, which one in five comes free at
        {
            Hang(0); Set("shakes", 6);
            Press(); Play(1);
            if (!angler.Sim.Stuck) continue;
            Debug.Log($"WALK after the seventh in vain it says '{line}'"); Play(9); Debug.Log($"WALK and ten seconds later '{line}'");
            angler.Sim.Stuck = false;
            break;
        }
        foreach (int on in new[] { 2, 0 })
        {
            Hang(on);
            Vector3 hook = angler.Sim.FloatPosition, first = player.transform.position - hook;
            float began = clock; int turned = 0;
            for (; turned <= 120 && angler.Sim.Stuck; turned += 10) { Stand(hook + Quaternion.Euler(0, turned, 0) * first, hook); Play(1); angler.Reel = true; Until(() => !angler.Sim.Stuck || angler.Sim.Tension > 6, 5); angler.Reel = false; Play(0.2f); }
            Debug.Log($"WALK hangs on {(on == 0 ? "wood" : "stone")}: pulled out from {turned - 10} degrees round, stuck {angler.Sim.Stuck}, broken {angler.Sim.LineBroken}, says '{line}'");
        }
        Hang(2);
        {
            float began = clock;
            angler.Reel = true; Until(() => angler.Sim.LineBroken, 30); angler.Reel = false;
            Debug.Log($"WALK hauled: line {(angler.Sim.LineBroken ? "parted" : "HOLDS")} after {clock - began:0.0} s");
            Play(1); Debug.Log($"WALK then it says '{line}'"); Play(8); Press(); Play(1);
            Debug.Log($"WALK and a click says '{line}'; the way there {(guide.Where(Goals.Rest) is { } rest ? $"{(rest - player.transform.position).magnitude:0} m" : "NONE")}");
        }
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// The lure lost three times: twice another comes out of the pocket and is knotted on where one stands, then the pocket is empty and the camp's rest fills it. Tools/unity.sh WalkCheck.Spares "WALKED".
    public static void Spares()
    {
        (W, H) = (2560, 1440); Begin(16); Known(); Keep("rod");
        var (_, from, to) = Pool()[1];
        angler.TakeUp(Tackle.Lure, true, true);
        Stand(from, to); Play(1); Soon(99);
        for (int left = Angler.Pocket; left >= 0; left--)
        {
            bool wooden = left == Angler.Pocket; // a spoon after it
            if (left == 1) angler.TakeUp(Tackle.Lure, true, wooden);
            Must(!angler.Bare && angler.Spares == left, $"a lure on the line, {angler.Spares} in the pocket");
            angler.Hold = true; Play(0.2f); angler.Hold = false; Play(2);
            angler.Sim.Break(); Play(0.6f);
            Must(angler.Bare, $"lost; it says '{line}'");
            if (left == Angler.Pocket) Shot("s-lost");
            wheel = 1; Play(0.1f); // at once, before the rod is ready again
            float began = clock;
            if (left == 0) { Play(4); Must(angler.Bare && ((Goals.Goal)Of(guide, "goal")).where == Goals.Rest, $"nothing left: '{line}'"); break; }
            var knot = player.GetComponent<Knotting>();
            Must(Until(() => knot.Busy, 5), $"the knot begun after {clock - began:0.0} s");
            foreach (var (at, name) in wooden ? new[] { (2.35f, "s-winds"), (4.24f, "s-tight") } : new[] { (2.9f, "s-spoon") }) { Until(() => (float)Of(knot, "t") > at, 5); Shot(name); }
            Must(Until(() => !angler.Bare, 8), $"tied on after {clock - began:0.0} s; it says '{line}'"); Play(1.5f);
            Must(angler.Idle && angler.Wooden == wooden, "ready to throw, the kind that was lost");
        }
        var rods = player.GetComponent<Rods>();
        var rest = GameObject.Find("Rod rest").transform;
        Stand(rest.position - rest.forward * 1.2f + rest.right * -0.4f, rods.lures[1].transform.position); Play(1);
        Debug.Log($"WALK at the rest '{line}'");
        Play(0.1f, true); Play(2);
        Must(!angler.Bare && angler.Spares == Angler.Pocket, $"a lure from the rest, {angler.Spares} in the pocket");
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    static void Must(bool so, string what) => Debug.Log($"WALK {(so ? "OK" : "WRONG")}: {what}");

    /// The lure thrown a few steps over the brook's first pool, every 0.1 s from the eye, from the release on: small pictures d-00 to d-11. Tools/unity.sh WalkCheck.Drops "WALKED".
    public static void Drops()
    {
        Begin(17);
        Known(); Keep("rod");
        var (_, from, to) = Pool()[0];
        angler.TakeUp(Tackle.Lure, true); Stand(from, to); Play(2); Soon(99);
        angler.Hold = true; Play(0.2f); angler.Hold = false;
        (W, H) = (960, 540);
        for (int i = 0; i < 12; i++) { Shot($"d-{i:00}"); Debug.Log($"WALK drop {i * 0.1f:0.0} s: line {angler.Sim.LineLength:0.0} m, float at {angler.Sim.FloatPosition}, over the water {angler.Sim.FloatPosition.y - WaterLevel.Still(angler.Sim.FloatPosition):0.00} m, splashed {Is("splashed")}"); Play(0.1f); }
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// Lure and float thrown at the brook's first pool with a tap of 0.2 and of 0.3 s, from its lower end and from the stones beside it: where they come down, whether they hang and after how long, what is said, and can they be thrown
    /// again. Then the lure twelve times more, wound in at once as the words say, and one left lying on the bed. Tools/unity.sh WalkCheck.Stones "WALKED".
    public static void Stones()
    {
        Begin(18.4f);
        Known(); Keep("rod");
        var places = Pool();
        (bool wet, bool caught) Throw(string where, Vector3 from, Vector3 to, Tackle way, float off, float tap, bool atOnce)
        {
            angler.TakeUp(way == Tackle.Lure ? Tackle.Float : Tackle.Lure, true); angler.TakeUp(way, true); // a fresh rig
            Stand(from, to); Play(1); Soon(99);
            player.transform.Rotate(0, off, 0);
            angler.Hold = true; Play(tap); angler.Hold = false;
            bool down = Until(() => Is("splashed") || Is("cameDown"), 6), wet = Is("splashed");
            float began = clock, far = angler.Sim.LineLength, hung = -1;
            if (!atOnce) Play(0.3f);
            string says = "";
            int shaken = 0;
            for (; shaken < 25; shaken++)
            {
                angler.Reel = true; Until(() => angler.Sim.Stuck || angler.Sim.LineBroken || !Is("thrown"), 40); angler.Reel = false;
                if (!angler.Sim.Stuck || angler.Sim.LineBroken) break;
                if (hung < 0) hung = clock - began;
                Play(shaken == 0 ? 2 : 0.5f); if (says == "") says = line;
                angler.Hold = true; Play(0.1f); angler.Hold = false; Play(0.4f); // as it says: flicked
            }
            float near = angler.Sim.LineLength, took = clock - began;
            bool broken = angler.Sim.LineBroken;
            Play(0.6f); string then = line;
            angler.Hold = true; Play(0.5f); angler.Hold = false; Play(1.5f);
            Debug.Log($"WALK {where}, {way} {off,3:0} deg, {tap:0.0} s: {(!down ? "NOWHERE" : wet ? "water" : "stone or bank")} {far:0.0} m; {(hung < 0 ? "not caught" : $"CAUGHT after {hung:0.0} s, says '{says}', flicked {shaken} times")}; in after {took:0.0} s at {near:0.00} m{(broken ? ", LINE BROKEN" : "")}, says '{then}'; again {(Is("thrown") && !broken && near < 1.2f ? "yes" : "NO")}");
            return (wet, hung >= 0);
        }
        foreach (var (where, from, to) in places)
            foreach (var way in new[] { Tackle.Lure, Tackle.Float })
                foreach (float tap in new[] { 0.2f, 0.3f })
                    foreach (float off in new[] { 0f, -12, 12 }) Throw(where, from, to, way, off, tap, false);
        int threw = 0, caught = 0;
        for (int i = 0; i < 24 && threw < 12; i++)
        {
            var (where, from, to) = places[i % 2];
            var (wet, held) = Throw(where + " at once", from, to, Tackle.Lure, i % 5 * 3 - 6, 0.2f, true);
            if (wet) { threw++; if (held) caught++; }
        }
        Debug.Log($"WALK wound in at once: {caught} of {threw} caught");
        // Left to lie: on the bed one sees?
        foreach (var (where, from, to) in places)
        {
            angler.TakeUp(Tackle.Float, true); angler.TakeUp(Tackle.Lure, true); Stand(from, to); Play(1); Soon(99);
            angler.Hold = true; Play(0.2f); angler.Hold = false;
            Until(() => Is("splashed"), 4); Play(4);
            var at = angler.Sim.FloatPosition;
            var under = Physics.RaycastAll(at + Vector3.up * 0.6f, Vector3.down, 2).Where(h => h.collider is not CharacterController).OrderByDescending(h => h.point.y).Select(h => $"{h.collider.name} {(at.y - h.point.y) * 100:0} cm under it");
            Debug.Log($"WALK {where}: lies {(Is("splashed") ? "in water" : "dry")}, {string.Join(", ", under)}");
            var (stood, turned) = (cam.transform.position, cam.transform.rotation);
            cam.transform.position = at + (stood - at).normalized * 0.7f + Vector3.up * 0.35f; cam.transform.LookAt(at);
            Shot("s-" + where.Replace(' ', '-')); cam.transform.SetPositionAndRotation(stood, turned);
        }
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// The words that had not been seen in the game: the net, the last metres, the hearth and the meal without the guide, a hand on bare rock. Tools/unity.sh WalkCheck.UnseenWords "WALKED".
    public static void Unseen()
    {
        (W, H) = (2560, 1440);
        Begin(Day.Start);
        foreach (var (kg, name) in new[] { (2.2f, "u1-net"), (0.7f, "u2-near") })
        {
            Shore();
            if (kg > 1) // in to the knees, as deep as the net asks for
            {
                Vector3 from = player.transform.position, way = player.transform.forward;
                for (float d = 0; d < 9; d += 0.25f) if (ground.SampleHeight(from + way * d) + ground.transform.position.y < -0.35f) { Stand(from + way * d, from + way * 30); break; }
                Play(2);
            }
            Cast(); Play(3);
            angler.Meet(Species.Of("무지개송어"), kg, 10 * kg, angler.Sim.HookPosition + new Vector3(2, -0.5f, 2));
            if (!Until(() => angler.Sim.Fish == FishState.Taking, 60)) continue;
            Play(0.35f); Press(); Play(1);
            if (ByTheWords(() => (kg > 1 ? angler.Nets : Asked == Bout.Act.Lift) || angler.Sim.Fish != FishState.Hooked, 200)) { Play(0.6f); Shot(name); }
            Land();
        }
        Settings.Now.guide = 0; // in memory only
        Vector3 fire = camper.fire.transform.position, pile = camper.woodpile.position;
        Stand(fire + (pile - fire).normalized * 3.5f, fire + Vector3.up * 0.2f);
        Until(() => Reads("물고기를 구우려면"), 40); Shot("u3-hearth");
        Stand(pile + (fire - pile).normalized * 1.3f, pile + Vector3.up * 0.2f); Play(1.5f); Play(1, true); Play(1);
        Stand(fire + (pile - fire).normalized * 1.5f, fire + Vector3.up * 0.2f); Play(1); Play(2.5f, true); Play(12, true); Play(2, true);
        for (int i = 0; i < 4; i++) { Play(30); Play(1.45f, turn: true); }
        Look(fire + new Vector3(-6, 1.2f, -1)); Play(0.6f); Play(8, true);
        Until(() => Reads("배를 채웠다"), 30); Shot("u4-fed");
        Settings.Now.guide = 2;
        Bare();
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// The first five minutes at the brook with a rod one has never held, by one who knows the float alone: cast as the float is cast, then as the words say and a little late, then nothing done until it is asked for. Bare: the guide switched off.
    /// Tools/unity.sh WalkCheck.NewFly "WALKED"; NewFlyBare, NewLure, NewLureBare.
    public static void NewFly() => New(Tackle.Fly, 2);
    /// The same at half past six, when the water mirrors a bright sky.
    public static void NewFlyEve() => New(Tackle.Fly, 2, 18.5f);
    public static void NewFlyBare() => New(Tackle.Fly, 0);
    public static void NewFlyEveBare() => New(Tackle.Fly, 0, 18.5f);
    /// The evening's, played with the pad: every word with the pad's signs.
    public static void NewFlyPad() { pads = true; New(Tackle.Fly, 2, 18.5f); }
    static bool pads;
    public static void NewLure() => New(Tackle.Lure, 2);
    /// The first minutes with each rod as a row of pictures to be shown to somebody who has never seen the game (Film), four to a run. Tools/unity.sh WalkCheck.FilmFloat0 "WALKED", then 1, 2 and so on; FilmLure0, FilmFly0.
    public static void FilmFloat0() => FilmFloat(0);
    public static void FilmFloat1() => FilmFloat(1);
    public static void FilmFloat2() => FilmFloat(2);
    public static void FilmFloat3() => FilmFloat(3);
    public static void FilmFloat4() => FilmFloat(4);
    public static void FilmLure0() { film = 0; New(Tackle.Lure, 2); }
    public static void FilmLure1() { film = 1; New(Tackle.Lure, 2); }
    public static void FilmLure2() { film = 2; New(Tackle.Lure, 2); }
    public static void FilmLure3() { film = 3; New(Tackle.Lure, 2); }
    public static void FilmFly0() { film = 0; New(Tackle.Fly, 2); }
    public static void FilmFly1() { film = 1; New(Tackle.Fly, 2); }
    public static void FilmFly2() { film = 2; New(Tackle.Fly, 2); }
    public static void FilmLure4() { film = 4; New(Tackle.Lure, 2); }
    public static void FilmFly4() { film = 4; New(Tackle.Fly, 2); }
    public static void FilmFly3() { film = 3; New(Tackle.Fly, 2); }
    /// The same, but only of the words that were changed after the first reading (2026-12-25).
    public static void FilmFloatNew0() { only = floatNew; FilmFloat(0); }
    public static void FilmFloatNew1() { only = floatNew; FilmFloat(1); }
    public static void FilmLureNew0() { only = brookNew; film = 0; New(Tackle.Lure, 2); }
    public static void FilmLureNew1() { only = brookNew; film = 1; New(Tackle.Lure, 2); }
    public static void FilmLureNew2() { only = brookNew; film = 2; New(Tackle.Lure, 2); }
    public static void FilmFlyNew0() { only = brookNew; film = 0; New(Tackle.Fly, 2); }
    public static void FilmFlyNew1() { only = brookNew; film = 1; New(Tackle.Fly, 2); }
    public static void FilmFlyNew2() { only = brookNew; film = 2; New(Tackle.Fly, 2); }
    static readonly string[] floatNew = { "'던질 곳'", "너무 얕습니다", "걸렸다!", "감지 말고", "줄이 풀리면 손 떼기", "챙기기", "앞까지 걸어가" },
        brookNew = { "등에 멨습니다", "하류 쪽 끝", "머문다", "물이 얕으니", "감다가, 덜컥", "이렇게 감고", "돌아섰다", "톡톡 튕겨", "다 펴질 때까지", "뭉쳐 떨어졌다", "다 펴졌다", "내려앉습니다", "'하나'", "입질", "늦었다", "덜컥!" };
    static void FilmFloat(int part)
    {
        (W, H) = (2560, 1440);
        Begin(Day.Start); film = part;
        Save.Clock = () => Day.Clock;
        Wildlife.Hour = () => Day.Hour; life = Object.FindAnyObjectByType<Wildlife>(); life.Begin(); hours = 24 + Day.Start;
        typeof(Angler).GetField("life", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(angler, life);
        Play(9);
        Vector3 from = player.transform.position, bank = guide.Where(Goals.Bank).Value;
        for (float far = 0; far < (bank - from).magnitude - 0.5f; far += 2.4f * 0.25f) { Stand(Vector3.MoveTowards(from, bank, far), bank + (bank - from).normalized * 20); Play(0.25f); }
        Step("at the bank"); Play(6);
        angler.Hold = true; Play(1.2f); angler.Hold = false; Step("thrown too short"); Play(8);
        angler.Reel = true; Until(() => angler.Sim.LineLength < 1.15f, 60); Play(0.3f); angler.Reel = false; Play(1);
        var mark = (Vector3)Of(guide, "lands"); Look(mark + Vector3.up);
        angler.Hold = true; Until(() => angler.Lands is { } at && Vector3.ProjectOnPlane(at - mark, Vector3.up).magnitude < 1.5f, 3); angler.Hold = false; Step("thrown at the mark"); Play(8);
        angler.Meet(Species.Of("무지개송어"), 0.8f, 14, angler.Sim.HookPosition + new Vector3(2, -0.5f, 2));
        if (Until(() => angler.Sim.Fish == FishState.Nibbling, 60)) { Play(0.3f); if (only == null) Still(); }
        if (Until(() => angler.Sim.Fish == FishState.Taking, 60)) { Play(0.5f); if (only == null) Still(); Play(0.3f); Press(); Step("struck"); }
        Play(2); Land(); Step("landed"); Play(20);
        film = -1; Close();
    }
    public static void NewLureBare() => New(Tackle.Lure, 0);
    /// Without the guide, what the water itself shows of a take: a rise before the first cast, the fish under the fly, then a tenth and eight tenths of a second after it. Tools/unity.sh WalkCheck.FlyTake "WALKED"; FlyTakeEve at a quarter to seven.
    public static void FlyTake() => Takes(9);
    public static void FlyTakeEve() => Takes(18.6f);
    static void Takes(float hour) => New(Tackle.Fly, 0, hour, () =>
    {
        if (Hatches.Now(Save.Clock(), Weather.Now.Rain) is var flies && flies != Insect.None) angler.Tie((int)flies); // as the words say, or every fish turns away
        var rises = life.Get<BrookRises>(); int had = rises.Shown;
        Must(Until(() => rises.Shown > had, 30), "a trout rises before the first cast"); Play(1.6f); Shot("k0-rises");
        Debug.Log($"WALK rose {had} times in the first 9 s, now {(rises.Last - player.transform.position).magnitude:0.0} m off at {cam.WorldToViewportPoint(rises.Last)}; standing in the brook: {string.Join(", ", life.Get<Holding>().groups.ConvertAll(g => $"{g.who.name} {(g.home - player.transform.position).magnitude:0.0} m off"))}");
        for (int i = 0; i < 9; i++)
        {
            Stroked(); Soon(0);
            if (!Until(() => angler.Pursuit?.State == ChaseState.Near, 12)) continue;
            Play(0.3f);
            typeof(Chase).GetField("picky", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(angler.Pursuit, 0f); // the picture is of a take: in the evening five wary ones in a row only looked
            var body = (Fish)Of(angler, "fish"); Debug.Log($"WALK the fish {(body.gameObject.activeInHierarchy ? "drawn" : "NOT drawn")} at {cam.WorldToViewportPoint(body.transform.position)}, {angler.Loop.Water[0] - body.transform.position.y:0.00} m deep, {string.Join(", ", body.GetComponentsInChildren<Renderer>().Select(r => $"{r.name} {r.enabled} {r.bounds.size.magnitude:0.00} m {r.sharedMaterial.shader.name} queue {r.sharedMaterial.renderQueue}"))}");
            Debug.Log($"WALK sun on it {Of(life.Get<Holding>(), "looksLit"):0.00}"); if (!File.Exists($"{folder}/k1-looks.jpg")) Shot("k1-looks"); if (!Until(() => angler.Pursuit?.State == ChaseState.Taken, 3)) continue;
            var at = angler.Loop.Fly; Debug.Log($"WALK taken {(at - player.transform.position).magnitude:0.0} m off at {cam.WorldToViewportPoint(at)}, soft {angler.SoftTake}, {angler.Pursuit.At}");
            if (angler.SoftTake) { Play(3); continue; }
            Play(0.1f); Shot("k2-tenth"); Play(0.7f); Shot("k3-eight");
            break;
        }
    });
    /// With the pad: the rod struck while the fish only looks at the fly, once with a tap, once with the button held on; then too much line thrown over the pool and taken in. Tools/unity.sh WalkCheck.FlyEarly "WALKED".
    public static void FlyEarly() => New(Tackle.Fly, 2, 9, () =>
    {
        ByPad(true);
        void Trace(string what, float seconds)
        {
            var log = new System.Text.StringBuilder();
            for (float t = 0; t < seconds; t += Dt) { Play(Dt * 0.5f); var f = angler.Loop.Fly; if ((int)(t / 0.1f) != (int)((t + Dt) / 0.1f)) log.Append($" {(f - player.transform.position).magnitude:0.0}/{(f.y - Brook.Level(f)) * 100:0}"); }
            Debug.Log($"WALK {what}: metres off / cm over the water, every 0.1 s:{log}; {angler.Loop.Length:0.0} m of line, back {angler.Loop.Back}");
        }
        bool Looks() { for (int i = 0; i < 4; i++) { Stroked(); Soon(0); if (Until(() => angler.Pursuit?.State == ChaseState.Near, 12)) return true; } return false; }
        Must(Looks(), "a fish looks at the fly"); Trace("before", 0.2f);
        angler.Hold = true; Trace("a tap", 0.1f); angler.Hold = false; Trace("after it", 0.3f); Shot("e1-tap"); Must(angler.Pursuit == null && line.Contains("보기만"), $"it says it only looked: \"{line}\"");
        Trace("the fly", 1.2f); Must(!angler.Loop.Casting, "a tap throws nothing"); Play(8);
        Must(Looks(), "another looks at the fly");
        angler.Hold = true; Trace("held", 0.4f); Shot("e2-held"); Play(0.3f); Must(angler.Loop.Back, "held on, the line goes back");
        Until(() => angler.Loop.Ripe, 4); Play(0.3f); angler.Hold = false; Down(); Step("thrown again"); Play(12);
        // Three strokes, as one who presses on: over the pool. Then the line is taken in for as long as the words say.
        for (int i = 0; i < 3; i++) { angler.Hold = true; Until(() => angler.Loop.Ripe, 4); Play(0.2f); angler.Hold = false; if (i < 2) { Play(0.6f); Until(() => angler.Loop.Straight > 0.88f, 1.5f); } }
        Down(); Step("three strokes"); Play(1.5f); Shot("s1-over"); float t0 = clock; angler.Reel = true; var took = ""; int beats = 0; Until(() => { if (beats++ % 12 == 0) took += $" {angler.Loop.Length:0.0}{(angler.Loop.Wet ? "w" : "")}"; return !line.Contains("감아 들이세요"); }, 15); angler.Reel = false; Debug.Log("WALK metres of line, w with the fly on the water:" + took);
        Step($"taken in for {clock - t0:0.0} s, {angler.Loop.Length:0.0} m left"); Play(1); Shot("s2-short"); Stroked(); Step("thrown with what is left"); Play(12); Step("after it");
    });
    static void New(Tackle way, int guided, float from = 9, Action then = null)
    {
        (W, H) = (2560, 1440);
        Begin(from);
        Save.Clock = () => Day.Clock;
        // The rings and the splash of a take are the animals' work: without them awake the ring stood round nothing.
        Wildlife.Hour = () => Day.Hour; life = Object.FindAnyObjectByType<Wildlife>(); life.Begin(); hours = 24 + from;
        typeof(Angler).GetField("life", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(angler, life);
        Settings.Now.guide = guided; // in memory only
        ByPad(pads);
        Known(); Keep("slept");
        foreach (var key in new[] { "woke", "fed", "night", "bed", "look round", "run", "map" }) Hint.First(key);
        bool fly = way == Tackle.Fly;
        string shot = (fly ? from > 12 ? "h" : "f" : "l") + (guided > 0 ? "" : "-bare-");
        if (from > 12)
        {
            foreach (Transform log in camper.woodpile) log.gameObject.SetActive(false);
            Walk(camper.woodpile.position, 1.3f); Look(camper.woodpile.position + Vector3.up * 0.1f); Play(1.5f); Must(line.Contains("비었습니다"), $"the bare pile says so: \"{line}\"");
            foreach (Transform log in camper.woodpile) log.gameObject.SetActive(true);
        }
        TakeRod(fly ? 1 : 2); Play(6);
        guide.Think();
        var took = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 200; i++) guide.Think(); Debug.Log($"WALK thinking {took.Elapsed.TotalMilliseconds / 200:0.00} ms with the mark on the path");
        var (_, foot, to) = Pool()[0];
        Stand(foot, to); Soon(99); Step("at the pool"); Play(9); if (fly && then == null) Shot(shot + "1-pool"); if (fly && line.Contains("휠로")) { angler.Tie((int)Hatches.Now(Save.Clock(), Weather.Now.Rain)); Step("ties the fly it was told to"); Play(8); }
        if (then != null) { then(); Close(); return; }
        // As the float is thrown.
        angler.Hold = true; Play(1); angler.Hold = false;
        if (fly) { Until(() => (float)Of(guide, "fresh") is > 0.6f and < 2, 8); Shot(shot + "2-comes-down"); Down(); } else Play(2.5f);
        Step("thrown like the float"); if (!fly) Shot(shot + "1-like-the-float"); Play(9); Said("after it");
        if (fly)
        {
            // Holds until told to let go, then does what is said, half a second late.
            float tugged = -1, t0 = clock; angler.Hold = true; bool told = Until(() => { if (tugged < 0 && angler.Loop.Ripe) tugged = clock - t0; return line.Contains("놓아 앞으로"); }, 5); Step($"{(told ? "told to let go" : "never told to let go")} after {clock - t0:0.0} s, ripe after {tugged:0.0}, {angler.Loop.Length:0.0} m of line"); Play(0.4f); angler.Hold = false;
            if (Until(() => line.Contains("다시 누르면"), 4)) { Play(0.5f); angler.Hold = true; Until(() => line.Contains("놓아 앞으로"), 4); Play(0.4f); angler.Hold = false; }
            Down(); Step($"lies on the water, the fly at {cam.WorldToViewportPoint(angler.Loop.Fly)}"); Play(0.6f); Shot(shot + "3-on-the-water"); Play(45); Step("45 s without a fish");
            Said("no fish");
        }
        else
        {
            void In() { angler.Reel = true; Until(() => angler.Sim.LineLength < 1.15f, 40); Play(0.2f); angler.Reel = false; Play(1); }
            In(); Step("wound in");
            void Pooled() { Look(to); angler.Hold = true; Until(() => angler.Lands is { } at && new Vector2(at.x - foot.x, at.z - foot.z).magnitude > 7.5f, 2); angler.Hold = false; } // as the ring, or a few tries, have taught
            Pooled(); Play(1.5f);
            Until(() => angler.Sim.HookPosition.y <= angler.Sim.Floor + 0.05f, 15); Step($"on the bottom, {angler.Sim.LineLength:0.0} m of line"); Play(0.6f); Shot(shot + "2-bottom"); Play(14); Said("left lying");
            In(); Step("wound in, no fish");
            for (int i = 0; i < 3 && film < 0; i++) { Pooled(); Play(3); In(); Play(4); }
            Step("three more without a fish"); Said("no fish"); Shot(shot + "3-no-fish");
        }
        for (int i = 0; i < 2; i++)
        {
            Soon(0);
            if (!Taken(0.4f)) break;
            Step("taken"); Play(0.35f); if (i == 0) Shot(shot + "4-taken"); Play(i == 0 ? 0.75f : 0.25f);
            Press(); Step($"struck {(i == 0 ? 1.1f : 0.6f)} s after it"); Play(6); Said("struck");
            if (angler.Sim.Fish == FishState.Hooked) { Land(); break; }
        }
        Play(5);
        Settings.Now.guide = 2;
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// The first evening, from the first fish in the bag to the morning after, by one who does what the words say a little late, while the day goes on. Tools/unity.sh WalkCheck.Evening "WALKED"; EveningBare: the guide switched off.
    public static void Evening() => Through(2);
    public static void EveningBare() => Through(0);

    /// The first evening of one who has never played and does only what the words and the marks say, in three parts of four pictures each: bait in the dusk (18:30), the fire and the fish (19:10), the lantern and the bed (20:20 on).
    /// The guide on, and off (Bare). Tools/unity.sh WalkCheck.DuskBait "WALKED".
    public static void DuskBait() => Dusk(1, 2);
    public static void DuskBaitBare() => Dusk(1, 0);
    public static void DuskFire() => Dusk(2, 2);
    public static void DuskFireBare() => Dusk(2, 0);
    public static void DuskBed() => Dusk(3, 2);
    public static void DuskBedBare() => Dusk(3, 0);
    /// The midges by name, without the guide at 19:30: from the fire towards the lake, from the shore after two seconds and after ten; the last with the guide, looking round. Tools/unity.sh WalkCheck.DuskMidges "WALKED".
    public static void DuskMidges()
    {
        Vector3 fire = Evening(19.5f, 0), bank = Bank;
        Keep("ate", "bait");
        Stand(fire + (bank - fire).normalized * 1.6f, bank); Look(bank + Vector3.up * 1.6f); Play(12); Step("from the camp"); Shot("m1-camp");
        Walk(bank, 1); Shore(); Play(2); Step("two seconds at the shore"); Shot("m2-shore");
        // The rises in the next half minute, and the first one under a swarm before the eyes, a second old.
        var rings = life.Get<Rings>(); int seen = rings.Shown, under = 0; bool shot = false; var last = seen;
        Until(() =>
        {
            if (rings.Shown == last) return false;
            last = rings.Shown;
            var p = ((Vector3 at, float when)[])typeof(Appetite).GetField("rises", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null) is { } all ? all[((int)typeof(Appetite).GetField("next", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null) + all.Length - 1) % all.Length].at : default;
            var way = Vector3.ProjectOnPlane(p - cam.transform.position, Vector3.up);
            bool below = Midges.Over.Any(m => Vector3.ProjectOnPlane(m - p, Vector3.up).magnitude < 2), before = Vector3.Angle(way, Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up)) < 38;
            if (below) under++;
            Debug.Log($"WALK rise {way.magnitude:0} m off, {Vector3.SignedAngle(Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up), way, Vector3.up):0} degrees{(below ? " under a swarm" : "")}{(before ? ", in view" : "")}");
            if (below && !shot && Vector3.SignedAngle(Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up), way, Vector3.up) is > 0 and < 30) { shot = true; Play(2.5f); Shot("m3-rise"); } // a sip breaks the surface after 1.3 s; to the right the sky lies on the water
            return false;
        }, 30);
        Step($"{rings.Shown - seen} rises in half a minute, {under} under a swarm");
        Settings.Now.guide = 2; guide.Think(); Shot("m4-looking-round", true);
        Close();
    }

    /// A ring 25 m off on calm water at dusk as it is, with a third and with two thirds of the broad wave it has in the rain (Rings.Calm). Tools/unity.sh WalkCheck.DuskRing "WALKED".
    public static void DuskRing()
    {
        Vector3 fire = Evening(19.5f, 0), bank = Bank;
        Keep("ate", "bait"); Stand(bank, bank + (bank - fire)); Shore(); Play(6);
        var rings = life.Get<Rings>();
        foreach (float calm in new[] { 0, 1 / 3f, 2 / 3f })
        {
            Rings.Calm = calm; Play(5);
            foreach (var (turn, far) in new[] { (-14f, 25f), (0f, 18f), (12f, 25f) })
            {
                var at = player.transform.position + Quaternion.Euler(0, turn, 0) * Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized * far;
                rings.Drop(at, 1.3f, 0.8f); Debug.Log($"WALK ring {far} m off at {cam.WorldToViewportPoint(new Vector3(at.x, Wildlife.Still(at), at.z))}");
            }
            Play(1.1f); Step($"calm {calm:0.00}"); Shot($"q-{calm * 3:0}");
        }
        Rings.Calm = 2 / 3f; Close();
    }

    /// The second evening, with the hearth burnt down and a fish in the bag: whether one learns where wood lies, and the hands at the log, the match and the glow from the player's side. Tools/unity.sh WalkCheck.SecondEvening "WALKED".
    public static void SecondEvening() => Second(2);
    public static void SecondEveningBare() => Second(0);
    static void Second(int guided)
    {
        Vector3 fire = Evening(20.2f, guided), bank = Bank, pile = camper.woodpile.position;
        string shot = guided == 0 ? "s-bare-" : "s";
        Keep("ate", "bait", "slept");
        foreach (var key in new[] { "fed", "night", "bed", "woke", "light here", "cook here" }) Hint.First(key);
        var sim = camper.fire.Sim;
        foreach (var log in sim.Logs) (log.Burnt, log.Caught) = (0.93f, 1);
        sim.Light();
        camper.GiveFish(0.6f, "무지개송어");
        Stand(fire + (bank - fire).normalized * 1.5f, fire); Look(fire + Vector3.up * 0.2f); Step("the last log");
        Until(() => sim.Logs.Count == 0, 90); Play(4); Step("no log left"); Shot(shot + "1-hearth"); Play(3);
        Walk(pile, 1.3f); Look(pile + Vector3.up * 0.2f); Await("장작 들기", 20); Play(0.1f, true); Play(0.45f); Shot(shot + "2-bowing"); Step("log in hand"); Play(1.5f);
        Walk(fire, 1.5f); Look(fire + Vector3.up * 0.2f); Await("장작 넣기", 20); Play(0.1f, true); Step("log laid");
        if (!sim.Lit) { Await("불 붙이기", 20); Play(0.1f, true); Play(1.6f); Shot(shot + "3-match"); Step("match"); Until(() => sim.Lit, 10); }
        Play(6);
        var stool = Object.FindObjectsByType<CampSpot>(FindObjectsInactive.Exclude).Where(s => s.kind == CampSpot.Kind.Seat).OrderBy(s => (s.transform.position - fire).sqrMagnitude).First().transform.position;
        Walk(stool, 1.2f); Look(stool + Vector3.up * 0.3f); Await("앉기", 10); Play(0.1f, true); Play(2); Look(fire + Vector3.up * 0.2f); Play(4); Step($"sits by the fire, warmth {Warmth.Level:0.00}"); Shot(shot + "4-warming"); Play(60); Step($"a minute later, warmth {Warmth.Level:0.00}");
        // The stick, while the hands are held out.
        Await("물고기 굽기", 10); Play(0.1f, true); Play(1.5f); Step(camper.Cooking != null ? "OK the stick is taken from the glow" : "WRONG no stick");
        Close();
    }

    /// The second day by one who has eaten and slept once: the morning (the bait stolen, the last bait gone, no wood left on the pile) and the rain that always comes at 12.9 h (at the water, over the fire, a lure lost, its end). Bare: the guide off.
    /// Tools/unity.sh WalkCheck.DayMorning "WALKED". The boat is BoatDay.
    public static void DayMorning() => Morning(2);
    public static void DayMorningBare() => Morning(0);
    public static void DayRain() => Rains(2);
    public static void DayRainBare() => Rains(0);
    static void Morning(int guided)
    {
        Vector3 fire = Evening(24 + 6.2f, guided), bank = Bank, pile = camper.woodpile.position;
        string shot = guided == 0 ? "d-bare-" : "d";
        ByPad(guided > 0);
        var pouch = player.GetComponent<Pouch>();
        Keep("ate", "slept"); foreach (var key in new[] { "fed", "night", "bed", "woke", "light here", "cook here", "wood here", "morning bait" }) Hint.First(key);
        Stand(guide.Where(Goals.Bed).Value + Vector3.back, bank); Play(12); Step("out of the tent"); Shot(shot + "1-dawn");
        angler.PutOn(Food.Worm); pouch.Put(Food.Worm); Shore(); Play(1); Cast(); Play(3); Step("the worm is thrown");
        angler.Meet(Species.Of("붕어"), 0.4f, 12, angler.Sim.HookPosition + new Vector3(2, -0.5f, 2));
        Must(Until(() => angler.Bait == Angler.None, 90), "slept through the bite, the bait is gone"); Play(9); Step("nine seconds after it"); Shot(shot + "2-stolen"); Play(8);
        angler.Reel = true; Until(() => angler.Sim.LineLength < 1.15f, 60); Play(0.2f); angler.Reel = false; Play(3); Step("wound in");
        angler.PutOn(Food.Worm); pouch.Spend(Food.Worm); Play(1); Cast(); Play(2); angler.PutOn(Angler.None); Play(7); Step("the last bait gone"); Shot(shot + "3-none", guided > 0); Play(6);
        angler.Reel = true; Until(() => angler.Sim.LineLength < 1.15f, 60); Play(0.2f); angler.Reel = false;
        foreach (Transform log in camper.woodpile) log.gameObject.SetActive(false);
        camper.fire.Sim.Logs.Clear(); camper.GiveFish(0.6f, "무지개송어");
        Walk(fire, 1.6f); Look(fire + Vector3.up * 0.2f); Play(5); Step("a fish, a cold hearth and no wood"); Shot(shot + "4-no-wood"); Play(5);
                var block = guide.Where(Goals.Block).Value; Walk(block, 1.5f); Look(block + Vector3.up * 0.3f); Await("쪼개기", 10); Step("at the block");
        Close();
    }
    static void Rains(int guided)
    {
        Vector3 fire = Evening(24 + 12.8f, guided), bank = Bank;
        string shot = guided == 0 ? "e-bare-" : "e";
        ReadingCheck.Raining(0); // awake
        Keep("ate", "slept", "bait"); foreach (var key in new[] { "fed", "night", "bed", "woke", "light here", "cook here", "wood here", "morning bait", "bait" }) Hint.First(key);
        angler.PutOn(Food.Worm); Shore(); Cast(); Step("before the rain");
        Until(() => Weather.Now.Rain > 0.3f, 90); Play(4); Step($"it rains, {Weather.Now.Rain:0.0}"); Shot(shot + "1-rain"); Play(10);
        angler.Reel = true; Until(() => angler.Sim.LineLength < 1.15f, 60); Play(0.2f); angler.Reel = false;
        camper.fire.Sim.Light(); camper.GiveFish(0.6f, "무지개송어"); Walk(fire, 1.7f); Look(fire + Vector3.up * 0.2f); Play(12); Step("at the fire"); Shot(shot + "2-fire"); Play(6);
        angler.TakeUp(Tackle.Lure, true); while (angler.Spares > 0) angler.TieSpare();
        Shore(); Cast(); angler.Sim.Break(); Play(5); Step("the last lure lost"); if (guided == 0) Shot(shot + "3-lost"); Play(6);
        hours = 24 + 17.2; Play(20); Step($"the rain is over, {Weather.Now.Rain:0.0}"); Shot(shot + "4-clear"); Play(8);
        if (guided > 0) { Evening(24 + 17.2f, guided); Shore(); Play(8); Shot(shot + "5-fresh"); } // the same hour without the leap: are the far slopes white in the game too?
        Close();
    }

    /// Fishing on by the lantern from 21:00 to 22:30 as the words say, one fish taken, and the way back from the bank: float, bite and what is said, second by second. Tools/unity.sh WalkCheck.NightFish "WALKED".
    public static void NightFish() => Night(2);
    public static void NightFishBare() => Night(0);
    static void Night(int guided)
    {
        Vector3 fire = Evening(20.95f, guided);
        string shot = guided == 0 ? "o-bare-" : "o";
        ByPad(guided > 0);
        Keep("ate", "bait"); foreach (var key in new[] { "fed", "light here", "cook here", "wood here", "night", "lamp in hand", "hatch", "bait" }) Hint.First(key);
        foreach (var log in camper.fire.Sim.Logs) (log.Burnt, log.Caught) = (0.5f, 1);
        camper.fire.Sim.Light();
        angler.PutOn(Food.Worm); Shore(); Lamp(); Play(3); Cast(); Play(6); Step("the float by the lantern"); Shot(shot + "1-float");
        angler.Meet(Species.Of("메기"), 1.2f, 22, angler.Sim.HookPosition + new Vector3(2, -0.5f, 2));
        if (Until(() => angler.Sim.Fish == FishState.Taking, 90)) { Play(0.4f); Shot(shot + "2-take"); Press(); Land(); }
        Step("one caught by night"); Play(10);
        angler.PutOn(Food.Scrap); Shore(); Cast(); Until(() => Day.Hour > 22.5f, 420); Step("half past ten"); Shot(shot + "3-late");
        angler.Reel = true; Until(() => angler.Sim.LineLength < 1.15f, 60); Play(0.2f); angler.Reel = false; Play(1);
        var lamp = player.GetComponent<Lantern>().lantern;
        Walk(lamp.position, 1.4f); Look(lamp.position + Vector3.up * 0.12f); Await("등불 들기", 10); Play(0.1f, true); Play(1);
        Walk(fire, 14); Look(fire + Vector3.up * 0.4f); Play(4); Step("the way back, lantern in hand"); Shot(shot + "4-back");
        Close();
    }

    /// Words not seen on a screen before: the ring one throws at before the other is in it, a fly stroke let go too late three times running, where the fish gather today. Tools/unity.sh WalkCheck.UnseenWords "WALKED".
    public static void UnseenWords()
    {
        Evening(9, 2);
        angler.PutOn(Food.Worm); Shore(); Play(2); Look((Vector3)Of(guide, "lands") + Vector3.up); Play(1);
        angler.Hold = true; Until(() => angler.Lands is { } at && Vector3.ProjectOnPlane(at - player.transform.position, Vector3.up).magnitude > 15, 4); Shot("u1-ring"); angler.Hold = false; Until(() => angler.InWater, 5); Play(1);
        angler.Reel = true; Until(() => angler.Sim.LineLength < 1.15f, 40); Play(0.2f); angler.Reel = false; Play(1);
        TakeRod(1); Play(6);
        var (_, from, to) = Pool()[0];
        Stand(from, to); Soon(99); Play(2);
        for (int i = 0; i < 3; i++) { bool ripe = false; angler.Hold = true; Until(() => { ripe |= ((FlyLine)Of(angler, "cast")).Ripe; return false; }, 6); Debug.Log($"WALK the line lay straight behind: {ripe}"); angler.Hold = false; Down(); Play(0.6f); Step($"too late, {i + 1}"); if (i == 0) Shot("u2-late"); Play(9); Said("after it"); }
        TakeRod(2); Play(4); Known(); Keep("rod", "slept", "boat"); Shore(); Play(8);
        typeof(Guide).GetField("empty", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(guide, 6);
        Hint.Explain((string)typeof(Guide).GetMethod("Change", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(guide, null)); Play(1); Step("six empty lures at the lake"); Shot("u3-gather"); Play(4);
        Close();
    }

    static Vector3 Bank => ((Vector3?)typeof(Guide).GetMethod("Bank", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(guide, null)).Value;
    /// The journey after its first fish at such an hour, animals awake and the day going on; returns the fire.
    static Vector3 Evening(float from, int guided)
    {
        (W, H) = (2560, 1440);
        Begin(from);
        Save.Clock = () => Day.Clock;
        Wildlife.Hour = () => Day.Hour;
        life = Object.FindAnyObjectByType<Wildlife>();
        life.Begin();
        hours = from;
        Settings.Now.guide = guided; // in memory only
        Angler.Catches.Add(new Catch { kind = "무지개송어", kg = 0.6f, where = "동쪽 물가", hours = from - 0.2f, by = "worm" });
        Keep("cast");
        foreach (var key in new[] { "cast", "float", "hooked", "release", "notebook", "walk" }) Hint.First(key);
        return camper.fire.transform.position;
    }
    /// Words and marks name the pad's buttons, as after a touch of it.
    static void ByPad(bool on) { _ = Controls.PadLast; typeof(Controls).GetField("padLast", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, on); }

    /// An afternoon with somebody who has only a trout behind them: a sign at the drowned wood, what the notebook makes of it, what to have ready, and its hour (Quarry).
    public static void Hunt()
    {
        Evening(13.4f, 2);
        Save.Folder = folder + "/save"; Save.Restart();
        var day = Object.FindAnyObjectByType<Day>();
        void At(double hour) { day.Show(24 + hour); hours = (float)hour; Play(3); }
        Angler.Catches.Add(new Catch { kind = "무지개송어", kg = 0.6f, where = "동쪽 물가", reach = Beats.Shore, hours = 18, by = "worm" });
        Angler.Catches.Add(new Catch { kind = "산천어", kg = 0.2f, where = "개울", reach = Beats.Bend, hours = 24 + 9, by = "fly:0" });
        Keep("cast", "bait", "rod", "slept", "boat", "ate");
        foreach (var key in new[] { "cast", "float", "hooked", "release", "notebook", "walk", "fed", "woke" }) Hint.First(key);
        var pouch = player.GetComponent<Pouch>();
        void Says(string when) { var g = (Goals.Goal)Of(guide, "goal"); Debug.Log($"WALK {when}: {g.words} | {g.keys} | {g.where} {guide.Where(g.where)} | {line}"); }
        At(13.4); Says("before");
        // The mark lies out in the water: on the edge nearest to it, looking back at it.
        var mark = guide.Where("잠긴 나무").Value;
        float High(Vector3 p) => camper.ground.SampleHeight(p) + camper.ground.transform.position.y;
        Vector3 bay = mark, stand = mark;
        for (float r = 16, found = 0; r < 70 && found == 0; r += 2)
            for (int i = 0; i < 24 && found == 0; i++)
            {
                var way = Quaternion.Euler(0, i * 15, 0) * Vector3.forward;
                if (High(mark + way * r) is > 0.05f and < 0.6f && High(mark + way * (r - 14)) < -1) (stand, bay, found) = (mark + way * r, mark + way * (r - 14), 1);
            }
        bay.y = 0;
        Debug.Log($"WALK stands {(stand - mark).magnitude:0} m from the mark");
        Stand(stand, bay); Look(bay); Play(2); 
        bool seen = Until(() => Diary.Seen.Exists(s => s.what == "glimpse 잉어"), 240);
        Debug.Log($"WALK the back showed itself: {seen}, where known: {Quarry.Where("잉어", out float x, out float z)} {x:0} {z:0}");
        if (!seen) Notebook.Glimpsed("잉어", bay);
        var back = new Vector3(x, 0, z);
        Debug.Log($"WALK the back is {(back - player.transform.position).magnitude:0} m off, {Vector3.SignedAngle(player.transform.forward, Vector3.ProjectOnPlane(back - player.transform.position, Vector3.up), Vector3.up):0} degrees aside");
        for (int i = 0; i < 4; i++) { Play(i == 0 ? 0.3f : 1); Shot($"h1-back{i}"); }
        Until(() => line.Contains("방금 본 놈"), 25); Play(1); Says("sign");
        Play(12); Says("worms");
        Diary.Saw("tried 잉어|bare", 10); Diary.Saw("tried 잉어|feed", 11);
        NotebookCheck.Picture(player.GetComponent<LastPage>(), root => typeof(Notebook).GetMethod("Draw", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(player.GetComponent<Notebook>(), new object[] { root, 0 }), folder + "/h3-page.png");
        Diary.Seen.RemoveAll(s => s.what.StartsWith("tried "));
        var sheet = player.GetComponents<IslandNote>().First(n => Island.On(n.sheet.transform.position));
        NotebookCheck.Picture(player.GetComponent<LastPage>(), root => IslandNote.Draw(player.GetComponent<LastPage>(), root, sheet.sheet.sharedMaterial.GetTexture("_BaseColorMap"), Quarry.Read(new() { new Catch { kind = "쏘가리" } }, 1)), folder + "/h3-note.png");
        Diary.Seen.RemoveAll(s => s.what.StartsWith("rumour "));
        pouch.Put(Food.Worm); pouch.Put(Food.Worm);
        At(15.8); Says("feed");
        Chum.Throw(bay, Save.Clock()); Play(1); Says("fed");
        At(17.3); Says("its hour"); Shot("h5-hour");
        // Truly sent there in its hour, all marks off: the next time it passes, without a word.
        var signs = player.GetComponent<Walker>() ? Object.FindAnyObjectByType<Wildlife>().Get<Signs>() : null;
        Settings.Now.guide = 0;
        Debug.Log($"WALK it passes again in its hour: {Until(() => signs.Passing, 300)} at {hours:0.0} h");
        for (int i = 0; i < 8; i++) { Play(i == 0 ? 0.3f : 0.7f); Shot($"h5-bare{i}"); }
        Settings.Now.guide = 2;
        Debug.Log($"WALK landed: {Returns.Met("잉어", Beats.Wood, 2, Angler.Catches, Save.Clock())}");
        // The other kind of place: the very stones it showed itself by, from the bank before the camp.
        Angler.Catches.Add(new Catch { kind = "잉어", kg = 2, reach = Beats.Wood, hours = Save.Clock(), by = "bait:6" });
        Shore(); At(17.8);
        float Off(Vector3 p) => Vector3.ProjectOnPlane(p - player.transform.position, Vector3.up).magnitude;
        Debug.Log($"WALK from the bank: fire {Off(camper.fire.transform.position):0} m, seats {string.Join(", ", Object.FindObjectsByType<CampSpot>().Where(c => c.kind == CampSpot.Kind.Seat).Select(c => $"{Off(c.transform.position):0}").Take(8))}");
        { var hearth = camper.fire.transform.position; float r = 1; Vector3 edge = hearth; for (; r < 40 && High(edge) > 0; r++) for (int i = 0; i < 32 && High(edge) > 0; i++) edge = hearth + Quaternion.Euler(0, i * 11.25f, 0) * Vector3.forward * r; Debug.Log($"WALK the nearest water to the fire {r:0} m, {edge.x:0} {edge.z:0}"); }
        Save.Close();
        Close();
    }

    /// The second night: the wait for the catfish, from the lantern to the cup beside the rod and the strike out of it. Tools/unity.sh WalkCheck.Vigil "WALKED"
    public static void Vigil()
    {
        Evening(21.4f, 2);
        (W, H) = (1920, 1080); // at 2560 x 1440 the 12 GB did not last to the strike
        Save.Folder = folder + "/save"; Save.Restart();
        var day = Object.FindAnyObjectByType<Day>();
        void At(double hour) { day.Show(24 + hour); hours = (float)hour; Play(3); }
        Angler.Catches.Add(new Catch { kind = "무지개송어", kg = 0.6f, where = "동쪽 물가", reach = Beats.Shore, hours = 18, by = "worm" });
        Keep("cast", "bait", "rod", "slept", "boat", "ate");
        foreach (var key in new[] { "cast", "float", "hooked", "release", "notebook", "walk", "fed", "woke" }) Hint.First(key);
        void Says(string when) { var g = (Goals.Goal)Of(guide, "goal"); Debug.Log($"WALK {when}: {g.words} | {g.keys} | {g.where} {guide.Where(g.where)} | {line}"); }
        Shore();
        // The night for the catfish: what the corner says at each step, and the cup beside the rod.
        object Set(object on, string field, object to) { on.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(on, to); return on; }
        void Run(object on, string what, params object[] with) => on.GetType().GetMethod(what, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(on, with);
        Diary.Saw("glimpse 메기", 22, (player.transform.position + player.transform.forward * 14).x, (player.transform.position + player.transform.forward * 14).z);
        At(21.6); Says("night, no lantern");
        Shore(); Lamp(); Play(1); Says("night, lantern stands"); // the bank for the night may be another one
        typeof(Angler).GetProperty("Ledger").SetValue(angler, true); Run(angler, "NewRig"); Play(1); Says("night, lead on");
        angler.PutOn(Food.Worm); Play(1); Says("night, worm on");
        var lands = (Vector3)Of(guide, "lands");
        Look(lands + Vector3.up); Play(1);
        angler.Hold = true; Debug.Log($"WALK let go over the ring: {Until(() => angler.Lands is { } at && Vector3.ProjectOnPlane(at - lands, Vector3.up).magnitude < 1.2f, 4)}, {Vector3.Distance(lands, player.transform.position):0.0} m out"); angler.Hold = false;
        Until(() => angler.InWater, 6); Play(5); Says("night, thrown");
        // Laid only as the game itself allows it.
        bool may = Until(() => (bool)typeof(Angler).GetProperty("CanLay", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(angler), 5);
        Debug.Log($"WALK can be laid: {may}, line {angler.Sim.LineLength:0.0} m, fish {angler.Sim.Fish}");
        if (!may) { Shot("h8-not-laid"); Save.Close(); Close(); return; }
        Run(angler, "Lay"); Play(3); Says("night, laid");
        // Where everything lies, and what of the rod is drawn.
        Vector3 fork = (Vector3)Of(angler, "layFork"), butt = (Vector3)Of(angler, "layButt");
        string From(Vector3 p) { var d = Vector3.ProjectOnPlane(p - player.transform.position, Vector3.up); return $"{d.magnitude:0.0} m off, {Vector3.SignedAngle(player.transform.forward, d, Vector3.up):0} degrees aside, {p.y - ground.SampleHeight(p) - ground.transform.position.y:0.00} m over the ground"; }
        Debug.Log($"WALK rod: hand's place {From(butt)}; fork {From(fork)}; tip {From(angler.Tip)}; rest of its own {(Of(angler, "rest") as Transform).gameObject.activeInHierarchy} {From((Of(angler, "rest") as Transform).position)}");
        foreach (var o in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(o => o.name == "Forked stick" && (o.transform.position - fork).magnitude < 25)) Debug.Log($"WALK a stick others left: {From(o.transform.position)}, water {WaterLevel.Still(o.transform.position) - o.transform.position.y:0.00} m over its crotch");
        var model = angler.Rod.GetComponentInChildren<RodModel>();
        if (model) Debug.Log($"WALK rod drawn by {string.Join(", ", model.GetComponentsInChildren<SkinnedMeshRenderer>().Select(k => $"{k.name} {(k.enabled && !k.forceRenderingOff ? "on" : "off")}"))}; its end {From(model.tail.position)}");
        Vector3 stood = player.transform.position, way = Vector3.ProjectOnPlane(fork - butt, Vector3.up).normalized;
        var beside = fork + Vector3.Cross(Vector3.up, way) * 0.5f; beside.y = ground.SampleHeight(beside) + ground.transform.position.y;
        player.GetComponent<Lantern>().lantern.position = beside; // set down by the fork, as one does who will watch the tip
        Look(Vector3.Lerp(fork, angler.Tip, 0.4f)); Play(1); Shot("h8-laid");
        Stand(butt - way * 0.6f + Vector3.Cross(Vector3.up, way) * -2.2f, Vector3.Lerp(fork, angler.Tip, 0.25f)); Shot("h8-laid-side"); // no time passes: one who walks off and comes back has the rod in the hand again
        Stand(stood, angler.Tip + Vector3.down * 0.5f); Play(1);
        var flask = player.GetComponent<Flask>();
        var own = flask.GetType().GetField("own", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(flask);
        foreach (var (name, to) in new (string, object)[] { ("mine", true), ("cups", 3), ("colour", new Color(0.5f, 0.3f, 0.1f, 0.8f)), ("taste", "뜨거운 물 한 모금이 목을 타고 내려간다"), ("since", Save.Clock()) }) own.GetType().GetField(name).SetValue(own, to);
        Set(flask, "own", own); Play(1); Says("night, tea at hand");
        Run(flask, "Open", new object[] { null }); Play(4.5f); Says("night, cup in hand"); Shot("h8-cup");
        // A catfish draws at it: one press puts the cup away and strikes.
        var cat = Species.Of(Species.Catfish);
        Until(() => angler.Sim.Fish is FishState.None or FishState.Taking, 60); // the lake may send one first
        Debug.Log($"WALK catfish sent: {angler.Sim.SendFish(angler.Sim.FloatPosition + Vector3.left, 1.2f, 13, cat.nature)}, rod laid {angler.Laid}");
        Debug.Log($"WALK it draws: {Until(() => angler.Sim.Fish == FishState.Taking, 40)}"); Play(0.4f); Says("night, bell"); Shot("h8-bell");
        Play(0.1f, false, true); float pressed = clock; Until(() => angler.Sim.Fish == FishState.Hooked, 4);
        Debug.Log($"WALK {clock - pressed:0.0} s after one press: {angler.Sim.Fish}, rod laid {angler.Laid}, cup {flask.Busy}"); Play(0.5f); Shot("h8-struck");
        Save.Close();
        Close();
    }

    /// A seat of one's own: a round taken off the pile, carried to the water and set down; the pad and the stick for the lantern made; the rod laid, sat down before it, a cup, the bell and the strike from the seat. Tools/unity.sh WalkCheck.Seat "WALKED"
    public static void Seat()
    {
        Evening(20.6f, 2);
        (W, H) = (1920, 1080);
        Save.Folder = folder + "/save"; Save.Restart();
        Keep("cast", "bait", "rod", "slept", "boat", "ate");
        foreach (var key in new[] { "cast", "float", "hooked", "release", "notebook", "walk", "fed", "woke", "laid" }) Hint.First(key);
        Angler.Catches.Add(new Catch { kind = "붕어", kg = 0.3f, where = "동쪽 물가", reach = Beats.Shore, hours = 22, by = "ledger" });
        object Run(object on, string what, params object[] with) => on.GetType().GetMethod(what, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(on, with);
        void Says(string when) { var g = (Goals.Goal)Of(guide, "goal"); Debug.Log($"WALK {when}: {g.words} | {g.keys} | {line}"); }
        var (stool, chopper, lantern) = (player.GetComponent<Stool>(), player.GetComponent<Chopper>(), player.GetComponent<Lantern>());
        var pouch = player.GetComponent<Pouch>(); Call(pouch, "Awake"); // nothing wakes by itself here
        var making = player.GetComponent<Making>(); Call(making, "Awake"); Object.FindAnyObjectByType<Wildlife>().moth.GetComponentInChildren<Renderer>(true).sharedMaterial.SetColor("_BaseColor", WildlifeBuilder.MothTint); // the world may be older
        making.Begin(camper); pouch.Begin(camper); player.GetComponent<Nibbling>().Begin(camper);
        if (pouch.shapes.Length <= (int)Food.Dried) pouch.shapes = pouch.shapes.Take((int)Food.Dried).Append(RackBuilder.Dried(angler)).ToArray();
        typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        Shore(); Vector3 bank = player.transform.position, lands = (Vector3)Of(guide, "lands"), out_ = Vector3.ProjectOnPlane(lands - bank, Vector3.up).normalized;

        // From the pile. F itself is not pressed here.
        var pile = chopper.rounds.position;
        Stand(pile + (bank - pile).normalized * 1.5f, pile); Look(pile + Vector3.up * 0.1f); Play(6); Says("before the pile");
        Run(stool, "Take"); Play(2.3f);
        // On foot with it: the body itself moves, as in Walker, against what stands in the way.
        var feet = player.GetComponent<CharacterController>();
        void Steps(Vector3 to, float metres)
        {
            Look(new Vector3(to.x, player.transform.position.y + 0.9f, to.z));
            for (float gone = 0; gone < metres; gone += 2.2f * Dt) { feet.Move((Vector3.ProjectOnPlane(to - player.transform.position, Vector3.up).normalized * 2.2f + Vector3.down * 2) * Dt); Play(Dt * 0.5f); }
        }
        var set = player.transform.position; Steps(bank, 3.2f);
        Debug.Log($"WALK with the log in the arms {Vector3.Distance(set, player.transform.position):0.0} m of 3.2 on foot, feet held {walker.Seated}"); Says("in the arms");
        Stand(bank, bank + out_ * 2); Play(0.5f); Look(bank + out_ * 0.95f); Play(0.5f);
        stool.Use(null); Play(0.7f); Play(0.42f); Play(0.45f); Play(1); Says("set down");
        Debug.Log($"WALK the seat {stool.There}, {Vector3.Distance(stool.At, bank):0.0} m off, {stool.At.y - ground.SampleHeight(stool.At) - ground.transform.position.y:0.00} m over the ground, eye {cam.transform.localPosition.y:0.00}, feet held {walker.Seated}");

        // Both things for it, in the hands and in their place.
        foreach (var thing in new[] { Gear.Thing.Seat, Gear.Thing.Crook }) { Stand(camper.fire.transform.position + Vector3.right * 1.6f, camper.fire.transform.position); making.Begin(Gear.Next(thing).Value); Play(13); Debug.Log($"WALK made {thing} {Gear.Level(thing)}: {line}"); }

        // The lantern, taken up and hung on the stick.
        Stand(stool.At - out_ * 0.9f, stool.At + out_ * 3); 
        lantern.Use(lantern.lantern.GetComponent<CampSpot>()); Play(1.5f); Says("lantern in hand");
        lantern.Use(null); Play(1);
        Debug.Log($"WALK lantern hangs {Of2(lantern, "Hung")}, {lantern.lantern.position.y - ground.SampleHeight(lantern.lantern.position) - ground.transform.position.y:0.00} m over the ground");
        var aside = stool.At - out_ * 2.2f + Vector3.Cross(Vector3.up, out_) * 1.2f;
        Walk(aside, 0.1f); Look(stool.At + Vector3.up * 0.4f + out_ * 0.5f); Play(0.5f); 
        // Set somewhere else at once, as a journey opened anew sets one: the first frame drawn after it.
        Stand(aside + Vector3.Cross(Vector3.up, out_) * 6, stool.At); Play(1); Stand(aside, stool.At + Vector3.up * 0.4f + out_ * 0.5f); Play(Dt * 0.5f); Stand(stool.At - out_ * 0.55f, stool.At + Vector3.up * 0.3f); Play(0.5f); Shot("s4-pad");
        var held = cam.transform.localPosition; cam.transform.position = stool.At + Vector3.Cross(Vector3.up, out_) * 0.7f + Vector3.up * 0.5f; cam.transform.LookAt(stool.At + Vector3.up * 0.38f); Shot("s4-pad-side"); cam.transform.localPosition = held;

        // Down on it, then cast and lay the rod from there.
        Stand(stool.At - out_ * 0.7f, stool.At); Play(0.4f, true); Play(2.2f); Debug.Log($"WALK sits {stool.Sat}, padded {Warmth.Padded}");
        typeof(Angler).GetProperty("Ledger").SetValue(angler, true); Run(angler, "NewRig"); angler.PutOn(Food.Worm); Play(1);
        Look(lands + Vector3.up); Play(0.5f);
        angler.Hold = true; Until(() => angler.Lands is { } at && Vector3.ProjectOnPlane(at - lands, Vector3.up).magnitude < 1.5f, 4); angler.Hold = false; Until(() => angler.InWater, 6); Play(4);
        bool may = Until(() => (bool)typeof(Angler).GetProperty("CanLay", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(angler), 5);
        Says($"thrown from the seat, can be laid {may}");
        if (may) { Run(angler, "Lay"); Play(3); Look(angler.Tip + Vector3.down * 0.5f); Play(0.5f); Says("laid"); Shot("s5-waits"); int marks = Settings.Now.guide; Settings.Now.guide = 0; Shot("s5-bare"); Settings.Now.guide = marks; }
        // The night's meal: the dried fish torn off bite by bite, and soup out of the thermos.
        pouch.Put(Food.Dried); Set(player.GetComponent<Drying>(), "eaten", new System.Collections.Generic.List<string> { "붕어" }); Play(1); Says("a dried fish in the pouch");
        var meal = player.GetComponent<Nibbling>(); float warm = Warmth.Level;
        meal.Take(); Play(0.9f); Says("fish in the hand"); Shot("s8-held");
        for (int i = 0; i < 3; i++) { Play(0.05f, turn: true); Play(0.38f); if (i == 1) Shot("s8-bite"); Play(1.4f); if (i == 0) Shot("s8-bitten"); }
        Play(1); Debug.Log($"WALK eaten: {pouch.Count(Food.Dried)} left, busy {meal.Busy}, warmth {warm:0.00} to {Warmth.Level:0.00}, fed {Warmth.Fed:0.00}: {line}");
        var flask = player.GetComponent<Flask>(); var own = Of(flask, "own");
        foreach (var (name, to) in new (string, object)[] { ("mine", true), ("soup", true), ("cups", 3), ("colour", new Color(0.62f, 0.52f, 0.36f, 0.7f)), ("taste", "버섯이 국물을 깊게 만들었다. 생선살이 부드럽게 풀린다"), ("since", Save.Clock()) }) own.GetType().GetField(name).SetValue(own, to);
        Set(flask, "own", own); Play(6); Says("soup at hand");
        Run(flask, "Open", new object[] { null }); Play(4); Shot("s8-soup"); for (int i = 0; i < 3; i++) { Play(0.05f, turn: true); Play(1.8f); } Play(1); Debug.Log($"WALK drunk: {flask.Left} left: {line}");
        Until(() => angler.Sim.Fish is FishState.None or FishState.Taking, 60);
        // Struck straight out of eating: a bite is being chewed when the bell rings hard, and one press puts the fish away and strikes.
        pouch.Put(Food.Dried); meal.Take(); Play(1);
        angler.Sim.SendFish(angler.Sim.FloatPosition + Vector3.left, 0.9f, 10);
        Until(() => angler.Sim.Fish is FishState.Nibbling or FishState.Taking, 40); if (angler.Sim.Fish == FishState.Nibbling) Play(0.05f, turn: true);
        Debug.Log($"WALK it draws: {Until(() => angler.Sim.Fish == FishState.Taking, 40)}, sits {stool.Sat}");
        Play(0.2f); Says("bell"); Debug.Log($"WALK rings: {Of(meal, "act")}, bitten {Of(meal, "bitten")}, rung {angler.Rung}"); Shot("s8-rings"); float pressed = clock; Play(0.1f, turn: true); Until(() => angler.Sim.Fish == FishState.Hooked, 3); Debug.Log($"WALK {clock - pressed:0.0} s after one press: {angler.Sim.Fish}, rod laid {angler.Laid}, eating {meal.Busy}, {pouch.Count(Food.Dried)} dried left"); Play(0.5f); Shot("s6-rising"); Play(1.3f);
        Debug.Log($"WALK after one press: {angler.Sim.Fish}, seated {camper.Seated}"); Says("struck");
        var book = player.GetComponent<Notebook>();
        NotebookCheck.Picture(player.GetComponent<LastPage>(), root => Run(book, "Draw", root, Notebook.SeatAt), $"{folder}/s7-page.jpg");
        NotebookCheck.Picture(player.GetComponent<LastPage>(), root => Run(book, "Draw", root, 0), $"{folder}/s9-days.jpg");
        Save.Close();
        Close();
    }
    /// The old trout as a wish: the corner by the fire and at its lie, and the notebook before and after it was lost. Tools/unity.sh WalkCheck.OldFish "WALKED"
    public static void OldFish()
    {
        Evening(12, 2);
        (W, H) = (1920, 1080);
        Save.Folder = folder + "/save"; Save.Restart();
        Keep("cast", "bait", "rod", "slept", "boat", "ate");
        foreach (var key in new[] { "cast", "float", "hooked", "release", "notebook", "walk", "fed", "woke", "wary", "map", "run", "look round" }) Hint.First(key);
        OldTrout.All.Clear(); OldTrout.All.AddRange(Object.FindObjectsByType<OldTrout>(FindObjectsInactive.Include)); OldTrout.Seen.Clear();
        const string Kind = "무지개송어";
        var lie = OldTrout.All.Find(o => o.kind == Kind).transform.position;
        Diary.Restore(null);
        Angler.Catches.Add(new Catch { kind = Kind, kg = 0.4f, where = "동쪽 물가", reach = Beats.Shore, hours = 40, by = "bait:6" });
        void At(double h) { Object.FindAnyObjectByType<Day>().Show(hours = h); Play(1.5f); }
        void Says(string when) { var g = (Goals.Goal)Of(guide, "goal"); Debug.Log($"WALK {when}: {g.words} | {g.keys} | {string.Join(" / ", OldTrout.Trails(Angler.Catches))}"); }
        void Page(string name) => NotebookCheck.Picture(player.GetComponent<LastPage>(), root => typeof(Notebook).GetMethod("Draw", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(player.GetComponent<Notebook>(), new object[] { root, 0 }), $"{folder}/{name}.jpg");
        TakeRod(2);
        OldTrout.Seen.Add(Kind); Diary.Saw("old " + Kind, 48 + 18); Diary.Saw("glimpse 잉어", 60);
        At(72 + 5); At(72 + 17.5); Says("seen"); Shot("corner"); Page("seen-page");
        var bank = Enumerable.Range(0, 4000).Select(i => lie + Quaternion.Euler(0, i % 50 * 7.2f, 0) * Vector3.forward * (9 + i / 50 * 0.5f)).First(p => GameObject.Find("Ground").GetComponent<Terrain>() is var land && land.SampleHeight(p) + land.transform.position.y > 0.15f);
        Stand(bank, lie); Play(2); Says($"{(bank - lie).magnitude:0.0} m from its lie"); Shot("there");
        Diary.Saw($"old {Kind} on", hours); Returns.Lost(Kind, Beats.Shore, "lure", "", 2.6f, Returns.How.Broke, Angler.Catches, hours);
        At(72 + 20); Says("lost"); Page("lost-page");
        At(120 + 5); At(120 + 17.8); Says("again"); Shot("again"); Page("again-page");
        OldTrout.Seen.Clear(); Save.Close(); Close();
    }
    /// A clear noon at the brook (Noon): the way there at a walk, how soon the fish is found from the stand, a cast as told, and what each way of frightening it is answered with. Tools/unity.sh WalkCheck.Midday "WALKED"
    public static void Midday() => Noonday(false);
    /// The same with each way of frightening it, a day later. Tools/unity.sh WalkCheck.MiddayFrights "WALKED"
    public static void MiddayFrights() => Noonday(true);
    static void Noonday(bool frights)
    {
        Evening(12, 2);
        (W, H) = (1920, 1080);
        Save.Folder = folder + "/save"; Save.Restart();
        Keep("cast", "bait", "rod", "slept", "boat", "ate");
        foreach (var key in new[] { "cast", "float", "hooked", "release", "notebook", "walk", "fed", "woke", "wary", "map", "run", "look round" }) Hint.First(key);
        int n = Enumerable.Range(2, 40).First(Noon.Fine);
        Angler.Catches.Add(new Catch { kind = "무지개송어", kg = 0.6f, where = "동쪽 물가", reach = Beats.Shore, hours = 18, by = "bait:6" });
        Angler.Catches.Add(new Catch { kind = "산천어", kg = 0.1f, where = "개울", reach = Beats.Bend, hours = 33, by = "fly:0" });
        void At(double hour) { Object.FindAnyObjectByType<Day>().Show(hours = n * 24 + hour); Play(1.5f); }
        void Says(string when) { var g = (Goals.Goal)Of(guide, "goal"); Debug.Log($"WALK {when}: {g.words} | {g.keys} | {line}"); }
        typeof(Angler).GetField("life", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(angler, life);
        TakeRod(1);
        var holding = life.Get<Holding>();
        At(7); Says("morning"); Debug.Log($"WALK day {n + 1}: {string.Join(" / ", Wishes.Of(n, Angler.Catches).Select(w => w.wish.Words))}");
        At(12.2); Says("noon at the camp"); var all = guide.Posts; Play(1); Says("noon, all looked for");
        if (guide.Where(Goals.Sunny) is not { } stand || Noon.Lie is not { } lie) { Debug.Log("WALK WRONG: no pool"); Close(); return; }
        var lands = all.OrderBy(p => (p.stand - stand).sqrMagnitude).First().lands;
        var node = Brook.Down.OrderBy(k => (k.at - new Vector2(lie.x, lie.z)).sqrMagnitude).First();
        float lit = (float)typeof(Holding).GetMethod("Sunlit", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(holding, new object[] { lie, life.Sunward });
        Debug.Log($"WALK pool {node.s:0} m below the fall, {node.deep:0.00} deep, {node.speed:0.00} m/s; {Flat2(stand - camper.fire.transform.position):0} m from the fire; fish {Flat2(lie - stand):0.0} m from the stand, ring {Flat2(lands - stand):0.0}; sunlit {lit:0.00}; sun {life.Sunward}");
        Holding.Group Its() => holding.groups.Find(g => g.noon);
        string Fish() => Its() is { } g && g.fish.Count > 0 ? $"{g.who.name} {g.fish[0].kg:0.00} kg, {g.fish[0].body.Length * 100:0} cm, {g.fish[0].doing}, alarm {g.fish[0].alarm:0.00}, seen {g.fish[0].sight.seen:0.00}, lit {g.fish[0].lit:0.00}, eyed {g.fish[0].eyed:0.0} s, {Vector3.Distance(g.fish[0].at, cam.transform.position):0.0} m off, on the screen {cam.WorldToViewportPoint(g.fish[0].at)}" : "none";
        // How long the ring is reckoned (Guide.Reckon), frame by frame, from as far off as that begins; and whether one can stand where it says.
        player.transform.position = stand + Vector3.ProjectOnPlane(stand - lie, Vector3.up).normalized * 28;
        var reckon = typeof(Guide).GetMethod("Reckon", BindingFlags.NonPublic | BindingFlags.Instance);
        var took = new System.Collections.Generic.List<double>(); var watch = new System.Diagnostics.Stopwatch();
        while (Of2(guide, "Leads") == null && took.Count < 2000) { watch.Restart(); reckon.Invoke(guide, null); took.Add(watch.Elapsed.TotalMilliseconds); }
        Debug.Log($"WALK reckoned in {took.Count} frames, {took.Count / 60f:0.00} s at 60; first {took[0]:0.00} ms, the longest after it {took.Skip(1).DefaultIfEmpty().Max():0.00}, mean {took.Average():0.00}, all {took.Sum():0.0}; Noon.Lie {lie:F2}, runs {-Noon.Face:F3}");
        if (Of2(guide, "Leads") is not ValueTuple<Vector3, Vector3> post) { Debug.Log("WALK WRONG: no ring"); Close(); return; }
        float High(Vector3 p) => ground.SampleHeight(p) + ground.transform.position.y;
        float slope = Enumerable.Range(0, 8).Max(i => Mathf.Abs(High(post.Item1 + Quaternion.Euler(0, i * 45, 0) * Vector3.forward * 0.5f) - High(post.Item1))), over = Brook.Level(post.Item1) - High(post.Item1);
        Debug.Log($"WALK stand {Flat2(post.Item1 - stand):0.00} m behind the old one, {post.Item1:F2}: slope {slope:0.00} in half a metre, water over it {over:0.00}, over the pool {High(post.Item1) - lie.y:0.00}, something in the way {string.Join(", ", Physics.OverlapCapsule(post.Item1 + Vector3.up * 0.6f, post.Item1 + Vector3.up * 1.7f, 0.35f).Select(c => c.name))}; fish {Flat2(lie - post.Item1):0.0} m off, ring {Flat2(post.Item2 - post.Item1):0.0}");
        (stand, lands) = post;
        var camp = Vector3.ProjectOnPlane(camper.fire.transform.position - stand, Vector3.up).normalized;
        var away = Vector3.ProjectOnPlane(stand - lands, Vector3.up).normalized;
        Stand(stand + (camp + away).normalized * 32, stand); Play(1); Debug.Log($"WALK from 32 m: {Fish()}");
        Walk(stand, 0.3f); Says("walked to the stand"); Debug.Log($"WALK there: {Fish()}");
        Look(lands + away * 1.5f); float came = clock;
        Until(() => Noon.Spotted, 12); Debug.Log($"WALK made out after {clock - came:0.0} s: {Fish()}");
        // Time.time stands still here and no mark of Glow.Note goes by itself: those of the steps before are taken away.
        void Unmark() => ((System.Collections.IList)typeof(Glow).GetField("noted", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null)).Clear();
        Stand(stand + away * 4, lands); Unmark(); Play(0.5f); Shot("d0-stand"); Stand(stand, lands); Look(lands + away * 1.5f); Play(1);
        for (int i = 0; i < 10; i++) { Unmark(); Play(0.3f); Shot($"d1-marks{i}"); }
        Settings.Now.guide = 0;
        for (int i = 0; i < 10; i++) { Play(0.3f); Shot($"d2-bare{i}"); Debug.Log($"WALK bare{i}: {Fish()}"); }
        Settings.Now.guide = 2; Play(8); Says("watched");
        void Throw(Vector3 to)
        {
            Look(to); angler.Hold = true; Until(() => angler.Loop.Ripe, 4); Play(0.3f); angler.Hold = false; Play(0.1f); Until(() => !angler.Loop.Casting, 8);
        }
        Vector3 Ring() => (Vector3)Of2(guide, "Ring");
        void Again() { foreach (var g in holding.groups) g.back = 0; Memory.All.Clear(); Stand(stand + away * 6, lands); Play(4); foreach (var g in holding.groups) foreach (var f in g.fish) (f.alarm, f.turned) = (0, 0); }
        // Thrown as told, six times, and not struck at: how many drift through the window of the fish (Lead, Wary.InLane).
        int through = 0;
        for (int i = 0; i < 6; i++)
        {
            if (Its() is not { fish: { Count: > 0 } } its || its.fish[0].doing != Holding.Doing.Idle) { Again(); Stand(stand, lands); Play(2); its = Its(); }
            if (its == null || its.fish.Count == 0) { Debug.Log("WALK WRONG: no fish to throw to"); break; }
            var ring = Ring(); (its.fish[0].alarm, its.fish[0].turned) = (0, 0);
            Throw(guide.Mark("던질 곳") ?? ring);
            var fell = angler.Loop.Fly; float nearest = 99, dragged = 0, line = 99, first = 99; int strip = 0; var fear = its.fish[0].fright.Worst; bool passed = false, taken = false;
            Until(() =>
            {
                for (int k = 0; angler.LineAt(k, out var q); k++) line = Mathf.Min(line, Flat2(q - lie));
                if (first == 99) first = line; // as it comes down, and not only afterwards
                if (i == 0 && strip++ % 30 == 0 && strip < 300) Shot($"d3-cast{strip / 30}");
                if (its.fish.Count > 0 && its.fish[0].fright.Worst is not Fear.None and var why) fear = why;
                if (angler.Pursuit != null) return taken = passed = true;
                if (angler.Worked is not { } at) return false;
                nearest = Mathf.Min(nearest, Flat2(at - lie)); dragged = Mathf.Max(dragged, angler.Dragging);
                passed |= Wary.InLane(at - lie, its.face) && angler.Dragging <= 0.35f && its.fish[0].alarm <= Wary.Uneasy;
                return false;
            }, 9);
            if (passed) through++;
            Debug.Log($"WALK cast {i}: ring {Flat2(ring - lie):0.0} m from the fish and {Flat2(ring - stand):0.0} from the stand, fell {Flat2(fell - ring):0.0} m from the ring; came within {nearest:0.0} m, passed {passed}, fish came {taken}, drag {dragged:0.00}; fell {Vector3.Dot(fell - lie, Noon.Face):0.0} above it and {Vector3.Cross(Noon.Face, fell - lie).y:0.0} aside, line within {first:0.00} as it came down and {line:0.00} at the least, frightened most by {fear}, fled {Noon.Fled}; {Fish()}");
            if (taken) { Until(() => angler.Pursuit == null, 12); Play(1); }
        }
        Debug.Log($"WALK {through} of 6 through the window");
        foreach (var way in new[] { Tackle.Lure, Tackle.Float }) { angler.TakeUp(way, true); Play(2); Debug.Log($"WALK {way}: ring {(Of2(guide, "Leads") is ValueTuple<Vector3, Vector3> at ? $"{Flat2(at.Item2 - lie):0.0} m from the fish, {Flat2(at.Item2 - at.Item1):0.0} from the stand" : "none")}"); }
        angler.TakeUp(Tackle.Fly, true); Play(2);
        Debug.Log($"WALK landed: {string.Join(", ", Angler.Catches.Select(c => $"{c.kind} {c.kg:0.000}"))}; told: {Noon.Told(n, Angler.Catches)}");
        NotebookCheck.Picture(player.GetComponent<LastPage>(), root => typeof(Notebook).GetMethod("Draw", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(player.GetComponent<Notebook>(), new object[] { root, 0 }), folder + "/d5-page.jpg");
        if (!frights) { Close(); return; }
        // Frightened: another day's fish, each way once.
        do n++; while (!Noon.Fine(n));
        Stand(stand + away * 45, stand); At(7); At(12); Stand(stand + away * 14, stand); Play(1); Debug.Log($"WALK another day at once: {Fish()}"); Until(() => Its() is { } c && c.fish.Count > 0 && c.fish[0].doing == Holding.Doing.Idle, 40); Debug.Log($"WALK another day: {Fish()}"); Says("another day");
        void Fright(string what, Action does) { Again(); Debug.Log($"WALK {what}: {Fish()}"); does(); Until(() => Noon.Fled, 3); Says(what + (Noon.Fled ? " bolted" : " stayed")); Debug.Log($"WALK {what} written: {Diary.Seen.FindLast(s => s.what.StartsWith("shy ")).what}"); }
        void Go(Vector3 to, float pace) { for (int i = 0; i < 60 * 12 && !Noon.Fled; i++) { var way = Vector3.ProjectOnPlane(to - player.transform.position, Vector3.up); if (way.magnitude < 0.3f) return; Stand(player.transform.position + way.normalized * pace * Dt, to); Play(Dt * 0.5f); } }
        Fright("run", () => { Stand(stand + away * 8, lie); Go(lie, 6.2f); });
        Fright("steps", () => { Stand(stand + away * 2, lie); Go(stand - away * 4, 2.4f); });
        Shot("d4-fled");
        Fright("line", () => { Stand(stand, lands); Play(1); Throw(lie - Noon.Face * -2.5f); });
        Fright("wade", () => { Stand(stand, lie); Go(lie, 1.4f); Debug.Log($"WALK waded to {Flat2(lie - player.transform.position):0.0} m from it, {Brook.Level(player.transform.position) - player.transform.position.y:0.00} deep"); });
        // The shadow is under a metre long at noon and longest at the end of the hours; crept, so that the steps are not what it hears.
        At(15.3); var sunny = Vector3.ProjectOnPlane(life.Sunward, Vector3.up).normalized;
        Fright("shadow", () => { Stand(lie + sunny * 6, lie); Go(lie, 0.4f); Debug.Log($"WALK crept to {Flat2(lie - player.transform.position):0.0} m from it, sun {life.Sunward}, over it {angler.Shaded(lie)}, {Brook.Level(player.transform.position) - player.transform.position.y:0.00} deep"); });
        At(12.5);
        Fright("splash", () => { Stand(stand, lands); angler.TakeUp(Tackle.Float, true); Play(2); for (int i = 0; i < 3 && !Noon.Fled; i++) { Look(lie); angler.Hold = true; Until(() => angler.Lands is { } at && Vector3.ProjectOnPlane(at - lie, Vector3.up).magnitude < 0.8f, 3); angler.Hold = false; Until(() => angler.InWater, 5); Play(1); } });
        Close();
    }
    static float Flat2(Vector3 v) => new Vector2(v.x, v.z).magnitude;

    static void Set(object on, string field, object to) => on.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(on, to);
    static object Of2(object on, string property) => on.GetType().GetProperty(property, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(on);

    static void Close() { ByPad(false); Step("the end"); hours = 0; Settings.Now.guide = 2; Debug.Log($"WALKED {Path.GetFullPath(folder)}"); }

    static void Dusk(int part, int guided)
    {
        float from = part == 1 ? 18.5f : part == 2 ? 19.17f : 20.33f;
        Vector3 fire = Evening(from, guided), pile = camper.woodpile.position, bank = Bank;
        string shot = (part == 1 ? "b" : part == 2 ? "r" : "n") + (guided == 0 ? "-bare-" : "");
        void Lies(string what, Vector3 p) { var d = Vector3.ProjectOnPlane(p - player.transform.position, Vector3.up); Debug.Log($"WALK lies: {what} {d.magnitude:0.0} m off, {Vector3.SignedAngle(player.transform.forward, d, Vector3.up):0} degrees aside"); }
        void Wood()
        {
            Walk(pile, 1.3f); Look(pile + Vector3.up * 0.2f); Await("장작 들기", 20); Play(0.1f, true); Step("log in hand"); Play(1.5f);
            Walk(fire, 1.5f); Look(fire + Vector3.up * 0.2f); Await("장작 넣기", 20); Play(0.1f, true); Step("log laid");
        }
        if (part == 1)
        {
            // The fish has gone back; the next should be better: something alive for the hook.
            Stand(bank, fire); player.GetComponent<Forage>().Follow(int.MaxValue); Physics.SyncTransforms(); Play(20); Step("thinks of bait");
            if (guide.Where(Goals.Bait) is not { } lid) { Debug.Log("WALK no bait anywhere"); return; }
            Lies("the nearest lid from the bank", lid); Lies("the fire", fire);
            foreach (var f in player.GetComponent<Forage>().Around.Where(f => Baiting.Is(f.food)).OrderBy(f => (f.at - player.transform.position).sqrMagnitude).Take(6)) Lies(f.food + (f.lid ? " under a lid" : ""), f.at);
            Look(lid + Vector3.up * 0.2f); Play(4); Shot(shot + "1-from-bank");
            Walk(lid, 9); Look(lid + Vector3.up * 0.1f); Play(4); Step("nine metres before it"); Shot(shot + "2-near", guided > 0);
            Walk(lid, 1.3f); Look(lid); Await("들춰 보기", 10); Play(0.1f, true);
            Play(12); Step("bait in the pouch"); Play(12);
            // Threaded (the pouch itself is TacklePlay's), and thrown at the ring: held until the two meet.
            angler.PutOn(Food.Worm); player.GetComponent<Pouch>().Spend(Food.Worm); Play(1); Step("on the hook");
            Walk(bank, 1); Shore(); Play(2); Look((Vector3)Of(guide, "lands") + Vector3.up); Play(1); Step("before the throw");
            angler.Hold = true; Until(() => angler.Lands is { } at && Vector3.ProjectOnPlane(at - (Vector3)Of(guide, "lands"), Vector3.up).magnitude < 1.2f, 4); Shot(shot + "3-meet"); angler.Hold = false; Until(() => angler.InWater, 5); Play(1.5f); Step("thrown"); Shot(shot + "4-thrown"); Play(6);
        }
        else if (part == 2)
        {
            Stand(bank, fire); camper.GiveFish(0.6f, "무지개송어"); Step("in the bag"); Play(6);
            Walk(fire, 2.2f); Step("by the hearth"); Play(3); Lies("the woodpile", pile);
            if (camper.fire.Sim.Logs.Count == 0) Wood();
            Walk(fire, 1.5f); Look(fire + Vector3.up * 0.2f); Await("불 붙이기", 20); Play(0.1f, true); Play(1.6f); Step("match");
            Await("물고기 굽기", 30); Play(0.1f, true); Step("on the stick"); Play(10);
            // By the words alone, as they come; what the fish shows at that moment is in the picture.
            int turned = 0; bool half = false, almost = false;
            string Heard() { var c = camper.Cooking; bool l = c.Left.Temperature > c.Right.Temperature; var d = l ? c.Left : c.Right; return $"cooked {d.Cooked:0.00} brown {d.Brown:0.00}, sizzle {c.Sizzle(l):0.00}, crackle {camper.Charring:0.00}, tail {FishBend.Shrunk(c):0.00}"; }
            Until(() =>
            {
                var c = camper.Cooking;
                if (c == null) return true;
                if (!half && line.Contains("반쯤")) { half = true; Step("half done: " + Heard()); Shot(shot + "1-half"); }
                if (!almost && Mathf.Max(c.Left.Cooked, c.Right.Cooked) > 0.66f) { almost = true; Step("almost: " + Heard()); Shot(shot + "2-almost"); }
                if (line.Contains("다가서세요")) { Walk(fire, 1.15f); Look(fire + Vector3.up * 0.2f); }
                if (line.Contains("낮춰")) Wheel(-1);
                if (line.Contains("뒤집으세요")) { Play(1.2f); Step("to be turned: " + Heard()); if (turned++ == 0) Shot(shot + "3-turn"); Play(1.45f, turn: true); Step("turned"); Play(1); }
                return line.StartsWith("다 익었");
            }, 420);
            Step("told it is done: " + Heard()); if (Until(() => line.Contains("타기 직전"), 90)) { Play(1.2f); Step("about to burn: " + Heard()); } Shot(shot + "4-burning"); Play(0.1f, true); Until(() => camper.Cooking == null, 12); Step("eaten"); Play(30);
        }
        else
        {
            Keep("ate"); foreach (var log in camper.fire.Sim.Logs) (log.Burnt, log.Caught) = (0.6f, 1);
            camper.fire.Sim.Light();
            var lamp = player.GetComponent<Lantern>().lantern;
            // As the evening left it: lit when one went to the water (Lantern.Leave).
            Stand(lamp.position + (bank - lamp.position).normalized * 3, fire); Play(1); Stand(bank, fire); Play(1);
            Stand(fire + (bank - fire).normalized * 1.6f, fire); Play(8); Step("after the meal");
            Lies("the lantern", lamp.position); Lies("the bed", guide.Where(Goals.Bed).Value); Shot(shot + "1-after-meal"); Play(12);
            Walk(lamp.position, 1.4f); Look(lamp.position + Vector3.up * 0.12f); Await("등불 들기", 10); Play(0.1f, true); Step("lantern in hand"); Play(1);
            Walk(bank, 0.6f); Shore(); var ahead = player.transform.forward; Look(player.transform.position + ahead * 1.2f); Play(1); Play(0.1f, true); Step("lantern set down");
            Look(player.transform.position + ahead * 20 + Vector3.up); Play(20);
            Angler.Catches.Add(new Catch { kind = "잉어", kg = 1.1f, where = "동쪽 물가", hours = Day.Clock, by = "worm" }); Step("one caught by night"); Play(20);
            // Up again, and back to the tent, as the words say.
            var bed = guide.Where(Goals.Bed).Value;
            Look(lamp.position + Vector3.up * 0.12f); Walk(lamp.position, 1.4f); Await("등불 들기", 10); Play(0.1f, true); Play(1); Look(bed + Vector3.up); Lies("the bed from the bank", bed); Lies("the fire from the bank", fire); Play(5); Step("the way back"); Shot(shot + "2-way-back");
            Walk(bed, 7); Play(1); Step("seven metres before the bed"); Shot(shot + "3-tent");
            Walk(bed, 2.6f); Look(player.transform.position + player.transform.right * 1.2f); Play(1); Play(0.1f, true); Play(1); Step("lantern in the camp");
            Walk(bed, 1.6f); Look(bed + Vector3.up * 0.1f); Await("눕기", 10); Shot(shot + "4-bed"); Play(0.1f, true); Step("down"); Await("까지 자기", 10); Play(0.1f, true); Step("asleep"); Play(14); Step("awake");
        }
        Step("the end"); hours = 0;
        Settings.Now.guide = 2;
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// From the first fish kept to the first meal and the notebook, by one who does what the words say and nothing else; then a second fish over a fire that burns low. Tools/unity.sh WalkCheck.FirstMeal "WALKED". The words with their seconds are in the log ("WALK line", "WALK corner").
    public static void FirstMeal() => Meal(true);
    /// Only its beginning: the fish over a fresh fire, and the wheel all the way up. Tools/unity.sh WalkCheck.FreshFire "WALKED".
    public static void FreshFire() => Meal(false);
    static void Meal(bool whole)
    {
        (W, H) = (2560, 1440);
        Begin(18.1f);
        foreach (var key in new[] { "cast", "float", "hooked", "release", "walk", "to water" }) Hint.First(key);
        Angler.Catches.Add(new Catch { kind = "무지개송어", kg = 0.6f, where = "동쪽 물가", hours = 18, by = "worm" });
        Keep("cast");
        Vector3 fire = camper.fire.transform.position, pile = camper.woodpile.position, bank = guide.Where(Goals.Bank) ?? player.transform.position;
        Stand(bank, fire + Vector3.up * 0.3f);
        camper.GiveFish(0.6f, "무지개송어"); Step("in the bag"); Play(6);
        void Wood()
        {
            Walk(pile, 1.3f); Look(pile + Vector3.up * 0.2f); Await("장작 들기", 20); Play(0.1f, true); Play(1.5f); Said("log in hand");
            Walk(fire, 1.5f); Look(fire + Vector3.up * 0.2f); Await("장작 넣기", 20); Play(0.1f, true); Step("log laid"); Play(3); Said("log laid");
        }
        Walk(fire, 1.6f); Look(fire + Vector3.up * 0.2f); Play(5); Said("before the hearth");
        if (camper.fire.Sim.Logs.Count == 0) Wood();
        Await("불 붙이기", 20); Play(0.1f, true); Play(3); Said("matches"); if (!Await("물고기 굽기", 12)) { Look(fire + Vector3.up * 0.2f); Await("물고기 굽기", 12); } Play(0.1f, true); Play(2); Said("on the stick");
        if (!whole) { Shot("m0-fresh"); Heat("fresh"); }
        Play(8); Shot("m1-held"); Wheel(10); Play(8); Heat("raised by ten notches"); Shot("m2-high"); if (!whole) { Play(25); Heat("half a minute on"); Shot("m3-later"); Debug.Log($"WALKED {Path.GetFullPath(folder)}"); return; } Wheel(-10); Play(8); Heat("back again");
        Grill(null);
        Until(() => camper.Cooking == null, 12); Step("eaten");
        for (int i = 0; i < 8; i++) { Play(4); Said("after the meal"); if (line.Contains("수첩")) break; }
        // The second one over the coals alone: E beside the fire while it is raw, then three steps off, then turned and eaten as the words say.
        void Second(string what) { camper.GiveFish(0.6f, "무지개송어"); Look(fire + Vector3.up * 0.2f); Await("물고기 굽기", 30); Play(0.1f, true); Step(what); }
        Second("second on the stick");
        foreach (var log in camper.fire.Sim.Logs) log.Burnt = 0.97f;
        Play(12); player.transform.Rotate(0, 90, 0); Play(1); Said("looks aside"); Play(0.1f, true); Play(1); Must(camper.Cooking != null, "raw it is not eaten");
        var half = camper.Cooking; Heat("before it is put down");
        Stand(fire + (player.transform.position - fire).normalized * 3, fire + Vector3.up * 3); Play(1.5f); Said("three steps off"); Play(0.1f, true); Play(1); Must(camper.Cooking == null && camper.FishInBag == 1, "the stick put down, the fish in the bag");
        Play(20); Walk(fire, 2.2f); Look(fire + Vector3.up * 0.2f); Await("마저 굽기", 30); Play(0.1f, true); Step("on the stick again");
        Must(camper.Cooking == half && half.Right.Cooked > 0.05f && half.Right.Temperature < 40, "it goes on as far done as it was, and has cooled"); Play(8); Heat("2.2 m from the fire"); Shot("m3-far");
        Grill(null); Until(() => camper.Cooking == null, 12); Play(6);
        // The third over what is left of it: wood, and on.
        if (camper.FishInBag == 0) Second("third on the stick");
        Grill(null); Heat("burnt low"); Shot("m4-low"); if (camper.Cooking != null) { Play(0.1f, true); Play(1); Said("stick put down"); Wood(); Await("마저 굽기", 30); Play(0.1f, true); Step("again");
        Grill(null); } Until(() => camper.Cooking == null, 12); Play(6); Step("the end");
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    static string Goal => ((Goals.Goal)Of(guide, "goal")).words;
    static void Step(string what)
    {
        Debug.Log($"WALK step {clock,6:0.0} s, {Day.Hour:00.00} h: {what} [{Goal}]");
        if (!life) return;
        var midges = life.Get<Midges>();
        var (at, shown, dark) = ((Vector3[])Of(midges, "middle"), (float[])Of(midges, "shown"), (bool[])Of(midges, "drowned"));
        Debug.Log($"WALK midges (now {life.Now:0}, lamp {Lamplight.Set}, lit {(bool)Lamplight.Lit}, sun {life.Sunward}) " + string.Join(", ", at.Select((m, i) => $"{(m - cam.transform.position).magnitude:0} m off, {Vector3.Angle(Vector3.ProjectOnPlane(m - cam.transform.position, Vector3.up), Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up)):0} degrees aside, {shown[i]:0.0}{(dark[i] ? " before a hill" : "")}")));
    }

    /// On foot, the eyes on what is walked to.
    static void Walk(Vector3 to, float near)
    {
        for (int i = 0; i < 60 * 240; i++)
        {
            var way = Vector3.ProjectOnPlane(to - player.transform.position, Vector3.up);
            if (way.magnitude < near) return;
            Stand(player.transform.position + way.normalized * 2.2f * Dt, to);
            Play(Dt * 0.5f);
        }
    }

    /// Waits for words that hold `part`, then reads them.
    static bool Await(string part, float longest) { bool came = Until(() => line.Contains(part), longest); if (!came) Step($"never read \"{part}\", but \"{line}\"; the eyes rest on {(Physics.SphereCast(cam.transform.position, 0.07f, cam.transform.forward, out var on, 3) ? $"{on.collider.name} of {on.collider.transform.root.name} {on.distance:0.0} m off" : "nothing")}"); Play(1.2f); return came; }

    static void Through(int guided)
    {
        (W, H) = (2560, 1440);
        Begin(19);
        Save.Clock = () => Day.Clock;
        Wildlife.Hour = () => Day.Hour;
        life = Object.FindAnyObjectByType<Wildlife>();
        life.Begin();
        hours = 19;
        Settings.Now.guide = guided; // in memory only
        Angler.Catches.Add(new Catch { kind = "무지개송어", kg = 0.6f, where = "동쪽 물가", hours = 18.9, by = "worm" });
        Keep("cast");
        foreach (var key in new[] { "cast", "float", "hooked", "release", "notebook", "walk" }) Hint.First(key);
        Vector3 fire = camper.fire.transform.position, pile = camper.woodpile.position, bank = ((Vector3?)typeof(Guide).GetMethod("Bank", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(guide, null)).Value;
        string shot = guided == 0 ? "f" : "e";
        Stand(bank, fire);
        camper.GiveFish(0.6f, "무지개송어");
        Step("in the bag"); Play(4);
        Walk(fire, 2.2f); Step("by the fire"); Play(3);
        if (camper.fire.Sim.Logs.Count == 0)
        {
            Walk(pile, 1.3f); Look(pile + Vector3.up * 0.2f);
            Await("장작 들기", 20); Play(0.1f, true); Step("log in hand"); Play(1);
            Walk(fire, 1.5f); Look(fire + Vector3.up * 0.2f);
            Await("장작 넣기", 20); Play(0.1f, true); Step("log laid");
        }
        Walk(fire, 1.5f); Look(fire + Vector3.up * 0.2f);
        Await("불 붙이기", 20); Play(0.1f, true); Step("match");
        Await("물고기 굽기", 30); Play(0.1f, true); Step("on the stick");
        Grill(guided == 0 ? null : shot);
        Until(() => camper.Cooking == null, 12); Step("eaten");
        Play(25);
        Step("evening begins"); if (guided != 0) Shot(shot + "4-after");
        Walk(bank, 1.2f); Shore(); Step("at the water"); Play(40); if (guided == 0) Shot(shot + "4-water");
        // The lantern to the water.
        var lamp = player.GetComponent<Lantern>().lantern;
        Walk(lamp.position, 1.4f); Look(lamp.position + Vector3.up * 0.12f);
        Await("등불 들기", 10); Play(0.1f, true); Step("lantern in hand"); Play(1);
        Walk(bank, 0.6f); Step("lantern at the water"); Play(6);
        Shore(); var ahead = player.transform.forward;
        Look(player.transform.position + ahead * 1.2f); Play(1); Play(0.1f, true); Step("lantern set down");
        Look(player.transform.position + ahead * 20 + Vector3.up); Play(20); Step("by the lantern"); if (guided != 0) Shot(shot + "5-lantern");
        Bite(null, null); Play(1); Land(); Step("caught by night"); Play(20);
        angler.Reel = true; Until(() => angler.Sim.LineLength < 1.15f, 40); Play(0.2f); angler.Reel = false;
        var bed = guide.Where(Goals.Bed).Value;
        Look(lamp.position + Vector3.up * 0.12f); Walk(lamp.position, 1.4f); Await("등불 들기", 10); Play(0.1f, true); Look(bed); Play(8); Step("the way back"); if (guided == 0) Shot(shot + "5-back");
        Walk(bed, 3); Look(player.transform.position + player.transform.right * 1.2f); Play(1); Play(0.1f, true); Play(1); Step("lantern in the camp");
        Walk(bed, 1.6f); Look(bed + Vector3.up * 0.1f); Await("눕기", 10); Play(0.1f, true); Step("down");
        Await("까지 자기", 10); Play(0.1f, true); Step("asleep"); Play(14); Step("awake"); if (guided == 0) Shot(shot + "6-awake");
        Play(12); player.GetComponent<Sleeper>().Tick(Dt, new Chore.Press { leave = true }); Play(4); Step("up"); player.GetComponent<Forage>().Follow(int.MaxValue); Physics.SyncTransforms(); Play(20);
        if (guide.Where(Goals.Bait) is { } lid)
        {
            Debug.Log($"WALK bait {Vector3.ProjectOnPlane(lid - player.transform.position, Vector3.up).magnitude:0} m off at {lid}, {Vector3.ProjectOnPlane(lid - fire, Vector3.up).magnitude:0} m from the fire, {Vector3.ProjectOnPlane(lid - bank, Vector3.up).magnitude:0} m from the bank");
            Walk(lid, 6); Look(lid); Play(1); if (guided == 0) Shot(shot + "7-bait");
            Walk(lid, 1.2f); Look(lid); Await("들춰 보기", 10); Play(0.1f, true); Play(12); Step("turned over");
        }
        Play(20);
        Step("the end"); hours = 0;
        Settings.Now.guide = 2;
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// The second day: from the tent to the brook and the first cast there, straight along the mark by one who does what the corner says, or without marks along the path. Four pictures each. Tools/unity.sh WalkCheck.BrookMarks "WALKED", WalkCheck.BrookBare "WALKED".
    public static void BrookMarks() => ToBrook(2);
    public static void BrookBare() => ToBrook(0);
    /// The same with the fly rod in the hand.
    public static void BrookFly() => ToBrook(2, 1);
    static void ToBrook(int guided, int which = 2)
    {
        (W, H) = (2560, 1440);
        Begin(6.2f);
        var paths = LandCheck.Paths(); // from the camp, where the player still stands
        Save.Clock = () => Day.Clock; Wildlife.Hour = () => Day.Hour;
        life = Object.FindAnyObjectByType<Wildlife>(); life.Begin(); hours = 30.2;
        Settings.Now.guide = guided; // in memory only
        foreach (double at in new[] { 18.9, 20.6 }) Angler.Catches.Add(new Catch { kind = "무지개송어", kg = 0.6f, where = "동쪽 물가", hours = at, by = "worm" });
        Keep("cast", "ate", "bait", "slept");
        foreach (var key in new[] { "cast", "float", "hooked", "release", "notebook", "walk", "bait", "woke", "fed", "night", "bed" }) Hint.First(key);
        Vector3 bed = guide.Where(Goals.Bed).Value, bank = ((Vector3?)typeof(Guide).GetMethod("Bank", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(guide, null)).Value;
        string shot = guided == 0 ? "j" : which == 1 ? "i" : "k";
        var brook = guide.Where(Goals.Stream).Value;
        // As PlacesBuilder lays it: the brook's path, then up along the bank on the camp's side to the pool.
        var trail = paths["brook"].ToList();
        int ends = trail.Count - 1;
        for (int i = Brook.Down.Length - 32; i > 0 && (Brook.Down[i].at - Flat(brook)).magnitude > 1.5f; i -= 2)
        {
            var side = new Vector2(-Brook.Down[i].along.y, Brook.Down[i].along.x);
            trail.Add(Brook.Down[i].at + side * ((Brook.Down[i].half + 6) * Mathf.Sign(Vector2.Dot(side, Flat(camper.fire.transform.position) - Brook.Down[i].at))));
        }
        trail.Add(Flat(brook));
        Stand(bed + (bank - bed).normalized * 3, bank); Step("before the tent"); Play(12);
        // Without the corner by what the line says.
        if (guided > 0 || line.Contains("받침") || Hint.Told("brook rods"))
        {
            var rod = player.GetComponent<Rods>().resting[2].transform.position;
            Look(rod); Play(2); Said("the rods from the tent"); Walk(rod, 1.6f); Look(rod + Vector3.down * 0.5f); Play(3); Step("at the rods"); TakeRod(which); Step($"{angler.Way} in hand"); Play(8);
        }
        if (guided > 0) Look(guide.Mark(Goals.Stream).Value + Vector3.up * 2); else { Stand(new Vector3(trail[3].x, 0, trail[3].y), new Vector3(trail[14].x, player.transform.position.y + 1.2f, trail[14].y)); }
        Play(3); Shot(shot + "1-from-the-camp");
        if (guided > 0)
        {
            player.GetComponent<SketchMap>().Glance(); GuideCheck.Page(player.GetComponent<SketchMap>(), guide, $"{folder}/{shot}3-map.jpg");
            var took = System.Diagnostics.Stopwatch.StartNew(); guide.Think(); Debug.Log($"WALK thinking {took.Elapsed.TotalMilliseconds:0.00} ms");
            ((System.Collections.IDictionary)Of(guide, "ways")).Clear(); took.Restart(); guide.Think(); Debug.Log($"WALK thinking of a new way {took.Elapsed.TotalMilliseconds:0.00} ms");
        }
        int on = 1;
        float gone = 0, noted = -99, metres = 0; bool half = false;
        while (Flat(player.transform.position - brook).magnitude > 5 && gone < 1200)
            {
                while (on < trail.Count - 1 && (trail[on] - Flat(player.transform.position)).magnitude < 0.4f) on++;
                // With marks towards the mark, wherever it stands, and else along the path.
                var to = (guided > 0 ? Flat(guide.Mark(Goals.Stream).Value) : trail[Mathf.Min(trail.Count - 1, on + 6)]) - Flat(player.transform.position);
                var step = (guided > 0 ? to : trail[on] - Flat(player.transform.position)).normalized * 2.2f * Dt;
                var at = player.transform.position + new Vector3(step.x, 0, step.y);
                float before = player.transform.position.y;
                Stand(at, at + new Vector3(to.x, 0, to.y).normalized * 20 + Vector3.up * 1.2f); Play(Dt * 0.5f);
                gone += Dt; metres += step.magnitude;
                if (metres - noted > 20)
                {
                    noted = metres;
                    var here = Flat(player.transform.position);
                    var near = Brook.Down.OrderBy(k => (k.at - here).sqrMagnitude).First();
                    var path = trail.Min(p => (p - here).magnitude);
                    Debug.Log($"WALK way {metres,4:0} m: mark {(guide.Mark(Goals.Stream) is { } m ? Flat(m - player.transform.position).magnitude : 0):0} m ahead, {Flat(brook - player.transform.position).magnitude:0} m to the pool, {path:0.0} m from the path, {(near.at - here).magnitude:0} m from the nearest water of the brook ({near.deep:0.0} deep), ground {player.transform.position.y:0.0}, rises {(player.transform.position.y - before) / step.magnitude:0.00}; in the way: {string.Join(", ", Physics.OverlapCapsule(player.transform.position + Vector3.up * 0.6f, player.transform.position + Vector3.up * 1.4f, 0.4f).Where(c => !c.transform.IsChildOf(player.transform)).Select(c => c.name))}");
                }
                if (!half && (guided > 0 ? Flat(player.transform.position - brook).magnitude < 110 : on > ends)) { half = true; Step("on the way"); Shot(shot + "2-half-way"); }
            }
        Step("at the pool"); Play(4); if (guided == 0) Shot(shot + "3-pool"); Play(20);
        Step("first cast"); angler.Hold = true; Play(0.2f); angler.Hold = false; Play(3);
        var lies = angler.Way == Tackle.Float ? angler.Sim.FloatPosition : angler.Sim.HookPosition;
        Debug.Log($"WALK cast with {angler.Way}: {Flat(lies - player.transform.position).magnitude:0.0} m off, {(Brook.Down.OrderBy(k => (k.at - Flat(lies)).sqrMagnitude).First() is var n ? $"{(n.at - Flat(lies)).magnitude:0.0} m from the middle of the water, half {n.half:0.0}, deep {n.deep:0.0}" : "")}, aground {angler.Aground}, shallow {angler.TooShallow}");
        Shot(shot + "4-cast"); Play(25);
        Step("the end"); hours = 0;
        Settings.Now.guide = 2;
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }
    /// Every far place told of, walked to from the camp by its mark alone, two metres at a time: how far, how wet, how far from the path. And the float in the hand when the brook is next, and the map after the first visit there. Tools/unity.sh WalkCheck.FarMarks "WALKED"
    public static void FarMarks()
    {
        (W, H) = (2560, 1440);
        Begin(9);
        Save.Clock = () => Day.Clock;
        Angler.Catches.Add(new Catch { kind = "무지개송어", kg = 0.6f, where = "동쪽 물가", hours = 18.9, by = "worm" });
        Keep("cast", "ate", "bait", "slept", "rod");
        foreach (var key in new[] { "cast", "float", "hooked", "release", "notebook", "walk", "bait", "woke", "fed", "night", "bed", "look round", "run", "map", "rods" }) Hint.First(key);
        var camp = guide.Where("야영지").Value;
        Stand(camp + (guide.Where(Goals.Rest).Value - camp).normalized * 2, guide.Where(Goals.Stream).Value);
        TakeRod(2); Play(2); player.GetComponent<Rods>().Swap(); Until(() => angler.Way == Tackle.Float && angler.Idle, 6); Step("the float in the hand again"); Play(1); Look(guide.Mark(Goals.Stream).Value + Vector3.up * 2); Play(2.5f); player.GetComponent<SketchMap>().Glance(); GuideCheck.Page(player.GetComponent<SketchMap>(), guide, $"{folder}/w1-map-at-the-camp.jpg");
        var paths = guide.trails.SelectMany(t => t.at).ToArray();
        int On(Vector2 p) => Enumerable.Range(0, guide.trails.Length).OrderBy(t => guide.trails[t].at.Min(q => (q - p).sqrMagnitude)).First();
        // These two are put on the map by their own Start, which does not run here.
        SketchMap.Place("산정 호수", new Vector3(Tarn.Centre.x, Tarn.Level + 1, Tarn.Centre.y), Marks.Tarn, Tarn.Reach + 12, 900);
        SketchMap.Place("산속 온천", new Vector3(Basins.Main.At.x, Basins.Main.Level, Basins.Main.At.y), Marks.Spring, reach: 30, seen: 600);
        foreach (var name in new[] { Goals.Stream, "폭포", "산속 온천", "산정 호수", "잠긴 나무", "바람 고개", "거울 못", "대피소", "북벽" })
        {
            if (guide.Where(name) is not { } place) { Debug.Log($"WALK mark {name}: not awake here"); continue; }
            Stand(camp, place);
            guide.Hear(name);
            var there = Flat(place);
            float metres = 0, wet = 0, off = 0, steep = 0, told = -1, leap = 0; int still = 0; Vector3 worst = default; string leapt = "nowhere", deep = ""; Vector2? was2 = null;
            while (still < 3 && metres < 6000)
            {
                guide.Step(1);
                var here = Flat(player.transform.position);
                if ((there - here).magnitude < 12 || guide.Mark(name) is not { } to) break;
                if (told < 0) told = ((System.Collections.IDictionary)Of(guide, "ways"))[name] is { } led ? (float)led.GetType().GetField("metres").GetValue(led) : 0;
                var step = Vector2.ClampMagnitude(Flat(to) - here, 2);
                still = step.magnitude < 0.2f ? still + 1 : 0;
                float was = player.transform.position.y;
                Stand(player.transform.position + new Vector3(step.x, 0, step.y), to + Vector3.up * 1.2f);
                var p = player.transform.position;
                metres += step.magnitude;
                float up = Mathf.Abs(p.y - was) / Mathf.Max(step.magnitude, 0.1f);
                if (up > steep) worst = p;
                // How far the mark swings round at one step, and between which paths.
                var set = ((System.Collections.IDictionary)Of(guide, "ways"))[name] is { } l ? Flat((Vector3)l.GetType().GetField("to").GetValue(l)) : there;
                if (was2 is { } w && Vector2.Angle(set - Flat(p), w - Flat(p)) is var swing && swing > leap && (w - Flat(p)).magnitude > 8) (leap, leapt) = (swing, $"{p}, {(w - Flat(p)).magnitude:0} m off on path {On(w)} to {(set - Flat(p)).magnitude:0} m off on path {On(set)}");
                if ((there - Flat(p)).magnitude >= 30 && WaterLevel.Still(p) - p.y > Mathf.Max(wet, 0.15f)) deep = $" at {p}";
                was2 = set;
                (wet, off, steep) = ((there - Flat(p)).magnitude < 30 ? wet : Mathf.Max(wet, WaterLevel.Still(p) - p.y), Mathf.Max(off, paths.Min(q => (q - Flat(p)).magnitude)), Mathf.Max(steep, up));
            }
            Debug.Log($"WALK mark {name}: told {told:0} m, walked {metres:0} m, ends {(there - Flat(player.transform.position)).magnitude:0} m from it, in water {wet:0.0} m deep at the most{deep}, {off:0.0} m from the path, {steep:0.0} steep at {worst} ({paths.Min(q => (q - Flat(worst)).magnitude):0.0} m from the path), the mark swings {leap:0} degrees at the most: {leapt}{(still >= 3 ? ", STANDS STILL" : "")}");
            if (name == Goals.Stream) { Stand(place, camp); player.GetComponent<SketchMap>().Glance(); GuideCheck.Page(player.GetComponent<SketchMap>(), guide, $"{folder}/w2-map-at-the-brook.jpg"); }
        }
        Stand(camp, guide.Where(Goals.Stream).Value);
        GuideCheck.Page(player.GetComponent<SketchMap>(), guide, $"{folder}/w3-map-back-at-the-camp.jpg");
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// The mark of a place one was told of a while ago, on the meadow half way to the pass at noon: looked at, and from 20 degrees aside. Tools/unity.sh WalkCheck.Told "WALKED"
    public static void Told()
    {
        (W, H) = (2560, 1440);
        Begin(12);
        Save.Clock = () => Day.Clock;
        Known(); Keep("slept", "rod");
        var pass = guide.Where("바람 고개").Value;
        var at = guide.trails.SelectMany(t => t.at).Where(p => (p - Flat(pass)).magnitude is > 260 and < 300).OrderBy(p => p.x).First();
        Stand(new Vector3(at.x, 0, at.y), pass); guide.Hear("바람 고개"); Play(14);
        var mark = guide.Mark("바람 고개").Value;
        Look(mark + Vector3.up * 2); guide.Settle(false); Play(0.5f); Shot("t1-looked-at");
        Look(player.transform.position + Quaternion.Euler(0, 20, 0) * (mark - player.transform.position) + Vector3.up * 2); guide.Settle(false); Play(0.5f); Shot("t2-aside");
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
    }

    /// Along the brook's path, without marks: which cairn ahead is in sight from every fifth metre, and how tall it stands in a picture 1440 high. Tools/unity.sh WalkCheck.Cairns "WALKED"
    public static void Cairns()
    {
        (W, H) = (2560, 1440);
        Begin(6.6f);
        Save.Clock = () => Day.Clock;
        Settings.Now.guide = 0; // in memory only
        var brook = guide.Where(Goals.Stream).Value;
        // As the marks go: the brook's path and then the fall's, to the pool.
        var net = Of(guide, "net");
        var way = net.GetType().GetMethod("To").Invoke(net, new object[] { Flat(brook) });
        var from = (int?)net.GetType().GetMethod("From").Invoke(net, new[] { way, Flat(guide.Where("야영지").Value) });
        var line = ((System.Collections.Generic.IEnumerable<Vector2>)net.GetType().GetMethod("Points").Invoke(net, new object[] { way, from.Value })).ToList();
        var cairns = Object.FindObjectsByType<Transform>().Where(t => t.name == "cairn" && t.GetComponentInChildren<Renderer>()).Select(t => (t, b: t.GetComponentInChildren<Renderer>().bounds)).ToList();
        float gone = 0, next = 0;
        for (int i = 1; i < line.Count; i++)
        {
            gone += (line[i] - line[i - 1]).magnitude;
            if (gone < next) continue;
            next = gone + 5;
            var ahead = (line[Mathf.Min(line.Count - 1, i + 10)] - line[i]).normalized;
            Stand(new Vector3(line[i].x, 0, line[i].y), new Vector3(line[i].x + ahead.x * 20, 0, line[i].y + ahead.y * 20));
            var eye = player.transform.position + Vector3.up * 1.65f;
            var sight = cairns.Select(c =>
            {
                Vector3 top = c.b.center + Vector3.up * c.b.extents.y * 0.6f, to = top - eye;
                float far = to.magnitude, side = Vector2.Angle(ahead, Flat(to));
                bool open = !Physics.Raycast(eye, to / far, out var hit, far - 0.4f, ~0, QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(c.t);
                return (far, side, open, px: c.b.size.y / far * H / 2 / Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2));
            }).Where(c => c.far is > 4 and < 150 && c.side < 35).OrderBy(c => c.far).ToList();
            var best = sight.FirstOrDefault(c => c.open);
            Debug.Log($"WALK cairn at {gone,4:0} m {line[i]}: " + (best.far > 0 ? $"in sight {best.far:0} m ahead, {best.side:0} degrees aside, {best.px:0} px tall" : "NONE in sight") + $"; hidden nearer: {sight.Count(c => !c.open && (best.far == 0 || c.far < best.far))}");
        }
        Debug.Log($"WALKED {Path.GetFullPath(folder)}");
        Settings.Now.guide = 2;
    }

    static Vector2 Flat(Vector3 p) => new(p.x, p.z);

    static void Wheel(int notches) { for (int i = 0; i < Mathf.Abs(notches); i++) { wheel = Mathf.Sign(notches); Play(Dt * 0.5f); } }
    static void Heat(string what) { var c = camper.Cooking; Step($"{what}: " + (c == null ? "no fish" : $"left {c.Left.Cooked:0.00} {c.Left.Temperature:0} C, right {c.Right.Cooked:0.00} brown {c.Right.Brown:0.00} {c.Right.Temperature:0} C, {(bool)Of(camper, "beyond")} beyond, lift {(float)Of(camper, "lift"):0.00}, flame {camper.fire.Sim.Flame:0.00} coals {camper.fire.Sim.Coals:0.00}, fish {((Transform)Of(camper, "fish")).GetComponent<Renderer>().bounds.center - camper.fire.transform.position}, in the view from {Tall(((Transform)Of(camper, "fish")).GetComponent<Renderer>().bounds)}")); }
    /// Lowest and highest corner of the box, as shares of the picture's height.
    static string Tall(Bounds b) { var ys = Enumerable.Range(0, 8).Select(i => cam.WorldToViewportPoint(b.min + Vector3.Scale(b.size, new Vector3(i & 1, i >> 1 & 1, i >> 2))).y).ToList(); return $"{ys.Min():0.00} to {ys.Max():0.00}"; }

    /// The fish on the stick, turned and taken off as the words say, a little late.
    static void Grill(string shot)
    {
        string was = "";
        float read = 0, from = clock;
        for (float t = 0; t < 420 && camper.Cooking != null; t += Dt)
        {
            Play(Dt * 0.5f);
            var c = camper.Cooking;
            if (line != was) { Debug.Log($"WALK grill {clock - from,5:0.0} s \"{line}\" left {c.Left.Cooked:0.00} brown {c.Left.Brown:0.00} {c.Left.Temperature:0} C, right {c.Right.Cooked:0.00} brown {c.Right.Brown:0.00} {c.Right.Temperature:0} C, flame {camper.fire.Sim.Flame:0.00} coals {camper.fire.Sim.Coals:0.00}"); (was, read) = (line, 0); }
            if ((read += Dt) < 1.2f) continue;
            if (line.Contains("꼬치를 내려놓고")) return;
            if (line.Contains("낮춰")) { Wheel(-1); read = 0.9f; }
            if (line.Contains("다가서세요")) { Vector3 fire = camper.fire.transform.position; Walk(fire, 1.15f); Look(fire + Vector3.up * 0.2f); }
            if (line.StartsWith("다 익었습니다"))
            {
                if (shot != null) Shot(shot + "3-done"); Play(0.1f, true); Step($"eats, {c.Is}"); Play(1.6f); if (shot != null) Shot(shot + "3-eats"); return;
            }
            if (line.Contains("뒤집으세요")) { if (shot != null && c.Left.Cooked < 0.5f != c.Right.Cooked < 0.5f) Shot(shot + "2-turn"); Play(1.45f, turn: true); read = -1; Step("turned"); }
        }
        Step("not done in time");
    }

    /// On the practice cliff, the left hand held out to where there is nothing to hold.
    static void Bare()
    {
        var climber = player.GetComponent<Climber>();
        climber.bot = true;
        foreach (var part in new MonoBehaviour[] { player.GetComponent<Falls>(), climber, player.GetComponent<StandInLegs>() })
            foreach (var call in new[] { "Awake", "OnEnable", "Start" }) part.GetType().GetMethod(call, BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(part, null);
        var cliff = GameObject.Find("Practice cliff").transform;
        bool on = false;
        for (float right = -1.5f; right < 1.6f && !on; right += 0.5f)
            for (float near = 6; near > -6; near -= 0.05f) // walked in until the rock is an arm's length away
            {
                var chest = cliff.TransformPoint(new Vector3(-right, 1.5f, near));
                if (!Physics.Raycast(chest, -cliff.forward, out var wall, 0.75f)) continue;
                if (!Physics.Raycast(chest, Vector3.down, out var floor, 3)) break;
                player.transform.position = floor.point;
                Look(wall.point + Vector3.up * 0.15f);
                on = climber.Take();
                break;
            }
        Debug.Log($"WALK on the wall: {on}");
        void Hang(float seconds, ClimbInput input) { for (float t = 0; t < seconds; t += Dt, clock += Dt) { climber.Tick(Dt, input); hands.Draw(Dt); guide.Step(Dt); if (Words && Words.enabled) Words.Tick(Dt); Follow(); } }
        Hang(3, default);
        for (int i = 0; i < 24; i++)
        {
            climber.Turn(new Vector2(i % 2 == 0 ? 11 : -11 * 0.5f, i % 3 - 1));
            Hang(1.3f, new ClimbInput { Left = true });
            if (Words && ((string)Of(Words, "offer")).StartsWith("여기는 잡을 턱이 없다") && (float)Of(Words, "key") > 0.9f) break;
        }
        player.GetComponent<StandInLegs>().Draw();
        Shot("u5-bare-rock");
    }

    /// One who has landed a trout with the float and eaten it.
    static void Known()
    {
        Angler.Catches.Add(new Catch { kind = "무지개송어", kg = 0.6f, where = "동쪽 물가", hours = 17, by = "worm" });
        Keep("cast", "ate", "bait");
        foreach (var key in new[] { "cast", "float", "hooked", "hooked 2", "release", "notebook", "bait", "walk" }) Hint.First(key);
    }

    /// From the rest in the camp: 1 the fly rod, 2 the lure rod.
    static void TakeRod(int which)
    {
        var rods = player.GetComponent<Rods>();
        var at = rods.resting[which].transform.position;
        Stand(at + (player.transform.position - at).normalized * 1.3f, at); Play(1);
        rods.Use(rods.resting[which].GetComponent<CampSpot>());
        if (film >= 0) { Play(2.5f); Look(guide.Where(Goals.Stream).Value); } // as one does with the rod in the hand
        Play(8); Said("rod " + angler.Way);
    }

    static Stroke.Act Beat => (Stroke.Act)Of(guide, "beat");
    static void Soon(float patience) => typeof(Angler).GetField("patience", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(angler, patience);
    static void Back(float seconds) { angler.Hold = true; Play(seconds); angler.Hold = false; }
    static void Down()
    {
        Play(0.1f); Until(() => !angler.Loop.Casting, 8);
        var l = angler.Loop;
        Debug.Log($"WALK cast down {(l.Fly - player.transform.position).magnitude:0.0} m off, length {l.Length:0.0}, straight {l.Straight:0.00}, loaded {l.Loaded:0.00}, wet {l.Wet}");
        Play(0.7f);
    }

    /// One back and forward stroke, let go a little after the words say so.
    static void Stroked()
    {
        angler.Hold = true;
        for (float t = 0; t < 2.4f && Beat != Stroke.Act.Loose && !(Beat == Stroke.Act.None && t > 1.2f); t += Dt) Play(Dt * 0.5f);
        Play(0.25f); angler.Hold = false; Down();
    }

    /// Until a fish has the fly or the lure in its mouth, thrown again as often as needed; the lure is wound with pauses, as the words say after the first has turned away.
    static bool Taken(float load = 1)
    {
        for (int i = 0; i < 24; i++) // at the brook a fish goes again as often as it comes (LureWhy)
        {
            if (angler.Bare) angler.TakeUp(Tackle.Lure, true);
            if (angler.Way == Tackle.Lure && angler.Sim.LineLength < 4)
            {
                angler.Reel = true; Until(() => angler.Sim.LineLength < 1.15f, 40); Play(0.2f); angler.Reel = false; Play(1);
                angler.Hold = true; if (film < 0) Play(load); else Until(() => angler.Lands is { } at && Vector3.ProjectOnPlane(at - player.transform.position, Vector3.up).magnitude > 7.5f, 2); angler.Hold = false; Play(2);
            }
            else if (angler.Way == Tackle.Fly) { Stroked(); Play(1); }
            for (float t = 0; t < 40 && !(angler.Way == Tackle.Lure && angler.Sim.LineLength < 3); t += Dt)
            {
                if (angler.Pursuit?.State == ChaseState.Taken) { angler.Reel = angler.Hold = false; return true; }
                if (angler.Pursuit == null) Soon(0);
                else if (film >= 0) typeof(Chase).GetField("picky", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(angler.Pursuit, 0f); // the story goes on to a fish
                angler.Reel = angler.Way == Tackle.Lure && !angler.Sim.Stuck; angler.Hold = angler.Reel && t % 0.8f < 0.1f; // as told at the brook
                if (angler.Sim.Stuck && t % 1 < Dt) Press();
                Play(Dt * 0.5f);
            }
            angler.Reel = angler.Hold = false;
        }
        Debug.Log("WALK nothing took it");
        return false;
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
        Shore(); if (Day.Hour > 20 && hours <= 0) Lamp();
        Cast(); Play(3);
        angler.Meet(Species.Of("무지개송어"), 2.2f, 22, angler.Sim.HookPosition + new Vector3(2, -0.5f, 2));
        if (Until(() => angler.Sim.Fish == FishState.Nibbling, 60)) { Play(0.3f); if (nibble != null) Shot(nibble); }
        if (!Until(() => angler.Sim.Fish == FishState.Taking, 60)) return;
        Play(0.35f);
        if (take != null) Shot(take);
        Press();
    }

    /// The reel as the words on the screen ask for it.
    static bool ByTheWords(Func<bool> so, float longest) => Until(() => { if (Asked != Bout.Act.None) angler.Reel = Asked is not (Bout.Act.Let or Bout.Act.Stay or Bout.Act.Break); return so(); }, longest);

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
