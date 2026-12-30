using UnityEditor;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;

/// A fish roasting on its stick over the camp fire, from the eye of one seated by it, as the player sees it (game lens), at 21:30 and at noon:
/// raw, half done, golden and burnt, and what the cook is told. Tools/unity.sh GrillCheck.Night "GRILL SEEN" -> Logs/grill/<n>/.
public static class GrillCheck
{
    const BindingFlags Own = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    // One hour a run: four pictures, under the five a run may make (Tools/AGENT_RULES.md).
    public static void Night() => Grill(21.5);
    /// The fire let burn down to two logs, to one, and that one half and nearly gone: is there still a flame to be seen?
    public static void NightLast() { last = true; Grill(21.5); }
    static bool last;
    public static void Noon() => Grill(12);
    public static void Dusk() => Grill(19.6);
    /// The fire alone by night, eight pictures a tenth of a second apart: how the tongues move.
    public static void FireStrip() => Grill(21.5, true);
    /// Grilling as the player sees it, from the eye, with what the game says (GRILL lines in the log): the fish set, first colour below, the game
    /// saying turn, turned, done; then taken off and eaten; and a second fish left too long and burnt. Five pictures a run: A, then B.
    public static void StoryNoonA() => Grill(12, false, 0);
    public static void StoryNoonB() => Grill(12, false, 1);
    public static void StoryDuskA() => Grill(19.6, false, 0);
    public static void StoryDuskB() => Grill(19.6, false, 1);
    public static void StoryNightA() => Grill(21.5, false, 0);
    public static void StoryNightB() => Grill(21.5, false, 1);
    /// The flank the cook sees as the side below cooks, by day: raw, a third, two thirds, done below.
    public static void SeenNoon() => Grill(12, false, 2);
    /// About to burn by night, what lights it taken away part by part: no colour, no mirror, no light from round about, no coat.
    public static void ProbeNight() => Grill(21.5, false, 3);
    static string[] kinds = { };
    public static void KindsA() { kinds = new[] { "산천어", "무지개송어" }; Grill(12, false, 5); }
    public static void KindsB() { kinds = new[] { "붕어", "잉어" }; Grill(12, false, 5); }
    public static void KindsC() { kinds = new[] { "곤들매기" }; Grill(12, false, 5); }
    /// Eaten from the stick: the first bites, half, the last, and after: bites, bones, the empty stick.
    public static void EatNoon() => Grill(12, false, 4);
    public static void EatNight() => Grill(21.5, false, 4);
    /// Eaten by night, the first bites drawn five times: as it is, magenta (is Heat drawing it), and without the mirror, the light round about, coat and glow.
    public static void ProbeEat() => Grill(21.5, false, 6);
    /// The stew over the fire at four moments, from over the rim as the cook looks in: just filled, simmering, boiling, done.
    public static void StewNoon() => Stew(12);
    public static void StewNight() => Stew(21.5);
    /// A full fire under the pot at its lowest, the logs stacked as badly as they can lie: "GRILL SEEN" twice.
    public static void PotLow() { Stew(12, true); Stew(21.5, true); }

