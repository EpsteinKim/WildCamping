using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// `-inputcheck <folder> <stage>`: whether what the game teaches can be done with the keys. A made-up keyboard and mouse (or pad) does every step; the check only sets the hour, the place,
/// what lies in the pouch and the rod in the hand. Writes <stage>.txt and pictures there and quits. Tools/check_input.sh runs it.
/// Bites are hastened from here alone (Soon, Angler.only, the time scale): the game has no switch for it.
public static class InputPlay
{
    /// Nothing but the sky over the ground there. A stand chosen by the ground's height alone lay inside a boulder: from within its near side is not drawn, and a fold of it stood before the eye as a brown blade.
    public static bool Open(Vector3 p) => Physics.Raycast(new Vector3(p.x, 2000, p.z), Vector3.down, out var hit, 4000, ~0, QueryTriggerInteraction.Ignore) && hit.collider is TerrainCollider;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Begin()
    {
        var args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-inputcheck");
        if (at < 0) return;
        var runner = new GameObject("Input check").AddComponent<Runner>();
        UnityEngine.Object.DontDestroyOnLoad(runner.gameObject);
        (runner.folder, runner.stage) = (args[at + 1], args[at + 2]);
        // The three launches of the saving play go on with one save; every other play begins anew.
        Save.Folder = Path.Combine(runner.folder, runner.stage is "tying" or "threading" or "kept" ? "save" : "save-" + runner.stage);
        // first-30, first-120: the settings of this run's own folder, not the player's.
        if (runner.Rate > 0) { Directory.CreateDirectory(Save.Folder); File.WriteAllText(Path.Combine(Save.Folder, "settings.json"), $"{{\"frameLimit\":{runner.Rate}}}"); }
        if (runner.stage == "tarn") runner.SaveAtTarn(); // before the title looks whether there is a save
    }

    class Runner : MonoBehaviour
    {
        const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        public string folder, stage;
        /// Frames a second asked for by the stage's name, 0 for the game's own.
        public int Rate => stage.EndsWith("-30") ? 30 : stage.EndsWith("-120") ? 120 : 0;
        readonly StringWriter report = new();
        Keyboard keys;
        Mouse mouse;
        Gamepad pad;
        MouseState buttons;
        GamepadState held;
        GameObject player;
        Angler angler;
        Walker walker;
        Pouch pouch;
        Terrain land;

        static WaitForSecondsRealtime Wait(float s) => new(s);
        void Log(string text) { report.WriteLine($"{Time.realtimeSinceStartup,6:0.0}  {text}"); File.WriteAllText(Path.Combine(folder, stage + ".txt"), report.ToString()); }
        void Expect(bool good, string what) => Log((good ? "ok    " : "WRONG ") + what);
        float Ground(Vector3 p) => land.SampleHeight(p) + land.transform.position.y;
        object Of(string field) => typeof(Angler).GetField(field, Hidden).GetValue(angler);

        void Update()
        {
            float limit = stage.StartsWith("first") ? 240 : 150; // the first ten minutes wait for two bites
            if (Time.realtimeSinceStartup < limit) return;
            Log($"WRONG not finished after {limit} s");
            Application.Quit();
            enabled = false;
        }

        // --- the devices

        void Set(PadInput i, bool down)
        {
            if (i == PadInput.RightTrigger) held.rightTrigger = down ? 1 : 0;
            else if (i == PadInput.LeftTrigger) held.leftTrigger = down ? 1 : 0;
            else held = held.WithButton(i switch
            {
                PadInput.South => GamepadButton.South, PadInput.West => GamepadButton.West, PadInput.North => GamepadButton.North,
                PadInput.LeftShoulder => GamepadButton.LeftShoulder, PadInput.RightShoulder => GamepadButton.RightShoulder,
                PadInput.East => GamepadButton.East, PadInput.Start => GamepadButton.Start, PadInput.Select => GamepadButton.Select,
                PadInput.DpadUp => GamepadButton.DpadUp, PadInput.DpadDown => GamepadButton.DpadDown, PadInput.DpadLeft => GamepadButton.DpadLeft, PadInput.DpadRight => GamepadButton.DpadRight,
                _ => throw new ArgumentException(i.ToString()),
            }, down);
            InputSystem.QueueStateEvent(pad, held);
        }
        void Set(MouseButton b, bool down)
        {
            if (pad != null) { Set(b == MouseButton.Left ? PadMap.LeftButton : PadMap.RightButton, down); return; }
            buttons = buttons.WithButton(b, down);
            InputSystem.QueueStateEvent(mouse, buttons);
        }
        IEnumerator Press(Key k)
        {
            if (pad != null) Set(PadMap.For(k), true); else InputSystem.QueueStateEvent(keys, new KeyboardState(k));
            yield return Wait(0.1f);
            if (pad != null) Set(PadMap.For(k), false); else InputSystem.QueueStateEvent(keys, new KeyboardState());
            yield return Wait(0.25f);
        }
        /// The left button down for two frames.
        IEnumerator Click() { Set(MouseButton.Left, true); yield return null; yield return null; Set(MouseButton.Left, false); yield return null; yield return null; }
        IEnumerator Notch(int way)
        {
            if (pad != null)
            {
                var i = way > 0 ? PadMap.WheelUp : PadMap.WheelDown;
                Set(i, true); yield return Wait(0.1f); Set(i, false);
            }
            else
            {
                var turned = buttons;
                turned.scroll = new Vector2(0, 120 * way);
                InputSystem.QueueStateEvent(mouse, turned); // the mouse takes it back to 0 by itself in the next frame
            }
            yield return Wait(0.4f);
        }

        // --- the stage: hour, place, picture

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var image = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            File.WriteAllBytes(Path.Combine(folder, stage + "-" + name + ".jpg"), image.EncodeToJPG(88));
            Destroy(image);
        }

