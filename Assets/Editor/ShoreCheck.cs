using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// The fishing places from an angler's eye height, without play mode, in a new folder Logs/shore/NN. The saved scene is not changed.
/// Tools/unity.sh ShoreCheck.Lake "SHORE SEEN", and the same with Running (brook, plunge pool, tarn).
public static class ShoreCheck
{
    static Terrain ground;
    static float Y(Vector2 p) => ground.SampleHeight(new Vector3(p.x, 0, p.y)) + ground.transform.position.y;

    static Vector3 On(Vector2 p, float up = 1.65f)
    {
        float y = Y(p);
        if (Physics.Raycast(new Vector3(p.x, y + 2, p.y), Vector3.down, out var hit, 4) && hit.collider is not CharacterController) y = Mathf.Max(y, hit.point.y);
        return new Vector3(p.x, y + up, p.y);
    }

    static Vector2 Fall(Vector2 p) => new Vector2(Y(p - Vector2.right * 3) - Y(p + Vector2.right * 3), Y(p - Vector2.up * 3) - Y(p + Vector2.up * 3)).normalized;
    static Vector2 Edge(Vector2 p) { for (int i = 0; i < 400 && Mathf.Abs(Y(p)) > 0.05f; i++) p += Fall(p) * (Y(p) > 0 ? 0.15f : -0.15f); return p; }

    public static void Lake() => Look("feet", "along", "fir", "wrack", "drift");
    public static void Running() => Look("block", "rim", "plunge", "tarn", "tarnedge");
    public static void Timber() => Look("wood", "fir", "bay", "wood-evening");
    public static void Pool() => Look("plunge", "foot", "outflow", "spray", "foot-evening");
    /// A dark box 45 cm long and a white one, 15 cm down and 4 m from the eye: the dark one must be seen by day. After the @ the water's absorptionDistance to try.
    public static void Boxes() => Look("tarnbox", "pondbox@12", "sunkbox");
    /// The lake where clear water shows the bed.
    public static void Clear() => Look("feet", "along", "bay", "feet-evening", "along-evening");
    /// Low light, when most people fish.
    public static void Evening() => Look("feet-evening", "along-evening", "block-evening", "glide-evening", "tarn-evening");