    /// A cup of tea and a bowl of broth on the stones by the fire, at noon and in the low sun: plain hot water, berry tea, mushroom tea, the stew.
    /// Tools/unity.sh GrillCheck.Cups "GRILL CUPS" -> Logs/grill/<n>/cups-*.jpg
    public static void Cups() => Cups(false);
    /// Berry tea only: the full cup, and what is left after a sip as one looks down into it.
    public static void Sip() => Cups(true);
    static void Cups(bool sip)
    {
        int n = 1;
        string folder;
        while (Directory.Exists(folder = $"Logs/grill/{n:00}")) n++;
        Directory.CreateDirectory(folder);
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var player = GameObject.Find("Player");
        var day = Object.FindAnyObjectByType<Day>();
        var fire = Object.FindAnyObjectByType<Campfire>();
        var flask = player.GetComponent<Flask>(); var kettle = player.GetComponent<Kettle>();
        var ground = Object.FindAnyObjectByType<Terrain>();
        var cam = Camera.main;
        foreach (var chore in player.GetComponents<Chore>()) Object.DestroyImmediate(chore);
        fire.Begin();
        foreach (var mat in new[] { flask.tea.sharedMaterial, kettle.bowlBroth.sharedMaterial }) { mat.EnableKeyword("_BROTH"); CampBuilder.SeeThrough(mat); }
        Vector3 On(Vector3 at) => new(at.x, ground.SampleHeight(at) + ground.transform.position.y, at.z);
        var spot = On(fire.transform.position + new Vector3(1.2f, 0, -0.9f));
        flask.cup.SetParent(null); flask.cup.gameObject.SetActive(true); flask.cup.SetPositionAndRotation(spot, Quaternion.identity);
        kettle.bowl.SetParent(null); kettle.bowl.gameObject.SetActive(true); kettle.bowl.SetPositionAndRotation(On(spot + new Vector3(0.16f, 0, 0.02f)), Quaternion.identity);
        flask.tea.gameObject.SetActive(true); kettle.bowlBroth.gameObject.SetActive(true);
        flask.tea.transform.localPosition = Vector3.up * 0.046f; flask.tea.transform.localScale = Vector3.one * 0.0325f; // full, as Flask.Level
        kettle.bowlBroth.transform.localPosition = Vector3.up * 0.044f; kettle.bowlBroth.transform.localScale = Vector3.one * (0.0645f * Mathf.Sqrt(0.04f / 0.056f) - 0.0004f); // full, as Kettle.Level
        var block = new MaterialPropertyBlock();
        Color Tea(params (global::Food food, float amount)[] what) { var sim = new StewSim(); sim.Fill(); foreach (var (f, k) in what) sim.flavour[(int)f] = k; return sim.Colour; }
        var stew = new Color(0.46f, 0.34f, 0.21f, 0.95f); // the stew when done, as GRILL STEW logs it
        var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        foreach (var hour in new[] { 12.0, 18.6 })
            foreach (var (name, tea) in new[] { ("plain", Color.clear), ("berries", Tea((global::Food.Berries, 1))), ("mushroom", Tea((global::Food.Mushroom, 1))) })
            {
                if (sip && name != "berries") continue;
                day.Show(24 + hour);
                block.SetVector("_Broth", tea); block.SetVector("_Boil", Vector4.zero); flask.tea.SetPropertyBlock(block);
                block.SetVector("_Broth", stew); block.SetVector("_Boil", new Vector4(0, 0.4f, 1)); kettle.bowlBroth.SetPropertyBlock(block);
                for (int i = 0; i < 4; i++) fire.Tick(1 / 30f);
                // From above as it stands, and towards the sun as one holds it to drink (the low sun behind it, as hands' picture had it).
                var sun = RenderSettings.sun ? -RenderSettings.sun.transform.forward : Vector3.up;
                var toward = Vector3.ProjectOnPlane(sun, Vector3.up).normalized;
                foreach (var (view, from, at) in new[] { ("", spot + new Vector3(0.05f, 0.33f, -0.3f), spot + new Vector3(0.08f, 0.03f, 0)), ("-held", flask.cup.position - toward * 0.36f + Vector3.up * 0.26f, flask.cup.position + Vector3.up * 0.04f) })
                {
                    float full = sip && view != "" ? 0.5f : 1; // as Flask.Level
                    flask.tea.transform.localPosition = Vector3.up * Mathf.Lerp(0.006f, 0.046f, full); flask.tea.transform.localScale = Vector3.one * Mathf.Lerp(0.0275f, 0.0325f, full);
                    cam.transform.position = full < 1 ? flask.cup.position - toward * 0.16f + Vector3.up * 0.38f : from;
                    cam.transform.LookAt(at);
                    cam.fieldOfView = view == "" ? 40 : 30;
                    cam.targetTexture = rt;
                    BodyCheck.Render(cam, 24);
                    RenderTexture.active = rt;
                    image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                    File.WriteAllBytes($"{folder}/cups-{(int)hour:00}{(int)(hour % 1 * 60):00}-{name}{view}.jpg", image.EncodeToJPG(90));
                    RenderTexture.active = null; cam.targetTexture = null;
                }
                Debug.Log($"GRILL CUPS {hour} {name}: tea {tea}");
            }
        Debug.Log("GRILL CUPS SEEN " + Path.GetFullPath(folder));
    }