        void Look(Vector3 at)
        {
            var d = at - Camera.main.transform.position;
            player.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0);
            walker.Pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
        }

        /// `standOn`: `to` is the top of something to stand on (a rock, a log), not the terrain.
        IEnumerator Go(Vector3 to, Vector3 look, bool standOn = false)
        {
            if (!standOn && !Open(to)) Log($"NOTE {to} is under or inside something");
            to.y = (standOn ? to.y : Ground(to)) + 0.05f;
            var body = player.GetComponent<CharacterController>();
            walker.enabled = body.enabled = false;
            player.transform.position = to;
            yield return Wait(0.1f);
            walker.enabled = body.enabled = true;
            yield return Wait(0.4f);
            Look(look);
            // The first sight of the lake keeps the hands empty until some steps were taken.
            for (float begun = Time.realtimeSinceStartup; walker.HandsFull && Time.realtimeSinceStartup - begun < 18;) yield return null;
            yield return Wait(1);
        }

        /// The next fish is not waited for longer than half a second.
        void Soon(string field) { if ((float)Of(field) > 0.5f) typeof(Angler).GetField(field, Hidden).SetValue(angler, 0.5f); }

        IEnumerator Start()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Application.runInBackground = true;
            // The play goes on, so that one run tells everything; what goes wrong in every frame is told once. If it was the play itself, Update ends it.
            var told = new HashSet<string>();
            Application.logMessageReceived += (text, stack, type) =>
            {
                if (type is not (LogType.Exception or LogType.Error)) return;
                string at = string.Join(" / ", stack.Split('\n').Take(6));
                if (told.Add(text + at)) Log("WRONG " + text + " " + at);
            };
            // Whoever works at this Mac meanwhile must not play along.
            foreach (var d in InputSystem.devices.ToArray()) InputSystem.DisableDevice(d);
            if (stage.EndsWith("-pad")) pad = InputSystem.AddDevice<Gamepad>();
            else (keys, mouse) = (InputSystem.AddDevice<Keyboard>(), InputSystem.AddDevice<Mouse>());
            player = GameObject.Find("Player");
            (angler, walker, pouch) = (player.GetComponent<Angler>(), player.GetComponent<Walker>(), player.GetComponent<Pouch>());
            land = GameObject.Find("Ground").GetComponent<Terrain>();
            yield return Wait(7);
            if (stage == "tarn") { yield return TarnDawn(); Log("done"); Application.Quit(); yield break; }
            yield return Press(Key.Enter); // a new journey, or the saved one when there is one
            float pressed = Time.realtimeSinceStartup;
            while (!(Save.Open && Cursor.lockState == CursorLockMode.Locked) && Time.realtimeSinceStartup - pressed < 20) yield return null;
            Expect(Save.Open && Cursor.lockState == CursorLockMode.Locked, $"the journey began {Time.realtimeSinceStartup - pressed:0.0} s after Enter");
            yield return Wait(4);
            yield return stage switch { "ledger" or "ledger-pad" => Ledger(), "lure" => Lure(), "fly" => Fly(), "tying" => Tying(), "threading" => Threading(), "kept" => Kept(), "net" or "net-pad" => Net(), "grease" or "grease-pad" => Grease(), "old-save" => OldSave(), "first" or "first-pad" or "first-30" or "first-120" => First(), "hatch" => Hatch(), "spate" => Spated(), "shallow" => Thin(), "mend" => Mended(), "unplug" => Unplug(), "aboard" => Aboard(), "chum" or "chum-pad" => Groundbait(), _ => throw new ArgumentException(stage) };
            Log("done");
            Application.Quit();
        }

        /// `count` pictures, `gap` seconds apart from now on, fewer when it is `over`, half as large on one sheet, four in a row from the top left.
        IEnumerator Strip(string name, int count, float gap, Func<bool> over = null)
        {
            var taken = new List<Texture2D>();
            for (float begun = Time.time; taken.Count < count && !(taken.Count > 0 && over != null && over());)
            {
                yield return new WaitForEndOfFrame();
                if (Time.time - begun < taken.Count * gap) continue;
                taken.Add(new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false));
                taken[^1].ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
                Log($"  {name} {taken.Count}: {Time.time - begun:0.00} s, net {Of("netUp"):0.00}, fish {Of("lift"):0.00} of the way up, kept {angler.Keeping}");
            }
            // Made small only now: it takes longer than a frame.
            int w = Screen.width / 2, h = Screen.height / 2, rows = (taken.Count + 3) / 4;
            var sheet = new Texture2D(w * 4, h * rows, TextureFormat.RGB24, false);
            for (int k = 0; k < taken.Count; k++)
            {
                var from = taken[k].GetPixels32();
                var to = new Color32[w * h];
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) to[y * w + x] = from[y * 2 * taken[k].width + x * 2];
                sheet.SetPixels32(k % 4 * w, (rows - 1 - k / 4) * h, w, h, to);
                Destroy(taken[k]);
            }
            File.WriteAllBytes(Path.Combine(folder, stage + "-" + name + ".jpg"), sheet.EncodeToJPG(88));
            Destroy(sheet);
        }

        // --- the tarn at a rainy dawn, just loaded

        /// The water's edge below the tarn's camp, a dawn with steady rain, looking over the water. The heights are the land's own (Frame.Take).
        public void SaveAtTarn()
        {
            double dawn = Enumerable.Range(1, 200).Select(d => d * 24 + 5.9).First(c => Weather.At(c - 0.5).Rain > 0.6f && Weather.At(c + 0.5).Rain > 0.6f);
            var c = System.Globalization.CultureInfo.InvariantCulture;
            Directory.CreateDirectory(Save.Folder);
            string stand = "{\\\"value\\\":{\\\"at\\\":{\\\"x\\\":-337.5,\\\"y\\\":0,\\\"z\\\":1792.7},\\\"camp\\\":{\\\"x\\\":-337.5,\\\"y\\\":0,\\\"z\\\":1792.7},\\\"yaw\\\":303,\\\"pitch\\\":8,\\\"campYaw\\\":303}}";
            File.WriteAllText(Path.Combine(Save.Folder, "save.json"), "{\"version\":1,\"parts\":[{\"name\":\"day\",\"data\":\"{\\\"value\\\":" + dawn.ToString("R", c) + "}\"},{\"name\":\"player\",\"data\":\"" + stand + "\"}]}");
        }

        /// Nobody can sleep by the tarn, but a journey can be taken up there: does the water look otherwise as the dark lifts, before Mirror has its picture?
        /// A picture every 0.2 s, how dark it still is, and the water's mean colour, near and far; the redness (red to blue) is held against that 8 s later.
        IEnumerator TarnDawn()
        {
            Expect(Save.Exists, "a journey saved by the tarn");
            yield return Press(Key.Enter);
            for (float begun = Time.realtimeSinceStartup; !Save.Open && Time.realtimeSinceStartup - begun < 20;) yield return null;
            Expect(Save.Open, "taken up again");
            float loaded = Time.realtimeSinceStartup;
            var frame = FindAnyObjectByType<Frame>();
            float Dark() => frame.sheet.gameObject.activeSelf && typeof(Frame).GetField("black", Hidden).GetValue(frame) is UnityEngine.UIElements.VisualElement black ? black.style.opacity.value : 0;
            while (Dark() >= 1 && Time.realtimeSinceStartup - loaded < 20) yield return null;
            float back = Time.realtimeSinceStartup;
            var eye = Camera.main;
            var mirror = FindObjectsByType<Mirror>(FindObjectsSortMode.None).FirstOrDefault(m => Tarn.Water && m.water == Tarn.Water);
            Expect(mirror, $"the tarn is there, {back - loaded:0.0} s after the journey was opened; {Day.Hour:0.0} h, rain {Weather.Now.Rain:0.00}, at {player.transform.position}");
            if (!mirror) yield break;
            // Open water in the picture, from the nearest up.
            var spots = new List<Vector2Int>();
            for (int y = 0; y < Screen.height; y += 8)
                for (int x = 0; x < Screen.width; x += 8)
                {
                    var ray = eye.ScreenPointToRay(new Vector3(x, y));
                    if (ray.direction.y > -0.001f) continue;
                    var p = ray.GetPoint((Tarn.Level - ray.origin.y) / ray.direction.y);
                    if (Tarn.Out(new Vector2(p.x, p.z)) < -2 && Ground(p) < Tarn.Level && !Physics.Linecast(ray.GetPoint(1), p)) spots.Add(new(x, y));
                }
            Expect(spots.Count > 100, $"{spots.Count} spots of open water in the picture");
            if (spots.Count < 2) yield break;
            var shots = new List<(string name, float dark, Color near, Color far, Texture2D image)>();
            IEnumerator Take()
            {
                yield return new WaitForEndOfFrame();
                var image = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
                Color Mean(IEnumerable<Vector2Int> some) { var sum = Color.clear; int n = 0; foreach (var s in some) { sum += image.GetPixel(s.x, s.y); n++; } return sum / n; }
                var (near, far) = (Mean(spots.Take(spots.Count / 2)), Mean(spots.Skip(spots.Count / 2)));
                shots.Add(($"{shots.Count:00}", Dark(), near, far, image));
                Log($"  {shots.Count - 1:00}: {Time.realtimeSinceStartup - back:0.00} s, dark {Dark():0.00}, Mirror's weight {mirror.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalReflectionData>().weight:0.000}, near ({near.r:0.000}, {near.g:0.000}, {near.b:0.000}), far ({far.r:0.000}, {far.g:0.000}, {far.b:0.000})");
            }
            for (int i = 0; i < 13; i++) // the dark lifts in 2.2 s
            {
                while (Time.realtimeSinceStartup - back < i * 0.2f) yield return null;
                yield return Take();
            }
            yield return Wait(8);
            yield return Take();
            float Red(Color c) => c.r / Mathf.Max(c.b, 0.004f);
            var end = shots[^1];
            foreach (var s in shots)
            {
                File.WriteAllBytes(Path.Combine(folder, $"{stage}-{s.name}.jpg"), s.image.EncodeToJPG(88));
                Destroy(s.image);
            }
            // Behind more than eight tenths of dark too little of the colour is left to be seen or measured; of the near water, itself nearly black, behind three tenths.
            var seen = shots.Where(s => s.dark < 0.8f).ToArray();
            float near_ = seen.Where(s => s.dark < 0.3f).Max(s => Red(s.near)), far_ = seen.Max(s => Red(s.far));
            Expect(near_ < Red(end.near) * 1.15f && far_ < Red(end.far) * 1.15f, $"the water is never browner than it stays: red to blue at most {near_:0.00} near and {far_:0.00} far, in the end {Red(end.near):0.00} and {Red(end.far):0.00}");
        }

        /// The camp's pot, full, comes before the eyes for a second. It is on its way back when this ends, and still looked at.
        IEnumerator SeePot()
        {
            var pot = FindAnyObjectByType<Pot>();
            var eye = Camera.main.transform;
            var stood = new Pose(pot.transform.position, pot.transform.rotation);
            pot.Sim.water = 1;
            pot.Stand(new Pose(eye.position + eye.forward * 1.2f + Vector3.down * 0.06f, Quaternion.identity));
            yield return Wait(1);
            pot.Stand(stood);
        }

        // --- 1. the ledger

        IEnumerator Ledger()
        {
            double night = Enumerable.Range(3, 80).Select(d => d * 24 + 23.0).First(c => Spate.At(c) >= 0.45f && Weather.At(c).Rain < 0.3f);
            FindAnyObjectByType<Day>().Show(night);
            var (stand, target) = CampLifePlay.BrookStands(Ground, Vector3.zero).First(b => Ground(b.target) < Brook.Level(b.target) - 0.5f);
            yield return Go(stand, new Vector3(target.x, Ground(stand) + 1.2f, target.z));
            angler.only = Species.Eel;
            float knocked = 0;
            angler.Bell += (knock, pull) => knocked = Mathf.Max(knocked, knock);

            yield return Notch(-1);
            Expect(angler.Ledger && angler.Sim.Ledger, $"the wheel ties on the lead: \"{angler.Note}\"");
            yield return Shot("1-lead");

            for (int tries = 0; tries < 3 && angler.Sim.Fish != FishState.Landed; tries++)
            {
                yield return Click();
                yield return Wait(3);
                Expect((bool)Of("splashed") && (bool)Of("deep") && angler.Sim.LineLength > 2, $"cast into water that holds fish: line {angler.Sim.LineLength:0.0} m, \"{angler.Note}\"");
                yield return Press(Key.F);
                yield return Wait(0.8f);
                Expect(angler.Laid, "the rod lies on its rest");
                yield return Shot("2-laid");

                knocked = 0;
                Time.timeScale = 3;
                float begun = Time.realtimeSinceStartup;
                bool shown = false;
                while (angler.Sim.Fish != FishState.Taking && Time.realtimeSinceStartup - begun < 30)
                {
                    if (angler.Sim.Fish == FishState.None) Soon("wait");
                    if (knocked > 0.5f && !shown) { shown = true; Time.timeScale = 1; yield return Shot("3-bell"); Time.timeScale = 3; }
                    yield return null;
                }
                Time.timeScale = 1;
                Expect(knocked > 0.5f, "the bell rang while it plucked");
                Expect(angler.Laid && angler.Sim.Fish == FishState.Taking, $"drawn away from the rod on its rest: {angler.Sim.Fish}, \"{angler.Note}\"");
                yield return Wait(1.5f);
                yield return Shot("4-drawn");
                yield return Press(Key.Tab);
                Expect(!pouch.Open && angler.enabled, "Tab leaves the pouch shut while the bait is in its mouth");
                yield return Click();
                yield return Wait(0.4f);
                Expect(!angler.Laid && angler.Sim.Fish == FishState.Hooked, $"one press picks the rod up and strikes: {angler.Sim.Fish}, \"{angler.Note}\"");
                yield return Shot("5-struck");
                yield return Press(Key.Tab);
                Expect(!pouch.Open && angler.enabled && angler.Sim.Fish == FishState.Hooked, $"and in the fight, which goes on: {angler.Sim.Fish}");
                yield return Shot("5b-tab");
                yield return Press(Key.N);
                Expect(!walker.HandsFull && angler.enabled, "N leaves the notebook shut");
                yield return Press(Key.T);
                Expect(angler.enabled, "T leaves the flask away");
                yield return SeePot();
                Expect(angler.enabled && angler.Sim.Fish == FishState.Hooked, $"looking at a pot of water leaves the rod in the hand: {angler.Sim.Fish}");

                Time.timeScale = 3;
                begun = Time.realtimeSinceStartup;
                bool reels = false;
                while (Time.realtimeSinceStartup - begun < 40 && (angler.Sim.Fish == FishState.Hooked || angler.Sim.Fish == FishState.None && (bool)Of("thrown")))
                {
                    bool now = angler.Sim.Fish == FishState.None || angler.Sim.Tension < 7; // lost: wound in for the next cast
                    if (now != reels) Set(MouseButton.Right, reels = now);
                    yield return null;
                }
                Set(MouseButton.Right, false);
                Time.timeScale = 1;
                yield return Wait(3); // a broken line is rigged anew
                Log($"after the fight: {angler.Sim.Fish}, \"{angler.Note}\"");
            }
            Expect(angler.Sim.Fish == FishState.Landed && angler.Note.StartsWith(Species.Eel), "the eel is in the hand");
            yield return Shot("6-hand");
            var camper = player.GetComponent<Camper>();
            int had = camper.FishInBag;
            yield return Click();
            yield return Wait(1.5f);
            Expect(camper.FishInBag == had + 1, "and kept");
            yield return SeePot();
            Expect(!angler.enabled, "the fight over, the same look puts it away");
            yield return Wait(1);
            yield return Press(Key.Tab);
            Expect(pouch.Open, "the fight over, Tab opens the pouch");
            yield return Press(Key.Tab);
            yield return Wait(1);
            yield return Notch(1);
            Expect(!angler.Ledger && !angler.Sim.Ledger, $"the wheel ties the float on again: \"{angler.Note}\"");
            yield return Shot("7-float");
        }


        // --- the first ten minutes of a new journey, as a newcomer plays them, and every word on the screen with its time

        /// Start, walk to the shore, cast, let one bite go, strike the next, land it, keep it, cast again. Every news and explanation of Hint is
        /// written with the second it appears and goes. WRONG: two explanations nearer than 5 s that do not answer something just done; one
        /// while a fish is on (but the words for it); casting, striking or reeling not taught by the time each is needed.
        IEnumerator First()
        {
            FindAnyObjectByType<Day>().Show(Save.Clock() - Save.Clock() % 24 + 24 + 10);
            var hint = typeof(Hint).GetField("self", BindingFlags.NonPublic | BindingFlags.Static);
            var lessonField = typeof(Hint).GetField("lesson", Hidden);
            var noteField = typeof(Hint).GetField("note", Hidden);
            var lessonAge = typeof(Hint).GetField("lessonAge", Hidden);
            var noteAge = typeof(Hint).GetField("noteAge", Hidden);
            float lastLesson = -99;
            bool watching = true;
            // Words that answer what the player just did, or belong to a fish on: they may follow closely.
            string[] answers = { "걸렸다", "왼쪽 버튼으로 챕니다", "F로 뜰채", "늦었다", "너무 일렀다", "줄이 늘어져", "바위틈", "봉돌이", "약한 입질" };
            IEnumerator Watch()
            {
                string lesson = "", note = "";
                float lessonFrom = 0, noteFrom = 0;
                while (watching)
                {
                    var h = hint.GetValue(null);
                    if (h != null)
                    {
                        string l = (string)lessonField.GetValue(h), n = (string)noteField.GetValue(h);
                        float la = (float)lessonAge.GetValue(h), na = (float)noteAge.GetValue(h);
                        float now = Time.realtimeSinceStartup;
                        if (l != lesson || la < 0.05f && now - lessonFrom > 0.5f)
                        {
                            if (lesson != "") Log($"  lesson gone after {now - lessonFrom:0.0} s: \"{lesson}\"");
                            bool answer = answers.Any(l.StartsWith);
                            Log($"  LESSON \"{l}\" (fish {angler.Sim.Fish})");
                            if (now - lastLesson < 5 && !answer) Log($"WRONG two explanations {now - lastLesson:0.0} s apart");
                            if (angler.Fighting && !answer) Log("WRONG an explanation while a fish is on");
                            (lesson, lessonFrom, lastLesson) = (l, now, now);
                        }
                        if (n != note || na < 0.05f && now - noteFrom > 0.5f)
                        {
                            if (n != "") Log($"  news \"{n}\"");
                            (note, noteFrom) = (n, now);
                        }
                    }
                    yield return null;
                }
            }
            StartCoroutine(Watch());

            var (stand, look) = Shore(-20, -1);
            if (stand == default) { watching = false; yield break; }
            int frames = Time.frameCount;
            float since = Time.realtimeSinceStartup;
            yield return Go(stand, stand + look * 10 + Vector3.down * 0.3f);
            Expect(angler.isActiveAndEnabled && angler.Way == Tackle.Float, $"the float rod in the hand: {angler.Way}");
            yield return Wait(5); // standing a moment with the rod: the words on casting come now
            Expect(Hint.Told("cast"), "taught how to cast before the first cast");

            // Cast: held a second, let go.
            Set(MouseButton.Left, true); yield return Wait(1); Set(MouseButton.Left, false);
            yield return Wait(4);
            Expect((bool)Of("splashed") && (bool)Of("deep"), $"the float out on deep water: \"{angler.Note}\"");

            // One bite let go by.
            for (float begun = Time.realtimeSinceStartup; angler.Sim.Fish != FishState.Taking && Time.realtimeSinceStartup - begun < 40;) { if (angler.Sim.Fish == FishState.None) Soon("wait"); yield return null; }
            Expect(angler.Sim.Fish == FishState.Taking, "a bite");
            Expect(Hint.Told("float"), "taught when to strike before the first bite");
            for (float begun = Time.realtimeSinceStartup; angler.Sim.Fish != FishState.None && Time.realtimeSinceStartup - begun < 20;) yield return null;
            Log($"let go: \"{angler.Note}\"");

            // The next one struck.
            for (float begun = Time.realtimeSinceStartup; angler.Sim.Fish != FishState.Taking && Time.realtimeSinceStartup - begun < 40;) { if (angler.Sim.Fish == FishState.None) Soon("wait"); yield return null; }
            yield return Wait(0.4f);
            yield return Click();
            yield return Wait(0.5f);
            Expect(angler.Sim.Fish == FishState.Hooked, $"struck: {angler.Sim.Fish}, \"{angler.Note}\"");
            Expect(Hint.Told("hooked"), "taught how to reel when it was on");

            // The fight, reeling while the line allows; the fish a little tired so that it takes no minute.
            typeof(FishingSim).GetProperty("Stamina").SetValue(angler.Sim, Mathf.Min(angler.Sim.Stamina, 0.5f));
            bool reels = false;
            float told = 0;
            for (float begun = Time.realtimeSinceStartup; angler.Sim.Fish == FishState.Hooked && Time.realtimeSinceStartup - begun < 40;)
            {
                bool now = angler.Sim.Tension < 7;
                if (now != reels) Set(MouseButton.Right, reels = now);
                if (Time.realtimeSinceStartup >= told)
                {
                    told = Time.realtimeSinceStartup + 1;
                    Log($"  {angler.Kind} {Of("kg"):0.00} kg, tension {angler.Sim.Tension:0.0}, line {angler.Sim.LineLength:0.0} m, {Vector3.Distance(angler.Sim.FishPosition, player.transform.position):0.0} m off, stamina {angler.Sim.Stamina:0.00}, reeling {reels}");
                }
                yield return null;
            }
            Set(MouseButton.Right, false);
            Expect(angler.Sim.Fish == FishState.Landed, $"landed: {angler.Sim.Fish}, \"{angler.Note}\"");
            yield return Wait(3);
            yield return Shot("1-landed");

            // Kept, and cast again.
            var camper = player.GetComponent<Camper>();
            int had = camper.FishInBag;
            yield return Click();
            yield return Wait(2);
            Expect(camper.FishInBag == had + 1, "kept");
            Set(MouseButton.Left, true); yield return Wait(1); Set(MouseButton.Left, false);
            yield return Wait(10);
            yield return Shot("2-second-cast");
            watching = false;
            float ran = (Time.frameCount - frames) / (Time.realtimeSinceStartup - since);
            if (Rate == 0) Log($"{ran:0} frames a second"); else Expect(Application.targetFrameRate == Rate && ran < Rate * 1.1f, $"{ran:0} frames a second, asked for {Rate}");
            yield return null;
        }

        /// The nearest flat edge of the lake with ground `low` to `high` under it 4 to 12 m out (the lake is at 0), and the way out over it.
        (Vector3 stand, Vector3 look) Shore(float low, float high)
        {
            var start = player.transform.position;
            for (float d = 0; d < 400; d += 0.5f)
                for (int a = 0; a < 36; a++)
                {
                    var way = Quaternion.Euler(0, a * 10, 0) * Vector3.forward;
                    var p = start + way * d;
                    bool Lies(float m) => Ground(p + way * m) > low && Ground(p + way * m) < high;
                    if (Ground(p) is > -0.12f and < 0.05f && (high < -0.9f || Lies(4) && Lies(6)) && Lies(8) && Lies(12)) { Log($"ok    a shore {d:0} m from the start"); return (p, way); }
                }
            Log("WRONG no such shore");
            return default;
        }

        // --- words nobody had seen in a built game

        /// The words on the screen now, and how long the news has stood there.
        (string lesson, string note, float age) Words()
        {
            var h = FindAnyObjectByType<Hint>(FindObjectsInactive.Include);
            object Get(string field) => typeof(Hint).GetField(field, Hidden).GetValue(h);
            return h ? ((float)Get("lessonAge") < (float)Get("lessonLife") ? (string)Get("lesson") : "", (string)Get("note"), (float)Get("noteAge")) : ("", "", 99);
        }

        /// Seconds until an explanation that begins so is on the screen, `each` done in every frame meanwhile; -1 when it does not come.
        float came;
        IEnumerator Await(string start, float longest, Action each)
        {
            came = -1;
            string was = "";
            for (float begun = Time.realtimeSinceStartup; came < 0 && Time.realtimeSinceStartup - begun < longest;)
            {
                each();
                string now = Words().lesson;
                if (now != was) Log($"  lesson \"{was = now}\"");
                if (now.StartsWith(start)) came = Time.realtimeSinceStartup - begun;
                yield return null;
            }
        }

        /// An evening's hatch at the lake, looking slowly round: before the first fish is kept no word of it, though a cloud is in sight; after it the word.
        IEnumerator Hatch()
        {
            double evening = Enumerable.Range(1, 60).Select(d => d * 24 + 18.5).First(c => Hatches.Now(c, Weather.At(c).Rain) != Insect.None && Weather.At(c + 0.7).Rain < 0.05f);
            FindAnyObjectByType<Day>().Show(evening);
            var (stand, look) = Shore(-20, -1);
            if (stand == default) yield break;
            yield return Go(stand, stand + look * 10);
            var midges = FindAnyObjectByType<Wildlife>().Get<Midges>();
            var eye = Camera.main;
            float seen = 0, turned = 0;
            void Round()
            {
                float by = 30 * Time.deltaTime;
                player.transform.Rotate(0, by * (Mathf.Repeat(turned += by, 240) < 120 ? 1 : -1), 0); // to and fro over the water
                var middle = (Vector3[])typeof(Midges).GetField("middle", Hidden).GetValue(midges);
                var shown = (float[])typeof(Midges).GetField("shown", Hidden).GetValue(midges);
                for (int c = 0; c < 2; c++) { var at = eye.WorldToViewportPoint(middle[c]); if (shown[c] > 0.6f && at.z > 0 && at.x is > 0 and < 1 && at.y is > 0 and < 1) { seen += Time.deltaTime; break; } }
            }
            player.transform.Rotate(0, -60, 0);
            yield return Await("날벌레가 떼로", 20, Round);
            Expect(came < 0 && !Hint.Told("hatch"), $"no word before the first fish is kept, a cloud in sight for {seen:0.0} s");
            Hint.Done("notebook"); // as when the first fish is kept
            seen = 0;
            yield return Await("날벌레가 떼로", 60, Round);
            Expect(came >= 0, $"after it: told {came:0.0} s later, a cloud in sight for {seen:0.0} s");
            yield return Wait(0.6f);
            yield return Shot("1-told");
        }

        /// A dry hour while the brook is up, the float cast in the lake: told once what that means at the brook.
        IEnumerator Spated()
        {
            double after = Enumerable.Range(1, 200).SelectMany(d => Enumerable.Range(9, 9).Select(h => d * 24.0 + h)).First(c => Spate.At(c) > 0.45f && Weather.At(c - 0.3).Rain < 0.02f && Weather.At(c + 0.3).Rain < 0.02f);
            FindAnyObjectByType<Day>().Show(after);
            var (stand, look) = Shore(-20, -1);
            if (stand == default) yield break;
            yield return Go(stand, stand + look * 10 + Vector3.down * 0.3f);
            Log($"day {(int)(after / 24)}, {Day.Hour:0.0} h, rain {Weather.Now.Rain:0.00}, the brook {Stream.Muddy:0.00} up");
            Set(MouseButton.Left, true); yield return Wait(1); Set(MouseButton.Left, false);
            yield return Wait(3);
            Expect((bool)Of("splashed") && (bool)Of("deep"), $"the float out on deep water: \"{angler.Note}\"");
            yield return Await("비로 개울이 불고", 45, () => typeof(Angler).GetField("wait", Hidden).SetValue(angler, 60f)); // no bite, which would hold the words back
            Expect(came >= 0, $"told of the brook {came:0.0} s after");
            yield return Wait(0.6f);
            yield return Shot("1-told");
        }

        /// The pad gone while it was in the hands: the game waits. Gone while the keyboard was in use: it goes on.
        IEnumerator Unplug()
        {
            pad = InputSystem.AddDevice<Gamepad>();
            yield return Wait(0.5f);
            Set(PadInput.RightTrigger, true); yield return Wait(0.5f); Set(PadInput.RightTrigger, false);
            Expect(Controls.PadLast && Time.timeScale == 1, "playing with the pad");
            InputSystem.RemoveDevice(pad);
            pad = null; // the keys below are the keyboard's
            yield return Wait(0.5f);
            Expect(Time.timeScale == 0, "the pad gone: the game waits");
            yield return Shot("1-waits");
            yield return Press(Key.Enter);
            yield return Wait(1);
            Expect(Time.timeScale == 1, "Enter goes on");
            pad = InputSystem.AddDevice<Gamepad>();
            yield return Wait(0.5f);
            Set(PadInput.RightTrigger, true); yield return Wait(0.3f); Set(PadInput.RightTrigger, false);
            var idle = pad;
            pad = null;
            yield return Press(Key.LeftShift);
            InputSystem.RemoveDevice(idle);
            yield return Wait(0.5f);
            Expect(!Controls.PadLast && Time.timeScale == 1, "gone while the keyboard was in use: the game goes on");
        }

        /// The float flicked into water too thin for any fish at noon: told at once, and again after a minute of waiting.
        IEnumerator Thin()
        {
            FindAnyObjectByType<Day>().Show(Enumerable.Range(1, 60).Select(d => d * 24 + 12.0).First(c => Weather.At(c).Rain < 0.02f));
            var (stand, look) = Shore(-0.8f, -0.2f);
            if (stand == default) yield break;
            yield return Go(stand, stand + look * 10 + Vector3.down * 0.3f);
            yield return Click();
            for (float begun = Time.realtimeSinceStartup; !(bool)Of("splashed") && Time.realtimeSinceStartup - begun < 6;) yield return null;
            float down = Time.time;
            yield return null;
            Expect((bool)Of("splashed") && !(bool)Of("deep") && Words().note.StartsWith("너무 얕습니다"), $"the float in thin water: \"{Words().note}\", {-Ground(angler.Sim.FloatPosition):0.00} m deep");
            Expect(Words().age < 1, "told at the splash");
            yield return Wait(7);
            Expect(Words().age > 6, "the word is gone meanwhile");
            Time.timeScale = 4;
            for (float begun = Time.realtimeSinceStartup; Words().age > 1 && Time.realtimeSinceStartup - begun < 30;) yield return null;
            Time.timeScale = 1;
            Expect(Words().age <= 1 && Words().note.StartsWith("너무 얕습니다") && Time.time - down is > 55 and < 70, $"told again {Time.time - down:0} s after the splash: \"{Words().note}\"");
            yield return Wait(0.3f);
            yield return Shot("1-again");
        }

        /// The fly line across the brook, and the wheel turned as soon as the line can be laid over (FlyLine.Plan, which the refusals come from): how it rolls over.
        IEnumerator Mended()
        {
            FindAnyObjectByType<Day>().Show(24 + 11);
            // Accepted there in the editor (TackleCheck.MendStands, MendRoll).
            var stand = new Vector3(1017.99f + Land.Stream.x, 0, -801.52f + Land.Stream.y); var way = new Vector3(-0.326f, 0, -0.945f);
            var to = stand + way * 11; to.y = Brook.Level(to) + 0.6f;
            yield return Go(stand, to);
            Expect(angler.Change(Tackle.Fly), $"the fly rod in the hand, at {player.transform.position}");
            yield return Wait(1.6f);
            var cast = (FlyLine)Of("cast");
            var plan = typeof(FlyLine).GetMethod("Plan", Hidden);
            int mends = 0;
            angler.Did += (what, _) => { if (what == TackleSound.Mend) mends++; };
            for (int tries = 1; tries <= 6 && mends == 0; tries++)
            {
                angler.TakeUp(Tackle.Fly, true); // the line wound in
                Look(to);
                yield return Wait(1);
                for (int stroke = 0; stroke < 4; stroke++)
                {
                    Set(MouseButton.Left, stroke % 2 == 0);
                    float begun = Time.time;
                    while (Time.time - begun < 0.45f || Time.time - begun < 1.7f && cast.Straight < 0.8f) yield return null;
                }
                bool can = false;
                for (float begun = Time.time; !can && Time.time - begun < 10;)
                {
                    typeof(Angler).GetField("patience", Hidden).SetValue(angler, 99f);
                    if (cast.Wet && !cast.Casting) can = (bool)plan.Invoke(cast, new object[] { -(Vector3)typeof(Angler).GetProperty("LineCurrent", Hidden).GetValue(angler), 1.5f, 0, 0 });
                    yield return null;
                }
                Log($"cast {tries}: line {cast.Length:0.0} m, on the water {cast.Wet}, {(can ? "can be laid over" : $"cannot: {cast.MendRefused}")}");
                if (!can) continue;
                float rolled = 0;
                IEnumerator Time_() { for (float t = 0; t < 2; t += Time.deltaTime) { if ((float)Of("rolling") > 0) rolled += Time.deltaTime; yield return null; } }
                StartCoroutine(Time_());
                StartCoroutine(Notch(1));
                yield return Strip("1-over", 12, 0.05f);
                yield return Wait(1.5f);
                Log($"  the wheel: {mends} mends, \"{angler.Note}\"");
                if (mends > 0) Expect(rolled is > 0.25f and < 0.6f, $"it rolls over in {rolled:0.00} s");
            }
            Expect(mends > 0, "a mend was accepted");
        }

        // --- groundbait: a handful from the pouch thrown on the water where one looks

        /// At the camp shore with three worms in the pouch: Tab, the wheel to a worm, F (a face button on a pad) throws a handful where one
        /// looks; rings where it lands; cast the float onto it; some seconds later fish come sooner there (Chum.Factor above 1) and nowhere else.
        IEnumerator Groundbait()
        {
            FindAnyObjectByType<Day>().Show(Save.Clock() - Save.Clock() % 24 + 24 + 10);
            var start = player.transform.position;
            Vector3 stand = default, look = default;
            for (float d = 0; d < 400 && stand == default; d += 0.5f)
                for (int a = 0; a < 36 && stand == default; a++)
                {
                    var way = Quaternion.Euler(0, a * 10, 0) * Vector3.forward;
                    var p = start + way * d;
                    if (Ground(p) is > -0.12f and < 0.05f && Ground(p + way * 8) < -1 && Ground(p + way * 12) < -1) (stand, look) = (p, way);
                }
            Expect(stand != default, "a shore with deep water ahead");
            if (stand == default) yield break;
            var water = stand + look * 9;
            water.y = 0;
            yield return Go(stand, water);
            for (int i = 0; i < 3; i++) pouch.Put(Food.Worm);
            int worms = pouch.Count(Food.Worm);
            yield return Press(Key.Tab);
            Expect(pouch.Open, "Tab opens the pouch");
            var things = (List<Food>)typeof(Pouch).GetField("things", Hidden).GetValue(pouch);
            for (int i = 0; i < 12 && things[(int)typeof(Pouch).GetField("chosen", Hidden).GetValue(pouch)] != Food.Worm; i++) yield return Notch(1);
            Look(water);
            yield return Wait(0.3f);
            yield return Press(Key.F);
            yield return Press(Key.F); // while the hand is still out: let go by
            Expect(Chum.Count == 0, "nothing in the water before the bits come down");
            yield return Wait(1.6f);
            Expect(Chum.Count is >= 2 and <= 5 && pouch.Count(Food.Worm) == worms - 1, $"F throws one handful: {Chum.Count} bits in the water, worms {worms} to {pouch.Count(Food.Worm)}");
            yield return Shot("1-thrown");
            yield return Press(Key.Tab);
            Expect(!pouch.Open, "Tab folds it");
            // The float cast onto it: held a second, let go.
            Look(water + Vector3.up * 2);
            yield return Wait(1);
            Set(MouseButton.Left, true); yield return Wait(0.35f); Set(MouseButton.Left, false);
            yield return Wait(15);
            float there = Chum.Factor(water, Save.Clock()), away = Chum.Factor(stand + Quaternion.Euler(0, 90, 0) * look * 40, Save.Clock());
            Expect(there > 1.05f && away == 1, $"fish come sooner over it: {there:0.00} (the float lies {Vector3.Distance(angler.Sim.FloatPosition, water):0.0} m from it), {away:0.00} forty metres aside");
            Expect(Hint.Told("chum"), "told once what it does");
            yield return Shot("2-cloud");
        }

        // --- the line greased by the fire, begun from the pouch

        IEnumerator Grease()
        {
            var fire = FindAnyObjectByType<Campfire>().transform.position;
            yield return Go(fire + new Vector3(1.6f, 0, 0), fire + Vector3.up * 0.3f);
            Angler.Catches.Add(new Catch { kind = "무지개송어", kg = 0.4f, hours = Save.Clock(), where = "동쪽 물가", reach = Beats.Shore, by = "float" });
            pouch.Put(Food.Scrap);
            var making = player.GetComponent<Making>();
            yield return Press(Key.Tab);
            var things = (List<Food>)typeof(Pouch).GetField("things", Hidden).GetValue(pouch);
            for (int i = 0; i < 12 && things[(int)typeof(Pouch).GetField("chosen", Hidden).GetValue(pouch)] != Food.Scrap; i++) yield return Notch(1);
            yield return Press(Key.F);
            Expect(making.Busy && !pouch.Open, "F begins it and folds the cloth");
            yield return Wait(3); yield return Shot("1-rubbing");
            yield return Wait(8); yield return Shot("2-done");
            yield return Wait(2);
            Expect(!making.Busy && Gear.Level(Gear.Thing.Line) == 1, "the line is greased");
        }

        // --- asleep and aboard, the rod left on its rest

        /// The rod laid at the shore, a night in the bag, then the boat: pushed off, rowed, the oars in, a handful of bait from the pouch with W pressed meanwhile, and W again with it folded.
        IEnumerator Aboard()
        {
            FindAnyObjectByType<Day>().Show(Save.Clock() - Save.Clock() % 24 + 24 + 17.7);
            var boat = FindAnyObjectByType<Boat>();
            var rower = player.GetComponent<Rower>();
            var body = player.GetComponent<CharacterController>();
            var by = boat.transform.position;
            var land = boat.Sim.Uphill(boat.Sim.At); land.y = 0;
            if (land == Vector3.zero) land = -boat.transform.forward;
            land.Normalize();
            IEnumerator Hold(Key k, float seconds) { InputSystem.QueueStateEvent(keys, new KeyboardState(k)); yield return Wait(seconds); InputSystem.QueueStateEvent(keys, new KeyboardState()); yield return Wait(0.2f); }

            // The ledger rod on its rest, beside the boat.
            var stand = by + Vector3.Cross(Vector3.up, land) * 7;
            for (int i = 0; i < 80 && Ground(stand) < 0.05f; i++) stand += land * 0.1f;
            yield return Go(stand, stand - land * 20 + Vector3.up * 1.5f);
            yield return Notch(-1);
            Set(MouseButton.Left, true); yield return Wait(0.6f); Set(MouseButton.Left, false);
            yield return Wait(5);
            yield return Press(Key.F);
            yield return Wait(1);
            Expect(angler.Laid, $"the rod lies on its rest: line {angler.Sim.LineLength:0.0} m, \"{angler.Note}\"");

            var bag = player.GetComponent<Sleeper>().bag.position;
            var way = (FindAnyObjectByType<Campfire>().transform.position - bag).normalized;
            yield return Go(bag + way * 1.5f, bag + way * 0.4f + Vector3.up * 0.1f);
            yield return Press(Key.E); yield return Wait(3);
            double lay = Save.Clock();
            yield return Press(Key.E); yield return Wait(11);
            Expect(Save.Clock() - lay > 1.4 && walker.Seated && angler.Laid, $"slept {Save.Clock() - lay:0.0} hours in the bag, the rod still on its rest {angler.Laid}");
            yield return Hold(Key.W, 0.3f); yield return Wait(3.5f);
            Expect(!walker.Seated && body.enabled, "up again");

            yield return Go(by + land * 2, by + Vector3.up * 0.2f);
            yield return Press(Key.E);
            for (float begun = Time.time; !rower.Aboard && Time.time - begun < 20;) yield return null;
            Expect(rower.Aboard, "E pushes the boat off and gets in");
            yield return Hold(Key.W, 10);
            Expect((boat.transform.position - by).magnitude > 5, $"rowed {(boat.transform.position - by).magnitude:0.0} m");
            yield return Wait(4);
            yield return Press(Key.E); yield return Wait(3);
            Expect(rower.Aboard && !rower.Busy && angler.enabled && !angler.Laid && angler.Sim.LineLength < 1.3f, $"the oars in, the rod in the hand: busy {rower.Busy}, laid {angler.Laid}, line {angler.Sim.LineLength:0.0} m");
            yield return Shot("1-oars-in");

            for (int i = 0; i < 2; i++) pouch.Put(Food.Worm);
            yield return Press(Key.Tab); yield return Wait(0.8f);
            yield return Hold(Key.W, 0.5f);
            Expect(pouch.Open && !rower.Busy, $"W with the pouch open does not take the oars: open {pouch.Open}, oars {rower.Busy}");
            var things = (List<Food>)typeof(Pouch).GetField("things", Hidden).GetValue(pouch);
            for (int i = 0; i < 12 && things[(int)typeof(Pouch).GetField("chosen", Hidden).GetValue(pouch)] != Food.Worm; i++) yield return Notch(1);
            var ahead = player.transform.forward; ahead.y = 0;
            Look(Camera.main.transform.position + ahead.normalized * 8 + Vector3.down);
            yield return Press(Key.F); yield return Wait(1.6f);
            Expect(Chum.Count >= 2, $"a handful thrown from the boat: {Chum.Count} bits in the water");
            yield return Shot("2-thrown");
            yield return Press(Key.Tab); yield return Wait(0.8f);
            yield return Hold(Key.W, 0.5f);
            Expect(rower.Busy, "and with it folded W takes them");
        }

        // --- the landing net: offered, never required

        /// A tired trout of 1.5 kg on the float rod by day at a lake shore deep enough for the net: from the flat shore landed in the net with the eyes
        /// raised 45 degrees (the rod is held up by itself), landed at the tip without the net, and with the net sunk and taken back (F twice): at the tip;
        /// then from a bank about half a metre over the water, landed in the net again with the eyes on the hoop, and kept while it still lies in it.
        IEnumerator Net()
        {
            FindAnyObjectByType<Day>().Show(Save.Clock() - Save.Clock() % 24 + 24 + 11);
            // The game's own test (Angler.NetHoop) at the place one ends up standing: the hand under an eye 1.65 m over the feet, the hoop
            // a little left of the look, more than 22 cm of water under it.
            bool Reaches(Vector3 feet, Vector3 way)
            {
                var grip = feet + Vector3.up * 1.65f + Quaternion.LookRotation(way) * NetReach.Hand;
                return NetReach.Hoop(grip, 0.015f, Quaternion.Euler(0, NetReach.Aside, 0) * way, 1.699f, out _) is { } hoop && Ground(hoop) < -0.3f;
            }
            // Dry as far as the pole goes and a little further, a good way to either side: a boulder in the lake has water behind it too.
            bool Dry(Vector3 feet, Vector3 way)
            {
                for (int a = -45; a <= 45; a += 15) for (float d = 0.8f; d < 2.7f; d += 0.3f) if (Ground(feet + Quaternion.Euler(0, a, 0) * way * d) < 0) return false;
                return true;
            }
            // Open ground `low` to `high` over the lake, with the net's reach and water for the float; searched round the start.
            (Vector3, Vector3)? Stand(float low, float high, bool landBehind = false)
            {
                var at = player.transform.position;
                for (float d = 0; d < 400; d += 0.5f)
                    for (int a = 0; a < 36; a++)
                    {
                        var way = Quaternion.Euler(0, a * 10, 0) * Vector3.forward;
                        var p = at + way * d;
                        if (Ground(p) <= low || Ground(p) >= high || !Open(p)) continue;
                        for (int b = 0; b < 12; b++) // the shore need not face the way one came
                        {
                            var look = Quaternion.Euler(0, b * 30, 0) * way;
                            if (Ground(p + look * 6) < -0.8f && Reaches(new Vector3(p.x, Ground(p), p.z), look) && (!landBehind || Dry(p, -look))) return (p, look);
                        }
                    }
                return null;
            }
            // What one really stands on, a boulder, a rock or a log as Walker finds its footing, `low` to `high` over the lake (at 0), with water
            // deep enough where the net really reaches from there (NetReach, from a hand under an eye at standing height).
            (Vector3, Vector3)? OnTop(float low, float high)
            {
                var at = player.transform.position;
                int seen = 0;
                for (float d = 0; d < 600; d += 0.5f)
                    for (int a = 0; a < 72; a++)
                    {
                        var way = Quaternion.Euler(0, a * 5, 0) * Vector3.forward;
                        var p = at + way * d;
                        if (Ground(p) > 1 || !Physics.Raycast(p + Vector3.up * 5, Vector3.down, out var hit, 8, ~0, QueryTriggerInteraction.Ignore) || hit.point.y < low || hit.point.y > high) continue;
                        seen++;
                        // And deep water where the float is cast, ten metres out.
                        if (Ground(hit.point + way * 10) < -1 && Reaches(hit.point, way)) return (hit.point, way);
                    }
                Log($"no top {low}-{high} m over the lake with the net's reach in deep water; {seen} tops at that height looked at");
                return null;
            }
            var camper = player.GetComponent<Camper>();
            var be = typeof(Angler).GetMethod("Be", Hidden);
            var tired = typeof(FishingSim).GetProperty("Stamina");
            var shown = typeof(Hint).GetField("offer", Hidden);
            Vector3 stand = default, way = default;

            for (int round = 0; round < 5; round++)
            {
                if (round is 0 or 3 or 4)
                {
                    // A stand 0.35 to 0.7 m over the lake within the net's own reach (OnTop).
                    var found = round == 3 ? OnTop(0.35f, 0.7f) : Stand(-0.12f, 0.05f, round == 4);
                    Expect(found != null, $"a stand {(round switch { 0 => "on the flat shore", 3 => "on a bank half a metre over the water", _ => "with land behind" })}: {found}");
                    if (found == null) continue;
                    (stand, way) = found.Value;
                    yield return Go(stand, stand + way * 10 + Vector3.down * 0.3f, round == 3);
                    Log($"stands {player.transform.position.y:0.00} m over the lake, eye {Camera.main.transform.position.y:0.00}, looking {way}");
                }
                bool withNet = round is 0 or 3;
                string how = round switch { 0 => "flat shore, with the net", 1 => "without the net", 2 => "net sunk and taken back", 3 => "bank, with the net", _ => "turned to the land" };
                Look(stand + way * 10 + Vector3.down * 0.3f);
                yield return Wait(0.5f);
                yield return Click();
                yield return Wait(3);
                Expect((bool)Of("splashed") && angler.Sim.LineLength > 2, $"{how}: cast, line {angler.Sim.LineLength:0.0} m, \"{angler.Note}\"");
                var trout = Species.Of("무지개송어");
                be.Invoke(angler, new object[] { trout, 1.5f });
                angler.Sim.Hook(angler.Sim.FloatPosition + Vector3.down * 0.5f, 1.5f, 24, trout.nature);
                tired.SetValue(angler.Sim, 0.3f);
                yield return Wait(0.5f);
                Expect(angler.Sim.Fish == FishState.Hooked, $"{how}: a 1.5 kg trout on: {angler.Sim.Fish}");
                if (round != 1)
                {
                    Set(MouseButton.Right, true); // reeled until the net is offered
                    for (float begun = Time.realtimeSinceStartup; Time.realtimeSinceStartup - begun < 15 && Flat(angler.Sim.FishPosition - player.transform.position) > 9;) yield return null;
                    Set(MouseButton.Right, false);
                    if (round == 4)
                    {
                        // A heavy, tired fish near by and no water within the net's reach: F does nothing, and nothing breaks.
                        // Round in half a second, as one turns: in a single frame the rod's tip leaps 5 m, which the game takes for being moved elsewhere (Angler.Tick, NewRig).
                        for (float left = 180; left > 0;)
                        {
                            float by = Mathf.Min(left, 360 * Time.deltaTime, 45);
                            player.transform.Rotate(0, by, 0);
                            left -= by;
                            yield return null;
                        }
                        yield return Wait(0.3f);
                        Expect(typeof(Angler).GetMethod("NetHoop", Hidden).Invoke(angler, null) == null && angler.Sim.Fish == FishState.Hooked, $"{how}: no water for the net, the fish on: {angler.Sim.Fish}; the game's hoop: {angler.NetWhy}");
                        yield return Press(Key.F);
                        Expect(!(bool)Of("netDown") && !angler.Sim.NetOnly, $"{how}: F leaves the net where it is");
                        yield break;
                    }
                    yield return Press(Key.F);
                    bool down = (bool)Of("netDown");
                    var eye = Camera.main.transform.position;
                    float water = (float)Of("waterAt");
                    Expect(down && angler.Sim.NetOnly, $"{how}: F sinks the net: \"{angler.Note}\""
                        + (down ? "" : $"; the game's hoop: {angler.NetWhy}; eye {eye.y - water:0.00} m over the water, ground {Ground(player.transform.position) - water:0.00}, bent {angler.NetBend:0.00}, stamina {angler.Sim.Stamina:0.00}, fish {Flat(angler.Sim.FishPosition - player.transform.position):0.0} m off, offer \"{shown.GetValue(FindAnyObjectByType<Hint>())}\""));
                    yield return Wait(1.5f);
                    if (round == 3)
                    {
                        var to = ((Transform)Of("net")).position - Camera.main.transform.position;
                        walker.Pitch = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
                    }
                    else walker.Pitch = -45; // the eyes raised, as "over the net" invites; at 30 a stand level with the lake would have kept the net even when it hung on the view
                    yield return Wait(0.5f);
                    if (down && round != 3) Expect((bool)Of("netDown"), $"{how}: looking up 45 degrees leaves the net in the water");
                    yield return Shot($"{round}-sunk");
                    if (round == 2 && down)
                    {
                        yield return Press(Key.F);
                        Expect(!(bool)Of("netDown") && !angler.Sim.NetOnly, $"{how}: F again takes the net back");
                    }
                    else if (round == 2) Log($"WRONG {how}: never down, so nothing to take back");
                }
                Time.timeScale = 3;
                float start = Time.realtimeSinceStartup;
                bool reels = false;
                while (Time.realtimeSinceStartup - start < 25 && angler.Sim.Fish == FishState.Hooked)
                {
                    bool now = angler.Sim.Tension < 7;
                    if (now != reels) Set(MouseButton.Right, reels = now);
                    yield return null;
                }
                Set(MouseButton.Right, false);
                Time.timeScale = 1;
                bool inNet = (bool)Of("netted");
                Expect(angler.Sim.Fish == FishState.Landed, $"{how}: landed after {Time.realtimeSinceStartup - start:0.0} s: {angler.Sim.Fish}, \"{angler.Note}\"");
                Expect(inNet == withNet, $"{how}: {(inNet ? "in the net" : "at the tip")}");
                int had = camper.FishInBag;
                if (round == 3)
                {
                    // How it slides in over the rim, and out over it and away, though the button is pressed after 0.6 s, while it lies in the net.
                    IEnumerator Keep() { yield return new WaitForSeconds(0.6f); yield return Click(); Log("  the button was pressed"); }
                    StartCoroutine(Keep());
                    yield return Strip("3-in-the-net-and-kept", 28, 0.1f, () => camper.FishInBag > had && !angler.Keeping);
                    Expect(camper.FishInBag == had + 1, $"{how}: kept");
                    yield return Wait(1);
                    continue;
                }
                yield return Wait(0.5f);
                yield return Shot($"{round}-landed");
                walker.Pitch = 10;
                yield return Wait(2);
                yield return Shot($"{round}-held");
                yield return Click();
                yield return Wait(1.5f);
                Expect(camper.FishInBag == had + 1, $"{how}: kept");
            }
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        // --- 2. the lure and the pause menu

        IEnumerator Lure()
        {
            FindAnyObjectByType<Day>().Show(16);
            var edge = player.transform.position;
            while (Ground(edge) > -0.16f) edge.x -= 0.1f;
            yield return Go(edge, edge + new Vector3(-10, 1, 0));
            Expect(angler.Change(Tackle.Lure), "the lure rod in the hand");
            yield return Wait(1.6f);
            bool followed = false;
            for (int cast = 1; cast <= 4 && angler.Sim.Fish != FishState.Hooked; cast++)
            {
                Set(MouseButton.Left, true); yield return Wait(1.7f); Set(MouseButton.Left, false);
                yield return Wait(4);
                Log($"cast {cast}: line {angler.Sim.LineLength:0.0} m, \"{angler.Note}\"");
                if (cast == 1)
                {
                    Expect((bool)Of("splashed") && angler.Sim.LineLength > 5, "the lure is out in the water");
                    yield return Shot("1-out");
                    yield return Press(Key.Escape);
                    Expect(Time.timeScale == 0 && Cursor.lockState == CursorLockMode.None, "Esc opens the pause menu");
                    yield return Wait(1);
                    yield return Shot("2-pause");
                    yield return Press(Key.Escape);
                    yield return Wait(0.5f);
                    Expect(Time.timeScale == 1 && Cursor.lockState == CursorLockMode.Locked, "and closes it");
                    Expect(float.IsFinite((float)Of("moving")) && angler.Sim.LineLength > 5, $"the lure is as it was: {Of("moving")} m/s, line {angler.Sim.LineLength:0.0} m");
                }
                float begun = Time.time;
                bool reels = false;
                while (angler.Sim.Fish == FishState.None && angler.Sim.LineLength > 1.3f && Time.time - begun < 40)
                {
                    if (angler.Sim.Stuck) { Set(MouseButton.Right, reels = false); yield return Click(); yield return Wait(0.7f); continue; }
                    var chase = Of("chase") as Chase;
                    if (chase == null) Soon("patience");
                    bool now = (Time.time - begun) % 3 < 2.1f; // wound and stopped by turns
                    if (now != reels) Set(MouseButton.Right, reels = now);
                    if (chase is { State: ChaseState.Near } && !followed) { followed = true; Log("ok    a fish follows"); yield return Shot("3-follows"); }
                    if (chase is { State: ChaseState.Taken, Since: > 0.2f })
                    {
                        Log("ok    and takes it");
                        yield return Shot("4-takes");
                        yield return Click();
                        yield return Wait(0.3f);
                        Log($"struck: {angler.Sim.Fish}, \"{angler.Note}\"");
                    }
                    yield return null;
                }
                if (angler.Sim.Fish != FishState.Hooked)
                {
                    Set(MouseButton.Right, true);
                    for (begun = Time.time; (bool)Of("thrown") && Time.time - begun < 25;) yield return null;
                }
                Set(MouseButton.Right, false);
                yield return Wait(0.5f);
            }
            Expect(followed, "a fish followed after the pause");
            Expect(angler.Sim.Fish == FishState.Hooked, "and hangs on the lure");
            yield return Shot("5-hooked");
        }

        // --- 3. the fly: one wheel for the box and for the mend

        IEnumerator Fly()
        {
            FindAnyObjectByType<Day>().Show(24 + 12);
            var woods = FindAnyObjectByType<Wildlife>().Woods;
            var near = new List<int>();
            bool Clear(Vector3 from, Vector3 to) // of trees that spoil the cast
            {
                woods.Near(from, 16, near);
                return !Enumerable.Range(0, 21).Any(k => { var p = Vector3.Lerp(from, to, k / 20f); return near.Exists(i => woods.IsTree(i) && new Vector2(woods.At(i).x - p.x, woods.At(i).z - p.z).magnitude < 2.5f); });
            }
// 13 m of line goes out, so the water must run on for a rod and a line ahead, not only at the feet.
            Vector3 stand = default, target = default;
            foreach (var n in Brook.Down.Where(k => k.s > 180 && k.deep > 0.4f && k.half > 1 && k.speed < 1))
            {
                var up = Brook.Down.LastOrDefault(k => k.s < n.s && (k.at - n.at).magnitude > 9);
                if (up.half < 1 || up.deep < 0.3f) continue;
                var foot = n.at + new Vector2(-n.along.y, n.along.x) * (n.half + 0.6f);
                var (from, to) = (new Vector3(foot.x, 0, foot.y), new Vector3(up.at.x, up.level, up.at.y));
                var back = Vector3.ProjectOnPlane(from - to, Vector3.up).normalized * 13;
                if (Clear(from, to) && Clear(from, from + back)) { (stand, target) = (from, to); break; }
            }
            Expect(stand != default, "a bank at moving water with room for the back cast");
            if (stand == default) yield break;
            yield return Go(stand, target + Vector3.up * 0.6f);
            Log($"at {stand}, casting to {target}, the water there runs {Brook.Drift(target).magnitude:0.00} m/s");
            Expect(angler.Change(Tackle.Fly), "the fly rod in the hand");
            yield return Wait(1.6f);
            var cast = (FlyLine)Of("cast");
            int mends = 0;
            angler.Did += (what, _) => { if (what == TackleSound.Mend) mends++; };

            // The line wound in: through the box to the nymph.
            for (int i = 0; i < 4 && !angler.Nymph; i++)
            {
                string was = angler.FlyName;
                yield return Notch(1);
                Expect(angler.FlyName != was, $"the wheel ties on another fly: {was} to {angler.FlyName}");
            }
            Expect(angler.Nymph && mends == 0, "as far as the nymph");
            yield return Shot("1-nymph");

            // Cast out: the same wheel mends. Four strokes, then the line left on the water until it has lain there a moment.
            string tied = angler.FlyName;
            IEnumerator CastOut()
            {
                for (int stroke = 0; stroke < 4; stroke++)
                {
                    Set(MouseButton.Left, stroke % 2 == 0);
                    float begun = Time.time;
                    while (Time.time - begun < 0.45f || Time.time - begun < 1.7f && cast.Straight < 0.8f) yield return null;
                }
                for (float begun = Time.time; cast.Casting && Time.time - begun < 5;) yield return null;
                for (float wet = 0, begun = Time.time; wet < 1.2f && Time.time - begun < 4;) { wet = cast.Wet ? wet + Time.deltaTime : 0; yield return null; }
            }
            Vector3 Current() { var flow = Vector3.zero; for (int i = 0; i < cast.Count; i++) flow += cast.Flow[i] / cast.Count; return flow; }

            // First up the current, as most cast at a brook: the line lies along it, and the wheel says why it does not mend.
            yield return CastOut();
            Log($"up the current: line {cast.Length:0.0} m, on the water {cast.Wet}, the water under it {Current().magnitude:0.00} m/s");
            yield return Notch(1);
            Log($"  the wheel: {mends} mends, \"{angler.Note}\"");
            if (mends == 0) Expect(angler.Note.Contains("가로질러") || angler.Note.Contains("물에 뜬 줄") || angler.Note.Contains("여유") || angler.Note.Contains("흐르지 않아"), $"a mend refused says why: \"{angler.Note}\"");

            // An accepted mend is not played here: the editor's TackleCheck.MendStands shows where one is (14 of 132 casts); the built world's
            // brook did not hold them. The refusal and its words above are what the stage keeps.

            // Wound in again, the fly in the water at the feet: flies once more.
            Set(MouseButton.Right, true);
            for (float begun = Time.time; cast.Length > FlyLine.Least + 0.1f && Time.time - begun < 30;) yield return null;
            Set(MouseButton.Right, false);
            yield return Wait(1);
            int before = mends;
            Expect(cast.Length < FlyLine.Least + 0.8f, $"wound in: line {cast.Length:0.0} m, the fly in the water {cast.Wet}");
            yield return Notch(-1);
            Expect(angler.FlyName != tied && mends == before, $"the wheel ties on another fly at the water's edge: {tied} to {angler.FlyName}");
            yield return Shot("4-other-fly");
        }

        // --- 4. saving with something from the pouch in the hands: three launches, each left through the menu

        IEnumerator Choose(Food food)
        {
            yield return Press(Key.Tab);
            yield return Wait(1.2f);
            Expect(pouch.Open, "Tab opens the pouch");
            var things = (List<Food>)typeof(Pouch).GetField("things", Hidden).GetValue(pouch);
            int Chosen() => (int)typeof(Pouch).GetField("chosen", Hidden).GetValue(pouch);
            for (int i = 0; i < Pouch.Most && things[Chosen()] != food; i++) yield return Notch(1);
            Expect(things[Chosen()] == food, "the wheel finds: " + Pouch.Name(food));
            yield return Shot("1-pouch");
            yield return Press(Key.E);
            yield return Wait(0.8f);
        }

        /// The last line of the pause menu ends the game, which saves.
        IEnumerator Leave()
        {
            yield return Press(Key.Escape);
            yield return Press(Key.UpArrow);
            yield return Shot("3-menu");
            Log("done");
            yield return Press(Key.Enter);
            yield return Wait(4);
            Log("WRONG the menu did not end the game");
        }

        bool Whole => pouch.Count(Food.Feather) == 1 && pouch.Count(Food.Hair) == 1 && pouch.Count(Food.Worm) == 1;
        string Holds => $"{pouch.Count(Food.Feather)} feather, {pouch.Count(Food.Hair)} hair, {pouch.Count(Food.Worm)} worm in the pouch";

        IEnumerator Tying()
        {
            foreach (var food in new[] { Food.Worm, Food.Feather, Food.Hair }) pouch.Put(food);
            var hearth = player.GetComponent<Camper>().fire.transform.position;
            var stand = hearth + new Vector3(0.9f, 0, 0.9f);
            yield return Go(stand, stand + new Vector3(8, 1.2f, 8));
            yield return Choose(Food.Feather);
            Expect(player.GetComponent<Tying>().Busy && pouch.Count(Food.Feather) == 0, "a fly is being tied, " + Holds);
            yield return Shot("2-tying");
            yield return Leave();
        }

        IEnumerator Threading()
        {
            Expect(Whole, "after leaving in the middle of the fly: " + Holds);
            yield return Choose(Food.Worm);
            Expect(player.GetComponent<Baiting>().Busy && pouch.Count(Food.Worm) == 0, "the worm is being threaded, " + Holds);
            yield return Shot("2-threading");
            yield return Leave();
        }

        IEnumerator Kept()
        {
            Expect(Whole && angler.Bait == Angler.None, $"after leaving with the worm in the fingers: {Holds}, on the hook {angler.Bait}");
            yield return Press(Key.Tab);
            yield return Wait(1.2f);
            yield return Shot("1-pouch");
        }

        // --- a journey from before

        /// Tools/check_input.sh laid Tools/old-save/save.json in the folder, and compares it with what is written at quitting.
        IEnumerator OldSave()
        {
            Expect(Angler.Catches.Count == 41, $"the old journey goes on: {Angler.Catches.Count} catches");
            if (Angler.Catches.Count == 0) yield break;
            var last = Angler.Catches[^1];
            Expect(last.kind == Species.Old && last.released, $"the fish in the hands at quitting was let go: {last.kind}, released {last.released}");
            // The parts are handed over while the rod is being made: the fly must look as it was tied.
            Expect(angler.Pattern == 4 && angler.FlyFeather.GetColor("_BaseColor") == Angler.Shade(angler.Dressed.shade), $"the fly tied at camp is on the line and looks it: {angler.Pattern}, {angler.FlyFeather.GetColor("_BaseColor")}");
            var lamp = FindAnyObjectByType<Lantern>().lantern.position;
            Expect(Mathf.Abs(lamp.y - Ground(lamp)) < 0.5f, $"the lantern is {lamp.y - Ground(lamp):0.00} m over the ground at {lamp}");
            yield return Shot("1-begun");
            // Saved on gravel that is gone, the player is washed to the outflow and stands there.
            float deepest = 9, over = 9, still = 0;
            Vector3 before = default;
            for (float begun = Time.realtimeSinceStartup; still < 2 && Time.realtimeSinceStartup - begun < 40;)
            {
                yield return Wait(0.5f);
                var p = player.transform.position;
                float water = Brook.Level(p);
                if (!float.IsNaN(water)) deepest = Mathf.Min(deepest, Camera.main.transform.position.y - water);
                over = p.y - Ground(p);
                still = Flat(p - before) < 0.02f && Mathf.Abs(p.y - before.y) < 0.02f && over > -0.3f && player.GetComponent<CharacterController>().isGrounded ? still + 0.5f : 0;
                before = p;
            }
            Expect(deepest > 0, $"the eyes stayed over the water, at least by {deepest:0.00} m");
            Expect(still >= 2, $"the player stands: {over:0.00} m over the ground at {before}");
            yield return Shot("2-stands");
        }
    }
}
