using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

/// `-boatcheck <folder> <stage>`: plays the boat in a built game with a made-up keyboard and mouse, writes pictures and a report there, then quits.
/// One part of the round trip at a time, each under three minutes: launch, fish, island, rest, home (which leaves the boat afloat), continue, rebuild (the window changes while rowing). Nothing touches the player's own save.
public static class BoatPlay
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Begin()
    {
        var args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-boatcheck");
        if (at < 0) return;
        // Every part begins a journey of its own, so none can trip over what another left behind; only `continue` takes up where `home` ended.
        Save.Folder = Path.Combine(args[at + 1], "save-" + (args[at + 2] == "continue" ? "home" : args[at + 2]));
        var runner = new GameObject("Boat check").AddComponent<Runner>();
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
        bool left, right;
        GameObject player;
        Boat boat;

        T On<T>() => player.GetComponent<T>();
        Transform Eye => Camera.main.transform;
        Vector3 Here => boat.transform.position;
        static WaitForSeconds Wait(float s) => new(s);

        void Log(string text) { report.WriteLine($"{Time.time,6:0.0}  {text}"); File.WriteAllText(Path.Combine(folder, $"report-{stage}.txt"), report.ToString()); }
        void Expect(bool good, string what) => Log((good ? "ok    " : "WRONG ") + what);

        void Send()
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(down.ToArray()));
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left, left).WithButton(MouseButton.Right, right));
        }

        IEnumerator Press(Key key) { down.Add(key); Send(); yield return Wait(0.08f); down.Remove(key); Send(); yield return Wait(0.12f); }
        void Keys(params Key[] keys) { if (down.SequenceEqual(keys)) return; down.Clear(); down.AddRange(keys); Send(); }

        IEnumerator Shot(string name)
        {
            for (int i = 0; i < 3; i++) yield return null; // a view just turned is all motion blur
            yield return new WaitForEndOfFrame();
            var image = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), image.EncodeToJPG(88));
            Destroy(image);
        }

        void Look(Vector3 at)
        {
            var d = at - Eye.position;
            player.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0);
            On<Walker>().Pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
        }
        void Ahead(float yaw, float pitch) { player.transform.rotation = Quaternion.Euler(0, boat.Sim.Yaw + yaw, 0); On<Walker>().Pitch = pitch; }

        IEnumerator Go(Vector3 to, Vector3 look)
        {
            to.y = boat.Sim.Ground(to) + 0.05f;
            On<Walker>().enabled = On<CharacterController>().enabled = false; // or Falls takes it for a drop
            player.transform.position = to;
            yield return Wait(0.1f);
            On<Walker>().enabled = On<CharacterController>().enabled = true;
            yield return Wait(0.4f);
            Look(look);
            yield return Wait(0.3f);
        }

        /// The seam between hand and grip, and how the hull sits, kept from every frame.
        float worstStep, worstRoll, worstHand, lowest = 9;
        Vector3 lastEye;
        float lastRoll;
        bool over;
        int faults;
        void LateUpdate()
        {
            if (over) return;
            // Somebody typing on the real keyboard makes that one current, and the keys held down here would no longer count.
            keyboard?.MakeCurrent();
            mouse?.MakeCurrent();
            bool lost = boat && player && !float.IsFinite(Here.x + Here.y + Here.z + Eye.position.x + Eye.position.y + Eye.position.z + Eye.eulerAngles.y);
            if (lost || Time.realtimeSinceStartup > 180)
            {
                over = true;
                Log(lost ? $"WRONG not a number: boat {Here}, eye {Eye.position}" : "WRONG three minutes are over");
                StopAllCoroutines();
                Application.Quit();
                return;
            }
            if (!boat || !player || Time.deltaTime <= 0) return;
            var eye = Eye.position;
            if (boat.Crewed) worstStep = Mathf.Max(worstStep, (eye - lastEye).magnitude / Mathf.Max(Time.deltaTime, 0.004f));
            lastEye = eye;
            float roll = Mathf.DeltaAngle(0, boat.transform.eulerAngles.z);
            if (!boat.Crewed) worstRoll = Mathf.Max(worstRoll, Mathf.Abs(roll - lastRoll) / Time.deltaTime);
            lastRoll = roll;
        }

        IEnumerator Start()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Application.runInBackground = true;
            Application.logMessageReceived += (text, stack, type) => { if (type is LogType.Exception or LogType.Error && faults++ < 20) Log("WRONG " + text + " " + string.Join(" / ", stack.Split('\n').Take(6))); };
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            player = GameObject.Find("Player");
            boat = FindAnyObjectByType<Boat>();
            Send();
            yield return new WaitForSecondsRealtime(8);
            yield return Press(Key.Enter); // new journey, or continue
            yield return new WaitForSecondsRealtime(8);
            yield return stage switch { "launch" => Launch(), "fish" => Deep(), "island" => Isle(), "rest" => Ashore(), "home" => Home(), "rebuild" => Rebuild(), _ => Second() };
            Application.Quit();
        }

        /// Sits down in the boat at a place, the oars inboard.
        IEnumerator Float(Vector3 at, Vector3 bow)
        {
            bow -= at; bow.y = 0;
            boat.Crewed = true;
            boat.Lay(new Pose(at, Quaternion.LookRotation(bow)));
            yield return Wait(1);
            Expect(On<Rower>().Aboard, "sits in the boat");
        }

        static Vector3 Middle => new(Island.Centre.x, 0, Island.Centre.y);

        IEnumerator Launch()
        {
            var sim = boat.Sim;
            yield return Shot("01-start");
            Expect(sim.Aground > 0.05f && (Here - player.transform.position).magnitude < 16, $"lies aground by {sim.Aground:0.00} m, {(Here - player.transform.position).magnitude:0} m from the start");
            worstRoll = 0;
            yield return Wait(3);
            Expect(worstRoll < 0.5f, $"lies still on the shore, {worstRoll:0.00} deg/s");
            var land = sim.Uphill(Here);
            yield return Go(Here + land * 2.9f + Vector3.Cross(land, Vector3.up) * 0.8f, Here + land * 1.4f);
            yield return Wait(0.6f);
            yield return Shot("02-before");
            yield return Press(Key.E);
            yield return Wait(1.6f);
            yield return Shot("03-push");
            for (float t = 0; t < 12 && !boat.Crewed; t += Time.deltaTime) yield return null;
            Log($"pushed off, afloat by {-sim.Aground:0.00} m");
            yield return Wait(0.9f);
            yield return Shot("04-climb");
            yield return Wait(3.2f);
            Expect(On<Rower>().Aboard, "sits in the boat");
            if (!On<Rower>().Aboard) yield break;
            Ahead(0, 12);
            yield return Wait(0.2f);
            yield return Shot("05-seated");

            // One stroke at a time, each beat in a picture.
            worstStep = 0;
            Keys(Key.W);
            foreach (var beat in new[] { HullSim.Beat.Catch, HullSim.Beat.Drive, HullSim.Beat.Lift, HullSim.Beat.Return })
            {
                while (sim.Now != beat || sim.Phase < 0.5f) yield return null;
                yield return Shot("06-" + beat);
            }
            float began = Time.time, fastest = 0;
            int frames = Time.frameCount;
            var from = Here;
            while (Time.time - began < 14) { fastest = Mathf.Max(fastest, sim.Speed); yield return null; }
            Expect((Here - from).magnitude > 8, $"14 s of rowing: {(Here - from).magnitude:0.0} m, fastest {fastest:0.00} m/s, eye at most {worstStep:0.0} m/s, {(Time.time - began) / (Time.frameCount - frames) * 1000:0.0} ms a frame");
            Ahead(62, 24);
            while (sim.Now != HullSim.Beat.Drive || sim.Phase < 0.6f) yield return null;
            yield return Shot("07-blade-pulling");
            while (sim.Now != HullSim.Beat.Return || sim.Phase < 0.35f) yield return null;
            yield return Shot("08-blade-dripping");
            while (sim.Now != HullSim.Beat.Lift || sim.Phase < 0.5f) yield return null;
            Ahead(112, 30);
            yield return Wait(0.35f);
            yield return Shot("08-rings");
            Ahead(180, 14);
            yield return Wait(0.4f);
            yield return Shot("09-wake");
            Ahead(0, 8);
            Keys();
            from = Here;
            float before = sim.Speed;
            yield return Wait(12);
            Expect(sim.Speed < before * 0.6f && (Here - from).magnitude > 4, $"glides {(Here - from).magnitude:0.0} m in 12 s, from {before:0.00} to {sim.Speed:0.00} m/s");
            float yaw = sim.Yaw;
            Keys(Key.A); yield return Wait(6); Keys();
            Expect(Mathf.DeltaAngle(yaw, sim.Yaw) < -15, $"A turns {Mathf.DeltaAngle(yaw, sim.Yaw):0} deg in 6 s");
            yaw = sim.Yaw;
            Keys(Key.S); yield return Wait(7);
            Expect(sim.Speed < -0.2f, $"S goes astern at {sim.Speed:0.00} m/s");
            Keys();

            from = Here;
            yield return RowTo(Here + Quaternion.Euler(0, sim.Yaw + 40, 0) * Vector3.forward * 45, 6, 45);
        }

        IEnumerator Deep()
        {
            var sim = boat.Sim;
            Day.SkipTo(5.1f, 2);
            yield return Float(new Vector3(800, 0, 40), Middle);
            yield return Wait(3);
            Ahead(0, 5);
            yield return Shot("10-dawn");
            yield return Shot("11-oars-in");
            Expect(On<Angler>().enabled, $"the rod is out, {-sim.Ground(Here):0} m of water");
            yield return Fish();
        }

        IEnumerator Isle()
        {
            var sim = boat.Sim;
            var rest = boat.isle.position;
            yield return Float(rest + (rest - Middle).normalized * 45, rest);
            yield return Press(Key.W);
            yield return Wait(2);
            yield return RowTo(rest + (rest - Middle).normalized * 20, 4, 60);
            Look(Middle);
            yield return Shot("20-island");
            yield return RowTo(Middle, 8, 60, true);
            yield return Shot("21-landing");
            Log($"at the landing, aground {sim.Aground:0.00} m");
            yield return Press(Key.E);
            yield return Wait(1);
            yield return Shot("22-out");
            for (float t = 0; t < 10 && !On<CharacterController>().enabled; t += Time.deltaTime) yield return null;
            Expect(On<CharacterController>().enabled && !On<Walker>().Seated && sim.Aground > 0.05f, $"stands on the island, the boat drawn up by {sim.Aground:0.00} m");
            Look(Here);
            worstRoll = 0;
            yield return Wait(1);
            yield return Shot("23-left");
            Expect(worstRoll < 3, $"the boat lies still, {worstRoll:0.00} deg/s");
        }

        IEnumerator Ashore()
        {
            if (boat.Crewed) { Log("WRONG start: the save has the player in the boat; run this part after island or alone"); yield break; }
            boat.Lay(boat.isle);
            var ring = FindAnyObjectByType<Island>().ring.position;
            var falls = On<Falls>();
            yield return Go(ring + new Vector3(2.6f, 0, -2.2f), ring);
            yield return Wait(2);
            Expect(Island.On(falls.Camp) && File.Exists(Path.Combine(Save.Folder, "save.json")), "rested and saved at the ring");
            yield return Shot("24-ring");
            var note = On<IslandNote>().sheet.bounds.center;
            yield return Go(note + new Vector3(0.9f, 0, -0.8f), note);
            yield return Press(Key.E);
            yield return Wait(1.4f);
            yield return Shot("25-note");
            yield return Press(Key.E);
            yield return Wait(1.2f);
            Expect(!On<IslandNote>().Busy && (On<IslandNote>().sheet.bounds.center - note).magnitude < 0.02f, "the sheet is back in its place");
            var seat = FindObjectsByType<CampSpot>().First(c => c.facing);
            var top = seat.transform.TransformPoint(seat.top);
            yield return Go(top + (top - ring).normalized * 1.1f, top);
            yield return Press(Key.E);
            yield return Wait(2.4f);
            Expect(On<Camper>().Seated, "sits by the ring");
            yield return Shot("26-seated-north-wall");
            yield return Press(Key.E);
            yield return Wait(2);

            // One who wakes on the island without the boat finds it there.
            boat.Lay(boat.home);
            yield return Wait(1.5f);
            Expect(Island.On(Here), "never stranded");
        }

        IEnumerator Home()
        {
            var sim = boat.Sim;
            boat.Lay(boat.isle);
            var land = sim.Uphill(Here);
            yield return Go(Here + land * 2.9f, Here + land * 1.4f);
            yield return Press(Key.E);
            for (float t = 0; t < 14 && !On<Rower>().Aboard; t += Time.deltaTime) yield return null;
            Expect(On<Rower>().Aboard, "aboard again");
            yield return Wait(2);
            yield return Shot("29-off");
            var out_ = boat.home.rotation * Vector3.forward;
            boat.Lay(new Pose(boat.home.position + out_ * 35, boat.home.rotation * Quaternion.Euler(0, 180, 0)));
            yield return Wait(1);
            yield return Press(Key.W);
            yield return Wait(2);
            yield return RowTo(boat.home.position - out_ * 8, 6, 60, true);
            yield return Shot("30-home");
            yield return Press(Key.E);
            for (float t = 0; t < 10 && !On<CharacterController>().enabled; t += Time.deltaTime) yield return null;
            Expect(On<CharacterController>().enabled && player.transform.position.y > -0.6f, $"ashore at home, feet at {player.transform.position.y:0.00} m");
            yield return Wait(0.5f);
            Look(Here);
            yield return Wait(0.3f);
            yield return Press(Key.E);
            for (float t = 0; t < 14 && !On<Rower>().Aboard; t += Time.deltaTime) yield return null;
            Expect(On<Rower>().Aboard, "off again");
            Keys(Key.S); yield return Wait(9); Keys();
            Log($"left afloat at {Here}"); // quitting writes the journey
        }

        /// The old char itself, sent to the bait by hand: it comes too rarely to wait for.
        IEnumerator Fish()
        {
            var angler = On<Angler>();
            angler.bot = true;
            Ahead(0, 2);
            // Still gliding towards the float, the line would hang slack and the fish throw the hook.
            for (float t = 0; t < 20 && boat.Sim.Velocity.magnitude > 0.25f; t += Time.deltaTime) yield return null;
            angler.Hold = true; yield return Wait(0.9f); angler.Hold = false;
            yield return Wait(3);
            yield return Shot("12-cast");
            const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            System.Reflection.FieldInfo Field(string name) => typeof(Angler).GetField(name, hidden);
            Field("wait").SetValue(angler, 1000f);
            Field("kind").SetValue(angler, Angler.Old);
            Field("kg").SetValue(angler, 4.8f);
            Field("fish").SetValue(angler, ((global::Fish[])Field("shoal").GetValue(angler))[2]);
            var bait = angler.Sim.FloatPosition;
            Expect(angler.Sim.SendFish(bait + new Vector3(3, -1.2f, 0), 4.8f, 34), "the old char comes");
            for (float t = 0; t < 45 && angler.Sim.Fish != FishState.Taking; t += Time.deltaTime) yield return null;
            angler.Reel = true; yield return Wait(0.3f);
            angler.Hold = true; yield return null; yield return null; angler.Hold = false;
            yield return Wait(0.1f);
            Expect(angler.Sim.Fish == FishState.Hooked, "hooked");
            var start = Here;
            var way = angler.Sim.FishPosition - start; way.y = 0;
            float pulled = 0, next = 3;
            for (float t = 0; t < 75 && angler.Sim.Fish == FishState.Hooked; t += Time.deltaTime)
            {
                angler.Reel = angler.Sim.Tension < 12;
                pulled = Mathf.Max(pulled, boat.Sim.Pull.magnitude);
                if (t > next) { next = 999; yield return Shot("13-fight"); }
                yield return null;
            }
            angler.Reel = false;
            Log($"fight ended {angler.Sim.Fish}, pulled with up to {pulled:0} N, the boat moved {(Here - start).magnitude:0.0} m, {Vector3.Dot(Here - start, way.normalized):0.0} m towards where it was hooked");
            Expect(angler.Sim.Fish == FishState.Landed, "the old char landed");
            if (angler.Sim.Fish != FishState.Landed) yield break;
            for (float a = 0; a < 85; a += 60 * Time.deltaTime) { Ahead(a, 22); yield return null; } // turned at once, the line would be taken for lost
            yield return Wait(1.5f);
            yield return Shot("14-landed");
            Log($"{Angler.Catches[^1].kind} {Angler.Catches[^1].kg:0.00} kg, {Angler.Catches[^1].where}");
            angler.Reel = true; yield return null; yield return null; angler.Reel = false;
            yield return Wait(4);
            Expect(angler.Kneeling, "leans over the side to let it go");
            yield return Shot("15-release");
            yield return Wait(15);
            Expect(!angler.Kneeling && On<Walker>().Seated && On<Rower>().Aboard, "sits again");
            angler.bot = false;
        }

        /// Rows with the keys alone, as a person steers: ahead, and a turn when the bow is off.
        IEnumerator RowTo(Vector3 to, float close, float most, bool ashore = false)
        {
            float start = Time.time, heading = boat.Sim.Yaw;
            var from = Here;
            while (Time.time - start < most)
            {
                var way = to - Here; way.y = 0;
                if (way.magnitude < close || ashore && boat.Sim.Aground > 0 && boat.Sim.Velocity.magnitude < 0.05f) break;
                float off = Mathf.DeltaAngle(boat.Sim.Yaw, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
                var keys = new List<Key>();
                if (Mathf.Abs(off) < 70) keys.Add(Key.W);
                float turning = Mathf.DeltaAngle(heading, boat.Sim.Yaw) * 4;
                heading = boat.Sim.Yaw;
                off -= turning * 1.5f; // where the bow will come to rest
                if (off > 12) keys.Add(Key.D); else if (off < -12) keys.Add(Key.A);
                Keys(keys.ToArray());
                if ((int)((Time.time - start) / 4) != (int)((Time.time - start - 0.25f) / 4)) Log($"    {string.Join("+", keys)} off {off:0} turning {turning:0} speed {boat.Sim.Speed:0.00} aside {Vector3.Dot(boat.Sim.Velocity, boat.transform.right):0.00} aground {boat.Sim.Aground:0.00} {boat.Sim.Now}, W down here {keyboard.wKey.isPressed}, current keyboard {Keyboard.current?.name} W {Keyboard.current?.wKey.isPressed}, cursor {Cursor.lockState}");
                yield return Wait(0.25f);
            }
            Keys();
            Log($"rowed {(Here - from).magnitude:0} m in {Time.time - start:0} s, {(to - Here).magnitude:0} m from the goal");
            if (ashore) yield return Wait(2.5f);
        }

        /// Rows while the pipeline is made anew again and again, and asks the engine itself what it says about the water meanwhile.
        IEnumerator Rebuild()
        {
            yield return Float(new Vector3(800, 0, 40), Middle);
            yield return Press(Key.W);
            yield return Wait(2);
            Keys(Key.W);
            int lies = 0, nan = 0;
            float worst = 0, high = 0;
            for (int i = 0; i < 12; i++)
            {
                Settings.Fit(i % 2 == 0 ? 3120 : 1280, i % 2 == 0 ? 1304 : 720);
                for (int f = 0; f < 90; f++)
                {
                    var search = new UnityEngine.Rendering.HighDefinition.WaterSearchParameters { startPositionWS = Here, targetPositionWS = Here, error = 0.01f, maxIterations = 6 };
                    if (boat.water.ProjectPointOnWaterSurface(search, out var raw))
                    {
                        float y = raw.projectedPositionWS.y;
                        if (!float.IsFinite(y)) nan++;
                        else if (Mathf.Abs(y) > 0.6f) { lies++; worst = Mathf.Max(worst, Mathf.Abs(y)); }
                    }
                    high = Mathf.Max(high, Mathf.Abs(Here.y));
                    yield return null;
                }
            }
            Keys();
            Log($"the engine itself: {nan} times not a number, {lies} times over 0.6 m, at worst {worst:0.0} m");
            Expect(high < 0.4f && boat.Sim.Speed > 0.4f, $"the boat rows on at {boat.Sim.Speed:0.00} m/s and never left the water by more than {high:0.00} m");
        }

        IEnumerator Second()
        {
            Expect(On<Rower>().Aboard && boat.Crewed, $"continues in the boat at {Here}");
            Ahead(0, 10);
            yield return Wait(1);
            yield return Shot("40-continued");
            Keys(Key.W); yield return Wait(6); Keys();
            Expect(boat.Sim.Speed > 0.5f, $"rows on at {boat.Sim.Speed:0.00} m/s");
            boat.Lay(boat.home);
        }
    }
}
