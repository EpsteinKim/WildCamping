using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// Plays the camp's chores by hand without play mode and renders them to Logs/camplife. Prepare once, then any of the others.
public static class CampLifeCheck
{
    const string ScenePath = "Assets/Scenes/CampLife.unity", BasePath = "Assets/Scenes/CampBase.unity"; // not committed

    static GameObject player;
    static Terrain ground;
    static Camera cam;
    static Transform eye;
    static Camper camper;
    static Walker walker;
    static Campfire fire;
    static Pot pot;
    static float owed;
    static HotStone stone; // its Update cooks and moves the hand jobs: without Step nothing on it ever cooked
    static Hands hands;
    static RenderTexture rt;
    static Texture2D image;
    static ParticleSystem[] all;
    internal static Vector3 Hearth => fire.transform.position;

    public static void Prepare()
    {
        WorldBuilder.Build();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), BasePath, true);
        Dress();
    }

    /// Only this feature again, on the world Prepare made.
    public static void Dress()
    {
        EditorSceneManager.OpenScene(BasePath);
        player = GameObject.Find("Player");
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        if (!Object.FindAnyObjectByType<Day>()) DayBuilder.Add(player, ground);
        if (!player.GetComponent<Kettle>()) CampLifeBuilder.Add(player, ground);
        // The base scene keeps the food it was built with: the fillets, mushrooms and fried skin are made again from what is in the repo now.
        var hearth = Object.FindAnyObjectByType<Campfire>();
        if (hearth) hearth.crisp = CampBuilder.Crisp();
        if (player.GetComponent<HotStone>() is { } slab) FoodBuilder.Add(slab, Object.FindAnyObjectByType<Pot>());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath, true);
        AssetDatabase.SaveAssets();
        Debug.Log("CAMPLIFE PREPARED");
    }

    /// A player of that scene for Tools/check_camp.sh.
    public static void BuildPlay()
    {
        PlayerSettings.runInBackground = true;
        var result = BuildPipeline.BuildPlayer(new[] { ScenePath }, "Builds/CampLife.app", BuildTarget.StandaloneOSX, BuildOptions.None).summary;
        Debug.Log(result.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? "CAMP PLAYER BUILT" : "PLAYER FAILED");
    }

    /// Every chore that shows the hands, in one run on the world Prepare made.
    public static void Handwork()
    {
        foreach (var chore in new Action[] { Chop, Fire, Lamp, Tea, Cooking })
            try { chore(); } catch (Exception e) { Debug.LogError($"Exception: LIFE {chore.Method.Name}: {e}"); }
        Debug.Log("HANDWORK SEEN");
    }

    static readonly System.Collections.Generic.List<Texture2D> panels = new();
    static float every = 1 / 15f;
    static void Film(float seconds, bool use = false, bool hold = false, bool tab = false, bool thermos = false, float walk = 0)
    {
        for (float t = 0; t < seconds - 1e-3f; t += every)
        {
            Stand(player.transform.position + player.transform.forward * (walk * every), eye.position + eye.forward * 9 + player.transform.forward * (walk * every));
            Play(every - 1e-3f, use, hold, 0, false, tab, thermos);
            (use, tab, thermos) = (false, false, false);
            cam.fieldOfView = Settings.Now.fieldOfView;
            BodyCheck.Render(cam, panels.Count == 0 ? 30 : 4);
            RenderTexture.active = rt;
            var small = RenderTexture.GetTemporary(480, 270, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(rt, small);
            var panel = new Texture2D(480, 270, TextureFormat.RGB24, false);
            RenderTexture.active = small;
            panel.ReadPixels(new Rect(0, 0, 480, 270), 0, 0);
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(small);
            panels.Add(panel);
        }
    }
    static void Sheet(string name)
    {
        int rows = (panels.Count + 7) / 8;
        var all = new Texture2D(480 * 8, 270 * rows, TextureFormat.RGB24, false);
        for (int i = 0; i < panels.Count; i++) { all.SetPixels32(i % 8 * 480, (rows - 1 - i / 8) * 270, 480, 270, panels[i].GetPixels32()); Object.DestroyImmediate(panels[i]); }
        File.WriteAllBytes($"Logs/camplife/strip-{name}.jpg", all.EncodeToJPG(88));
        Object.DestroyImmediate(all);
        panels.Clear();
    }

    /// The fire lit with a match, by day and by night: strips, and four pictures at full size.
    public static void Match()
    {
        foreach (var hour in new[] { 15f, 22 })
        {
            void Begin()
            {
                Open();
                fire.Feed(Object.Instantiate(fire.logShapes[0], Hearth + Vector3.up * 0.5f, Quaternion.identity).transform);
                player.GetComponent<Pouch>().Put(Food.Twigs);
                Stand(Hearth + new Vector3(-0.9f, 0, -0.9f), Hearth + Vector3.up * 0.2f);
                Hour(hour);
                Play(1.5f);
            }
            Begin(); every = 0.1f; Film(4.8f, use: true); every = 1 / 15f; Sheet($"match-{hour}");
            Begin(); float lens = Settings.Now.fieldOfView;
            Play(0.95f, use: true); Shot($"match-{hour}-before", 20, lens); Play(0.32f); Shot($"match-{hour}-struck", 20, lens); Play(0.33f); Shot($"match-{hour}-over", 20, lens); Play(1); Shot($"match-{hour}-under", 20, lens); Play(3); Shot($"match-{hour}-caught", 20, lens);
            if (hour > 15) continue;
            // In rain; broken off by a second press, and by walking off.
            var dry = Weather.Now;
            Begin(); Weather.Now.Rain = 0.5f; every = 0.1f; Film(3.6f, use: true); Sheet("match-rain");
            Begin(); Weather.Now = dry; Film(1.6f, use: true); Film(0.8f, use: true); Film(1.6f, use: true); Play(0.1f, leave: true); Film(0.8f); every = 1 / 15f; Sheet("match-broken");
        }
        Debug.Log("LIFE DONE");
    }

    /// The first eight seconds of the fire as the one who lights it sees them, from the match under the wood on, by noon and by night: Logs/camplife/strip-first-*.jpg, a picture every 0.25 s, and three large ones.
    public static void First()
    {
        foreach (var hour in new[] { 12f, 22 })
        {
            Open();
            Stand(Hearth + new Vector3(-0.9f, 0, -0.9f), Hearth + Vector3.up * 0.2f);
            Hour(hour);
            Play(1.5f);
            Play(2, use: true); every = 0.25f; Film(0.75f); Shot($"first-{hour}-a", 20, Settings.Now.fieldOfView); Film(1.25f); Shot($"first-{hour}-b", 20, Settings.Now.fieldOfView); Film(6); Shot($"first-{hour}-c", 20, Settings.Now.fieldOfView); every = 1 / 15f; Sheet($"first-{hour}");
        }
        Debug.Log("LIFE DONE");
    }

    /// The light of an hour on scene and hands, and the eye used to it.
    static void Hour(float hour)
    {
        Object.FindAnyObjectByType<Day>().Show(hour);
        if (Object.FindAnyObjectByType<Wind>().GetComponent<UnityEngine.Rendering.Volume>().profile.TryGet(out UnityEngine.Rendering.HighDefinition.Exposure exposure)) exposure.adaptationMode.Override(UnityEngine.Rendering.HighDefinition.AdaptationMode.Fixed);
        HandsCheck.Settle(cam, player);
    }

    internal static void Chopped()
    {
        Open();
        var block = GameObject.Find("Chopping block").GetComponentInChildren<Renderer>().bounds;
        var top = new Vector3(block.center.x, block.max.y, block.center.z);
        Stand(top + new Vector3(-0.85f, 0, -0.5f), top);
        Play(0.1f); Film(0.8f, use: true); Look(top + Vector3.up * 0.34f); Play(1.1f); Film(0.8f, hold: true); Film(0.4f); Shot("chop-hit", 20, Settings.Now.fieldOfView); Film(1);
        Sheet("chop");
    }

    /// The hands at camp in motion, a picture every 0.07 s, eight in a row: the lantern taken and carried, the pouch, a fish on the stick, tea, splitting wood, picking.
    public static void Strips()
    {
        Open();
        var stand = GameObject.Find("camp_lantern").transform.position;
        Stand(stand + new Vector3(-0.9f, 0, -0.6f), stand + Vector3.up * 0.15f);
        Play(0.1f); Film(1.2f, use: true);
        Look(eye.position + player.transform.forward * 9 - Vector3.up * 1.5f); Film(1.4f, walk: 1.6f);
        Sheet("lantern");

        Open();
        var pouch = player.GetComponent<Pouch>();
        foreach (var f in new[] { Food.Mushroom, Food.Berries, Food.Garlic, Food.Twigs }) pouch.Put(f);
        Look(eye.position + new Vector3(1, -0.45f, 1));
        Play(0.2f); Film(1.6f, tab: true); Film(0.8f, tab: true);
        Sheet("pouch");
        camper.GiveFish(0.6f);
        Burn();
        Stand(Hearth + new Vector3(-0.9f, 0, -0.9f), Hearth + Vector3.up * 0.2f);
        Play(0.2f); Film(1.2f, use: true); Look(Hearth + Vector3.up * 0.55f); Film(1.2f, hold: true);
        for (int i = 0; i < 6; i++) { Play(12); Play(0.8f, hold: true); }
        Stand(Hearth + new Vector3(-3, 0, -2), Hearth + new Vector3(-40, 5, -20)); Look(eye.position + player.transform.forward * 9 - Vector3.up * 1.9f);
        Play(0.8f); Film(4.5f, use: true);
        Sheet("stick");

        Open();
        player.GetComponent<Pouch>().Put(Food.Berries);
        Burn();
        pot.Sim.Fill(); pot.Hang(); pot.Sim.Add(Food.Berries); Play(170);
        stand = GameObject.Find("camp_thermos").transform.position;
        Stand(stand + new Vector3(0.9f, 0, 0.8f), stand + Vector3.up * 0.12f);
        Play(0.1f); Film(0.8f, use: true);
        Stand(Hearth + new Vector3(-0.62f, 0, -0.66f), pot.transform.position + Vector3.up * 0.1f);
        Play(0.2f); Film(2.4f, thermos: true); Play(1);
        Stand(Hearth + new Vector3(-3, 0, -2), Hearth + new Vector3(-40, 5, -20)); Look(eye.position + player.transform.forward * 9 - Vector3.up * 1.9f);
        Film(4, thermos: true); Film(1.4f, hold: true);
        Sheet("tea");

        Chopped();

        Open();
        foreach (var food in new[] { Food.Mushroom, Food.Berries, Food.Garlic, Food.Twigs })
        {
            var at = Nearest(food);
            Stand(at + new Vector3(-0.9f, 0, -0.9f), at);
            Object.FindAnyObjectByType<Trees>().Spawn();
            Play(0.1f); Film(2.1f, use: true);
        }
        Sheet("pick");
        Debug.Log("LIFE DONE");
    }

    /// The drinks and the bowl at a chosen hour: tea poured and drunk, the stew ladled, at noon and in the low sun. Pictures to Logs/camplife.
    public static void TeaNoon() { at = 12; Tea(); }
    public static void TeaLow() { at = 18.6; Tea(); }
    public static void CookingNoon() { at = 12; Cooking(); }
    public static void CookingLow() { at = 18.6; Cooking(); }
    public static void FireDusk() { at = 19.6; Fire(); }
    /// Cooking from the player's eye with what the game says under each picture (LIFE SHOT lines): the hot stone and the stew, noon and night,
    /// five pictures a run (A, then B; B plays A again without drawing it).
    public static void StoneNoonA() { at = 12; Stone(0); }
    static float stoneKg = 0.4f; // under Platter.Whole: a longer fish no longer goes on the stone
    public static void StoneWholeNoonA() { at = 12; stoneKg = 0.4f; Stone(0); }
    public static void StoneWholeNoonB() { at = 12; stoneKg = 0.4f; Stone(1); }
    public static void StoneWholeNightA() { at = 21.5; stoneKg = 0.4f; Stone(0); }
    public static void StoneWholeNightB() { at = 21.5; stoneKg = 0.4f; Stone(1); }
    public static void StoneEatNoon() { at = 12; stoneKg = 0.4f; Stone(2); }
    public static void StoneEatNight() { at = 21.5; stoneKg = 0.4f; Stone(2); }
    public static void StoneNoonB() { at = 12; Stone(1); }
    public static void StoneNightA() { at = 21.5; Stone(0); }
    public static void StoneNightB() { at = 21.5; Stone(1); }
    public static void StewNoonA() { at = 12; Stew(0); }
    public static void StewNoonB() { at = 12; Stew(1); }
    public static void StewNightA() { at = 21.5; Stew(0); }
    public static void StewNightB() { at = 21.5; Stew(1); }

    static void Moment(string name, int part, int now)
    {
        if (stone)
        {
            const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
            var args = new object[] { null };
            bool looked = (bool)typeof(HotStone).GetMethod("Looked", F).Invoke(stone, args);
            var spot = (CampSpot)typeof(Camper).GetMethod("Looked", F).Invoke(camper, null);
            var coal = stone.embers.GetComponentInChildren<Renderer>(true);
            var burn = new MaterialPropertyBlock();
            if (coal) coal.GetPropertyBlock(burn);
            if (coal) Debug.Log($"LIFE EMBERS {name}: in the fire's bed {fire.bed.Contains(coal)}, shader {coal.sharedMaterial.shader.name}, charred {coal.sharedMaterial.IsKeywordEnabled("_CHARRED")}, burn {burn.GetVector("_Burn")}, colour {coal.sharedMaterial.GetColor("_BaseColor")}, map {(coal.sharedMaterial.GetTexture("_BaseColorMap") ? coal.sharedMaterial.GetTexture("_BaseColorMap").name : "none")}");
            foreach (var piece in stone.On.pieces)
                Debug.Log($"LIFE PIECE {name}: slot {piece.slot} turned {piece.turned} held {piece.held} left cooked {piece.left.Cooked:0.00} brown {piece.left.Brown:0.00} right cooked {piece.right.Cooked:0.00} brown {piece.right.Brown:0.00} down brown {piece.Down.Brown:0.00}");
            Debug.Log($"LIFE STEAM {name}: {stone.steam.particleCount} particles, rate {stone.steam.emission.rateOverTime.constant:0.0}, colour {stone.steam.main.startColor.color}, at {stone.steam.transform.position - stone.slab.position}, playing {stone.steam.isPlaying}, in all {all.Contains(stone.steam)}, space {stone.steam.main.simulationSpace}");
            Debug.Log($"LIFE STATE {name}: act {typeof(HotStone).GetField("act", F).GetValue(stone)}, stone looked {looked} at {args[0]}, spot {(spot ? spot.kind.ToString() : "none")}, hands free {camper.HandsFree}, busy {camper.GetComponents<Chore>().FirstOrDefault(c => c.Busy)?.GetType().Name ?? "none"}, eye {eye.position - stone.slab.position}");
        }
        if (part == now) Shot(name + "-" + (at < 18 ? "noon" : "night"), 20, 50); else Debug.Log($"LIFE SHOT {name}-{(at < 18 ? "noon" : "night")} (not drawn) [{offer}]"); }
    static void Until(System.Func<bool> done, float most) { for (float t = 0; t < most && !done(); t += 0.5f) Play(0.5f); }

    static void Stone(int part)
    {
        Open();
        camper.GiveFish(stoneKg);
        Burn();
        var stone = player.GetComponent<HotStone>();
        var mid = stone.laid.position;
        var side = (mid - Hearth); side.y = 0; side = side.normalized;
        Stand(mid + side * 0.85f, stone.slab.position);
        Play(0.3f); Moment("stone-1-before-laid", part, -1); // four pictures a run
        Play(0.1f, use: true); Play(5);
        Look(mid); Play(20); Moment("stone-2-laid-hot", part, 0);
        // Two fillets lie side by side; the eye stays on the first, and only that one is turned: the other burns meanwhile.
        var aim = stone.slab.TransformPoint(new Vector3(-0.118f, 0, -0.1f));
        Look(mid); Play(0.1f, use: true); Play(2.5f); Look(aim); Play(0.5f); Moment("stone-3-fish-on", part, 0);
        Until(() => offer.Contains("거의"), 120); Look(aim); Play(0.3f); Moment("stone-4-cooking-below", part, 0);
        Until(() => offer.Contains("뒤집으세요"), 150); Look(aim); Play(0.3f); Moment("stone-5-game-says-turn", part, 0); // not "뒤집기", the key is always named
        Play(0.1f, hold: true); Play(2.5f); Look(aim); Play(0.3f); Moment("stone-6-turned", part, 1);
        if (part != 2) { Until(() => offer.Contains("탄내"), 200); Look(aim); Moment("stone-7-the-other-burns", part, 1); } // eaten done, not burnt
        Until(() => offer.Contains("다 익었"), 200); Look(aim); Play(0.3f); Moment("stone-8-done", part, -1); // logged, not drawn: four pictures a run
        if (part == 2)
        {
            // Eaten off the stone, done: two bites, turned over, the bones, put down (HotStone.Eat's own times).
            Until(() => offer.Contains("먹기"), 300); Look(aim); Play(0.1f, use: true); Play(4.2f); Moment("eat-1-bites", 2, 2); Play(2.3f); Moment("eat-2-turned", 2, 2); Play(3.0f); Moment("eat-3-bones", 2, 2); Play(0.8f); Moment("eat-4-put-down", 2, 2); // "다 익었" is also said of the side above alone
            Debug.Log("LIFE DONE");
            return;
        }
        Until(() => offer.Contains("타기") || offer.Contains("탔"), 200); Look(aim); Play(0.3f); Moment("stone-9-too-long", part, 1);
        if (at > 18)
        {
            // By night from 5 m, standing: is the smoke of the burning piece found within two seconds?
            var far = stone.slab.position + Vector3.ProjectOnPlane(stone.slab.position - Hearth, Vector3.up).normalized * 5;
            Stand(far, stone.slab.position + Vector3.up * 0.25f); Play(1.5f); Moment("stone-10-from-5m", part, 1);
        }
        else { Look(aim); Play(0.1f, use: true); Play(1.5f); Moment("stone-10-eating", part, 1); }
        Debug.Log("LIFE DONE");
    }

    static void Stew(int part)
    {
        Open();
        var pouch = player.GetComponent<Pouch>();
        foreach (var f in new[] { Food.Mushroom, Food.Garlic, Food.Mushroom }) pouch.Put(f);
        camper.GiveFish(0.7f);
        Burn();
        Stand(pot.transform.position + new Vector3(0.3f, 0, 1.1f), pot.transform.position + Vector3.up * 0.06f);
        Play(0.1f); Play(0.8f, use: true);
        var shore = Hearth;
        while (ground.SampleHeight(shore) + ground.transform.position.y > 0) shore.x -= 0.25f;
        Stand(shore, new Vector3(shore.x - 1.8f, 0, shore.z));
        Play(0.5f); Play(0.8f, use: true); Play(2);
        Stand(Hearth + new Vector3(-0.95f, 0, -1.0f), Hearth + Vector3.up * 0.3f);
        Play(0.6f); Play(1, use: true);
        Look(pot.transform.position + Vector3.up * 0.08f); Play(1); Moment("stew-1-hung-water", part, 0);
        Play(0.1f, push: -1); Play(0.5f);
        Look(pot.transform.position + Vector3.up * 0.1f);
        Play(0.8f, use: true); Play(1); Moment("stew-2-fish-in", part, 0); // the fish
        Play(0.9f, tab: true);
        for (int i = 0; i < 3; i++) { Look(pot.transform.position + Vector3.up * 0.08f); Play(0.5f, use: true); }
        Play(0.8f, tab: true); Play(1); Moment("stew-3-all-in", part, 0);
        Until(() => pot.Sim.Boil > 0.08f, 300); Look(pot.transform.position + Vector3.up * 0.08f); Play(0.3f); Moment("stew-4-first-bubbles", part, 0);
        Until(() => pot.Sim.Boil > 0.5f, 300); Look(pot.transform.position + Vector3.up * 0.08f); Play(0.3f); Moment("stew-5-boiling", part, 0);
        Until(() => offer.Contains("알맞게"), 400); Look(pot.transform.position + Vector3.up * 0.08f); Play(0.3f); Moment("stew-6-done", part, 1);
        Stand(Hearth + new Vector3(-0.62f, 0, -0.66f), pot.transform.position + Vector3.up * 0.1f);
        Play(1.2f); Play(1.3f, use: true); Moment("stew-7-ladled", part, 1);
        Play(1.5f); Look(eye.position + player.transform.forward * 2 - Vector3.up * 1.2f); Play(0.5f); Moment("stew-8-bowl", part, 1);
        for (int spoon = 0; spoon < 3 && offer.EndsWith("| "); spoon++) { Play(0.1f, hold: true); Play(1.2f); } // three spoonfuls: the level has fallen
        Play(0.1f, hold: true); Play(1.0f); Moment("stew-9-eating", part, 1); // a second into the next spoonful, the eye down at the bowl (after the last it was up at the pot)
        for (int spoon = 0; spoon < 14 && offer.EndsWith("| "); spoon++) { Play(0.1f, hold: true); Play(1.2f); } // spoon after spoon until the taste is said
        Debug.Log($"LIFE stew {pot.Sim.temperature:0} C boil {pot.Sim.Boil:0.00}");
        Debug.Log("LIFE DONE");
    } // the wood taken, laid and lit, at dusk, for the grilling sheet (GrillCheck.Story)
    static double at = -1;

    internal static void Open()
    {
        foreach (var m in AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => a.GetName().Name == "WildCamping.Tests" ? a.GetTypes() : Type.EmptyTypes).Where(t => t.Name is "StewTests" or "CookingTests").SelectMany(t => t.GetMethods()).Where(m => m.GetCustomAttributes().Any(a => a.GetType().Name == "TestAttribute")))
            try { m.Invoke(Activator.CreateInstance(m.DeclaringType), null); Debug.Log("LIFE ok " + m.Name); } catch (Exception e) { Debug.Log("LIFE FAIL " + m.Name + " " + e.InnerException?.Message.Replace('\n', ' ')); }
        EditorSceneManager.OpenScene(ScenePath);
        Settings.Now.guide = 0; // the judge's pictures without the guide's outlines and marks
        player = GameObject.Find("Player");
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        cam = Camera.main;
        eye = cam.transform;
        camper = player.GetComponent<Camper>();
        stone = player.GetComponent<HotStone>();
        if (!player.GetComponent<Matches>()) CampLifeBuilder.Matchbox(player, GameObject.Find("Camp").transform); // a scene from before 2026-12-24
        walker = player.GetComponent<Walker>();
        fire = Object.FindAnyObjectByType<Campfire>();
        pot = Object.FindAnyObjectByType<Pot>();
        if (pot && !pot.cookedSteak) pot.cookedSteak = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Camp/steak_cooked_d.jpg"); // the scene is older than CampLifeBuilder, as in GrillCheck
        if (pot && pot.cookedChunks is not { Length: > 0 }) (pot.chunks, pot.cookedChunks, pot.whiteChunks, pot.cookedWhiteChunks) = CampLifeBuilder.Chunks();
        if (pot && !pot.cookedWhiteSteak) pot.cookedWhiteSteak = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Camp/steak_white_cooked_d.jpg");
        foreach (var c in player.GetComponents<Chore>()) if (c is Rower or Baiting or Tying or Rods or Anchoring) Object.DestroyImmediate(c); // they want the rod or the boat
        Object.DestroyImmediate(player.GetComponent<Angler>());
        typeof(Walker).GetField("eye", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(walker, eye);
        Object.FindAnyObjectByType<Trees>().Spawn();
        Physics.SyncTransforms();
        CampBuilder.land = ground;
        CampBuilder.Coals(fire); // however old the saved scene is; the bare model has no material and its coals were white cubes
        fire.Begin();
        pot.Begin();
        camper.Begin();
        hands = player.GetComponent<Hands>();
        hands.Setup();
        all = Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include);
        if (at > 0) Object.FindAnyObjectByType<Day>().Show(24 + at);
        if (player.GetComponent<Kettle>() is { bowl: { } bowl }) foreach (var r in bowl.GetComponentsInChildren<Renderer>(true)) if (r.sharedMaterial && r.sharedMaterial.name.Contains("bowl")) CampBuilder.Matt(r.sharedMaterial, 0.3f); // the world may be older
        Directory.CreateDirectory("Logs/camplife");
        rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
    }

    static string offer = "";

    internal static void Play(float seconds, bool use = false, bool hold = false, float push = 0, bool leave = false, bool tab = false, bool thermos = false)
    {
        const float dt = 1 / 30f;
        for (float t = 0; t < seconds; t += dt)
        {
            fire.Tick(dt);
            pot.Tick(dt);
            if (stone) stone.Step(dt); // its own Update in the game; without it the food on the stone has no colour
            // Simulate in small steps out of play mode drops the fraction of a particle each step: the stone's smoke, by its rate, all but vanished.
            if (stone && stone.steam.gameObject.activeInHierarchy) { owed += stone.steam.emission.rateOverTime.constant * dt; if (owed >= 1) { stone.steam.Emit((int)owed); owed -= (int)owed; } }
            eye.localRotation = Quaternion.Euler(walker.Pitch, 0, 0);
            camper.Tick(dt, use, hold, push, leave, tab, thermos);
            use = tab = thermos = false; push = 0;
            eye.localRotation = Quaternion.Euler(walker.Pitch, 0, 0);
            Physics.simulationMode = SimulationMode.Script;
            Physics.Simulate(dt);
            Physics.simulationMode = SimulationMode.FixedUpdate; // it is a project setting and would be kept
            hands.Draw(dt);
            foreach (var p in all) if (p.gameObject.activeInHierarchy) p.Simulate(dt, true, false);
        }
        var hint = Object.FindAnyObjectByType<Hint>();
        string Of(string field) => hint ? (string)typeof(Hint).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(hint) : "";
        if (Of("offer") + " | " + Of("note") != offer) Debug.Log($"LIFE [{offer = Of("offer") + " | " + Of("note")}]");
        if (hint) Object.DestroyImmediate(hint.gameObject);
    }

    internal static void Look(Vector3 at)
    {
        var d = at - eye.position;
        player.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0);
        walker.Pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
        eye.localRotation = Quaternion.Euler(walker.Pitch, 0, 0);
        Physics.SyncTransforms();
    }

    internal static void Stand(Vector3 p, Vector3 at)
    {
        p.y = ground.SampleHeight(p) + ground.transform.position.y;
        player.transform.position = p;
        Look(at);
    }

    static void Shot(string name, int frames = 24, float lens = 65)
    {
        cam.fieldOfView = lens;
        var feet = player.transform.position;
        Shader.SetGlobalVector("_Walker", new Vector4(feet.x, feet.y, feet.z, 55)); // GroundCover does this in the game
        BodyCheck.Render(cam, frames);
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        File.WriteAllBytes("Logs/camplife/" + name + ".jpg", image.EncodeToJPG(90));
        Flank(name, image, cam);
        Debug.Log($"LIFE SHOT {name} [{offer}]"); // what the game says as it is taken, for the sheets of the cooking from the player's eye
        if (fire && stone && stone.slab) Debug.Log($"LIFE LIGHT {name}: firelight {fire.LightHeight:0.00} m over the hearth, wood up to {fire.Top:0.00}, flames {fire.Sim.Flame:0.00}, coals {fire.Sim.Coals:0.00}, slab top {stone.slab.position.y - fire.transform.position.y:0.00} m, {Vector3.Distance(new Vector3(stone.slab.position.x, 0, stone.slab.position.z), new Vector3(fire.transform.position.x, 0, fire.transform.position.z)):0.00} m out");
        if (fire && typeof(Campfire).GetField("cook", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)?.GetValue(fire) is Light cone)
            Debug.Log($"LIFE CONE {name}: on {cone.enabled}, {cone.type}, {cone.intensity:0.0} cd, {cone.colorTemperature:0} K, {cone.transform.position - fire.transform.position}"); // the light that shows the food by night: is it lit when the picture is taken
    }

    /// The mean brightness (0..1, as in the picture) of the seen flank of the largest roasting fish in view: the middle of its outline on the picture,
    /// half its length and a third of its height, so that neither fins nor what lies round it count. The four stages are told by it (team-lead):
    /// raw 1, turn 0.75, done 0.45, near burnt 0.22 of the raw one.
    internal static void Flank(string name, Texture2D image, Camera cam)
    {
        // Sampled where the fish's own vertices fall on the picture, those of its flank turned to the eye (not fins: thin sheets in its middle plane,
        // nor the rim where the flank turns away), so the stone round it does not count.
        foreach (var f in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            if (!f.name.StartsWith("Fish on the") || !f.sharedMesh || f.GetComponent<Renderer>() is not { enabled: true } || !f.gameObject.activeInHierarchy) continue;
            var mesh = f.sharedMesh; var v = mesh.vertices; var n = mesh.normals; var box = mesh.bounds;
            double sum = 0; int count = 0;
            for (int i = 0; i < v.Length; i++)
            {
                if (Mathf.Abs(v[i].x - box.center.x) < box.extents.x * 0.3f) continue; // the middle plane: fins, the back's and the belly's edge
                var w = f.transform.TransformPoint(v[i]);
                if (Vector3.Dot(f.transform.TransformDirection(n[i]).normalized, (cam.transform.position - w).normalized) < 0.5f) continue;
                var s = cam.WorldToViewportPoint(w);
                if (s.z < 0 || s.x < 0 || s.x > 1 || s.y < 0 || s.y > 1) continue;
                var p = image.GetPixel((int)(s.x * image.width), (int)(s.y * image.height));
                sum += 0.2126 * p.r + 0.7152 * p.g + 0.0722 * p.b; count++;
            }
            if (count > 0) Debug.Log($"FLANK {name}: {sum / count:0.000} mean of {count} points on {f.name}");
        }
    }

    internal static void Burn()
    {
        fire.Light();
        Play(60);
    }

    // --- the runs

    public static void Sizes()
    {
        foreach (var path in Directory.GetFiles("Assets/World", "camp_*.prefab"))
        {
            var g = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var r = g.GetComponentsInChildren<MeshFilter>()[0];
            Debug.Log($"LIFE {g.name} root scale {g.transform.localScale} child {r.name} {r.transform.lossyScale} {r.transform.localEulerAngles} mesh {r.sharedMesh.bounds}");
        }
    }

    public static void Finds()
    {
        Open();
        var forage = player.GetComponent<Forage>();
        // How many there are along a walk inland, and one of each kind close up.
        var seen = new System.Collections.Generic.Dictionary<Food, Vector3>();
        var counts = new int[5];
        int stops = 0;
        for (int ring = 0; ring < 3; ring++)
            for (int i = 0; i < 12; i++)
            {
                var p = Hearth + Quaternion.Euler(0, i * 30, 0) * Vector3.forward * (90 + ring * 170);
                p.y = ground.SampleHeight(p) + ground.transform.position.y;
                if (p.y < 1) continue;
                stops++;
                player.transform.position = p;
                forage.Follow(int.MaxValue);
                foreach (var f in forage.Around) { counts[(int)f.food]++; if (!seen.TryGetValue(f.food, out var was) || (was - Hearth).sqrMagnitude > (f.at - Hearth).sqrMagnitude) seen[f.food] = f.at; }
            }
        Debug.Log($"LIFE finds per 25 cells of 32 m at {stops} places: mushroom {counts[0] / (float)stops:0.0} berries {counts[1] / (float)stops:0.0} garlic {counts[2] / (float)stops:0.0} twigs {counts[3] / (float)stops:0.0}");
        foreach (var (food, at) in seen)
        {
            Debug.Log($"LIFE {food} at {at}, {(at - Hearth).magnitude:0} m from camp");
            Stand(at + new Vector3(-0.9f, 0, -0.9f), at);
            forage.Follow(int.MaxValue);
            Object.FindAnyObjectByType<Trees>().Spawn();
            Play(0.1f);
            Shot("find-" + food, 30);
        }
        Debug.Log("LIFE DONE");
    }

    internal static Vector3 Nearest(Food food)
    {
        var forage = player.GetComponent<Forage>();
        for (int ring = 1; ring < 12; ring++)
            for (int i = 0; i < 12; i++)
            {
                var p = Hearth + Quaternion.Euler(0, i * 30, 0) * Vector3.forward * (ring * 60);
                p.y = ground.SampleHeight(p) + ground.transform.position.y;
                if (p.y < 1) continue;
                player.transform.position = p;
                forage.Follow(int.MaxValue);
                foreach (var f in forage.Around) if (f.food == food) return f.at;
            }
        throw new Exception("none");
    }

    public static void Picking()
    {
        Open();
        foreach (var food in new[] { Food.Mushroom, Food.Berries, Food.Garlic, Food.Twigs })
        {
            var at = Nearest(food);
            Stand(at + new Vector3(-0.9f, 0, -0.9f), at);
            Object.FindAnyObjectByType<Trees>().Spawn();
            Play(0.1f);
            Play(1.9f, use: true);
            Shot("pick-" + food, 20, 45);
            Play(1.5f);
        }
        var pouch = player.GetComponent<Pouch>();
        foreach (var f in new[] { Food.Mushroom, Food.Berries, Food.Garlic, Food.Mushroom, Food.Twigs }) pouch.Put(f);
        Look(eye.position + new Vector3(1, -0.45f, 1));
        Play(1.2f, tab: true);
        Shot("pouch", 20);
        Debug.Log("LIFE DONE");
    }

    public static void Cooking()
    {
        Open();
        var pouch = player.GetComponent<Pouch>();
        foreach (var f in new[] { Food.Mushroom, Food.Garlic, Food.Mushroom }) pouch.Put(f);
        camper.GiveFish(0.7f);
        Burn();
        Stand(pot.transform.position + new Vector3(0.3f, 0, 1.1f), pot.transform.position + Vector3.up * 0.06f);
        Play(0.1f); Play(0.8f, use: true);
        // To the lake.
        var shore = Hearth;
        while (ground.SampleHeight(shore) + ground.transform.position.y > 0) shore.x -= 0.25f;
        Stand(shore, new Vector3(shore.x - 1.8f, 0, shore.z));
        Play(0.5f); Play(0.8f, use: true); Debug.Log($"LIFE pot {pot.transform.position - eye.position} pitch {walker.Pitch}"); Shot("fill", 20); Play(2);
        Debug.Log($"LIFE water {pot.Sim.water}");
        Stand(Hearth + new Vector3(-0.95f, 0, -1.0f), Hearth + Vector3.up * 0.3f);
        Play(0.6f); Play(1, use: true);
        Look(pot.transform.position + Vector3.up * 0.08f);
        Play(1); Shot("hung", 24, 32);
        Play(0.1f, push: -1); Play(0.5f);
        Look(pot.transform.position + Vector3.up * 0.1f);
        Play(0.8f, use: true); // the fish
        Play(0.9f, tab: true);
        for (int i = 0; i < 3; i++) { Look(pot.transform.position + Vector3.up * 0.08f); Play(0.5f, use: true); }
        Play(0.8f, tab: true);
        Debug.Log($"LIFE {pot.Sim.temperature:0} C, pieces {pot.Sim.pieces.Count}");
        Play(150);
        Debug.Log($"LIFE {pot.Sim.temperature:0} C boil {pot.Sim.Boil:0.00} {pot.Sim.Colour} {string.Join(" ", pot.Sim.pieces.Select(p => p.food + " " + p.cooked.ToString("0.0")))}");
        Stand(Hearth + new Vector3(-0.62f, 0, -0.66f), pot.transform.position + Vector3.up * 0.1f);
        Play(1.2f, hold: true); Shot("stir", 24, 32);
        Play(1.2f); Play(1.3f, use: true); Shot("ladle", 20, 45);
        Play(1.5f); Look(Hearth + new Vector3(2, 0.4f, 1)); Play(0.5f); Shot("bowl", 20, 40);
        for (int i = 0; i < 4; i++) { Play(0.1f, hold: true); Play(1.7f); }
        Play(1);
        Debug.Log($"LIFE warmth {Warmth.Level:0.00}, left in the pot {pot.Sim.water:0.00}, pieces {pot.Sim.pieces.Count}");
        Debug.Log("LIFE DONE");
    }

    public static void Tea()
    {
        Open();
        var pouch = player.GetComponent<Pouch>();
        pouch.Put(Food.Berries);
        Burn();
        pot.Sim.Fill(); pot.Hang(); pot.Sim.Add(Food.Berries); Play(170);
        Debug.Log($"LIFE tea {pot.Sim.temperature:0} C boil {pot.Sim.Boil:0.00} {pot.Sim.Colour}");
        var stand = GameObject.Find("camp_thermos").transform.position;
        Stand(stand + new Vector3(0.9f, 0, 0.8f), stand + Vector3.up * 0.12f);
        Play(0.1f); Play(0.2f, use: true);
        Stand(Hearth + new Vector3(-0.62f, 0, -0.66f), pot.transform.position + Vector3.up * 0.1f);
        Play(0.2f); Shot("tea-pot", 24);
        Play(1.2f, thermos: true); Shot("tea-fill", 20, 40); Play(2);
        Stand(Hearth + new Vector3(-3, 0, -2), Hearth + new Vector3(-40, 5, -20)); walker.Pitch = 12;
        Play(1.65f, thermos: true); Shot("tea-pour", 20);
        Play(2.2f); Shot("tea-cup", 20);
        Play(0.1f, hold: true); Play(0.7f); Shot("tea-drink", 20);
        Play(1); for (int i = 0; i < 2; i++) { Play(0.1f, hold: true); Play(1.8f); }
        Debug.Log($"LIFE warmth {Warmth.Level:0.00}");
        Debug.Log("LIFE DONE");
    }

    /// A log taken, put on, and the fire lit.
    internal static void Fire()
    {
        Open();
        var pile = GameObject.Find("Woodpile").transform.position;
        player.GetComponent<Pouch>().Put(Food.Twigs);
        Stand(pile + new Vector3(-0.9f, 0, -0.7f), pile + Vector3.up * 0.15f);
        Play(0.1f); Play(0.35f, use: true); Shot("fire-log", 20); Play(0.6f);
        Look(eye.position + player.transform.forward * 9 - Vector3.up * 1.5f); Play(0.5f); Shot("fire-carried", 20);
        Stand(Hearth + new Vector3(-0.9f, 0, -0.9f), Hearth + Vector3.up * 0.2f);
        Play(0.2f); Play(0.35f, use: true); Shot("fire-laid", 20); Play(1.5f);
        Play(0.6f, use: true); Shot("fire-lit", 20);
    }

    internal static void Lamp()
    {
        Open();
        var stand = GameObject.Find("camp_lantern").transform.position;
        Stand(stand + new Vector3(-0.9f, 0, -0.6f), stand + Vector3.up * 0.15f);
        Play(0.1f); Play(0.55f, use: true); Shot("lamp-taken", 20); Play(1.2f);
        Look(eye.position + player.transform.forward * 9 - Vector3.up * 1.5f); Play(0.6f); Shot("lamp-carried", 20, Settings.Now.fieldOfView);
        Hour(22); Play(0.3f); Shot("lamp-night", 20, Settings.Now.fieldOfView);
        var lit = Bounce.Lamp; Bounce.Lamp = Color.black; player.GetComponent<Bounce>().Refresh(); Shot("lamp-night-before", 20, Settings.Now.fieldOfView); Bounce.Lamp = lit; player.GetComponent<Bounce>().Refresh();
        Look(eye.position + player.transform.forward * 2 - Vector3.up * 1.6f); Play(0.6f); Shot("lamp-down", 20, Settings.Now.fieldOfView);
    }

    public static void Chop()
    {
        Open();
        var block = GameObject.Find("Chopping block").GetComponentInChildren<Renderer>().bounds;
        var top = new Vector3(block.center.x, block.max.y, block.center.z);
        Stand(top + new Vector3(-0.85f, 0, -0.5f), top);
        Play(0.1f); Shot("block", 30, 18);
        Play(1.2f, use: true); Look(top + Vector3.up * 0.34f); Play(0.5f); Shot("chop-ready", 20);
        Play(0.9f, hold: true); Shot("chop-raised", 6);
        float pitch = walker.Pitch;
        Look(top + Vector3.up * 0.34f);
        Play(0.12f); Shot("chop-strike", 16); Play(0.3f); Shot("chop-split", 16);
        Play(2); Shot("chop-fallen", 16);
        var pile = GameObject.Find("Woodpile").transform;
        int Count() => pile.Cast<Transform>().Count(t => t.gameObject.activeSelf);
        int before = Count();
        Look(top); Play(0.1f); Play(2.2f, use: true);
        Debug.Log($"LIFE pile {before} -> {Count()}");
        Debug.Log("LIFE DONE");
    }

    /// A split piece lying by the block is taken like one of the stack, and put back it lies on the stack.
    public static void Piece()
    {
        Open();
        var camper = player.GetComponent<Camper>();
        int Loose() => Object.FindObjectsByType<CampSpot>(FindObjectsSortMode.None).Count(c => c.enabled && c.kind == CampSpot.Kind.Wood && c.name != "Woodpile");
        int Stack() => camper.woodpile.Cast<Transform>().Count(t => t.gameObject.activeSelf);
        var piece = Object.FindObjectsByType<CampSpot>(FindObjectsSortMode.None).First(c => c.kind == CampSpot.Kind.Wood && c.name.EndsWith("split_0"));
        var at = piece.GetComponentInChildren<Renderer>().bounds.center;
        (int loose, int stack) = (Loose(), Stack());
        Stand(at + new Vector3(-0.8f, 0, 0.9f), at);
        Play(0.6f); Shot("piece-seen", 20, Settings.Now.fieldOfView);
        Play(0.5f, use: true); Shot("piece-reached", 20, Settings.Now.fieldOfView); Play(1.7f); Shot("piece-held", 20, Settings.Now.fieldOfView);
        Debug.Log($"LIFE piece: loose {loose} -> {Loose()}, in hand {camper.HasLog}, stack {stack} -> {Stack()}");
        Play(0.5f, use: true);
        Debug.Log($"LIFE put back: in hand {camper.HasLog}, stack {Stack()}");
        Debug.Log(!camper.HasLog && Loose() == loose - 1 && Stack() == stack + 1 ? "LIFE DONE" : "LIFE FAILED");
    }

    public static void Night()
    {
        Open();
        var day = Object.FindAnyObjectByType<Day>();
        var sleeper = player.GetComponent<Sleeper>();
        var bag = sleeper.bag.position;
        Stand(bag + (Hearth - bag).normalized * 1.5f, bag + (Hearth - bag).normalized * 0.4f + Vector3.up * 0.1f);
        Play(0.1f); Shot("bed", 30);
        Play(3.2f, use: true);
        Debug.Log($"LIFE lying at {eye.position - bag}, pitch {walker.Pitch}");
        Shot("lying", 24);
        Play(2.8f, leave: true);
        day.Show(22.5);
        Burn();
        var stand = GameObject.Find("camp_lantern").transform.position;
        Stand(stand + new Vector3(-0.9f, 0, -0.6f), stand + Vector3.up * 0.15f);
        Play(0.1f); Play(1.2f, use: true);
        Stand(Hearth + new Vector3(7, 0, 3), Hearth + new Vector3(20, 1.5f, 6));
        Play(1); var lit = player.GetComponent<Lantern>().flame; Debug.Log($"LIFE lamp {lit.enabled} {lit.intensity} {lit.range} {lit.transform.position - eye.position}");
        Shot("lantern", 80); Look(eye.position + Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(-0.3f, -0.2f, 0.62f)); Shot("lantern-close", 10, 30);
        Debug.Log("LIFE DONE");
    }
}
