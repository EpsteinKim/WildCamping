using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Plays the camp of the saved world by hand without play mode, and holds the hand against the stick in every pose of a roast. Renders the pictures named in
/// Logs/camp/shots.txt, five a run at most, to Logs/camp. The scene is not saved.
public static class CampCheck
{
    public static void Run()
    {
        foreach (var m in AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => a.GetName().Name == "WildCamping.Tests" ? a.GetTypes() : Type.EmptyTypes).Where(t => t.Name == "CookingTests").SelectMany(t => t.GetMethods()).Where(m => m.GetCustomAttributes().Any(a => a.GetType().Name == "TestAttribute")))
            try { m.Invoke(Activator.CreateInstance(m.DeclaringType), null); Debug.Log("CAMPTEST ok " + m.Name); } catch (Exception e) { Debug.Log("CAMPTEST FAIL " + m.Name + " " + e.InnerException?.Message.Replace('\n', ' ')); }

        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var player = GameObject.Find("Player");
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        UnityEngine.Object.FindAnyObjectByType<Trees>().Spawn();
        Physics.SyncTransforms();

        var cam = Camera.main;
        var eye = cam.transform;
        var fire = UnityEngine.Object.FindAnyObjectByType<Campfire>();
        var camper = player.GetComponent<Camper>();
        var walker = player.GetComponent<Walker>();
        UnityEngine.Object.DestroyImmediate(player.GetComponent<Angler>());
        typeof(Walker).GetField("eye", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(walker, eye);
        fire.Begin();
        UnityEngine.Object.FindAnyObjectByType<Pot>().Begin();
        typeof(Boat).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(UnityEngine.Object.FindAnyObjectByType<Boat>(), null); // the rower holds its oars
        camper.Begin();
        var hands = player.GetComponent<Hands>();
        hands.Setup();
        float furthest = 0;
        var log = new StringWriter();
        fire.Ignited += () => log.WriteLine("event Ignited");
        fire.LogLanded += () => log.WriteLine("event LogLanded");
        camper.Turned += () => log.WriteLine("event Turned");
        camper.Sat += s => log.WriteLine("event Sat " + s);
        camper.Ate += d => log.WriteLine("event Ate " + d);

        var all = UnityEngine.Object.FindObjectsByType<ParticleSystem>();
        void Play(float seconds, bool use = false, bool turn = false, float push = 0, bool leave = false)
        {
            const float dt = 1 / 30f;
            for (float t = 0; t < seconds; t += dt)
            {
                fire.Tick(dt);
                eye.localRotation = Quaternion.Euler(walker.Pitch, 0, 0);
                camper.Tick(dt, use, turn, push, leave);
                if (camper.Cooking != null)
                {
                    var fist = new HandPose();
                    camper.Held[1].Place(1, fist);
                    furthest = Mathf.Max(furthest, Vector3.Distance(fist.Wrist, Hands.Shoulder(eye, 1)));
                }
                hands.Draw(dt);
                use = false; push = 0;
                eye.localRotation = Quaternion.Euler(walker.Pitch, 0, 0);
                foreach (var p in all) p.Simulate(dt, true, false);
            }
        }
        void Look(Vector3 at)
        {
            var d = at - eye.position;
            player.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0);
            walker.Pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            eye.localRotation = Quaternion.Euler(walker.Pitch, 0, 0);
            Physics.SyncTransforms();
        }
        void Stand(Vector3 from, Vector3 at)
        {
            var p = fire.transform.position + from;
            p.y = ground.SampleHeight(p) + ground.transform.position.y;
            player.transform.position = p;
            Look(at);
        }
        string Hint() => typeof(Hint).GetField("self", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null) is Hint h ? (string)typeof(Hint).GetField("offer", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(h) : "";

        Directory.CreateDirectory("Logs/camp");
        var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        var wanted = File.Exists("Logs/camp/shots.txt") ? File.ReadAllText("Logs/camp/shots.txt").Split(new[] { ' ', '\n' }, StringSplitOptions.RemoveEmptyEntries).Take(5).ToArray() : Array.Empty<string>();
        void Shot(string name, int frames = 40)
        {
            if (!wanted.Contains(name)) return;
            BodyCheck.Render(cam, Mathf.Min(frames, 30));
            RenderTexture.active = rt;
            image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            File.WriteAllBytes("Logs/camp/" + name + ".jpg", image.EncodeToJPG(90));
        }
        Vector3 hearth = fire.transform.position, coals = hearth + Vector3.up * 0.25f;

        Stand(new Vector3(-3.6f, 0, -3.2f), hearth + new Vector3(1.2f, 0.4f, 1)); Play(0.1f); Shot("01-camp", 80);
        var tent = GameObject.Find("camp_tarp").transform.position;
        Stand((tent - hearth) * 0.62f + new Vector3(-0.3f, 0, -0.9f), tent + Vector3.up * 0.3f); Play(0.1f); Shot("01b-tent", 60);
        var axe = GameObject.Find("camp_hatchet").transform.position; Stand(axe - hearth + new Vector3(-1.2f, 0, 0.9f), axe); Shot("01c-stump");
        Stand(new Vector3(-1.1f, 0, -1), coals); Play(0.1f); log.WriteLine("at cold fire: " + Hint()); Shot("02-cold-fire");
        Play(0.5f, true); Play(6); Shot("03-just-lit", 12);
        var pile = GameObject.Find("Woodpile").transform.position;
        Stand(pile - hearth + new Vector3(-1.2f, 0, -0.4f), pile + Vector3.up * 0.2f); Play(0.1f); log.WriteLine("at pile: " + Hint()); Shot("04-pile");
        Play(0.8f, true); log.WriteLine("with log: " + Hint()); Shot("05-log-in-hand", 12);
        Stand(new Vector3(-1.1f, 0, -1), coals); Play(0.3f, true); Shot("06-log-flying", 6); Play(50);
        log.WriteLine($"fire {fire.Sim.Flame:0.00} coals {fire.Sim.Coals:0.00} logs {fire.Sim.Logs.Count}");
        Shot("07-burning", 12);

        var stool = GameObject.Find("camp_stool").transform;
        Stand(stool.position - hearth + new Vector3(-0.5f, 0, -0.9f), stool.position + Vector3.up * 0.4f); Play(0.1f); log.WriteLine("at stool: " + Hint());
        Play(0.8f, true); Shot("08-sitting-down", 12);
        Play(1.2f); Shot("09-seated", 12);
        void Inspect(string name)
        {
            float yaw = player.transform.eulerAngles.y, pitch = walker.Pitch;
            Look(eye.position + new Vector3(3, -0.9f, 3));
            for (int i = 0; i < 18; i++) Play(0.02f, push: -1);
            Play(0.8f); Shot(name + "-a", 30); Play(1.45f, turn: true); Play(0.5f); Shot(name + "-b", 30);
            for (int i = 0; i < 18; i++) Play(0.02f, push: 1);
            player.transform.rotation = Quaternion.Euler(0, yaw, 0); walker.Pitch = pitch; Play(1);
        }
        camper.GiveFish(0.6f);
        Look(coals); Play(0.1f); log.WriteLine("seated, fish in bag: " + Hint());
        Play(1.2f, true); Look(hearth + Vector3.up * 0.62f); Play(1); Shot("10-raw", 12); Inspect("10b-raw-close");
        void Report(string when) { var c = camper.Cooking; log.WriteLine($"{when}: L {c.Left.Temperature:0}C wet {c.Left.Wet:0.00} cooked {c.Left.Cooked:0.00} brown {c.Left.Brown:0.00} | R {c.Right.Temperature:0}C wet {c.Right.Wet:0.00} cooked {c.Right.Cooked:0.00} brown {c.Right.Brown:0.00} steam {c.Steam:0.00} smoke {c.Smoke:0.00} = {c.Is}"); }
        for (int i = 0; i < 3; i++) { Play(34); Report("after " + (i + 1) * 34); if (i == 0) Shot("11-steam", 12); if (i == 1) Shot("11b-second-side", 12); Play(1.45f, turn: true); }
        Play(1); Report("golden"); Shot("12-golden", 12);
        Inspect("12b-golden-close");
        fire.Feed(UnityEngine.Object.Instantiate(fire.logShapes[0], eye.position, Quaternion.identity).transform);
        Look(hearth + Vector3.up * 0.4f); Play(40); Report("too long"); Shot("13-burnt", 12); Inspect("13b-burnt-close");
        Look(hearth + new Vector3(-6, 1.2f, -1)); Play(0.6f); log.WriteLine("looking away: " + Hint()); Shot("14-inspect", 12);
        Play(1.2f, true); Shot("15-bite", 12); Play(4); log.WriteLine("after the meal: " + Hint());

        // Night, with the fire as the only light.
        var sun = UnityEngine.Object.FindObjectsByType<Light>().First(l => l.type == LightType.Directional);
        sun.intensity = 0.4f; sun.colorTemperature = 9000; sun.transform.rotation = Quaternion.Euler(35, 140, 0);
        var lantern = GameObject.Find("Lantern light").GetComponent<Light>(); lantern.enabled = true; lantern.transform.GetChild(0).gameObject.SetActive(true);
        Look(coals); Play(5); Shot("16-night-seated", 80);
        Play(2, leave: true); log.WriteLine("stood up at " + eye.localPosition);
        Stand(new Vector3(-3.4f, 0, -2.6f), hearth + new Vector3(0.8f, 0.5f, 0.8f)); Play(1); Shot("17-night-camp", 60);
        for (int i = 0; i < 40 && fire.Sim.Logs.Count > 0; i++) Play(20);
        Stand(new Vector3(-0.9f, 0, -0.8f), coals); Play(5); log.WriteLine($"burnt down: flame {fire.Sim.Flame:0.00} coals {fire.Sim.Coals:0.00}"); Shot("18-coals", 60);
        foreach (var line in log.ToString().Split('\n')) Debug.Log("CAMPLOG " + line);
        File.WriteAllText("Logs/camp/log.txt", log.ToString());
        // The stick's drawn shape against the line the hand closes round, and the arm against its length.
        var mesh = camper.stickShape.GetComponentsInChildren<MeshFilter>().First().sharedMesh;
        foreach (float from in new[] { 0.1f, 0.5f, 0.9f })
        {
            var ring = mesh.vertices.Where(v => Mathf.Abs(v.z - Camper.StickAt(from).z) < 0.025f).ToArray();
            var middle = ring.Aggregate(Vector3.zero, (a, b) => a + b) / ring.Length - Camper.StickAt(from);
            Debug.Log($"CAMPLOG stick at {from}: {new Vector2(middle.x, middle.y).magnitude * 1000:0.0} mm off the line");
        }
        float most = Hands.Grasp + 0.095f;
        Debug.Log($"CAMPLOG furthest wrist {furthest:0.000} of {most:0.000} m");
        if (furthest > most + 0.001f) throw new Exception("the hand does not reach the stick");
        Debug.Log("CAMP CHECKED");
    }
}