    /// The player's own body along the camp's shore, both ways, at the water and further up, first without what ShoreBuilder adds and then with it.
    public static void Walk()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        Rebuilt();
        var player = GameObject.Find("Player").transform;
        var body = player.GetComponent<CharacterController>();
        var home = new Vector2(player.position.x, player.position.z);
        var added = GameObject.Find("Shore").GetComponentsInChildren<Collider>();
        int before = 0, after = 0;
        foreach (bool dressed in new[] { false, true })
        {
            foreach (var c in added) c.enabled = dressed;
            Physics.SyncTransforms();
            foreach (float inland in new[] { 0.5f, 1.5f, 2.5f, 3.5f, 5 })
                foreach (int way in new[] { 1, -1 })
                {
                    var line = new System.Collections.Generic.List<Vector2>();
                    for (var p = Edge(home); line.Count < 100; p = Edge(p + new Vector2(Fall(p).y, -Fall(p).x) * way)) line.Add(p - Fall(p) * inland);
                    void Put(Vector2 p) { body.enabled = false; player.position = On(p, 0.1f); body.enabled = true; }
                    Put(line[0]);
                    float fall = 0;
                    for (int i = 1; i < line.Count; i++)
                        for (int step = 0; ; step++)
                        {
                            var to = line[i] - new Vector2(player.position.x, player.position.z);
                            if (to.magnitude < 0.6f) break;
                            if (step > 75)
                            {
                                if (dressed) after++; else before++;
                                Debug.Log($"SHORE stuck {(dressed ? "with" : "without")} at {player.position}, {inland} m up, touching {string.Join(", ", Physics.OverlapCapsule(player.position + Vector3.up * 0.3f, player.position + Vector3.up * 1.4f, 0.55f).Select(c => c.name))}");
                                Put(line[i]);
                                break;
                            }
                            fall = body.isGrounded ? -2 : fall - 9.81f / 30;
                            body.Move(new Vector3(to.normalized.x * 2.4f, fall, to.normalized.y * 2.4f) / 30);
                        }
                }
        }
        Debug.Log($"SHORE WALKED {added.Length} new colliders, stuck {before} times without them, {after} with");
    }

    static (Vector3 from, Vector3 to) View(string name)
    {
        name = name.Split('@')[0];
        var player = GameObject.Find("Player").transform.position;
        var shore = Edge(new Vector2(player.x, player.z));
        var fall = Fall(shore);
        var side = new Vector2(fall.y, -fall.x);
        Vector3 Water(Vector2 p, float level = 0) => new(p.x, level, p.y);
        (Vector3, Vector3) Brookside(Vector2 target, float back, float bank)
        {
            var k = Brook.Down.OrderBy(d => (d.at - target).sqrMagnitude).First();
            var n = Brook.Down.First(d => d.s >= k.s + back);
            var stand = n.at + new Vector2(n.along.y, -n.along.x) * (bank * (n.half + 0.5f));
            return (On(stand), Water(target, k.level));
        }
        // From the first dry place on the way out of the water, 4 m along the line of sight.
        (Vector3, Vector3) Box(Vector2 dry, Vector2 middle, float level)
        {
            var p = middle;
            var way = (dry - middle).normalized;
            while (Y(p) < level + 0.02f) p += way * 0.1f;
            var eye = On(p);
            float down = eye.y - level + 0.15f;
            var at = Water(p - way * Mathf.Sqrt(16 - down * down), level - 0.15f);
            Debug.Log($"SHORE box over {level - Y(new Vector2(at.x, at.z)):0.00} m of water, eye {eye.y - level:0.00} m above it");
            return (eye, at);
        }
        switch (name)
        {
            case "wood": // the fallen tree nearest to the camp, from where one fishes
                var log = GameObject.Find("Lake").scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<LODGroup>()).Where(g => g.name.StartsWith("dead_fir")).OrderBy(g => (g.transform.position - player).sqrMagnitude).First();
                return (On(shore), log.transform.TransformPoint(Vector3.up * 5));
            case "bay": // the nearest dry shore
                var b = Enumerable.Range(0, 36).Select(i => { var w = new Vector2(Mathf.Cos(i * 10 * Mathf.Deg2Rad), Mathf.Sin(i * 10 * Mathf.Deg2Rad)); float d = 0; while (d < 90 && Y(Sites.Bay + w * d) < 0.1f) d += 0.5f; return (d, at: Sites.Bay + w * d); }).OrderBy(x => x.d).First().at;
                return (On(b), Water(Sites.Bay));
            case "group": case "groupafar": // where large stones lie together, nearest to the camp but not at the boat
                var heap = ShoreBuilder.Grouped.OrderBy(g => (g - player).sqrMagnitude).First(g => (g - Object.FindAnyObjectByType<Boat>().home.position).magnitude > 8);
                var h = new Vector2(heap.x, heap.z); var hf = Fall(h); var along = new Vector2(hf.y, -hf.x);
                return (On(Edge(h - along * (name == "group" ? 3 : 8)) - hf * 1.2f), heap);
            case "front": return (new Vector3(1165.64f, 50.7f, -463.92f), new Vector3(1165.64f, 50.7f, -463.92f) + Quaternion.Euler(10, 10, 0) * Vector3.forward);
            case "coming": return (On(shore), Water(shore + fall * 60) + Vector3.up * 1.7f);
            case "reeds": return (new Vector3(1027.57f, 1.14f, 44.5f), new Vector3(1020.71f, 0.3f, 37.64f));
            case "bow": // from a boat, away from the evening sun
                var boat = Water(shore + fall * 60, 1.7f);
                var sun = Day.ToSun(41.3);
                return (boat, boat + new Vector3(-sun.x, 0.25f, -sun.z));
            case "camp": return (On(shore - fall * 1.5f), Water(shore + fall * 14));
            case "feet": return (On(shore), Water(shore + fall * 3.2f));
            case "fir":
                var butt = Edge(shore + side * 14); // about where LiesBuilder lets the first fir fall
                return (On(Edge(shore + side * 8)), Water(butt + Fall(butt) * 4));
            case "along": return (On(shore - fall * 0.5f), Water(Edge(shore - side * 9)));
            case "cove": var c = Edge(new Vector2(1032, -2)); return (On(c), Water(c + Fall(c) * 5));
            case "block": return Brookside(StreamBuilder.Blocks[StreamBuilder.Blocks.Count / 2], 4, 1);
            case "glide": return Brookside(Brook.Down.First(d => d.s >= 357).at, 12, 1);
            case "rim": var r = Brook.Place(9.6f, 13.5f); return (On(r), Water(Brook.Place(4, 11), Brook.Floor));
            case "plunge": var q = Brook.Place(3.5f, Brook.PoolOut + Brook.PoolLong + 0.6f); return (On(q), Water(Brook.Place(0, 7), Brook.Floor));
            case "tarnbox": return Box(TarnBuilder.Camp, Tarn.Centre, Tarn.Level);
            case "pondbox": return Box(Sites.Pond + new Vector2(-7, -14), Sites.Pond, Sites.PondLevel);
            case "sunkbox": return Box(Brook.Place(-6, 20), Brook.Place(4, 14.5f), Brook.Floor);
            case "foot": return (On(Brook.Place(-9, 16.5f)), Water(Brook.Place(0, Brook.Landing), Brook.Floor));
            case "outflow": var o = Brook.Place(-3.5f, Brook.PoolOut + Brook.PoolLong + 1); return (On(o), Water(Brook.Place(-0.5f, Brook.PoolOut + Brook.PoolLong - 1.5f), Brook.Floor));
            case "edge": return (On(Brook.Place(-9.6f, 15.5f)), Water(Brook.Place(-6.5f, 14), Brook.Floor));
            case "spray": var w = Brook.Place(4, Brook.PoolOut + 5); return (new Vector3(w.x, Brook.Floor + 1.7f, w.y), Water(Brook.Place(-6, 1), Brook.Floor + 3));
            case "tarn":
                var t = TarnBuilder.Camp;
                while (Tarn.Out(t) > -0.2f) t += (Tarn.Centre - TarnBuilder.Camp).normalized * 0.1f;
                return (On(t), Water(t + (Tarn.Centre - t).normalized * 5, Tarn.Level));
        }
        // Down at what lies on the shore, nearest to the camp.
        if (name is "wrack" or "drift" or "tarnedge")
        {
            Vector3 middle = name == "tarnedge" ? new Vector3(TarnBuilder.Camp.x, Tarn.Level, TarnBuilder.Camp.y) : player;
            var what = GameObject.Find("Shore").GetComponentsInChildren<MeshRenderer>().Where(r => name == "drift" ? r.name.StartsWith("drift") : r.name == (name == "wrack" ? "wrack" : "cobbles")).Where(r => (r.bounds.center - middle).magnitude < 70)
                .OrderByDescending(r => name == "drift" ? r.bounds.size.magnitude : r.GetComponent<MeshFilter>().sharedMesh.vertexCount).First();
            var at = name == "drift" ? what.bounds.center : what.GetComponent<MeshFilter>().sharedMesh.vertices.OrderBy(v => (v - what.bounds.center).sqrMagnitude).First();
            var out_ = Fall(new Vector2(at.x, at.z));
            return (On(new Vector2(at.x, at.z) - out_ * 2.2f - new Vector2(out_.y, -out_.x)), at);
        }
        throw new System.ArgumentException(name);
    }

    /// What this check is about once more on the saved world, which may be older than the code.
    static void Rebuilt()
    {
        StreamBuilder.Again(ground);
        Object.DestroyImmediate(GameObject.Find("Foam lane"));
        var home = GameObject.Find("Player").transform.position;
        LiesBuilder.FoamAgain(ground, Edge(new Vector2(home.x, home.z)));
        Felled();
        ShoreBuilder.Add(GameObject.Find("Player"), ground);
    }

    /// The saved trees hold cut copies of the model as it was: cut the present one the same way.
    static void Felled()
    {
        foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(g => g.name.StartsWith("dead_fir")))
        {
            var parts = g.GetComponentsInChildren<MeshFilter>();
            var now = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Places/{g.name}.fbx").GetComponentsInChildren<MeshFilter>();
            int at = parts[0].sharedMesh.name.IndexOf("_dead_fir");
            string name = at > 0 ? parts[0].sharedMesh.name[..at] : null;
            foreach (var f in parts) f.sharedMesh = now.First(m => m.name == f.name.Replace("_shadow", "_LOD")).sharedMesh;
            if (name == null) continue;
            LiesBuilder.Soaked(g.gameObject, name);
            Object.DestroyImmediate(g.transform.parent.Cast<Transform>().Last(t => t.name == "Root plate").gameObject);
        }
    }

    /// The way round the pool and behind the fall, with ground, wall and stones as the code makes them now.
    public static void Fallside()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        Rebuilt();
        FixesCheck.BehindFall();
    }

    /// The rain's curtain just past the plunge pool, and coming over the lake; one picture in a run, or it would hang there twice.
    public static void Front() => Look("front-rain");
    public static void Coming() => Look("coming-rain");
    public static void LightNet() => Look("feet", "along", "bay", "tarnedge", "feet-evening");
    public static void Cobbles() => Look("along", "group", "groupafar", "bay", "group-evening");

    /// The same place at several moments, all on one sheet, read left to right and down.
    public static void Pass() => Strip("coming-rain", 35.3, 35.7, 36.1, 36.7);
    /// The minutes in which it reaches the camp.
    public static void Reach() => Strip("coming-rain", 36.7, 36.95, 37.1, 37.4);
    public static void Bow() => Strip("bow-rain", 40.7, 40.9, 41.1, 41.2, 41.3, 41.5, 41.8, 42.2);
    /// Without the curtain and with it, then with the lantern in the hand with it and without it; the last two at the end of the rain.
    public static void Night()
    {
        // The night on which the rain lasts longest after the time looked at.
        int day = Enumerable.Range(2, 200).Where(d => Weather.At(d * 24 + 21.5).Rain > 0.7f).OrderByDescending(d => { var s = Weather.Near(d * 24 + 21.5); return s.Start + s.Long - d * 24; }).First();
        var spell = Weather.Near(day * 24 + 21.5);
        double end = spell.Start + spell.Long, full = day * 24 + 21.5;
        Debug.Log($"SHORE night of day {day}, rain {spell.Start:0.00} to {end:0.00}, {Weather.At(full).Rain:0.00} at the time looked at");
        Strip("coming-night-rain", full, full, full, full, end - 0.2, end + 0.3);
    }
    /// A quarter of a second apart.
    public static void NetLake() => Strip("feet", 13, 13, 13, 13, 13, 13, 13, 13);
    /// The last three: a low sun, rain, night. Without the sun there must be no net.
    public static void NetBrook() => Strip("block", 13, 13, 13, 13, 13, 18, 38.8, 47);

    /// Rain on the open lake from the reeds: afternoon, early morning, night, and the morning a little later.
    public static void Matte() => Strip("reeds-wet-rain", 38.8, 222.5, 1581.5, 222.9);

    public static void MatteNoon() => Strip("reeds-wet-rain", 38.8);
    public static void MatteDawn() => Strip("reeds-wet-rain", 222.5);
    public static void MatteNight() => Strip("reeds-wet-rain", 1581.5);

    /// The tarn, on which the curtain lays no grey.
    public static void TarnNoon() => Strip("tarn-wet-rain", 38.8);
    public static void TarnDawn() => Strip("tarn-wet-rain", 222.5);
    public static void TarnClear() => Strip("tarn", Enumerable.Range(2, 200).Select(d => d * 24 + 6.5).First(c => Weather.At(c).Cloud < 0.05f && Weather.At(c).Rain == 0));

    static double[] moments;
    static void Strip(string name, params double[] hours)
    {
        moments = hours;
        Look(Enumerable.Range(0, hours.Length).Select(i => $"{name}#{i}").ToArray());
    }

    static void Look(params string[] names)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        const BindingFlags hidden = (BindingFlags)36;
        var player = GameObject.Find("Player");
        Rebuilt();
        Object.FindAnyObjectByType<Trees>().Spawn();
        Object.FindAnyObjectByType<Tarn>().water.enabled = names.Any(n => n.Contains("tarn"));
        Physics.SyncTransforms();
        var cover = Object.FindAnyObjectByType<GroundCover>();
        typeof(GroundCover).GetMethod("Start", hidden).Invoke(cover, null);
        var grow = typeof(GroundCover).GetMethod("LateUpdate", hidden);
        var shallows = Object.FindAnyObjectByType<Shallows>();
        // What the fall's and the wall's shaders are told when the game starts: without it the wall is black.
        var fall = Object.FindAnyObjectByType<Stream>();
        var fire = Object.FindAnyObjectByType<Campfire>();
        void Tell(object on, string what, params object[] with) => on.GetType().GetMethod(what, hidden | BindingFlags.Public).Invoke(on, with);
        Tell(fire, "Begin");
        Tell(fall, "Start");
        var cam = Camera.main;
        var views = names.ToDictionary(n => n, n => View(n.Split('-', '#')[0]));
        foreach (Transform child in cam.transform.Cast<Transform>().ToArray()) child.gameObject.SetActive(false);
        foreach (var r in player.GetComponentsInChildren<Renderer>()) r.enabled = false;
        Shader.SetGlobalVector("_ShallowsHull", new Vector4(1e6f, 1e6f, 0, 1));
        var rt = cam.targetTexture = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        cam.fieldOfView = 65;
        string folder;
        int n = 1;
        while (Directory.Exists(folder = $"Logs/shore/{n:00}")) n++;
        Directory.CreateDirectory(folder);
        // Asked for once: no frame ends here, and what is asked for again would be painted over itself until water and mist are a wall.
        Shader.SetGlobalVector("_FallWind", new Vector4(1, 0.4f));
        if (names.Any(n => n[0] is 'p' or 'r' or 'o' or 's' or 'e' or 'f' && !n.StartsWith("feet"))) Tell(fall, "Draw", 20f);
        var sheet = moments == null ? null : new Texture2D(1600, 450 * ((moments.Length + 1) / 2), TextureFormat.RGB24, false);
        double shot = 0;
        foreach (var full in names)
        {
            string name = full.Split('#')[0];
            int turn = moments == null ? 0 : System.Array.IndexOf(names, full);
            var (from, to) = views[full];
            player.transform.position = from - Vector3.up * 1.65f;
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            var waters = Object.FindObjectsByType<WaterSurface>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            waters.First(w => w.name == "Lake").absorptionDistance = 12; // as WorldBuilder has it, the saved world may be older
            if (name.Contains('@')) waters.First(w => w.name == (name[0] == 't' ? "Tarn water" : "Mirror pond")).absorptionDistance = float.Parse(name.Split('@')[1]);
            var boxes = new GameObject("Boxes");
            if (name.Contains("box"))
                foreach (float aside in new[] { -0.4f, 0.4f })
                {
                    var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    box.transform.SetParent(boxes.transform);
                    box.transform.SetPositionAndRotation(to + cam.transform.right * aside, Quaternion.Euler(0, cam.transform.eulerAngles.y, 0));
                    box.transform.localScale = new Vector3(0.45f, 0.1f, 0.09f);
                    var m = new Material(Shader.Find("HDRP/Lit"));
                    m.SetColor("_BaseColor", aside < 0 ? new Color(0.03f, 0.03f, 0.03f) : Color.white);
                    box.GetComponent<Renderer>().sharedMaterial = m;
                }
            Object.FindAnyObjectByType<Day>().Show(moments != null ? moments[turn] : name == "front-rain" ? 36.68 : name == "coming-rain" ? 35 : name.EndsWith("evening") ? 18 : 13);
            var profile = Object.FindAnyObjectByType<Wind>().GetComponent<Volume>().profile;
            if (profile.TryGet(out Exposure exposure)) exposure.adaptationMode.Override(AdaptationMode.Fixed);
            if (profile.TryGet(out Fog fog)) Heights.Sea(fog, from.y);
            Tell(fire, "LightSmoke", 0f);
            if (name.EndsWith("rain"))
            {
                var rain = Object.FindAnyObjectByType<Rain>();
                typeof(Rain).GetField("eye", hidden).SetValue(rain, cam.transform);
                var at = ground.transform.position;
                Shader.SetGlobalTexture("_GroundHeights", ground.terrainData.heightmapTexture);
                Shader.SetGlobalVector("_GroundPlace", new Vector4(at.x, at.z, ground.terrainData.size.x, at.y));
                var spell = Weather.Near(Day.Clock);
                bool night = name.Contains("night");
                if (turn == 0 && (night || name.Contains("wet")))
                {
                    rain.puddle = new Material(rain.puddle);
                    Tell(rain, "Awake");
                    for (int i = 0; i < 20; i++) Tell(rain, "Chart", from);
                    Tell(rain, "Update");
                }
                else if (turn == 0) Tell(rain, "Veil", Weather.Now);
                var sky = Weather.Now;
                Shader.SetGlobalVector("_Rain", new Vector4(sky.Rain, sky.Puddles, sky.Drip, sky.Steam));
                Shader.SetGlobalFloat("_Wetness", sky.Wet);
                Debug.Log($"SHORE rain {sky.Rain:0.00}, cloud {sky.Cloud:0.00}, sun {sky.Sun:0.000}");
                Shader.SetGlobalVector("_Spell", new Vector4(night && (turn is 0 or 3) ? -100 : (float)(Day.Clock - spell.Start), spell.Long, spell.Strength, Weather.Now.Steam));
                if (night && (turn is 2 or 3))
                {
                    var lantern = Object.FindAnyObjectByType<Lantern>();
                    typeof(Lantern).GetField("carried", hidden).SetValue(lantern, true);
                    var hang = Quaternion.Euler(0, 20, 0);
                    lantern.lantern.SetPositionAndRotation(cam.transform.TransformPoint(new Vector3(-0.3f, -0.4f, 0.62f)), Quaternion.Euler(0, cam.transform.eulerAngles.y, 0) * hang);
                    foreach (var r in lantern.lantern.GetComponentsInChildren<Renderer>()) r.enabled = true;
                    Tell(lantern, "Light", true);
                }
                else if (night) Tell(Object.FindAnyObjectByType<Lantern>(), "Light", false);
            }
            if (moments == null || moments.Length <= 4) MirrorBuilder.Take(cam); // without it, in a strip of several hours, still water is browner under cloud than in the game
            Tell(fall, "Light", true);
            var plants = ShallowsCheck.Plant(shallows, from);
            if (turn > 0 && moments[turn] != moments[turn - 1]) HDCamera.GetOrCreate(cam).Reset(); // day's light left in the history glows at night
            for (int i = turn == 0 ? 0 : moments[turn] != moments[turn - 1] || name.EndsWith("rain") ? 14 : 27; i < 28 || moments != null && !name.EndsWith("rain") && turn > 0 && Time.realtimeSinceStartupAsDouble < shot + 0.2; i++)
            {
                // The game makes the light of the sky anew twice a second. Here no time passes: without asking, all shade is black.
                if (i < 24 || turn > 0) (RenderPipelineManager.currentPipeline as HDRenderPipeline)?.RequestSkyEnvironmentUpdate();
                float time = moments == null ? 37 + i / 60f : 30 + Time.realtimeSinceStartup;
                Shader.SetGlobalVector("_Brook", new Vector4(0.85f, time, time * 0.85f, 0));
                grow.Invoke(cover, null);
                cam.Render();
                if (i % 8 == 7) player.GetComponent<Bounce>().Refresh(); // the boat's own light, which play asks for four times a second
            }
            shot = Time.realtimeSinceStartupAsDouble;
            Object.DestroyImmediate(plants);
            Object.DestroyImmediate(boxes);
            RenderTexture.active = rt;
            image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes($"{folder}/{full.Replace('#', '_')}.jpg", image.EncodeToJPG(92));
            if (sheet)
            {
                var small = RenderTexture.GetTemporary(800, 450, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(rt, small);
                sheet.ReadPixels(new Rect(0, 0, 800, 450), turn % 2 * 800, sheet.height - 450 * (turn / 2 + 1));
                RenderTexture.active = null;
                RenderTexture.ReleaseTemporary(small);
                File.WriteAllBytes($"{folder}/sheet.jpg", sheet.EncodeToJPG(92));
            }
            Debug.Log($"SHORE {name} from {from} to {to}, yaw {cam.transform.eulerAngles.y:0}, clock {Day.Clock:0.00}, at {shot:0.00} s");
        }
        Debug.Log("SHORE SEEN " + Path.GetFullPath(folder));
    }
}
