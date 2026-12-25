using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// `-tacklecheck <folder> <stage>`: fishes with a fly, a lure or a bait in a built game and writes pictures and report.txt there. Ends by itself within 150 seconds and at the first exception.
public static partial class TacklePlay
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Begin()
    {
        var args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-tacklecheck");
        if (at < 0) return;
        Save.Folder = Path.Combine(args[at + 1], "save");
        var runner = new GameObject("Tackle check").AddComponent<Runner>();
        UnityEngine.Object.DontDestroyOnLoad(runner.gameObject);
        (runner.folder, runner.stage) = (args[at + 1], args[at + 2]);
    }

    partial class Runner : MonoBehaviour
    {
        public string folder, stage;
        readonly StringWriter report = new();
        GameObject player;
        Angler angler;
        Terrain land;
        Transform Eye => Camera.main.transform;
        float Ground(Vector3 p) => land.SampleHeight(p) + land.transform.position.y;
        static WaitForSeconds Wait(float s) => new(s);

        void Log(string text) { report.WriteLine($"{Time.realtimeSinceStartup,6:0.0}  {text}"); File.WriteAllText(Path.Combine(folder, "progress.txt"), report.ToString()); }
        void Expect(bool good, string what) => Log((good ? "ok    " : "WRONG ") + what);
        void End() { File.WriteAllText(Path.Combine(folder, "report.txt"), report.ToString()); Application.Quit(); enabled = false; StopAllCoroutines(); }

        void Update() { if (Time.realtimeSinceStartup > 150) { Log("WRONG out of time"); End(); } }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var image = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), image.EncodeToJPG(88));
            Keep(image);
            Destroy(image);
        }

        /// Contact sheets: every picture at half size, twelve to a sheet.
        Texture2D sheet;
        int kept;
        void Keep(Texture2D image)
        {
            int w = image.width / 2, h = image.height / 2, at = kept++ % 12;
            if (!sheet) sheet = new Texture2D(w * 3, h * 4, TextureFormat.RGB24, false);
            var from = image.GetPixels32();
            var to = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) to[y * w + x] = Color32.Lerp(Color32.Lerp(from[2 * y * image.width + 2 * x], from[2 * y * image.width + 2 * x + 1], 0.5f), Color32.Lerp(from[(2 * y + 1) * image.width + 2 * x], from[(2 * y + 1) * image.width + 2 * x + 1], 0.5f), 0.5f);
            sheet.SetPixels32(at % 3 * w, (3 - at / 3) * h, w, h, to);
            File.WriteAllBytes(Path.Combine(folder, $"sheet-{(kept - 1) / 12}.jpg"), sheet.EncodeToJPG(88));
        }

        void Look(Vector3 at)
        {
            var d = at - Eye.position;
            player.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0);
            player.GetComponent<Walker>().Pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
        }

        IEnumerator Go(Vector3 to, Vector3 look)
        {
            if (!InputPlay.Open(to)) Log($"NOTE {to} is under or inside something");
            to.y = Ground(to) + 0.05f;
            var body = player.GetComponent<CharacterController>();
            var walker = player.GetComponent<Walker>();
            walker.enabled = body.enabled = false;
            player.transform.position = to;
            yield return Wait(0.1f);
            walker.enabled = body.enabled = true;
            yield return Wait(0.4f);
            Look(look);
            yield return Wait(0.3f);
        }

        IEnumerator Click() { angler.Hold = true; yield return null; yield return null; angler.Hold = false; yield return null; }

        IEnumerator Start()
        {
            Application.runInBackground = true;
            Application.logMessageReceived += (text, stack, type) => { if (type is LogType.Exception or LogType.Error) { Log("WRONG " + text + " " + string.Join(" / ", stack.Split('\n').Take(6))); if (type == LogType.Exception) End(); } };
            yield return new WaitForSecondsRealtime(6);
            // Enter on the title: a new journey.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keys = InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(keys, new KeyboardState(Key.Enter)); yield return new WaitForSecondsRealtime(0.1f);
            InputSystem.QueueStateEvent(keys, new KeyboardState()); yield return new WaitForSecondsRealtime(4);
            player = GameObject.Find("Player");
            angler = player.GetComponent<Angler>();
            land = GameObject.Find("Ground").GetComponent<Terrain>();
            angler.bot = true;
            yield return new WaitForSecondsRealtime(3);
            Log($"{Time.unscaledDeltaTime * 1000:0} ms a frame, time scale {Time.timeScale}, rod {angler.enabled}");
            yield return stage switch { "fly" => Fly(false), "pool" => Fly(true), "lure" => Lure(false), "minnow" => Lure(true), "bait" => Bait(), "rods" => Change(), "boat" => Afloat(), "snag" => Snagged(), "release" => Release(), "rises" => Risings(), "reading" => Reading(), _ => Method(stage) };
            End();
        }

        IEnumerator TakeUp(Tackle to)
        {
            Expect(angler.Way == to || angler.Change(to), "change to " + to);
            yield return Wait(0.35f); yield return Shot(to + "-00-change");
            yield return Wait(1.2f);
            Expect(angler.Way == to, "in hand " + to);
            yield return Shot(to + "-01-ready");
        }

        object Of(string field) => typeof(Angler).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(angler);
        void Soon() => typeof(Angler).GetField("patience", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(angler, 0.5f);

        /// What lies far out, through a long lens.
        IEnumerator Near(string name, Vector3 at, float wide = 14)
        {
            var cam = Camera.main;
            var (turn, was) = (cam.transform.localRotation, cam.fieldOfView);
            var walker = player.GetComponent<Walker>();
            walker.enabled = false;
            (cam.transform.rotation, cam.fieldOfView) = (Quaternion.LookRotation(at - cam.transform.position), wide);
            yield return null;
            (cam.transform.rotation, cam.fieldOfView) = (Quaternion.LookRotation(at - cam.transform.position), wide);
            yield return Shot(name);
            (cam.transform.localRotation, cam.fieldOfView) = (turn, was);
            walker.enabled = true;
        }

        IEnumerator Fight(string name)
        {
            float begun = Time.time;
            bool seen = false;
            while (angler.Sim.Fish == FishState.Hooked && Time.time - begun < 70)
            {
                angler.Reel = angler.Sim.Tension < 7;
                if (!seen && Time.time - begun > 2) { seen = true; yield return Shot(name + "-fight"); }
                yield return null;
            }
            angler.Reel = false;
            Expect(angler.Sim.Fish == FishState.Landed, $"landed after {Time.time - begun:0} s: {angler.Note}");
            yield return Wait(1.6f); yield return Shot(name + "-landed");
            int had = player.GetComponent<Camper>().FishInBag;
            bool spared = Species.Of((string)Of("kind"))?.spared == true; // a protected kind cannot be kept: the click lets it go
            yield return Click(); yield return Wait(1);
            Expect(player.GetComponent<Camper>().FishInBag == had + (spared ? 0 : 1), spared ? "a protected fish is not kept" : "kept");
            yield return Shot(name + "-after");
        }

        /// Up the stream, to the middle of the water a full line away, from a bank with no tree within reach of the back cast:
        /// across the brook the fly lands on the far bank, and under trees every cast is spoiled (2026-12-21).
        (Vector2 stand, Vector2 aim, float level, float wide) Bank()
        {
            var woods = FindAnyObjectByType<Wildlife>().Woods;
            var near = new System.Collections.Generic.List<int>();
            bool Clear(Vector2 from, Vector2 to)
            {
                woods.Near(new Vector3(from.x, 0, from.y), 16, near);
                for (float t = 0; t <= 1; t += 0.05f)
                {
                    var p = Vector2.Lerp(from, to, t);
                    if (near.Exists(i => woods.IsTree(i) && Vector2.Distance(new Vector2(woods.At(i).x, woods.At(i).z), p) < 2.5f)) return false;
                }
                return true;
            }
            foreach (var n in Brook.Down.Where(k => k.s is > 200 and < 560 && k.deep > 0.4f))
            {
                var up = Brook.Down.Where(k => k.s < n.s && (k.at - n.at).magnitude > 12).OrderByDescending(k => k.s).FirstOrDefault();
                if (up.half < 1) continue;
                foreach (float side in new[] { 1f, -1f })
                {
                    var foot = n.at + new Vector2(-n.along.y, n.along.x) * (n.half + 0.6f) * side;
                    var back = foot - (up.at - foot).normalized * 13;
                    if (Clear(foot, up.at) && Clear(foot, back)) return (foot, up.at, up.level, up.half * 2);
                }
            }
            return default;
        }

        IEnumerator Fly(bool pool)
        {
            FindAnyObjectByType<Day>().Show(pool ? 18.6 : 12);
            var shore = player.transform.position;
            var target = Brook.Pool; // where the fly is meant to land
            float correct = 0;       // degrees the eye is turned from it, learnt from where the fly fell
            if (pool)
            {
                // At the outer edge of the plunge pool, looking in.
                var p = Brook.Place(5, Brook.PoolOut + Brook.PoolLong + 0.3f);
                yield return Go(new Vector3(p.x, 0, p.y), Brook.Pool);
            }
            else
            {
                var (stand, aim, level, wide) = Bank();
                Expect(stand != default, "a bank of the brook with room for the back cast");
                target = new Vector3(aim.x, level, aim.y);
                yield return Go(new Vector3(stand.x, 0, stand.y), new Vector3(aim.x, level + 0.6f, aim.y));
                Log($"up the stream from {stand} to {aim}, {(aim - stand).magnitude:0.0} m, the water {wide:0.0} m wide there");
            }
            yield return Wait(2);
            yield return TakeUp(Tackle.Fly);
            yield return Cast(true);
            int changes = 0;
            for (int tries = 0; tries < 14; tries++)
            {
                var cast = (FlyLine)Of("cast");
                if (tries > 0 && changes > 0) Log($"  cast {tries} with {angler.FlyName}, {changes} changes made");
                if (tries == 0) { Look(cast.Fly + Vector3.up * 0.5f); yield return Wait(0.5f); } Log($"fly {Vector3.Distance(cast.Fly, player.transform.position):0.0} m out, line {cast.Length:0.0} m, wet {cast.Wet}, water {cast.Water[0]:0.00}, ground {Ground(cast.Fly):0.00}, drag {Of("drag"):0.00}");
                if (tries == 0) yield return Shot("fly-20-drift");
                Soon();
                float begun = Time.time;
                float told = 0;
                while (Time.time - begun < 9)
                {
                    if (Time.time - told > 1) { told = Time.time; Log($"  drag {Of("drag"):0.00}, wet {cast.Wet}, depth {cast.Water[0] - Ground(cast.Fly):0.0}, line {cast.Length:0.0}, {Of("chase") is Chase}"); }
                    if (Of("chase") is Chase { State: ChaseState.Near } && !File.Exists(Path.Combine(folder, "fly-30-below.jpg"))) yield return Near("fly-30-below", ((Chase)Of("chase")).At);
                    if (Of("chase") is Chase { State: ChaseState.Taken } chase)
                    {
                        yield return Near("fly-31-rise", chase.At, 20);
                        while (chase.Since < 0.35f && Of("chase") == chase) yield return null; // the line may be rigged anew meanwhile
                        yield return Shot("fly-32-breath");
                        yield return Click();
                        break;
                    }
                    yield return null;
                }
                if (angler.Sim.Fish == FishState.Hooked) { yield return Shot("fly-33-struck"); break; }
                Log("no rise: " + angler.Note);
                // As the words say: reel in, turn the wheel to another fly, cast again; and note what came of it.
                if (angler.Note.Contains("휠로 바꿔"))
                {
                    // Wound in until the wheel ties flies and no longer mends (AnglerTackle.ChooseFly: Least + 0.8 m).
                    angler.Reel = true;
                    float wound = Time.time, outThen = cast.Length;
                    while (Time.time - wound < 25 && cast.Length > FlyLine.Least + 0.7f) yield return null;
                    angler.Reel = false;
                    Log($"  wound in {outThen - cast.Length:0.0} m in {Time.time - wound:0.0} s");
                    yield return Wait(0.5f);
                    string was = angler.FlyName;
                    yield return Notch(1);
                    changes++;
                    Log($"  the wheel: {was} -> {angler.FlyName} (change {changes}), hatching {Hatches.Now(Save.Clock(), Weather.Now.Rain)}, matches {Hatches.Matches(angler.Dressed, Hatches.Now(Save.Clock(), Weather.Now.Rain))}, line {cast.Length:0.0} m");
                    yield return Cast(false);
                    continue;
                }
                if (tries == 1) { angler.Reel = true; for (int i = 0; i < 4; i++) { yield return Wait(0.2f); yield return Shot("fly-25-strip-" + i); } angler.Reel = false; }
                // As an angler does: look at the water again, as far to the other side of it as the fly fell off it.
                var me = player.transform.position;
                float off = cast.Wet ? 0 : Vector3.SignedAngle(Vector3.ProjectOnPlane(target - me, Vector3.up), Vector3.ProjectOnPlane(cast.Fly - me, Vector3.up), Vector3.up);
                // Behind, it was the back cast that lay down: not an aim to mend (pool-01/02 turned the eye 150 degrees for it).
                if (Mathf.Abs(off) > 90) { Log($"  the fly lay behind ({off:0} degrees): the cast did not turn over"); off = 0; }
                correct = Mathf.Clamp(correct - off, -35, 35);
                Look(me + Quaternion.Euler(0, correct, 0) * (target - me) + Vector3.up * 0.6f);
                if (off != 0) Log($"  the fly fell {off:0} degrees off the water: aim the other way");
                // As an angler does before casting again: line stripped in to some nine metres, which one back cast lifts off the water
                // (FlyLine.Lifted 7.5 m); from 13 to 15 m out the back cast lay on the bank behind.
                if (cast.Length > 9.5f)
                {
                    angler.Reel = true;
                    for (float since = Time.time; Time.time - since < 8 && cast.Length > 9.5f;) yield return null;
                    angler.Reel = false;
                }
                yield return Cast(false);
            }
            Expect(angler.Sim.Fish == FishState.Hooked, "hooked on the fly");
            yield return Fight("fly-40");
        }

        IEnumerator Pick(Food food, float hours)
        {
            FindAnyObjectByType<Day>().Show(hours);
            var forage = player.GetComponent<Forage>();
            var pouch = player.GetComponent<Pouch>();
            var start = player.transform.position;
            if (food == Food.Caddis) { var n = Brook.Down[^60]; yield return Go(new Vector3(n.at.x + 4, 0, n.at.y), new Vector3(n.at.x, n.level, n.at.y)); }
            Forage.Find find = null;
            for (int ring = 0; ring < 14 && find == null; ring++)
            {
                forage.Follow(99);
                yield return null;
                find = forage.Around.Where(f => f.food == food).OrderBy(f => (f.at - player.transform.position).sqrMagnitude).FirstOrDefault();
                if (find == null) yield return Go(start + Quaternion.Euler(0, ring * 55, 0) * Vector3.right * (70 + ring * 14) + Vector3.right * 60, start);
            }
            Expect(find != null, "found " + food);
            if (find == null) yield break;
            if (food == Food.Hopper)
            {
                // Run at, it is off; left alone, it sits again.
                var sat = find.at;
                var off = (Vector3.Scale(start - sat, new Vector3(1, 0, 1)).normalized + Vector3.right * 0.01f).normalized * 5;
                yield return Go(sat + off, sat); yield return Wait(0.6f);
                for (float t = 0; t < 0.5f && find.jumps == 0; t += Time.deltaTime) { player.transform.position -= off.normalized * (5 * Time.deltaTime); yield return null; }
                yield return Wait(0.2f); yield return Shot("bait-hopper-leap"); yield return Wait(1);
                Expect(find.jumps > 0 && (find.at - sat).magnitude > 1, "the grasshopper jumps away when run at");
            }
            // From a side where one can stand.
            var stand = Enumerable.Range(0, 12).Select(i => find.at + Quaternion.Euler(0, i * 30, 0) * Vector3.back * 1.3f).OrderBy(p => Mathf.Abs(Ground(p) - find.at.y) + (Physics.CheckSphere(new Vector3(p.x, Ground(p) + 1, p.z), 0.4f) ? 9 : 0)).First();
            yield return Go(stand, find.at);
            yield return Wait(1); Look(find.at); yield return Wait(0.3f);
            yield return Shot($"bait-{food}-0");
            Log($"{food} at {find.at}, offer '{forage.Offer(null)}'");
            int had = pouch.Count(food);
            yield return Use();
            foreach (float wait in new[] { 0.9f, 0.45f, 0.5f, 0.7f }) { yield return Wait(wait); yield return Shot($"bait-{food}-{Time.frameCount}"); }
            yield return Wait(2);
            Expect(pouch.Count(food) == had + 1, "picked " + food);
        }

        Keyboard keys;
        IEnumerator Type(Key key) { InputSystem.QueueStateEvent(keys, new KeyboardState(key)); yield return Wait(0.08f); InputSystem.QueueStateEvent(keys, new KeyboardState()); yield return Wait(0.12f); }
        IEnumerator Use() => Type(Key.E);

        IEnumerator Bait()
        {
            var pouch = player.GetComponent<Pouch>();
            var home = player.transform.position;
            foreach (var food in new[] { Food.Caddis, Food.Worm, Food.Hopper }) yield return Pick(food, 11);
            var edge = home;
            while (Ground(edge) > -0.16f) edge.x -= 0.1f;
            yield return Go(edge, edge + new Vector3(-10, 1, 0));
            yield return Wait(1);
            pouch.Put(Food.Worm);
            yield return Type(Key.Tab); yield return Wait(1.2f); yield return Shot("bait-pouch");
            var chosen = typeof(Pouch).GetField("chosen", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var things = (System.Collections.Generic.List<Food>)typeof(Pouch).GetField("things", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(pouch);
            chosen.SetValue(pouch, things.IndexOf(Food.Worm));
            yield return Wait(0.3f);
            yield return Use();
            for (int i = 0; i < 7; i++) { yield return Wait(0.4f); yield return Shot("bait-hook-" + i); }
            yield return Wait(1.5f);
            Expect(angler.Bait == Food.Worm && angler.enabled, "worm on the hook");
            yield return Shot("bait-ready");
            angler.Hold = true; yield return Wait(1.7f); angler.Hold = false; yield return Wait(4);
            typeof(Angler).GetField("wait", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(angler, 0.5f);
            for (int tries = 0; tries < 4 && angler.Sim.Fish != FishState.Hooked; tries++)
            {
                float begun = Time.time;
                while (angler.Sim.Fish != FishState.Taking && Time.time - begun < 25) yield return null;
                yield return Wait(0.4f); yield return Click();
            }
            Expect(angler.Sim.Fish == FishState.Hooked, "hooked on a worm");
            yield return Fight("bait-float");
            Expect(angler.Bait == Angler.None, "bait is used up");
            Expect(pouch.Count(Food.Scrap) == 1, "a strip of the fish in the pouch");
        }

        IEnumerator Change()
        {
            var rest = GameObject.Find("Rod rest").transform;
            var stand = rest.position - rest.forward * 1.4f;
            yield return Go(stand, rest.position + Vector3.up * 0.8f);
            yield return Wait(1); yield return Shot("rods-0");
            var rods = player.GetComponent<Rods>();
            yield return Go(stand, rest.GetChild(1).GetComponent<Collider>().bounds.center);
            yield return Shot("rods-1"); yield return Use(); yield return Wait(1.6f); yield return Shot("rods-2");
            Expect(angler.Way == Tackle.Fly, "fly rod from the rest");
            Look(rest.position + rest.right * 4 + Vector3.up); yield return Wait(0.3f);
            rods.Swap(); yield return Wait(1.6f);
            Expect(angler.Way == Tackle.Float, "the old rod from the back");
            rods.Swap(); yield return Wait(1.6f);
            angler.PutOn(Food.Hopper);
            Save.Write();
            angler.PutOn(Angler.None); rods.Swap(); yield return Wait(1.6f);
            Save.Continue(); yield return Wait(0.5f);
            Expect(angler.Way == Tackle.Fly && angler.Bait == Food.Hopper, "rods and bait read back");
            string slot = Path.Combine(Save.Folder, "save.json"), whole = File.ReadAllText(slot);
            File.WriteAllText(slot, whole.Replace("\"rods\"", "\"x1\"").Replace("\"bait\"", "\"x2\"")); // as an older game wrote it
            Save.Continue(); yield return Wait(0.5f);
            Expect(angler.Way == Tackle.Float && angler.Bait == Angler.None, "an old save gives the float rod without bait");
        }

        /// Back and forward twice, each stroke when the line lies straight.
        IEnumerator Cast(bool pictures)
        {
            int n = 0;
            for (int stroke = 0; stroke < (pictures ? 4 : 2); stroke++)
            {
                angler.Hold = stroke % 2 == 0;
                float begun = Time.time, next = Time.time;
                var line = (FlyLine)Of("cast");
                while (Time.time - begun < 0.45f || Time.time - begun < 1.7f && line.Straight < 0.8f)
                {
                    if (pictures && stroke >= 2 && Time.time >= next) { next += 0.2f; yield return Shot($"fly-1{n++:00}-cast"); }
                    yield return null;
                }
            }
            if (pictures) for (int i = 0; i < 3; i++) { yield return Shot($"fly-1{n++:00}-lay"); yield return Wait(0.35f); }
            yield return Wait(1);
        }

        IEnumerator Lure(bool wooden)
        {
            FindAnyObjectByType<Day>().Show(16);
            var edge = player.transform.position;
            while (Ground(edge) > -0.16f) edge.x -= 0.1f;
            yield return Go(edge, edge + new Vector3(-10, 1, 0));
            yield return TakeUp(Tackle.Lure);
            if (wooden)
            {
                Expect(angler.Tie(true), "tie on the minnow"); yield return Wait(1.5f);
                Expect(angler.Wooden, "minnow on the line"); yield return Shot("minnow-00-ready");
            }
            for (int tries = 0; tries < 6 && angler.Sim.Fish != FishState.Hooked; tries++)
            {
                angler.Hold = true; yield return Wait(1.7f); angler.Hold = false;
                yield return Wait(0.5f); if (tries == 0) yield return Shot("lure-10-flight");
                yield return Wait(6);
                var at = angler.Sim.FloatPosition;
                Log($"lure {Vector3.Distance(at, player.transform.position):0.0} m out, depth {-at.y:0.0}, ground {Ground(at):0.0}, line {angler.Sim.LineLength:0.0}");
                if (tries == 0) yield return Shot("lure-11-sunk");
                Soon();
                float begun = Time.time; int n = 0;
                while (angler.Sim.Fish == FishState.None && angler.Sim.LineLength > 1.3f && Time.time - begun < 45)
                {
                    float t = (Time.time - begun) % 3;
                    angler.Reel = t < 2.1f && !angler.Sim.Stuck;
                    if (angler.Sim.Stuck) { yield return Shot("lure-15-stuck"); yield return Click(); yield return Wait(0.7f); continue; }
                    if (Of("chase") is Chase c)
                    {
                        if (c.State == ChaseState.Near && n == 0) { n++; Log("followed"); yield return Near("lure-20-follow", c.At); }
                        if (c.State == ChaseState.Taken) { yield return Shot("lure-21-take"); yield return Wait(0.2f); yield return Shot("lure-22-take"); yield return Click(); yield return Shot("lure-23-struck"); Log("struck: " + angler.Note); }
                    }
                    else if (tries == 0 && n == 0 && Time.time - begun > 1) { n = -1; yield return Shot("lure-12-reel"); }
                    if (n < 0) n = 0;
                    yield return null;
                }
                angler.Reel = angler.Sim.Fish == FishState.None;
                float back = Time.time;
                while (angler.Reel && angler.Sim.LineLength > 0.6f && Time.time - back < 30) yield return null;
                angler.Reel = false;
                yield return Wait(0.5f);
            }
            Expect(angler.Sim.Fish == FishState.Hooked, "hooked on the lure");
            yield return Fight("lure-40");
        }
    }
}
