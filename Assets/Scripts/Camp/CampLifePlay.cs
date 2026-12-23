using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

/// `-campcheck <folder> <stage>`: plays the camp's chores in a built game with a made-up keyboard and mouse, writes pictures and a report there, then quits.
/// Stage 1 does everything and saves, stage 2 continues that save; the named stages are in PolishPlay.cs. Nothing touches the player's own save.
public static partial class CampLifePlay
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Begin()
    {
        var args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-campcheck");
        if (at < 0) return;
        Save.Folder = Path.Combine(args[at + 1], "save");
        var runner = new GameObject("Camp check").AddComponent<Runner>();
        UnityEngine.Object.DontDestroyOnLoad(runner.gameObject);
        (runner.folder, runner.stage) = (args[at + 1], args[at + 2]);
    }

    partial class Runner : MonoBehaviour
    {
        public string folder, stage;
        readonly StringWriter report = new();
        readonly List<Key> down = new();
        Keyboard keyboard;
        Mouse mouse;
        bool left;

        GameObject player;
        T On<T>() => player.GetComponent<T>();
        Transform Eye => Camera.main.transform;
        static WaitForSeconds Wait(float s) => new(s);

        void Update()
        {
            if (Time.realtimeSinceStartup < 180) return;
            Log("WRONG not finished after three minutes");
            Application.Quit();
            enabled = false;
        }

        void Log(string text) { report.WriteLine(text); File.WriteAllText(Path.Combine(folder, $"report-{stage}.txt"), report.ToString()); }
        void Expect(bool good, string what) => Log((good ? "ok    " : "WRONG ") + what);

        void Send(float wheel = 0)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(down.ToArray()));
            InputSystem.QueueStateEvent(mouse, new MouseState { scroll = new Vector2(0, wheel) }.WithButton(MouseButton.Left, left));
        }

        IEnumerator Press(Key key) { down.Add(key); Send(); yield return Wait(0.08f); down.Remove(key); Send(); yield return Wait(0.12f); }
        IEnumerator Hold(float seconds) { left = true; Send(); yield return Wait(seconds); left = false; Send(); yield return Wait(0.05f); }
        IEnumerator Wheel(int way) { Send(way); yield return null; Send(); yield return Wait(0.1f); }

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
            player.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0);
            On<Walker>().Pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
        }

        IEnumerator Go(Vector3 to, Vector3 look)
        {
            var ground = GameObject.Find("Ground").GetComponent<Terrain>();
            to.y = ground.SampleHeight(to) + ground.transform.position.y + 0.05f;
            On<Walker>().enabled = On<CharacterController>().enabled = false; // or Falls takes it for a drop
            player.transform.position = to;
            yield return Wait(0.1f);
            On<Walker>().enabled = On<CharacterController>().enabled = true;
            yield return Wait(0.4f);
            Look(look);
            yield return Wait(0.3f);
        }

        IEnumerator Start()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Application.runInBackground = true;
            Application.logMessageReceived += (text, stack, type) =>
            {
                if (type is not (LogType.Exception or LogType.Error)) return;
                Log("WRONG " + text + " " + string.Join(" / ", stack.Split('\n').Take(6)));
                if (type == LogType.Exception) Application.Quit(); // the play has stopped, and everybody's builds wait for this game
            };
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            player = GameObject.Find("Player");
            Send();
            yield return new WaitForSecondsRealtime(8);
            Log($"{Time.unscaledDeltaTime * 1000:0} ms a frame");
            yield return Press(Key.Enter); // new journey, or continue
            yield return new WaitForSecondsRealtime(8);
            yield return stage switch { "1" => First(), "2" => Second(), _ => Polish() };
            Log("done");
            Application.Quit();
        }

        IEnumerator First()
        {
            var fire = FindAnyObjectByType<Campfire>();
            var pot = FindAnyObjectByType<Pot>();
            var hearth = fire.transform.position;
            var forage = On<Forage>();
            var pouch = On<Pouch>();
            var home = player.transform.position;

            // One thing of each kind, walked to and picked.
            foreach (var food in new[] { Food.Mushroom, Food.Garlic, Food.Berries, Food.Twigs })
            {
                Forage.Find find = null;
                for (int i = 0; i < 60 && find == null; i++)
                {
                    var p = hearth + Quaternion.Euler(0, 20 + i * 24, 0) * Vector3.right * (60 + i * 8);
                    if (Landscape.ShoreDistance(p.x, p.z) < 15) continue;
                    yield return Go(p, p + Vector3.forward);
                    yield return Wait(0.5f);
                    find = forage.Around.FirstOrDefault(f => f.food == food);
                }
                if (find == null) { Log("WRONG no " + food); continue; }
                yield return Go(find.at + new Vector3(-0.8f, 0, -0.7f), find.at);
                yield return Wait(1.5f);
                yield return Shot("find-" + food);
                yield return Press(Key.E);
                yield return Wait(0.6f); yield return Shot("reach-" + food); yield return Wait(1);
                yield return Shot("pick-" + food);
                yield return Wait(2.5f);
                Expect(pouch.Has(food) && On<Walker>().enabled && !On<Walker>().Seated, $"picked {food}: there {pouch.Has(food)}, walking {On<Walker>().enabled}, held still {On<Walker>().Seated}");
            }
            yield return Press(Key.Tab); yield return Wait(1);
            yield return Wheel(1); yield return Wait(0.4f);
            yield return Shot("pouch");
            Expect(!On<Angler>().enabled, "rod away while the cloth is open");
            yield return Press(Key.Tab); yield return Wait(0.8f);
            Expect(On<Angler>().enabled, "rod back");

            // Fire, water, soup.
            yield return Go(hearth + new Vector3(-0.8f, 0, -0.9f), hearth + Vector3.up * 0.2f);
            yield return Press(Key.E); yield return Wait(4.4f); // the match
            Expect(fire.Sim.Lit, "lit");
            var stood = pot.transform.position;
            yield return Go(stood + new Vector3(0.4f, 0, 1), stood + Vector3.up * 0.07f);
            yield return Press(Key.E); yield return Wait(0.8f);
            var shore = home;
            var ground = GameObject.Find("Ground").GetComponent<Terrain>();
            while (ground.SampleHeight(shore) + ground.transform.position.y > -0.08f) shore.x -= 0.25f;
            yield return Go(shore, new Vector3(shore.x - 1.2f, 0, shore.z));
            yield return Shot("pot-in-hand");
            yield return Press(Key.E); yield return Wait(0.65f); yield return Shot("filling"); yield return Wait(1.8f);
            Expect(pot.Sim.water > 0.95f, $"water {pot.Sim.water:0.00}");
            yield return Go(hearth + new Vector3(-0.8f, 0, -0.9f), hearth + Vector3.up * 0.2f);
            yield return Press(Key.E); yield return Wait(1);
            Expect(pot.Hung, "hung");
            On<Camper>().GiveFish(0.6f);
            Look(pot.transform.position + Vector3.up * 0.09f); yield return Wait(0.3f);
            yield return Press(Key.E); yield return Wait(1.4f); // the hand lets it fall in
            yield return Press(Key.Tab); yield return Wait(1);
            Look(pot.transform.position + Vector3.up * 0.09f); yield return Wait(0.2f);
            for (int i = 0; i < 2; i++) { yield return Press(Key.E); yield return Wait(1.5f); }
            yield return Press(Key.Tab); yield return Wait(0.7f);
            Expect(pot.Sim.pieces.Count == 3, $"in the pot: {string.Join(", ", pot.Sim.pieces.Select(p => p.food))}");
            yield return Wait(5); yield return Wheel(-1); yield return Wait(1); pot.Pass(195);
            Look(pot.transform.position + Vector3.up * 0.09f); yield return Wait(0.5f);
            left = true; Send(); yield return Wait(1.4f); yield return Shot("stirring"); left = false; Send(); yield return Wait(0.6f);
            Log($"{pot.Sim.temperature:0} C, boil {pot.Sim.Boil:0.00}");
            yield return Press(Key.E); yield return Wait(3.2f);
            Look(hearth + new Vector3(-20, 1, -4)); yield return Wait(0.4f);
            yield return Shot("bowl");
            for (int i = 0; i < 4; i++) { yield return Hold(0.1f); yield return Wait(0.5f); if (i == 1) yield return Shot("eating"); yield return Wait(1.3f); }
            yield return Wait(1.2f); yield return Shot("eaten");
            Expect(Warmth.Level > 0.5f && On<Camper>().HandsFree, $"warmth {Warmth.Level:0.00}");

            // Tea.
            var flask = On<Flask>();
            yield return Go(flask.standing.transform.position + new Vector3(1, 0, 0.9f), flask.standing.transform.position + Vector3.up * 0.15f);
            yield return Press(Key.E);
            Expect(!flask.standing.activeSelf, "flask taken");
            pot.Sim.Empty(); pot.Sim.Fill(); pot.Sim.Add(Food.Berries); pot.Pass(220);
            yield return Go(hearth + new Vector3(-0.8f, 0, -0.9f), pot.transform.position + Vector3.up * 0.09f);
            yield return Press(Key.T); yield return Wait(1); yield return Shot("flask-filling"); yield return Wait(2);
            yield return Go(home, home + new Vector3(-20, 3, -6));
            yield return Press(Key.T); yield return Wait(1.25f); yield return Shot("flask-pouring"); yield return Wait(1.8f);
            yield return Shot("flask-cup");
            for (int i = 0; i < 3; i++) { yield return Hold(0.1f); yield return Wait(0.5f); if (i == 0) yield return Shot("flask-drinking"); yield return Wait(1.4f); }
            yield return Wait(0.6f);
            Expect(On<Camper>().HandsFree, "cup away");

            // Wood.
            var chopper = On<Chopper>();
            var block = chopper.block.GetComponentInChildren<Renderer>().bounds;
            var top = new Vector3(block.center.x, block.max.y, block.center.z);
            int Pile() => chopper.woodpile.Cast<Transform>().Count(t => t.gameObject.activeSelf);
            int before = Pile();
            yield return Go(top + new Vector3(-0.9f, 0, -0.5f), top);
            yield return Press(Key.E); yield return Wait(1.8f);
            Look(top + Vector3.up * 0.34f); yield return Wait(0.2f); yield return Shot("chop-ready");
            left = true; Send(); yield return Wait(1); yield return Shot("chop-raised"); Look(top + Vector3.up * 0.34f); left = false; Send();
            yield return Wait(0.5f); yield return Shot("chop-split"); yield return Wait(2);
            Look(top); yield return Wait(0.2f); yield return Press(Key.E); yield return Wait(2.6f);
            Expect(Pile() == before + 2, $"pile {before} to {Pile()}");

            // Night under the tarp, then a walk with the lantern.
            var sleeper = On<Sleeper>();
            var bag = sleeper.bag.position;
            var way = (hearth - bag).normalized;
            yield return Go(bag + way * 1.5f, bag + way * 0.4f + Vector3.up * 0.1f);
            yield return Press(Key.E); yield return Wait(3);
            yield return Shot("lying");
            yield return Press(Key.E); yield return Wait(1.2f); yield return Shot("eyes-closing"); yield return Wait(7);
            yield return Wait(4); yield return Shot("woken");
            Expect(Mathf.Abs(Mathf.DeltaAngle(Day.Hour * 15, 23 * 15)) < 10, $"woke at {Day.Hour:0.0}");
            Expect(File.Exists(Path.Combine(Save.Folder, "save.json")), "saved by sleeping");
            down.Add(Key.W); Send(); yield return Wait(0.3f); down.Clear(); Send(); yield return Wait(3);
            Expect(On<CharacterController>().enabled && !On<Walker>().Seated, "up again");
            var lantern = On<Lantern>();
            var lamp = lantern.lantern.position;
            yield return Go(lamp + new Vector3(0.8f, 0, 0.9f), lamp + Vector3.up * 0.15f);
            yield return Press(Key.E); yield return Wait(1);
            Expect(lantern.Busy && lantern.flame.enabled, "lantern in hand and lit");
            yield return Go(hearth + new Vector3(8, 0, 4), hearth + new Vector3(30, 1, 12));
            yield return Wait(4); yield return Shot("lantern-night");
            down.Add(Key.W); Send(); yield return Wait(1.2f); yield return Shot("lantern-walking"); down.Clear(); Send(); yield return Wait(1);
            Look(Eye.position + player.transform.forward * 2 + Vector3.down * 1.8f); yield return Wait(0.2f);
            yield return Press(Key.E); yield return Wait(1.5f); yield return Shot("lantern-down");
            Expect(!lantern.Busy && Mathf.Abs(lantern.lantern.position.y - ground.SampleHeight(lantern.lantern.position) - ground.transform.position.y) < 0.05f, "put down on the ground");
            Save.Write();
            Log("left: " + Left());
        }

        string Left() => $"lantern {On<Lantern>().lantern.position}, pot hung {FindAnyObjectByType<Pot>().Hung}, pile {On<Chopper>().woodpile.Cast<Transform>().Count(t => t.gameObject.activeSelf)}, flask taken {!On<Flask>().standing.activeSelf}";

        IEnumerator Second()
        {
            yield return Wait(1);
            Expect(File.ReadAllLines(Path.Combine(folder, "report-1.txt")).Contains("left: " + Left()), "continued as it was left: " + Left());
            yield return Shot("continued");
        }
    }
}
