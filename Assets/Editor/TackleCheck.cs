using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// Pictures of the tackle without play mode, at 1440p, in a new folder Logs/tackle-edit/NN-<name>. The scene is not saved.
/// Tools/unity.sh TackleCheck.Baiting "TACKLE SEEN", and the same with Line, Stone and Lures: at most five pictures a run.
public static class TackleCheck
{
    static Camera cam;
    static RenderTexture rt;
    static Angler angler;
    static Hands hands;
    static Camper camper;
    static GameObject player;
    static Terrain ground;
    static string folder;

    static float Ground(Vector3 p) => ground.SampleHeight(p) + ground.transform.position.y;
    static void Call(object on, string what, params object[] with) => on.GetType().GetMethod(what, BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(on, with);
    static T Of<T>(object on, string field) => (T)on.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(on);

    static void Run(string name, double hour, Action look)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        player = GameObject.Find("Player");
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        foreach (var old in new Component[] { player.GetComponent<Baiting>(), player.GetComponent<Rods>(), player.GetComponent<Hands>() }) if (old) Object.DestroyImmediate(old);
        BodyBuilder.Add(player, ground);
        TackleBuilder.Add(player, ground);
        Object.FindAnyObjectByType<Trees>().Spawn();
        Object.FindAnyObjectByType<Day>()?.Show(hour);
        Physics.SyncTransforms();
        cam = Camera.main;
        rt = new RenderTexture(2560, 1440, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        int n = 1;
        while (Directory.Exists(folder = $"Logs/tackle-edit/{n:00}-{name}")) n++;
        Directory.CreateDirectory(folder);
        angler = player.GetComponent<Angler>();
        hands = player.GetComponent<Hands>();
        camper = player.GetComponent<Camper>();
        angler.bot = true;
        Call(angler, "Start");
        hands.Setup();
        foreach (var other in player.GetComponents<Chore>()) if (other is not (Pouch or Forage or global::Baiting or Rods)) Object.DestroyImmediate(other); // the boat and the kettle are not set up outside play
        camper.Begin();
        look();
        Debug.Log($"TACKLE SEEN {Path.GetFullPath(folder)}");
    }

    static void Stand(Vector3 at, Vector3 to)
    {
        at.y = Ground(at);
        player.transform.position = at;
        var way = to - cam.transform.position;
        player.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 0);
        cam.transform.localRotation = Quaternion.Euler(-Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg, 0, 0);
        Physics.SyncTransforms();
    }

    static Vector3 Shore()
    {
        var p = player.transform.position;
        while (Ground(p) > -0.16f) p.x -= 0.2f;
        return p;
    }

    /// `each` runs before each of the last frames, so that what moves is drawn as it is in play.
    static void Shot(string name, float lens = 65, Action each = null, int moving = 0)
    {
        cam.targetTexture = rt;
        cam.fieldOfView = lens;
        BodyCheck.Render(cam, 26 - moving);
        for (int i = 0; i < moving; i++) { each(); BodyCheck.Render(cam, 1); }
        RenderTexture.active = rt;
        var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        RenderTexture.active = null;
        File.WriteAllBytes($"{folder}/{name}.jpg", image.EncodeToJPG(92));
        Object.DestroyImmediate(image);
        cam.fieldOfView = 65;
    }

    public static void Baiting() => Run("baiting", 11, () =>
    {
        Stand(Shore(), Shore() + new Vector3(-10, 0.6f, 0));
        angler.enabled = false;
        Call(angler, "Stow", false);
        var baiting = player.GetComponent<Baiting>();
        baiting.Begin(Food.Worm);
        float t = 0;
        foreach (var (at, lens) in new[] { (0.6f, 65f), (1.2f, 30), (1.7f, 30), (2.15f, 30), (2.2f, 65) })
        {
            for (; t < at; t += 1 / 60f) { camper.Held[0] = camper.Held[1] = null; baiting.Tick(1 / 60f, default); hands.Draw(1 / 60f); }
            var turn = cam.transform.localRotation;
            Shot($"{at:0.00}-{lens}", lens);
        }
    });

