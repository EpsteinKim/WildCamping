using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

/// `-framecheck <folder> <stage>`: plays the frame with a made-up keyboard and mouse, writes pictures and what it found there, then quits.
/// Saves go into that folder, never into the player's own.
public static class FrameCheck
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Begin()
    {
        var args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-framecheck");
        if (at < 0) return;
        Save.Folder = Path.Combine(args[at + 1], "save");
        var runner = new GameObject("Frame check").AddComponent<Runner>();
        UnityEngine.Object.DontDestroyOnLoad(runner.gameObject);
        (runner.folder, runner.stage) = (args[at + 1], args[at + 2]);
    }

    class Runner : MonoBehaviour
    {
        public string folder, stage;
        readonly StringWriter report = new();
        readonly List<Key> down = new();
        Keyboard keyboard;
        Mouse mouse;
        Vector2 pointer = new(5, 5);
        bool left, right;

        GameObject Player => GameObject.Find("Player");
        T On<T>() => Player.GetComponent<T>();
        Transform Eye => Camera.main.transform;

        void Log(string text) { report.WriteLine(text); File.WriteAllText(Path.Combine(folder, $"report-{stage}.txt"), report.ToString()); }
        void Expect(bool good, string what) => Log((good ? "ok    " : "WRONG ") + what);

        void Send(float wheel = 0, Vector2 delta = default)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(down.ToArray()));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer, scroll = new Vector2(0, wheel), delta = delta }.WithButton(MouseButton.Left, left).WithButton(MouseButton.Right, right));
        }

        static WaitForSecondsRealtime Wait(float s) => new(s);

        IEnumerator Press(params Key[] keys)
        {
            foreach (var key in keys)
            {
                down.Add(key); Send(); yield return Wait(0.06f);
                down.Remove(key); Send(); yield return Wait(0.12f);
            }
        }

        IEnumerator Click(bool rightOne = false)
        {
            if (rightOne) right = true; else left = true;
            Send(); yield return Wait(0.08f);
            left = right = false;
            Send(); yield return Wait(0.12f);
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var image = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), image.EncodeToJPG(88));
            Destroy(image);
        }

        void Look(Vector3 at)
        {
            var d = at - Eye.position;
            Player.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0);
            On<Walker>().Pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
        }

        void Stand(Vector3 at)
        {
            var ground = GameObject.Find("Ground").GetComponent<Terrain>();
            at.y = Mathf.Max(at.y, ground.SampleHeight(at) + ground.transform.position.y) + 0.05f;
            On<CharacterController>().enabled = false;
            Player.transform.position = at;
            On<CharacterController>().enabled = true;
        }

        static VisualElement Root => GameObject.Find("Sheet").GetComponent<UIDocument>().rootVisualElement;

        IEnumerator PointAt(string word)
        {
            var spot = Root.Query<Label>().Where(l => l.text == word).First().worldBound.center * (Screen.height / 1080f);
            pointer = new Vector2(spot.x, Screen.height - spot.y); Send(); yield return Wait(0.1f);
        }

        void ExpectPaused(string where) => Expect(Time.timeScale == 0 && Cursor.lockState == CursorLockMode.None && AudioListener.pause, $"paused {where}: time {Time.timeScale}, cursor {Cursor.lockState}, sound stopped {AudioListener.pause}");
        void ExpectPlaying(string where) => Expect(Time.timeScale == 1 && Cursor.lockState == CursorLockMode.Locked && !AudioListener.pause && GameObject.Find("Sheet") == null, $"playing {where}: time {Time.timeScale}, cursor {Cursor.lockState}, sound stopped {AudioListener.pause}, sheet there {GameObject.Find("Sheet") != null}");

        static float Percentage => ((HDRenderPipelineAsset)GraphicsSettings.currentRenderPipeline).currentPlatformRenderPipelineSettings.dynamicResolutionSettings.forcedPercentage;

        void Night()
        {
            Save.Clock = () => 22;
            var sun = FindObjectsByType<Light>().First(l => l.type == LightType.Directional);
            sun.intensity = 0.4f; sun.colorTemperature = 9000; sun.transform.rotation = Quaternion.Euler(35, 140, 0);
        }

        IEnumerator Start()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Application.runInBackground = true;
            Application.logMessageReceived += (text, stack, type) => { if (type is LogType.Exception or LogType.Error) Log("WRONG " + text + " " + stack.Split('\n').FirstOrDefault()); };
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            Send();
            Log($"{Screen.width} x {Screen.height}, rendering {Percentage:0}%");
            foreach (var (w, h) in new[] { (1920, 1080), (2560, 1440), (3024, 1964), (5120, 2880) })
                Log($"{w} x {h}: " + string.Join(", ", Enumerable.Range(0, 3).Select(q => { float p = Settings.Percentage(w, h, q); return $"{p:0.0}% = {w * h * p * p / 1e10:0.00} Mpx"; })));
            yield return stage == "1" ? First() : stage == "2" ? Second() : stage == "3" ? Third() : Fourth();
            Application.Quit();
        }

        /// Put against the face of a stone, the eye is drawn further back, and stands where it was put once the picture is done.
        IEnumerator AtAStone()
        {
            var from = Eye.position;
            var stone = FindObjectsByType<MeshCollider>().Where(c => c.name.StartsWith("rock") && !c.convex).OrderBy(c => (c.bounds.center - from).sqrMagnitude).First();
            var way = (stone.bounds.center - from).normalized;
            if (!stone.Raycast(new Ray(from, way), out var hit, 500)) { Log("WRONG no face on " + stone.name); yield break; }
            Vector3 rest = Eye.localPosition, put = hit.point - way * 0.05f, drawn = default;
            void Note(ScriptableRenderContext context, Camera cam) { if (cam == Camera.main) drawn = cam.transform.position; }
            RenderPipelineManager.beginCameraRendering += Note;
            Eye.position = put; yield return null; yield return null;
            RenderPipelineManager.beginCameraRendering -= Note;
            Expect((drawn - put).magnitude is > 0.02f and < 0.5f && (Eye.position - put).magnitude < 0.001f, $"at a stone the eye is drawn {(drawn - put).magnitude:0.000} m back and returns to {(Eye.position - put).magnitude:0.0000} m from its place");
            Eye.localPosition = rest;
        }

        IEnumerator First()
        {
            yield return Wait(6);
            yield return Shot("01-title-first");
            yield return Press(Key.Enter);
            yield return Wait(7);
            ExpectPlaying("after a new journey");
            yield return Shot("02-play");
            var home = Player.transform.position;
            yield return AtAStone();

            yield return Press(Key.Escape);
            yield return Wait(0.8f);
            ExpectPaused("walking");
            yield return Shot("03-pause-bright");
            yield return Press(Key.DownArrow, Key.DownArrow, Key.Enter);
            yield return Wait(0.6f);
            yield return Shot("04-settings-bright");
            yield return Press(Key.RightArrow, Key.DownArrow, Key.Enter, Key.DownArrow, Key.RightArrow, Key.RightArrow);
            Expect(Settings.Now.sensitivity > 1 && Settings.Now.invertY && Camera.main.fieldOfView > 66, $"keys change settings: {Settings.Now.sensitivity:0.00}, {Settings.Now.invertY}, {Camera.main.fieldOfView:0}");
            yield return Press(Key.DownArrow, Key.DownArrow, Key.LeftArrow);
            Expect(SoundLevels.Master < 1, $"master {SoundLevels.Master:0.00}");
            float before = Percentage;
            yield return Press(Key.DownArrow, Key.DownArrow, Key.DownArrow, Key.DownArrow, Key.LeftArrow);
            yield return Wait(1.5f);
            Expect(Percentage < before && GroundCover.Reach < 50, $"quality: {before:0}% to {Percentage:0}%, grass {GroundCover.Reach} m, shadows {VolumeManager.instance.stack.GetComponent<HDShadowSettings>().maxShadowDistance.value} m");
            yield return Shot("05-settings-light-quality");
            yield return Press(Key.RightArrow, Key.DownArrow, Key.LeftArrow);
            Expect(Application.targetFrameRate == 30, $"limit {Application.targetFrameRate}");
            yield return Press(Key.RightArrow, Key.DownArrow, Key.DownArrow, Key.Enter);
            yield return Wait(0.3f);
            yield return Shot("06-keys");
            yield return Press(Key.Escape, Key.Escape, Key.Escape);
            yield return Wait(0.8f);
            ExpectPlaying("after three times Esc");
            Expect(File.Exists(Path.Combine(Save.Folder, "settings.json")), "settings written");

            // A cast half loaded when the game is paused must not fly.
            var angler = On<Angler>();
            left = true; Send(); yield return Wait(0.8f);
            yield return Press(Key.Escape);
            left = false; Send(); yield return Wait(0.6f);
            ExpectPaused("loading a cast");
            yield return Press(Key.Enter);
            yield return Wait(1);
            Expect(angler.Sim.LineLength < 1.3f, $"no cast on the way back, line {angler.Sim.LineLength:0.0} m");
            left = true; Send(); yield return Wait(1); left = false; Send(); yield return Wait(2.5f);
            float line = angler.Sim.LineLength;
            right = true; Send(); yield return Wait(0.5f);
            yield return Press(Key.Escape); yield return Wait(0.5f);
            float paused = angler.Sim.LineLength; yield return Wait(0.5f);
            Expect(line > 4 && angler.Sim.LineLength == paused, $"cast {line:0.0} m, reel stands still while paused at {paused:0.0} m");
            right = false; Send();
            yield return Press(Key.Enter); yield return Wait(0.6f);
            ExpectPlaying("fishing");
            right = true; Send(); yield return Wait(15); right = false; Send();

            // Seated: rests, saves, and stays seated through a pause.
            var camper = On<Camper>();
            var fire = FindAnyObjectByType<Campfire>().transform.position;
            var stool = GameObject.Find("camp_stool").transform;
            Stand(stool.position + (stool.position - fire).normalized * 0.9f); yield return Wait(0.3f);
            Look(stool.position + Vector3.up * 0.4f); yield return Wait(0.3f);
            yield return Press(Key.E); yield return Wait(2.2f);
            Expect(camper.Seated && File.Exists(Path.Combine(Save.Folder, "save.json")), $"seated {camper.Seated}, saved {File.Exists(Path.Combine(Save.Folder, "save.json"))}");
            yield return Shot("07-seated-saved");
            down.Add(Key.W);
            yield return Press(Key.Escape); down.Remove(Key.W); Send(); yield return Wait(0.6f);
            yield return Press(Key.Enter); yield return Wait(2);

            // The camera, from near to far.
            if (!camper.Seated) { Log("stood up, sits down again"); Look(stool.position + Vector3.up * 0.4f); yield return Wait(0.2f); yield return Press(Key.E); yield return Wait(2); }
            Look(fire + Vector3.up * 0.2f); yield return Wait(0.2f);
            yield return Press(Key.C); yield return Wait(0.8f);
            yield return Shot("08-finder-near");
            Expect(On<PhotoCamera>().Busy && !angler.enabled, "camera up, rod away");
            yield return Click(); yield return Wait(0.5f);
            for (int i = 0; i < 8; i++) { Send(1); yield return null; Send(); yield return Wait(0.05f); }
            yield return Click(true); yield return Wait(1);
            yield return Shot("09-finder-long");
            yield return Click(); yield return Wait(0.5f);
            Look(new Vector3(-400, 40, home.z)); yield return Wait(0.1f);
            yield return Shot("10-finder-far-unfocused");
            yield return Click(true); yield return Wait(1.2f);
            yield return Shot("11-finder-far-focused");
            yield return Click(); yield return Wait(1.2f);
            Expect(Photos.All.Count == 3 && Directory.GetFiles(Path.Combine(Save.Folder, "photos"), "*.jpg").Length == 3, $"{Photos.All.Count} photos");
            yield return Press(Key.Escape); yield return Wait(0.3f);
            Expect(!On<PhotoCamera>().Busy && Mathf.Abs(Camera.main.fieldOfView - Settings.Now.fieldOfView) < 0.1f && Time.timeScale == 1, "Esc lowers the camera first");
            yield return Press(Key.P); yield return Wait(1.2f);
            yield return Shot("12-prints-bright");
            yield return Click(); yield return Wait(0.05f);
            yield return Shot("13-prints-leafing");
            yield return Wait(0.8f);
            yield return Shot("14-prints-second");
            yield return Press(Key.P);

            // Cooking.
            camper.GiveFish(0.6f);
            Look(fire + Vector3.up * 0.25f); yield return Wait(0.2f);
            yield return Press(Key.E); yield return Wait(1);
            Look(fire + Vector3.up * 0.25f); yield return Wait(0.2f);
            yield return Press(Key.E); yield return Wait(1);
            Expect(camper.Cooking != null && !camper.HandsFree, "cooking");
            yield return Press(Key.C);
            Expect(!On<PhotoCamera>().Busy, "no camera with the stick in hand");
            yield return Press(Key.Escape); yield return Wait(0.6f);
            ExpectPaused("cooking");
            yield return Shot("15-pause-cooking");
            yield return Press(Key.Enter); yield return Wait(0.6f);
            ExpectPlaying("cooking");
            Expect(camper.Cooking != null, "still cooking");
            Look(fire + new Vector3(-6, 1.2f, -1)); yield return Wait(0.2f);
            yield return Press(Key.E); yield return Wait(5);
            down.Add(Key.W); Send(); yield return Wait(0.3f); down.Clear(); Send(); yield return Wait(2);

            // On the wall.
            var cliff = GameObject.Find("Practice cliff").transform;
            Vector3 At(float x, float up, float near) => cliff.TransformPoint(new Vector3(-x, up, near));
            for (float near = 6; near > -6; near -= 0.05f)
                if (Physics.Raycast(At(0, 1.5f, near), -cliff.forward, out var wall, 0.75f) && Physics.Raycast(At(0, 1.5f, near), Vector3.down, out var floor, 3))
                {
                    Stand(floor.point); yield return Wait(0.3f);
                    Look(wall.point + Vector3.up * 0.15f);
                    break;
                }
            yield return Wait(0.4f);
            var foot = Player.transform.position;
            yield return Press(Key.E); yield return Wait(1);
            var climber = On<Climber>();
            Expect(climber.Climbing && !angler.enabled, $"climbing {climber.Climbing}, rod away {!angler.enabled}");
            yield return Press(Key.Escape); yield return Wait(0.6f);
            ExpectPaused("climbing");
            yield return Shot("16-pause-climbing");
            var hips = climber.Sim.Hips; yield return Wait(0.4f);
            Expect(hips == climber.Sim.Hips, "the climber hangs still");
            yield return Press(Key.Space); yield return Wait(0.6f);
            Expect(climber.Climbing && Cursor.lockState == CursorLockMode.Locked, "Space on 이어하기 does not let go of the wall");
            yield return Due(false, "on the wall");
            Save.Write();
            Log("saved on the wall: " + File.ReadAllText(Path.Combine(Save.Folder, "save.json")).Replace("\n", " "));
            Log($"foot of the wall {foot}");
            yield return Press(Key.Space); yield return Wait(4);
            Expect(!climber.Climbing && On<Walker>().enabled && !On<Walker>().HandsFull, "let go and standing");

            // Dark.
            Stand(home); Night(); yield return Wait(1);
            Look(home + new Vector3(10, 0, 8)); yield return Wait(6);
            yield return Shot("17-night-play");
            yield return Press(Key.Escape); yield return Wait(1);
            yield return Shot("18-pause-night");
            yield return Press(Key.DownArrow, Key.DownArrow, Key.Enter); yield return Wait(0.6f);
            yield return Shot("19-settings-night");
            yield return Press(Key.Escape, Key.Escape); yield return Wait(0.6f);
            yield return Press(Key.C); yield return Wait(1); yield return Shot("20-finder-night");
            yield return Press(Key.C); yield return Wait(0.3f);
            yield return Press(Key.P); yield return Wait(1.2f); yield return Shot("21-prints-night");
            yield return Press(Key.P);

            // Leave from somewhere that can be recognised.
            Stand(home + new Vector3(30, 0, 12)); yield return Wait(0.5f);
            Look(home); yield return Wait(0.3f);
            Log($"left at {Player.transform.position} yaw {Player.transform.eulerAngles.y:0.0} pitch {On<Walker>().Pitch:0.0}");
            yield return Press(Key.Escape); yield return Wait(0.5f);
            yield return Press(Key.UpArrow, Key.Enter);
            yield return Wait(5);
            Log("WRONG 나가기 did not quit");
        }

        static string Slot => Path.Combine(Save.Folder, "save.json");

        /// The five minutes are over: does the journey write itself down now?
        IEnumerator Due(bool should, string where)
        {
            var before = File.GetLastWriteTimeUtc(Slot); // 1601 when there is none
            var unsaved = typeof(Frame).GetField("unsaved", Inside);
            unsaved.SetValue(FindAnyObjectByType<Frame>(), 1e6f);
            yield return Wait(1);
            Expect(File.GetLastWriteTimeUtc(Slot) != before == should, $"{(should ? "saves" : "does not save")} by itself {where}");
            unsaved.SetValue(FindAnyObjectByType<Frame>(), 0f);
        }

        IEnumerator Second()
        {
            yield return Wait(9);
            yield return Shot("30-title-with-save");
            yield return Press(Key.Enter);
            while (Cursor.lockState != CursorLockMode.Locked) yield return null;
            yield return Press(Key.Escape); yield return Wait(3);
            Expect(Time.timeScale == 0 && GameObject.Find("Sheet") != null, "paused during the fade, the page stays");
            yield return Press(Key.Escape); yield return Wait(1);
            ExpectPlaying("after continuing");
            Log($"continued at {Player.transform.position} yaw {Player.transform.eulerAngles.y:0.0} pitch {On<Walker>().Pitch:0.0}, {Photos.All.Count} photos, sensitivity {Settings.Now.sensitivity:0.00}, invert {Settings.Now.invertY}");
            yield return Shot("31-continued");

            // The mouse.
            yield return Press(Key.Escape); yield return Wait(0.6f);
            yield return PointAt("설정"); yield return Click(); yield return Wait(0.3f);
            yield return PointAt("음악");
            pointer.x = Screen.height / 1080f * (120 + 330 + 75); Send(); yield return Wait(0.1f); yield return Click();
            Expect(Mathf.Abs(SoundLevels.Music - 0.25f) < 0.06f, $"mouse sets music to {SoundLevels.Music:0.00}");
            yield return PointAt("돌아가기"); yield return Click(); yield return Wait(0.2f);
            yield return PointAt("새로 시작"); yield return Click(); yield return Wait(0.3f);
            yield return Shot("32-ask");
            yield return PointAt("처음부터 시작한다"); yield return Click();
            yield return Wait(12);
            ExpectPlaying("in the newly loaded scene");
            Expect(Photos.All.Count == 0 && File.Exists(Path.Combine(Save.Folder, "save-previous.json")), $"a fresh start: {Photos.All.Count} photos at {Player.transform.position}, old save kept aside");
            yield return Shot("33-anew");

            yield return Press(Key.C); yield return Wait(0.8f);
            yield return Due(false, "with the camera up");
            yield return Press(Key.C); yield return Wait(0.8f);
            yield return Due(true, "standing on the shore");
            var held = new List<double>();
            for (int i = 0; i < 9; i++)
            {
                yield return Wait(0.3f);
                var clock = System.Diagnostics.Stopwatch.StartNew();
                Save.WriteAside();
                held.Add(clock.Elapsed.TotalMilliseconds);
            }
            Expect(held.OrderBy(t => t).ElementAt(4) < 2, "saving by itself holds the frame up for " + string.Join(" ", held.Select(t => t.ToString("0.00"))) + " ms");
        }

        /// Only pictures, for another screen size; leaves from the title, which must not touch the save.
        IEnumerator Third()
        {
            string slot = Path.Combine(Save.Folder, "save.json"), before = File.ReadAllText(slot);
            yield return Wait(6);
            Log($"{Screen.width} x {Screen.height}, rendering {Percentage:0.0}%");
            yield return Shot("40-title-large");
            yield return Press(Key.DownArrow, Key.DownArrow, Key.Enter); yield return Wait(0.5f);
            yield return Shot("41-settings-large");
            Expect(File.ReadAllText(slot) == before, "the title leaves the save alone");
        }

        IEnumerator Credits(string name, int pages)
        {
            for (int i = 1; i <= pages; i++)
            {
                yield return Wait(0.3f);
                yield return Shot($"{name}-{i}");
                var body = Root.Q(className: "body");
                float end = body.Children().Last().worldBound.yMax, room = body.worldBound.yMax, side = body.Children().Max(l => l.worldBound.xMax);
                Expect(Root.Query<Label>().Where(l => l.text == $"{i} / {pages}").First() != null && end <= room && side <= body.worldBound.xMax + 1, $"credits page {i}: text ends at {end:0} of {room:0}");
                if (i % 2 == 0) yield return Press(Key.RightArrow); else { yield return PointAt("다음 장"); yield return Click(); }
            }
        }

        static readonly System.Reflection.BindingFlags Inside = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;

        /// Puts a tired fish on the hook in front of the player.
        IEnumerator Land(string kind, int model, float kg)
        {
            var angler = On<Angler>();
            object Field(string name) => typeof(Angler).GetField(name, Inside).GetValue(angler);
            void Put(string name, object value) => typeof(Angler).GetField(name, Inside).SetValue(angler, value);
            Put("kind", kind); Put("kg", kg); Put("fish", ((global::Fish[])Field("shoal"))[model]);
            var sim = angler.Sim;
            typeof(FishingSim).GetField("fish", Inside).SetValue(sim, Activator.CreateInstance(typeof(FishingSim).GetField("fish", Inside).FieldType));
            var body = typeof(FishingSim).GetField("fish", Inside).GetValue(sim);
            var at = Player.transform.position + Player.transform.forward * 2.2f;
            body.GetType().GetField("At").SetValue(body, at); body.GetType().GetField("Before").SetValue(body, at);
            typeof(FishingSim).GetField("fish", Inside).SetValue(sim, body);
            typeof(FishingSim).GetField("mass", Inside).SetValue(sim, kg);
            typeof(FishingSim).GetProperty("Fish").SetValue(sim, FishState.Landed);
            typeof(Angler).GetMethod("On", Inside).Invoke(angler, new object[] { FishingEvent.Landed });
            yield return Wait(2.2f);
        }

        /// Credits, notebook, letting go, light against the sun, first-time words. On a large screen only the pages.
        IEnumerator Fourth()
        {
            yield return Wait(10);
            yield return Shot("50-title");
            yield return PointAt("만든 것들"); yield return Click();
            yield return Credits("51-credits", 6);
            yield return PointAt("돌아가기"); yield return Click(); yield return Wait(0.3f);
            yield return PointAt("새로 시작"); yield return Click();
            while (Cursor.lockState != CursorLockMode.Locked) yield return null;
            var home = Player.transform.position;
            yield return Wait(4);
            yield return Shot("52-first-words");
            yield return Press(Key.N); yield return Wait(1.2f);
            yield return Shot("53-notebook-empty");
            yield return Press(Key.N);

            var day = FindAnyObjectByType<Day>();
            var angler = On<Angler>();
            var bounce = On<Bounce>();
            var ground = GameObject.Find("Ground").GetComponent<Terrain>();
            var edge = home;
            while (ground.SampleHeight(edge) + ground.transform.position.y > -0.16f) edge.x -= 0.1f;
            var probe = new Color[2]; RenderSettings.ambientProbe.Evaluate(new[] { Vector3.up, Vector3.right }, probe); Log($"ambient light: from above {probe[0]}, from behind the player {probe[1]}");
            Bounce.Returned(-bounce.sun.transform.forward, bounce.sun.intensity, 1).Evaluate(new[] { Vector3.up, Vector3.right }, probe); Log($"returned light: from above {probe[0]}, from behind the player {probe[1]}");
            void Face(float pitch) { Player.transform.rotation = Quaternion.Euler(0, -90, 0); On<Walker>().Pitch = pitch; }

            if (Screen.height < 2000)
            {
                Stand(edge); Face(4); yield return Wait(1);
                yield return Land("무지개송어", 0, 1.4f);
                yield return Shot("60-sun-after");
                bounce.enabled = false; yield return Wait(0.7f); yield return Shot("60-sun-before"); bounce.enabled = true; yield return Wait(0.5f);
                StartCoroutine(Click(true));
                yield return Wait(0.8f); yield return Shot("61-let-go-1");
                Expect(angler.Kneeling && On<Walker>().Seated, "kneeling");
                Hint.Say(""); yield return Press(Key.N, Key.C); Hint.Say(""); Expect(angler.Kneeling && !On<PhotoCamera>().Busy && !On<Walker>().HandsFull, "nothing else is taken out while kneeling");
                yield return Wait(0.5f); yield return Shot("61-let-go-2");
                yield return Wait(1.3f); yield return Shot("61-let-go-3");
                float till = (float)typeof(Angler).GetField("letting", Inside).GetValue(angler);
                yield return Wait(Mathf.Max(0, 4.15f - till)); yield return Shot("61-let-go-4");
                yield return Wait(0.25f); yield return Shot("61-let-go-5");
                yield return Wait(0.5f); yield return Shot("61-let-go-6");
                while (angler.Kneeling) yield return null;
                Expect( !On<Walker>().Seated && Angler.Catches[^1].released && Mathf.Abs(Eye.localPosition.y - 1.65f) < 0.01f, $"stands again, {Angler.Catches[^1].kind} let go at {Angler.Catches[^1].where}");
                yield return Shot("61-let-go-7");

                Stand(home); Face(4); yield return Wait(0.5f);
                yield return Land("피라미", 1, 0.06f);
                yield return Shot("62-away-from-water");
                yield return Click(true); yield return Wait(0.3f);
                Expect(!angler.Kneeling && angler.Sim.Fish == FishState.Landed, "no letting go away from the water");
                yield return Click(); yield return Wait(0.3f);
                Expect(angler.Sim.Fish == FishState.None && !Angler.Catches[^1].released && On<Camper>().FishInBag == 1, "kept");

                // The things of the camp, from inland against the sun.
                var fire = FindAnyObjectByType<Campfire>().transform.position;
                Stand(fire + new Vector3(4.5f, 0, 1.5f)); Look(fire + Vector3.up * 0.4f); yield return Wait(1.5f);
                yield return Shot("63-camp-after");
                bounce.enabled = false; yield return Wait(0.7f); yield return Shot("63-camp-before"); bounce.enabled = true;

                day.Show(24 + 5.7); Stand(edge); Face(4); yield return Wait(2);
                yield return Land(Angler.Old, 2, 4.7f);
                yield return Shot("64-old-1");
                StartCoroutine(Click(true)); yield return Wait(4.5f); yield return Shot("64-old-2");
                yield return Wait(6.7f); yield return Shot("64-old-3");
                yield return Wait(1.8f); yield return Shot("64-old-4");
                while (angler.Kneeling) yield return null;

                day.Show(24 + 23.5); Face(4); yield return Wait(3);
                yield return Land("무지개송어", 0, 2.1f);
                yield return Shot("65-night-after");
                bounce.enabled = false; yield return Wait(0.7f); yield return Shot("65-night-before"); bounce.enabled = true;
                yield return Click();
                day.Show(24 + 11); yield return Wait(2);
                yield return Land("무지개송어", 0, 0.8f); yield return Shot("66-noon"); yield return Click();
            }
            else Angler.Catches.AddRange(new[] { new Catch { kind = "무지개송어", kg = 1.4f, hours = 18.2, where = "동쪽 물가" }, new Catch { kind = "피라미", kg = 0.06f, hours = 11, where = "잠긴 나무", released = true } });
            Stand(home); Face(0); yield return Wait(1);
            yield return Press(Key.N); yield return Wait(1.4f);
            yield return Shot("70-notebook");
            for (int i = 0; i < Notebook.MapAt; i++) { yield return Press(Key.E); yield return Wait(1.4f); }
            yield return Shot("70-map");
            Expect(On<Walker>().HandsFull, "turned over to the map");
            yield return Press(Key.N); yield return Wait(0.3f);
            Expect(!On<Walker>().HandsFull, "notebook put away");

            yield return Press(Key.Escape); yield return Wait(0.6f);
            yield return PointAt("설정"); yield return Click(); yield return Wait(0.3f);
            yield return Shot("71-settings");
            yield return PointAt("조작 안내"); yield return Click(); yield return Wait(0.3f);
            yield return Shot("72-keys");
            yield return Press(Key.Escape);
            yield return PointAt("만든 것들"); yield return Click(); yield return Wait(0.3f);
            yield return Press(Key.Escape, Key.Escape, Key.Escape); yield return Wait(0.6f);
            ExpectPlaying("after credits, settings and pause");

            Save.Write();
            Expect(!Hint.First("walk") && Hint.First("check"), "the first words were said");
            Save.Continue(); yield return null;
            Expect(!Hint.First("walk") && Hint.First("check"), "and are not said again after loading");
            if (Screen.height < 2000) Expect(Angler.Catches.Count(c => c.released) == 2, "released fish are remembered after loading");
            Save.Restart(); yield return null;
            Expect(Hint.First("walk"), "a new journey says them again");
        }
    }
}
