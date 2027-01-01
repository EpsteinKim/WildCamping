using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// Pictures of the tackle without play mode, at 1440p, in a new folder Logs/tackle-edit/NN-<name>. The scene is not saved.
/// Tools/unity.sh TackleCheck.Baiting "TACKLE SEEN", and the same with Line, Finds, Boat and Rises: at most five pictures a run.
public static partial class TackleCheck
{
    static Camera cam;
    static RenderTexture rt;
    static Angler angler;
    static Hands hands;
    static Camper camper;
    static GameObject player;
    static Terrain ground;
    static string folder;
    static Wildlife life;

    static float Ground(Vector3 p) => ground.SampleHeight(p) + ground.transform.position.y;
    static void Call(object on, string what, params object[] with) => on.GetType().GetMethod(what, BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(on, with);
    static T Of<T>(object on, string field) => (T)on.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(on);

    /// Everything of the camp stays, the boat, the bed and the pot too; set it before Run.
    static bool whole;

    static void Run(string name, double hour, Action look)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        player = GameObject.Find("Player");
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        foreach (var old in new Component[] { player.GetComponent<Baiting>(), player.GetComponent<Rods>(), player.GetComponent<Hands>() }) if (old) Object.DestroyImmediate(old);
        System.Array.Resize(ref player.GetComponent<Camper>().roasts, 0); // the saved ones hold materials that the builder makes anew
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
        if (primitives) angler.tackle = null;
        Call(angler, "Start");
        hands.Setup();
        if (whole)
        {
            Call(Object.FindAnyObjectByType<Boat>(), "Awake");
            Object.FindAnyObjectByType<Pot>().Begin();
            Object.FindAnyObjectByType<Campfire>().Begin();
            Object.DestroyImmediate(player.GetComponent<Keepsake>()); // shows what only play mode has made
        }
        else foreach (var other in player.GetComponents<Chore>()) if (other is not (Pouch or Forage or global::Baiting or global::Tying or Rods or Anchoring or global::Lantern or Chopper or global::Rests)) Object.DestroyImmediate(other); // Rests: the shelf lays its forks (Shelf.PutUp) // the boat and the kettle are not set up outside play
        camper.Begin();
        life = Object.FindAnyObjectByType<Wildlife>();
        life.water.decalRegionAnchor = cam.transform; // only play mode follows the camera by itself
        life.Begin();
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
        Call(baiting, "Awake"); // the editor does not
        foreach (var (food, name) in new[] { (Food.Worm, "worm"), (Food.Hopper, "hopper") })
        {
            float t = 0;
            baiting.Begin(food);
            void Until(float at) { for (; t < at; t += 1 / 60f) { camper.Held[0] = camper.Held[1] = null; baiting.Tick(1 / 60f, default); hands.Draw(1 / 60f); } }
            // Close, and straight at the hook.
            var straight = cam.transform.localRotation;
            foreach (float at in new[] { 0.95f, 2.5f })
            {
                Until(at);
                cam.transform.localRotation = straight * Quaternion.Euler(7, 0, 0);
                Shot($"{name}-{at:0.00}", 16);
                cam.transform.localRotation = straight;
            }
            Until(3.5f);
        }
    });

    /// Baiting by the lantern as it is set down for it, 1.2 m off: standing with a worm, sitting with a worm and a grasshopper, and the ground three metres round it.
    public static void BaitingNight() => Run("baiting-night", 22.5, () =>
    {
        var stand = Shore() + new Vector3(2.6f, 0, 0);
        Stand(stand, stand + new Vector3(-10, 0.6f, 0));
        stand = player.transform.position;
        var lantern = player.GetComponent<global::Lantern>();
        lantern.Begin(camper);
        var by = stand + new Vector3(-0.9f, 0, 0.8f); by.y = Ground(by);
        Call(lantern, "Drop", new Pose(by, Quaternion.identity));
        Call(lantern, "Light", true);
        angler.enabled = false;
        Call(angler, "Stow", false);
        var baiting = player.GetComponent<Baiting>();
        Call(baiting, "Awake"); // the editor does not
        float eyes = cam.transform.localPosition.y;
        foreach (var (name, food, sits) in new[] { ("stand-worm", Food.Worm, false), ("sit-worm", Food.Worm, true), ("sit-hopper", Food.Hopper, true) })
        {
            cam.transform.localPosition = new Vector3(0, sits ? 1 : eyes, 0);
            baiting.Begin(food);
            for (float t = 0; t < 1.7f; t += 1 / 60f) { camper.Held[0] = camper.Held[1] = null; baiting.Tick(1 / 60f, default); hands.Draw(1 / 60f); }
            Debug.Log($"BAITING NIGHT {name}: {lantern.Lux(cam.transform.TransformPoint(0, -0.05f, 0.36f)):0.0} lux at the hook, {lantern.Lux(by + new Vector3(3, 0, 0)):0.0} on the ground 3 m from the lantern");
            Shot(name, name == "sit-worm" ? 65 : 40);
            for (float t = 0; t < 1.6f; t += 1 / 60f) { camper.Held[0] = camper.Held[1] = null; baiting.Tick(1 / 60f, default); hands.Draw(1 / 60f); }
        }
        // And what lies half a metre from it.
        var pouch = player.GetComponent<Pouch>();
        foreach (var (food, off) in new[] { (Food.Worm, 0.42f), (Food.Hopper, 0.5f) }) { var at = by + new Vector3(0.1f, 0, -off); at.y = Ground(at) + 0.02f; Object.Instantiate(pouch.shapes[(int)food], at, Quaternion.Euler(0, 60, 0)); }
        cam.transform.localPosition = new Vector3(0, 1, 0);
        cam.transform.LookAt(by + new Vector3(0.1f, 0, -0.4f));
        Debug.Log($"BAITING NIGHT beside: {lantern.Lux(by + new Vector3(0.1f, 0.02f, -0.45f)):0.0} lux");
        Shot("beside", 40);
        Debug.Log("BAITING NIGHT END");
    });

    static void Step() { angler.Tick(1 / 60f); hands.Draw(1 / 60f); }

    /// One fly cast of four strokes, with pictures at the given seconds after the last. Seated, only the body turns.
    static void Cast(Vector3 from, Vector3 to, string name, float[] seen, bool seated = false)
    {
        if (seated)
        {
            var way = to - cam.transform.position;
            player.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 0);
            cam.transform.localRotation = Quaternion.Euler(-Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg, 0, 0);
        }
        else Stand(from, to);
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

    public static void Line() => Run("line", 18.3, () =>
    {
        angler.TakeUp(Tackle.Fly, true);
        var shore = Shore();
        Cast(shore, shore + new Vector3(-10, 2, 0), "sky-water", new[] { 0.6f, 0.8f });
        var node = Brook.Down[^140];
        var bank = new Vector2(-node.along.y, node.along.x) * (node.half + 0.5f);
        var stand = node.at + node.along * 4 + bank;
        var aim = node.at - node.along * 8;
        Object.FindAnyObjectByType<Day>().Show(12);
        Cast(new Vector3(stand.x, 0, stand.y), new Vector3(aim.x, node.level + 1.5f, aim.y), "brook", new[] { 0.6f, 3 });
        Object.FindAnyObjectByType<Day>().Show(23);
        Cast(shore, shore + new Vector3(-10, 2, 0), "night", new[] { 3f });
    });

    /// What lies under stone and wood with the hands at it, and both lures: on the rest and on the line.
    public static void Finds() => Run("finds", 11, () =>
    {
        var node = Brook.Down[^60];
        var forage = player.GetComponent<Forage>();
        var rest = GameObject.Find("Rod rest").transform;
        foreach (var l in player.GetComponent<Rods>().lures) l.SetActive(true);
        Stand(Shore(), Shore() + new Vector3(-10, 0.6f, 0));
        angler.TakeUp(Tackle.Lure, true, true);
        for (int i = 0; i < 200; i++) { angler.Tick(1 / 60f); hands.Draw(1 / 60f); }
        var lure = Of<Transform>(angler, "lure");
        var (turn, at) = (cam.transform.rotation, cam.transform.position);
        angler.Rod.SetParent(null, true);
        cam.transform.SetPositionAndRotation(lure.position + new Vector3(0.2f, 0.06f, 0.3f), Quaternion.LookRotation(new Vector3(-0.2f, -0.06f, -0.3f)));
        Shot("minnow", 24);
        cam.transform.SetPositionAndRotation(at, turn);
        angler.Rod.SetParent(cam.transform, true);
        angler.enabled = false;
        Call(angler, "Stow", false);
        Stand(rest.position - rest.forward * 1.5f, rest.position + Vector3.up * 0.8f);
        Stand(rest.position - rest.forward * 1.5f, rest.position + Vector3.up * 0.8f);
        Shot("rest", 30);

        foreach (var (food, from) in new[] { (Food.Caddis, new Vector3(node.at.x + 4, 0, node.at.y)), (Food.Worm, new Vector3(762 + Land.Stream.x, 0, -487 + Land.Stream.y)) })
        {
            player.transform.position = from;
            forage.Follow(99);
            var find = forage.Around.Where(f => f.food == food).OrderBy(f => (f.at - from).sqrMagnitude).First();
            var side = Enumerable.Range(0, 12).Select(i => find.at + Quaternion.Euler(0, i * 30, 0) * Vector3.back * 1.3f).OrderBy(p => Mathf.Abs(Ground(p) - find.at.y)).First();
            Stand(side, find.at); Stand(side, find.at);
            if (food == Food.Caddis) Shot("caddis-0");
            forage.Offer(null);
            forage.Use(null);
            var walker = player.GetComponent<Walker>();
            for (float t = 0; t < 1.75f; t += 1 / 60f)
            {
                camper.Held[0] = camper.Held[1] = null;
                forage.Tick(1 / 60f, default);
                cam.transform.localRotation = Quaternion.Euler(walker.Pitch, 0, 0);
                hands.Draw(1 / 60f);
            }
            Shot($"{food}-lifted");
            for (int i = 0; i < 600 && forage.Busy; i++) forage.Tick(1 / 60f, default);
        }
    });

    /// Sitting on the thwart: the fly cast over the rail, and the lure after it.
    public static void Boat() => Run("boat", 18.3, () =>
    {
        var boat = Object.FindAnyObjectByType<global::Boat>();
        Call(boat, "Awake"); // not woken outside play
        boat.Lay(new Pose(new Vector3(800, 0, 40), Quaternion.Euler(0, -90, 0)));
        const BindingFlags any = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        typeof(Rower).GetProperty("Under", any).SetValue(null, boat);
        var seat = boat.transform.TransformPoint((Vector3)typeof(Rower).GetField("Seat", any).GetValue(null));
        player.GetComponent<Walker>().Seated = true;
        cam.transform.localPosition = Vector3.up;
        player.transform.SetPositionAndRotation(seat + Vector3.down, Quaternion.Euler(0, -90, 0));
        Physics.SyncTransforms();
        angler.TakeUp(Tackle.Fly, true);
        var ahead = seat + new Vector3(-10, 1.5f, 3);
        Cast(seat, ahead, "fly", new[] { 0.6f, 3 }, true);
        // From behind the oarsman, so that boat, rod and line are in one picture.
        var (at, turn) = (cam.transform.position, cam.transform.rotation);
        cam.transform.SetPositionAndRotation(seat + new Vector3(3.5f, 1.6f, -3.5f), Quaternion.LookRotation(ahead + Vector3.down * 1.5f - (seat + new Vector3(3.5f, 1.6f, -3.5f))));
        Shot("fly-from-behind", 50);
        cam.transform.SetPositionAndRotation(at, turn);
        angler.TakeUp(Tackle.Lure, true);
        for (int i = 0; i < 90; i++) Step();
        angler.Hold = true; for (int i = 0; i < 40; i++) Step();
        angler.Hold = false; for (int i = 0; i < 150; i++) Step();
        Shot("lure-cast");
        Debug.Log($"BOAT lure at {Of<Transform>(angler, "lure").position - seat}, line {angler.Sim.LineLength:0.0}");
    });

    /// Each kind of rise, a few frames after the snout breaks the surface, at 7 m.
    public static void Rises() => Run("rises", 7.5, () =>
    {
        Save.Clock = () => 7.5;
        var w = life;
        var spray = w.GetComponentInChildren<ParticleSystem>();
        void Tick() { w.Tick(1 / 60f); spray.Simulate(1 / 60f, true, false, false); } // outside play the drops would hang where they were thrown
        var shore = Shore();
        var p = shore + new Vector3(-7, 0, 0);
        p.y = 0;
        Stand(shore, p);
        angler.enabled = false;
        Call(angler, "Stow", false);
        var risers = w.Get<Risers>();
        Debug.Log($"RISES wind {Weather.Now.Wind:0.00}, rain {Weather.Now.Rain:0.00}");
        foreach (var (kind, kg, late) in new[] { ("무지개송어", 1.4f, 0.2f), ("무지개송어", 1.4f, 0.5f), ("무지개송어", 1.4f, 0.8f), ("쏘가리", 0.8f, 0.4f) })
        {
            var how = global::Rises.Of(Species.Of(kind), kg, 7.5);
            float after = risers.Show(p, Species.Of(kind), kg) + late;
            for (float t = 0; t < after - 8 / 60f; t += 1 / 60f) Tick();
            Shot($"{how}-{kind}-{late:0.0}", 30, Tick, 8);
            for (int i = 0; i < 240; i++) Tick(); // the last one gone, the rings spent
        }
    });

    /// Rises in a pool of the brook and in the plunge pool, and how often the brook offers a place and how good the places are.
    public static void Brooks() => Run("brook", 17.5, () =>
    {
        var shore = Shore(); // from the camp, before the walk to the brook, where no lake lies to the west
        Save.Clock = () => 17.5;
        var spray = life.GetComponentInChildren<ParticleSystem>();
        void Tick() { life.Tick(1 / 60f); spray.Simulate(1 / 60f, true, false, false); }
        var pool = global::Brook.Down.Where(n => n.deep > 0.5f && n.half > 1.5f && n.speed < 1.2f).Skip(3).First();
        var bank = pool.at + new Vector2(-pool.along.y, pool.along.x) * (pool.half + 1.5f) - pool.along * 5;
        Stand(new Vector3(bank.x, 0, bank.y), new Vector3(pool.at.x, pool.level, pool.at.y));
        angler.enabled = false;
        Call(angler, "Stow", false);
        var rises = life.Get<BrookRises>();
        var pick = typeof(BrookRises).GetMethod("Pick", BindingFlags.Instance | BindingFlags.NonPublic);
        int found = 0, good = 0; float best = 0, sum = 0;
        for (int i = 0; i < 2000; i++)
        {
            var with = new object[3];
            if (pick.Invoke(rises, with) is float lie) { found++; sum += lie; best = Mathf.Max(best, lie); if (lie > 1.5f) good++; }
        }
        int n = 0, seams = 0, drops = 0;
        foreach (var k in global::Brook.Down)
            for (float o = -0.8f; o < 0.9f; o += 0.4f)
            {
                if (k.deep < 0.35f) continue;
                var side = new Vector2(-k.along.y, k.along.x) * (o * k.half);
                var q = new Vector3(k.at.x + side.x, k.level, k.at.y + side.y);
                n++;
                if (Lies.Seam(x => BrookRises.Speed(new Vector3(x.x, q.y, x.z)), q) > 0.5f) seams++;
                if (Lies.Drop(Ground, q, k.level - Ground(q), q.y) > 0.5f) drops++;
            }
        Count(shore, 0, "lake by the camp");
        Debug.Log($"BROOK of {n} places across the brook {seams} seams, {drops} drop-offs");
        Debug.Log($"BROOK places {found} of 2000, lie mean {sum / Mathf.Max(1, found):0.00}, best {best:0.00}, {good} better than 1.5");
        var risers = life.Get<Risers>();
        void Rise(Vector3 p, string kind, float kg, float late, string name)
        {
            float after = risers.Show(p, Species.Of(kind), kg) + late;
            for (float t = 0; t < after - 8 / 60f; t += 1 / 60f) Tick();
            Stand(player.transform.position, p);
            Shot(name, 22, Tick, 8);
            var bodies = (System.Collections.IList)typeof(Risers).GetField("all", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(risers);
            foreach (var o in bodies) { var f = (Fish)o.GetType().GetField("body").GetValue(o); if (f.gameObject.activeSelf) Debug.Log($"BROOK {name}: fish at {f.transform.position - p}, {Vector3.Distance(f.transform.position, cam.transform.position):0.0} m from the eye"); }
            for (int i = 0; i < 240; i++) Tick();
        }
        var at = new Vector3(pool.at.x, pool.level, pool.at.y);
        Rise(at, "산천어", 0.25f, 0.15f, "pool-sip");
        Rise(at, "산천어", 0.6f, 0.4f, "pool-roll");
        var under = global::Brook.Place(2.5f, global::Brook.PoolOut + 2);
        var edge = global::Brook.Place(-global::Brook.PoolWide - 1, global::Brook.PoolOut + 3);
        Stand(new Vector3(edge.x, 0, edge.y), new Vector3(under.x, global::Brook.Floor, under.y));
        Rise(new Vector3(under.x, global::Brook.Floor, under.y), "열목어", 1.2f, 0.2f, "plunge-pool");
    });

    /// Places within a cast of the shore near a place, 35 m either way along it, that the angler reads as better than plain water,
    /// with a map: # land, . plain water, a letter the best lie, lower case outside the count.
    static void Count(Vector3 shore, float level, string what)
    {
        var read = typeof(Angler).GetMethod("Read", BindingFlags.Instance | BindingFlags.NonPublic);
        var water = typeof(Angler).GetField("waterAt", BindingFlags.Instance | BindingFlags.NonPublic);
        var near = typeof(Angler).GetField("readAt", BindingFlags.Instance | BindingFlags.NonPublic);
        const int half = 25; const float step = 2;
        var land = new bool[2 * half + 1, 2 * half + 1];
        for (int i = 0; i <= 2 * half; i++) for (int j = 0; j <= 2 * half; j++) land[i, j] = Ground(shore + new Vector3((i - half) * step, 0, (j - half) * step)) > level - 0.4f;
        bool Cast(int i, int j)
        {
            if (new Vector2(i - half, j - half).magnitude * step > 35) return false;
            for (int a = -10; a <= 10; a++) for (int b = -10; b <= 10; b++)
                if (a * a + b * b <= 100 && i + a is >= 0 and <= 2 * half && j + b is >= 0 and <= 2 * half && land[i + a, j + b]) return true;
            return false;
        }
        int wet = 0, rich = 0; var kinds = new System.Collections.Generic.Dictionary<Lie, int>();
        var map = new System.Text.StringBuilder();
        for (int j = 2 * half; j >= 0; j--)
        {
            for (int i = 0; i <= 2 * half; i++)
            {
                if (land[i, j]) { map.Append('#'); continue; }
                var q = shore + new Vector3((i - half) * step, 0, (j - half) * step); q.y = level;
                water.SetValue(angler, level);
                near.SetValue(angler, Vector3.positiveInfinity);
                var r = (Reading)read.Invoke(angler, new object[] { q });
                bool within = Cast(i, j);
                if (within) wet++;
                if (r.Bites > 1.5f)
                {
                    char c = " sdhwgti"[(int)r.Best.lie]; c = char.ToUpper(c); // seam drop sHade wood weed(g) stone(t) inlet
                    if (within) { rich++; kinds.TryGetValue(r.Best.lie, out int n); kinds[r.Best.lie] = n + 1; } else c = char.ToLower(c);
                    map.Append(c);
                }
                else map.Append(within ? '.' : ' ');
            }
            map.Append('\n');
        }
        Debug.Log($"WATER {what} at {shore}: {rich} of {wet} within a cast better than 1.5 ({100f * rich / Mathf.Max(1, wet):0} %): {string.Join(", ", kinds.Select(k => $"{k.Key} {k.Value}"))}\nnorth up, east right, 2 m a letter\n{map}");
    }

    /// How much there is to read before the camp on the lake and on the tarn. No pictures.
    public static void Waters() => Run("waters", 13, () =>
    {
        Save.Clock = () => 13;
        Object.FindAnyObjectByType<Shallows>().Sow(); // play does it on enable; Shallows.At asks the last one sown
        foreach (var r in Object.FindObjectsByType<Rill>()) if (!Rill.Mouths.Contains(r.transform.position)) Rill.Mouths.Add(r.transform.position); // not enabled outside play
        var lake = Shore();
        Count(lake, 0, "lake by the camp");
        angler.enabled = false;
        Call(angler, "Stow", false);
        var back = lake + new Vector3(3, 0, 0);
        Stand(back, lake + new Vector3(-8, -0.3f, 12)); Shot("lake-north", 55, () => Object.FindAnyObjectByType<Shallows>().Draw(cam), 26);
        // One of the shallows' own fallen firs, south of the camp.
        var old = GameObject.Find("Shallows").GetComponentsInChildren<LODGroup>().Where(g => g.name.StartsWith("dead_fir")).OrderBy(g => (g.transform.position - new Vector3(985, 0, -42)).sqrMagnitude).First().transform.position;
        Stand(old + new Vector3(6, 0, 5), old + new Vector3(-3, -0.5f, -2)); Shot("old-fallen", 50);
        var lies = GameObject.Find("Lies").transform;
        var rocks = lies.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("rock_") && t.parent == lies && t.position.y < 10).Take(3).Aggregate(Vector3.zero, (a, t) => a + t.position) / 3;
        var plants = Object.FindAnyObjectByType<Shallows>();
        Stand(rocks + new Vector3(4, 0, 6), rocks); Shot("lake-boulders", 50, () => plants.Draw(cam), 26);
        var bed = Object.FindAnyObjectByType<Shallows>().stands[^1].at;
        Stand(bed + new Vector3(9, 0, 6), bed + Vector3.down * 0.5f); Shot("lake-weed", 50, () => plants.Draw(cam), 26);
        var tarn = new Vector3(Tarn.Way[^1].x, Tarn.Level, Tarn.Way[^1].y);
        var to = new Vector3(Tarn.Centre.x, Tarn.Level, Tarn.Centre.y) - tarn;
        for (int i = 0; i < 300 && Tarn.Out(new Vector2(tarn.x, tarn.z)) > 0; i++) tarn += to.normalized * 0.5f;
        Count(tarn, Tarn.Level, "tarn by its camp");
        if (Object.FindAnyObjectByType<Rill>() is { } rill)
        {
            foreach (var surface in Object.FindObjectsByType<UnityEngine.Rendering.HighDefinition.WaterSurface>()) surface.decalRegionAnchor = cam.transform;
            var to2 = rill.transform.position - tarn; to2.y = 0;
            Stand(rill.transform.position - to2.normalized * 6, rill.transform.position + Vector3.down * 0.3f);
            Shot("tarn-rill", 45, () => { rill.SendMessage("Update"); life.Tick(1 / 60f); }, 8);
        }
        var mouth = global::Brook.Mouth;
        Debug.Log($"WATER camp {player.transform.position}, brook mouth {mouth}");
    });

    /// A lure caught on sunken wood and reeled in hard: how the load grows and when the line goes. No pictures.
    public static void Haul() => Run("haul", 12, () =>
    {
        var lake = Shore();
        Stand(lake, lake + new Vector3(-10, 0.5f, 0));
        angler.TakeUp(Tackle.Lure, true);
        void Step() { angler.Tick(1 / 60f); hands.Draw(1 / 60f); }
        for (int i = 0; i < 120; i++) Step();
        angler.Hold = true; for (int i = 0; i < 40; i++) Step();
        angler.Hold = false; for (int i = 0; i < 200; i++) Step();
        var sim = angler.Sim;
        var any = BindingFlags.Instance | BindingFlags.NonPublic;
        Vector3 Tip() => (Vector3)typeof(Angler).GetField("tip", any).GetValue(angler);
        var at = sim.FloatPosition;
        Debug.Log($"HAUL lure at {at - lake}, line {sim.LineLength:0.0}");
        sim.Stuck = true;
        typeof(Angler).GetField("hold", any).SetValue(angler, System.Enum.ToObject(typeof(Angler).GetNestedType("Grab", any), 0));
        typeof(Angler).GetField("caughtWay", any).SetValue(angler, new Vector3(Tip().x - at.x, 0, Tip().z - at.z));
        // Round to the other side, then take it in.
        foreach (float round in new[] { 40f, 80f })
        {
            var feet = player.transform.position - at; feet.y = 0;
            var to = at + Quaternion.Euler(0, round - (round == 80 ? 40 : 0), 0) * feet; to.y = player.transform.position.y;
            player.transform.position = to; Physics.SyncTransforms();
            angler.Reel = true;
            int f = 0;
            for (; f < 480 && sim.Stuck && sim.Tension < 3; f++) { sim.Carry(at, Tip(), 0); Step(); }
            angler.Reel = false;
            for (int g = 0; g < 10; g++) { sim.Carry(at, Tip(), 0); Step(); }
            Debug.Log($"HAUL {round} degrees round: {f / 60f:0.0} s reeled, stuck {sim.Stuck}, tension {sim.Tension:0.0}, line {sim.LineLength:0.0}, tip to lure {Vector3.Distance(Tip(), at):0.0}, broken {sim.LineBroken}, note {angler.Note}");
        }
        Debug.Log("HAUL END");
    });

    /// Where the fly lands against where the eye looks: on the lake shore, standing and in three directions, and seated in the boat. No pictures.
    public static void Aim() => Run("aim", 12, () =>
    {
        angler.TakeUp(Tackle.Fly, true);
        var line = Of<FlyLine>(angler, "cast");
        var shore = Shore();
        var errors = new System.Collections.Generic.List<float>();
        void Throw(string what, Vector3 to)
        {
            var way = to - cam.transform.position;
            player.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 0);
            cam.transform.localRotation = Quaternion.Euler(-Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg, 0, 0);
            for (int i = 0; i < 90; i++) Step();
            var turns = new System.Collections.Generic.List<string>();
            for (int stroke = 0; stroke < 4; stroke++)
            {
                angler.Hold = stroke % 2 == 0;
                // As the sound reads it: the fastest point of the line, and how low that falls within the stroke.
                float least = float.MaxValue;
                var was = (Vector3[])line.Points.Clone();
                for (float t = 0; t < 0.45f || t < 1.7f && line.Straight < 0.8f && stroke < 3; t += 1 / 60f)
                {
                    Step();
                    float fastest = 0;
                    for (int i = 0; i < line.Count; i++) fastest = Mathf.Max(fastest, (line.Points[i] - was[i]).magnitude * 60);
                    System.Array.Copy(line.Points, was, line.Count);
                    if (t > 0.1f) least = Mathf.Min(least, fastest);
                }
                if (stroke < 3) turns.Add($"{least:0.0}");
            }
            Debug.Log($"AIM {what}: slowest the line gets in each of the first three strokes {string.Join(", ", turns)} m/s");
            for (float t = 0; t < 3; t += 1 / 60f) Step();
            var me = player.transform.position;
            float off = Vector3.SignedAngle(Vector3.ProjectOnPlane(to - me, Vector3.up), Vector3.ProjectOnPlane(line.Fly - me, Vector3.up), Vector3.up);
            errors.Add(off);
            Debug.Log($"AIM {what}: fly {Vector3.Distance(line.Fly, me):0.0} m out, {off:0.0} degrees right of the look, wet {line.Wet}");
            angler.Reel = true; for (int i = 0; i < 240; i++) Step(); angler.Reel = false;
        }
        Stand(shore, shore + new Vector3(-10, 1, 0));
        foreach (float yaw in new[] { 0f, -35f, 35f, 0f })
            Throw($"standing, turned {yaw}", shore + Quaternion.Euler(0, yaw, 0) * new Vector3(-12, 0, 0) + Vector3.up * 0.5f);
        Debug.Log($"AIM END mean {errors.Average():0.0}, worst {errors.Max(Mathf.Abs):0.0} degrees");
    });

    /// The old trout's lie by the fallen fir: how deep, how far from the bank, and its roll at dusk seen from the bank.
    public static void Old() => Run("old-trout", 19.2, () =>
    {
        Save.Clock = () => 19.2;
        var old = Object.FindObjectsByType<OldTrout>().First(o => o.kind == "무지개송어");
        var lie = old.transform.position;
        var bank = Enumerable.Range(0, 400).Select(i => lie + Quaternion.Euler(0, i % 36 * 10, 0) * Vector3.forward * (0.5f + i / 36 * 1.5f)).Where(p => Ground(p) > 0.05f).OrderBy(p => (p - lie).sqrMagnitude).First();
        Debug.Log($"OLD lie {lie}, {-Ground(lie):0.0} m deep, bank {Vector3.Distance(bank, lie):0.0} m off, about {Wise.About(19.2, 0)}");
        var spray = life.GetComponentInChildren<ParticleSystem>();
        void Tick() { life.Tick(1 / 60f); spray.Simulate(1 / 60f, true, false, false); }
        angler.enabled = false;
        Call(angler, "Stow", false);
        var stand = bank + (bank - lie).normalized * 2 + Vector3.Cross(Vector3.up, bank - lie).normalized * 4;
        Stand(stand, lie + Vector3.up * 0.3f);
        var risers = life.Get<Risers>();
        foreach (float late in new[] { 0.3f, 0.8f })
        {
            float after = risers.Show(lie, Species.Of(old.kind), old.kg) + late;
            for (float t = 0; t < after - 8 / 60f; t += 1 / 60f) Tick();
            Shot($"roll-{late:0.0}", 40, Tick, 8);
            for (int i = 0; i < 300; i++) Tick();
        }
        Debug.Log("OLD END");
    });

    /// Where the fish feed on the first days of a journey, morning and evening, with the weather that chose it, and whether the loons can sit there. No pictures.
    public static void Days() => Run("days", 9, () =>
    {
        foreach (var g in (Feeding.Ground[])System.Enum.GetValues(typeof(Feeding.Ground)))
        {
            var at = Grounds.Where(g);
            Debug.Log($"DAYS {g}: {at}, ground {Ground(new Vector3(at.x, 0, at.y)):0.0}, from the camp {Vector2.Distance(at, new Vector2(player.transform.position.x, player.transform.position.z)):0} m");
        }
        for (int k = 0; k < 12; k++) Debug.Log($"DAYS cove +{-k * 5} x: ground {Ground(new Vector3(1020 - k * 5, 0, -12)):0.0}");
        for (double h = 9; h < 24 * 8; h += 12)
        {
            Save.Clock = () => h;
            var sky = Weather.At(h);
            Debug.Log($"DAYS day {(int)(h / 24)} {h % 24:00}h: {Grounds.Now}, wet {sky.Wet:0.00}, wind {sky.Wind:0.00}");
        }
        Debug.Log("DAYS END");
    });

    /// A midge evening and a mayfly evening over the water by the camp, and the colour and size of the three flies.
    public static void Hatch() => Run("hatch", 19, () =>
    {
        int Day(Insect kind) => Enumerable.Range(1, 30).First(d => Hatches.Now(d * 24 + 19, 0) == kind);
        var shore = Shore();
        angler.enabled = false;
        Call(angler, "Stow", false);
        foreach (var kind in new[] { Insect.Midge, Insect.Mayfly })
        {
            double clock = Day(kind) * 24 + 18.6;
            Save.Clock = () => clock;
            Object.FindAnyObjectByType<Day>().Show(clock);
            Stand(shore, shore + new Vector3(-8, 0.8f, 0));
            for (int i = 0; i < 600; i++) life.Tick(1 / 60f);
            var midges = life.Get<Midges>();
            var middle = ((Vector3[])typeof(Midges).GetField("middle", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(midges))[0];
            // From the shore behind it, over the lake towards the low sun: backlit insects, and a fish rising under them.
            var from = shore + new Vector3(3, 0, 0);
            Stand(from, middle + Vector3.down * 0.6f);
            life.Get<Rings>().Rise(new Vector3(middle.x - 1.5f, 0, middle.z + 1));
            for (int i = 0; i < 40; i++) life.Tick(1 / 60f);
            Debug.Log($"HATCH {kind} on day {Day(kind)}, cloud at {middle - shore}, {middle.y - Wildlife.Still(middle):0.0} m over the water, ground {Ground(middle):0.0}, rain {Weather.Now.Rain:0.00}");
            Shot($"evening-{kind}", 40, () => life.Tick(0), 26); // held still: moving, the edit-mode history smears them into white blots
        }
        // The flies themselves: the colour and size each is tied with (a close picture of the fly came out empty in edit mode).
        angler.enabled = true;
        angler.TakeUp(Tackle.Fly, true);
        var fly = Of<Transform>(angler, "fly");
        for (int k = 0; k < 3; k++)
        {
            angler.Tie(k);
            Debug.Log($"HATCH fly {k} {Hatches.Flies[k]}: colour {Of<Material>(angler, "flyFeather").GetColor("_BaseColor")}, size {fly.localScale.x:0.0}");
        }
        Debug.Log("HATCH END");
    });

    /// The boat on its anchor some 25 m off the camp's shore, after a minute in the wind: where it lies, which way it points, and the rope into the water.
    public static void Anchor() => Run("anchor", 16, () =>
    {
        var boat = Object.FindAnyObjectByType<global::Boat>();
        Call(boat, "Awake");
        var shore = Shore();
        var spot = shore + new Vector3(-25, 0, 0); spot.y = 0;
        boat.Lay(new Pose(spot, Quaternion.Euler(0, 0, 0)));
        typeof(Rower).GetProperty("Under", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).SetValue(null, boat);
        var anchoring = player.GetComponent<Anchoring>();
        anchoring.Begin(camper);
        anchoring.Drop();
        boat.Sim.Held = false; // as when somebody sits in it
        var stone = boat.Sim.Anchor.Value;
        for (int i = 0; i < 60 * 60; i++) { boat.Tick(1 / 60f); anchoring.Tick(1 / 60f, default); }
        var heading = boat.Sim.Turn * Vector3.forward;
        Debug.Log($"ANCHOR depth {boat.Sim.Bow.y - stone.y:0.0}, rope {boat.Sim.Rope:0.0}, bow {new Vector2(boat.Sim.Bow.x - stone.x, boat.Sim.Bow.z - stone.z).magnitude:0.0} m from the stone, wind {boat.Sim.Wind}, heading {heading}, angle to the wind {Vector3.Angle(heading, -boat.Sim.Wind):0}, speed {boat.Sim.Velocity.magnitude:0.00}");
        var rope = Of<LineRenderer>(anchoring, "line"); var weight = Of<Transform>(anchoring, "weight");
        Debug.Log($"ANCHOR rope active {rope && rope.gameObject.activeInHierarchy}, from {(rope ? rope.GetPosition(0) : default)} to {(rope ? rope.GetPosition(rope.positionCount - 1) : default)}, stone {(weight ? weight.gameObject.activeInHierarchy + " " + weight.GetComponentInChildren<Renderer>()?.bounds.ToString() : "none")}");
        angler.enabled = false;
        Call(angler, "Stow", false);
        // From a little above and to the side of the bow, looking down along the rope into the clear water.
        var side = Vector3.Cross(Vector3.up, heading).normalized;
        var eyeAt = Vector3.Lerp(boat.Sim.Bow, stone, 0.5f) + side * 2.5f + Vector3.up * 2.6f;
        cam.transform.SetPositionAndRotation(eyeAt, Quaternion.LookRotation(Vector3.Lerp(boat.Sim.Bow, stone, 0.6f) - eyeAt));
        Debug.Log($"ANCHOR eye {cam.transform.position}");
        Shot("anchored", 60, () => { boat.Tick(1 / 60f); anchoring.Tick(1 / 60f, default); cam.transform.SetPositionAndRotation(eyeAt, Quaternion.LookRotation(Vector3.Lerp(boat.Sim.Bow, stone, 0.6f) - eyeAt)); }, 8);
        foreach (var water in Object.FindObjectsByType<UnityEngine.Rendering.HighDefinition.WaterSurface>()) water.enabled = false;
        Shot("anchored-without-water", 60, () => cam.transform.SetPositionAndRotation(eyeAt, Quaternion.LookRotation(Vector3.Lerp(boat.Sim.Bow, stone, 0.6f) - eyeAt)), 8);
        Debug.Log("ANCHOR END");
    });

    /// Jigging from the anchored boat at dawn over deep water: the lure flicked out, let down to the bed, lifted with a click every 1.6 s. No pictures.
    public static void Jig() => Run("jig", 6, () =>
    {
        Save.Clock = () => 6;
        var boat = Object.FindAnyObjectByType<global::Boat>();
        Call(boat, "Awake");
        var shore = Shore();
        var spot = shore + new Vector3(-60, 0, 0); spot.y = 0;
        for (int i = 0; i < 60 && Ground(spot) > -5; i++) spot.x -= 2;
        boat.Lay(new Pose(spot, Quaternion.identity));
        boat.Sim.Held = false;
        const BindingFlags any = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        typeof(Rower).GetProperty("Under", any).SetValue(null, boat);
        var seat = boat.transform.TransformPoint((Vector3)typeof(Rower).GetField("Seat", any).GetValue(null));
        player.GetComponent<Walker>().Seated = true;
        cam.transform.localPosition = Vector3.up;
        player.transform.SetPositionAndRotation(seat + Vector3.down, Quaternion.identity);
        cam.transform.localRotation = Quaternion.Euler(50, 0, 0);
        Step(); // the rod is a child of the eye: posed again after the eye turns
        Physics.SyncTransforms();
        var anchoring = player.GetComponent<Anchoring>();
        anchoring.Begin(camper);
        anchoring.Drop();
        angler.TakeUp(Tackle.Lure, true);
        for (int i = 0; i < 120; i++) { Step(); boat.Tick(1 / 60f); }
        angler.Hold = true; for (int i = 0; i < 2; i++) { Step(); boat.Tick(1 / 60f); }
        angler.Hold = false;
        Debug.Log($"JIG depth {-Ground(spot):0.0}");
        string seen = "";
        bool taut = false;
        float reeled = 0, settled = 0;
        float t = 0;
        for (; t < 90 && angler.Sim.Fish != FishState.Hooked; t += 1 / 60f)
        {
            var low = angler.Sim.FloatPosition;
            bool bottom = low.y - Ground(low) < 1.5f || taut;
            if (!bottom) typeof(Angler).GetField("patience", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(angler, 99f); // nothing before it is down: the jig is what is looked at
            bool click = bottom && taut && (t % 1.6f) < 1 / 60f;
            angler.Hold = click;
            // Down on the bed, the slack is taken in once, as anyone does before the first lift.
            // Down on the bed, a turn of the reel closes it and takes in the slack, as anyone does before the first lift.
            if (!taut)
            {
                if (low.y - Ground(low) < 0.1f) settled += 1 / 60f;
                angler.Reel = settled > 1;
                if (angler.Reel && (reeled += 1 / 60f) > 0.3f) (taut, angler.Reel) = (true, false);
            }
            Step(); boat.Tick(1 / 60f); anchoring.Tick(1 / 60f, default);
            var lure = angler.Sim.FloatPosition;
            var chase = Of<Chase>(angler, "chase");
            if ((bottom || t % 5 < 1 / 60f) && (int)(t * 4) != (int)((t - 1 / 60f) * 4)) Debug.Log($"JIG {t:0.0} s: lure {lure.y - Ground(lure):0.00} m over the bed, tension {angler.Sim.Tension:0.0}, line {angler.Sim.LineLength:0.0}, jigging {Of<bool>(angler, "jigging")}, fish {angler.Sim.Fish}, over {Of<float>(angler, "over"):0.0}, chase {chase?.State}, comer {Of<Species>(angler, "comer")?.name}");
            if (chase?.State == ChaseState.Taken && !seen.Contains("taken")) { seen += "taken "; angler.Hold = true; Step(); angler.Hold = false; }
        }
        Debug.Log($"JIG END at {t:0.0} s, fish {angler.Sim.Fish}, {seen}");
    });

    /// Night by the camp shore: the lantern set down at the water's edge, the float cast into the edge of its light, its luminous tip.
    public static void Night() => Run("night", 22.5, () =>
    {
        Save.Clock = () => 22.5;
        var shore = Shore();
        var lantern = player.GetComponent<global::Lantern>();
        lantern.Begin(camper);
        var stand = shore + new Vector3(2.2f, 0, 0);
        stand.y = Ground(stand);
        // At the water's edge straight out from the camp, where a player sets it down: the first dry ground in from the shore point.
        var edge = shore; while (Ground(edge) < 0) edge.x += 0.1f;
        Call(lantern, "Drop", new Pose(new Vector3(edge.x + 0.2f, Ground(edge + new Vector3(0.2f, 0, 0)), edge.z), Quaternion.identity));
        Call(lantern, "Light", true);
        Stand(stand, shore + new Vector3(-6, 0, 0));
        for (int i = 0; i < 90; i++) Step();
        angler.Hold = true; for (int i = 0; i < 2; i++) Step(); // a flick, into the edge of the light
        angler.Hold = false; for (int i = 0; i < 300; i++) Step();
        var f = angler.Sim.FloatPosition;
        Debug.Log($"NIGHT lamp {Lamplight.At}, lit water {Lamplight.Water - shore} {-Ground(Lamplight.Water):0.00} m deep, float {f - shore}, edge {Lamplight.Edge(f):0.00}");
        Stand(stand + new Vector3(1.5f, 0, 2.5f), f + Vector3.up * 0.3f); // a step back and aside: the lantern in the picture too
        var onWater = player.GetComponent<LampOnWater>();
        onWater.SendMessage("Update"); // not called outside play
        Debug.Log($"NIGHT glow {onWater.glow.enabled} at {onWater.glow.transform.position - shore}");
        Shot("float-by-lantern", 60, () => { Step(); onWater.SendMessage("Update"); }, 8);
        Debug.Log("NIGHT END");
    });

    /// A pool of the brook on a dry day and the day after a long rain: the bed through clear water, and brown water hiding it.
    public static void Spate() => Run("spate", 12, () =>
    {
        var pool = global::Brook.Down.Where(n => n.deep > 0.5f && n.half > 1.5f && n.speed < 1.2f).Skip(3).First();
        var bank = pool.at + new Vector2(-pool.along.y, pool.along.x) * (pool.half + 1.2f) - pool.along * 3;
        angler.enabled = false;
        Call(angler, "Stow", false);
        Stand(new Vector3(bank.x, 0, bank.y), new Vector3(pool.at.x, pool.level - 0.3f, pool.at.y));
        var id = Shader.PropertyToID("_Brook");
        foreach (var (name, flow, muddy) in new[] { ("clear", 0.85f, 0f), ("after-rain-0.5", 1.15f, 0.5f), ("after-rain-1.0", 1.45f, 1f) })
        {
            Shader.SetGlobalVector(id, new Vector4(flow, 30, 30 * flow, muddy));
            Shot(name, 55);
        }
        Debug.Log($"SPATE pool at {pool.at}; first days {string.Join(" ", Enumerable.Range(0, 8).Select(h => global::Spate.At(h * 12 + 12).ToString("0.00")))}");
    });

    /// The foam lane the prevailing wind lays along the camp's shore, seen from the bank at noon and from a little higher.
    public static void Foam() => Run("foam", 13, () =>
    {
        var lane = Object.FindAnyObjectByType<FoamLane>();
        var line = lane.line;
        var mid = line[line.Length / 2];
        var inland = mid + (Shore() - mid).normalized * 4; inland.y = 0;
        angler.enabled = false;
        Call(angler, "Stow", false);
        Stand(inland, line[Mathf.Min(line.Length - 1, line.Length / 2 + 6)]);
        Shot("along-the-shore", 55);
        cam.transform.SetPositionAndRotation(mid + (inland - mid) * 1.5f + Vector3.up * 6, Quaternion.LookRotation(mid - (mid + (inland - mid) * 1.5f + Vector3.up * 6)));
        Shot("from-above", 60);
        Debug.Log($"FOAM {line.Length} points from {line[0]} to {line[^1]}");
    });

    /// One picture of `count` frames side by side, `gap` seconds of play between them (each frame 640x360, a few renders each).
    static void Strip(string name, int count, float gap, Action step, float lens = 60)
    {
        const int w = 640, h = 360;
        int across = Mathf.Min(count, 4), down = (count + 3) / 4;
        var sheet = new Texture2D(w * across, h * down, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = small;
        cam.fieldOfView = lens;
        for (int k = 0; k < count; k++)
        {
            if (k > 0) for (float t = 0; t < gap; t += 1 / 60f) step();
            BodyCheck.Render(cam, 4);
            RenderTexture.active = small;
            sheet.ReadPixels(new Rect(0, 0, w, h), (k % across) * w, (down - 1 - k / across) * h);
        }
        RenderTexture.active = null;
        File.WriteAllBytes($"{folder}/{name}.jpg", sheet.EncodeToJPG(88));
        Object.DestroyImmediate(sheet);
        small.Release();
        cam.targetTexture = rt;
        cam.fieldOfView = 65;
    }

    /// Strips of the arms while fishing, read left to right, top to bottom: the float cast, the fly's false casts, the lure cast and reeling.
    public static void Arms() => Run("arms", 11, () =>
    {
        var shore = Shore();
        Stand(shore + new Vector3(1, 0, 0), shore + new Vector3(-10, 0.5f, 0));
        cam.transform.localRotation = Quaternion.Euler(8, 0, 0);
        for (int i = 0; i < 60; i++) Step();
        // Float: held 0.5 s, let go, the throw.
        angler.Hold = true;
        int frame = 0;
        Strip("float-cast", 8, 0.12f, () => { if (++frame == 30) angler.Hold = false; Step(); });
        for (int i = 0; i < 200; i++) Step();
        angler.Reel = true;
        // Close on the reel: the hand on the handle should go round at the handle's radius.
        var spool = Of<Transform>(angler, "crank");
        Strip("float-reel", 8, 0.06f, () => { Step(); cam.transform.rotation = Quaternion.LookRotation(spool.position - cam.transform.position); }, 28);
        cam.transform.localRotation = Quaternion.Euler(8, 0, 0);
        angler.Reel = false;
        for (int i = 0; i < 400; i++) { angler.Reel = true; Step(); }
        angler.Reel = false;
        // A fish on the float rod: the bend and the pumping as it is reeled when the pull allows.
        angler.TakeUp(Tackle.Float, true);
        for (int i = 0; i < 90; i++) Step();
        angler.Hold = true; for (int i = 0; i < 20; i++) Step();
        angler.Hold = false; for (int i = 0; i < 240; i++) Step();
        Call(angler, "Be", Species.Of("무지개송어"), 1.6f);
        bool on = angler.Sim.Hook(angler.Sim.FloatPosition + Vector3.down * 0.5f, 1.6f, 30, Species.Of("무지개송어").nature);
        Debug.Log($"ARMS hooked {on}, fish {angler.Sim.Fish}, float {angler.Sim.FloatPosition - shore}");
        Strip("fish-on", 8, 0.35f, () => { angler.Reel = angler.Sim.Tension < 7; Step(); });
        Debug.Log($"ARMS after: fish {angler.Sim.Fish}, tension {angler.Sim.Tension:0.0}");
        angler.Reel = false;
        // Fly: back, forward, back, forward.
        angler.TakeUp(Tackle.Fly, true);
        for (int i = 0; i < 90; i++) Step();
        float clock = 0;
        Strip("fly-false-casts", 8, 0.22f, () => { clock += 1 / 60f; angler.Hold = clock % 1.6f < 0.8f; Step(); });
        angler.Hold = false;
        for (int i = 0; i < 300; i++) Step();
        // Lure: a long throw.
        angler.TakeUp(Tackle.Lure, true);
        for (int i = 0; i < 90; i++) Step();
        angler.Hold = true; frame = 0;
        Strip("lure-cast", 8, 0.12f, () => { if (++frame == 40) angler.Hold = false; Step(); });
        Debug.Log("ARMS END");
    });

    /// The stringer by the camp with three kept fish on it, from the shore.
    public static void Stringer() => Run("stringer", 18.5, () =>
    {
        foreach (var (kg, kind) in new[] { (0.9f, "무지개송어"), (0.35f, "붕어"), (1.4f, "무지개송어") }) camper.GiveFish(kg, kind);
        var stringer = Object.FindAnyObjectByType<global::Stringer>();
        angler.enabled = false;
        Call(angler, "Stow", false);
        var at = stringer.transform.position;
        var from = at + (Shore() - at).normalized * 2.2f;
        Stand(from, new Vector3(at.x, -0.2f, at.z));
        stringer.SendMessage("Start");
        for (int i = 0; i < 60; i++) stringer.SendMessage("Update");
        Debug.Log($"STRINGER at {at}, {camper.FishInBag} in the bag, bed {Ground(at):0.00}");
        Shot("three-kept", 30, () => stringer.SendMessage("Update"), 8);
    });

    /// Evenings that tell tomorrow, over the lake from the camp: before rain (thin high cloud), before a dry day, and the mist before a midge dawn.
    public static void Omens() => Run("omens", 20, () =>
    {
        int Find(System.Func<int, bool> fits) => Enumerable.Range(2, 30).First(fits);
        int rainy = Find(d => Tomorrow.Rain(d * 24 + 20) && !Weather.Of(d).Comes), dry = Find(d => !Tomorrow.Rain(d * 24 + 20) && !Weather.Of(d).Comes && Tomorrow.Hatch(d * 24 + 20) != Insect.Midge);
        int misty = Find(d => Tomorrow.Hatch(d * 24 + 20) == Insect.Midge && !Weather.Of(d).Comes);
        angler.enabled = false;
        Call(angler, "Stow", false);
        var shore = Shore();
        foreach (var (name, clock) in new[] { ("before-rain", rainy * 24 + 18.9), ("before-a-dry-day", dry * 24 + 18.9), ("mist-before-midges", misty * 24 + 21.6) })
        {
            Save.Clock = () => clock;
            Object.FindAnyObjectByType<Day>().Show(clock);
            Stand(shore + new Vector3(2, 0, 0), shore + new Vector3(-30, 3, 0));
            Debug.Log($"OMENS {name}: day {(int)(clock / 24)}, high {Weather.At(clock).High:0.00}, mist {Day.Mist:0.00}, tomorrow rain {Tomorrow.Rain(clock)}, hatch {Tomorrow.Hatch(clock)}, ground {Tomorrow.Ground(clock)}");
            Shot(name, 65);
        }
    });

    /// The moon on a night before rain, with its ring, and the same moon on a clear night.
    public static void Halo() => Run("halo", 22, () =>
    {
        var day = Object.FindAnyObjectByType<Day>();
        angler.enabled = false;
        Call(angler, "Stow", false);
        var shore = Shore();
        var halo = day.moon.GetComponent<MoonHalo>();
        foreach (bool rain in new[] { true, false })
        {
            double clock = 0;
            for (int d = 2; d < 30 && clock == 0; d++)
                for (double h = 20.5; h < 24 && clock == 0; h += 0.25)
                {
                    double c = d * 24 + h;
                    if (Tomorrow.Rain(c) != rain || Weather.At(c).Cloud > 0.05f || (rain && Weather.At(c).High < 0.45f)) continue;
                    Save.Clock = () => c;
                    day.Show(c);
                    if (day.moon.gameObject.activeSelf && -day.moon.transform.forward.y > 0.15f) clock = c;
                }
            Save.Clock = () => clock;
            day.Show(clock);
            var to = -day.moon.transform.forward;
            Stand(shore + new Vector3(2, 0, 0), cam.transform.position + to * 100);
            typeof(MoonHalo).GetField("flare", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(halo, halo.GetComponent<UnityEngine.Rendering.LensFlareComponentSRP>());
            typeof(MoonHalo).GetField("shown", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(halo, rain ? 1f : 0f); // eased in over minutes in play
            halo.SendMessage("Update");
            var fl = halo.GetComponent<UnityEngine.Rendering.LensFlareComponentSRP>();
            Debug.Log($"HALO element size {fl.lensFlareData.elements[0].sizeXY}, scale {fl.lensFlareData.elements[0].uniformScale}, visible {fl.lensFlareData.elements[0].visible}, enabled {fl.enabled}");
            Debug.Log($"HALO {(rain ? "before rain" : "clear")} at {clock:0.00}: high {Weather.Now.High:0.00}, flare {halo.GetComponent<UnityEngine.Rendering.LensFlareComponentSRP>().intensity:0.00}, moon up {to.y:0.00}");
            Shot(rain ? "before-rain" : "clear-night", 40);
        }
    });

    /// review's measure of the mend (Logs/old/review-probe in their checkout), taken over: even water at all angles, and the brook places.
    public static void MendProbe() => Run("mendprobe", 11, () =>
    {
        // A: the line alone on even water, cast to +z or wherever, the current at an angle to it.
        Vector3 TipAt(float swing) { float r = (38 - swing) * Mathf.Deg2Rad; return new Vector3(0.18f, 1.4f, 0.4f + swing / 75 * 0.15f) + FlyLine.Lean(swing) * new Vector3(0, Mathf.Sin(r), Mathf.Cos(r)) * 2.7f; } // as in TackleTests
        foreach (float speed in new[] { 0.5f, 0.9f })
            for (int angle = 0; angle <= 180; angle += angle is >= 20 and < 45 ? 5 : 15)
            {
                string row = "";
                bool did = false; float across = 0, moved = 0;
                foreach (bool mend in new[] { false, true })
                {
                    var l = new FlyLine(TipAt(0));
                    for (int f = 0; f < 600; f++)
                    {
                        float t = f / 60f - 0.5f; int n = Mathf.FloorToInt((t + 1e-4f) / 0.9f);
                        for (int i = 0; i < l.Count; i++) (l.Water[i], l.Ground[i]) = (0, -2);
                        l.Tick(1 / 60f, (w, _) => TipAt(w), t >= 0 && n < 4 && n % 2 == 0, 0);
                    }
                    var down = Vector3.ProjectOnPlane(l.Points[l.Count - 1] - l.Fly, Vector3.up).normalized;
                    var flow = Quaternion.Euler(0, angle, 0) * down * speed;
                    float peak = 0, late = 0, before = 0, off = 0, end = 0; int fast = 0; Vector3 from = default;
                    for (int f = 0; f < 600; f++)
                    {
                        for (int i = 0; i < l.Count; i++) (l.Water[i], l.Ground[i], l.Flow[i]) = (0, -2, flow);
                        if (f == 240)
                        {
                            from = l.Fly;
                            var chord = Vector3.ProjectOnPlane(l.Points[l.Count - 1] - l.Fly, Vector3.up).normalized;
                            across = Mathf.Abs(Vector3.Dot(chord, flow.normalized));
                            if (mend) did = l.Mend(-flow, 1.5f);
                        }
                        l.Tick(1 / 60f, (_, _) => TipAt(0), false, 0);
                        float slip = new Vector2(l.FlySpeed.x - flow.x, l.FlySpeed.z - flow.z).magnitude;
                        if (f < 240) before = slip; else if (f < 300) { peak = Mathf.Max(peak, slip); if (slip > 0.5f) fast++; end = Vector3.ProjectOnPlane(l.Fly - from - flow * ((f - 239) / 60f), Vector3.up).magnitude; off = Mathf.Max(off, end); } else if (f < 540) late += slip / 240;
                    }
                    row += $" | {(mend ? "mend" : "plain")} before {before:0.00} peak {peak:0.00} fast {fast} frames carried {off:0.00} m after {late:0.00}";
                }
                Debug.Log($"MPA {speed:0.0} m/s angle {angle} along {across:0.00} did {did}{row}");
            }

        // B: in the brook, the two places of before, the same cast turned from up the current towards across it.
        angler.TakeUp(Tackle.Fly, true);
        var woods = life.Woods;
        var near = new System.Collections.Generic.List<int>();
        bool Clear(Vector2 from, Vector2 to)
        {
            woods.Near(new Vector3(from.x, 0, from.y), 16, near);
            for (float t = 0; t <= 1; t += 0.05f) { var p = Vector2.Lerp(from, to, t); if (near.Exists(k => woods.IsTree(k) && Vector2.Distance(new Vector2(woods.At(k).x, woods.At(k).z), p) < 2.5f)) return false; }
            return true;
        }
        var spots = new System.Collections.Generic.List<(Vector2 stand, Vector2 aim, float level, Vector2 along)>();
        foreach (var n in global::Brook.Down.Where(k => k.s is > 200 and < 560 && k.deep > 0.4f))
        {
            var up = global::Brook.Down.Where(k => k.s < n.s && (k.at - n.at).magnitude > 12).OrderByDescending(k => k.s).FirstOrDefault();
            if (up.half < 1) continue;
            foreach (float side in new[] { 1f, -1f })
            {
                var foot = n.at + new Vector2(-n.along.y, n.along.x) * (n.half + 0.6f) * side;
                if (spots.Count < 3 && (spots.Count == 0 || (spots[^1].stand - foot).magnitude > 25) && Clear(foot, up.at) && Clear(foot, foot - (up.at - foot).normalized * 13)) spots.Add((foot, up.at, up.level, n.along));
            }
        }
        var inside = BindingFlags.Instance | BindingFlags.NonPublic;
        for (int spot = 0; spot < spots.Count; spot++)
            foreach (int turn in new[] { 0, 10, 15, 20, 25, 30, 35, 45, 60, 75, 90, 105, 115, 120, 125, 130, 135, 145 }) // 0 and 10 added
                {
                    var (stand, aim, level, along) = spots[spot];
                    // Turned to the side the water is on.
                    var middle = global::Brook.Down.OrderBy(k => (k.at - stand).sqrMagnitude).First().at - stand;
                    var ahead = new Vector3(aim.x - stand.x, 0, aim.y - stand.y);
                    float hand = Mathf.Sign(Vector3.Cross(ahead, new Vector3(middle.x, 0, middle.y)).y);
                    var way = Quaternion.Euler(0, turn * hand, 0) * ahead;
                    UnityEngine.Random.InitState(7);
                    angler.TakeUp(Tackle.Fly, true);
                    Stand(new Vector3(stand.x, 0, stand.y), new Vector3(stand.x + way.x, level + 0.6f, stand.y + way.z));
                    for (int i = 0; i < 90; i++) Step();
                    var line = Of<FlyLine>(angler, "cast");
                    for (int stroke = 0; stroke < 4; stroke++)
                    {
                        angler.Hold = stroke % 2 == 0;
                        for (float t = 0; t < 0.45f || t < 1.7f && line.Straight < 0.8f; t += 1 / 60f) Step();
                    }
                    var pat = typeof(Angler).GetField("patience", inside);
                    float wetSince = 0;
                    for (int f = 0; f < 420 && wetSince < 1.2f; f++) { pat.SetValue(angler, 99f); Step(); wetSince = line.Wet && !line.Casting ? wetSince + 1 / 60f : 0; }
                    // One cast: its line is kept and laid back, so that both runs begin with the very same line.
                    var fields = typeof(FlyLine).GetFields(inside | BindingFlags.Public);
                    var kept = fields.Select(f => f.GetValue(line) is System.Array x ? x.Clone() : f.GetValue(line)).ToArray();
                    Vector3[] rodEnd = null; Vector3 plainFly = default;
                    // The line at so many metres from the rod's end.
                    Vector3 FromRod(float metres)
                    {
                        for (int k = line.Count - 1; k > 0; k--) { float g = Vector3.Distance(line.Points[k], line.Points[k - 1]); if (metres <= g) return Vector3.Lerp(line.Points[k], line.Points[k - 1], metres / Mathf.Max(g, 1e-5f)); metres -= g; }
                        return line.Points[0];
                    }
                    foreach (int mode in new[] { 0, 1, 0, 1 })
                    {
                        bool mend = mode == 1;
                        string jump = "";
                        for (int k = 0; k < fields.Length; k++) { if (fields[k].GetValue(line) is System.Array x) System.Array.Copy((System.Array)kept[k], x, x.Length); else fields[k].SetValue(line, kept[k]); }
                        foreach (var (n, v) in new (string, object)[] { ("drag", 0f), ("bend", Vector3.zero), ("bendSpeed", Vector3.zero) }) typeof(Angler).GetField(n, inside).SetValue(angler, v);
                        var flow = Vector3.zero; int touch = 0; for (int k = 0; k < line.Count; k++) { flow += line.Flow[k]; if (line.Flow[k].sqrMagnitude > 1e-4f) touch++; } flow.y = 0;
                        float mean = flow.magnitude / line.Count, lies = Mathf.Abs(Vector3.Dot(flow.normalized, Vector3.ProjectOnPlane(line.Points[line.Count - 1] - line.Fly, Vector3.up).normalized));
                        float was = line.Length, peak = 0, off = 0, late = 0, game = 0, gameLate = 0; int fast = 0, shy = 0; bool did = false; Vector3 from = line.Fly, drift = default;
                        if (mend)
                        {
                            typeof(Angler).GetField("mended", inside).SetValue(angler, -9f);
                            Call(angler, "Mend");
                            did = line.MendRefused == 0; Debug.Log($"MPB note \"{angler.Note}\" refused {line.MendRefused}");
                        }
                        float now = line.Length; float whole = 0;
                        for (int f = 0; f < 300; f++)
                        {
                            pat.SetValue(angler, 99f); Step();
                            float slip = new Vector2(line.FlySpeed.x - line.Flow[0].x, line.FlySpeed.z - line.Flow[0].z).magnitude, d = Of<float>(angler, "drag");
                            drift += line.Flow[0] / 60; whole += d / 300;
                            if (f == 0)
                            {
                                var here = new[] { 0f, 0.5f, 1, 2, 3 }.Select(FromRod).ToArray();
                                if (rodEnd == null) rodEnd = here;
                                float gap = 0; for (int k = 1; k < line.Count; k++) gap = Mathf.Max(gap, Vector3.Distance(line.Points[k], line.Points[k - 1]));
                                jump = string.Join("/", here.Select((p, k) => Vector3.Distance(p, rodEnd[k]).ToString("0.00"))) + $" gap {gap:0.00}";
                            }
                            if (f == 59) { if (!mend) plainFly = line.Fly; else jump += $" fromplain {Vector3.ProjectOnPlane(line.Fly - plainFly, Vector3.up).magnitude:0.00}"; }
                            if (f < 60) { peak = Mathf.Max(peak, slip); if (slip > 0.5f) fast++; off = Mathf.Max(off, Vector3.ProjectOnPlane(line.Fly - from - drift, Vector3.up).magnitude); game = Mathf.Max(game, d); }
                            else { late += slip / 240; gameLate += d / 240; if (d > 0.22f) shy++; }
                        }
                        Debug.Log($"MPB spot {spot} turn {turn} {new[] { "plain", "mend " }[mode]} did {did} along {lies:0.00} mean flow {mean:0.00} touch {touch}/{line.Count} length {was:0.0} to {now:0.0} | first second: peak {peak:0.00} fast {fast} carried {off:0.00} m drag {game:0.00} | 1 to 5 s: slip {late:0.00} drag {gameLate:0.00} shy {shy / 240f:0%} | whole {whole:0.000} rod end {jump}");
                    }
                    angler.Reel = true; for (int i = 0; i < 600; i++) Step(); angler.Reel = false; Step();
                }
        Debug.Log("MENDPROBE DONE");
    });

    /// Where a player standing at the brook gets a mend accepted: the brook places of MendProbe and the pool's inflow and outflow, each heading
    /// cast three times with the game's own cast (four strokes, as MendProbe), the line left on the water 1.2 s, then the wheel's mend.
    /// Logs MSTAND with stand, heading, the strokes' hold, and whether it was mended or why not.
    public static void MendStands() => Run("mendstands", 11, () =>
    {
        angler.TakeUp(Tackle.Fly, true);
        var woods = life.Woods;
        var near = new System.Collections.Generic.List<int>();
        bool Clear(Vector2 from, Vector2 to)
        {
            woods.Near(new Vector3(from.x, 0, from.y), 16, near);
            for (float t = 0; t <= 1; t += 0.05f) { var p = Vector2.Lerp(from, to, t); if (near.Exists(k => woods.IsTree(k) && Vector2.Distance(new Vector2(woods.At(k).x, woods.At(k).z), p) < 2.5f)) return false; }
            return true;
        }
        var stands = new System.Collections.Generic.List<(string where, Vector2 stand, Vector2 ahead, Vector2 middle)>();
        foreach (var n in global::Brook.Down.Where(k => k.s is > 200 and < 560 && k.deep > 0.4f))
        {
            var up = global::Brook.Down.Where(k => k.s < n.s && (k.at - n.at).magnitude > 12).OrderByDescending(k => k.s).FirstOrDefault();
            if (up.half < 1) continue;
            foreach (float side in new[] { 1f, -1f })
            {
                var foot = n.at + new Vector2(-n.along.y, n.along.x) * (n.half + 0.6f) * side;
                if (stands.Count(q => q.where == "brook") < 3 && stands.All(q => (q.stand - foot).magnitude > 25) && Clear(foot, up.at) && Clear(foot, foot - (up.at - foot).normalized * 13)) stands.Add(("brook", foot, up.at - foot, n.at - foot));
            }
        }
        // The pool: from its outer edge across the outflow, and beside the inflow below the fall.
        var pool = new Vector2(global::Brook.Pool.x, global::Brook.Pool.z);
        foreach (var (where, s) in new[] { ("outflow", global::Brook.Place(5, global::Brook.PoolOut + global::Brook.PoolLong + 0.3f)), ("outflow", global::Brook.Place(-5, global::Brook.PoolOut + global::Brook.PoolLong + 0.3f)), ("inflow", global::Brook.Place(4, global::Brook.PoolOut - 1)), ("inflow", global::Brook.Place(-4, global::Brook.PoolOut - 1)) })
            stands.Add((where, s, pool - s, pool - s));
        var inside = BindingFlags.Instance | BindingFlags.NonPublic;
        var pat = typeof(Angler).GetField("patience", inside);
        var line = Of<FlyLine>(angler, "cast");
        int all = 0, done = 0;
        for (int k = 0; k < stands.Count; k++)
            foreach (int turn in stands[k].where == "brook" ? new[] { 90, 105, 115, 120, 125, 130, 135, 145 } : new[] { -60, -30, 0, 30, 60 })
            {
                var (where, stand, ahead, middle) = stands[k];
                float hand = stands[k].where == "brook" ? Mathf.Sign(Vector3.Cross(new Vector3(ahead.x, 0, ahead.y), new Vector3(middle.x, 0, middle.y)).y) : 1;
                var way = Quaternion.Euler(0, turn * hand, 0) * new Vector3(ahead.x, 0, ahead.y).normalized;
                int ok = 0; string why = "";
                for (int rep = 0; rep < 3; rep++)
                {
                    UnityEngine.Random.InitState(7 + rep);
                    angler.TakeUp(Tackle.Fly, true);
                    Stand(new Vector3(stand.x, 0, stand.y), new Vector3(stand.x + way.x * 11, global::Brook.Level(new Vector3(stand.x + way.x * 11, 0, stand.y + way.z * 11)) + 0.6f, stand.y + way.z * 11));
                    for (int i = 0; i < 90; i++) Step();
                    float held = 0;
                    for (int stroke = 0; stroke < 4; stroke++)
                    {
                        angler.Hold = stroke % 2 == 0;
                        float t = 0;
                        for (; t < 0.45f || t < 1.7f && line.Straight < 0.8f; t += 1 / 60f) Step();
                        if (stroke % 2 == 0) held += t;
                    }
                    float wet = 0;
                    for (int f = 0; f < 420 && wet < 1.2f; f++) { pat.SetValue(angler, 99f); Step(); wet = line.Wet && !line.Casting ? wet + 1 / 60f : 0; }
                    int mended = 0;
                    void Count(TackleSound what, Vector3 _) { if (what == TackleSound.Mend) mended++; }
                    angler.Did += Count;
                    typeof(Angler).GetField("mended", inside).SetValue(angler, -9f);
                    Call(angler, "Mend");
                    angler.Did -= Count;
                    var flow = Vector3.zero; int floats = 0;
                    for (int i = 0; i < line.Count; i++) { flow += line.Flow[i] / line.Count; if (line.Flow[i].sqrMagnitude > 1e-4f) floats++; }
                    all++; if (mended > 0) { ok++; done++; }
                    why += mended > 0 ? " M" : $" r{line.MendRefused}/{flow.magnitude:0.00}/{floats}of{line.Count}";
                    Debug.Log($"MSTAND {where} {k} turn {turn} rep {rep}: stand ({stand.x:0.00}, {stand.y:0.00}) heading ({way.x:0.000}, {way.z:0.000}) held {held:0.00} s, line {line.Length:0.0} m on water {wet:0.0} s, mean current {flow.magnitude:0.00}, on moving water {floats} of {line.Count}: {(mended > 0 ? "MENDED" : "refused " + line.MendRefused + " \"" + angler.Note + "\"")}");
                    angler.Reel = true; for (int i = 0; i < 600; i++) Step(); angler.Reel = false; Step();
                }
                Debug.Log($"MSUM {where} {k} turn {turn}: {ok} of 3 ({why.Trim()}) stand ({stand.x:0.00}, {stand.y:0.00}) heading ({way.x:0.000}, {way.z:0.000})");
            }
        Debug.Log($"MSTAND all: {done} mended of {all} casts");
    });

    /// Dead water for the float: from every standable place on the lake shore within 400 m of the start (every 5 m), casts of 6, 12, 20 and
    /// 27 m straight out (towards the deepest of eight ways), the real depth and weeds there: can any kind come to a worm under the float at all
    /// (Species.Bites, as the splash asks) at 6, 9 ... 24 h, clear? Logs DEAD with the share of casts that can never bring a fish.
    public static void DeadWater() => Run("deadwater", 12, () =>
    {
        Object.FindAnyObjectByType<Shallows>()?.Sow();
        var start = player.transform.position;
        int[] lengths = { 6, 12, 20, 27 };
        int[] hours = { 6, 9, 12, 15, 18, 21, 24 };
        var dead = new int[lengths.Length, hours.Length]; var deadA = new int[lengths.Length, hours.Length];
        var land = new int[lengths.Length];
        int stands = 0;
        var depths = new System.Collections.Generic.List<float>[lengths.Length];
        for (int l = 0; l < lengths.Length; l++) depths[l] = new();
        for (float x = -400; x <= 400; x += 5)
            for (float z = -400; z <= 400; z += 5)
            {
                if (x * x + z * z > 400 * 400) continue;
                var p = start + new Vector3(x, 0, z);
                float g = Ground(p);
                if (g < 0.02f || g > 0.4f) continue;
                Vector3 best = default; float lowest = 9;
                for (int a = 0; a < 8; a++) { var d = Quaternion.Euler(0, a * 45, 0) * Vector3.forward; float h = Ground(p + d * 5); if (h < lowest) (lowest, best) = (h, d); }
                if (lowest > -0.2f) continue; // not at the water's edge
                stands++;
                for (int l = 0; l < lengths.Length; l++)
                {
                    var q = p + best * lengths[l];
                    float depth = -Ground(q);
                    if (depth < 0.12f) { land[l]++; for (int k = 0; k < hours.Length; k++) { dead[l, k]++; deadA[l, k]++; } continue; }
                    depths[l].Add(depth);
                    var cover = Shallows.At(q);
                    var waters = global::Waters.Lake;
                    if ((new Vector2(q.x, q.z) - Sites.Bay).magnitude < 90) waters |= global::Waters.Bay;
                    if ((new Vector2(q.x, q.z) - Island.Centre).magnitude < Island.Reach + 25) waters |= global::Waters.Island;
                    for (int k = 0; k < hours.Length; k++)
                    {
                        var spot = new Spot { waters = waters, depth = depth, hour = hours[k] % 24, clock = 24 * 5 + hours[k], offer = Offer.Worm, weeds = cover.weeds, timber = cover.timber };
                        if (!Species.Bites(spot)) dead[l, k]++;
                        // Proposal (a): the minnow's day haunt (Lake, 7 to 18 h) from 1.6 m deep down to 1.0 m.
                        if (!Species.Bites(spot) && !((waters & global::Waters.Lake) != 0 && depth > 1.0f && spot.hour > 7 && spot.hour < 18)) deadA[l, k]++;
                    }
                }
            }
        Debug.Log($"DEAD {stands} stands at the lake's edge within 400 m of the start");
        for (int l = 0; l < lengths.Length; l++)
        {
            var d = depths[l].OrderBy(v => v).ToList();
            Debug.Log($"DEAD cast {lengths[l]} m: on land or under 12 cm {land[l] * 100f / stands:0}%, depth median {(d.Count > 0 ? d[d.Count / 2] : 0):0.00} m; dead by hour " + string.Join(", ", hours.Select((h, k) => $"{h % 24}h {dead[l, k] * 100f / stands:0}%")) + "; with (a) " + string.Join(", ", hours.Select((h, k) => $"{h % 24}h {deadA[l, k] * 100f / stands:0}%")));
        }
    });

    /// Groundbait at the camp shore, at noon and at dusk: the handful landing (a scatter of rings and drops), then minutes later the small fish
    /// dimpling over the cloud. Pictures at the eye: chum-noon.jpg and chum-dusk.jpg, four frames each.
    public static void Groundbait() { Groundbait(12.5); }
    public static void GroundbaitDusk() { Groundbait(19.3); }
    static void Groundbait(double hour) => Run(hour < 15 ? "chum-noon" : "chum-dusk", hour, () =>
    {
        double clock = hour;
        Save.Clock = () => clock;
        Chum.Clear();
        var shore = Shore();
        Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-9, -1.5f, 0));
        cam.transform.localPosition = Vector3.up * 1.6f;
        angler.enabled = false;
        Call(angler, "Stow", false);
        var pouch = player.GetComponent<Pouch>();
        for (int i = 0; i < 3; i++) pouch.Put(Food.Worm);
        var spray = life.GetComponentInChildren<ParticleSystem>();
        void Tick(float dt, Chore.Press press = default) { camper.Held[0] = camper.Held[1] = null; life.Tick(dt); spray.Simulate(dt, true, false, false); clock += dt / 100; pouch.Tick(dt, press); hands.Draw(dt); }
        for (int i = 0; i < 30; i++) Tick(1 / 60f); // Wildlife learns where the feet are: it draws no ring further than 30 m from them
        Tick(1 / 60f, new Chore.Press { pouch = true });
        for (int i = 0; i < 50; i++) Tick(1 / 60f); // the cloth comes up
        var at = (Vector3?)typeof(Pouch).GetMethod("ChumAt", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(pouch, null);
        Debug.Log($"CHUM lands at {at - shore}, cloud now {Chum.Cloud(at ?? shore, clock):0.00}");
        if (at == null) return;
        // As F does (Pouch.Tick), the first thing on the cloth a worm.
        var lying = (System.Collections.Generic.List<Transform>)typeof(Pouch).GetField("lying", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(pouch);
        typeof(Pouch).GetField("chosen", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(pouch, 0);
        void Set(string field, object value) => typeof(Pouch).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(pouch, value);
        Set("tossing", 0f); Set("tossed", Food.Worm); Set("tossTo", at.Value); Set("tossFrom", cam.transform.position); Set("pinchFrom", lying[0].position); Set("tossOf", lying[0]);
        int worms = pouch.Count(Food.Worm);
        string when = hour < 15 ? "noon" : "dusk";
        // Three frames of the throw: the pinch taken, drawn back, flicked out with the bits on their way.
        foreach (var (until, name) in new[] { (0.14f, "1-pinch"), (0.3f, "2-back"), (0.46f, "3-flick") })
        {
            while ((float)typeof(Pouch).GetField("tossing", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(pouch) is var t && t >= 0 && t < until) Tick(1 / 60f);
            Shot($"throw-{when}-{name}", 65, () => { }, 0);
        }
        Debug.Log($"CHUM worms {worms} to {pouch.Count(Food.Worm)} once thrown, {Chum.Count} landed so far");
        var flying = (System.Collections.IList)typeof(Pouch).GetField("flying", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(pouch);
        int frames = 0;
        for (; frames < 180 && flying.Count > 0; frames++) Tick(1 / 60f);
        Debug.Log($"CHUM all bits down {frames / 60f:0.00} s after the flick, {Chum.Count} of them");
        for (int i = 0; i < 15; i++) Tick(1 / 60f); // the rings opening out
        Shot("chum-" + when, 45, () => life.Tick(0), 4); // held still, as Rises: moving, edit mode smears the rings
        // Some minutes on (a quarter of a game hour and more): the cloud sunk, the small fish at the top over it.
        for (int i = 0; i < 60 * 30; i++) Tick(1 / 60f);
        Debug.Log($"CHUM after {(clock - hour) * 60:0} game minutes: factor at the spot {Chum.Factor(at.Value, clock):0.00}, cloud {Chum.Cloud(at.Value, clock):0.00}, drifted");
        // Wait until a dimple has just come, then hold still for the picture.
        int shown = life.Get<Rings>().Shown;
        for (int i = 0; i < 60 * 20 && life.Get<Rings>().Shown <= shown; i++) Tick(1 / 60f);
        for (int i = 0; i < 25; i++) Tick(1 / 60f);
        Shot("dimples-" + (hour < 15 ? "noon" : "dusk"), 45, () => life.Tick(0), 4);
    });

    /// At the tarn, far above the lake's 0: looking down at water 5 m out throws the handful 5 m out, not at the longest reach.
    public static void GroundbaitTarn() => Run("chum-tarn", 12, () =>
    {
        var tarn = new Vector3(Tarn.Way[^1].x, Tarn.Level, Tarn.Way[^1].y);
        var to = new Vector3(Tarn.Centre.x, Tarn.Level, Tarn.Centre.y) - tarn;
        to.y = 0;
        for (int i = 0; i < 300 && Tarn.Out(new Vector2(tarn.x, tarn.z)) > 0; i++) tarn += to.normalized * 0.5f;
        var pouch = player.GetComponent<Pouch>();
        var chumAt = typeof(Pouch).GetMethod("ChumAt", BindingFlags.Instance | BindingFlags.NonPublic);
        foreach (float want in new[] { 5f, 9f })
        {
            Stand(tarn - to.normalized * 1, tarn + to.normalized * (want - 1));
            var from = cam.transform.position;
            var at = (Vector3?)chumAt.Invoke(pouch, null);
            float reach = at is { } a ? new Vector2(a.x - from.x, a.z - from.z).magnitude : -1;
            Debug.Log($"CHUM TARN eye {from.y - Tarn.Level:0.00} m above the tarn ({from.y:0.0} m), looking at water {want} m out: lands {reach:0.00} m out at {at?.y:0.00} (tarn {Tarn.Level:0.00})");
        }
    });

    /// The fly drifting across the brook: the belly the current draws downstream, a mend at the fourth frame, the line lying upstream after it. Seen from above the bank.
    public static void Mend() => Run("mend", 12, () =>
    {
        angler.TakeUp(Tackle.Fly, true);
        // The plunge pool, cast across the outflow from its outer edge: wide enough for the whole line to lie on running water.
        var edge = global::Brook.Place(5, global::Brook.PoolOut + global::Brook.PoolLong + 0.3f);
        var aim = global::Brook.Place(-1, global::Brook.PoolOut + 3.5f);
        Cast(new Vector3(edge.x, 0, edge.y), new Vector3(aim.x, global::Brook.Floor + 1.2f, aim.y), "cast", new[] { 2f });
        var node = new { at = global::Brook.Pool is var c ? new Vector2(c.x, c.z) : default, level = global::Brook.Floor, along = global::Brook.Face };
        var stand = edge;
        var line = Of<FlyLine>(angler, "cast");
        var above = new Vector3(stand.x, node.level + 7, stand.y) - new Vector3(node.along.x, 0, node.along.y) * 3;
        int frame = 0;
        float wet = 0;
        for (int i = 0; i < 6 * 60 && wet < 1.2f; i++) { Step(); wet = line.Wet && !line.Casting ? wet + 1 / 60f : 0; }
        var flow = Vector3.zero; for (int k = 0; k < line.Count; k++) flow += line.Flow[k] / line.Count;
        Debug.Log($"MEND on the water {wet:0.0} s, mean current under the line {flow.magnitude:0.00} m/s, line {line.Length:0.0} m");
        Strip("drift-and-mend", 8, 0.7f, () =>
        {
            if (++frame == 1 * 42)
            {
                int mended = 0;
                angler.Did += (what, _) => { if (what == TackleSound.Mend) mended++; };
                typeof(Angler).GetField("mended", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(angler, -9f);
                Call(angler, "Mend");
                Debug.Log($"MEND now: {(mended > 0 ? "MENDED" : "not mended")}, refused {line.MendRefused}, \"{angler.Note}\", line {line.Length:0.0} m, wet {line.Wet}");
            }
            Step();
            cam.transform.SetPositionAndRotation(above, Quaternion.LookRotation(new Vector3(node.at.x, node.level, node.at.y) - above));
        }, 55);
        Debug.Log($"MEND drag {Of<float>(angler, "drag"):0.00}, wet {line.Wet}, fly {line.Fly}");
    });

    /// What is held or lies near while fishing, as near as the player's eye comes to it: at noon the upper two rows, by the lantern the lower two. Their triangles in the log (HELD).
    public static void Held() => Run("held", 12, () =>
    {
        var stand = Shore() + new Vector3(2.6f, 0, 0);
        stand.y = Ground(stand);
        var lantern = player.GetComponent<global::Lantern>();
        lantern.Begin(camper);
        Call(lantern, "Drop", new Pose(stand + new Vector3(0.45f, 0, -0.55f), Quaternion.identity));
        foreach (var (kg, kind) in new[] { (0.9f, "무지개송어"), (0.35f, "붕어") }) camper.GiveFish(kg, kind);
        var stringer = Object.FindAnyObjectByType<global::Stringer>();
        stringer.SendMessage("Start");
        for (int i = 0; i < 60; i++) stringer.SendMessage("Update");
        angler.TakeUp(Tackle.Float, true);
        for (int i = 0; i < 30; i++) Step();
        angler.enabled = false;
        Call(angler, "Stow", false);
        var spot = stand + Vector3.up * 0.75f;
        Transform Put(Transform t, Quaternion turn)
        {
            t.SetParent(null, true);
            t.gameObject.SetActive(true);
            t.SetPositionAndRotation(spot, turn);
            var middle = Bound(t).center;
            t.position += spot - middle;
            t.gameObject.SetActive(false);
            return t;
        }
        Transform Bait(int shape) => Put(Object.Instantiate(player.GetComponent<Pouch>().shapes[shape]).transform, Quaternion.Euler(0, 70, 0));
        var net = Put(Of<Transform>(angler, "net"), Quaternion.Euler(20, 90, 0));
        var oar = Put(Object.Instantiate(Object.FindAnyObjectByType<global::Boat>().oars[0]), Quaternion.Euler(0, 0, 25));
        var stone = Put(Object.Instantiate(player.GetComponent<Anchoring>().stone).transform, Quaternion.identity);
        var tiles = new (string name, Transform what, Vector3 from, float far)[]
        {
            ("net", net, new(0.2f, 0.75f, -1), 1.7f), ("net near", net, new(0.2f, 0.75f, -1), 0.6f), ("stringer", stringer.transform, new(0.9f, 0.8f, -0.3f), 1.5f), ("anchor", stone, new(0.3f, 0.6f, -1), 0.8f),
            ("oar", oar, new(0.2f, 0.4f, -1), 1.4f), ("worm", Bait(6), new(0.2f, 0.7f, -1), 0.3f), ("caddis", Bait(5), new(0.2f, 0.7f, -1), 0.25f), ("hopper", Bait(7), new(0.2f, 0.7f, -1), 0.25f),
        };
        cam.nearClipPlane = 0.01f;
        cam.fieldOfView = 40;
        const int w = 640, h = 480;
        var sheet = new Texture2D(w * 4, h * 4, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = small;
        for (int k = 0; k < 16; k++)
        {
            if (k is 0 or 8) { double hour = k == 0 ? 12 : 22.5; Save.Clock = () => hour; Object.FindAnyObjectByType<Day>().Show(hour); Call(lantern, "Light", k == 8); }
            var t = tiles[k % 8];
            t.what.gameObject.SetActive(true);
            var middle = Bound(t.what).center;
            cam.transform.SetPositionAndRotation(middle + t.from.normalized * t.far, Quaternion.LookRotation(-t.from));
            BodyCheck.Render(cam, k is 0 or 8 ? 20 : 8);
            RenderTexture.active = small;
            sheet.ReadPixels(new Rect(0, 0, w, h), (k % 4) * w, (3 - k / 4) * h);
            if (k < 8) Debug.Log($"HELD {t.name}: {t.what.GetComponentsInChildren<MeshFilter>().Sum(m => m.sharedMesh ? (int)m.sharedMesh.triangles.Length / 3 : 0)} triangles, {t.what.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Distinct().Count()} materials, pictures {string.Join(" ", t.what.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Where(m => m && m.HasTexture("_BaseColorMap") && m.GetTexture("_BaseColorMap")).Select(m => m.GetTexture("_BaseColorMap")).Distinct().Select(x => $"{x.name} {x.width}"))}, size {Bound(t.what).size * 100:0} cm");
            if (t.what != stringer.transform) t.what.gameObject.SetActive(false);
        }
        RenderTexture.active = null;
        File.WriteAllBytes($"{folder}/held.jpg", sheet.EncodeToJPG(92));
        Debug.Log("HELD END");
    });
    static Bounds Bound(Transform t) => t.GetComponentsInChildren<Renderer>().Where(r => r.enabled).Aggregate(new Bounds(), (b, r) => { if (b.size == Vector3.zero) return r.bounds; b.Encapsulate(r.bounds); return b; });

    /// The tackle close up, side by side in one picture: spoon, wooden minnow, the three flies, the float, the spinning reel, the fly reel.
    /// Each is lifted out where it is, put in daylight a hand from the eye, and seen from its side.
    public static void Close() => Close("close");
    /// The same with the tackle of primitives it had before Tools/make_tackle.py.
    public static void CloseBefore() { primitives = true; Close("close-before"); }
    static bool primitives;
    static void Close(string name) => Run(name, 12, () =>
    {
        var spot = Shore() + new Vector3(4, 1.4f, 0);
        angler.TakeUp(Tackle.Lure, true);
        for (int i = 0; i < 30; i++) Step();
        var lure = Of<Transform>(angler, "lure");
        var spoon = Of<Transform>(angler, "spoon");
        var minnow = Of<Transform>(angler, "minnowLure");
        var fly = Of<Transform>(angler, "fly");
        var bobber = Of<Transform>(angler, "bobber");
        var flyReel = Of<Transform>(angler, "flyReel");
        var rod = angler.Rod;
        angler.enabled = false;
        rod.SetParent(null, true); // left where it was, out of the pictures of the small things
        cam.nearClipPlane = 0.01f;
        const int w = 640, h = 480;
        var tiles = new (string name, Action show, Transform what, Vector3 from, float far)[]
        {
            ("spoon", () => { lure.gameObject.SetActive(true); spoon.gameObject.SetActive(true); minnow.gameObject.SetActive(false); }, lure, new Vector3(0.4f, 0.5f, -0.3f), 0.16f),
            ("minnow", () => { lure.gameObject.SetActive(true); spoon.gameObject.SetActive(false); minnow.gameObject.SetActive(true); }, lure, new Vector3(0.3f, 0.3f, -1), 0.17f),
            ("fly brown", () => { lure.gameObject.SetActive(false); fly.gameObject.SetActive(true); angler.Tie(0); }, fly, new Vector3(0.3f, 0.25f, -1), 0.06f),
            ("fly black", () => angler.Tie(1), fly, new Vector3(-0.6f, 0.5f, -0.6f), 0.05f),
            ("fly pale", () => angler.Tie(2), fly, new Vector3(0.3f, 0.25f, -1), 0.075f),
            ("float", () => { fly.gameObject.SetActive(false); bobber.gameObject.SetActive(true); }, bobber, new Vector3(1, 0.2f, 0.3f), 0.32f),
            ("spinning reel", () => { bobber.gameObject.SetActive(false); rod.gameObject.SetActive(true); foreach (var arm in player.GetComponentsInChildren<SkinnedMeshRenderer>()) arm.enabled = false; }, Of<Transform>(angler, "spool"), new Vector3(-1, -0.2f, 0.4f), 0.28f),
            ("fly reel", () => flyReel.gameObject.SetActive(true), flyReel, new Vector3(-1, 0.15f, 0.4f), 0.2f),
        };
        var sheet = new Texture2D(w * 4, h * 2, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = small;
        cam.fieldOfView = 30;
        for (int k = 0; k < tiles.Length; k++)
        {
            var t = tiles[k];
            t.show();
            if (t.what != fly && t.what != bobber && t.what != lure) { } else t.what.SetParent(null, true);
            if (t.what == fly || t.what == bobber || t.what == lure) t.what.SetPositionAndRotation(spot, t.what == bobber ? Quaternion.identity : Quaternion.Euler(0, 90, 0));
            var target = t.what.GetComponentsInChildren<Renderer>().Aggregate(new Bounds(t.what.position, Vector3.zero), (b, r) => { b.Encapsulate(r.bounds); return b; }).center;
            cam.transform.SetPositionAndRotation(target + t.from.normalized * t.far, Quaternion.LookRotation(-t.from.normalized));
            BodyCheck.Render(cam, 6);
            RenderTexture.active = small;
            sheet.ReadPixels(new Rect(0, 0, w, h), (k % 4) * w, (1 - k / 4) * h);
            Debug.Log($"CLOSE {t.name}: {t.what.GetComponentsInChildren<MeshFilter>().Sum(m => m.sharedMesh ? m.sharedMesh.vertexCount : 0)} vertices");
        }
        RenderTexture.active = null;
        File.WriteAllBytes($"{folder}/tackle.jpg", sheet.EncodeToJPG(90));
        Debug.Log("CLOSE END");
    });

    /// The rods up close: the spinning reel from both sides, grip and reel seat, the first guides, the fly rod's reel seat and guides, and bait on the hook.
    public static void Kit() => Run("kit", 12, () =>
    {
        var rod = angler.Rod;
        var eye = rod.parent;
        void Hold(Tackle way)
        {
            rod.SetParent(eye, true);
            angler.enabled = true;
            angler.TakeUp(way, true);
            for (int i = 0; i < 150; i++) Step();
            angler.enabled = false;
            rod.SetParent(null, true);
            foreach (var r in player.GetComponentsInChildren<Renderer>()) r.enabled = false; // arms and hands out of the way
            foreach (var r in Object.FindObjectsByType<SkinnedMeshRenderer>()) r.enabled = false;
        }
        cam.nearClipPlane = 0.01f;
        cam.fieldOfView = 30;
        const int w = 640, h = 480;
        var sheet = new Texture2D(w * 4, h * 2, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = small;
        int k = 0;
        void Tile(Vector3 at, Vector3 from, float far)
        {
            from = from.normalized;
            cam.transform.SetPositionAndRotation(at + from * far, Quaternion.LookRotation(-from, Vector3.up));
            BodyCheck.Render(cam, 3);
            RenderTexture.active = small;
            sheet.ReadPixels(new Rect(0, 0, w, h), (k % 4) * w, (1 - k / 4) * h);
            k++;
        }
        Vector3 R(float x, float y, float z) => rod.TransformPoint(x, y, z);
        Vector3 D(float x, float y, float z) => rod.TransformDirection(x, y, z);
        Hold(Tackle.Lure);
        foreach (var r in rod.GetComponentsInChildren<MeshFilter>()) Debug.Log($"KIT PART {r.name} {rod.InverseTransformPoint(r.GetComponent<Renderer>().bounds.center):F3} local {r.transform.localPosition:F3} {r.transform.localEulerAngles:F0} mesh {r.sharedMesh.bounds.center:F3} {r.sharedMesh.bounds.size:F3}");
        Tile(R(0, -0.07f, 0.17f), D(-1, -0.2f, -0.3f), 0.3f);  // the reel from the crank's side
        Tile(R(0, -0.07f, 0.17f), D(1, -0.4f, 0.4f), 0.3f);    // and from the other, below
        Tile(R(0, -0.02f, 0.17f), D(-0.8f, 0.7f, 0.1f), 0.5f); // grip and seat from above
        Tile(R(0, -0.012f, 0.484f), D(1, -0.6f, 0.15f), 0.2f); // the butt guide
        Hold(Tackle.Fly);
        Tile(R(0, -0.03f, 0.12f), D(0.8f, 0.7f, 0.1f), 0.45f); // the fly rod's reel, seat and grip
        Tile(R(0, -0.012f, 0.55f), D(-0.8f, 0.5f, 0.1f), 0.18f); // its stripping guide
        Tile(R(0, -0.006f, 1.24f), D(1, -0.6f, 0.15f), 0.1f);  // and a snake guide
        Hold(Tackle.Float);
        var spot = Shore() + new Vector3(4, 1.4f, 0);
        angler.PutOn(Food.Worm);
        var on = Of<Transform>(angler, "onHook");
        var rig = typeof(Angler).GetField("rigHook", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(angler) as Transform; // none before the float rig had a hook
        on.gameObject.SetActive(true);
        var look = new Vector3(0.3f, 0.2f, -1).normalized;
        if (rig) // as Angler.Show hangs it
        {
            rig.gameObject.SetActive(true);
            rig.SetPositionAndRotation(spot, Quaternion.LookRotation(Vector3.up, Vector3.Cross(Vector3.down, -look)));
        }
        on.SetPositionAndRotation(rig ? rig.TransformPoint(0, 0.0025f, -0.0125f) : spot, Quaternion.Euler(55, 30, 0));
        Tile(spot + Vector3.down * 0.01f, look, 0.13f);
        RenderTexture.active = null;
        File.WriteAllBytes($"{folder}/kit.jpg", sheet.EncodeToJPG(90));
        Debug.Log("KIT END");
    });

    /// The rods on the camp's rack: the whole rack, the fly rod's butt, a spinning rod's butt guide, a snake guide of the fly rod.
    public static void Rack() => Run("rack", 12, () =>
    {
        var rods = player.GetComponent<Rods>().resting;
        foreach (var r in rods) r.SetActive(true);
        cam.nearClipPlane = 0.01f;
        cam.fieldOfView = 30;
        const int w = 640, h = 480;
        var sheet = new Texture2D(w * 4, h, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = small;
        int k = 0;
        void Tile(Transform rod, Vector3 at, Vector3 from, float far)
        {
            var target = rod.TransformPoint(at);
            from = rod.TransformDirection(from).normalized;
            cam.transform.SetPositionAndRotation(target + from * far, Quaternion.LookRotation(-from, Vector3.up));
            BodyCheck.Render(cam, 3);
            RenderTexture.active = small;
            sheet.ReadPixels(new Rect(0, 0, w, h), k++ * w, 0);
        }
        Tile(rods[1].transform, new Vector3(0, 0, 0.9f), new Vector3(-1, 0.4f, 0.3f), 2.4f);
        Tile(rods[1].transform, new Vector3(0, -0.03f, 0.12f), new Vector3(-1, 0.6f, 0.1f), 0.45f);
        Tile(rods[2].transform, new Vector3(0, -0.01f, 0.484f), new Vector3(-1, -0.4f, 0.15f), 0.22f);
        Tile(rods[1].transform, new Vector3(0, -0.006f, 1.24f), new Vector3(-1, -0.4f, 0.15f), 0.12f);
        RenderTexture.active = null;
        File.WriteAllBytes($"{folder}/rack.jpg", sheet.EncodeToJPG(90));
        Debug.Log("RACK END");
    });

    /// Fishing from the boat up close, anchored by the shore at noon: the seated view, down into the hull, a rowlock, the bow with the rope,
    /// the anchor stone (water left out), the lure rod across the knees, jigging over the side, a fish over the gunwale.
    public static void BoatKit() => Run("boatkit", 12, () =>
    {
        var boat = Object.FindAnyObjectByType<global::Boat>();
        Call(boat, "Awake");
        var shore = Shore();
        var spot = shore + new Vector3(-25, 0, 0); spot.y = 0;
        boat.Lay(new Pose(spot, Quaternion.Euler(0, -90, 0)));
        const BindingFlags any = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        typeof(Rower).GetProperty("Under", any).SetValue(null, boat);
        var anchoring = player.GetComponent<Anchoring>();
        anchoring.Begin(camper);
        anchoring.Drop();
        for (int i = 0; i < 600; i++) { boat.Tick(1 / 60f); anchoring.Tick(1 / 60f, default); }
        var seat = boat.transform.TransformPoint((Vector3)typeof(Rower).GetField("Seat", any).GetValue(null));
        player.GetComponent<Walker>().Seated = true;
        player.transform.SetPositionAndRotation(seat + Vector3.down, boat.transform.rotation * Quaternion.Euler(0, 180, 0)); // facing the stern, as one rows
        Physics.SyncTransforms();
        angler.TakeUp(Tackle.Lure, true);
        for (int i = 0; i < 150; i++) Step();
        var (eye, look) = (cam.transform.position, cam.transform.rotation);
        cam.nearClipPlane = 0.01f;
        const int w = 640, h = 480;
        var sheet = new Texture2D(w * 4, h * 2, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = small;
        int k = 0;
        void Tile(Vector3 at, Quaternion turn, float lens)
        {
            cam.fieldOfView = lens;
            cam.transform.SetPositionAndRotation(at, turn);
            BodyCheck.Render(cam, 3);
            RenderTexture.active = small;
            sheet.ReadPixels(new Rect(0, 0, w, h), (k % 4) * w, (1 - k / 4) * h);
            k++;
        }
        void From(Vector3 at, Vector3 target, float lens) => Tile(at, Quaternion.LookRotation(target - at), lens);
        Tile(eye, look, 60);                                                                   // as seated
        Tile(eye, look * Quaternion.Euler(50, 0, 0), 60);                                      // down into the hull
        var pin = boat.transform.TransformPoint(HullSim.LockX, 0.42f, HullSim.LockZ);
        From(pin + boat.transform.TransformDirection(-0.35f, 0.3f, -0.3f), pin, 35);            // a rowlock and the oar in it
        var bow = boat.Sim.Bow + boat.Sim.Turn * Vector3.up * 0.4f;
        From(bow + boat.transform.TransformDirection(0.6f, 0.5f, -0.6f), bow + Vector3.down * 0.2f, 40); // the rope over the stem
        From(eye + Vector3.down * 0.2f + boat.transform.TransformDirection(0.25f, 0, 0), angler.Rod.TransformPoint(0, -0.05f, 0.25f), 45); // the rod in the hands
        var lure = Of<Transform>(angler, "lure");
        lure.gameObject.SetActive(true);
        var side = boat.transform.TransformPoint(0.9f, -0.25f, 0.1f);
        lure.SetPositionAndRotation(side, boat.transform.rotation);
        From(boat.transform.TransformPoint(0.55f, 0.75f, 0.1f), side, 45);                     // a lure jigged under the side
        var fish = Object.Instantiate(angler.fishes[1]);
        fish.gameObject.SetActive(true);
        var over = boat.transform.TransformPoint(0.75f, 0.55f, 0.2f);
        fish.transform.SetPositionAndRotation(over, boat.transform.rotation * Quaternion.Euler(0, 90, -20));
        From(eye, over, 45);                                                                   // a fish over the gunwale
        foreach (var water in Object.FindObjectsByType<UnityEngine.Rendering.HighDefinition.WaterSurface>()) water.enabled = false;
        var stone = boat.Sim.Anchor.Value;
        From(stone + new Vector3(0.5f, 0.45f, 0.5f), stone + Vector3.up * 0.1f, 40);           // the anchor stone on the bed, the water left out
        RenderTexture.active = null;
        File.WriteAllBytes($"{folder}/boat.jpg", sheet.EncodeToJPG(90));
        Debug.Log($"BOATKIT stone {Of<Transform>(anchoring, "weight")?.GetComponentInChildren<Renderer>()?.bounds.size}, depth {bow.y - stone.y:0.0}");
        Debug.Log("BOATKIT END");
    });

    /// The oars in the hands at noon, the anchor stone on the boards: from the eye, down at the grips, the blade wet out of the water, and the stone.
    public static void Oars() => Oars(false);
    /// The blade alone, wet and dry.
    public static void OarsDry() => Oars(true);
    static void Oars(bool dry) => Run("oars", 12, () =>
    {
        var boat = Object.FindAnyObjectByType<global::Boat>();
        var paint = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(BoatBuilder.Skins()("oar")); // the saved scene's oars may be older
        foreach (var r in boat.oars.SelectMany(o => o.GetComponentsInChildren<MeshRenderer>(true))) r.sharedMaterials = new[] { paint };
        Call(boat, "Awake");
        boat.Lay(new Pose(new Vector3(800, 0, 40), Quaternion.Euler(0, -90, 0)));
        const BindingFlags any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        typeof(Rower).GetProperty("Under", any).SetValue(null, boat);
        var rower = player.GetComponent<Rower>();
        if (!rower) rower = player.AddComponent<Rower>();
        rower.boat = boat;
        rower.Begin(camper);
        typeof(Rower).GetField("act", any).SetValue(rower, Enum.Parse(typeof(Rower).GetNestedType("Act", any), "Row"));
        typeof(Rower).GetField("yawWas", any).SetValue(rower, boat.Sim.Yaw);
        player.transform.rotation = Quaternion.Euler(0, -90, 0);
        boat.Stowed = 0;
        angler.enabled = false;
        Call(angler, "Stow", false);
        var anchoring = player.GetComponent<Anchoring>();
        anchoring.Begin(camper);
        Call(anchoring, "Show", false);
        float down = 14;
        void Pull()
        {
            const float dt = 1 / 60f;
            boat.Sim.Row(1, 1);
            boat.Tick(dt);
            cam.transform.localRotation = Quaternion.Euler(down, 0, 0);
            Call(rower, "Sit", dt);
            camper.Held[0] = camper.Held[1] = null;
            rower.Tick(dt, default);
            Call(camper, "Bend", dt);
            hands.Draw(dt);
            Call(anchoring, "Show", false);
        }
        cam.nearClipPlane = 0.02f;
        for (int i = 0; i < 150; i++) Pull();
        for (int i = 0; i < 200 && boat.Sim.Now != HullSim.Beat.Return; i++) Pull();
        for (int i = 0; i < 10; i++) Pull();
        if (!dry) Shot("rowing", 65, Pull, 6);
        void From(string name, Vector3 at, Vector3 to, float lens)
        {
            var held = cam.transform.Cast<Transform>().ToArray();
            foreach (var child in held) child.SetParent(null, true);
            cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(to - at));
            Shot(name, lens);
        }
        var eye = cam.transform.position;
        var oar = boat.oars[1];
        if (!dry) From("grip", eye, oar.TransformPoint(0, 0, -0.35f), 38);
        From("blade", eye, oar.TransformPoint(0, 0, 1.5f), 35);
        if (dry)
        {
            var wood = oar.GetComponentInChildren<MeshRenderer>().sharedMaterial;
            wood.SetFloat("_DetailAlbedoScale", 0); wood.SetFloat("_DetailSmoothnessScale", 0);
            From("blade-dry", eye, oar.TransformPoint(0, 0, 1.5f), 35);
            return;
        }
        var stone = Of<Transform>(anchoring, "weight").position;
        From("anchor", boat.transform.TransformPoint(-0.1f, 0.75f, 1.15f), stone + Vector3.up * 0.1f, 40);
        Debug.Log($"OARS wet {typeof(global::Boat).GetField("soaked", any).GetValue(boat)}, beat {boat.Sim.Now}, on the blade {string.Join(", ", boat.oars[1].GetComponentsInChildren<MeshRenderer>(true).Select(r => r.sharedMaterial.name + " " + r.sharedMaterial.GetFloat("_DetailAlbedoScale") + (r.HasPropertyBlock() ? " block" : "")))}");
        Debug.Log("OARS END");
    });

    /// Casting as it is seen, in strips from the eye: the lure cast, the fly's false casts and the line laid out, the float landing.
    public static void Casting() => Run("casting", 11, () =>
    {
        var shore = Shore();
        Stand(shore + new Vector3(1, 0, 0), shore + new Vector3(-12, 0.5f, 0));
        cam.transform.localRotation = Quaternion.Euler(4, 0, 0);
        int frame = 0;
        // Lure: held 0.6 s and let go.
        angler.TakeUp(Tackle.Lure, true);
        for (int i = 0; i < 120; i++) Step();
        angler.Hold = true;
        Strip("lure-eye", 8, 0.1f, () => { if (++frame == 36) angler.Hold = false; Step(); });
        for (int i = 0; i < 300; i++) Step();
        // Fly: back, forward, back, forward.
        angler.TakeUp(Tackle.Fly, true);
        for (int i = 0; i < 120; i++) Step();
        float clock = 0;
        Strip("fly-false-casts", 8, 0.2f, () => { clock += 1 / 60f; angler.Hold = clock % 1.6f < 0.8f; Step(); });
        // Then the last forward stroke let go, and the line laying out, from the eye.
        angler.Hold = true; for (int i = 0; i < 48; i++) Step();
        angler.Hold = false;
        Strip("fly-eye", 8, 0.15f, Step);
        // Float: held 0.5 s, let go, landing.
        angler.TakeUp(Tackle.Float, true);
        for (int i = 0; i < 120; i++) Step();
        angler.Hold = true; frame = 0;
        Strip("float-eye", 8, 0.15f, () => { if (++frame == 30) angler.Hold = false; Step(); });
        Debug.Log("CASTING END");
    });

    /// The rod under load, from the side: the spinning rod and the fly rod each at the pull of a 150 g fish, a 1 kg trout and a 9 kg taimen
    /// (as Angler turns tension into bend), then the line slack and tight from the eye. The bend is set, not fought: only the drawing is seen.
    public static void Bend() => Run("bend", 12, () =>
    {
        var shore = Shore();
        Stand(shore + new Vector3(1, 0, 0), shore + new Vector3(-12, 0.5f, 0));
        cam.transform.localRotation = Quaternion.Euler(4, 0, 0);
        var side = new GameObject("Side camera").AddComponent<Camera>();
        side.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
        (side.nearClipPlane, side.fieldOfView) = (0.05f, 50);
        const int w = 640, h = 480;
        var sheet = new Texture2D(w * 4, h * 2, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        int k = 0;
        void Tile(Camera c)
        {
            c.targetTexture = small;
            BodyCheck.Render(c, 3);
            RenderTexture.active = small;
            sheet.ReadPixels(new Rect(0, 0, w, h), (k % 4) * w, (1 - k / 4) * h);
            k++;
            c.targetTexture = null;
        }
        var any = BindingFlags.Instance | BindingFlags.NonPublic;
        void Load(float tension)
        {
            var toward = (angler.Sim.FloatPosition - angler.Rod.position).normalized + Vector3.down * 0.3f;
            typeof(Angler).GetField("bend", any).SetValue(angler, toward.normalized * Mathf.Min(tension, 18) * 0.1f);
            var line = typeof(FishingSim).GetField("line", any).GetValue(angler.Sim);
            line.GetType().GetField("Tension").SetValue(line, tension); // for the shiver near the breaking load
            typeof(Angler).GetField("tip", any).SetValue(angler, typeof(Angler).GetMethod("BuildRod", any).Invoke(angler, null));
        }
        foreach (var way in new[] { Tackle.Lure, Tackle.Fly })
        {
            angler.TakeUp(way, true);
            for (int i = 0; i < 150; i++) Step();
            if (way == Tackle.Lure) { angler.Hold = true; for (int i = 0; i < 30; i++) Step(); angler.Hold = false; for (int i = 0; i < 240; i++) Step(); }
            angler.enabled = false;
            var rod = angler.Rod;
            var mid = rod.TransformPoint(0, 0, 1.1f);
            var eyeAt = mid + rod.right * 1.9f + Vector3.down * 0.7f; // from below, against the sky
            side.transform.SetPositionAndRotation(eyeAt, Quaternion.LookRotation(mid + Vector3.up * 0.2f - eyeAt));
            foreach (float t in new[] { 1.5f, 6f, 19f }) { Load(t); Tile(side); }
            angler.enabled = true;
            if (way == Tackle.Lure)
            {
                // Slack: the line let run; tight: reeled against the float, from the eye.
                Load(0); Tile(cam);
                angler.Reel = true; for (int i = 0; i < 40; i++) Step(); angler.Reel = false;
                Load(6); Tile(cam);
            }
        }
        RenderTexture.active = null;
        File.WriteAllBytes($"{folder}/bend.jpg", sheet.EncodeToJPG(90));
        Object.DestroyImmediate(side.gameObject);
        Debug.Log("BEND END");
    });

    /// The float's glowing tip at night from the eye: at 8, 15 and 25 m with the lantern lit at the water's edge, and at 15 m in the dark, unlit;
    /// the top row under the moon (midnight), the bottom row after it has set (half past three). The float is set where a cast would put it.
    public static void NightKit() => Run("nightkit", 0, () =>
    {
        var shore = Shore();
        var lantern = player.GetComponent<global::Lantern>();
        lantern.Begin(camper);
        var edge = shore; while (Ground(edge) < 0) edge.x += 0.1f;
        Call(lantern, "Drop", new Pose(new Vector3(edge.x + 0.2f, Ground(edge + new Vector3(0.2f, 0, 0)), edge.z), Quaternion.identity));
        var stand = shore + new Vector3(2.2f, 0, 0);
        stand.y = Ground(stand);
        Stand(stand, shore + new Vector3(-10, 0, 0));
        angler.TakeUp(Tackle.Float, true);
        for (int i = 0; i < 120; i++) Step();
        angler.enabled = false;
        var bobber = Of<Transform>(angler, "bobber");
        var onWater = player.GetComponent<LampOnWater>();
        var eye = cam.transform.position;
        const int w = 640, h = 480;
        var sheet = new Texture2D(w * 4, h * 2, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = small;
        cam.fieldOfView = 40;
        int k = 0;
        foreach (double hour in new[] { 24.0, 27.5 })
        {
            Save.Clock = () => hour;
            Object.FindAnyObjectByType<Day>().Show(hour);
            foreach (var (far, lit) in new[] { (8f, true), (15f, true), (25f, true), (15f, false) })
            {
                Call(lantern, "Light", lit);
                Call(onWater, "Update");
                Call(angler, "Glow");
                var at = shore + new Vector3(-far + (stand.x - shore.x), 0, 0); at.y = 0;
                bobber.gameObject.SetActive(true);
                bobber.SetPositionAndRotation(at, Quaternion.identity);
                bobber.localScale = Vector3.one * Mathf.Max(1, Vector3.Distance(eye, at) / 3.5f); // as Angler.Show keeps it in the eye
                cam.transform.rotation = Quaternion.LookRotation(at + Vector3.up * 0.2f - cam.transform.position);
                BodyCheck.Render(cam, 4);
                RenderTexture.active = small;
                sheet.ReadPixels(new Rect(0, 0, w, h), (k % 4) * w, (1 - k / 4) * h);
                k++;
            }
        }
        RenderTexture.active = null;
        File.WriteAllBytes($"{folder}/night.jpg", sheet.EncodeToJPG(90));
        Debug.Log("NIGHTKIT END");
    });

    /// The ledger at night by the camp shore: the rod in its rest with the glowing bead, the rest and the bead up close, the knocks of a fish
    /// at the bait and the pull of the take from the eye, and the lead on the bed with the water left out.
    public static void Ledger() => Ledger(22);
    /// The same by day, when the rest and the rod can be seen.
    public static void LedgerDay() => Ledger(16);
    static void Ledger(double hour) => Run(hour > 21 ? "ledger" : "ledger-day", hour, () =>
    {
        Save.Clock = () => hour;
        var shore = Shore();
        Stand(shore + new Vector3(2, 0, 0), shore + new Vector3(-10, -0.5f, 0));
        cam.transform.localPosition = Vector3.up * 1.6f; // the eye at standing height: outside play Walker does not put it there
        angler.TakeUp(Tackle.Float, true);
        for (int i = 0; i < 90; i++) Step();
        typeof(Angler).GetProperty("Ledger").SetValue(angler, true);
        Call(angler, "NewRig");
        angler.Hold = true; for (int i = 0; i < 30; i++) Step();
        angler.Hold = false; for (int i = 0; i < 600; i++) Step();
        var sim = angler.Sim;
        Debug.Log($"LEDGER lead {sim.FloatPosition - shore}, ground {Ground(sim.FloatPosition) - shore.y:0.00}, line {sim.LineLength:0.0}, ledger {sim.Ledger}");
        const int w = 640, h = 480;
        var sheet = new Texture2D(w * 4, h * 2, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var side = new GameObject("Side camera").AddComponent<Camera>();
        side.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
        (side.nearClipPlane, side.fieldOfView) = (0.02f, 40);
        int k = 0;
        void Tile(Camera c)
        {
            c.targetTexture = small;
            BodyCheck.Render(c, 3);
            RenderTexture.active = small;
            sheet.ReadPixels(new Rect(0, 0, w, h), (k % 4) * w, (1 - k / 4) * h);
            k++;
            c.targetTexture = null;
        }
        void From(Vector3 at, Vector3 target) => side.transform.SetPositionAndRotation(at, Quaternion.LookRotation(target - at));
        var rest = Of<Transform>(angler, "rest"); var bead = Of<Transform>(angler, "bead");
        cam.fieldOfView = 60;
        Call(angler, "Lay");
        for (int i = 0; i < 60; i++) Step();
        Debug.Log($"LEDGER laid {angler.Laid}, butt {angler.Rod.position - shore}, rest {rest.position - shore} scale {rest.localScale.y:0.00}, tip {bead.position - shore}");
        cam.transform.localRotation = Quaternion.Euler(50, 0, 0);
        Step(); // the rod is a child of the eye: posed again after the eye turns
        Debug.Log($"LEDGER in view: rest {cam.WorldToViewportPoint(rest.position)}, butt {cam.WorldToViewportPoint(angler.Rod.position)}, rod active {angler.Rod.gameObject.activeInHierarchy}, blank {angler.Rod.GetComponentInChildren<MeshRenderer>().enabled}, eye {cam.transform.position - shore}");
        Tile(cam);                                                                                       // laid down, from where it was put down
        var behind = player.transform.position - player.transform.forward * 1.2f; behind.y = Ground(behind);
        player.transform.position = behind; Physics.SyncTransforms();
        cam.transform.localRotation = Quaternion.Euler(12, 0, 0);
        for (int i = 0; i < 5; i++) Step();
        cam.transform.LookAt(Of<Transform>(angler, "bead").position);
        Step();
        Tile(cam);                                                                                       // a step back: the bead watched
        From(rest.position + angler.Rod.right * 0.8f + Vector3.up * 0.25f, rest.position + Vector3.up * 0.05f); Tile(side); // the rest and the butt
        From(bead.position + angler.Rod.right * 0.3f, bead.position); Tile(side);                       // the bead at the tip
        var lead = Of<Transform>(angler, "sinker");
        sim.SendFish(sim.HookPosition + new Vector3(1.5f, 0.3f, 0.5f), 1.2f, 6, Nature.Plain);
        for (int i = 0; i < 600 && sim.Fish != FishState.Nibbling; i++) Step();
        for (int n = 0; n < 2; n++) { for (int i = 0; i < 9; i++) Step(); Tile(cam); }                     // knocks at the tip in the rest
        for (int i = 0; i < 900 && sim.Fish != FishState.Taking; i++) Step();
        for (int i = 0; i < 20; i++) Step();
        Tile(cam);                                                                                       // the take
        angler.Hold = true; Step(); angler.Hold = false;                                                   // the strike takes it up
        for (int i = 0; i < 30; i++) Step();
        Debug.Log($"LEDGER struck: laid {angler.Laid}, fish {sim.Fish}");
        cam.transform.localRotation = Quaternion.Euler(4, 0, 0);
        Tile(cam);
        RenderTexture.active = null;
        File.WriteAllBytes($"{folder}/ledger.jpg", sheet.EncodeToJPG(90));
        Object.DestroyImmediate(side.gameObject);
        Debug.Log("LEDGER END");
    });

    /// Tying a fly by the camp fire: the feather and the deer hair as they are found, the winding, the shades and sizes chosen, the fly tied on.
    public static void Tie() => Run("tie", 12, () =>
    {
        var fire = camper.fire.transform.position;
        var stand = fire + new Vector3(1.5f, 0, 0); stand.y = Ground(stand);
        Stand(stand, fire + Vector3.up * 0.5f);
        cam.transform.localPosition = Vector3.up * 1.6f;
        angler.TakeUp(Tackle.Fly, true);
        for (int i = 0; i < 30; i++) Step();
        angler.enabled = false;
        Call(angler, "Stow", false);
        var pouch = player.GetComponent<Pouch>();
        var tying = player.GetComponent<global::Tying>();
        Call(tying, "Awake"); // not woken outside play
        Call(player.GetComponent<global::Baiting>(), "Awake");
        Debug.Log($"TIE here {tying.Here}, shapes {pouch.shapes.Length}");
        const int w = 640, h = 480;
        var sheet = new Texture2D(w * 4, h * 2, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        int k = 0;
        void Tile() { cam.targetTexture = small; cam.fieldOfView = 34; BodyCheck.Render(cam, 3); RenderTexture.active = small; sheet.ReadPixels(new Rect(0, 0, w, h), (k % 4) * w, (1 - k / 4) * h); k++; cam.targetTexture = null; }
        // As found: on the shore and in the needles.
        var keep = cam.transform.rotation;
        foreach (var food in new[] { Food.Feather, Food.Hair })
        {
            var at = stand + new Vector3(-0.4f, 0, food == Food.Feather ? 0.25f : -0.25f); at.y = Ground(at) + 0.002f;
            Object.Instantiate(pouch.shapes[(int)food], at, Quaternion.Euler(0, 30, 0)).transform.localScale = Vector3.one * 1.3f;
            cam.transform.rotation = Quaternion.LookRotation(at - cam.transform.position);
            cam.fieldOfView = 12;
            cam.targetTexture = small; BodyCheck.Render(cam, 3); RenderTexture.active = small; sheet.ReadPixels(new Rect(0, 0, w, h), (k % 4) * w, (1 - k / 4) * h); k++; cam.targetTexture = null;
        }
        cam.transform.rotation = keep;
        cam.transform.localRotation = Quaternion.Euler(18, 0, 0);
        tying.Begin();
        float t = 0;
        void Run(float until, float push = 0, bool hold = false)
        {
            for (; t < until; t += 1 / 60f) { camper.Held[0] = camper.Held[1] = null; tying.Tick(1 / 60f, new Chore.Press { push = push, hold = hold }); push = 0; hold = false; hands.Draw(1 / 60f); }
        }
        Run(0.6f); Tile();                       // the brown, half wound
        Run(1.4f, -1); Tile();                   // black
        Run(2.0f, 0, true); Tile();              // black and large
        Run(2.9f, 1); Run(3.0f, 1); Run(3.1f, 0, true); Tile(); // pale and small, wound
        Run(3.25f, 0, true); Run(3.4f, 0, true); Tile(); // pale and large: a mayfly
        var look = Of<Transform>(tying, "look");
        Debug.Log($"TIE look {cam.transform.InverseTransformPoint(look.position)} scale {look.lossyScale.x:0.00} renderers {look.GetComponentsInChildren<Renderer>().Length}");
        Debug.Log($"TIE offer: {tying.Offer(null)}");
        tying.Use(null);
        Debug.Log($"TIE tied: {angler.FlyName}, pattern {angler.Pattern}, tied {angler.Tied.Count}, dressed {angler.Dressed.shade} {angler.Dressed.size}");
        // Two more, and the pouch opened on the cloth with them lying among the rest.
        angler.Keep(new Dressing(0, 0.7f)); angler.Keep(new Dressing(0.35f, 1));
        pouch.Put(Food.Worm); pouch.Put(Food.Berries);
        typeof(Pouch).GetField("open", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(pouch, true);
        pouch.cloth.gameObject.SetActive(true);
        pouch.cloth.SetPositionAndRotation(cam.transform.TransformPoint(0, -0.12f, 0.42f), Quaternion.Euler(0, cam.transform.eulerAngles.y, 0) * Quaternion.Euler(-28, 0, 0));
        Call(pouch, "Lay");
        cam.transform.LookAt(pouch.cloth.position);
        Tile();
        Debug.Log($"TIE pouch offer at the last: {string.Join(" / ", Enumerable.Range(0, 5).Select(i => { typeof(Pouch).GetField("chosen", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(pouch, i); return pouch.Offer(null); }))}");
        RenderTexture.active = null;
        File.WriteAllBytes($"{folder}/tie.jpg", sheet.EncodeToJPG(90));
        Debug.Log("TIE END");
    });

    /// The nymph by day in the brook: drifting under its indicator, then a trout taking it and the indicator stopping, dipping and drawn off.
    public static void Nymph() => Run("nymph", 13, () =>
    {
        Save.Clock = () => 13;
        var node = global::Brook.Down.Where(n => n.half > 1.2f && n.speed < 1.4f).OrderByDescending(n => n.deep).First(); // the deepest run
        var bank = new Vector2(-node.along.y, node.along.x) * (node.half + 0.5f);
        var stand = node.at + node.along * 11 + bank * 0.9f; // up the run on its bank, casting down along it
        var aim = node.at; // into the middle of the run, where it is deep
        Debug.Log($"NYMPH pool {node.deep:0.0} m deep, {node.speed:0.0} m/s");
        angler.TakeUp(Tackle.Fly, true);
        typeof(Angler).GetProperty("Nymph").SetValue(angler, true);
        Call(angler, "LookNymph");
        Cast(new Vector3(stand.x, 0, stand.y), new Vector3(aim.x, node.level + 1.5f, aim.y), "nymph-drift", new[] { 1.5f, 3.5f });
        var line = Of<FlyLine>(angler, "cast");
        Debug.Log($"NYMPH fly {line.Fly.y - node.level:0.00} under the surface, indicator piece {line.Indicator} at {line.Points[Mathf.Max(0, line.Indicator)].y - node.level:0.00}");
        Call(angler, "Come", line.Fly);
        Debug.Log($"NYMPH comer {Of<Species>(angler, "comer")?.name ?? "none"}");
        Debug.Log($"NYMPH come found a place: {Of<Chase>(angler, "chase") != null}");
        var chase = Of<Chase>(angler, "chase");
        for (int i = 0; i < 600 && chase != null && chase.State != ChaseState.Taken; i++) { Step(); chase = Of<Chase>(angler, "chase"); }
        Debug.Log($"NYMPH chase {(chase == null ? "none" : chase.State.ToString())}");
        var mark = Of<Transform>(angler, "indicator");
        Debug.Log($"NYMPH indicator shown {mark.gameObject.activeInHierarchy}, on screen {cam.WorldToViewportPoint(mark.position)}, scale {mark.localScale.x:0.0}, renderers {mark.GetComponentsInChildren<Renderer>().Length}");
        float y0 = mark.position.y;
        Strip("nymph-take", 4, 0.2f, () => { Step(); Debug.Log($"NYMPH indicator {mark.position.y - y0:0.000} m, {mark.position - line.Points[line.Indicator]}"); }, 40);
        angler.enabled = false;
        var close = mark.position + new Vector3(node.along.x, 0, node.along.y) * 1.2f + Vector3.up * 0.35f;
        cam.transform.SetPositionAndRotation(close, Quaternion.LookRotation(mark.position - close));
        Shot("indicator-close", 35);
        Debug.Log("NYMPH END");
    });

    /// The landing net: a tired trout of 1.6 kg at the bank, the net sunk before the angler, the rod held up to lead the fish over it, the fish in.
    public static void Net() => Net(false);
    /// The same with the rod hand out to the right and low, as tried on 2026-12-29 (Angler.NetHandOut, NetHandLow).
    public static void NetOldHand() { var was = (Angler.NetHandOut, Angler.NetHandLow); (Angler.NetHandOut, Angler.NetHandLow) = (0.44f, -0.34f); Net(false); (Angler.NetHandOut, Angler.NetHandLow) = was; }
    /// The same from a bank about half a metre over the water: the angler bends to put the net in.
    public static void NetBank() => Net(true);
    /// Only the net waiting under the ripples: six frames 0.1 s apart, cut out at full size, to see whether its mesh flickers; below, the same without the water's straight look (_NetAt).
    public static void NetFlicker() { flicker = true; Net(false); }
    static bool flicker;
    static void Net(bool bank) => Run(bank ? "net-bank" : flicker ? "net-flicker" : "net", 11, () =>
    {
        UnityEngine.Random.InitState(1);
        var shore = Shore();
        Stand(shore + new Vector3(bank ? 0.3f : -0.2f, 0, 0), shore + new Vector3(-10, -0.8f, 0));
        // On a boulder half a metre high at the edge, as in the build (the terrain does not know the rock): the feet raised.
        if (bank) { player.transform.position += Vector3.up * 0.5f; Physics.SyncTransforms(); Debug.Log($"NET bank: feet {player.transform.position.y:0.00} m over the water"); }
        cam.transform.localPosition = Vector3.up * 1.6f;
        angler.TakeUp(Tackle.Float, true);
        for (int i = 0; i < 90; i++) Step();
        angler.Hold = true; for (int i = 0; i < 20; i++) Step();
        angler.Hold = false; for (int i = 0; i < 240; i++) Step();
        var sim = angler.Sim;
        Call(angler, "Be", Species.Of("무지개송어"), 2.4f);
        bool on = sim.Hook(sim.FloatPosition + Vector3.down * 0.5f, 2.4f, 36, Species.Of("무지개송어").nature);
        var tired = typeof(FishingSim).GetProperty("Stamina");
        var grip = cam.transform.TransformPoint(new Vector3(-0.28f, -0.42f, 0.3f));
        Debug.Log($"NET kg {angler.Kilograms:0.00}, grip over water {grip.y - (-0.0f):0.00} (shore {shore.y:0.00}), hoop {Call2(angler, "NetHoop")}");
        typeof(Angler).GetField("netDown", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(angler, true); // F: sunk early, or the tired fish comes out at the tip
        for (int i = 0; i < 60 * 40 && Flat(sim.FishPosition - player.transform.position) > 4; i++) { tired.SetValue(sim, 0.05f); angler.Reel = sim.Tension < 6; Step(); }
        angler.Reel = false;
        Debug.Log($"NET hooked {on}, fish {sim.Fish} at {Flat(sim.FishPosition - player.transform.position):0.0} m, net only {sim.NetOnly}");
        int k = 0;
        if (flicker)
        {
            const int w = 640, h = 540;
            var sheet = new Texture2D(w * 3, h * 4, TextureFormat.RGB24, false);
            cam.transform.LookAt(Of<Transform>(angler, "net").position);
            cam.targetTexture = rt; cam.fieldOfView = 60;
            var (still, turned) = (cam.transform.position, cam.transform.rotation);
            for (; k < 12; k++)
            {
                // The eye held still, or without play the smoothing over time smears what is seen; first a third of a second for it to settle.
                for (int i = k % 6 == 0 ? -20 : 0; i < 6; i++) { Step(); cam.transform.SetPositionAndRotation(still, turned); if (k > 5) Shader.SetGlobalVector("_NetAt", Vector4.zero); BodyCheck.Render(cam, 1); }
                RenderTexture.active = rt;
                sheet.ReadPixels(new Rect((rt.width - w) / 2, (rt.height - h) / 2, w, h), k % 3 * w, (3 - k / 3) * h);
            }
            RenderTexture.active = null;
            File.WriteAllBytes($"{folder}/net-flicker.jpg", sheet.EncodeToJPG(92));
            return;
        }
        int hidden = 0, looked = 0;
        Strip("net", 8, 0.4f, () =>
        {
            k++;
            // Float or fish within a hand's breadth of the rod hand in the picture: behind it, to the eye.
            Vector2 V(Vector3 w) => cam.WorldToViewportPoint(w);
            var hand = V(angler.Rod.position);
            looked++; if ((V(sim.FloatPosition) - hand).magnitude < 0.09f || (V(sim.FishPosition) - hand).magnitude < 0.09f) hidden++;
            tired.SetValue(sim, 0.05f);
            cam.transform.localRotation = Quaternion.Euler(Mathf.MoveTowards(cam.transform.localEulerAngles.x > 180 ? cam.transform.localEulerAngles.x - 360 : cam.transform.localEulerAngles.x, 38, 0.3f), 0, 0); // looking down at the net
            if (k > 60) angler.Reel = true;
            Step();
            if (k % 24 == 0) Debug.Log($"NET {k}: fish {sim.Fish}, from net {(sim.Net is { } n ? Flat(sim.FishPosition - n) : -1):0.00}, tip {Flat(angler.Rod.TransformPoint(0, 0, 2.7f) - player.transform.position):0.0}, hand on it {angler.OnNet}, hoop {Of<Transform>(angler, "net").position - player.transform.position} seen {cam.WorldToViewportPoint(Of<Transform>(angler, "net").position)}, fish {sim.FishPosition - player.transform.position}, line {sim.LineLength:0.00}, tension {sim.Tension:0.0}, bottom {sim.Bottom:0.00}");
        });
        Debug.Log($"NET hidden: float or fish behind the rod hand in {hidden} of {looked} frames ({hidden / 60f:0.0} s)");
        for (int i = 0; i < 60 * 20 && sim.Fish == FishState.Hooked && (sim.Net is not { } m || Flat(sim.FishPosition - m) > 0.6f); i++) { tired.SetValue(sim, 0.05f); angler.Reel = true; Step(); }
        // From the side, low over the water: the hoop at the top of the water, the bag under it and the fish coming in.
        var side = new GameObject("Side camera").AddComponent<Camera>();
        side.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
        (side.nearClipPlane, side.fieldOfView) = (0.02f, 50);
        var hoopAt = Of<Transform>(angler, "net").position;
        side.transform.position = hoopAt + player.transform.right * 1.8f + Vector3.up * 0.6f;
        side.transform.LookAt(hoopAt + Vector3.down * 0.1f);
        var keep = cam; cam = side; Shot("net-side", 50); cam = keep;
        Object.DestroyImmediate(side.gameObject);
        for (int i = 0; i < 60 * 20 && sim.Fish == FishState.Hooked; i++) { tired.SetValue(sim, 0.05f); angler.Reel = true; Step(); }
        Debug.Log($"NET end: fish {sim.Fish}, hand on it {angler.OnNet}");
        cam.transform.localRotation = Quaternion.Euler(20, 0, 0);
        k = 0;
        // Full size as well: going up, and held before the belt with the fish in it.
        for (int i = 0; i < 45; i++) Step();
        cam.transform.localRotation = Quaternion.Euler(38, 0, 0);
        Shot("netted-up", 60, Step, 8);
        for (int i = 0; i < 40; i++) Step();
        Shot("netted-held", 60, Step, 8);
        cam.transform.localRotation = Quaternion.Euler(20, 0, 0);
        Strip("netted", 8, 0.25f, Step);
        Debug.Log("NET END");
    });

    static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    static object Call2(object on, string what) => on.GetType().GetMethod(what, BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(on, null);

    /// The net does not go into stones: on three rocky shores, every 5 degrees, where it went by the terrain alone and where it goes. Logs NET STONES OK or NET STONES WRONG.
    public static void NetStones() => Run("net-stones", 11, () =>
    {
        const float Pole = 1.699f; // as in the unit test
        bool Down(Vector3 p, out RaycastHit hit) => Physics.Raycast(p + Vector3.up * 3, Vector3.down, out hit, 6, ~(1 << global::Bather.Water), QueryTriggerInteraction.Ignore);
        // Closer than the game looks: 25 places over the hoop, and a stone that comes within 5 cm of the top of the water.
        bool InStone(Vector3 hoop)
        {
            for (int i = 0; i < 25; i++)
                if (Down(hoop + Quaternion.Euler(0, i * 30, 0) * Vector3.forward * (i == 24 ? 0 : i < 12 ? 0.25f : 0.13f), out var hit) && hit.collider is not (TerrainCollider or CharacterController) && hit.point.y > -0.05f) return true;
            return false;
        }
        var net = (Func<Vector3?>)Delegate.CreateDelegate(typeof(Func<Vector3?>), angler, typeof(Angler).GetMethod("NetHoop", BindingFlags.Instance | BindingFlags.NonPublic));
        void Sunk(bool down) => typeof(Angler).GetField("netDown", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(angler, down);
        void Face(Vector3 foot, float yaw) { player.transform.SetPositionAndRotation(foot, Quaternion.Euler(0, yaw, 0)); cam.transform.localRotation = Quaternion.Euler(30, 0, 0); }
        cam.transform.localPosition = Vector3.up * 1.65f;
        Face(new Vector3(993.14f, 0.37f, 99.06f), 0);
        angler.TakeUp(Tackle.Float, true);
        for (int i = 0; i < 60; i++) Step();
        float level = Of<float>(angler, "waterAt");
        Vector3? Before(Vector3 foot, float yaw)
        {
            var turn = Quaternion.Euler(0, yaw, 0);
            return NetReach.Hoop(foot + Vector3.up * 1.65f + turn * NetReach.Hand, level + 0.015f, turn * Quaternion.Euler(0, NetReach.Aside, 0) * Vector3.forward, Pole, out _) is { } at && Ground(at) < level - 0.22f ? at : null;
        }
        // The stand of the net play, and the next two stones by the lake, 40 m and more away, where the net went into one.
        var stands = new System.Collections.Generic.List<Vector3> { new(993.14f, 0.37f, 99.06f) };
        for (float d = 40; d < 900 && stands.Count < 3; d += 0.5f)
            for (int a = 0; a < 360 && stands.Count < 3; a += 2)
            {
                var p = stands[0] + Quaternion.Euler(0, a, 0) * Vector3.forward * d;
                if (Mathf.Abs(Ground(p)) > 3 || !Down(p, out var top) || top.collider is TerrainCollider || !top.collider.name.StartsWith("rock") || top.point.y is < 0 or > 0.8f || top.normal.y < 0.7f || stands.Any(s => Flat(s - p) < 40)) continue;
                if (Enumerable.Range(0, 24).Count(i => Before(top.point, i * 15) is { } h && InStone(h)) >= 3) stands.Add(top.point);
            }
        int wrong = stands.Count < 3 ? 1 : 0;
        Face(stands[0], 345); // a fish on that can be netted, and not ticked from here: only the net moves
        Call(angler, "Be", Species.Of("무지개송어"), 1.5f);
        angler.Sim.Hook(stands[0] + new Vector3(-0.26f, -0.2f, 0.97f) * 5, 1.5f, 24, Species.Of("무지개송어").nature);
        foreach (var foot in stands)
        {
            int inBefore = 0, inAfter = 0, noBefore = 0, noAfter = 0, aside = 0, only = 0, lost = 0;
            for (int yaw = 0; yaw < 360; yaw += 5)
            {
                Face(foot, yaw); Sunk(false);
                var (was, now) = (Before(foot, yaw), net());
                if (was == null) noBefore++; else if (InStone(was.Value)) inBefore++;
                if (now == null) noAfter++; else if (InStone(now.Value)) { inAfter++; Debug.Log($"NET STONES in a stone still: {foot} yaw {yaw}, {angler.NetWhy}"); }
                if (now != null && Of<float>(angler, "netAside") != 0) aside++;
                if (now != null && was == null) only++;
                if (now == null && was is { } h && !InStone(h)) lost++;
            }
            // Turned slowly once round with the net in the water, 15 degrees a second: how often it goes to another side, and how far the hoop is seen to go in one frame.
            int moves = 0, gone = 0; float side = 0, step = 0; bool had = false; string where = "";
            Sunk(false); Face(foot, 0); for (int i = 0; i < 60; i++) Call(angler, "Netting", 1 / 60f);
            var hoop = Of<Transform>(angler, "net"); var last = hoop.position;
            for (int i = 0; i < 24 * 60; i++)
            {
                Face(foot, i / 4f);
                if (!hoop.gameObject.activeSelf) Sunk(net() != null);
                bool seen = Of<float>(angler, "netBlend") >= 1; // not while it is fetched or put away
                Call(angler, "Netting", 1 / 60f);
                bool has = Of<bool>(angler, "netDown"); float to = Of<float>(angler, "netAside");
                if (has && had && to != side) moves++;
                if (had && !has) gone++;
                if (seen && has && Vector3.Distance(hoop.position, last) is var d && d > step) (step, where) = (d, $"yaw {i / 4f}");
                (side, had, last) = (to, has, hoop.position);
            }
            wrong += inAfter;
            if (step > 0.1f) wrong++; // it leapt 30 cm to the other side of a stone at once
            Debug.Log($"NET STONES at {foot}, of 72: in stone {inBefore} -> {inAfter}, refused {noBefore} -> {noAfter}, put aside {aside}, newly possible {only}, clear by the closer look but refused {lost}; turned once round with it sunk: other side {moves} times, taken out {gone} times, furthest in one frame {step * 100:0.0} cm ({where})");
        }
        Face(stands[0], 0);
        net();
        long had_ = GC.GetAllocatedBytesForCurrentThread(); var watch = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 10000; i++) net();
        Debug.Log($"NET STONES asked: {(GC.GetAllocatedBytesForCurrentThread() - had_) / 10000f:0.0} bytes, {watch.Elapsed.TotalMilliseconds / 10:0.0} microseconds each");
        Debug.Log(wrong == 0 ? "NET STONES OK" : $"NET STONES WRONG {wrong}");
    });

    /// A fish netted while the hoop goes over to another side, and one kept at any moment of being lifted: it is not lost, does not leap and
    /// comes out of the bag over the rim. Logs NET LIFT OK or NET LIFT WRONG.
    public static void NetLift() => Run("net-lift", 11, () =>
    {
        int wrong = 0;
        foreach (var w in Object.FindObjectsByType<UnityEngine.Rendering.HighDefinition.WaterSurface>(FindObjectsSortMode.None)) if (w != angler.water && w != angler.pond) Object.DestroyImmediate(w); // the tarn's, never set up here: HDRP throws on it
        void Must(bool so, string what) { if (!so) wrong++; Debug.Log($"{(so ? "ok   " : "WRONG")} {what}"); }
        void Set(string field, object to) => typeof(Angler).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(angler, to);
        var tired = typeof(FishingSim).GetProperty("Stamina");
        var foot = Shore() + new Vector3(-0.2f, 0, 0); var way = Vector3.left; // open water on both sides, as in Net
        cam.transform.localPosition = Vector3.up * 1.65f;
        // On, tired, the net sunk and the fish led to within `near` of the hoop.
        void Lead(string kind, float kg, float side, float near)
        {
            Stand(foot, foot + way * 10 + Vector3.down * 0.8f);
            angler.Hold = angler.Reel = false;
            cam.transform.localRotation = Quaternion.Euler(38, 0, 0); // looking down at the net
            angler.TakeUp(Tackle.Float, true);
            for (int i = 0; i < 90; i++) Step();
            Call(angler, "Be", Species.Of(kind), kg);
            angler.Sim.Hook(foot + way * 5 + Vector3.down * 0.6f, kg, 24, Species.Of(kind).nature);
            Set("netDown", true); Set("netAside", side);
            for (int i = 0; i < 60 * 30 && angler.Sim.Fish == FishState.Hooked && !(angler.Sim.Net is { } n && Flat(n - angler.Sim.FishPosition) < near); i++) { tired.SetValue(angler.Sim, 0.05f); angler.Reel = true; Step(); }
        }
        Vector3 Middle() => angler.Caught.TransformPoint(0, 0, -0.5f * Of<Fish>(angler, "fish").Length);

        foreach (var (from, to) in new[] { (0f, 0f), (0f, 10f), (10f, 0f), (20f, -20f), (-20f, 20f) })
            foreach (float near in new[] { 0.9f, 0.6f, 0.45f, 0.33f })
            {
                Lead("무지개송어", 1.6f, from, near);
                Set("netAside", to);
                var at = Middle(); var hoop = Of<Transform>(angler, "net").position;
                float leap = 0, landed = -1, moved = 0, atLanding = 0; string when = "";
                bool lost = false;
                for (int i = 0; i < 60 * 15 && (landed < 0 || i / 60f < landed + 1); i++)
                {
                    if (angler.Sim.Fish == FishState.Hooked) tired.SetValue(angler.Sim, 0.05f);
                    Step();
                    if (landed < 0 && angler.Sim.Fish == FishState.Landed) { landed = i / 60f; atLanding = Vector3.Distance(Middle(), at); }
                    lost |= angler.Sim.Fish is not (FishState.Hooked or FishState.Landed);
                    if (Vector3.Distance(Middle(), at) is var d && d > leap) (leap, when) = (d, $"{i / 60f - landed:0.00} s after landing");
                    moved = Mathf.Max(moved, Vector3.Distance(Of<Transform>(angler, "net").position, hoop));
                    (at, hoop) = (Middle(), Of<Transform>(angler, "net").position);
                }
                Must(!lost && landed >= 0 && leap < 0.1f, $"aside {from:0} -> {to:0} at {near:0.00} m: {(lost ? "LOST" : "landed")} after {landed:0.00} s, fish {leap * 100:0.0} cm in one frame at most ({when}), {atLanding * 100:0.0} cm on landing, net {moved * 100:0.0} cm, aside now {Of<float>(angler, "netAside"):0}");
            }

        foreach (var (kind, kg) in new[] { ("무지개송어", 1.2f), ("무지개송어", 2.4f), ("뱀장어", 1.2f) })
        {
            int plain = 0; // not kept at all: the bag springs up past the last of it as it is empty
            foreach (float after in new[] { -1f, 0.05f, 0.2f, 0.4f, 0.6f, 0.7f, 0.8f, 0.9f, 1.1f, 1.3f, 1.6f })
            {
                Lead(kind, kg, 0, 0);
                if (!angler.Holding) { Must(false, $"{kind} {kg}: not landed, {angler.Sim.Fish}"); continue; }
                angler.Reel = false;
                var net = Of<Transform>(angler, "net"); var bag = Of<Transform>(angler, "netBag");
                // Every joint of its spine: how many leave the bag through the mesh, more than 3 cm under the rim, and how deep.
                var spine = angler.Caught.GetComponentInChildren<SkinnedMeshRenderer>().bones;
                var inside = new bool[spine.Length];
                int into = 0, through = 0; float deepest = 0, first = -1, kept = -1, leap = 0; var at = Middle();
                void Frame(int i)
                {
                    angler.Hold = after >= 0 && i / 60f >= after && i / 60f < after + 0.1f;
                    Step();
                    if (kept < 0 && angler.Keeping) kept = i / 60f;
                    if (!angler.Caught.gameObject.activeSelf) return;
                    leap = Mathf.Max(leap, Vector3.Distance(Middle(), at)); at = Middle();
                    if (!net.gameObject.activeSelf) return;
                    for (int k = 0; k < spine.Length; k++)
                    {
                        var p = bag.InverseTransformPoint(spine[k].position);
                        bool now = p.y < 0 && new Vector2(p.x, p.z).sqrMagnitude / (0.25f * 0.25f) + p.y * p.y / (0.43f * 0.43f) < 1;
                        if (inside[k] != now && p.y < -0.03f && i < 0.35f * 60) into++;
                        else if (inside[k] && !now && p.y < -0.03f) { through++; deepest = Mathf.Min(deepest, p.y); if (first < 0) first = i / 60f; }
                        inside[k] = now;
                    }
                }
                int f = 0;
                if (after == 0.2f && kg != 1.2f || after == 0.4f && kg == 1.2f) Strip($"lift-{(kind == "뱀장어" ? "eel" : "trout")}-{kg}-{after}", 8, 0.067f, () => Frame(++f), 75);
                while (f < 60 * 3) Frame(++f);
                if (after < 0) plain = through;
                Must((after < 0 || kept >= 0) && through <= plain + 1 && leap < 0.12f, $"{kind} {kg} kg, pressed at {after:0.00} s, kept at {kept:0.00} s: in the first 0.35 s {into} times in or out through the mesh, then out {through} joints of {spine.Length}, {-deepest * 100:0} cm under the rim, first at {first:0.00} s, {leap * 100:0.0} cm in one frame at most");
            }
        }
        Debug.Log(wrong == 0 ? "NET LIFT OK" : $"NET LIFT WRONG {wrong}");
    });


    /// A mended line is seen to roll over instead of leaping there in one frame. Logs MEND ROLL OK or MEND ROLL WRONG.
    public static void MendRoll() => Run("mend-roll", 11, () =>
    {
        foreach (var w in Object.FindObjectsByType<UnityEngine.Rendering.HighDefinition.WaterSurface>(FindObjectsSortMode.None)) if (w != angler.water && w != angler.pond) Object.DestroyImmediate(w); // the tarn's, never set up here
        var inside = BindingFlags.Instance | BindingFlags.NonPublic;
        var line = Of<FlyLine>(angler, "cast"); var drawn = Of<Vector3[]>(angler, "drawn"); var was = new Vector3[drawn.Length];
        // Accepted there by MendStands.
        var stand = new Vector3(1017.99f + Land.Stream.x, 0, -801.52f + Land.Stream.y); var way = new Vector3(-0.326f, 0, -0.945f);
        int wrong = 0, mended = 0;
        for (int seed = 7; seed < 27; seed++)
        {
            UnityEngine.Random.InitState(seed);
            angler.TakeUp(Tackle.Fly, true);
            var to = stand + way * 11; to.y = global::Brook.Level(to) + 0.6f;
            Stand(stand, to);
            for (int i = 0; i < 90; i++) Step();
            for (int stroke = 0; stroke < 4; stroke++) { angler.Hold = stroke % 2 == 0; for (float t = 0; t < 0.45f || t < 1.7f && line.Straight < 0.8f; t += 1 / 60f) Step(); }
            float wet = 0;
            void Still() { typeof(Angler).GetField("patience", inside).SetValue(angler, 99f); Step(); }
            for (int f = 0; f < 420 && wet < 1.2f; f++) { Still(); wet = line.Wet && !line.Casting ? wet + 1 / 60f : 0; }
            typeof(Angler).GetField("mended", inside).SetValue(angler, -9f);
            Call(angler, "Mend");
            if (line.MendRefused != 0) continue;
            mended++;
            // Drawn, and the line itself, which goes over at once.
            float step = 0, own = 0; string when = ""; var points = new Vector3[was.Length];
            int k = 0;
            void Frame()
            {
                drawn.CopyTo(was, 0); line.Points.CopyTo(points, 0); int n = line.Count; Still();
                for (int i = 0; i < Mathf.Min(n, line.Count) - 1; i++)
                {
                    float d = Vector3.Distance(was[i], drawn[i]), by = Vector3.Distance(points[i], line.Points[i]);
                    if (k > 0) d -= by; // near the rod it may spring for some frames more, which is its own movement
                    if (d > step) (step, when) = (d, $"frame {k}, point {i} of {line.Count}");
                    own = Mathf.Max(own, by);
                }
                k++;
            }
            if (mended == 1) Strip("roll", 8, 0.067f, Frame, 45);
            while (k < 60) Frame();
            float far = Of<Vector3[]>(angler, "rolled").Max(r => r.magnitude);
            if (step > 0.16f) wrong++;
            Debug.Log($"MEND ROLL seed {seed}: line {line.Length:0.0} m, laid over {far:0.00} m; in one frame at most {own * 100:0.0} cm the line, {step * 100:0.0} cm drawn beyond that ({when})");
        }
        Debug.Log($"MEND ROLL {(wrong == 0 && mended > 0 ? "OK" : "WRONG")}: {mended} mends");
    });


    /// Tools/unity.sh TackleCheck.Frames "FRAMES DONE": the same hands with the same dice at 30, 60 and 120 frames a second: the rod's bend while the
    /// view turns and at a cast, how far a cast goes for the same hold, and the seconds to the bite and how long it lasts, for every rod.
    public static void Frames() => Run("frames", 18.3, () =>
    {
        foreach (var w in Object.FindObjectsByType<UnityEngine.Rendering.HighDefinition.WaterSurface>(FindObjectsSortMode.None)) if (w != angler.water && w != angler.pond) Object.DestroyImmediate(w); // the tarn's, never set up here
        var inside = BindingFlags.Instance | BindingFlags.NonPublic;
        void Set(string field, object to) => typeof(Angler).GetField(field, inside).SetValue(angler, to);
        var lake = Shore(); var over = new Vector3(-10, 0.6f, 0);
        var stand = new Vector3(1017.99f + Land.Stream.x, 0, -801.52f + Land.Stream.y); var way = new Vector3(-0.326f, 0, -0.945f); // on the brook, accepted by MendStands
        const float Turn = 60, Walk = 1.6f;
        foreach (int rate in new[] { 30, 60, 120 })
        {
            float dt = 1f / rate;
            void Tick() => angler.Tick(dt);
            void Wait(float seconds) { for (int i = 0; i < Mathf.RoundToInt(seconds * rate); i++) Tick(); }
            void Ready(Tackle what, bool wooden, int seed, Vector3 from, Vector3 to)
            {
                UnityEngine.Random.InitState(seed);
                (angler.Hold, angler.Reel) = (false, false);
                angler.TakeUp(what, true, wooden);
                Stand(from, to);
                Set("clock", 0f);
                Wait(1.5f);
            }
            float Bent() => Of<Vector3>(angler, "bend").magnitude;

            Ready(Tackle.Float, false, 1, lake, lake + over);
            float most = 0, sum = 0; int n = 0;
            for (int i = 0; i < rate; i++) { player.transform.Rotate(0, Turn * dt, 0); Tick(); most = Mathf.Max(most, Bent()); if (i >= rate / 2) { sum += Bent(); n++; } }
            float after = 0;
            for (int i = 0; i < rate / 2; i++) { Tick(); if (i > rate / 10) after = Mathf.Max(after, Bent()); }
            Debug.Log($"FRAMES {rate} turning {Turn:0} deg/s: the rod's bend at most {most * 100:0.0} cm, steady {sum / n * 100:0.0} cm, springing after the stop {after * 100:0.0} cm");
            Ready(Tackle.Float, false, 1, lake, lake + over);
            (most, sum, n) = (0, 0, 0);
            for (int i = 0; i < rate; i++) { player.transform.position += player.transform.right * (Walk * dt); Tick(); if (i >= rate / 2) { sum += Bent(); n++; } }
            Debug.Log($"FRAMES {rate} walking {Walk} m/s: steady bend {sum / n * 100:0.0} cm");

            foreach (var (what, wooden, name) in new[] { (Tackle.Float, false, "float"), (Tackle.Lure, false, "spoon"), (Tackle.Lure, true, "minnow") })
                foreach (float hold in new[] { 0.1f, 0.4f, 0.8f, 1.2f })
                {
                    Ready(what, wooden, 1, lake, lake + over);
                    angler.Hold = true; Wait(hold); float drawn = Bent(); angler.Hold = false;
                    most = 0; float t = 0, whip = 0; Vector3 tipWas = Of<Vector3>(angler, "tip");
                    while (t < 6 && !Of<bool>(angler, "splashed"))
                    {
                        Tick(); t += dt;
                        var now = Of<Vector3>(angler, "tip"); whip = Mathf.Max(whip, (now - tipWas).magnitude / dt); tipWas = now;
                        most = Mathf.Max(most, Bent());
                    }
                    Debug.Log($"FRAMES {rate} cast {name} held {hold}: {Flat(angler.Sim.FloatPosition - player.transform.position):0.00} m, down after {t:0.00} s, line {angler.Sim.LineLength:0.00} m, bend at most {most * 100:0} cm, tip at most {whip:0.0} m/s");
                }

            var far = new System.Collections.Generic.List<float>();
            for (int k = 0; k < 12; k++)
            {
                Ready(Tackle.Float, false, 1, lake, lake + new Vector3(-10, 0.2f * k - 1, k - 6));
                angler.Hold = true; Wait(0.1f); angler.Hold = false;
                for (float t = 0; t < 6 && !Of<bool>(angler, "splashed"); t += dt) Tick();
                far.Add(Flat(angler.Sim.FloatPosition - player.transform.position));
            }
            Debug.Log($"FRAMES {rate} flicked 12 ways: {far.Average():0.00} m on average, {far.Min():0.00} to {far.Max():0.00}");

            // The rod swung round with the float out on the lake: 90 and 180 degrees in 0.3 s.
            foreach (float round in new[] { 90f, 180f })
            {
                float fast = 0, gone = 0, longest = 0; const int Times = 8;
                for (int k = 0; k < Times; k++)
                {
                    Ready(Tackle.Float, false, 1, lake, lake + new Vector3(-10, 0.6f, k - 4));
                    angler.Hold = true; Wait(0.8f); angler.Hold = false; Wait(5);
                    var from = angler.Sim.FloatPosition; var seen = from;
                    for (float t = 0; t < 0.999f; t += dt)
                    {
                        if (t < 0.299f) player.transform.Rotate(0, round * dt / 0.3f, 0);
                        Tick();
                        fast = Mathf.Max(fast, (angler.Sim.FloatPosition - seen).magnitude / dt); seen = angler.Sim.FloatPosition;
                    }
                    float way1 = Flat(seen - from); gone += way1; longest = Mathf.Max(longest, way1);
                }
                Debug.Log($"FRAMES {rate} swung {round:0} degrees: the float at most {fast:0.0} m/s, dragged {gone / Times:0.00} m in a second, at most {longest:0.00} m");
            }

            // To the bite, and how long it can be struck: let go by unstruck.
            foreach (var (what, name) in new[] { (Tackle.Float, "float"), (Tackle.Lure, "spoon"), (Tackle.Fly, "fly on the brook"), (Tackle.Fly, "fly on the lake") })
            {
                int came = 0, took = 0, snagged = 0, hooked = 0; float toCome = 0, toTake = 0, window = 0, dragged = 0, laid = 0, laid2 = 0; int wet = 0;
                const int Seeds = 40;
                for (int seed = 1; seed <= Seeds; seed++)
                {
                    bool brook = name.EndsWith("brook"), fly = what == Tackle.Fly;
                    // Every seed another cast: by the same hands the line would lie the same forty times.
                    var to = stand + Quaternion.Euler(0, seed % 8 * 3 - 10, 0) * way * 11; to.y = global::Brook.Level(to) + 0.6f;
                    float beat = 0.399f + seed / 5 * 0.0333333f;
                    Ready(what, false, seed, brook ? stand : lake, brook ? to : lake + (fly ? Quaternion.Euler(0, seed % 8 * 3 - 10, 0) * over : over));
                    var line = angler.FlyCast;
                    if (fly)
                        for (int stroke = 0; stroke < 4; stroke++) { angler.Hold = stroke % 2 == 0; for (float s = 0; s < beat || s < 1.7f && line.Straight < 0.8f; s += dt) Tick(); }
                    else { angler.Hold = true; Wait(0.9f); angler.Hold = false; Wait(3); }
                    if (fly) { Wait(1.5f); float l = Flat(line.Fly - player.transform.position); laid += l; laid2 += l * l; }
                    float t = 0, open = 0; bool coming = false, taken = false, snag = false;
                    for (; t < (brook ? 20 : fly ? 40 : 60) && !taken; t += dt)
                    {
                        if (what == Tackle.Lure) angler.Reel = Mathf.Repeat(t, 2) < 1.2f && angler.Sim.LineLength > 4;
                        Tick();
                        snag |= angler.Sim.Stuck;
                        if (fly && line.Wet && !line.Casting) { dragged += angler.Dragging; wet++; }
                        bool now = what == Tackle.Float ? angler.Sim.Fish is FishState.Approaching or FishState.Nibbling : angler.Pursuit != null;
                        if (now && !coming) { coming = true; came++; toCome += t; }
                        taken = what == Tackle.Float ? angler.Sim.Fish == FishState.Taking : angler.Pursuit?.State == ChaseState.Taken;
                    }
                    if (snag) snagged++;
                    if (!taken) continue;
                    took++; toTake += t;
                    angler.Reel = false;
                    while (open < 10 && (what == Tackle.Float ? angler.Sim.Fish == FishState.Taking : angler.Pursuit?.State == ChaseState.Taken)) { Tick(); open += dt; }
                    window += open;
                }
                Debug.Log($"FRAMES {rate} {name}: of {Seeds} came {came} after {toCome / Mathf.Max(1, came):0.00} s, took {took} after {toTake / Mathf.Max(1, took):0.00} s, open {window / Mathf.Max(1, took):0.000} s, snagged {snagged}" + (wet > 0 ? $", drag {dragged / wet:0.000} m/s, fly {laid / Seeds:0.00} m out, spread {Mathf.Sqrt(Mathf.Max(0, laid2 / Seeds - laid / Seeds * laid / Seeds)):0.00}" : ""));
            }
        }
        Debug.Log("FRAMES DONE");
    });


    /// Tools/unity.sh TackleCheck.FlyFrames "FLYF DONE": how far the fly goes at five frame rates, thrown 150 times by hands that follow the straightened line a little late, never the same.
    public static void FlyFrames() => Run("flyframes", 18.3, () =>
    {
        foreach (var w in Object.FindObjectsByType<UnityEngine.Rendering.HighDefinition.WaterSurface>(FindObjectsSortMode.None)) if (w != angler.water && w != angler.pond) Object.DestroyImmediate(w);
        var lake = Shore(); var over = new Vector3(-10, 0.6f, 0);
        foreach (int rate in new[] { 30, 45, 60, 90, 120 })
        {
            float dt = 1f / rate; var all = new System.Collections.Generic.List<float>(); float loaded = 0, seconds = 0; int never = 0;
            for (int seed = 0; seed < 150; seed++)
            {
                (angler.Hold, angler.Reel) = (false, false);
                angler.TakeUp(Tackle.Fly, true);
                var dice = new System.Random(seed); float Of01() => (float)dice.NextDouble();
                Stand(lake, lake + Quaternion.Euler(0, Of01() * 30 - 15, 0) * new Vector3(-10, 1.4f * Of01() - 0.4f, 0));
                typeof(Angler).GetField("clock", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(angler, 0f);
                for (int i = 0; i < 1.5f * rate; i++) angler.Tick(dt);
                var line = angler.FlyCast;
                for (int stroke = 0; stroke < 4; stroke++)
                {
                    // The hands follow some time after the line has straightened, never the same.
                    angler.Hold = stroke % 2 == 0; float late = 0.05f + 0.25f * Of01(), felt = -1, s = 0;
                    for (; s < 0.4f || s < 2 && (felt < 0 || s < felt + late); s += dt) { angler.Tick(dt); if (felt < 0 && s > 0.3f && line.Straight > 0.8f) felt = s; }
                    seconds += s; loaded += line.Loaded; if (felt < 0) never++;
                }
                for (int i = 0; i < 1.5f * rate; i++) angler.Tick(dt);
                all.Add(Flat(line.Fly - player.transform.position));
            }
            all.Sort();
            Debug.Log($"FLYF {rate}: average {all.Average():0.00} m, middle {all[75]:0.00}, loaded {loaded / 600:0.00}, never straight {never}, strokes {seconds / 600:0.00} s, a tenth under {all[15]:0.0}, a tenth over {all[135]:0.0}");
        }
        Debug.Log("FLYF DONE");
    });


    /// Whole ways of a player across features: the ledger rod on its rest while the hands do something else, picked up from far off, Q with the lantern in the hand, the camera
    /// while a fish has the fly in its mouth, leaving with a fish on the stick. Logs PATHS OK or PATHS WRONG.
    public static void Paths() => Run("paths", 22, () =>
    {
        int wrong = 0;
        void Must(bool so, string what) { if (!so) wrong++; Debug.Log($"{(so ? "ok   " : "WRONG")} {what}"); }
        void Set(object on, string field, object to) => on.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(on, to);
        const float dt = 1 / 60f;
        var said = Object.FindAnyObjectByType<Hint>(FindObjectsInactive.Include);
        string Note() => (said ? said : said = Object.FindAnyObjectByType<Hint>()) ? Of<string>(said, "note") : "";
        void Go(int frames, CampSpot use = null) { for (int i = 0; i < frames; i++) { bool on = angler.enabled; camper.Tick(dt, false, false, 0, false); if (on != angler.enabled) Call(angler, on ? "OnDisable" : "OnEnable"); if (angler.enabled) angler.Tick(dt); } } // outside play Unity does not tell it
        bool Rod() => angler.Rod.gameObject.activeInHierarchy;
        var rods = player.GetComponent<Rods>();
        Call(rods, "Awake");
        Set(rods, "spare", (int)Tackle.Lure);

        var shore = Shore();
        Stand(shore + new Vector3(2, 0, 0), shore + new Vector3(-10, -0.5f, 0));
        cam.transform.localPosition = Vector3.up * 1.6f;
        angler.TakeUp(Tackle.Float, true);
        for (int i = 0; i < 90; i++) Step();
        typeof(Angler).GetProperty("Ledger").SetValue(angler, true);
        Call(angler, "NewRig");
        angler.Hold = true; for (int i = 0; i < 30; i++) Step();
        angler.Hold = false; for (int i = 0; i < 600; i++) Step();
        Call(angler, "Lay");
        Go(60);
        Must(angler.Laid && Rod(), "the ledger rod lies on its rest");
        var lead = angler.Sim.FloatPosition;

        // The lantern taken up beside it.
        var lantern = player.GetComponent<global::Lantern>();
        var spot = Object.FindObjectsByType<CampSpot>(FindObjectsSortMode.None).First(c => c.kind == CampSpot.Kind.Lantern);
        lantern.Use(spot);
        Set(angler, "wait", 5f);
        Go(30);
        Must(lantern.Busy && Rod() && angler.Laid, $"with the lantern in the hand the rod still lies there (seen {Rod()}, laid {angler.Laid})");
        Go(120);
        Must(Of<float>(angler, "wait") < 4.5f || angler.Sim.Fish != FishState.None, $"and goes on fishing (wait {Of<float>(angler, "wait"):0.0} of 5 s after 2.5 s)");
        Set(angler, "wait", 500f);
        angler.Hold = true; Go(5); angler.Hold = false; Go(5);
        Must(angler.Laid, "the left button is the lantern's then: the rod stays down");
        Hint.Say(""); rods.Swap();
        Must(!Note().Contains("감아"), $"Q with the lantern in the hand: \"{Note()}\"");
        // A page of the journal within reach, the lantern still in the hand: read, it would hang in the air where it was.
        var journal = player.GetComponent<Journal>();
        Call(journal, "Start");
        var (stood, looked) = (player.transform.position, cam.transform.rotation);
        var page = journal.pages[0].bounds.center;
        player.transform.position = page + new Vector3(1, 0, 0) - (cam.transform.position - player.transform.position);
        cam.transform.LookAt(page);
        int Nearest() => (int)typeof(Journal).GetMethod("Nearest", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(journal, null);
        int full = Nearest();
        Set(lantern, "carried", false);
        int empty = Nearest();
        Set(lantern, "carried", true);
        Must(full < 0 && empty == 0, $"a page is read with empty hands ({empty}), not with the lantern in one ({full})");
        player.transform.position = stood; cam.transform.rotation = looked;
        lantern.Use(null);
        if (lantern.Busy) typeof(global::Lantern).GetMethod("Drop", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(lantern, new object[] { new Pose(player.transform.position + Vector3.right, Quaternion.identity) });
        Go(30);
        Must(angler.Laid && Rod() && (angler.Sim.FloatPosition - lead).magnitude < 0.5f, "put down again: the rod on its rest, the lead where it was");

        // A page or the camera in the hands.
        player.GetComponent<Walker>().HandsFull = true;
        Go(30);
        Must(Rod() && angler.Laid, "the same with the notebook in the hands");
        player.GetComponent<Walker>().HandsFull = false;
        Go(5);

        // From far off the buttons are not the rod's, also with a fish at the bait; each press is answered once.
        var home = player.transform.position;
        void Walk(float to) { for (float x = player.transform.position.x - home.x, by = 0.1f * Mathf.Sign(to - x); Mathf.Abs(to - x) > 0.05f; x += by) { player.transform.position = home + new Vector3(x + by, 0, 0); Physics.SyncTransforms(); Go(1); } }
        Walk(60);
        Must(angler.Laid, "60 m away it still lies there");
        Walk(10);
        var sim = angler.Sim;
        const string Lies = "받침에 놓여";
        foreach (bool reel in new[] { false, true })
            for (int press = 1; press <= 2; press++)
            {
                Go(5); Hint.Say("");
                if (reel) angler.Reel = true; else angler.Hold = true;
                Go(1);
                bool told = Note().Contains(Lies);
                Hint.Say("");
                for (int i = 0; i < 20; i++) { if (reel) angler.Reel = true; else angler.Hold = true; Go(1); }
                Must(angler.Laid && told && !Note().Contains(Lies), $"10 m off, {(reel ? "right" : "left")} press {press}: lies there {angler.Laid}, said {told}, and again while held {Note().Contains(Lies)}");
                angler.Hold = angler.Reel = false;
            }
        void Bite() { sim.SendFish(sim.HookPosition + new Vector3(1.5f, 0.3f, 0.5f), 1.2f, 6, Nature.Plain); for (int i = 0; i < 1500 && sim.Fish != FishState.Taking; i++) Go(1); }
        Bite();
        Must(sim.Fish == FishState.Taking, $"a fish takes the bait of the laid rod ({sim.Fish})");
        Hint.Say(""); angler.Hold = true; Go(1);
        Must(angler.Laid && sim.Fish == FishState.Taking && Note().Contains(Lies), $"10 m off the press does not strike it: laid {angler.Laid}, {sim.Fish}, \"{Note()}\"");
        // Held down all the way back: that press was not meant for it.
        for (int i = 0; i < 1500 && sim.Fish != FishState.None; i++) { angler.Hold = false; Go(1); }
        foreach (bool reel in new[] { false, true })
        {
            Walk(10);
            for (float x = 10; x > 3; x -= 0.1f) { player.transform.position = home + new Vector3(x, 0, 0); if (reel) angler.Reel = true; else angler.Hold = true; Go(1); }
            Must(angler.Laid, $"back to 3 m with the {(reel ? "right" : "left")} button held since 10 m: it lies there {angler.Laid}");
            angler.Hold = angler.Reel = false; Go(5);
            if (!angler.Laid) { Call(angler, "Lay"); Go(60); }
        }
        Bite();
        angler.Hold = true; Go(1); angler.Hold = false; Go(30);
        Must(!angler.Laid && sim.Fish == FishState.Hooked, $"3 m off a fresh press takes it up and strikes: laid {angler.Laid}, {sim.Fish}");

        // A fish with the fly in its mouth: no camera.
        player.transform.position = home; Go(5);
        angler.TakeUp(Tackle.Fly, true);
        for (int i = 0; i < 60; i++) Step();
        var chase = new Chase(angler.FlyCast.Fly, angler.FlyCast.Fly, true, 1, true);
        typeof(Chase).GetProperty("State").SetValue(chase, ChaseState.Taken);
        Set(angler, "chase", chase);
        var photo = player.GetComponent<PhotoCamera>();
        Set(photo, "walker", player.GetComponent<Walker>()); Set(photo, "prints", player.GetComponent<Prints>());
        Must(angler.Engaged && !photo.Free(), "with the fly in a fish's mouth the camera stays away");
        Set(angler, "chase", null);

        // Leaving with a fish on the stick.
        Save.Folder = Path.GetFullPath(folder) + "/save";
        camper.roasts = new Camper.OnStick[1];
        Call(camper, "Start");
        Save.Restart();
        camper.GiveFish(0.4f, "무지개송어"); camper.GiveFish(0.2f, "산천어");
        typeof(Camper).GetMethod("TakeStick", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(camper, new object[] { camper.TakeFish() });
        Save.Write();
        Save.Continue();
        Must(camper.FishInBag == 2 && camper.NextFish.kind == "무지개송어", $"saved with a fish on the stick, taken up: {camper.FishInBag} fish in the bag, first {(camper.FishInBag > 0 ? camper.NextFish.kind : "none")}");

        // Leaving with a log in the hand, or a round on the block.
        var chopper = player.GetComponent<Chopper>();
        Call(chopper, "Start");
        int Lying(Transform of) => of.Cast<Transform>().Count(t => t.gameObject.activeSelf);
        var (logs, rounds) = (Lying(camper.woodpile), Lying(chopper.rounds));
        object Pile() => typeof(Camper).GetMethod("Pile", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(camper, null);
        Set(camper, "<Cooking>k__BackingField", null);
        typeof(Camper).GetMethod("TakeLog", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(camper, new[] { Pile() });
        Save.Write(); Save.Continue();
        Must(Lying(camper.woodpile) == logs, $"saved with a log in the hand: {Lying(camper.woodpile)} of {logs} on the pile");
        Object.DestroyImmediate(Of<Transform>(camper, "log").gameObject);
        chopper.Use(Object.FindObjectsByType<CampSpot>(FindObjectsSortMode.None).First(c => c.kind == CampSpot.Kind.Block));
        Save.Write(); Save.Continue();
        Must(chopper.Busy && Lying(chopper.rounds) == rounds, $"saved with a round on the block: {Lying(chopper.rounds)} of {rounds} beside it");
        // Split, the halves on the ground, then on their way to a pile with room for them.
        for (int i = 0; i < 4; i++) ((Transform)Pile()).gameObject.SetActive(false);
        logs = Lying(camper.woodpile); rounds = Lying(chopper.rounds);
        Set(chopper, "power", 1f); Set(chopper, "miss", 0f); Call(chopper, "Hit");
        Must(!chopper.Busy, "split");
        Save.Write(); Save.Continue();
        Must(Lying(camper.woodpile) == logs + 2, $"saved with the halves on the ground: {Lying(camper.woodpile)} on the pile, {logs} before the split");

        // The insects' word crowded out of the queue comes again while the cloud is still there.
        var midges = life.Get<Midges>();
        Save.Clock = () => 42.5;
        Hint.First("notebook");
        void Swarm() { Of<Vector3[]>(midges, "middle")[0] = cam.transform.position + cam.transform.forward * 5; Of<float[]>(midges, "shown")[0] = 1; midges.Tick(dt); }
        Swarm();
        Must(Hint.Told("hatch"), $"a cloud of a hatch is told of ({Hatches.Now(42.5, Weather.Now.Rain)}, raining {Wildlife.Raining})");
        var free = typeof(Hint).GetField("free", BindingFlags.Static | BindingFlags.NonPublic);
        free.SetValue(null, (float)free.GetValue(null) + 16);
        Hint.Say("");
        Call(said, "Update");
        Must(!Hint.Told("hatch"), "nobody could read it for 15 s: dropped");
        Swarm();
        Must(Hint.Told("hatch"), "and offered again with the same cloud there");

        // The first sight of the lake, with nothing in the hands: N does not claim there is something.
        var bare = new GameObject("Frame"); bare.SetActive(false);
        var frame = bare.AddComponent<Frame>();
        var walker = player.GetComponent<Walker>();
        frame.player = player; Set(frame, "walker", walker);
        Hint.Say("");
        var sight = (System.Collections.IEnumerator)typeof(Frame).GetMethod("FirstSight", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(frame, null);
        sight.MoveNext();
        Must(walker.HandsFull, "the first sight has begun");
        bool Opens() => (bool)typeof(Journal).GetMethod("Free", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(journal, null);
        Must(!Opens() && Note() == "", $"N at the first sight: \"{Note()}\"");
        player.transform.position += Vector3.right * 3;
        sight.MoveNext();
        walker.HandsFull = true;
        Must(!Opens() && Note() != "", $"N later with something in the hands: \"{Note()}\"");
        walker.HandsFull = false;
        Debug.Log(wrong == 0 ? "PATHS OK" : $"PATHS WRONG {wrong}");
    });

    /// The landing net met by everything else that can come over it: rain and a spate, death, the boat, the save, the bed, the days one after the other; and a bite at the
    /// laid rod while one is about the camp. After each the net is gone and the next fish is netted and kept as the first. Logs NETS OK or NETS WRONG.
    public static void Nets() => Run("nets", 17.7, () =>
    {
        int wrong = 0;
        void Must(bool so, string what) { if (!so) wrong++; Debug.Log($"{(so ? "ok   " : "WRONG")} {what}"); }
        const BindingFlags Own = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
        void Set(object on, string field, object to) => on.GetType().GetField(field, Own).SetValue(on, to);
        const float dt = 1 / 60f;
        double clock = 17.7;
        Save.Clock = () => clock;
        var day = Object.FindAnyObjectByType<Day>();
        var walker = player.GetComponent<Walker>();
        var tired = typeof(FishingSim).GetProperty("Stamina");
        Call(player.GetComponent<Rods>(), "Awake");
        cam.transform.localPosition = Vector3.up * 1.6f;
        Hint said = null;
        string Note() => (said ? said : said = Object.FindAnyObjectByType<Hint>()) ? Of<string>(said, "note") : "";
        bool Go(int frames, bool use = false) { bool was = angler.enabled; for (int i = 0; i < frames; i++) { bool on = angler.enabled; camper.Tick(dt, use && i == 0, false, 0, false); if (on != angler.enabled) Call(angler, on ? "OnDisable" : "OnEnable"); if (angler.enabled) angler.Tick(dt); hands.Draw(dt); } return was; }
        bool Down() => Of<bool>(angler, "netDown"); bool In() => Of<bool>(angler, "netted");
        bool Seen() => Of<Transform>(angler, "net").gameObject.activeSelf;
        bool Reaches() => typeof(Angler).GetMethod("NetHoop", Own).Invoke(angler, null) != null;
        // On the lake's edge, or `at` and looking along `way`.
        Vector3 place = default; Quaternion turn = default;
        void Back() { player.transform.SetPositionAndRotation(place, turn); cam.transform.localPosition = Vector3.up * 1.6f; cam.transform.localRotation = Quaternion.Euler(20, 0, 0); walker.Seated = false; Physics.SyncTransforms(); }
        void To(Vector3 at, Vector3 way) { place = at; place.y = Ground(place); turn = Quaternion.LookRotation(way); Back(); }
        // A fish on, tired, the net sunk; `until`: 0 the net in the water, 1 just landed in it, 2 lifting, 3 in the hands.
        bool Bring(int until, float kg = 1.8f)
        {
            angler.Hold = angler.Reel = false;
            if (angler.Way != Tackle.Float) angler.TakeUp(Tackle.Float, true);
            Go(90);
            Call(angler, "NewRig"); Go(30); Call(angler, "Be", Species.Of("무지개송어"), kg);
            foreach (var yes in new[] { "thrown", "splashed", "deep" }) Set(angler, yes, true);
            var far = player.transform.position + player.transform.forward * 3.2f; far.y = Of<float>(angler, "waterAt") - 0.25f;
            if (!angler.Sim.Hook(far, kg, 10 + 8 * kg, Species.Of("무지개송어").nature)) { Debug.Log("  not hooked"); return false; }
            for (int i = 0; i < 40; i++) { tired.SetValue(angler.Sim, 0.2f); Go(1); }
            Set(angler, "netDown", true);
            for (int i = 0; i < 70; i++) { tired.SetValue(angler.Sim, 0.05f); Go(1); }
            if (!Down() || !Seen()) { Debug.Log($"  the net is not in the water: {angler.NetWhy}, {angler.Sim.Fish}"); return false; }
            if (until == 0) return angler.Fighting;
            for (int i = 0; i < 60 * 40 && angler.Sim.Fish == FishState.Hooked; i++) { angler.Reel = angler.Sim.Tension < 7; tired.SetValue(angler.Sim, 0.05f); Go(1); }
            angler.Reel = false;
            if (until == 2) Go(25);
            if (until == 3) Go(180);
            return angler.Holding && In() == (until < 3);
        }
        void Clean(string after) => Must(!Down() && !In() && !Seen() && Of<float>(angler, "netBlend") == 0 && angler.Stoop == 0 && !angler.Sim.NetOnly && angler.Sim.Fish == FishState.None && !walker.Seated,
            $"after {after}: down {Down()}, in it {In()}, seen {Seen()}, stoop {angler.Stoop:0.00}, {angler.Sim.Fish}, seated {walker.Seated}");
        void Whole(string when)
        {
            int bag = camper.FishInBag, noted = Angler.Catches.Count;
            bool held = Bring(3);
            angler.Hold = true; Go(1); angler.Hold = false; Go(150);
            Must(held && camper.FishInBag == bag + 1 && Angler.Catches.Count == noted + 1 && !Angler.Catches[^1].released, $"{when}: netted {held}, bag {bag} to {camper.FishInBag}, noted {noted} to {Angler.Catches.Count}");
            Clean(when);
        }
        void At(double hour, float rain) { clock = hour; day.Show(hour); if (rain >= 0) { var sky = Weather.Now; (sky.Rain, sky.Wet) = (rain, rain); Weather.Now = sky; } }

        Save.Folder = Path.GetFullPath(folder) + "/save";
        camper.roasts = new Camper.OnStick[1];
        Call(camper, "Start");
        Save.Restart();

        var lake = Shore();
        for (int i = 0; i < 20; i++) { To(lake, Vector3.left); Go(1); if (Reaches()) break; lake.x -= 0.2f; }
        Whole("the first evening");

        // Rain, and the brook in spate.
        At(24 + 15, 1); Whole($"in the rain of the second day ({Weather.Now.Rain})");
        At(225, -1);
        bool found = false;
        foreach (var n in Brook.Down.Where(n => n.half > 1.5f && n.deep > 0.5f).OrderByDescending(n => n.deep))
        {
            foreach (int bank in new[] { 1, -1 })
            {
                var side = new Vector3(-n.along.y, 0, n.along.x) * bank;
                var stand = new Vector3(n.at.x, 0, n.at.y);
                for (int k = 0; k < 60 && Ground(stand) < n.level - 0.05f; k++) stand += side * 0.1f;
                To(stand, -side); Call(angler, "NewRig"); Go(2);
                if (found = Reaches()) break;
            }
            if (found) break;
        }
        Must(found, $"a bank of the brook where the net reaches, spate {(global::Spate.At(clock)):0.00}");
        if (found) Whole("in the brook in spate");

        // Days, one after another at the same place.
        To(lake, Vector3.left);
        for (int d = 2; d < 5; d++) { At(24 * d + 7, -1); Whole($"day {d + 1}, rain {Weather.Now.Rain:0.0}"); }

        // Death at each moment of it.
        var falls = player.GetComponent<Falls>();
        falls.Setup();
        foreach (int until in new[] { 0, 1, 2, 3, 4 })
        {
            string name = new[] { "the net in the water", "just in the net", "lifting it", "the fish in the hands", "putting it in the bag" }[until];
            Back();
            bool held = Bring(Mathf.Min(until, 3));
            if (until == 4) { angler.Hold = true; Go(1); angler.Hold = false; Go(10); }
            int bag = camper.FishInBag;
            var camp = lake + new Vector3(25, 0, 5); camp.y = Ground(camp);
            falls.Camp = camp;
            Hint.Say("");
            string words = "";
            falls.Die();
            for (int i = 0; i < 60 * 8; i++) { falls.Tick(dt); Go(1); if (Note() != "") { words += Note() + " / "; Hint.Say(""); } }
            Must(held && camper.FishInBag == bag && (cam.transform.localPosition - Vector3.up * 1.6f).magnitude < 0.02f && walker.enabled, $"dead with {name}: awake, bag {bag} to {camper.FishInBag}, eye {cam.transform.localPosition}, walks {walker.enabled}, \"{words}\"");
            Clean("death with " + name);
        }
        Back(); Whole("after all the deaths");

        // Written at each moment of it and taken up again.
        foreach (int until in new[] { 0, 1, 3 })
        {
            Back();
            bool held = Bring(until);
            int bag = camper.FishInBag, noted = Angler.Catches.Count;
            Save.Write(); Save.Continue();
            Must(held && camper.FishInBag == bag && Angler.Catches.Count == noted && (until == 0 || Angler.Catches[^1].released), $"saved {(until == 0 ? "with the net in the water" : until == 1 ? "just in the net" : "in the hands")}: bag {camper.FishInBag} of {bag}, noted {Angler.Catches.Count} of {noted}, the last let go {Angler.Catches[^1].released}");
            Call(angler, "NewRig"); Go(120);
        }

        // The net from the boat.
        void Look(CampSpot spot)
        {
            var box = spot.GetComponentInChildren<Collider>().bounds;
            var from = box.center + new Vector3(1.2f, 0, 0); from.y = Ground(from);
            player.transform.position = from; cam.transform.localPosition = Vector3.up * 1.6f; cam.transform.LookAt(box.center); Physics.SyncTransforms();
        }
        CampSpot Looked() => (CampSpot)typeof(Camper).GetMethod("Looked", Own).Invoke(camper, null);
        var boat = Object.FindAnyObjectByType<Boat>();
        Call(boat, "Awake");
        Back(); bool sunk = Bring(0);
        typeof(Rower).GetProperty("Under", Own).SetValue(null, boat);
        Go(90);
        Must(sunk && !Down() && !Seen() && angler.Sim.Fish is FishState.Hooked or FishState.Landed && !In() && !angler.Sim.NetOnly, $"in the boat the net is put away and the fish stays on: {angler.Sim.Fish}, seen {Seen()}");
        for (int i = 0; i < 60 * 40 && angler.Sim.Fish == FishState.Hooked; i++) { angler.Reel = angler.Sim.Tension < 7; tired.SetValue(angler.Sim, 0.05f); Go(1); }
        angler.Reel = false; Go(120);
        Must(angler.Holding && !In(), $"and comes out at the tip as before: {angler.Sim.Fish}");
        angler.Hold = true; Go(1); angler.Hold = false; Go(150);
        typeof(Rower).GetProperty("Under", Own).SetValue(null, null);
        Clean("the boat");
        Back(); Whole("ashore again");

        // A fish at the laid rod while one is about the camp with empty hands.
        Back();
        typeof(Angler).GetProperty("Ledger").SetValue(angler, true);
        Call(angler, "NewRig"); Go(60);
        cam.transform.localRotation = Quaternion.Euler(-3, 0, 0);
        angler.Hold = true; Go(30); angler.Hold = false; Go(600);
        Call(angler, "Lay"); Go(60);
        var sim = angler.Sim;
        sim.SendFish(sim.HookPosition + new Vector3(1.5f, 0.3f, 0.5f), 1.2f, 6, Nature.Plain);
        for (int i = 0; i < 1500 && sim.Fish != FishState.Taking; i++) Go(1);
        var wood = Object.FindObjectsByType<CampSpot>(FindObjectsSortMode.None).First(c => c.name == "Woodpile");
        Look(wood);
        Must(angler.Laid && sim.Fish == FishState.Taking && Looked() == wood, $"at the woodpile, a fish at the laid rod: laid {angler.Laid}, {sim.Fish}, looks at {Looked()}");
        var journal = player.GetComponent<Journal>();
        Call(journal, "Start");
        var photo = player.GetComponent<PhotoCamera>();
        Set(photo, "walker", walker); Set(photo, "prints", player.GetComponent<Prints>());
        Hint.Say("");
        bool opens = (bool)typeof(Journal).GetMethod("Free", Own).Invoke(journal, null);
        Must(opens && Note() == "", $"the notebook opens then, the hands being empty: {opens} \"{Note()}\"");
        Go(1, true);
        Must(camper.HasLog, $"and E takes a log up: {camper.HasLog}, {sim.Fish}");
        Must(angler.Laid && angler.Rod.gameObject.activeInHierarchy, "the rod still lies there");
        for (int i = 0; i < 3000 && sim.Fish != FishState.None; i++) Go(1);
        At(24 * 6 + 5, -1); Go(600);
        Must(angler.Laid && angler.Sim == sim && !sim.LineBroken, $"a night slept through, it lies there still: {sim.Fish}, line {sim.LineLength:0.0} m");

        // Into the boat with a fish at the bait of the rod left on the bank: the hands are on the hull and the oars meanwhile.
        Call(camper, "PutBack");
        sim.SendFish(sim.HookPosition + new Vector3(1.5f, 0.3f, 0.5f), 1.2f, 6, Nature.Plain);
        for (int i = 0; i < 1500 && sim.Fish != FishState.Taking; i++) Go(1);
        Must(sim.Fish == FishState.Taking, $"a fish at the rod on the bank: {sim.Fish}");
        Hint.Say("");
        walker.HandsFull = true;
        typeof(Rower).GetProperty("Under", Own).SetValue(null, boat);
        Go(60);
        player.transform.position += new Vector3(-6, 0, 0); Physics.SyncTransforms();
        Go(60);
        walker.HandsFull = false;
        Go(60);
        Must(Note() == "" && !angler.Laid && angler.Sim.Fish == FishState.None && angler.Sim.LineLength < 1.2f, $"rowed off, the oars in: the rod in the hand, {angler.Sim.Fish}, line {angler.Sim.LineLength:0.0} m, \"{Note()}\"");
        typeof(Rower).GetProperty("Under", Own).SetValue(null, null);
        Debug.Log(wrong == 0 ? "NETS OK" : $"NETS WRONG {wrong}");
    });

    /// Lying down in the bag, boarding and rowing, a handful of groundbait, and dying, each with the rod laid, the float out, fish kept and things in the hands: what is lost, what is said, where one is. Logs CROSSES OK or CROSSES WRONG.
    public static void Crosses() { whole = true; Run("crosses", 17.7, () =>
    {
        int wrong = 0;
        void Must(bool so, string what) { if (!so) wrong++; Debug.Log($"{(so ? "ok   " : "WRONG")} {what}"); }
        const BindingFlags Own = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
        void Set(object on, string field, object to) => on.GetType().GetField(field, Own).SetValue(on, to);
        object Get(object on, string field) => on.GetType().GetField(field, Own).GetValue(on);
        const float dt = 1 / 60f;
        var day = Object.FindAnyObjectByType<Day>();
        var walker = player.GetComponent<Walker>();
        var body = player.GetComponent<CharacterController>();
        var falls = player.GetComponent<Falls>();
        var pouch = player.GetComponent<Pouch>();
        var rower = player.GetComponent<Rower>();
        var sleeper = player.GetComponent<Sleeper>();
        var lantern = player.GetComponent<global::Lantern>();
        var boat = Object.FindAnyObjectByType<Boat>();
        cam.transform.localPosition = Vector3.up * 1.6f;
        Call(walker, "Awake");
        Call(player.GetComponent<Rods>(), "Awake");
        falls.Setup();
        var home = player.transform.position;
        Hint said = null;
        string Note() => (said ? said : said = Object.FindAnyObjectByType<Hint>()) ? Of<string>(said, "note") : "";
        string words = "";
        double clock = 17.7;
        Save.Clock = () => clock;
        Wildlife.Hour = () => (float)(clock % 24);
        foreach (var c in player.GetComponents<Chore>()) if (c is global::Baiting or global::Tying or Anchoring) Call(c, "Awake");

        // The boat's and the rower's own frame, in the order of their execution; only the axes of the keys are given.
        float ahead = 0;
        void Row()
        {
            string act = Get(rower, "act").ToString();
            if (act == "None") { if (boat.Crewed) Call(rower, "TakeSeat"); return; }
            float t = (float)Get(rower, "t") + dt;
            Set(rower, "t", t);
            walker.Seated = true;
            boat.Stowed = Mathf.MoveTowards(boat.Stowed, (bool)Get(rower, "oarsIn") ? 1 : 0, dt / 1.5f);
            switch (act)
            {
                case "Walk": Call(rower, "Haul", dt); if (t > 1) { Set(rower, "t", 0f); Set(rower, "act", System.Enum.Parse(Get(rower, "act").GetType(), "Push")); } break;
                case "Row": Call(rower, "Steer", dt, 0f, 0f); if (boat.Stowed == 0) boat.Sim.Row(ahead, ahead); Call(rower, "Sit", dt); break;
                case "Idle": Call(rower, "Wait", dt, 0f); Call(rower, "Sit", dt); break;
                case "Leave": Call(rower, "Step", dt); break;
                default: Call(rower, act, dt); break;
            }
        }
        // The day's own Update, whose Time.deltaTime stands still here.
        void Pass()
        {
            const string left = "skipLeft";
            float to = (float)typeof(Day).GetField(left, Own).GetValue(null);
            if (to <= 0) return;
            typeof(Day).GetField(left, Own).SetValue(null, to -= dt);
            double from = (double)typeof(Day).GetField("skipFrom", Own).GetValue(null), till = (double)typeof(Day).GetField("skipTo", Own).GetValue(null);
            clock = from + (till - from) * Mathf.SmoothStep(1, 0, to / (float)typeof(Day).GetField("skipSeconds", Own).GetValue(null));
            day.Show(clock);
        }
        void Go(float seconds, bool use = false, bool leave = false, bool tab = false, float push = 0)
        {
            for (int i = 0; i < Mathf.Max(1, Mathf.RoundToInt(seconds * 60)); i++)
            {
                Pass();
                boat.Tick(dt); Row(); falls.Tick(dt);
                if (walker.enabled) cam.transform.localRotation = Quaternion.Euler(walker.Pitch, 0, 0);
                bool on = angler.enabled;
                camper.Tick(dt, use && i == 0, false, i == 0 ? push : 0, leave, tab && i == 0);
                if (on != angler.enabled) Call(angler, on ? "OnDisable" : "OnEnable");
                if (angler.enabled) angler.Tick(dt);
                hands.Draw(dt);
                if (Note() != "") { words += Note() + " / "; Hint.Say(""); }
            }
        }
        string Said() { string all = words; words = ""; return all; }
        void At(Vector3 to, Vector3 look)
        {
            to.y = Mathf.Max(Ground(to), 0);
            body.enabled = false;
            player.transform.position = to;
            cam.transform.localPosition = Vector3.up * 1.65f;
            var d = look - cam.transform.position;
            player.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0);
            walker.Pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            cam.transform.localRotation = Quaternion.Euler(walker.Pitch, 0, 0);
            body.enabled = true;
            Physics.SyncTransforms();
            Set(falls, "apex", to.y);
        }
        CampSpot Looked() => (CampSpot)typeof(Camper).GetMethod("Looked", Own).Invoke(camper, null);
        string Act(object on) => Get(on, "act").ToString();

        // The frame of the game, playing, so that resting writes.
        var stage = new GameObject("Frame"); stage.SetActive(false);
        var frame = stage.AddComponent<Frame>();
        frame.player = player;
        foreach (var (f, v) in new (string, object)[] { ("walker", walker), ("falls", falls), ("safe", new Pose(home, Quaternion.identity)) }) Set(frame, f, v);
        Set(frame, "phase", System.Enum.Parse(Get(frame, "phase").GetType(), "Play"));
        typeof(Frame).GetField("self", Own).SetValue(null, frame);
        Save.Folder = Path.GetFullPath(folder) + "/save";
        camper.roasts = new Camper.OnStick[1];
        Call(camper, "Start"); Call(pouch, "Start"); Call(lantern, "Start"); Call(boat, "Start");
        Save.Part("player", () => (Vector3)falls.Camp, _ => { });
        Save.Restart();

        var lake = Shore();
        void Throw(bool ledger)
        {
            At(lake, lake + new Vector3(-9, 0.5f, 0));
            typeof(Angler).GetProperty("Ledger").SetValue(angler, ledger);
            Go(0.5f);
            Call(angler, "NewRig"); Go(1);
            angler.Hold = true; Go(0.5f); angler.Hold = false; Go(8);
            if (ledger) { Call(angler, "Lay"); Go(1); }
        }
        void Bed()
        {
            var bag = sleeper.bag.position;
            var way = (camper.fire.transform.position - bag).normalized;
            At(bag + way * 1.5f, bag + way * 0.4f + Vector3.up * 0.1f);
            Go(0.1f);
        }
        void Clean(string when) => Must(!walker.Seated && body.enabled && Mathf.Abs(cam.transform.localPosition.y - 1.65f) < 0.06f && camper.HandsFree && angler.enabled, $"{when}: stands, seated {walker.Seated}, body {body.enabled}, eye {cam.transform.localPosition.y:0.00}, hands free {camper.HandsFree}, rod {angler.enabled}");

        // --- the bag
        camper.GiveFish(1.2f, "무지개송어"); camper.GiveFish(0.4f, "붕어");
        Call(lantern, "Light", true);
        foreach (bool ledger in new[] { true, false })
        {
            string with = ledger ? "the rod laid" : "the float out";
            Throw(ledger);
            var sim = angler.Sim;
            Must(ledger ? angler.Laid : (bool)Get(angler, "thrown"), $"{with}: line {sim.LineLength:0.0} m, {sim.Fish}");
            Said();
            Bed();
            Must(Looked() && Looked().kind == CampSpot.Kind.Bed, $"looks at the bed: {Looked()}");
            Go(2.8f, use: true);
            Must(Act(sleeper) == "Lie", $"lies: {Act(sleeper)}, eye {cam.transform.position - sleeper.bag.position}, \"{Said()}\"");
            double lay = clock;
            Go(11, use: true);
            Must(Act(sleeper) == "Lie" && clock - lay > 1.4, $"slept from {lay:0.0} to {clock:0.0}: {Act(sleeper)}, \"{Said()}\"");
            Must(!ledger || angler.Laid && angler.Sim == sim, $"the laid rod is still there: {angler.Laid}, {angler.Sim.Fish}, line {angler.Sim.LineLength:0.0} m");
            Must(camper.FishInBag == 2 && lantern.flame.enabled && !lantern.Busy, $"fish {camper.FishInBag}, lantern {lantern.flame.enabled}");
            Go(3, leave: true);
            Go(1);
            Clean($"up with {with}");
            string more = Said();
            Must((more == "" || ledger && more.StartsWith("늦었다")) && File.Exists(Save.Folder + "/save.json"), $"nothing more is said: \"{more}\"; {angler.Sim.Fish}, line {angler.Sim.LineLength:0.0} m, laid {angler.Laid}");
        }

        // --- the boat
        typeof(Angler).GetProperty("Ledger").SetValue(angler, false);
        foreach (string with in new[] { "the float out", "the rod laid", "a lantern in the hand" })
        {
            if (with == "a lantern in the hand") { Call(angler, "NewRig"); Go(1); } else Throw(with == "the rod laid");
            boat.Lay(boat.home); Said();
            if (with == "a lantern in the hand")
            {
                var lamp = lantern.lantern.position;
                At(lamp + new Vector3(0.9f, 0, 0.6f), lamp + Vector3.up * 0.15f); Go(0.1f); Go(1.2f, use: true);
                Must(lantern.Busy, "the lantern in the hand");
            }
            var by = boat.transform.position; 
            var land = boat.Sim.Uphill(boat.Sim.At); if (land == Vector3.zero) land = -boat.transform.forward;
            At(by + land.normalized * 2, by + Vector3.up * 0.2f);
            Go(0.2f);
            Must(Looked() && Looked().kind == CampSpot.Kind.Boat, $"at the boat with {with}: looks at {Looked()}, {(by - player.transform.position).magnitude:0.0} m");
            Go(0.1f, use: true);
            if (with == "a lantern in the hand")
                {
                    Go(1); string why = Said(); bool kept = lantern.Busy;
                    if (kept) { walker.Pitch = 60; player.transform.Rotate(0, 180, 0); Go(0.2f); Go(1, use: true); }
                    var stood = lantern.lantern.position;
                    Must(Act(rower) == "None" && !lantern.Busy && stood.y - Ground(stood) < 0.25f && (!kept || why != ""), $"E looking at the boat does not leave the lantern in it, to hang over the water once it is gone: kept in the hand {kept}, \"{why}\", then turned round and down {!lantern.Busy}, {stood.y - Ground(stood):0.00} m over the ground");
                    break;
                }
            for (int i = 0; i < 60 * 15 && Act(rower) != "Row"; i++) Go(dt);
            Must(Act(rower) == "Row" && boat.Crewed, $"aboard after pushing off: {Act(rower)}, \"{Said()}\"");
            ahead = 1; Go(14); ahead = 0;
            Must((boat.transform.position - by).magnitude > 6, $"rowed {(boat.transform.position - by).magnitude:0.0} m");
            Go(3);
            Go(3, use: true);
            Must(Act(rower) == "Idle" && angler.enabled && camper.HandsFree, $"oars in: {Act(rower)}, rod in hand {angler.enabled}, laid {angler.Laid}, line {angler.Sim.LineLength:0.0} m, {angler.Sim.Fish}, \"{Said()}\"");
            Must(!angler.Laid && angler.Sim.LineLength < 1.3f && camper.FishInBag == 2, $"the line is in: {angler.Sim.LineLength:0.0} m, fish {camper.FishInBag}");

            if (with == "the float out")
            {
                // The keys of the oars while the hands are at the pouch.
                pouch.Put(Food.Worm); pouch.Put(Food.Caddis); pouch.Put(Food.Hopper);
                Go(1, tab: true);
                bool takes = (bool)typeof(Rower).GetProperty("CanRow", Own).GetValue(rower);
                Must(pouch.Open && !takes, $"the pouch open in the boat: W would take the oars {takes}");
                Go(1, tab: true);
                Must((bool)typeof(Rower).GetProperty("CanRow", Own).GetValue(rower), "and with it folded W takes them");
                // Written on the water, and taken up again.
                Save.Write(); var there = boat.transform.position; Save.Continue(); Go(1);
                Must(Act(rower) == "Idle" && boat.Crewed && (boat.transform.position - there).magnitude < 2 && camper.FishInBag == 2, $"taken up again in the boat: {Act(rower)}, {(boat.transform.position - there).magnitude:0.0} m off");
            }
            // Sitting at the edge, what stands ashore within reach.
            boat.Crewed = true; boat.Lay(new Pose(by - land.normalized * 0.3f, Quaternion.LookRotation(Vector3.Cross(land, Vector3.up)))); boat.Sim.Held = false; Go(0.5f); // side on to the shore
            var lit = lantern.lantern.position;
            var edge = boat.transform.position; for (int i = 0; i < 60 && (Ground(edge) < 0.06f || Vector3.Distance(edge, cam.transform.position) < 2.35f); i++) { edge += land.normalized * 0.05f; edge.y = Ground(edge); }
            edge.y = Ground(edge); lantern.lantern.position = edge; Physics.SyncTransforms();
            var see = edge + Vector3.up * 0.26f - cam.transform.position;
            player.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(see.x, see.z) * Mathf.Rad2Deg, 0); walker.Pitch = -Mathf.Atan2(see.y, new Vector2(see.x, see.z).magnitude) * Mathf.Rad2Deg;
            Go(0.1f);
            var reached = Looked();
            Go(1, use: true);
            Must(Act(rower) == "Idle" && !lantern.Busy, $"from the boat, {see.magnitude:0.0} m from the lantern ashore, looking at {(reached ? reached.kind.ToString() : "nothing")}: taken up {lantern.Busy}, {Act(rower)}");
            if (lantern.Busy) { Go(1, use: true); Debug.Log($"  and E again puts it down: {!lantern.Busy}, {lantern.lantern.position.y - Ground(lantern.lantern.position):0.00} m over the ground"); if (lantern.Busy) Call(lantern, "Drop", new Pose(lit, Quaternion.identity)); }
            lantern.lantern.position = lit; if (boat.Sim.Anchor != null) player.GetComponent<Anchoring>().Lift(""); Said();
            // Ashore again.
            Set(rower, "ashore", true);
            boat.Crewed = true; boat.Lay(new Pose(by - land.normalized * -0.2f, boat.home.rotation)); boat.Sim.Held = false; Call(rower, "TakeOars"); Go(2);
            Set(rower, "ashore", true);
            Go(8, use: true);
            Must(Act(rower) == "None" && !boat.Crewed, $"out: {Act(rower)}, \"{Said()}\"");
            Clean($"ashore after {with}");
        }

        // --- a handful of bait
        var things = (System.Collections.Generic.List<Food>)Get(pouch, "things");
        var lying = (System.Collections.Generic.List<Transform>)Get(pouch, "lying");
        var flying = (System.Collections.IList)Get(pouch, "flying");
        void Fill(params Food[] with) { if (pouch.Open) Go(1, tab: true); things.Clear(); things.AddRange(with); Set(pouch, "chosen", 0); At(lake, lake + new Vector3(-9, -0.5f, 0)); Call(angler, "NewRig"); Chum.Clear(); Go(1, tab: true); Said(); }
        bool Toss()
        {
            if ((Vector3?)typeof(Pouch).GetMethod("ChumAt", Own).Invoke(pouch, null) is not { } to) return false;
            int at = (int)Get(pouch, "chosen");
            foreach (var (f, v) in new (string, object)[] { ("tossing", 0f), ("tossed", things[at]), ("tossTo", to), ("tossFrom", cam.transform.position), ("pinchFrom", lying[at].position), ("tossOf", lying[at]) }) Set(pouch, f, v);
            return true;
        }
        Food Chosen() => things[(int)Get(pouch, "chosen")];
        Fill(Food.Worm, Food.Caddis, Food.Hopper);
        bool threw = Toss(); Go(0.1f); Go(0.05f, push: 1);
        var picked = Chosen(); Go(1.6f);
        Must(threw && things.Count == 2 && Chosen() == picked && flying.Count == 0 && Chum.Count > 1, $"the wheel turned while the hand is out: picked {picked}, afterwards {Chosen()}, {things.Count} left, {Chum.Count} bits in the water");
        Fill(Food.Worm);
        threw = Toss(); Go(1.6f);
        Must(threw && things.Count == 0 && pouch.Open && flying.Count == 0, $"the last bait thrown: {things.Count} left, open {pouch.Open}, offers \"{pouch.Offer(null)}\"");
        Go(0.1f, use: true); Go(0.1f, push: 1); Go(1, tab: true);
        Must(!pouch.Busy && camper.HandsFree, "and the empty cloth is folded");
        Fill(Food.Worm, Food.Worm);
        threw = Toss(); Go(0.2f); Go(0.6f, tab: true);
        Must(threw && things.Count == 2 && Chum.Count == 0 && camper.HandsFree && !(Transform)Get(pouch, "carried"), $"folded before it left: {things.Count} left, {Chum.Count} in the water");
        Fill(Food.Worm, Food.Worm);
        threw = Toss(); Go(0.4f); Go(0.42f, tab: true);
        int up = flying.Count;
        walker.HandsFull = true; Go(2);
        int hang = flying.Count;
        walker.HandsFull = false; Go(2);
        Must(up == 0 || hang == 0, $"the camera raised after a throw: {up} bits in the air, {hang} still there two seconds later");
        Fill(Food.Worm, Food.Worm);
        threw = Toss(); Go(0.45f);
        Save.Write(); Save.Continue(); Go(2);
        Debug.Log($"  written with bits in the air: {things.Count} of 1 left, {Chum.Count} in the water");
        if (pouch.Open) Go(1, tab: true);

        // --- dying with each thing in the hands
        foreach (string with in new[] { "nothing", "the rod laid", "the float out", "the lantern", "a log", "a handful half thrown", "the pouch open" })
        {
            things.Clear(); things.Add(Food.Worm); things.Add(Food.Worm);
            Call(angler, "NewRig");
            At(lake, lake + new Vector3(-9, -0.5f, 0)); Go(0.5f);
            if (with is "the rod laid" or "the float out") Throw(with == "the rod laid");
            if (with == "the lantern") { var lamp = lantern.lantern.position; At(lamp + new Vector3(0.9f, 0, 0.6f), lamp + Vector3.up * 0.15f); Go(0.1f); Go(1.2f, use: true); }
            if (with == "a log") { var wood = Object.FindObjectsByType<CampSpot>(FindObjectsSortMode.None).First(c => c.name == "Woodpile"); var at = wood.GetComponentInChildren<Collider>().bounds.center; At(at + new Vector3(1.2f, 0, 0), at); Go(0.1f); Go(1, use: true); }
            if (with is "a handful half thrown" or "the pouch open") Go(1, tab: true);
            if (with == "a handful half thrown") { Toss(); Go(0.2f); }
            bool lamped = lantern.Busy, logged = camper.HasLog;
            Said();
            int fish = camper.FishInBag, had = things.Count;
            falls.Camp = home; falls.Die();
            Go(6);
            string told = Said();
            Must(walker.enabled && body.enabled && falls.Darkness == 0 && (player.transform.position - home).magnitude < 0.3f && camper.FishInBag == fish && lantern.Busy == lamped && camper.HasLog == logged,
                $"dead with {with}: at the camp {(player.transform.position - home).magnitude:0.00}, fish {camper.FishInBag} of {fish}, baits {things.Count} of {had}, lantern {lantern.Busy} (was {lamped}), log {camper.HasLog} (was {logged}), pouch {pouch.Open}, laid {angler.Laid}, line {angler.Sim.LineLength:0.0} m, \"{told}\"");
            if (lantern.Busy) { walker.Pitch = 50; Go(0.2f); Go(1, use: true); Must(!lantern.Busy, $"the lantern can be put down there: {lantern.lantern.position - player.transform.position}"); }
            if (camper.HasLog) Go(0.5f, use: true);
            if (pouch.Open) Go(1, tab: true);
            Go(1);
            Must(camper.HandsFree && angler.enabled, $"then the hands are free: {camper.HandsFree}, rod {angler.enabled}");
        }

        // What of the camp lies within reach of one who sits in the boat.
        foreach (var spot in Object.FindObjectsByType<CampSpot>(FindObjectsSortMode.None))
            foreach (var c in spot.GetComponentsInChildren<Collider>())
            {
                var b = c.bounds.center; float near = 99;
                for (int i = 0; i < 72; i++) for (float r = 0; r < 6; r += 0.5f) { var p = b + Quaternion.Euler(0, i * 5, 0) * Vector3.forward * r; if (Ground(p) < -0.25f) near = Mathf.Min(near, r); }
                if (near < 2.6f && spot.kind != CampSpot.Kind.Boat) Debug.Log($"  within reach of the boat: {spot.kind} {spot.name} at {b}, {near:0.0} m from water a boat floats on");
            }
        Debug.Log(wrong == 0 ? "CROSSES OK" : $"CROSSES WRONG {wrong}");
    }); }

    /// No fish that is on goes without a word: Q and the oars while one has the fly in its mouth, and a deadly fall with one hooked. Logs UNSAID OK or UNSAID WRONG.
    public static void Unsaid() => Run("unsaid", 11, () =>
    {
        int wrong = 0;
        void Must(bool so, string what) { if (!so) wrong++; Debug.Log($"{(so ? "ok   " : "WRONG")} {what}"); }
        var said = Object.FindObjectsByType<Hint>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
        string Note() => (said ? said : said = Object.FindAnyObjectByType<Hint>()) ? Of<string>(said, "note") : "";
        void Set(object on, string field, object to) => on.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(on, to);
        var trout = Species.Of("무지개송어");
        var foot = new Vector3(993.14f, 0, 99.06f);
        var out_ = new Vector3(-0.26f, 0, 0.97f);

        // A fish with the fly in its mouth, not struck yet.
        Stand(foot, foot + out_ * 10);
        angler.TakeUp(Tackle.Fly, true);
        for (int i = 0; i < 60; i++) Step();
        var rods = player.GetComponent<Rods>();
        Call(rods, "Awake");
        Set(rods, "spare", (int)Tackle.Float);
        var rower = player.AddComponent<Rower>();
        Set(rower, "angler", angler);
        bool Loose() => (bool)typeof(Rower).GetProperty("Loose", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(rower);
        Must(Loose(), "nothing on: the oars can be taken");
        Call(angler, "Be", trout, 1f);
        Set(angler, "comer", trout);
        Set(angler, "might", 15f);
        var chase = new Chase(angler.FlyCast.Fly, angler.FlyCast.Fly, true, 1, true);
        typeof(Chase).GetProperty("State").SetValue(chase, ChaseState.Taken);
        Set(angler, "chase", chase);
        Hint.Say("");
        rods.Swap();
        Must(angler.Pursuit == chase && chase.State == ChaseState.Taken && angler.Way == Tackle.Fly && angler.Idle, "Q while the fish has the fly: it keeps it, and the rod stays");
        Must(Note() == "먼저 오른쪽 버튼으로 줄을 감아 들이세요", $"and says why: \"{Note()}\"");
        Must(!Loose(), "nor are the oars taken");
        Call(angler, "Lose");
        Set(angler, "parting", 0f); // it is not seen to swim off: its body was never set up here
        Must(Loose(), "the fish gone, the oars can be taken again");
        rods.Swap();
        for (int i = 0; i < 90; i++) Step();
        Must(angler.Way == Tackle.Float, $"and Q changes the rod: {angler.Way}");

        // Dead of a fall, with a fish on and without.
        var falls = player.GetComponent<Falls>();
        falls.Setup();
        foreach (var had in new[] { FishState.Hooked, FishState.Landed, FishState.None })
        {
            bool fish = had != FishState.None;
            Stand(foot, foot + out_ * 10);
            angler.TakeUp(Tackle.Float, true);
            for (int i = 0; i < 60; i++) Step();
            if (fish) { Call(angler, "Be", trout, 1.5f); angler.Sim.Hook(angler.Sim.FloatPosition + out_ * 8 + Vector3.down, 1.5f, 24, trout.nature); for (int i = 0; i < 30; i++) Step(); }
            if (had == FishState.Landed) for (int i = 0; i < 60 * 40 && !(angler.Holding && angler.Lifted >= 1); i++) { if (angler.Fighting) typeof(FishingSim).GetProperty("Stamina").SetValue(angler.Sim, 0.05f); angler.Reel = angler.Fighting; Step(); }
            int noted = Angler.Catches.Count;
            Must(angler.Sim.Fish == had, $"before the fall: {angler.Sim.Fish}");
            Hint.Say("");
            falls.Camp = foot + new Vector3(40, 2, 0);
            falls.Die();
            string words = ""; float at = -1, dark = 1, t = 0; int times = 0;
            for (; t < 8; t += 1 / 60f)
            {
                falls.Tick(1 / 60f); Step();
                if (Note() == "") continue;
                if (at < 0) (at, dark) = (t, falls.Darkness);
                if (Note().StartsWith("넘어지며")) { times++; words = Note(); Hint.Say(""); }
            }
            if (fish) Must(times == 1 && words == (had == FishState.Hooked ? "넘어지며 물고기를 놓쳤다" : "넘어지며 들고 있던 물고기를 놓쳤다") && dark <= 0.3f && angler.Sim.Fish == FishState.None && Angler.Catches.Count == noted, $"awake at the camp, told {times} times, at {at:0.0} s, dark {dark:0.00}: \"{words}\"");
            else Must(Note() == "", $"nothing was on: nothing new is said: \"{Note()}\"");
        }
        Debug.Log(wrong == 0 ? "UNSAID OK" : $"UNSAID WRONG {wrong}");
    });

    /// A journey taken up at night with the rod put away: the angler is off from the first frame and its Start never ran. Taking a rod from
    /// the rest (Rods.Use, Q) calls Change then; at 23:00 that was a NullReference in Angler.Change (Sim). Logs CHANGE OK or the exception.
    public static void ChangeBeforeStart()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        player = GameObject.Find("Player");
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        foreach (var old in new Component[] { player.GetComponent<Baiting>(), player.GetComponent<Rods>(), player.GetComponent<Hands>() }) if (old) Object.DestroyImmediate(old);
        BodyBuilder.Add(player, ground);
        TackleBuilder.Add(player, ground);
        Object.FindAnyObjectByType<Day>()?.Show(23);
        angler = player.GetComponent<Angler>();
        angler.enabled = false; // as Camper leaves it with the hands empty; Start not called
        try
        {
            bool took = angler.Change(Tackle.Fly);
            Debug.Log($"CHANGE OK: took {took}, sim {angler.Sim != null}, way {angler.Way}");
        }
        catch (Exception e) { Debug.Log("CHANGE FAILED " + e); }
    }
}
