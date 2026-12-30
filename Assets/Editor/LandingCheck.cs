using UnityEditor;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// Fish in the hands without play mode, in a new folder Logs/landing/NN. The scene is not saved, and may be older than the code.
/// Tools/unity.sh LandingCheck.Hold "LANDING SEEN": big ones on the bank and in the boat, letting go, the smelt. LandingCheck.Water: what the lake mirrors when the hour leaps.
public static class LandingCheck
{
    const BindingFlags Own = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static Camera cam;
    static RenderTexture rt;
    static Angler angler;
    static Hands hands;
    static GameObject player;
    static Terrain ground;
    static string folder;

    static float Ground(Vector3 p) => ground.SampleHeight(p) + ground.transform.position.y;
    static void Set(object on, string field, object to) => on.GetType().GetField(field, Own).SetValue(on, to);
    static T Of<T>(object on, string field) => (T)on.GetType().GetField(field, Own).GetValue(on);

    static FoamLane lane;
    static void Open(double hour)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        player = GameObject.Find("Player");
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        foreach (var old in new Component[] { player.GetComponent<Baiting>(), player.GetComponent<Rods>(), player.GetComponent<Hands>() }) if (old) Object.DestroyImmediate(old);
        System.Array.Resize(ref player.GetComponent<Camper>().roasts, 0); // the saved ones may hold materials that are no more
        BodyBuilder.Add(player, ground);
        try { TackleBuilder.Add(player, ground); }
        catch (System.ArgumentOutOfRangeException) { Debug.Log("The saved scene's ground is older than the code: the tarn's rill is left out"); } // it comes last, the tackle is on by then
        Object.FindAnyObjectByType<Trees>().Spawn();
        Object.FindAnyObjectByType<Day>().Show(hour);
        Physics.SyncTransforms();
        cam = Camera.main;
        Settings.Apply(); // the sun's near shadow map as sharp as in the game: without it no hand and no fish cast a shadow in these pictures (HandsCheck)
        GameObject.Find("Lake").GetComponent<UnityEngine.Rendering.HighDefinition.WaterSurface>().absorptionDistance = 12; // as WorldBuilder now builds it; the saved scene may be older
        rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        int n = 1;
        while (Directory.Exists(folder = $"Logs/landing/{n:00}")) n++;
        Directory.CreateDirectory(folder);
        angler = player.GetComponent<Angler>();
        hands = player.GetComponent<Hands>();
        angler.bot = true;
        Object.FindAnyObjectByType<Wildlife>().Begin();
        typeof(Angler).GetMethod("Start", Own).Invoke(angler, null);
        hands.Setup();
        var p = player.transform.position;
        while (Ground(p) > -0.1f) p.x -= 0.2f;
        p.y = Ground(p);
        player.transform.SetPositionAndRotation(p, Quaternion.Euler(0, -60, 0));
        foreach (var w in Object.FindObjectsByType<UnityEngine.Rendering.HighDefinition.WaterSurface>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            foreach (var r in w.meshRenderers) if (r && r.TryGetComponent(out MeshFilter shape) && !shape.sharedMesh) { shape.sharedMesh = new Mesh(); Debug.Log("LANDING no mesh for " + w.name); } // made by the world build only; without one HDRP throws and every picture stays empty
        cam.transform.localRotation = Quaternion.Euler(6, 0, 0);
        lane = Object.FindAnyObjectByType<FoamLane>(); // else it lies as saved, a whitish patch on the water before the feet
        if (lane) typeof(FoamLane).GetMethod("OnEnable", Own).Invoke(lane, null);
        Step(1);
    }

    static void Step(float seconds) { for (float t = 0; t < seconds; t += 1 / 60f) 
        {
            angler.Tick(1 / 60f);
            if (lane) lane.Tick(1 / 60f);
            if (angler.Kneeling) cam.transform.localRotation = Quaternion.Euler(player.GetComponent<Walker>().Pitch, 0, 0); // Walker does this in play
            hands.Draw(1 / 60f);
        }
    }

    static void Shot(string name, int frames = 24, float lens = 60)
    {
        cam.targetTexture = rt;
        cam.fieldOfView = lens;
        BodyCheck.Render(cam, frames);
        RenderTexture.active = rt;
        var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        File.WriteAllBytes($"{folder}/{name}.jpg", image.EncodeToJPG(92));
        Object.DestroyImmediate(image);
        RenderTexture.active = null;
    }

    /// As if it had just been drawn to the feet.
    static void Land(string kind, float kg, float wait)
    {
        typeof(Angler).GetMethod("NewRig", Own).Invoke(angler, null);
        var who = Species.Of(kind);
        Set(angler, "kind", kind);
        Set(angler, "kg", kg);
        Of<Fish>(angler, "fish").gameObject.SetActive(false);
        Set(angler, "fish", Of<Fish[]>(angler, "shoal")[System.Array.IndexOf(Species.Models, who.model)]);
        Set(angler, "over", 1e9f);
        Angler.Catches.Add(new Catch { kind = kind, kg = kg, released = who.spared });
        Set(angler.Sim, "mass", kg); Set(angler.Sim, "strength", 10 * kg);
        Set(angler.Sim, "fish", Of<object>(angler.Sim, "hook")); // it hangs there, or the line would break
        typeof(FishingSim).GetProperty("Fish").SetValue(angler.Sim, FishState.Landed);
        Set(angler, "air", 0f); // the Landed event does this in play
        Step(wait);
        var fish = Of<Fish>(angler, "fish");
        Debug.Log($"LANDED {kind} {kg} kg, {fish.Length:0.00} m, big {angler.Big}, carried {angler.Carried:0.0}, stem {cam.transform.InverseTransformPoint(angler.Stem.position)}, belly {cam.transform.InverseTransformPoint(angler.Cradle)}");
    }

    /// When the fish leaves the hands, counted from Release: longer for a big one, a spent one, one freed of its hook before the eyes.
    static float Leaves => (float)typeof(Angler).GetProperty("Swims", Own).GetValue(angler);

    static void Release()
    {
        angler.Reel = true; Step(1 / 60f); angler.Reel = false;
        Debug.Log($"LANDED kneels {angler.Kneeling}");
    }