    public static void Line() => Run("line", 18.3, () =>
    {
        angler.TakeUp(Tackle.Fly, true);
        void Step() { angler.Tick(1 / 60f); hands.Draw(1 / 60f); }
        void Cast(Vector3 from, Vector3 to, string name, float[] seen)
        {
            Stand(from, to);
            for (int i = 0; i < 90; i++) Step();
            var line = Of<FlyLine>(angler, "cast");
            float t = 0;
            for (int stroke = 0; stroke < 4; stroke++)
            {
                angler.Hold = stroke % 2 == 0;
                for (t = 0; t < 0.45f || t < 1.7f && line.Straight < 0.8f && stroke < 3; t += 1 / 60f)
                {
                    if (stroke == 3 && t >= seen[0] - 8 / 60f) break;
                    Step();
                }
            }
            foreach (float at in seen)
            {
                for (; t < at - 8.5f / 60; t += 1 / 60f) Step();
                Shot($"{name}-{at:0.00}", 65, Step, 8);
                t += 8 / 60f;
                Debug.Log($"LINE {name} {at}: straight {line.Straight:0.00}, length {line.Length:0.0}, loaded {line.Loaded:0.00}, fly {line.Fly - player.transform.position}");
            }
        }
        var shore = Shore();
        Cast(shore, shore + new Vector3(-10, 2, 0), "sky-water", new[] { 0.4f, 0.7f, 3 });
        var node = Brook.Down[^140];
        var bank = new Vector2(-node.along.y, node.along.x) * (node.half + 0.5f);
        var stand = node.at + node.along * 4 + bank;
        var aim = node.at - node.along * 8;
        Cast(new Vector3(stand.x, 0, stand.y), new Vector3(aim.x, node.level + 1.5f, aim.y), "brook", new[] { 0.55f, 3 });
    });

    public static void Stone() => Run("stone", 11, () =>
    {
        var node = Brook.Down[^60];
        var forage = player.GetComponent<Forage>();
        angler.enabled = false;
        Call(angler, "Stow", false);
        foreach (var (food, from) in new[] { (Food.Caddis, new Vector3(node.at.x + 4, 0, node.at.y)), (Food.Worm, new Vector3(762, 0, -487)) })
        {
            player.transform.position = from;
            forage.Follow(99);
            var find = forage.Around.Where(f => f.food == food).OrderBy(f => (f.at - from).sqrMagnitude).First();
            var side = Enumerable.Range(0, 12).Select(i => find.at + Quaternion.Euler(0, i * 30, 0) * Vector3.back * 1.3f).OrderBy(p => Mathf.Abs(Ground(p) - find.at.y)).First();
            Stand(side, find.at); Stand(side, find.at);
            if (food == Food.Caddis) Shot("caddis-0");
            forage.Offer(null);
            forage.Use(null);
            float t = 0;
            foreach (float at in new[] { 1.3f, 1.75f })
            {
                var walker = player.GetComponent<Walker>();
                for (; t < at; t += 1 / 60f)
                {
                    camper.Held[0] = camper.Held[1] = null;
                    forage.Tick(1 / 60f, default);
                    cam.transform.localRotation = Quaternion.Euler(walker.Pitch, 0, 0);
                    hands.Draw(1 / 60f);
                }
                Shot($"{food}-{at:0.00}");
            }
        }
    });

    public static void Lures() => Run("lures", 15, () =>
    {
        var rest = GameObject.Find("Rod rest").transform;
        foreach (var l in player.GetComponent<Rods>().lures) l.SetActive(true);
        Stand(rest.position - rest.forward * 1.5f, rest.position + Vector3.up * 0.8f);
        angler.enabled = false;
        Call(angler, "Stow", false);
        Shot("rest");
        Shot("rest-near", 24);
        Stand(Shore(), Shore() + new Vector3(-10, 0.6f, 0));
        angler.enabled = true;
        Call(angler, "Stow", true);
        foreach (bool wooden in new[] { false, true })
        {
            angler.TakeUp(Tackle.Lure, true, wooden);
            for (int i = 0; i < 200; i++) { angler.Tick(1 / 60f); hands.Draw(1 / 60f); }
            var lure = Of<Transform>(angler, "lure");
            var (turn, at) = (cam.transform.rotation, cam.transform.position);
            foreach (Transform child in cam.transform.Cast<Transform>().ToArray()) child.SetParent(null, true);
            cam.transform.SetPositionAndRotation(lure.position + new Vector3(0.2f, 0.06f, 0.3f), Quaternion.LookRotation(new Vector3(-0.2f, -0.06f, -0.3f)));
            Shot(wooden ? "minnow" : "spoon", 24);
            angler.Rod.SetParent(cam.transform, true);
            cam.transform.SetPositionAndRotation(at, turn);
        }
    });
}
