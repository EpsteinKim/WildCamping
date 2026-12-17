using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;

/// World and player in one go for Tools/check_species.sh: Tools/unity.sh SpeciesCheck.Build "PLAYER BUILT"
/// Without play mode, on the saved lake, which is not saved again: Places ("SPECIES TRIED") fishes where the two difficult kinds live, lays the heaps of BoulderBuilder, and takes pictures of them and of the smelt from the boat's height to Logs/species.
public static class SpeciesCheck
{
    static Angler angler;
    static GameObject player;
    static Terrain ground;
    static Wildlife life;

    public static void Build()
    {
        WorldBuilder.Build();
        Builder.Mac();
    }

    static float Ground(Vector3 p) => ground.SampleHeight(p) + ground.transform.position.y;

    static void Open()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        player = GameObject.Find("Player");
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        ground.terrainData = Object.Instantiate(ground.terrainData); // the heaps must not get into the saved one
        // A world built since has them already.
        if (!ground.terrainData.treeInstances.Any(t => (new Vector2(t.position.x - 0.5f, t.position.z - 0.5f) * Landscape.Size - BoulderBuilder.Heaps[0]).magnitude < 0.1f)) BoulderBuilder.Add(player, ground);
        foreach (var old in new Component[] { player.GetComponent<Baiting>(), player.GetComponent<Rods>(), player.GetComponent<Hands>() }) if (old) Object.DestroyImmediate(old);
        BodyBuilder.Add(player, ground);
        TackleBuilder.Add(player, ground);
        WildlifeBuilder.Add(player, ground);
        life = Object.FindAnyObjectByType<Wildlife>();
        life.Begin();
        angler = player.GetComponent<Angler>();
        angler.bot = true;
        typeof(Angler).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(angler, null);
    }

    /// Places for heaps of rock near the first camp: steep enough that deep water is within a cast, away from the bay and from the boat's way.
    public static void Heaps()
    {
        Open();
        var home = player.transform.position;
        var boat = Object.FindAnyObjectByType<Boat>().transform.position;
        Vector2 landing = new(boat.x, boat.z), out_ = Island.Centre - landing;
        var all = new List<(float worth, Vector2 at)>();
        for (float x = -320; x <= 320; x += 4)
            for (float z = -320; z <= 320; z += 4)
            {
                var at = new Vector3(home.x + x, 0, home.z + z);
                var flat = new Vector2(at.x, at.z);
                if (x * x + z * z is < 45 * 45 or > 320 * 320 || Ground(at) is < -1.9f or > -1.2f || (flat - Sites.Bay).magnitude < 95 || (flat - landing).magnitude < 35) continue;
                float along = Mathf.Clamp01(Vector2.Dot(flat - landing, out_) / out_.sqrMagnitude);
                if ((flat - landing - out_ * along).magnitude < 25) continue;
                float deepest = Enumerable.Range(0, 16).Max(a => -Ground(at + Quaternion.Euler(0, a * 22.5f, 0) * Vector3.forward * 4.5f));
                float shore = Enumerable.Range(0, 24).SelectMany(a => new[] { 9f, 11, 13 }.Select(r => (r, y: Ground(at + Quaternion.Euler(0, a * 15, 0) * Vector3.forward * r)))).Where(p => p.y is > 0.1f and < 1.2f).Select(p => p.r).DefaultIfEmpty(99).Min();
                if (shore < 99) all.Add((deepest - shore * 0.05f, flat));
            }
        var chosen = new List<(float worth, Vector2 at)>();
        foreach (var c in all.OrderByDescending(c => c.worth)) if (chosen.Count < 8 && chosen.All(o => (o.at - c.at).magnitude > 60)) chosen.Add(c);
        Debug.Log($"HEAPS of {all.Count}: {string.Join(" ", chosen.Select(c => $"({c.at.x:0.0}f, {c.at.y:0.0}f) {c.worth:0.0} {(c.at - new Vector2(home.x, home.z)).magnitude:0} m"))}");
    }

    /// The lenok under the fall, which casts as far as the play test does.
    public static void Fall()
    {
        Open();
        var (stand, pool) = (CampLifePlay.FallStand(Ground), global::Brook.Pool);
        float far = new Vector2(stand.x - pool.x, stand.z - pool.z).magnitude;
        foreach (int seed in new[] { 1, 2 }) { Random.InitState(seed); Try("열목어", stand, pool, Mathf.Clamp(far * 0.045f - 0.2f, 0.14f, 1.1f)); }
        Debug.Log("SPECIES TRIED");
    }

    /// The heaps alone, three times over.
    public static void Again()
    {
        Open();
        var all = CampLifePlay.Boulders(life.Woods, ground.terrainData.treeInstanceCount, Ground, player.transform.position);
        foreach (int seed in new[] { 1, 2, 3 })
            foreach (var heap in BoulderBuilder.Heaps)
            {
                Random.InitState(seed);
                var (stand, target, _) = all.First(b => (new Vector2(b.rock.x, b.rock.z) - heap).magnitude < 5);
                Try("쏘가리", stand, target, 0.2f);
            }
        Debug.Log("SPECIES TRIED");
    }

    public static void Places()
    {
        Open();
        Object.FindAnyObjectByType<Trees>().Spawn();
        var stands = CampLifePlay.BrookStands(Ground, life.Sunward);
        var chosen = new List<(Vector3 stand, Vector3 target)>();
        foreach (var s in stands) if (chosen.Count < 4 && chosen.All(c => (c.target - s.target).magnitude > 15)) chosen.Add(s);
        Random.InitState(3);
        foreach (var (stand, target) in chosen) Try("산천어", stand, target, 0.05f);
        var all = CampLifePlay.Boulders(life.Woods, ground.terrainData.treeInstanceCount, Ground, player.transform.position);
        Debug.Log($"BOULDERS {all.Count}");
        var heaps = BoulderBuilder.Heaps;
        for (int i = 0; i < heaps.Length; i++)
        {
            var near = all.Where(b => (new Vector2(b.rock.x, b.rock.z) - heaps[i]).magnitude < 5).ToList();
            if (near.Count == 0) { Debug.Log($"TRIED nothing: no stand at heap {heaps[i]}"); continue; }
            var (stand, target, rock) = near[0];
            Try("쏘가리", stand, target, 0.2f);
            if (i > 1) continue;
            var cam = Camera.main;
            player.transform.position = stand;
            cam.transform.rotation = Quaternion.LookRotation(new Vector3(heaps[i].x, 0, heaps[i].y) - cam.transform.position);
            Picture(cam, $"heap-{i}");
        }
        Smelt();
        Stone();
        Debug.Log("SPECIES TRIED");
    }

    /// Three landed there, or four minutes.
    static void Try(string kind, Vector3 stand, Vector3 target, float hold)
    {
        const float dt = 1 / 60f;
        float time = 0;
        int casts = 0, dry = 0, landed = 0, lost = 0;
        string throws = "";
        angler.only = kind;
        (angler.Hold, angler.Reel) = (false, false);
        player.transform.position = stand;
        Camera.main.transform.localRotation = Quaternion.identity;
        player.transform.rotation = Quaternion.LookRotation(new Vector3(target.x - stand.x, 0, target.z - stand.z));
        void Step(float seconds) { for (float t = 0; t < seconds; t += dt, time += dt) angler.Tick(dt); }
        Step(1);
        var before = Angler.Catches.Count;
        float lies = 0, taking = 0;
        var said = new List<string>();
        while (time < 240 && landed < 3)
        {
            var sim = angler.Sim;
            if (sim.Fish == FishState.None && sim.LineLength < 1.2f)
            {
                angler.Reel = true; Step(dt * 2); angler.Reel = false; Step(0.6f);
                angler.Hold = true; Step(hold); angler.Hold = false; Step(2.5f);
                var f = angler.Sim.FloatPosition;
                casts++; lies = 0;
                float off = new Vector2(f.x - stand.x, f.z - stand.z).magnitude, deep = -1;
                if (kind == "열목어") deep = global::Brook.InPool(f) ? global::Brook.Floor - Ground(f) : -1; else if (kind == "산천어") deep = global::Brook.Level(f) - Ground(f); else deep = -Ground(f);
                if (!(deep > 0)) dry++;
                if (casts <= 3) throws += $" {off:0.0} m/{deep:0.00}";
                continue;
            }
            lies += dt;
            if (lies > 45 && sim.Fish is not (FishState.None or FishState.Hooked)) { Debug.Log($"STUCK {sim.Fish}: fish {sim.FishPosition}, hook {sim.HookPosition}, float {sim.FloatPosition}, hang {sim.Hang}, current {sim.Current}, line {sim.LineLength}"); lies = 21; angler.Reel = true; Step(3); }
            if (said.Count == 0 || said[^1] != angler.Note) said.Add(angler.Note);
            taking = sim.Fish == FishState.Taking ? taking + dt : 0;
            if (taking > 0.35f) { taking = 0; angler.Hold = true; Step(dt * 2); angler.Hold = false; }
            angler.Reel = sim.Fish == FishState.Hooked && sim.Tension < 7 || sim.Fish == FishState.None && lies > 20;
            if (sim.Fish == FishState.Hooked) lies = 0;
            if (sim.LineBroken) { lost++; Step(3); }
            if (sim.Fish == FishState.Landed) { landed++; Step(2); angler.Reel = false; angler.Hold = true; Step(dt * 2); angler.Hold = false; Step(1); }
            Step(dt);
        }
        Debug.Log($"TRIED {kind} from ({stand.x:0.0},{stand.y:0.0},{stand.z:0.0}) to ({target.x:0.0},{target.z:0.0}), {new Vector2(target.x - stand.x, target.z - stand.z).magnitude:0.0} m: {landed} landed in {time:0} s, {casts} casts ({dry} dry), {lost} broken, throws/depth{throws}; {string.Join(", ", Angler.Catches.Skip(before).Select(c => $"{c.kind} {c.kg:0.00} {c.where}"))}; said {string.Join(" / ", said.Take(14))}");
    }

    static void Smelt()
    {
        Wildlife.Hour = () => 7;
        var cam = Camera.main;
        life.water.decalRegionAnchor = cam.transform;
        var middle = new Vector3(Island.Centre.x, 0, Island.Centre.y);
        var at = Enumerable.Range(0, 4000).Select(i => middle + Quaternion.Euler(0, i * 37, 0) * Vector3.forward * (Island.Reach * 0.5f + i * 0.01f)).First(p => Ground(p) is < -3 and > -5);
        player.transform.position = at + (at - middle).normalized * 5;
        var shoal = life.Get<global::Smelt>();
        shoal.Settle(at);
        for (int i = 0; i < 480; i++) life.Tick(1 / 60f);
        var mid = shoal.fish.Aggregate(Vector3.zero, (a, f) => a + f.at) / shoal.fish.Count;
        Debug.Log($"SMELT {shoal.fish.Count} at {mid}, ground {Ground(mid):0.0}, spread {shoal.fish.Max(f => (f.at - mid).magnitude):0.0} m");
        foreach (var (name, away, high) in new[] { ("near", 2.5f, 1.25f), ("far", 6, 1.25f), ("rocks", 4, 2.6f) })
        {
            var sun = life.Sunward;
            cam.transform.position = new Vector3(mid.x, high, mid.z) + (name == "far" ? (mid - middle).normalized : new Vector3(sun.x, 0, sun.z).normalized) * away;
            cam.transform.rotation = Quaternion.LookRotation(new Vector3(mid.x, mid.y * 0.5f, mid.z) - cam.transform.position);
            Picture(cam, "smelt-" + name);
        }
    }

    /// The new fish on the hot stone: a smelt and a masu whole, a white and a red fillet.
    static void Stone()
    {
        StoneBuilder.Add(player, ground);
        var stone = player.GetComponent<HotStone>();
        stone.Begin(player.GetComponent<Camper>());
        stone.slab.SetPositionAndRotation(stone.laid.position, stone.laid.rotation);
        void Do(string what, params object[] with) => typeof(HotStone).GetMethod(what, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(stone, with);
        foreach (var (kind, kg, slot) in new[] { ("빙어", 0.02f, 0), ("산천어", 0.2f, 2), ("쏘가리", 0.17f, 4), ("무지개송어", 0.17f, 5) })
        {
            var piece = new Platter.Piece { food = Food.Fish, kind = kind, kg = kg, slot = slot, whole = slot < 4 };
            var shown = typeof(HotStone).GetMethod("See", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(stone, new object[] { piece });
            Do("Rest", shown, 0);
            Do("Paint", shown);
        }
        var cam = Camera.main;
        cam.transform.position = stone.laid.position + stone.laid.rotation * new Vector3(0, 0.5f, -0.42f);
        cam.transform.LookAt(stone.laid.position);
        cam.fieldOfView = 50;
        Picture(cam, "stone");
    }

    static RenderTexture rt;

    static void Picture(Camera cam, string name)
    {
        Directory.CreateDirectory("Logs/species");
        if (!rt) rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = rt;
        BodyCheck.Render(cam, 24);
        RenderTexture.active = rt;
        var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        File.WriteAllBytes($"Logs/species/{name}.jpg", image.EncodeToJPG(92));
        Object.DestroyImmediate(image);
        RenderTexture.active = null;
        cam.targetTexture = null;
    }
}
