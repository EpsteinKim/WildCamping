using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;

/// World and player in one go for Tools/check_species.sh: Tools/unity.sh SpeciesCheck.Build "PLAYER BUILT"
/// Without play mode, on the saved lake, which is not saved again: Brook and Boulders ("SPECIES TRIED") fish where the two difficult kinds live, Smelt ("SMELT SEEN") takes pictures from the boat's height.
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
        BodyBuilder.Add(player, ground);
        WildlifeBuilder.Add(player, ground);
        life = Object.FindAnyObjectByType<Wildlife>();
        life.Begin();
        angler = player.GetComponent<Angler>();
        angler.bot = true;
        typeof(Angler).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(angler, null);
    }

    public static void Brook()
    {
        Open();
        var stands = CampLifePlay.BrookStands(Ground);
        Debug.Log($"BROOK {stands.Count} places");
        // A few well apart from each other along the brook.
        var chosen = new List<(Vector3 stand, Vector3 target)>();
        foreach (var s in stands) if (chosen.Count < 6 && chosen.All(c => (c.target - s.target).magnitude > 15)) chosen.Add(s);
        Random.InitState(3);
        foreach (var (stand, target) in chosen) Try("산천어", stand, target, 0.05f);
        Debug.Log("SPECIES TRIED");
    }

    public static void Boulders()
    {
        Open();
        var all = CampLifePlay.Boulders(life.Woods, ground.terrainData.treeInstanceCount, Ground, player.transform.position);
        Debug.Log($"BOULDERS {all.Count}, nearest {string.Join(" ", all.Take(12).Select(b => $"({b.rock.x:0},{b.rock.z:0}) {Vector3.Distance(b.rock, player.transform.position):0} m"))}");
        Random.InitState(3);
        foreach (var (stand, target, _) in all.Take(4)) Try("쏘가리", stand, target, Mathf.Clamp(Vector3.Distance(stand, target) * 0.045f - 0.2f, 0.14f, 1.1f));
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
        while (time < 240 && landed < 3)
        {
            var sim = angler.Sim;
            if (sim.Fish == FishState.None && sim.LineLength < 1.2f)
            {
                angler.Reel = false; Step(0.6f);
                angler.Hold = true; Step(hold); angler.Hold = false; Step(2.5f);
                var f = angler.Sim.FloatPosition;
                casts++; lies = 0;
                float off = new Vector2(f.x - stand.x, f.z - stand.z).magnitude, deep = -1;
                if (kind == "산천어") deep = global::Brook.Level(f) - Ground(f); else deep = -Ground(f);
                if (!(deep > 0)) dry++;
                if (casts <= 3) throws += $" {off:0.0} m/{deep:0.00}";
                continue;
            }
            lies += dt;
            taking = sim.Fish == FishState.Taking ? taking + dt : 0;
            if (taking > 0.35f) { taking = 0; angler.Hold = true; Step(dt * 2); angler.Hold = false; }
            angler.Reel = sim.Fish == FishState.Hooked && sim.Tension < 7 || sim.Fish == FishState.None && lies > 20;
            if (sim.Fish == FishState.Hooked) lies = 0;
            if (sim.LineBroken) { lost++; Step(3); }
            if (sim.Fish == FishState.Landed) { landed++; Step(2); angler.Reel = false; angler.Hold = true; Step(dt * 2); angler.Hold = false; Step(1); }
            Step(dt);
        }
        Debug.Log($"TRIED {kind} from ({stand.x:0.0},{stand.y:0.0},{stand.z:0.0}) to ({target.x:0.0},{target.z:0.0}), {new Vector2(target.x - stand.x, target.z - stand.z).magnitude:0.0} m: {landed} landed in {time:0} s, {casts} casts ({dry} dry), {lost} broken, throws/depth{throws}; {string.Join(", ", Angler.Catches.Skip(before).Select(c => $"{c.kind} {c.kg:0.00} {c.where}"))}; last words \"{angler.Note}\"");
    }

    public static void Smelt()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        player = GameObject.Find("Player");
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        WildlifeBuilder.Add(player, ground);
        life = Object.FindAnyObjectByType<Wildlife>();
        life.Begin();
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
        Directory.CreateDirectory("Logs/species");
        var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = rt;
        foreach (var (name, away, high) in new[] { ("near", 2.5f, 1.25f), ("far", 6, 1.25f), ("rocks", 4, 2.6f) })
        {
            cam.transform.position = new Vector3(mid.x, high, mid.z) + (mid - middle).normalized * away;
            cam.transform.rotation = Quaternion.LookRotation(new Vector3(mid.x, mid.y * 0.5f, mid.z) - cam.transform.position);
            cam.fieldOfView = 60;
            BodyCheck.Render(cam, 30);
            RenderTexture.active = rt;
            var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            File.WriteAllBytes($"Logs/species/smelt-{name}.jpg", image.EncodeToJPG(92));
        }
        Debug.Log("SMELT SEEN");
    }
}