    /// A trout held a minute in the air, then let go: held long in the water, moved gently, and off with a wobble. Then one let go at once, off with a kick.
    public static void Revive()
    {
        Open(33.5);
        Land("무지개송어", 0.7f, 60); Release(); Step(6); Shot("1-reviving-in-the-hand");
        Step(Leaves + 1 - 6); Shot("2-spent-wobbling-off");
        Step(9);
        Land("무지개송어", 0.7f, 2); Release(); Step(Leaves + 1); Shot("3-fresh-kicks-away");
        Step(5); // the fresh one gone and the angler up again
        // In the brook, from its bank: held facing the current.
        var pool = Brook.Down.Where(n => n.half > 1.5f && n.speed > 0.3f && n.speed < 1.2f).OrderByDescending(n => n.deep).First();
        var side = new Vector3(-pool.along.y, 0, pool.along.x);
        // Out from the middle to the first dry stone of the bank.
        var stand = new Vector3(pool.at.x, 0, pool.at.y);
        for (int k = 0; k < 60 && Ground(stand) < pool.level - 0.05f; k++) stand += side * 0.1f;
        stand.y = Ground(stand);
        player.transform.SetPositionAndRotation(stand, Quaternion.LookRotation(-side));
        Physics.SyncTransforms();
        Step(0.5f);
        Of<Fish[]>(angler, "shoal")[System.Array.IndexOf(Species.Models, "masu")].Weigh(0.25f);
        Land("산천어", 0.25f, 45); Release(); Step(5.5f); Shot("4-brook-facing-the-current");
        Debug.Log($"LANDING flow {Brook.Drift(stand - side * 0.9f)}, fish looks {Of<Fish>(angler, "fish").transform.forward}");
        Debug.Log($"LANDING weak {string.Join(" ", Angler.Catches.Select(c => c.weak))}");
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    static readonly (string kind, float kg)[] Close = { ("무지개송어", 0.8f), ("곤들매기", 0.6f), ("산천어", 0.3f), ("열목어", 1.3f), ("붕어", 0.5f), ("잉어", 2.5f), ("쏘가리", 0.8f), ("빙어", 0.02f), ("피라미", 0.06f), ("메기", 1.2f), ("자치", 6), ("뱀장어", 0.8f) };

    /// Each kind in the hands at arm's length, the camera a little closer, as one looks at a fish before letting it go. Five to a run: CloseUp0, CloseUp1, CloseUp2.
    public static void CloseUp0() => CloseUp(0);
    public static void CloseUp1() => CloseUp(5);
    public static void CloseUp2() => CloseUp(10);
    public static void CloseUp3() => CloseUp(11);

    /// The kinds named in Logs/landing/art.txt (up to three, one a line: name kg), each from the player's own eye and close up, in the late morning; ArtEvening the same in the evening.
    public static void Art() => ArtAt(36);
    public static void ArtEvening() => ArtAt(41.7);
    /// The same kinds once each, as the eye sees them when it looks closely: the whole fish and the hands, four to a run, beside photographs for a judge.
    public static void Whole() => ArtAt(36, true);
    public static void WholeB() => ArtAt(36, true, "-b");
    public static void WholeC() => ArtAt(36, true, "-c");
    public static void WholeEvening() => ArtAt(41.7, true, "-evening");
    /// The same under closed cloud and in full sun, for how a wet skin shines.
    public static void WholeGrey() => ArtAt(Noon(w => w.Cloud > 0.8f && w.Wet == 0), true, "-grey");
    public static void WholeSun() => ArtAt(Noon(w => w.Sun > 0.9f && w.Cloud < 0.1f && w.Wet == 0), true, "-sun");
    /// Carp and masu (art-pair.txt), each once as it is and once with its colour black: what is left is what its wet film mirrors.
    public static void Heads() => ArtAt(Noon(w => w.Sun > 0.9f && w.Cloud < 0.1f && w.Wet == 0), true, "-head");
    public static void Gloss() => ArtAt(Noon(w => w.Sun > 0.9f && w.Cloud < 0.1f && w.Wet == 0), true, "-gloss");
    public static void GlossGrey() => ArtAt(Noon(w => w.Cloud > 0.8f && w.Wet == 0), true, "-gloss");
    public static void Pair() => ArtAt(36, true, "-pair");
    /// One kind twice in FishSkin.shader: with 4 % of white mirror on the back and 18 % on the flank, and with 6 and 29; under cloud at noon, in full sun, and under a low sun.
    /// As chrome it mirrored a sky of 0.51 down to two thirds of its flank, 0.16 at the belly.
    public static void Sheen() => ArtAt(36, true, "-sheen");
    public static void SheenSun() => ArtAt(Noon(w => w.Sun > 0.9f && w.Cloud < 0.1f && w.Wet == 0), true, "-sheen-sun");
    public static void SheenLow() => ArtAt(41.7, true, "-sheen-low");
    static double Noon(System.Func<Weather.Sky, bool> sky) => Enumerable.Range(2, 400).Select(d => d * 24 + 12.0).First(c => sky(Weather.At(c)));
    static void ArtAt(double hour, bool whole = false, string list = "")
    {
        Open(hour);
        if (list == "-gloss") { var camper = player.GetComponent<Camper>(); camper.roasts = CampBuilder.Roasts(); BodyBuilder.Roasts(camper, angler); } // writes _still and _bones of newly baked fish in the same run
        foreach (var line in File.ReadAllLines($"Logs/landing/art{list}.txt").Where(l => l.Trim() != ""))
        {
            var (kind, kg) = (line.Split(' ')[0], float.Parse(line.Split(' ')[1], System.Globalization.CultureInfo.InvariantCulture));
            Land(kind, kg, 3);
            string model = Species.Of(kind).model;
            if (whole)
            {
                var fish = Of<Fish>(angler, "fish"); bool eel = model == "eel"; var half = fish.transform.TransformPoint(0, 0, eel ? -0.36f : -0.5f); var was = cam.transform.rotation; // hung up by the neck, its head was cut off
                cam.transform.LookAt(half);
                if (!list.StartsWith("-sheen")) Shot(model + "-whole" + list, 20, Mathf.Clamp(2 * Mathf.Rad2Deg * Mathf.Atan(fish.Length * (eel ? 1.5f : 0.70f) * 9 / 16 / Vector3.Distance(half, cam.transform.position)), 14, 60));
                if (list == "-pair")
                {
                    foreach (var skin in Of<Material[]>(fish, "skins")) skin.SetColor("_BaseColor", Color.black);
                    Shot(model + "-film", 20, Mathf.Clamp(2 * Mathf.Rad2Deg * Mathf.Atan(fish.Length * 0.70f * 9 / 16 / Vector3.Distance(half, cam.transform.position)), 14, 60));
                }
                if (list.StartsWith("-sheen"))
                    foreach (var (step, shut, sheen, glints) in new[] { ("a-05-25", 1f, 0.05f, 0.25f), ("b-08-35", 1f, 0.08f, 0.35f) })
                    {
                        var skin = Of<Material[]>(fish, "skins")[0]; skin.shader = Shader.Find("WildCamping/FishSkin"); skin.SetFloat("_Shut", shut); skin.SetFloat("_Glints", glints); skin.SetFloat("_Sheen", sheen);
                        Shot($"{model}{list}-{step}", 20, Mathf.Clamp(2 * Mathf.Rad2Deg * Mathf.Atan(fish.Length * 0.70f * 9 / 16 / Vector3.Distance(half, cam.transform.position)), 14, 60));
                    }
                if (list == "-head") // the sun from three sides, one of them straight on the cheek
                    for (int side = 0; side < 3; side++)
                    {
                        cam.transform.rotation = was; player.transform.Rotate(0, 120, 0); Physics.SyncTransforms(); Step(0.3f); was = cam.transform.rotation;
                        var head = fish.transform.TransformPoint(0, 0, -0.14f); cam.transform.LookAt(head);
                        Shot($"{model}-head{side}", 20, Mathf.Clamp(2 * Mathf.Rad2Deg * Mathf.Atan(fish.Length * 0.24f * 9 / 16 / Vector3.Distance(head, cam.transform.position)), 8, 60));
                    }
                if (list == "-gloss") // the same shoulder in the sun with other values, one picture each
                {
                    var skin = Of<Material[]>(fish, "skins")[0]; var head = fish.transform.TransformPoint(0, 0, -0.22f); cam.transform.LookAt(head);
                    foreach (var way in File.ReadAllLines("Logs/landing/gloss.txt").Where(l => l.Trim() != "")) // name property=value ...
                    {
                        foreach (var set in way.Split(' ').Skip(1)) skin.SetFloat(set.Split('=')[0], float.Parse(set.Split('=')[1], System.Globalization.CultureInfo.InvariantCulture));
                        Shot($"{model}-gloss-{way.Split(' ')[0]}", 20, Mathf.Clamp(2 * Mathf.Rad2Deg * Mathf.Atan(fish.Length * 0.32f * 9 / 16 / Vector3.Distance(head, cam.transform.position)), 8, 60));
                    }
                }
                cam.transform.rotation = was;
                continue;
            }
            Shot(model + "-1-eye", 14);
            var middle = Of<Fish>(angler, "fish").transform.TransformPoint(0, 0, model == "eel" ? -0.14f : -0.3f);
            var (at, look) = (cam.transform.position, cam.transform.rotation);
            cam.transform.position = Vector3.Lerp(at, middle, 0.45f);
            cam.transform.LookAt(middle);
            Shot(model + "-2-close", 12, 40);
            cam.transform.SetPositionAndRotation(at, look);
        }
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    static void CloseUp(int from)
    {
        Open(33.5);
        for (int i = from; i < Mathf.Min(from + 5, Close.Length); i++)
        {
            var (kind, kg) = Close[i];
            Land(kind, kg, 3);
            var fish = Of<Fish>(angler, "fish");
            // From beside the eyes, a little nearer than the arms hold it: the head and flank fill the view.
            var middle = fish.transform.TransformPoint(0, 0, -0.35f);
            var from3 = cam.transform.position;
            cam.transform.position = Vector3.Lerp(from3, middle, 0.35f);
            cam.transform.LookAt(middle);
            Shot($"close-{i:00}-{Species.Of(kind).model}", 24, 40);
            cam.transform.position = from3;
        }
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// The water a fish throws, a couple of metres out from the bank, each a moment after it is made: SplashesA the take and the leap, SplashesB the rings spreading, the release kick and the drips from a lifted fish.
    public static void SplashesA() => Splashes(false);
    public static void SplashesB() => Splashes(true);

    /// The spray as WildlifeBuilder makes it now, if the scene is older; Rings without rises of their own; the spray lit as Campfire lights smoke.
    static Rings NewSpray()
    {
        var life = Object.FindAnyObjectByType<Wildlife>();
        var rings = life.Get<Rings>();
        var spray = life.transform.Find("Spray");
        if (!spray.Find("Sheets"))
        {
            Object.DestroyImmediate(spray.gameObject);
            WildlifeBuilder.Spray(life.transform);
            typeof(Rings).GetMethod("Begin", Own).Invoke(rings, null);
        }
        Set(rings, "wait", 1e9f);
        if (Object.FindAnyObjectByType<Campfire>() is { } fire) typeof(Campfire).GetMethod("LightSmoke", Own).Invoke(fire, new object[] { 0f });
        return rings;
    }

    static void Splashes(bool second)
    {
        Open(33.5);
        var rings = NewSpray();
        var life = Object.FindAnyObjectByType<Wildlife>();
        if (Object.FindAnyObjectByType<Campfire>() is { } fire) typeof(Campfire).GetMethod("LightSmoke", Own).Invoke(fire, new object[] { 0f });
        var spray = Of<ParticleSystem>(rings, "spray");
        var foam = Of<ParticleSystem>(rings, "foam");
        var flat = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
        var home = cam.transform.localPosition;
        var at = cam.transform.position + flat * 6f;
        at.y = Wildlife.Still(at);
        var eye = at - flat * 2.6f + Vector3.up * 1.3f; // stood in the water, clear of the hands
        void Look() { cam.transform.position = eye; cam.transform.LookAt(at + Vector3.up * 0.12f); }
        Look();
        void Run(float seconds) { for (float t = 0; t < seconds; t += 1 / 60f) { rings.Tick(1 / 60f); spray.Simulate(1 / 60f, true, false, false); } } // with its children, the foam
        void One(string name, System.Action make, float after, float lens = 30)
        {
            spray.Clear(); Run(3); // the last rings gone
            Look(); make(); Run(after);
            Shot(name, 24, lens);
        }
        if (!second)
        {
            One("1-take-on-the-fly", () => { rings.Drop(at, 1.1f, 0.8f); rings.Spray(at, 5); }, 0.12f);
            One("2-leap-out", () => rings.Spray(at, 5), 0.15f);
            // As Angler.Burst on FishingEvent.FellBack: a trout of 1.5 kg back from a leap at 2.5 m/s, then a 150 g one.
            float trout = Rings.Heft(1.5f, 2.5f), small = Rings.Heft(0.15f, 2f);
            Debug.Log($"LANDING heft trout {trout:0.00}, small {small:0.00}");
            One("3-trout-falls-back", () => { rings.Drop(at, 1.5f, 1); rings.Spray(at, 9, trout); }, 0.12f);
            One("4-trout-falls-back-later", () => { rings.Drop(at, 1.5f, 1); rings.Spray(at, 9, trout); }, 0.3f);
            One("5-small-fish-falls-back", () => { rings.Drop(at, 1.2f, 1); rings.Spray(at, 9, small); }, 0.12f);
        }
        else
        {
            One("6-rings-half-a-second", () => { rings.Drop(at, 1.5f, 1); rings.Spray(at, 9); }, 0.6f, 45);
            One("7-rings-a-second-and-a-half", () => { rings.Drop(at, 1.5f, 1); rings.Spray(at, 9); }, 1.5f, 45);
            One("8-release-kick", () => { rings.Drop(at, 1.7f, 0.99f); rings.Spray(at, 8); }, 0.1f);
            One("5b-slap-at-a-rise", () => { rings.Drop(at, 3.2f, 1.3f); rings.Spray(at, 14, Rings.Heft(1.2f, 1.5f)); }, 0.1f);
            spray.Clear();
            cam.transform.SetLocalPositionAndRotation(home, Quaternion.Euler(6, 0, 0));
            Land("무지개송어", 0.8f, 1.5f);
            for (float t = 0; t < 0.4f; t += 1 / 60f) { angler.Tick(1 / 60f); hands.Draw(1 / 60f); spray.Simulate(1 / 60f, true, false, false); } // the drips Step left unplayed
            var ps = new ParticleSystem.Particle[spray.particleCount]; spray.GetParticles(ps);
            var f = Of<Fish>(angler, "fish");
            Debug.Log($"LANDING drips at {string.Join(" ", ps.Select(q => q.position))}; fish at {f.transform.position}, its picture {f.Looks.bounds}, the tail {f.Stem.position}");
            Shot("9-drips-from-a-lifted-fish", 24, 40);
        }
        Debug.Log($"LANDING spray alive {spray.particleCount}");
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// A whole fight from the bank, played as BodyCheck.Play does, with pictures while the fish is on: early with the line cutting the water, then as it comes in at 7, 4 and 2 metres, and the last metre before it is lifted.
    public static void Fight()
    {
        Open(33.5);
        player.transform.rotation = Quaternion.Euler(0, -90, 0); // out over the lake, as BodyCheck.Catch
        cam.transform.localRotation = Quaternion.Euler(4, 0, 0);
        Physics.SyncTransforms();
        var spray = Of<ParticleSystem>(NewSpray(), "spray");
        const float dt = 1 / 60f;
        void Go(float seconds) { for (float t = 0; t < seconds; t += dt) { angler.Tick(dt); hands.Draw(dt); spray.Simulate(dt, true, false, false); } }
        var shots = new System.Collections.Generic.HashSet<string>();
        float time = 0, bite = 0, on = 0;
        Go(1);
        while (time < 1600)
        {
            var sim = angler.Sim;
            if (sim.Fish == FishState.None && sim.LineLength < 1.2f && !angler.Kneeling) { angler.Reel = false; angler.Hold = true; Go(1.1f); angler.Hold = false; Go(4.5f); time += 5.6f; }
            if (sim.Fish == FishState.Taking && (bite += dt) > 0.4f) { angler.Hold = true; Go(dt); angler.Hold = false; Go(0.08f); bite = 0; }
            angler.Reel = sim.Fish == FishState.Hooked && sim.Tension < 7 || angler.Note.StartsWith("너무 얕");
            if (sim.Fish == FishState.Hooked)
            {
                on += dt;
                var flat = sim.FishPosition - cam.transform.position; flat.y = 0;
                var swim = sim.FishVelocity; swim.y = 0;
                float under = Of<float>(angler, "waterAt") - sim.FishPosition.y;
                string how = $"{Of<string>(angler, "kind")} {Of<float>(angler, "kg"):0.00} kg, {flat.magnitude:0.0} m off, {under:0.00} under the surface, swimming {swim.magnitude:0.0} m/s, line cutting {angler.Cutting:0.0} m/s, tension {sim.Tension:0.0}, stamina {sim.Stamina:0.00}, spray {spray.particleCount}, foam {spray.transform.Find("Foam").GetComponent<ParticleSystem>().particleCount}, wakes {Of<float>(angler, "bulgeIn"):0.0}, fish drawn at {Of<Fish>(angler, "fish").transform.position}, sim {sim.FishPosition}";
                void Once(string name, bool now) { if (now && shots.Add(name)) { Debug.Log($"LANDING fight {name}: {how}"); var was = cam.transform.rotation; cam.transform.LookAt(sim.FishPosition); Shot(name, 24, 45); cam.transform.rotation = was; } } // looked at, as a player would
                Once("1-early", on > 1.5f);
                Once("2-line-cutting", on > 2 && angler.Cutting > 1.2f);
                Once("3-running-shallow", under is > 0 and < 0.15f && swim.magnitude > 0.8f);
                Once("4-at-8m", flat.magnitude < 8);
                Once("5-last-metres", flat.magnitude < 8 && sim.Stamina < 0.15f);
            }
            if (sim.Fish == FishState.Landed)
            {
                if (Of<string>(angler, "kind") == "무지개송어" && Of<float>(angler, "kg") > 0.9f || time > 1500) break;
                // Not the trout the pictures are for: let it go and cast again.
                Debug.Log($"LANDING fight let go {Of<string>(angler, "kind")} {Of<float>(angler, "kg"):0.00} kg");
                Go(2); Release(); Go(16); time += 18; on = 0; shots.Clear();
            }
            Go(dt); time += dt;
        }
        Debug.Log($"LANDING fight over after {time:0} s: {angler.Sim.Fish}, note {angler.Note}");
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// Every kind that can be kept, on the stick as Camper.TakeStick picks its look: raw, cooking, done and burnt side by side, on a dark ground in daylight. RoastA the first five kinds, RoastB the rest.
    /// A beaten trout of 1.2 kg drawn in without the net, as the one who plays sees it: the eye at standing height turned to where the line goes, 8 and 4 metres
    /// off, then two seconds as a strip. At night also with the lantern on the bank. Logs/landing/<n>/spent-*.jpg
    public static void SpentNoon() => Spent(36);
    public static void SpentDusk() => Spent(42.5);
    public static void SpentNight() => Spent(45.5);
    /// A heavy one that rolls and a small one, near, at noon; each in a folder of its own.
    public static void SpentOthers() { Spent(36, "잉어", 3.5f, "carp"); Spent(36, "무지개송어", 0.2f, "small"); }
    static void Spent(double hour, string kind = "무지개송어", float kg = 1.2f, string tag = "")
    {
        Open(hour); Wildlife.Hour = () => (float)(hour % 24); Save.Clock = () => hour;
        player.transform.rotation = Quaternion.Euler(0, -90, 0);
        cam.transform.localRotation = Quaternion.Euler(4, 0, 0);
        Physics.SyncTransforms();
        var spray = Of<ParticleSystem>(NewSpray(), "spray");
        var life = Object.FindAnyObjectByType<Wildlife>();
        life.water.decalRegionAnchor = cam.transform; // only play mode follows the camera by itself
        (life.water.deformation, life.water.deformationRes) = (true, WildlifeBuilder.LakeRings);
        const float dt = 1 / 60f;
        void Go(float seconds) { for (float t = 0; t < seconds; t += dt) { angler.Tick(dt); hands.Draw(dt); life.Get<Rings>().Tick(dt); spray.Simulate(dt, true, false, false); } }
        Go(1); angler.Hold = true; Go(1.1f); angler.Hold = false; Go(4.5f);
        var one = Species.Of(kind);
        typeof(Angler).GetMethod("Be", Own).Invoke(angler, new object[] { one, kg });
        foreach (var field in new[] { "thrown", "splashed", "deep" }) Set(angler, field, true);
        var from = player.transform.position + Vector3.left * 11; from.y = -0.5f;
        angler.Sim.Hook(from, kg, one.might + one.pull * kg, one.nature);
        float Off() { var to = angler.Sim.FishPosition - cam.transform.position; to.y = 0; return to.magnitude; }
        void Until(float metres)
        {
            for (float t = 0; t < 60 && Off() > metres; t += dt)
            {
                typeof(FishingSim).GetProperty("Stamina").SetValue(angler.Sim, 0.15f);
                angler.Reel = angler.Sim.Tension < 7;
                Go(dt);
            }
            cam.transform.LookAt(new Vector3(angler.Sim.FishPosition.x, 0.35f, angler.Sim.FishPosition.z)); // where the line goes, not pinned on the fish
            var fish = Of<Fish>(angler, "fish").transform;
            Debug.Log($"LANDING spent {Off():0.0} m off, {angler.Sim.Fish}, stamina {angler.Sim.Stamina:0.00}, top {angler.AtTop:0.00}, sim at {angler.Sim.FishPosition.y:0.00}, drawn at {fish.position.y:0.00}, water {Of<float>(angler, "waterAt"):0.00}, turned {fish.eulerAngles}, bed {Ground(fish.position):0.00}, spray {spray.particleCount}, foam {spray.transform.Find("Foam").GetComponent<ParticleSystem>().particleCount}, rings {string.Join(" ", life.GetComponentsInChildren<UnityEngine.Rendering.HighDefinition.WaterDecal>().Select(d => $"{d.transform.position} {d.regionSize.x:0.0} m {d.amplitude * 100:0.0} cm"))}");
        }
        if (tag == "") { Until(8); Shot("spent-8m"); }
        Until(4.2f); if (hour % 24 > 20) angler.Reel = false; // still wound, it was in the hand before the lantern stood
        for (int i = 0; i < 180 && Of<float>(Of<Fish>(angler, "fish"), "slapping") is 0 or > 0.6f; i++) Go(dt); // just after the tail came down
        Shot("spent-4m" + tag);
        if (tag != "") { Debug.Log("LANDING SEEN " + Path.GetFullPath(folder)); return; }
        if (hour % 24 > 20)
        {
            var at = player.transform.position + new Vector3(-0.3f, 0, 0.9f); at.y = Ground(at);
            var lantern = player.GetComponent<Lantern>();
            typeof(Lantern).GetMethod("Drop", Own).Invoke(lantern, new object[] { new Pose(at, Quaternion.identity) });
            typeof(Lantern).GetMethod("Light", Own).Invoke(lantern, new object[] { true });
            Go(0.6f); // the fish is told of the lamp only as it swims
            Shot("spent-4m-lantern");
            Of<Fish>(angler, "fish").Veil(0, 0, 9, 0.8f); Shot("spent-4m-flash"); // as bright as a flank turned up when it is let go
        }
        cam.transform.LookAt(angler.Sim.FishPosition); cam.fieldOfView = 25; // near, for how it moves
        Strip("spent-strip", s => { angler.Reel = false; typeof(FishingSim).GetProperty("Stamina").SetValue(angler.Sim, 0.15f); Go(s); });
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    public static void RoastA() => Roast(0);
    public static void RoastB() => Roast(5);

    static void Roast(int from)
    {
        Open(33.5);
        var camper = player.GetComponent<Camper>();
        Shader.SetGlobalTexture("_Grain", camper.fire.grain);
        Shader.SetGlobalTexture("_Crisp", camper.fire.crisp ? camper.fire.crisp : CampBuilder.Crisp()); // fried skin (Tools/make_crisp_skin.py)
        Shader.SetGlobalTexture("_Char", camper.fire.charred);
        if (camper.roasts.Length < CampBuilder.Roasts().Length) { camper.roasts = CampBuilder.Roasts(); BodyBuilder.Roasts(camper, angler); } // the scene is older than CampBuilder
        angler.Rod.gameObject.SetActive(false);
        foreach (var arm in Of<Arm[]>(hands, "arms")) arm.gameObject.SetActive(false);
        var kinds = Species.All.Where(s => !s.spared).ToArray();
        var block = new MaterialPropertyBlock();
        var flat = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
        var side = Vector3.Cross(Vector3.up, flat);
        var middle = cam.transform.position + flat * 0.75f + Vector3.down * 0.25f;
        for (int k = from; k < Mathf.Min(from + 5, kinds.Length); k++)
        {
            var kind = kinds[k];
            var roast = Camper.RoastFor(camper.roasts, kind.name);
            float kg = kind.name == "빙어" ? 0.02f : kind.name == "피라미" ? 0.06f : 0.5f;
            var made = new System.Collections.Generic.List<GameObject>();
            var box = roast.shape.bounds;
            float size = Mathf.Pow(kg, 1 / 3f) * roast.lengthAtKg / box.size.z, length = box.size.z * size;
            foreach (var (name, seconds, row) in new[] { ("raw", 0, 0), ("cooking", -1, 1), ("done", -2, 2), ("burnt", -3, 3) })
            {
                var sim = new CookingSim(kg);
                int t = 0;
                if (seconds <= -1) for (; t < 2000 && sim.Left.Cooked < 0.4f; t++) sim.Tick(1, 230, 230);
                if (seconds <= -2) for (; t < 4000 && sim.Is != Doneness.Right; t++) sim.Tick(1, 230, 230);
                if (seconds <= -3) for (; t < 6000 && sim.Is != Doneness.Burnt; t++) sim.Tick(1, 230, 230);
                var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                go.GetComponent<MeshFilter>().sharedMesh = roast.shape;
                go.GetComponent<MeshRenderer>().sharedMaterial = roast.skin;
                go.transform.localScale = Vector3.one * size;
                // Lying along the view's sideways, flank up to the eye, one above the other.
                go.transform.rotation = Quaternion.LookRotation(side, flat) * Quaternion.Euler(0, 0, 90) * Quaternion.Euler(-65, 0, 0);
                go.transform.position = middle + Vector3.up * (0.21f - row * 0.14f) * Mathf.Max(1, length / 0.3f) - go.transform.rotation * box.center * size;
                Camper.Paint(block, go.GetComponent<MeshRenderer>(), sim, box, roast.spine, Vector4.zero, null);
                made.Add(go);
                Debug.Log($"LANDING roast {kind.name} as {roast.kind ?? "(first)"} {name} after {t} s: cooked {sim.Left.Cooked:0.00} brown {sim.Left.Brown:0.00}");
            }
            cam.transform.LookAt(middle);
            Shot($"roast-{k:00}-{kind.model}", 24, 40 * Mathf.Max(1, length / 0.3f));
            foreach (var go in made) Object.DestroyImmediate(go);
        }
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// Two fillets on the stone, close: the white one of a mandarin fish and the red one of a trout, raw flesh up, the skin side after 30 s on the stone, done skin side up, burnt, done flesh side up.
    public static void Fillets() => FilletsAt(33.5);
    /// The same by night, the fire burning and the cook's light on the stone as HotStone gives it.
    public static void FilletsNight() => FilletsAt(45.5);

    static void FilletsAt(double hours)
    {
        Open(hours);
        StoneBuilder.Add(player, ground);
        var stone = player.GetComponent<HotStone>();
        var camper = player.GetComponent<Camper>();
        Shader.SetGlobalTexture("_Grain", camper.fire.grain);
        Shader.SetGlobalTexture("_Crisp", camper.fire.crisp ? camper.fire.crisp : CampBuilder.Crisp()); // fried skin (Tools/make_crisp_skin.py)
        Shader.SetGlobalTexture("_Char", camper.fire.charred);
        if (camper.roasts.Length < CampBuilder.Roasts().Length) { camper.roasts = CampBuilder.Roasts(); BodyBuilder.Roasts(camper, angler); } // the scene is older than CampBuilder
        stone.Begin(camper);
        stone.slab.SetPositionAndRotation(stone.laid.position, stone.laid.rotation);
        angler.Rod.gameObject.SetActive(false);
        foreach (var arm in Of<Arm[]>(hands, "arms")) arm.gameObject.SetActive(false);
        var call = typeof(HotStone);
        foreach (var (name, first, second, turn) in new[] { ("1-raw", 0, 0, true), ("1b-flesh-up-skin-down-30s", 30, 0, false), ("2-skin-side-after-30s", 30, 0, true), ("3-done-skin-side", 60, 55, true), ("4-burnt", 190, 60, true), ("5-done-flesh-side", 60, 55, false) })
        {
            var made = new System.Collections.Generic.List<GameObject>();
            foreach (var (kind, slot) in new[] { ("쏘가리", 0), ("무지개송어", 1) })
            {
                var on = new Platter();
                var piece = new Platter.Piece { food = global::Food.Fish, kind = kind, kg = 0.17f, slot = slot };
                on.pieces.Add(piece);
                for (int i = 0; i < first; i++) on.Tick(1, 220);
                piece.turned = first > 0;
                for (int i = 0; i < second; i++) on.Tick(1, 220);
                piece.turned = turn ? piece.turned : !piece.turned;
                var shown = call.GetMethod("See", Own).Invoke(stone, new object[] { piece });
                call.GetMethod("Soften", Own).Invoke(stone, new[] { shown });
                var bodies = (Transform[])shown.GetType().GetField("bodies").GetValue(shown);
                for (int i = 0; i < bodies.Length; i++) { call.GetMethod("Rest", Own).Invoke(stone, new[] { shown, i }); made.Add(bodies[i].gameObject); }
                call.GetMethod("Paint", Own).Invoke(stone, new[] { shown });
                Debug.Log($"LANDING fillet {name} {kind} turned {piece.turned} left {piece.left.Wet:0.00} {piece.left.Cooked:0.00} {piece.left.Brown:0.00} right {piece.right.Wet:0.00} {piece.right.Cooked:0.00} {piece.right.Brown:0.00}");
            }
            var middle = (made[0].transform.position + made[^1].transform.position) / 2;
            cam.transform.position = middle + stone.laid.rotation * new Vector3(0, 0.24f, -0.17f);
            cam.transform.LookAt(middle);
            if (hours > 40)
            {
                var fire = camper.fire;
                if (!fire.cook) fire.cook = CampBuilder.CookLight(fire.transform);
                if (name.StartsWith("1")) { fire.Begin(); fire.Light(); for (int i = 0; i < 3; i++) fire.Feed(Object.Instantiate(fire.logShapes[i % fire.logShapes.Length], fire.Coals + Vector3.up * 0.4f, Quaternion.identity).transform); for (float t = 0; t < 30; t += 1 / 30f) fire.Tick(1 / 30f); }
                for (int i = 0; i < 6; i++) { fire.Show(middle, cam.transform.position, false, 2800, 0.5f); fire.Tick(1 / 30f); }
            }
            Shot("fillet-" + (hours > 40 ? "night-" : "") + name, 24, 40);
            foreach (var go in made) Object.DestroyImmediate(go);
        }
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// The stew with a trout in it, and with a mandarin fish, from over the rim.
    public static void StewFish()
    {
        Open(33.5);
        StoneBuilder.Add(player, ground);
        Shader.SetGlobalTexture("_Grain", player.GetComponent<Camper>().fire.grain);
        var pot = player.GetComponent<Kettle>().pot;
        foreach (var name in new[] { "Awake", "Start" }) typeof(Pot).GetMethod(name, Own)?.Invoke(pot, null);
        player.transform.position = pot.transform.position + Vector3.back * 0.6f;
        if (!pot.whiteSteak) pot.whiteSteak = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Camp/steak_white_d.jpg"); // the scene is older than CampLifeBuilder
        foreach (var (kind, white) in new[] { ("무지개송어", false), ("쏘가리", true) })
        {
            pot.Sim.pieces.Clear();
            pot.Sim.Fill();
            pot.White = white;
            pot.Sim.Add(global::Food.Fish, kind);
            pot.Sim.Add(global::Food.Mushroom);
            typeof(Pot).GetMethod("Refill", Own).Invoke(pot, null); // the count alone would not tell it the fish changed
            cam.transform.position = pot.transform.position + new Vector3(0.02f, 0.3f, -0.14f);
            cam.transform.LookAt(pot.transform.position + Vector3.up * 0.06f);
            for (int i = 0; i < 3; i++) typeof(Pot).GetMethod("Show", Own).Invoke(pot, new object[] { 0.1f });
            Shot("stew-" + (white ? "white" : "trout"), 24, 32);
        }
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// A fish coming to the float's bait in shallow water and plucking at it, seen from the bank as a player standing there would, looking at it.
    public static void Nibble()
    {
        Open(33.5);
        player.transform.rotation = Quaternion.Euler(0, -90, 0);
        cam.transform.localRotation = Quaternion.Euler(20, 0, 0);
        Physics.SyncTransforms();
        const float dt = 1 / 60f;
        void Go(float seconds) { for (float t = 0; t < seconds; t += dt) { angler.Tick(dt); hands.Draw(dt); } }
        Go(1);
        bool approached = false, nibbled = false;
        var seen = FishState.None;
        for (float time = 0; time < 600 && !nibbled; time += dt)
        {
            var sim = angler.Sim;
            if (sim.Fish == FishState.None && sim.LineLength < 1.2f) { angler.Reel = false; angler.Hold = true; Go(0.8f); angler.Hold = false; Go(4.5f); time += 5.3f; Debug.Log($"LANDING cast: \"{angler.Note}\", float {angler.Sim.FloatPosition}"); continue; }
            angler.Reel = sim.Fish == FishState.None && time % 40 > 38;
            if (sim.Fish == FishState.Approaching && !approached && Vector3.Distance(sim.FishPosition, sim.HookPosition) < 0.4f)
            {
                approached = true;
                cam.transform.LookAt(sim.FishPosition);
                Shot("nibble-1-coming", 24, 30);
                Debug.Log($"LANDING nibble coming: {Of<string>(angler, "kind")}, {Of<float>(angler, "waterAt") - sim.FishPosition.y:0.00} m under, {Vector3.Distance(cam.transform.position, sim.FishPosition):0.0} m off, active {Of<Fish>(angler, "fish").gameObject.activeSelf}");
            }
            if (sim.Fish == FishState.Nibbling && !nibbled) { nibbled = true; Go(0.15f); cam.transform.LookAt(angler.Sim.FishPosition); Shot("nibble-2-plucking", 24, 30); }
            if (sim.Fish != seen) { Debug.Log($"LANDING state {sim.Fish} at {time:0} s, \"{angler.Note}\", float {sim.FloatPosition}"); seen = sim.Fish; }
            Go(dt);
        }
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// Movement judged from a sheet: 8 frames 0.25 s apart, from the player's own eye (the camera where Angler puts it), 4 across and 2 down, or as asked.
    static void Strip(string name, System.Action<float> step, int across = 4, int down = 2)
    {
        int wide = 3840 / across, high = wide * 9 / 16;
        var sheet = new Texture2D(wide * across, high * down, TextureFormat.RGB24, false);
        var small = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = small;
        for (int i = 0; i < across * down; i++)
        {
            step(0.25f);
            BodyCheck.Render(cam, i == 0 ? 24 : 6);
            RenderTexture.active = small;
            var frame = new Texture2D(wide, high, TextureFormat.RGB24, false);
            frame.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
            sheet.SetPixels(wide * (i % across), high * (down - 1 - i / across), wide, high, frame.GetPixels());
            Object.DestroyImmediate(frame);
        }
        RenderTexture.active = null;
        cam.targetTexture = rt;
        File.WriteAllBytes($"{folder}/{name}.jpg", sheet.EncodeToJPG(88));
        Object.DestroyImmediate(sheet); small.Release();
    }

    /// Fish in the hand from the player's eye, as sheets of 8 frames over two seconds, and held in the water until it swims off: small ones, trout and heavy ones.
    public static void HoldStrips() => HoldStripsAt(33.5, new[] { ("뱀장어", 0.8f), ("무지개송어", 0.8f), ("곤들매기", 0.6f), ("잉어", 3.5f), ("메기", 3), ("피라미", 0.06f), ("빙어", 0.02f) });
    /// The eel and a trout held at night, the moon up (22:30 of the first night, half lit).
    public static void HoldStripsNight() => HoldStripsAt(46.5, new[] { ("뱀장어", 1.3f), ("무지개송어", 0.8f) });

    static void HoldStripsAt(double hour, (string, float)[] fish)
    {
        Open(hour);
        string night = hour % 24 > 20 ? "-night" : "";
        foreach (var (kind, kg) in fish)
        {
            Land(kind, kg, 0.6f);
            Strip($"hold-{Species.Of(kind).model}{night}", s => Step(s));
            Step(0.5f); Release(); Step(1.2f);
            Strip($"water-{Species.Of(kind).model}{night}", s => Step(s * 1.6f));
            Step(12);
        }
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// The build's fights scene, in the editor: from the camp shore to water 0.6 m deep, the eye 4 m back on the bank at 11:30, a trout pulling
    /// 15 cm down, and beside it a matt white and a black box of its size. Seen or not, from the eye and from close above.
    public static void Boxes()
    {
        Open(35.5);
        angler.Rod.gameObject.SetActive(false);
        foreach (var arm in Of<Arm[]>(hands, "arms")) arm.gameObject.SetActive(false);
        var edge = player.transform.position;
        for (int i = 0; i < 400 && Ground(edge) > 0.02f; i++) edge.x -= 0.1f;
        var shallow = edge; for (int i = 0; i < 400 && Ground(shallow) > -0.6f; i++) shallow.x -= 0.1f;
        var stand = shallow + Vector3.right * 4; stand.y = Ground(stand);
        player.transform.position = stand;
        Physics.SyncTransforms();
        var fishAt = new Vector3(shallow.x, -0.15f, shallow.z);
        var f = Object.Instantiate(AssetDatabase.LoadAssetAtPath<Fish>("Assets/Art/Fish/trout.prefab"));
        f.Weigh(1);
        for (int i = 0; i < 120; i++) f.Swim(fishAt + new Vector3(0, 0, Mathf.Sin(i / 60f) * 0.3f), 0.9f, 1 / 60f);
        GameObject Box(Color c, Vector3 at)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.transform.position = at; b.transform.localScale = new Vector3(0.09f, 0.1f, f.Length);
            var m = new Material(Shader.Find("HDRP/Lit")); m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0.1f);
            b.GetComponent<Renderer>().sharedMaterial = m;
            return b;
        }
        Box(Color.white, fishAt + Vector3.forward * 0.7f);
        Box(new Color(0.03f, 0.03f, 0.03f), fishAt - Vector3.forward * 0.7f + Vector3.down * 0.3f); // at 0.45 m, the edge of what must show
        Debug.Log($"LANDING boxes: edge {edge.x:0.0}, water 0.6 m at {shallow.x:0.0} ({Vector3.Distance(edge, shallow):0.0} m out), stand {stand} ground {Ground(stand):0.00}; eye {cam.transform.position}, fish {f.transform.position}, {Vector3.Distance(cam.transform.position, fishAt):0.0} m from the eye, lake level {Wildlife.Still(fishAt):0.00}");
        cam.transform.LookAt(fishAt);
        Shot("boxes-1-from-the-eye", 24, 60);
        var lake = GameObject.Find("Lake").GetComponent<UnityEngine.Rendering.HighDefinition.WaterSurface>();
        var absorb = lake.absorptionDistance;
        var (eye, look) = (cam.transform.position, cam.transform.rotation);
        foreach (var a in new[] { 4f, 8, 12, 16, 24 })
        {
            lake.absorptionDistance = a;
            cam.transform.SetPositionAndRotation(eye, look);
            Shot($"boxes-3-eye-{a}", 24, 60);
            cam.transform.rotation = Quaternion.Euler(8, -90, 0);
            Shot($"boxes-4-far-{a}", 24, 60);
        }
        lake.absorptionDistance = absorb;
        cam.transform.SetPositionAndRotation(eye, look);
        cam.transform.position = fishAt + new Vector3(1.2f, 1.2f, 0);
        cam.transform.LookAt(fishAt);
        Shot("boxes-2-close-above", 24, 50);
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// Why a hooked trout under the water is one even dark shape: from the walker's eye, zoomed, flat and rolled to either side, as it is,
    /// dry, and without its mask map; then the same in the air at arm's length. Also the mean of each channel of the scan's mask.
    public static void Flank()
    {
        Open(11.5);
        angler.Rod.gameObject.SetActive(false);
        foreach (var arm in Of<Arm[]>(hands, "arms")) arm.gameObject.SetActive(false);
        var edge = player.transform.position;
        for (int i = 0; i < 400 && Ground(edge) > 0.02f; i++) edge.x -= 0.1f;
        var shallow = edge; for (int i = 0; i < 400 && Ground(shallow) > -0.6f; i++) shallow.x -= 0.1f;
        var stand = shallow + Vector3.right * 4; stand.y = Ground(stand);
        player.transform.position = stand;
        Physics.SyncTransforms();
        var fishAt = new Vector3(shallow.x, -0.15f, shallow.z);
        var f = Object.Instantiate(AssetDatabase.LoadAssetAtPath<Fish>("Assets/Art/Fish/trout.prefab"));
        f.Weigh(1);
        for (int i = 0; i < 60; i++) f.Swim(fishAt, 0.3f, 1 / 60f);
        var flat = f.transform.rotation;
        var skins = f.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Distinct().ToArray();
        var mask = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Fish/trout_m.png");
        var readable = new RenderTexture(256, 256, 0); Graphics.Blit(mask, readable); RenderTexture.active = readable;
        var small = new Texture2D(256, 256, TextureFormat.RGBA32, false); small.ReadPixels(new Rect(0, 0, 256, 256), 0, 0); RenderTexture.active = null;
        var px = small.GetPixels(); Debug.Log($"LANDING trout mask mean r {px.Average(c => c.r):0.00} g(ao) {px.Average(c => c.g):0.00} b {px.Average(c => c.b):0.00} a(smooth) {px.Average(c => c.a):0.00}, g below 0.5 on {px.Count(c => c.g < 0.5f) * 100 / px.Length}%");
        Debug.Log($"LANDING skins: {string.Join(", ", skins.Select(m => $"{m.name} smooth {m.GetFloat("_SmoothnessRemapMax"):0.00} coat {m.GetFloat("_CoatMask"):0.00} base {m.GetColor("_BaseColor")}"))}");
        var dryField = typeof(Fish).GetMethod("Wet", BindingFlags.NonPublic | BindingFlags.Instance);
        var eye = cam.transform.position;
        void Four(string where, Vector3 at, Vector3 from, float lens)
        {
            f.transform.position = at;
            cam.transform.position = from; cam.transform.LookAt(at + f.transform.forward * -0.2f * f.Length);
            foreach (var (name, roll) in new[] { ("flat", 0f), ("roll-to-eye", -70f), ("roll-away", 70f) })
            {
                f.transform.rotation = Quaternion.AngleAxis(roll, flat * Vector3.forward) * flat;
                Shot($"flank-{where}-{name}", 24, lens);
            }
        }
        void Each(string where, Vector3 at, Vector3 from, float lens)
        {
            Four(where + "-wet", at, from, lens);
            dryField.Invoke(f, new object[] { -1f });
            Four(where + "-dry", at, from, lens);
            dryField.Invoke(f, new object[] { 1f });
            var rs = f.GetComponentsInChildren<Renderer>();
            var keep = rs.Select(r => r.sharedMaterials.Select(m => m.GetTexture("_MaskMap")).ToArray()).ToArray();
            foreach (var r in rs) foreach (var m in r.sharedMaterials) { m.SetTexture("_MaskMap", null); m.DisableKeyword("_MASKMAP"); }
            Four(where + "-nomask", at, from, lens);
            for (int i = 0; i < rs.Length; i++) for (int j = 0; j < keep[i].Length; j++) { rs[i].sharedMaterials[j].SetTexture("_MaskMap", keep[i][j]); rs[i].sharedMaterials[j].EnableKeyword("_MASKMAP"); }
        }
        if (System.Environment.GetCommandLineArgs().Contains("-materials")) { Each("water", fishAt, eye, 9); Each("air", eye + new Vector3(-0.7f, -0.35f, 0), eye, 40); }
        // What Glimpse's veil does to it over the stones: towards the dark water as now, or towards the bed's own colour.
        f.transform.position = fishAt; f.transform.rotation = flat;
        cam.transform.position = eye; cam.transform.LookAt(fishAt);
        foreach (var (name, into) in new[] { ("water", new Color(0.05f, 0.1f, 0.1f)), ("bed", new Color(0.3f, 0.28f, 0.23f)) })
            foreach (var h in new[] { 0f, 0.4f, 0.8f })
            {
                foreach (var m in f.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials)) m.SetColor("_BaseColor", Color.Lerp(Color.white, into, h));
                Shot($"veil-{name}-{h}", 24, 14);
            }
        foreach (var m in f.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials)) m.SetColor("_BaseColor", Color.white);
        // Then hooked and fighting, zigzagging 15 cm down, seen from the eye through a long lens: the flank should flash on the turns.
        foreach (var (kind, veiled) in new[] { ("trout", 0f), ("trout", 0.5f), ("char", 0f), ("carp", 0f) })
        {
            var g = Object.Instantiate(AssetDatabase.LoadAssetAtPath<Fish>($"Assets/Art/Fish/{kind}.prefab"));
            g.Weigh(kind == "carp" ? 1.5f : 1);
            f.gameObject.SetActive(false); f = g;
            float clock = 0;
            Vector3 Path(float t) => fishAt + new Vector3(-0.4f * t, 0, 0.7f * Mathf.Sin(t * 2.2f));
            cam.transform.position = eye; cam.transform.LookAt(fishAt); cam.fieldOfView = 14;
            for (; clock < 1; clock += 1 / 60f) g.Swim(Path(clock), 0.9f, 1 / 60f);
            g.Veil(veiled, 0, 0.6f);
            Strip($"flank-fight-{kind}-veil-{veiled}", step => { for (float t = 0; t < step; t += 1 / 60f, clock += 1 / 60f) g.Swim(Path(clock), 0.9f, 1 / 60f); });
        }
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// Seated in the boat on the open lake.
    static void Board()
    {
        var boat = Object.FindAnyObjectByType<Boat>();
        typeof(Boat).GetMethod("Awake", Own).Invoke(boat, null);
        boat.Lay(new Pose(new Vector3(800, 0, 40), Quaternion.Euler(0, -90, 0)));
        typeof(Rower).GetProperty("Under", Own).SetValue(null, boat);
        var seat = boat.transform.TransformPoint((Vector3)typeof(Rower).GetField("Seat", Own).GetValue(null));
        player.GetComponent<Walker>().Seated = true;
        cam.transform.localPosition = Vector3.up;
        player.transform.SetPositionAndRotation(seat + Vector3.down, Quaternion.Euler(0, -90, 0));
        Step(1);
    }

    /// A fish under half a kilo kept, and a cast begun at once after keeping one; then a carp, a trout and a minnow held in the boat, let go over its side, and kept.
    public static void BoatStrips()
    {
        Open(33.5);
        void Keeps(string name, bool cast)
        {
            Step(1.5f);
            cam.transform.localRotation = Quaternion.Euler(14, 0, 0);
            angler.Hold = true; Step(1 / 60f); angler.Hold = false; Step(1 / 60f);
            angler.Hold = cast;
            int k = 0;
            Strip(name, s => { if (++k == 7) angler.Hold = false; Step(0.1f); });
            Debug.Log($"LANDING {name}: line {angler.Sim.LineLength:0.0} m out");
            Step(12);
        }
        Land("무지개송어", 0.3f, 0.6f); Keeps("kept-small", false);
        Land("무지개송어", 0.8f, 0.6f); Keeps("kept-then-cast", true);
        Board();
        var boat = Object.FindAnyObjectByType<Boat>();
        foreach (var (kind, kg) in new[] { ("잉어", 3.5f), ("무지개송어", 0.8f), ("피라미", 0.06f) })
        {
            cam.transform.localRotation = Quaternion.Euler(24, 0, 0);
            Land(kind, kg, 0.6f);
            Strip($"boat-hold-{Species.Of(kind).model}", s => Step(s));
            Step(0.5f); Release();
            int n = 0;
            Strip($"boat-water-{Species.Of(kind).model}", s => Step(++n < 5 ? 0.33f : 1)); // the way over the rail closely
            Debug.Log($"LANDING {kind}: fish {boat.transform.InverseTransformPoint(Of<Fish>(angler, "fish").transform.position)}, eye {boat.transform.InverseTransformPoint(cam.transform.position)} in the boat's space");
            Step(12);
        }
        Land("무지개송어", 0.8f, 0.6f); Keeps("boat-kept", false);
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// A trout let go fresh (0.6 s in the air) and spent (45 s, weak), from the bank and over the boat's side: the first ten seconds as strips,
    /// (fresh 1 s a frame, spent 1.6 s), and the least room it kept over the bed it is seen on, and in the boat where it went against the hull. Logs/landing/<n>/letgo-*.jpg
    public static void LetGoStrips()
    {
        Open(33.5);
        void One(string name, float air, float gap)
        {
            Land("무지개송어", 0.8f, air);
            Step(0.5f); Release();
            var fish = Of<Fish>(angler, "fish");
            float least = 9; var inBoat = new System.Text.StringBuilder();
            var boat = Rower.Under;
            Strip($"letgo-{name}", s =>
            {
                for (float t = 0; t < s * gap / 0.25f; t += 1 / 60f)
                {
                    Step(1 / 60f);
                    if (fish.gameObject.activeSelf) least = Mathf.Min(least, fish.transform.position.y - angler.SeenBed(fish.transform.position));
                }
            });
            if (boat) inBoat.Append($", last seen at {boat.transform.InverseTransformPoint(fish.transform.position)} in the boat's space");
            Debug.Log($"LANDING letgo {name}: the snout at least {least:0.00} m over the seen bed{inBoat}");
            Step(6);
        }
        One("bank-fresh", 0.6f, 1);
        One("bank-spent", 45, 1.6f);
        Board();
        cam.transform.localRotation = Quaternion.Euler(24, 0, 0);
        One("boat-fresh", 0.6f, 1);
        One("boat-spent", 45, 1.6f);
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// From the moment the hand is open: a trout and a crucian for 3.2 s each, every 0.2 s, to lay beside film. Logs/landing/<n>/off-*.jpg
    public static void SwimsOff() => Off(false, ("산천어", "masu", 0.2f), ("무지개송어", "trout", 0.45f));
    /// The rings on the lake, which only play sets up and moves.
    static Rings Swirls()
    {
        var life = Object.FindAnyObjectByType<Wildlife>();
        life.water.decalRegionAnchor = cam.transform;
        (life.water.deformation, life.water.deformationRes) = (true, WildlifeBuilder.LakeRings);
        Set(angler, "last", Of<object>(angler, "water")); // as if it had been caught in the lake: elsewhere Angler.Ripple draws no rings
        return life.Get<Rings>();
    }

    /// The last second in the hands and the first two in the water, every 0.1 s: a trout from both hands, a carp too big to hold, a masu from one hand.
    public static void Parting()
    {
        Open(33.5);
        var rings = Swirls(); var spray = Of<ParticleSystem>(NewSpray(), "spray");
        foreach (var (kind, model, kg) in new[] { ("무지개송어", "trout", 0.7f), ("잉어", "carp", 3.5f), ("산천어", "masu", 0.2f) })
        {
            Land(kind, kg, 2); Release();
            float free = Leaves; Step(free - 1.1f);
            var fish = Of<Fish>(angler, "fish"); var from = fish.transform.position;
            Strip($"parting-{model}", _ =>
            {
                for (int i = 0; i < 6; i++) { Step(1 / 60f); rings.Tick(1 / 60f); spray.Simulate(1 / 60f, true, false, false); }
                var seen = cam.WorldToViewportPoint(fish.transform.TransformPoint(0, 0, -0.45f));
                Debug.Log($"LANDING parting {model} {Of<float>(angler, "letting") - free:0.0} s: opened {angler.Opened:0.00}, {Vector3.Distance(fish.transform.position, from) / fish.Length:0.0} lengths off, middle at {seen.x:0.00} {seen.y:0.00} of the view, eyes {player.GetComponent<Walker>().Pitch:0} deg down");
            }, 6, 5);
            Step(6);
        }
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// Does its wet film sparkle or crawl? Two seconds of turning and kicking under a clear noon sun, cut out at 1440p dot for dot around the shoulder, with nothing smoothed over time: worse than the game's upscaler shows it.
    public static void Crawl() => Crawl("잉어", 3.5f);
    public static void CrawlMasu() => Crawl("산천어", 0.35f);
    static void Crawl(string kind, float kg) // one kind a run: two went over 12 GB
    {
        Open(Noon(w => w.Sun > 0.9f && w.Cloud < 0.1f && w.Wet == 0));
        var view = cam.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
        (view.antialiasing, view.allowDynamicResolution) = (UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing, false);
        var full = new RenderTexture(2560, 1440, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        const int wide = 512, high = 384;
        Land(kind, kg, 1.3f);
        var fish = Of<Fish>(angler, "fish"); var sheet = new Texture2D(wide * 5, high * 4, TextureFormat.RGB24, false);
        cam.targetTexture = full; cam.fieldOfView = 60;
        for (int i = 0; i < 20; i++)
        {
            BodyCheck.Render(cam, i == 0 ? 24 : 2);
            var at = cam.WorldToScreenPoint(fish.transform.TransformPoint(0, 0, -0.35f));
            RenderTexture.active = full;
            sheet.ReadPixels(new Rect(Mathf.Clamp(at.x - wide / 2, 0, 2560 - wide), Mathf.Clamp(at.y - high / 2, 0, 1440 - high), wide, high), wide * (i % 5), high * (3 - i / 5));
            Step(0.1f);
        }
        File.WriteAllBytes($"{folder}/crawl-{Species.Of(kind).model}.png", sheet.EncodeToPNG());
        RenderTexture.active = null; Object.DestroyImmediate(sheet);
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    public static void SwimsOffCarp() => Off(false, ("잉어", "carp", 3.5f));
    public static void SwimsOffMandarin() => Off(false, ("쏘가리", "mandarin", 0.8f));
    public static void SwimsOffGrey() => Off(true, ("무지개송어", "trout", 0.45f), ("잉어", "carp", 3.5f));
    static void Off(bool grey, params (string, string, float)[] which)
    {
        double noon = Noon(w => (grey ? w.Cloud > 0.8f : w.Sun > 0.9f && w.Cloud < 0.1f) && w.Wet == 0); // its shadow on the stones is half of what the eye follows
        Open(noon); Wildlife.Hour = () => 12; Save.Clock = () => noon;
        var rings = Swirls();
        foreach (var (kind, model, kg) in which)
        {
            Land(kind, kg, 2.5f); Release();
            if (!angler.Kneeling) throw new System.Exception("it did not kneel");
            float free = Leaves;
            while (Of<float>(angler, "letting") < free - 0.2f) Step(1 / 60f);
            var fish = Of<Fish>(angler, "fish"); var from = fish.transform.position;
            for (int half = 1; half <= 2; half++)
            {
                if (half == 2)
                {
                    var was = cam.transform.rotation; cam.transform.LookAt(fish.transform.position);
                    var middle = fish.transform.TransformPoint(0, 0, -0.45f); var sun = RenderSettings.sun ? RenderSettings.sun.transform.forward : Vector3.down;
                    float over = middle.y - Ground(middle); var falls = middle + sun * (over / Mathf.Max(0.05f, -sun.y)); cam.fieldOfView = 24;
                    Debug.Log($"LANDING shadow {model}: {over:0.00} m over the bed, sun {Mathf.Asin(-sun.y) * Mathf.Rad2Deg:0} deg high, body at {cam.WorldToViewportPoint(middle):0.00}, its shadow {Vector3.Distance(falls, middle):0.00} m on at {cam.WorldToViewportPoint(falls):0.00}");
                    Shot($"off-{model}-near", 24, 24); cam.transform.rotation = was; cam.fieldOfView = 60;
                }
                Strip($"off-{model}-{half}", _ =>
                {
                    for (float t = 0; t < 0.2f; t += 1 / 60f) { Step(1 / 60f); rings.Tick(1 / 60f); }
                    var off = fish.transform.position - from;
                    Debug.Log($"LANDING paint {model}: gleam {Of<float>(angler, "gleam"):0.00}, sun {Weather.Now.Sun:0.00}, raise {Day.Raise:0.00}, {string.Join(" ", fish.GetComponentsInChildren<Renderer>().Select(r => $"{r.name} {r.sharedMaterials[0].GetColor("_BaseColor").g:0.00} coat {r.sharedMaterials[0].GetFloat("_CoatMask"):0.00}"))}");
                    Debug.Log($"LANDING off {model} {Of<float>(angler, "letting") - free:0.0} s: {off.magnitude / fish.Length:0.0} lengths of {fish.Length:0.00} m, sunk {-off.y:0.00} m, {Vector3.Distance(fish.transform.position, cam.transform.position):0.0} m from the eye, heads {Vector3.SignedAngle(cam.transform.forward, fish.transform.forward, Vector3.up):0} deg, leans {fish.Leans:0}");
                });
            }
            Step(5);
        }
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// A masu of 0.8 kg let go in the brook from either bank: the hands belong to its belly and tail whichever way upstream lies.
    public static void BrookStrips()
    {
        Open(33.5);
        foreach (int bank in new[] { 1, -1 })
        {
            var (stand, ahead) = CampLifePlay.BrookBank(bank, angler.SeenBed);
            player.transform.SetPositionAndRotation(stand, Quaternion.LookRotation(ahead));
            cam.transform.localRotation = Quaternion.Euler(20, 0, 0);
            Physics.SyncTransforms();
            Step(0.5f);
            Land("산천어", 0.8f, 2);
            Release();
            int n = 0;
            string name = $"brook-upstream-{(angler.Changed ? "right" : "left")}";
            float low = 9; // of the elbows, over the stones
            Strip(name, s =>
            {
                Step(++n < 6 ? 0.35f : 0.8f);
                foreach (var arm in Of<Arm[]>(hands, "arms")) { var elbow = Of<Transform>(arm, "fore").position; low = Mathf.Min(low, elbow.y - angler.SeenBed(elbow)); }
            });
            Debug.Log($"LANDING {name}: {(low > 0.05f ? "ok" : "WRONG")}, the lowest elbow {low * 100:0} cm over the stones");
            Debug.Log($"LANDING {name}: stem {cam.transform.InverseTransformPoint(angler.Stem.position)}, belly {cam.transform.InverseTransformPoint(angler.Cradle)}");
            Step(10);
        }
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// A trout hanging at arm's length at 11:00, each flank to the eye, as it is and with one thing changed at a time; the mean colour of its
    /// own pixels (a render without it tells which are its), and the shaded sleeve's beside it.
    public static void Shade()
    {
        Open(35);
        angler.Rod.gameObject.SetActive(false);
        player.transform.rotation = Quaternion.Euler(0, -90, 0);
        cam.transform.localRotation = Quaternion.Euler(20, 0, 0);
        Physics.SyncTransforms();
        var eye = cam.transform;
        var f = Object.Instantiate(AssetDatabase.LoadAssetAtPath<Fish>("Assets/Art/Fish/trout.prefab"));
        f.Weigh(0.8f);
        var mats = f.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Distinct().ToArray();
        var at = eye.position + eye.forward * 0.8f;
        Color Mean(string name)
        {
            Shot(name, 24, 40); var b = Pixels();
            // A small window on the middle of the flank, a third of the way from the snout.
            var mid = cam.WorldToScreenPoint(f.transform.TransformPoint(0, 0, -0.33f));
            Color sum = default; int n = 0;
            for (int y = (int)mid.y - 6; y <= (int)mid.y + 6; y++) for (int x = (int)mid.x - 4; x <= (int)mid.x + 4; x++) { sum += b[y * rt.width + x]; n++; }
            return sum / n * 255;
        }
        Color[] Pixels() { RenderTexture.active = rt; var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); RenderTexture.active = null; var c = t.GetPixels(); Object.DestroyImmediate(t); return c; }
        var sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l => l.type == LightType.Directional && l.enabled);
        foreach (var side in new[] { 1, -1 })
        {
            // Snout up, hanging from the jaw, a flank square to the eye.
            f.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.up, Vector3.Cross(Vector3.up, -eye.forward).normalized * side));
            string s = side > 0 ? "a" : "b";
            float lit = Vector3.Dot(f.transform.right, -sun.transform.forward);
            void Log(string how, Color c) => Debug.Log($"LANDING shade {s} (flank to the sun {lit:0.00}) {how}: fish {c.r:0} {c.g:0} {c.b:0}");
            Log("as it is (wet)", Mean($"shade-{s}-wet"));
            foreach (var m in mats) m.SetFloat("_CoatMask", 0); Log("coat 0", Mean($"shade-{s}-coat0"));
            foreach (var m in mats) m.SetFloat("_CoatMask", 0.85f);
            var normals = mats.Select(m => m.GetTexture("_NormalMap")).ToArray();
            foreach (var m in mats) { m.SetTexture("_NormalMap", null); m.DisableKeyword("_NORMALMAP"); m.DisableKeyword("_NORMALMAP_TANGENT_SPACE"); } Log("no normal map", Mean($"shade-{s}-flat"));
            for (int i = 0; i < mats.Length; i++) { mats[i].SetTexture("_NormalMap", normals[i]); mats[i].EnableKeyword("_NORMALMAP"); mats[i].EnableKeyword("_NORMALMAP_TANGENT_SPACE"); }
            var masks = mats.Select(m => m.GetTexture("_MaskMap")).ToArray();
            foreach (var m in mats) { m.SetTexture("_MaskMap", null); m.DisableKeyword("_MASKMAP"); m.SetFloat("_Smoothness", 0.5f); } Log("no mask map, smooth 0.5", Mean($"shade-{s}-nomask"));
            for (int i = 0; i < mats.Length; i++) { mats[i].SetTexture("_MaskMap", masks[i]); mats[i].EnableKeyword("_MASKMAP"); }
            foreach (var r in f.GetComponentsInChildren<Renderer>()) r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; Log("light probes off", Mean($"shade-{s}-noprobe"));
            foreach (var r in f.GetComponentsInChildren<Renderer>()) r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
            Debug.Log($"LANDING shade renderers: {string.Join(", ", f.GetComponentsInChildren<Renderer>().Select(r => $"{r.name} probes {r.lightProbeUsage} anchor {(r.probeAnchor ? r.probeAnchor.name : "none")} layer {r.renderingLayerMask} enabled {r.enabled}"))}");
        }
        Debug.Log($"LANDING shade sun {sun.transform.forward}, eye forward {eye.forward}");
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// A hooked fish fresh, half spent and spent (Stamina 1, 0.5, 0.1), from the walker's eye through a long lens, 4 m off and 30 cm down:
    /// a spent one beats slowly and lies over on its side. Logs/landing/<n>/tired-<kind>-<stamina>.jpg
    public static void Tired()
    {
        Open(35);
        angler.Rod.gameObject.SetActive(false);
        foreach (var arm in Of<Arm[]>(hands, "arms")) arm.gameObject.SetActive(false);
        var edge = player.transform.position;
        for (int i = 0; i < 400 && Ground(edge) > 0.02f; i++) edge.x -= 0.1f;
        var shallow = edge; for (int i = 0; i < 400 && Ground(shallow) > -0.8f; i++) shallow.x -= 0.1f;
        var stand = shallow + Vector3.right * 4; stand.y = Ground(stand);
        player.transform.position = stand;
        Physics.SyncTransforms();
        var fishAt = new Vector3(shallow.x, -0.3f, shallow.z);
        var eye = cam.transform.position;
        foreach (var (kind, kg) in new[] { ("trout", 1f), ("carp", 1.5f), ("catfish", 1.5f), ("eel", 0.8f) })
            foreach (var stamina in new[] { 1f, 0.5f, 0.1f })
            {
                var g = Object.Instantiate(AssetDatabase.LoadAssetAtPath<Fish>($"Assets/Art/Fish/{kind}.prefab"));
                g.Weigh(kg);
                float clock = 0, fight = 0.35f + 0.65f * stamina, pace = 0.3f + 0.7f * stamina; // as Angler gives it, wriggle 1
                Vector3 Path(float t) => fishAt + new Vector3(-0.25f * t * pace, 0, 0.6f * pace * Mathf.Sin(t * 1.6f));
                cam.transform.position = eye; cam.transform.LookAt(fishAt); cam.fieldOfView = 12;
                void Go(float seconds) { for (float t = 0; t < seconds; t += 1 / 60f, clock += 1 / 60f) { g.Tired = 1 - stamina; g.Swim(Path(clock), fight, 1 / 60f); } }
                Go(2);
                Strip($"tired-{kind}-{stamina}", Go);
                Object.DestroyImmediate(g.gameObject);
            }
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// What HandsPlay needs in the build, as far as the editor can tell: its places and the private names it calls. And how many standing places
    /// along the brook offer letting go, by the ground under the stones (as before 298ae21) and by the stones one sees.
    public static void HandsPlaces()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var sceneStand = GameObject.Find("Player").transform.position; // where the game starts; Open goes to the water's edge
        Open(33.5);
        var shoreStand = player.transform.position;
        const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        var missing = new[] { "thrown", "splashed", "deep" }.Where(f => typeof(Angler).GetField(f, hidden) == null).Concat(new[] { "waterAt", "netDown", "netted", "net" }.Where(f => typeof(Angler).GetField(f, Own) == null))
            .Concat(new[] { "NewRig", "Be", "NetHoop" }.Where(f => typeof(Angler).GetMethod(f, hidden) == null)).ToArray();
        Debug.Log($"PLACES names: {(missing.Length == 0 ? "ok" : "WRONG, missing " + string.Join(" ", missing))}");
        Land("무지개송어", 1.5f, 0.1f); Step(1); // the water's height is known from the first tick
        if (CampLifePlay.NetRock(player.transform.position) is var (rock, way))
        {
            player.transform.SetPositionAndRotation(rock, Quaternion.LookRotation(way));
            Step(0.2f);
            bool reaches = typeof(Angler).GetMethod("NetHoop", Own).Invoke(angler, null) != null;
            Debug.Log($"PLACES rock: {(reaches ? "ok" : "WRONG")}, at {rock}, the net reaches {reaches}, bend {angler.NetBend:0.00}");
            cam.transform.localRotation = Quaternion.Euler(35, 0, 0); Shot("rock");
        }
        else Debug.Log("PLACES rock: WRONG, none found");
        foreach (var from in new[] { sceneStand, sceneStand + new Vector3(0.3f, 0, 0.2f), shoreStand, new Vector3(1080, 0, 62), new Vector3(1000, 0, -60) })
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            Debug.Log($"PLACES rock from {from}: {(CampLifePlay.NetRock(from) is var (at, ahead) ? $"ok, {at} towards {ahead}" : "WRONG, none")}, {clock.ElapsedMilliseconds} ms");
        }
        // As Bring in HandsPlay does it, through to the hands, at two frame rates: nothing may jump (as `Jump` there), and the net going up to look at.
        foreach (bool early in new[] { false, true })
        foreach (float dt in new[] { 1 / 60f, 1 / 30f })
            foreach (var (kind, kg, net) in new[] { ("무지개송어", 1, true), ("무지개송어", 1.2f, true), ("무지개송어", 2.4f, true), ("잉어", 5, true), ("뱀장어", 1.2f, true), ("뱀장어", 0.8f, false), ("무지개송어", 0.8f, false), ("피라미", 0.06f, false), ("잉어", 3, false) })
            {
                void Call(string m, params object[] with) => typeof(Angler).GetMethod(m, Own).Invoke(angler, with);
                var tired = typeof(FishingSim).GetProperty("Stamina");
                void One(float left) { tired.SetValue(angler.Sim, left); angler.Tick(dt); hands.Draw(dt); }
                var stand = shoreStand;
                player.transform.rotation = Quaternion.Euler(0, -90, 0);
                cam.transform.localRotation = Quaternion.Euler(20, 0, 0);
                for (int i = 0; i < 12; i++, stand.x -= 0.2f)
                {
                    stand.y = Ground(stand);
                    player.transform.position = stand;
                    if (typeof(Angler).GetMethod("NetHoop", Own).Invoke(angler, null) != null) break;
                }
                angler.Reel = false;
                Call("NewRig"); Step(0.5f); Call("Be", Species.Of(kind), kg);
                foreach (var yes in new[] { "thrown", "splashed", "deep" }) Set(angler, yes, true);
                var far = player.transform.position + Vector3.left * 4; far.y = Of<float>(angler, "waterAt") - 0.25f;
                bool on = angler.Sim.Hook(far, kg, 10 + 8 * kg, Species.Of(kind).nature);
                if (net) { for (float t = 0; t < 1; t += dt) One(0.2f); Set(angler, "netDown", true); }
                float hip = 0;
                for (float t = 0; angler.Sim.Fish == FishState.Hooked && t < 30; t += dt) { angler.Reel = angler.Sim.Tension < 7; hip = Of<float>(angler, "netHip"); One(0.05f); }
                angler.Reel = false;
                bool landed = angler.Sim.Fish == FishState.Landed;
                float worst = 0, at = 0;
                var (was, speed) = (angler.Caught.position, Vector3.zero);
                int n = 0, through = 0;
                string where = "";
                float pole = 0; Vector3 endWas = default, endSpeed = default;
                var inside = new bool[9];
                for (float t = dt; t < 2.5f; t += dt, n++)
                {
                    if (early) angler.Hold = t is > 0.2f and < 0.3f;
                    One(0.05f);
                    if (early && !angler.Keeping && t > 0.4f) break;
                    if (net)
                    {
                        var end = Of<Transform>(angler, "net").TransformPoint(0, 0.3f, -1.5f); // about where the pole ends
                        if (n > 1 && Of<bool>(angler, "netted")) pole = Mathf.Max(pole, CampLifePlay.Jump(end - endWas, endSpeed, dt));
                        (endSpeed, endWas) = ((end - endWas) / dt, end);
                    }
                    var step = angler.Caught.position - was;
                    float jump = CampLifePlay.Jump(step, speed, dt);
                    if (jump > worst) (worst, at) = (jump, t);
                    (was, speed) = (was + step, step / dt);
                    // The part of the fish that leaves the bag anywhere but over the rim.
                    var hoop = Of<Transform>(angler, "net");
                    for (int k = 0; net && k < inside.Length; k++)
                    {
                        var q = hoop.InverseTransformPoint(angler.Caught.position - angler.Caught.forward * (angler.Caught.GetComponent<Fish>().Length * k / 8));
                        bool below = q.y < 0, near = new Vector2(q.x, q.z).magnitude < 0.2f;
                        if (inside[k] && below && !near) { through++; where += $" {k} at {t:0.00} s {-q.y * 100:0} cm under the rim;"; }
                        inside[k] = below && near;
                    }
                    if (dt < 0.02f && (kg == 5 && !early && n is >= 68 and < 116 || kind == "뱀장어" && early && n is >= 8 and < 56) && n % 8 == 4) Shot($"{(kind == "뱀장어" ? "eel" : "carp")}{(net ? "-net" : "")}-{n:000}", 4);
                }
                Debug.Log($"PLACES{(early ? " kept at 0.2 s" : "")} {kind} {kg} kg{(net ? " net" : "")} at {1 / dt:0} a second: {(on && landed && worst < 1 && pole < 1 ? "ok" : "WRONG")}, landed {landed}, pole on the hip {hip:0.0}, jump {worst:0.00} at {at:0.00} s{(net ? $", {through} of 9 places of it through the mesh{where}, the pole {pole:0.00}" : "")}");
            }

        foreach (float kg in new[] { 0.15f, 0.8f, 2 })
        {
            Land("산천어", kg, 0.1f); Of<Fish>(angler, "fish").Weigh(kg);
            float need = 0.09f + Of<Fish>(angler, "fish").Length * 0.17f;
            int all = 0, before = 0, after = 0;
            for (int i = 8; i < Brook.Down.Length - 8; i += 4)
                foreach (int bank in new[] { 1, -1 })
                {
                    var n = Brook.Down[i];
                    var side = new Vector3(-n.along.y, 0, n.along.x) * bank;
                    var edge = new Vector3(n.at.x, 0, n.at.y);
                    for (int k = 0; k < 60 && angler.SeenBed(edge) - 0.08f < n.level; k++) edge += side * 0.1f;
                    foreach (float back in new[] { -0.4f, -0.2f, 0, 0.2f, 0.4f })
                    {
                        var at = edge + side * back; at.y = angler.SeenBed(at) - 0.08f; // one stands on the stones
                        player.transform.SetPositionAndRotation(at, Quaternion.LookRotation(-side));
                        float level = (float)typeof(Angler).GetMethod("Still", Own).Invoke(angler, new object[] { at - side });
                        all++;
                        if (at.y - level < 0.45f && Enumerable.Range(0, 10).Any(k => level - Ground(at - side * (0.6f + k * 0.1f)) >= need)) before++;
                        if ((bool)typeof(Angler).GetMethod("Bank", Own).Invoke(angler, new object[] { null })) after++;
                    }
                }
            Debug.Log($"PLACES brook, {kg} kg, {Of<Fish>(angler, "fish").Length:0.00} m: {(after * 3 >= before * 2 ? "ok" : "WRONG")}, letting go offered at {before} of {all} places before, {after} now");
        }
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    public static void Hold()
    {
        Open(33.5);
        Land("잉어", 4.5f, 3); Shot("1-carp");
        Land("빙어", 0.018f, 3); Shot("2-smelt");
        Land("열목어", 1.9f, 3); Release(); Step(4); Shot("3-lenok-held-in-water");
        Step(12);
        Board();
        Land(Species.Taimen, 6.6f, 3); Shot("4-taimen-boat");
        Release(); Step(5); Shot("5-taimen-let-go");
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// The hot stone from where one kneels: raw, half done on one side, done, burnt; white and red fillets, a small fish, mushroom, garlic.
    public static void Food()
    {
        Open(33.5);
        StoneBuilder.Add(player, ground);
        var stone = player.GetComponent<HotStone>();
        var camper = player.GetComponent<Camper>();
        Shader.SetGlobalTexture("_Grain", camper.fire.grain); // Campfire.Awake does this in play; without it browning and char lose their noise
        stone.Begin(camper);
        stone.slab.SetPositionAndRotation(stone.laid.position, stone.laid.rotation);
        angler.Rod.gameObject.SetActive(false);
        foreach (var arm in Of<Arm[]>(hands, "arms")) arm.gameObject.SetActive(false);
        var call = typeof(HotStone);
        foreach (var (name, first, second) in new[] { ("raw", 0, 0), ("done", 60, 55), ("burnt", 190, 60) })
        {
            var pieces = new[] { ("쏘가리", Food_.Fish, 0.17f, 0, false), ("무지개송어", Food_.Fish, 0.17f, 1, false), ("산천어", Food_.Fish, 0.2f, 2, true), ("", Food_.Mushroom, 0.05f, 4, false), ("", Food_.Garlic, 0.05f, 5, false) };
            var made = new System.Collections.Generic.List<GameObject>();
            foreach (var (kind, food, kg, slot, whole) in pieces)
            {
                var on = new Platter();
                var piece = new Platter.Piece { food = (global::Food)food, kind = kind, kg = kg, slot = slot, whole = whole };
                on.pieces.Add(piece);
                for (int i = 0; i < first; i++) on.Tick(1, 220);
                piece.turned = first > 0 && !piece.Herb;
                for (int i = 0; i < second; i++) on.Tick(1, 220);
                var shown = call.GetMethod("See", Own).Invoke(stone, new object[] { piece });
                call.GetMethod("Soften", Own).Invoke(stone, new[] { shown });
                var bodies = (Transform[])shown.GetType().GetField("bodies").GetValue(shown);
                for (int i = 0; i < bodies.Length; i++) { call.GetMethod("Rest", Own).Invoke(stone, new[] { shown, i }); made.Add(bodies[i].gameObject); }
                call.GetMethod("Paint", Own).Invoke(stone, new[] { shown });
                Debug.Log($"LANDED {name} {food} {kind} turned {piece.turned} left {piece.left.Wet:0.00} {piece.left.Cooked:0.00} {piece.left.Brown:0.00} right {piece.right.Wet:0.00} {piece.right.Cooked:0.00} {piece.right.Brown:0.00} herb {piece.cooked:0.00}");
            }
            cam.transform.position = stone.laid.position + stone.laid.rotation * new Vector3(0, 0.46f, -0.36f);
            cam.transform.LookAt(stone.laid.position + stone.laid.rotation * Vector3.forward * 0.01f);
            Shot("food-" + name, 24, 46);
            if (name != "burnt")
            {
                // Mushrooms and garlic close, as when leaning over to take one.
                // Done: from above. Raw: low and slanted at the mushrooms, where their thickness shows.
                cam.transform.position = stone.slab.TransformPoint(name == "done" ? new Vector3(0, 0.2f, -0.02f) : new Vector3(-0.07f, 0.07f, -0.02f));
                cam.transform.LookAt(stone.slab.TransformPoint(name == "done" ? new Vector3(0, 0, 0.1f) : new Vector3(-0.118f, 0.005f, 0.1f)));
                Shot($"food-{name}-close", 24, 40);
            }
            foreach (var go in made) Object.DestroyImmediate(go);
        }
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// A trout just out of the water, slimy and shining, and again after a minute and a half in the hand, dull.
    public static void Dry()
    {
        Open(33.5);
        Land("무지개송어", 0.6f, 2); Shot("dry-1-wet");
        Step(88); Shot("dry-2-dull");
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// Gill covers shut and lifted, close to the head of a hanging trout and a carried carp.
    public static void Gills()
    {
        Open(33.5);
        foreach (var (kind, kg) in new[] { ("무지개송어", 0.6f), ("잉어", 4.5f) })
        {
            Land(kind, kg, 3);
            var fish = Of<Fish>(angler, "fish");
            var headAt = fish.transform.TransformPoint(0, 0, -0.13f);
            cam.transform.position = headAt + fish.transform.right * (fish.Length * 0.45f) + Vector3.up * 0.04f;
            cam.transform.LookAt(headAt);
            foreach (var (name, flare) in new[] { ("shut", 0f), ("open", 22f) })
            {
                Set(fish, "breath", 0.5f - Mathf.PI / 2);
                fish.Breathe(0, 0, flare);
                Shot($"gills-{kind}-{name}", 20, 30);
            }
        }
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// The kept fish on the stringer at 18:30, in the water and lifted from it.
    public static void Strung()
    {
        Open(42.5);
        var camper = player.GetComponent<Camper>();
        var stringer = Object.FindAnyObjectByType<Stringer>();
        foreach (var (kind, kg) in new[] { ("무지개송어", 0.9f), ("붕어", 0.45f), ("산천어", 0.5f) }) camper.GiveFish(kg, kind);
        void Call(string what) => typeof(Stringer).GetMethod(what, Own).Invoke(stringer, null);
        Call("Start"); for (int i = 0; i < 60; i++) Call("Update");
        var hung = Of<System.Collections.Generic.List<Fish>>(stringer, "hung");
        var at = stringer.stake.position; at.y = Wildlife.Still(at);
        var away = Vector3.ProjectOnPlane(player.transform.position - at, Vector3.up).normalized;
        cam.transform.position = at + away * 0.75f + Vector3.up * 0.8f; cam.transform.LookAt(at + Vector3.down * 0.15f);
        Shot("stringer-water", 24, 45);
        for (int k = 0; k < 90; k++) for (int i = 0; i < hung.Count; i++) hung[i].Hang(at + Vector3.up * 0.75f + Quaternion.Euler(0, i * 120, 0) * Vector3.forward * 0.1f, cam.transform.position, 1 / 60f, 0.03f);
        cam.transform.LookAt(at + Vector3.up * 0.5f);
        Shot("stringer-lifted", 24, 45);
        // Half through the surface, snout up, as one is drawn out: its fins are both under the water and in the air.
        for (int k = 0; k < 90; k++) for (int i = 0; i < hung.Count; i++) hung[i].Hang(at + Vector3.up * 0.16f + Quaternion.Euler(0, i * 120, 0) * Vector3.forward * 0.16f, cam.transform.position, 1 / 60f, 0.03f);
        cam.transform.LookAt(at);
        Shot("surface", 24, 35);
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// A lit fire on the shore beside him: from the water only does a fish come to the hand, and it is gone again when he is put elsewhere.
    static void Hearth(Campfire fire)
    {
        var smoke = Object.FindObjectsByType<ParticleSystem>();
        var ahead = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
        var hearth = player.transform.position + Quaternion.Euler(0, -105, 0) * ahead * 1.4f; hearth.y = Ground(hearth); fire.transform.position = hearth; // beside him, a little behind: straight ahead it lights only the far side of what he holds
        fire.Begin(); fire.Light();
        for (int i = 0; i < 3; i++) { var log = Object.Instantiate(fire.logShapes[i % fire.logShapes.Length], fire.Coals + Vector3.up * 0.4f, Quaternion.identity); if (!fire.Feed(log.transform)) Object.DestroyImmediate(log); }
        for (int i = 0; i < 900; i++) { fire.Tick(1 / 30f); foreach (var p in smoke) p.Simulate(1 / 30f, true, false); }
    }

    /// What the hands and the fish keep of the fire goes by how far the camera's eye has opened (Bounce); play asks for it four times a second.
    static void Adapt()
    {
        cam.targetTexture = rt;
        for (int i = 0; i < 3; i++) { BodyCheck.Render(cam, 8); typeof(Bounce).GetField("fresh", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true); player.GetComponent<Bounce>().Refresh(); hands.Draw(0.001f); }
        if (Of<Fish>(angler, "fish") is { } caught) Debug.Log($"LANDING keeps {Of<float>(caught, "bears"):0.000} of the light");
    }

    /// The dried fish in the hand after one, two and three bites: by day, and by night beside the lantern.
    public static void Bites()
    {
        double noon = Noon(w => w.Sun > 0.9f && w.Cloud < 0.1f && w.Wet == 0);
        Open(noon); EditorUtility.UnloadUnusedAssetsImmediate();
        var camper = player.GetComponent<Camper>();
        var meal = player.TryGetComponent<Nibbling>(out var there) ? there : player.AddComponent<Nibbling>(); meal.Begin(camper);
        angler.Rod.gameObject.SetActive(false);
        void Play(float seconds) { for (float t = 0; t < seconds; t += 1 / 60f) { camper.Held[0] = camper.Held[1] = null; meal.Tick(1 / 60f, default); hands.Draw(1 / 60f); } }
        meal.Take(); Play(1); Adapt();
        var cuts = Of<float[]>(meal, "Cuts");
        void Close(string name, int bites, bool eye)
        {
            Set(meal, "bitten", bites); typeof(Nibbling).GetMethod("Tear", Own).Invoke(meal, null); Play(1.2f);
            var fish = Of<Transform>(meal, "fish"); var raw = Of<Mesh>(meal, "raw"); Debug.Log($"LANDING {name}: flesh {raw.triangles.Length / 3} triangles, {raw.bounds}, skin {Of<Mesh>(meal, "left").triangles.Length / 3} of {Of<Mesh>(meal, "whole").triangles.Length / 3}");
            if (eye) Shot(name + "-eye", 24, 60);
            var home = (cam.transform.localPosition, cam.transform.localRotation); var end = fish.TransformPoint(0, 0.006f, cuts[bites]);
            cam.transform.position = end + ((cam.transform.position - end).normalized + fish.forward * 0.8f).normalized * 0.32f; cam.transform.LookAt(end); // as when it is turned to look at the bite
            Shot(name + "-close", 24, 14);
            (cam.transform.localPosition, cam.transform.localRotation) = home;
        }
        Close("day-1", 1, true); Close("day-2", 2, false); Close("day-3", 3, false);
        Object.FindAnyObjectByType<Day>().Show(noon + 9.5);
        var at = player.transform.position + Quaternion.Euler(0, player.transform.eulerAngles.y, 0) * new Vector3(-0.45f, 0, 0.8f); at.y = Ground(at);
        var lantern = player.GetComponent<Lantern>();
        typeof(Lantern).GetMethod("Drop", Own).Invoke(lantern, new object[] { new Pose(at, Quaternion.identity) }); typeof(Lantern).GetMethod("Light", Own).Invoke(lantern, new object[] { true });
        Play(0.5f); Adapt(); Close("night-1", 1, true);
        Set(meal, "raw", null); typeof(Nibbling).GetMethod("Tear", Own).Invoke(meal, null);
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// The water a fish sheds, four pictures: drops before the eye at noon, spray 3.5 m off, and drops by the fire at 21:30, 0.1 s apart.
    /// White water as a fish of 0.3 kg falls back, and a lure that falls in 15 and 25 m off: at noon, dusk, 21:30 and in the rain.
    public static void Foam()
    {
        double noon = Noon(w => w.Sun > 0.9f && w.Cloud < 0.1f && w.Wet == 0);
        Open(noon); EditorUtility.UnloadUnusedAssetsImmediate();
        var rings = NewSpray(); var spray = Of<ParticleSystem>(rings, "spray"); var foam = Of<ParticleSystem>(rings, "foam"); var sheets = Of<ParticleSystem>(rings, "sheets");
        var home = (cam.transform.localPosition, cam.transform.localRotation);
        var flat = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized; var at = cam.transform.position + flat * 6; at.y = Wildlife.Still(at);
        void Fall(float seconds) { for (float t = 0; t < seconds - 0.001f; t += 1 / 60f) { rings.Tick(1 / 60f); spray.Simulate(1 / 60f, true, false, false); } }
        void Throw(Vector3 where, float reach, int drops, float heft)
        {
            Random.InitState(7);
            spray.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); spray.Simulate(0, true, true, false); spray.Play(true); // outside play mode one that has come to its end takes no more particles
            rings.Drop(where, reach, 1); rings.Spray(where, drops, heft);
            Debug.Log($"LANDING heft {heft:0.00}: {spray.particleCount} drops, {foam.particleCount} lace, {sheets.particleCount} sheets, sky raised {Day.Raise:0.0}");
            if (foam.particleCount == 0) throw new System.Exception("LANDING nothing thrown");
        }
        void Small() { cam.transform.position = at - flat * 3.3f + Vector3.up * 1.2f; cam.transform.LookAt(at + Vector3.up * 0.12f); } // stood in the water, clear of the hands
        // As Angler.Plop: a wooden lure, a little left of the rod, the whole picture as the player sees it.
        var way = Quaternion.Euler(0, -8, 0) * flat;
        void Lure(string name, float off)
        {
            var far = cam.transform.position + way * off; far.y = Wildlife.Still(far);
            Throw(far, 1.2f, 5, 0.45f * Mathf.Clamp(off / 10, 1, 2.2f)); Fall(0.2f); Shot(name, 24, 60);
            var seen = cam.WorldToViewportPoint(far); Debug.Log($"LANDING {name} at {seen.x * rt.width:0}, {(1 - seen.y) * rt.height:0}");
        }
        Lure("lure-15m", 15); Lure("lure-25m", 25);
        Small(); Throw(at, 1.5f, 9, Rings.Heft(0.3f, 2)); Fall(0.1f); Shot("small-fish", 24, 24);
        (cam.transform.localPosition, cam.transform.localRotation) = home;
        double rain = Noon(w => w.Rain > 0.3f);
        foreach (var (name, hour) in new[] { ("dusk", noon + 7), ("night", noon + 9.5), ("rain", rain) }) { Object.FindAnyObjectByType<Day>().Show(hour); Adapt(); Lure("lure-25m-" + name, 25); }
        (cam.transform.localPosition, cam.transform.localRotation) = home;
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    public static void Drops()
    {
        Open(Noon(w => w.Sun > 0.9f && w.Cloud < 0.1f && w.Wet == 0));
        EditorUtility.UnloadUnusedAssetsImmediate(); // the fire takes some 12 GB
        var rings = NewSpray(); var spray = Of<ParticleSystem>(rings, "spray");
        void Fall(int frames) { for (int i = 0; i < frames; i++) { Step(1 / 60f); spray.Simulate(1 / 60f, true, false, false); } } // outside play mode the drops hang still
        void Count(string name)
        {
            var some = new ParticleSystem.Particle[240]; int many = spray.GetParticles(some);
            var seen = some.Take(many).Select(p => cam.WorldToViewportPoint(p.position)).Where(v => v.z > 0 && v.x is > 0 and < 1 && v.y is > 0 and < 1).ToArray();
            Debug.Log($"LANDING {name}: {many} drops, {seen.Length} in the picture, the nearest {(seen.Length > 0 ? seen.Min(v => v.z) : 0):0.0} m off");
        }
        void Few() { var t = cam.transform; spray.Clear(); for (int i = 0; i < 6; i++) rings.Drip(t.position + t.forward * 0.55f + t.right * (-0.24f + 0.07f * i) + t.up * (0.05f + 0.02f * (i % 3))); Fall(5); }
        Land("산천어", 0.35f, 2.5f); Few(); Count("noon-drops"); Shot("noon-drops", 24, 40);

        var home = (cam.transform.localPosition, cam.transform.localRotation);
        var flat = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized; var at = cam.transform.position + flat * 6; at.y = Wildlife.Still(at);
        cam.transform.position = at - flat * 3.3f + Vector3.up * 1.2f; cam.transform.LookAt(at + Vector3.up * 0.12f); // stood in the water, clear of the hands
        spray.Clear(); rings.Spray(at, 9, Rings.Heft(1.5f, 2.5f)); Debug.Log($"LANDING spray thrown: {spray.particleCount} drops at {at}");
        for (int i = 0; i < 8; i++) spray.Simulate(1 / 60f, true, false, false);
        Count("noon-spray");
        Shot("noon-spray", 24, 24); (cam.transform.localPosition, cam.transform.localRotation) = home;

        var fire = player.GetComponent<Camper>().fire; if (!fire.cook) fire.cook = CampBuilder.CookLight(fire.transform);
        Object.FindAnyObjectByType<Day>().Show(45.5); Hearth(fire); Land("산천어", 0.35f, 2.5f); Adapt();
        Few(); Count("fire-drops-0"); Shot("fire-drops-0", 16, 40); Fall(6); Count("fire-drops-1"); Shot("fire-drops-1", 8, 40);
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// Carp and masu by the fire at 21:30, and the carp at 19:30 just above and just below the share of light where Fish.Wet changes its way of drawing: the two must look the same.
    public static void FirePair() => FireAt(45.5);
    public static void FireEdge() => FireAt(43.5);
    static void FireAt(double hour)
    {
        Open(hour);
        var fire = player.GetComponent<Camper>().fire;
        if (!fire.cook) fire.cook = CampBuilder.CookLight(fire.transform);
        Land("산천어", 0.35f, 3); Hearth(fire);
        foreach (var (kind, kg) in hour > 45 ? new[] { ("산천어", 0.35f), ("잉어", 3.5f) } : new[] { ("잉어", 3.5f) })
        {
            Land(kind, kg, 3); Adapt();
            var fish = Of<Fish>(angler, "fish");
            Shot($"fire-{hour}-{Species.Of(kind).model}", 24);
            if (hour > 45) continue;
            fish.Bears = 0.151f; Shot("fire-edge-above", 24);
            fish.Bears = 0.149f; Shot("fire-edge-below", 24);
        }
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// The carp by the fire at 21:30, the first fish after the hearth is lit: as it is, and with one thing at a time taken away. What a patch on the cheek is, is what it goes with: it went with the skin's mirror, not with the film, so it is the flames themselves seen in it.
    public static void FireSkin() => FireWithout("as-is", "coat", "mirror", "relief");
    public static void FireLights() => FireWithout("as-is", "flames", "lights");
    static void FireWithout(params string[] parts)
    {
        Open(45.5);
        var fire = player.GetComponent<Camper>().fire;
        if (!fire.cook) fire.cook = CampBuilder.CookLight(fire.transform);
        Hearth(fire); Land("잉어", 3.5f, 3); Adapt();
        var fish = Of<Fish>(angler, "fish"); var skin = Of<Material[]>(fish, "skins")[0]; var lit = Object.FindObjectsByType<Light>().Where(l => l.isActiveAndEnabled).ToArray();
        foreach (var l in lit) Debug.Log($"LANDING light {l.name} {l.type} {l.intensity:0.##} {l.lightUnit}, {Vector3.Distance(l.transform.position, fish.transform.position):0.00} m, range {l.range:0.0}, under {(l.transform.parent ? l.transform.parent.name : "-")}");
        Debug.Log("LANDING skin " + string.Join(" ", new[] { "_CoatMask", "_MetallicRemapMax", "_SmoothnessRemapMax", "_IridescenceMask", "_Sheen", "_Glints", "_NormalScale" }.Select(k => $"{k} {skin.GetFloat(k):0.000}")) + $" colour {skin.GetColor("_BaseColor")} mirror {skin.GetColor("_SpecularColor")} {string.Join(" ", skin.shaderKeywords)}");
        foreach (var part in parts)
        {
            var kept = new Material(skin);
            if (part == "coat") skin.SetFloat("_CoatMask", 0);
            if (part == "mirror") { skin.SetFloat("_CoatMask", 0); skin.SetColor("_SpecularColor", Color.black); }
            if (part == "relief") skin.SetFloat("_NormalScale", 0);
            var off = part == "lights" ? lit : part == "flames" ? lit.Where(l => l.transform.IsChildOf(fire.transform)).ToArray() : new Light[0];
            foreach (var l in off) l.enabled = false;
            Shot("fire-without-" + part, 24);
            foreach (var l in off) l.enabled = true;
            skin.CopyPropertiesFromMaterial(kept);
        }
        if (parts.Contains("flames")) { Land("쏘가리", 0.9f, 3); Adapt(); Shot("fire-mandarin", 24); }
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// By the fire at 21:30: a trout and an eel in the hand, and a trout half done over the coals.
    public static void ByFire()
    {
        Open(45.5);
        var camper = player.GetComponent<Camper>();
        var fire = camper.fire;
        if (!fire.cook) fire.cook = CampBuilder.CookLight(fire.transform);
        Land("무지개송어", 0.8f, 3); Shot("night-hand", 24);
        Hearth(fire);
        foreach (var (kind, kg) in new[] { ("잉어", 3.5f), ("쏘가리", 0.9f) }) 
        {
            Land(kind, kg, 3);
            Adapt();
            Shot("fire-hand-" + Species.Of(kind).model, 24);
        }

        Shader.SetGlobalTexture("_Grain", fire.grain); Shader.SetGlobalTexture("_Crisp", fire.crisp ? fire.crisp : CampBuilder.Crisp()); Shader.SetGlobalTexture("_Char", fire.charred);
        camper.roasts = CampBuilder.Roasts(); BodyBuilder.Roasts(camper, angler);
        Of<Fish>(angler, "fish").gameObject.SetActive(false); angler.Rod.gameObject.SetActive(false);
        foreach (var arm in Of<Arm[]>(hands, "arms")) arm.gameObject.SetActive(false);
        var roast = Camper.RoastFor(camper.roasts, "무지개송어"); var box = roast.shape.bounds; var sim = new CookingSim(0.5f);
        for (int t = 0; t < 2000 && sim.Left.Cooked < 0.4f; t++) sim.Tick(1, 230, 230);
        var go = new GameObject("roast", typeof(MeshFilter), typeof(MeshRenderer));
        go.GetComponent<MeshFilter>().sharedMesh = roast.shape; go.GetComponent<MeshRenderer>().sharedMaterial = roast.skin;
        go.transform.localScale = Vector3.one * (Mathf.Pow(0.5f, 1 / 3f) * roast.lengthAtKg / box.size.z);
        var back = Vector3.ProjectOnPlane(player.transform.position - fire.transform.position, Vector3.up).normalized; var over = fire.Coals + Vector3.up * 0.42f + back * 0.15f;
        go.transform.rotation = Quaternion.LookRotation(Vector3.Cross(Vector3.up, back), Vector3.up) * Quaternion.Euler(0, 0, 25);
        go.transform.position = over - go.transform.rotation * box.center * go.transform.localScale.x;
        Camper.Paint(new MaterialPropertyBlock(), go.GetComponent<MeshRenderer>(), sim, box, roast.spine, Vector4.zero, null);
        cam.transform.position = over + back * 0.6f + Vector3.up * 0.4f; cam.transform.LookAt(over);
        for (int i = 0; i < 6; i++) { fire.Show(over, cam.transform.position, false); fire.Tick(1 / 30f); }
        Shot("fire-stick", 24, 45);
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// Mushroom and wild garlic in the pot, as the stew shows them.
    public static void Stew()
    {
        Open(33.5);
        StoneBuilder.Add(player, ground);
        Shader.SetGlobalTexture("_Grain", player.GetComponent<Camper>().fire.grain);
        var pot = player.GetComponent<Kettle>().pot;
        foreach (var name in new[] { "Awake", "Start" }) typeof(Pot).GetMethod(name, Own)?.Invoke(pot, null);
        pot.Sim.Fill();
        pot.Sim.Add(global::Food.Mushroom);
        pot.Sim.Add(global::Food.Garlic);
        player.transform.position = pot.transform.position + Vector3.back * 0.6f;
        cam.transform.position = pot.transform.position + new Vector3(0.02f, 0.32f, -0.16f);
        cam.transform.LookAt(pot.transform.position + Vector3.up * 0.06f);
        for (int i = 0; i < 3; i++) typeof(Pot).GetMethod("Show", Own).Invoke(pot, new object[] { 0.1f });
        Shot("stew", 24, 40);
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    enum Food_ { Mushroom = global::Food.Mushroom, Garlic = global::Food.Garlic, Fish = global::Food.Fish }

    /// The picture that the water mirrors is taken at night, then again by day; each time the lake is looked at by day.
    public static void Water()
    {
        Open(46);
        foreach (var part in Object.FindObjectsByType<Mirror>()) Debug.Log("LANDED mirror of " + part.water.name);
        var mirror = Object.FindObjectsByType<Mirror>().First(m => m.water == angler.water);
        var probe = mirror.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalReflectionData>();
        player.transform.rotation = Quaternion.Euler(0, -90, 0);
        Step(0.5f);
        float high = cam.transform.position.y;
        mirror.transform.position = cam.transform.position + Vector3.down * 2 * high;
        probe.influenceVolume.boxSize = new Vector3(probe.influenceVolume.boxSize.x, 2 * (high + Mirror.Above), probe.influenceVolume.boxSize.z);
        probe.settingsRaw.timeSlicing = false;
        probe.enabled = true;
        var day = Object.FindAnyObjectByType<Day>();
        cam.targetTexture = rt;
        if (!System.IO.File.Exists("Logs/landing/skip")) foreach (var (name, hour, up) in new[] { ("night", 46.0, high), ("day", 33.5, high), ("summit", 33.5, 1150) })
        {
            day.Show(hour);
            mirror.transform.position = new Vector3(cam.transform.position.x, -up, cam.transform.position.z);
            probe.influenceVolume.boxSize = new Vector3(probe.influenceVolume.boxSize.x, 2 * (up + Mirror.Above), probe.influenceVolume.boxSize.z);
            for (int i = 0; i < 6; i++) cam.Render();
            probe.RequestRenderNextUpdate();
            // Outside play all this is one frame to HDRP, and it draws a probe only once in a frame.
            for (int i = 0; i < 6; i++) { typeof(UnityEngine.Rendering.HighDefinition.HDProbe).GetField("m_LastStepFrameCount", Own).SetValue(probe, -1); cam.Render(); }
            Graphics.SetRenderTarget(probe.realtimeTexture, 0, CubemapFace.PositiveY);
            var face = new Texture2D(64, 64, TextureFormat.RGBAFloat, false);
            face.ReadPixels(new Rect(480, 480, 64, 64), 0, 0);
            RenderTexture.active = null;
            Debug.Log($"LANDED mirror of the {name}: drawn {typeof(UnityEngine.Rendering.HighDefinition.HDProbe).GetField("m_RealtimeRenderCount", Own).GetValue(probe)} times, the sky overhead {face.GetPixels().Average(c => c.grayscale):0.0000}");
            if (name is not ("night" or "day" or "summit")) continue;
            day.Show(33.5);
            Shot($"mirror-of-the-{name}", 40);
        }
        // Whether the water far below is noticed at all: by the old way of looking, level with the horizon, and by Mirror's.
        Set(mirror, "eye", cam.transform);
        var summit = new Vector3(Sites.Summit.x - 4.2f, 0, Sites.Summit.y + 1);
        summit.y = Ground(summit) + 1.65f;
        player.transform.position = summit - Vector3.up * 1.65f;
        cam.transform.position = summit;
        Physics.SyncTransforms();
        var look = typeof(Mirror).GetMethod("Seen", Own);
        var hit = new System.Collections.Generic.Dictionary<string, int>();
        for (float x = 700; x < 1000; x += 20)
            for (float z = 0; z < 600; z += 20)
                if (Ground(new Vector3(x, 0, z)) < 0)
                {
                    string by = Physics.Linecast(summit + (new Vector3(x, 0, z) - summit).normalized * 2, new Vector3(x, 0, z), out var h) ? $"{h.collider.name} at {Mathf.Round(h.distance / 50) * 50}" : "open";
                    hit[by] = hit.TryGetValue(by, out int n) ? n + 1 : 1;
                }
        Debug.Log($"LANDED the lake's east side from the summit: {string.Join(", ", hit.OrderByDescending(h => h.Value).Take(8).Select(h => $"{h.Key} {h.Value}"))}; line to the shore's middle {Physics.Linecast(summit + Vector3.up * 20, new Vector3(800, 0, 300))}");
        foreach (var other in Object.FindObjectsByType<Mirror>())
        {
            Set(other, "eye", cam.transform);
            int level = 0, now = 0, shown = 0;
            for (int yaw = 0; yaw < 360; yaw += 10)
                foreach (int pitch in new[] { 10, 25, 40 })
                {
                    cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
                    bool sees = (bool)look.Invoke(other, null), old = Level(other), is_ = Visible(other);
                    if (old) level++;
                    if (sees) now++;
                    if (is_) shown++;
                }
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 200; i++) look.Invoke(other, null);
            Debug.Log($"LANDED {other.water.name} from the summit {summit}: in {shown} of 108 views, noticed before in {level}, now in {now}; {watch.Elapsed.TotalMilliseconds / 200:0.000} ms a look");
        }
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    static bool Wet(Mirror m, Vector3 p) => (bool)typeof(Mirror).GetMethod("Open", Own).Invoke(m, new object[] { p });

    static bool Level(Mirror m)
    {
        for (int yaw = -50; yaw <= 50; yaw += 10)
            for (float away = 4; away < 3000; away *= 1.6f)
            {
                var p = cam.transform.position + Quaternion.Euler(0, cam.transform.eulerAngles.y + yaw, 0) * Vector3.forward * away;
                p.y = m.water.transform.position.y;
                if (Wet(m, p) && !Physics.Linecast(cam.transform.position, p)) return true;
            }
        return false;
    }

    /// What is really in the picture, by many rays.
    static bool Visible(Mirror m)
    {
        for (int x = -20; x <= 20; x++)
            for (int y = -12; y <= 12; y++)
            {
                var way = cam.transform.rotation * new Vector3(x / 20f * 1.02f, y / 12f * 0.57f, 1);
                if (way.y < -0.01f && Wet(m, cam.transform.position + way * ((m.water.transform.position.y - cam.transform.position.y) / way.y))) return true;
            }
        return false;
    }
}