    static int worst = -1;
    static void Stew(double hour, bool low = false)
    {
        int n = 1;
        string folder;
        while (Directory.Exists(folder = $"Logs/grill/{n:00}")) n++;
        Directory.CreateDirectory(folder);
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var player = GameObject.Find("Player");
        Object.FindAnyObjectByType<Trees>().Spawn();
        var day = Object.FindAnyObjectByType<Day>();
        day.Show(24 + hour);
        var cam = Camera.main;
        var fire = Object.FindAnyObjectByType<Campfire>();
        foreach (var chore in player.GetComponents<Chore>()) Object.DestroyImmediate(chore);
        Object.DestroyImmediate(player.GetComponent<Angler>());
        if (!fire.cook) fire.cook = CampBuilder.CookLight(fire.transform);
        if (!fire.crisp) fire.crisp = CampBuilder.Crisp();
        fire.Begin();
        var pot = Object.FindAnyObjectByType<Pot>();
        pot.Begin();
        { pot.broth.sharedMaterial.EnableKeyword("_BROTH"); CampBuilder.SeeThrough(pot.broth.sharedMaterial); pot.broth.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } // the scene is older
        if (!pot.whiteSteak) pot.whiteSteak = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Camp/steak_white_d.jpg");
        pot.steaks = new[] { CampBuilder.Model("steak", false), CampBuilder.Model("steak_b", false), CampBuilder.Model("steak_c", false) }; // the new cuts, made here as the world builder would
        pot.bits[(int)global::Food.Fish] = pot.steaks[0];
        (pot.chunks, pot.cookedChunks, pot.whiteChunks, pot.cookedWhiteChunks) = CampLifeBuilder.Chunks(); // pieces of the fish itself
        FoodBuilder.Add(player.GetComponent<HotStone>() ? player.GetComponent<HotStone>() : new GameObject("for the pieces").AddComponent<HotStone>(), pot); // the mushroom pieces, as the world builder would
        if (!pot.cookedSteak) pot.cookedSteak = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Camp/steak_cooked_d.jpg"); // the scene is older than CampLifeBuilder
        if (!pot.cookedWhiteSteak) pot.cookedWhiteSteak = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Camp/steak_white_cooked_d.jpg");
        var all = Object.FindObjectsByType<ParticleSystem>();
        Vector3 hearth = fire.transform.position, coals = hearth + Vector3.up * 0.25f;
        fire.Light();
        void Feed(Transform log) { if (!fire.Feed(log)) Object.DestroyImmediate(log.gameObject); } // six are the most; one refused would hang in the air, through the pot
        for (int i = 0; i < 3; i++) Feed(Object.Instantiate(fire.logShapes[i % fire.logShapes.Length], coals + Vector3.up * 0.3f, Quaternion.identity).transform);
        float fed = 0;
        bool feeding = true;
        void Play(float seconds)
        {
            for (float t = 0; t < seconds; t += 1 / 30f)
            {
                if (pot.Hung) fire.Show(pot.transform.position, pot.transform.position + new Vector3(0.25f, 0.42f, -0.3f), true); // as Kettle does while the cook looks in
                fire.Tick(1 / 30f); pot.Tick(1 / 30f); foreach (var ps in all) ps.Simulate(1 / 30f, true, false);
                if (feeding && (fed += 1 / 30f) > 90) { fed = 0; Feed(Object.Instantiate(fire.logShapes[0], coals + Vector3.up * 0.3f, Quaternion.identity).transform); } // kept burning, as a cook does
            }
        }
        Play(20);
        pot.Sim.Fill();
        pot.Hang();
        Play(1.5f);
        var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        var from = new Vector3(0.25f, 0.42f, -0.3f);
        void Shot(string name, bool side = false)
        {
            day.Show(24 + hour);
            cam.transform.position = pot.transform.position + (side ? new Vector3(0.7f, 0.3f, -0.8f) : from); // side: the steam over it
            cam.transform.LookAt(pot.transform.position + Vector3.up * (side ? 0.3f : 0.05f));
            cam.fieldOfView = 34;
            pot.Tick(0.01f); // it sets the broth's look only for an eye near it
            cam.targetTexture = rt;
            BodyCheck.Render(cam, 24);
            RenderTexture.active = rt;
            image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            File.WriteAllBytes($"{folder}/stew-{(int)hour:00}{(int)(hour % 1 * 60):00}-{name}.jpg", image.EncodeToJPG(90));
            RenderTexture.active = null; cam.targetTexture = null;
            var brothBlock = new MaterialPropertyBlock(); pot.broth.GetPropertyBlock(brothBlock);
            Debug.Log($"GRILL BROTH {name}: {pot.broth.name} active {pot.broth.gameObject.activeInHierarchy} material {pot.broth.sharedMaterial.name} / {pot.broth.sharedMaterial.shader.name} keywords {string.Join(" ", pot.broth.sharedMaterial.shaderKeywords)} _Broth {brothBlock.GetVector("_Broth")} at {pot.broth.transform.position - pot.transform.position}");
            Debug.Log($"GRILL HEIGHTS {name}: top of the wood {fire.Top:0.00}, light {fire.LightHeight:0.00}, pot bottom {fire.transform.InverseTransformPoint(pot.transform.position).y:0.00} over the hearth");
            Debug.Log($"GRILL STEW {name}: {pot.Sim.temperature:0} C, boil {pot.Sim.Boil:0.00}, colour {pot.Sim.Colour}, {string.Join(" ", pot.Sim.pieces.Select(p => p.food + " " + p.cooked.ToString("0.00")))}, steam {pot.steam.particleCount} at {pot.steam.emission.rateOverTime.constant:0.0}/s, {pot.steam.main.startColor.color.a:0.00} {pot.steam.transform.position - pot.transform.position} {all.Contains(pot.steam)} {pot.steam.GetComponent<ParticleSystemRenderer>().enabled} {pot.steam.GetComponent<ParticleSystemRenderer>().sharedMaterial?.shader.name} {pot.steam.gameObject.activeInHierarchy}");
        }
        if (low)
        {
            if (worst < 0) { Evening(fire, pot, 40, true); worst = Evening(fire, pot, 150); Stew(hour, true); return; }
            Evening(fire, pot, worst);
            feeding = false;
            Play(2);
            from = new Vector3(0.95f, 0.38f, -0.75f); // crouched beside it
            Shot("lowest");
            Debug.Log("GRILL SEEN " + Path.GetFullPath(folder));
            return;
        }
        Shot("1-filled");
        pot.Sim.Add(global::Food.Fish, "무지개송어");
        pot.Sim.Add(global::Food.Mushroom);
        void Until(System.Func<bool> done, float most) { for (float t = 0; t < most && !done(); t += 0.25f) Play(0.25f); }
        Until(() => pot.Sim.Boil > 0.08f, 600); Shot("2-simmering");
        Until(() => pot.Sim.pieces.TrueForAll(p => p.cooked >= 1), 900);
        feeding = false; // no log in the air before the picture
        while (pot.Shift(-1)) { } // lowered into the flames for a rolling boil
        Until(() => pot.Sim.Boil > 0.6f, 300); Shot("3-boiling"); Shot("3-boiling-side", true);
        while (pot.Shift(1)) { } // done: raised off the flames, as a cook does, until it goes quiet
        Until(() => pot.Sim.Boil < 0.05f, 120); Shot("4-done"); Shot("4-done-side", true);
        Debug.Log("GRILL SEEN " + Path.GetFullPath(folder));
    }

    /// Three hours of feeding the fire whenever it takes a log, the pot let down as far as it goes each time. Stops at log `until`; tells which one came nearest to the pot.
    /// `cooks`: before each measure something roasts from another side, and the wood must leave that side free (Campfire.Rake).
    static int Evening(Campfire fire, Pot pot, int until, bool cooks = false)
    {
        var rng = new System.Random(4);
        var woods = (System.Collections.IEnumerable)typeof(Campfire).GetField("woods", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(fire);
        var shape = pot.GetComponentsInChildren<MeshRenderer>().First(r => r.name.StartsWith("pot"));
        float wide = Mathf.Max(shape.bounds.extents.x, shape.bounds.extents.z), least = 1, highest = 0;
        int worst = 0, touching = 0;
        float nearest = -1, furthest = 0;
        for (int n = 0; n <= until; n++)
        {
            var log = Object.Instantiate(fire.logShapes[n % fire.logShapes.Length], fire.transform.position, Quaternion.identity).transform;
            if (!fire.Feed(log)) Object.DestroyImmediate(log.gameObject);
            for (int t = 0; t < 8; t++) { fire.Tick(0.5f); pot.Tick(0.5f); }
            while (pot.Shift(-1)) { }
            for (int t = 0; t < 8; t++) { fire.Tick(0.5f); pot.Tick(0.5f); }
            var side = Quaternion.Euler(0, n * 137, 0) * Vector3.forward;
            if (cooks) { fire.Rake(null, 0, 0); for (int t = 0; t < 20; t++) fire.Tick(0.1f); fire.Rake(fire.Coals + side * Camper.RakedFromMiddle, 0, 0); for (int t = 0; t < 40; t++) { fire.Tick(0.1f); pot.Tick(0.1f); } }
            float gap = 1;
            foreach (var wood in woods)
            {
                var look = ((Renderer[])wood.GetType().GetField("looks").GetValue(wood))[0];
                foreach (var v in look.GetComponent<MeshFilter>().sharedMesh.vertices)
                {
                    var off = look.transform.TransformPoint(v) - pot.transform.position;
                    if (cooks && look.transform.TransformPoint(v) - fire.transform.position is var from) (nearest, furthest) = (Mathf.Max(nearest, Vector3.Dot(from, side)), Mathf.Max(furthest, new Vector2(from.x, from.z).magnitude));
                    if (new Vector2(off.x, off.z).magnitude < wide) gap = Mathf.Min(gap, -off.y);
                }
            }
            if (gap < 0) touching++;
            if (gap < least) (least, worst) = (gap, n);
            highest = Mathf.Max(highest, fire.Top);
            if (n < until) for (int t = rng.Next(5, 90); t > 0; t--) { fire.Tick(1); pot.Tick(1); }
        }
        if (cooks) { fire.Rake(null, 0, 0); for (int t = 0; t < 20; t++) fire.Tick(0.1f); Debug.Log($"GRILL CLEARED: wood reaches {nearest * 100:0.0} cm to the cook's side of the middle, {furthest * 100:0.0} cm from the middle at most"); }
        Debug.Log($"GRILL GAP {until + 1} logs under a pot {wide * 200:0} cm wide: least {least * 100:0.0} cm at log {worst}, touching {touching} times, wood up to {highest * 100:0} cm");
        return worst;
    }

    static void Grill(double hour, bool strip = false, int story = -1)
    {
        int n = 1;
        string folder;
        while (Directory.Exists(folder = $"Logs/grill/{n:00}")) n++;
        Directory.CreateDirectory(folder);
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        Settings.Now.guide = 0; // the judge's pictures without the guide's outlines and marks
            var player = GameObject.Find("Player");
            var ground = GameObject.Find("Ground").GetComponent<Terrain>();
            Shader.SetGlobalTexture("_Cooked", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Camp/cooked_skin_d.png")); // HotStone sets it in the game; Lake.unity may be older than FoodBuilder
            foreach (var water in Object.FindObjectsByType<UnityEngine.Rendering.HighDefinition.WaterSurface>(FindObjectsInactive.Include)) if (water.geometryType == UnityEngine.Rendering.HighDefinition.WaterGeometryType.Custom) Object.DestroyImmediate(water); // far ones, whose shape only a freshly built world has
            Object.FindAnyObjectByType<Trees>().Spawn();
            Object.FindAnyObjectByType<Day>().Show(24 + hour);
            Physics.SyncTransforms();
            var cam = Camera.main;
            var eye = cam.transform;
            var fire = Object.FindAnyObjectByType<Campfire>();
            var camper = player.GetComponent<Camper>();
            var walker = player.GetComponent<Walker>();
            Object.DestroyImmediate(player.GetComponent<Angler>());
            foreach (var chore in player.GetComponents<Chore>()) Object.DestroyImmediate(chore); // the rods, the pouch and the rest want the angler; the roast is Camper's own
            typeof(Walker).GetField("eye", Own).SetValue(walker, eye);
            if (!fire.cook) fire.cook = CampBuilder.CookLight(fire.transform); // the scene may be older than CampBuilder
            if (!fire.charred) { CampBuilder.land = ground; CampBuilder.Coals(fire); }
            if (!fire.crisp) fire.crisp = CampBuilder.Crisp(); // the scene may be older than the fried skin
            if (!GameObject.Find("Glow")) GuideBuilder.Add(player, ground); // and than the guide's outlines
            fire.Begin();
            Object.FindAnyObjectByType<Pot>().Begin();
            typeof(Boat).GetMethod("Awake", Own).Invoke(Object.FindAnyObjectByType<Boat>(), null);
            camper.stickShape = CampBuilder.Model("stick"); // nor may it know the peeled stick
            camper.Begin();
            var hands = player.GetComponent<Hands>();
            hands.Setup();
            var all = Object.FindObjectsByType<ParticleSystem>();
            var bounce = player.GetComponent<Bounce>(); float bounced = 0;
            void Play(float seconds, bool use = false, bool turn = false)
            {
                const float dt = 1 / 30f;
                for (float t = 0; t < seconds; t += dt)
                {
                    fire.Tick(dt);
                    eye.localRotation = Quaternion.Euler(walker.Pitch, 0, 0);
                    camper.Tick(dt, use, turn, 0, false);
                    hands.Draw(dt);
                    if ((bounced += dt) > 0.25f) { bounced = 0; UnityEngine.Rendering.AsyncGPUReadback.WaitAllRequests(); bounce.Refresh(); } // its LateUpdate, as in the game: what hands and held things keep of the fire
                    Glow.Tick(dt);
                    use = false;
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
            string Told() => typeof(Hint).GetField("self", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null) is Hint h ? $"{typeof(Hint).GetField("offer", Own).GetValue(h)} | {typeof(Hint).GetField("said", Own)?.GetValue(h)}" : "";
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            void Shot(string name, int frames = 30)
            {
                Object.FindAnyObjectByType<Day>().Show(24 + hour); // the colour of the night as the fire now has it
                cam.targetTexture = rt;
                BodyCheck.Render(cam, frames);
                // The eye settles while those are drawn, and the hands' light is only reckoned again after: with that of the moment before, they came out white (2026-12-30; the game reckons it all the while).
                bounce.Refresh(); UnityEngine.Rendering.AsyncGPUReadback.WaitAllRequests(); bounce.Refresh();
                Play(0.01f);
                BodyCheck.Render(cam, 6);
                RenderTexture.active = rt;
                image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                File.WriteAllBytes($"{folder}/{(int)hour:00}{(int)(hour % 1 * 60):00}-{name}.jpg", image.EncodeToJPG(90));
                CampLifeCheck.Flank($"{(int)hour:00}-{name}", image, cam);
                foreach (var shownFish in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                    if (shownFish.name == "Fish on the stick" && shownFish.enabled) { var b = new MaterialPropertyBlock(); shownFish.GetPropertyBlock(b); Debug.Log($"GRILL BLOCK {name}: dim {b.GetFloat("_Dim"):0.00}, left {b.GetVector("_Left")}, right {b.GetVector("_Right")}, eaten {b.GetVector("_Eaten")}, shader {shownFish.sharedMaterial.shader.name}, keywords {string.Join(" ", shownFish.sharedMaterial.shaderKeywords)}"); }
                { var bo = player.GetComponent<Bounce>(); var hl = typeof(Bounce).GetField("held", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(bo) as System.Collections.Generic.List<Renderer>; Debug.Log($"GRILL HELD {name}: {(hl == null ? "none" : string.Join(", ", hl.ConvertAll(r => r ? $"{r.name}:{r.enabled && r.gameObject.activeInHierarchy}" : "null")))}"); }
                Debug.Log($"GRILL BOUNCE {name}: held {Bounce.Held:0.00}, at hearth {Bounce.AtHearth:0.00}, beside {Bounce.FireBeside:0.00}, opened {typeof(Bounce).GetField("opened", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null)}");
                if (fire.cook) Debug.Log($"GRILL CONE {name}: on {fire.cook.enabled}, {fire.cook.intensity:0.0} cd, {fire.cook.type}, {fire.cook.transform.position - eye.position} from the eye");
                RenderTexture.active = null;
                cam.targetTexture = null;
                var c = camper.Cooking;
                var onStick = (Transform)typeof(Camper).GetField("fish", Own).GetValue(camper);
                if (onStick && onStick.gameObject.activeInHierarchy && onStick.GetComponent<Renderer>() is { } r)
                {
                    var b = r.bounds; var axis = onStick.rotation * Vector3.forward;
                    // How much of the picture's width the fish takes, end to end, and the colour of the flank seen: the middle of the fish on screen.
                    Vector3 head, tail;
                    var len = onStick.GetComponent<MeshFilter>().sharedMesh.bounds.size.z * onStick.lossyScale.z * 0.5f;
                    head = cam.WorldToViewportPoint(b.center + axis * len); tail = cam.WorldToViewportPoint(b.center - axis * len);
                    float wide = Mathf.Abs(head.x - tail.x);
                    double lum = 0, red = 0, blue = 0; int count = 0;
                    for (int k = 0; k < 40; k++)
                    {
                        var v = Vector3.Lerp(head, tail, 0.2f + 0.6f * k / 39f);
                        int px = Mathf.RoundToInt(v.x * 1920), py = Mathf.RoundToInt(v.y * 1080);
                        for (int dy = -4; dy <= 4; dy += 2)
                        {
                            var col = image.GetPixel(px, py + dy).linear;
                            lum += 0.2126 * col.r + 0.7152 * col.g + 0.0722 * col.b; red += col.r; blue += col.b; count++;
                        }
                    }
                    Debug.Log($"GRILL fish {Vector3.Distance(eye.position, b.center):0.00} m from the eye, {Vector3.Angle(axis, b.center - eye.position):0} deg between its length and the look, {wide:0.00} of the width, cook light {(fire.cook ? $"{fire.cook.enabled} {fire.cook.intensity:0}" : "none")}");
                    var mesh = onStick.GetComponent<MeshFilter>().sharedMesh; var mr = onStick.GetComponent<MeshRenderer>();
                    var blockNow = new MaterialPropertyBlock(); mr.GetPropertyBlock(blockNow);
                    Debug.Log($"GRILL MESH {name}: {mesh.name} bounds {mesh.bounds.size} submeshes {mesh.subMeshCount}, material {mr.sharedMaterial.name} keywords {string.Join(" ", mr.sharedMaterial.shaderKeywords)}, _Right {blockNow.GetVector("_Right")} _Spine {blockNow.GetVector("_Spine")} _Low {blockNow.GetVector("_Low")} _High {blockNow.GetVector("_High")}");
                    bool leftSeen = Vector3.Dot(onStick.rotation * Vector3.left, eye.position - b.center) > 0, leftDown = (bool)typeof(Camper).GetField("downLeft", Own).GetValue(camper);
                    var tall = onStick.rotation * Vector3.up;
                    Debug.Log($"GRILL SIDES {name}: {(leftSeen ? "left" : "right")} seen, {(leftDown ? "left" : "right")} to the coals, back {(tall.y > 0 ? "up" : "down")} ({tall.y:0.00})");
                    Debug.Log($"GRILL FLANK {hour} {name}: luminance {lum / count:0.000}, warmth (red/blue) {red / System.Math.Max(blue, 1e-4):0.00}");
                }
                Debug.Log($"GRILL {hour} {name}: " + (c != null ? $"L cooked {c.Left.Cooked:0.00} brown {c.Left.Brown:0.00} | R cooked {c.Right.Cooked:0.00} brown {c.Right.Brown:0.00} = {c.Is}; " : "") + $"told \"{Told()}\"");
            }
            // A fire going well, the stool beside it, sitting, a fish on the stick.
            void Feed(Transform log) { if (!fire.Feed(log)) Object.DestroyImmediate(log.gameObject); } // six are the most; one refused would hang in the air
            Vector3 hearth = fire.transform.position, coals = hearth + Vector3.up * 0.25f;
            fire.Light();
            for (int i = 0; i < 3; i++) Feed(Object.Instantiate(fire.logShapes[i % fire.logShapes.Length], coals + Vector3.up * 0.3f, Quaternion.identity).transform);
            var stool = GameObject.Find("camp_stool").transform;
            var at = stool.position + (stool.position - hearth).normalized * 0.3f; at.y = ground.SampleHeight(at) + ground.transform.position.y;
            player.transform.position = at;
            Look(stool.position + Vector3.up * 0.4f);
            Play(0.1f); Play(0.8f, true); Play(1.2f);
            Play(30);
            Look(coals); Play(0.2f);
            if (last)
            {
                void Leave(int n) { for (int i = n; i < fire.Sim.Logs.Count; i++) fire.Sim.Logs[i].Burnt = 1; Play(12); }
                void Burn(float to) { fire.Sim.Logs[0].Burnt = to; Play(12); }
                void Seen(string name) { Shot(name); Debug.Log($"GRILL {name}: {fire.Sim.Logs.Count} logs, flame {fire.Sim.Flame:0.00}, coals {fire.Sim.Coals:0.00}, low {fire.Sim.Low}"); }
                Leave(2); Seen("1-two"); Leave(1); Seen("2-one"); Burn(0.5f); Seen("3-one-half"); Burn(0.8f); Seen("4-one-nearly-gone");
                Debug.Log("GRILL SEEN " + Path.GetFullPath(folder));
                return;
            }
            if (strip)
            {
                var small = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                var sheet = new Texture2D(960 * 4, 540 * 2, TextureFormat.RGB24, false);
                var cell = new Texture2D(960, 540, TextureFormat.RGB24, false);
                for (int k = 0; k < 8; k++)
                {
                    Play(0.1f);
                    cam.targetTexture = small;
                    BodyCheck.Render(cam, 3);
                    RenderTexture.active = small;
                    cell.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
                    sheet.SetPixels(960 * (k % 4), 540 * (1 - k / 4), 960, 540, cell.GetPixels());
                }
                RenderTexture.active = null; cam.targetTexture = null;
                File.WriteAllBytes($"{folder}/2130-fire-strip.jpg", sheet.EncodeToJPG(88));
                Debug.Log("GRILL SEEN " + Path.GetFullPath(folder));
                return;
            }
            camper.GiveFish(0.6f, kinds.Length > 0 ? kinds[0] : "");
            Look(coals); Play(0.1f);
            Play(1.2f, true); Play(0.5f);
            var held = (Transform)typeof(Camper).GetField("fish", Own).GetValue(camper);
            Look(held.GetComponent<Renderer>().bounds.center + Vector3.up * 0.1f); Play(1); // the cook watches the fish, where it is drawn
            // Each picture waits for the state it shows, not for a time: the fire may burn hotter or cooler from one change to the next.
            var downLeft = typeof(Camper).GetField("downLeft", Own);
            CookingSim.Side Down() => (bool)downLeft.GetValue(camper) ? camper.Cooking.Left : camper.Cooking.Right;
            void Until(System.Func<bool> done, float most) { for (float t = 0; t < most && !done(); t += 0.5f) Play(0.5f); }
            void Turn() { Play(1.45f, false, true); Play(0.3f); }
            if (story >= 0)
            {
                void S(string name, int part) { if (part == story) Shot(name, 24); else Debug.Log($"GRILL {hour} {name}: (not drawn) told \"{Told()}\""); }
                void Watch() { if (camper.Cooking != null && typeof(Camper).GetField("fish", Own).GetValue(camper) is Transform f && f) Look(f.GetComponent<Renderer>().bounds.center + Vector3.up * 0.1f); }
                if (story == 5)
                {
                    // The new skins, raw and done, at noon: two kinds a run (kinds), one after the other on the stick.
                    for (int k = 0; k < kinds.Length; k++)
                    {
                        if (k > 0) { camper.GiveFish(0.6f, kinds[k]); Look(coals); Play(0.1f); Play(1.2f, true); Play(1); }
                        Watch(); Shot($"{k}-raw", 24);
                        Until(() => Down().Is == Doneness.Right, 150); Turn(); Until(() => camper.Cooking.Is == Doneness.Right, 200); Watch(); Shot($"{k}-done", 24);
                        Play(0.1f, true); for (float t = 0; t < 20 && camper.Cooking != null; t += 0.5f) Play(0.5f); // eaten, to take the next
                    }
                    Debug.Log("GRILL SEEN " + Path.GetFullPath(folder));
                    return;
                }
                if (story == 2)
                {
                    // The side the cook sees while the one below cooks, by day: raw, a third, two thirds, done below (the turn).
                    Watch(); Shot("s1-raw", 24);
                    Until(() => Down().Cooked >= 0.25f, 100); Watch(); Shot("s2-a-third", 24);
                    Until(() => Down().Cooked >= 0.5f, 100); Watch(); Shot("s3-two-thirds", 24);
                    Until(() => Down().Is == Doneness.Right, 150); Watch(); Shot("s4-done-below", 24);
                    Debug.Log("GRILL SEEN " + Path.GetFullPath(folder));
                    return;
                }
                if (story == 3)
                {
                    // About to burn, by night: what lights it, taken away part by part (Heat.hlsl Borne).
                    Until(() => Down().Brown > 1.25f, 400); Watch();
                    for (int k = 1; k <= 4; k++) { Shader.SetGlobalFloat("_HeatProbe", k); Shot($"p{k}", 24); }
                    Shader.SetGlobalFloat("_HeatProbe", 0);
                    Debug.Log("GRILL SEEN " + Path.GetFullPath(folder));
                    return;
                }
                S("1-set", 0);
                Until(() => Down().Cooked >= 0.3f, 100); Watch(); S("2-first-colour-below", 0);
                Until(() => Down().Is == Doneness.Right, 150); Watch(); S("3-game-says-turn", 0);
                Turn(); Play(2); Watch(); S("4-turned", 0);
                Until(() => camper.Cooking.Is == Doneness.Right, 200); Watch(); S("5-done", 0);
                // Off the fire and eaten, as the game says: away from the fire, E.
                Look(hearth + (player.transform.position - hearth) * 3 + Vector3.up * 0.2f); Play(0.6f);
                if (story >= 1) { cam.targetTexture = rt; BodyCheck.Render(cam, 3); cam.targetTexture = null; UnityEngine.Rendering.AsyncGPUReadback.WaitAllRequests(); Play(0.3f); } // the camera's exposure known before the first bite, as in the game (unknown, the eaten fish was not turned down: 0.77 for 0.62)
                S("6-off-the-fire", 1);
                var mealAt = typeof(Camper).GetField("meal", Own);
                void UntilMeal(float m) { for (float k = 0; k < 15 && camper.Cooking != null && (float)mealAt.GetValue(camper) < m; k += 0.1f) Play(0.1f); }
                Play(0.1f, true); Play(2.4f); S("7-eating", 1); // the first bites
                UntilMeal(2.3f); S("e1-first-bites", 4); // two bites off the flank towards the eye
                if (story == 6) { foreach (var k in new[] { 0, 5, 2, 3, 4 }) { Shader.SetGlobalFloat("_HeatProbe", k); Shot($"probe-{k}", 24); } Shader.SetGlobalFloat("_HeatProbe", 0); Debug.Log("GRILL SEEN " + Path.GetFullPath(folder)); return; }
                UntilMeal(5.3f); S("e2-turned-over", 4); // that flank eaten, turned over
                UntilMeal(8.7f); S("e3-bones", 4); // both flanks: the spine, head and tail on the stick
                UntilMeal(9.9f); S("e4-into-the-fire", 4); // the bones off into the fire
                for (float t = 0; t < 20 && camper.Cooking != null; t += 0.5f) Play(0.5f);
                // A second fish, left too long.
                camper.GiveFish(0.6f);
                Look(coals); Play(0.1f); Play(1.2f, true); Play(1);
                if (camper.Cooking == null) { Debug.Log("GRILL story: the second fish was not taken up"); return; }
                Until(() => Down().Brown > 1.25f, 300); Watch(); S("8-too-long", 1);
                Until(() => Down().Is == Doneness.Burnt, 150); Watch(); S("9-burnt", 1);
                Debug.Log("GRILL SEEN " + Path.GetFullPath(folder));
                return;
            }
            Shot("1-raw");
            Until(() => Down().Cooked >= 0.45f, 150); Turn(); Shot("2-half"); // the seen flank at 0.6 of done
            // The moment the game first says it is done (both sides cooked 0.75): what the eye sees then must look done.
            Until(() => Down().Cooked >= 0.75f, 150); if (camper.Cooking.Is != Doneness.Right) { Turn(); Until(() => camper.Cooking.Is == Doneness.Right, 150); Turn(); }
            Shot("3-said-done");
            Until(() => Down().Brown >= 0.9f, 150); Turn(); Shot("4-golden"); // the seen flank browned to 0.9
            Feed(Object.Instantiate(fire.logShapes[0], coals + Vector3.up * 0.3f, Quaternion.identity).transform);
            Until(() => camper.Cooking.Is == Doneness.Burnt, 150); Turn(); Shot("5-burnt"); // turned, so the burnt side is up
        }
        Debug.Log("GRILL SEEN " + Path.GetFullPath(folder));
    }
}
