using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

/// Puts the animals into the saved lake and renders them to Logs/wildlife, close and frame by frame. The scene is not saved.
public static class WildlifeCheck
{
    static Wildlife w;
    static Camera cam;
    static GameObject player;
    static RenderTexture rt;
    static Texture2D image;
    static Vector3 home;

    static void Open(int wide = 1600, int high = 900, bool still = false)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        player = GameObject.Find("Player");
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        foreach (var old in Object.FindObjectsByType<Wildlife>()) Object.DestroyImmediate(old.gameObject); // the saved scene has one too, and which of the two was then looked at was chance
        WildlifeBuilder.Add(player, ground);
        w = Object.FindAnyObjectByType<Wildlife>();
        Object.DestroyImmediate(player.GetComponent<Angler>());
        cam = Camera.main;
        home = player.transform.position;
        w.water.decalRegionAnchor = cam.transform; // only play mode follows the camera by itself
        w.Begin();
        Directory.CreateDirectory("Logs/wildlife");
        rt = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        image = new Texture2D(wide, high, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        if (still) { var v = cam.GetComponent<HDAdditionalCameraData>(); v.antialiasing = HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing; v.allowDynamicResolution = false; }
        Physics.SyncTransforms();
    }

    static void Shot(string name, int frames)
    {
        // Outside play mode skins are not moved between renders, so draw still copies of them.
        var copies = new System.Collections.Generic.List<GameObject>();
        foreach (var rig in Object.FindObjectsByType<Rig>())
        {
            float away = Vector3.Distance(rig.transform.position, cam.transform.position);
            var skins = rig.GetComponentsInChildren<SkinnedMeshRenderer>();
            var group = rig.GetComponent<LODGroup>();
            float tall = group.size * rig.transform.localScale.x / (2 * away * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2)) * QualitySettings.lodBias;
            int level = 0; var lods = group.GetLODs();
            while (level < lods.Length - 1 && tall < lods[level].screenRelativeTransitionHeight) level++;
            foreach (var skin in skins)
            {
                skin.enabled = false;
                if (skin.name[^1] - '0' != level) continue;
                var mesh = new Mesh(); skin.BakeMesh(mesh, true);
                var go = new GameObject("Copy", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(skin.transform, false);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                go.GetComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
                go.GetComponent<MeshRenderer>().shadowCastingMode = skin.shadowCastingMode;
                copies.Add(go);
            }
            group.enabled = false;
        }
        for (int i = 0; i < frames; i++) cam.Render();
        foreach (var c in copies) { Object.DestroyImmediate(c.GetComponent<MeshFilter>().sharedMesh); Object.DestroyImmediate(c); }
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        File.WriteAllBytes("Logs/wildlife/" + name + ".jpg", image.EncodeToJPG(92));
    }

    static void Run(float seconds, System.Action each = null) { for (float t = 0; t < seconds; t += 1 / 60f) { w.Tick(1 / 60f); each?.Invoke(); } }

    static void Look(Vector3 from, Vector3 at, float fov = 65)
    {
        cam.transform.position = from;
        cam.transform.rotation = Quaternion.LookRotation(at - from);
        cam.fieldOfView = fov;
    }

    static Vector3 Lit(Transform of) { var q = Quaternion.Euler(0, of.eulerAngles.y, 0) * Vector3.right; return Vector3.Dot(q, w.Sunward) > 0 ? q : -q; }

    static void Spawn() => Object.FindAnyObjectByType<Trees>().Spawn();

    /// The herd grazing, watching, and one stride of the run.
    public static void Deer()
    {
        Open(1280, 720, true);
        var herd = w.Get<Herd>();
        var spot = home + new Vector3(34, 0, 16);
        herd.Settle(w.OnGround(spot));
        Run(6);
        var d = herd.deer[0];
        Vector3 P(Deer x) => x.Place + Vector3.up * 0.7f;
        Look(home + Vector3.up * 1.65f, P(d), 40); Spawn();
        for (int i = 0; i < 600 && herd.deer.Count(x => x.Speed < 0.05f) < 3; i++) w.Tick(1 / 60f);
        Run(2);
        var eats = typeof(Deer).GetField("down", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        for (int i = 0; i < 1200 && !herd.deer.Any(x => (float)eats.GetValue(x) > 0.99f && x.Speed < 0.05f); i++) w.Tick(1 / 60f);
        var eater = herd.deer.FirstOrDefault(x => (float)eats.GetValue(x) > 0.99f) ?? d; Run(0.8f);
        Look(P(eater) + Lit(eater.Body.transform) * 3.4f + Vector3.up * 0.4f, P(eater) + Vector3.down * 0.2f, 45);
        Shot("deer-1-graze", 30);
        foreach (var x in herd.deer) x.Fear = 0.5f;
        Run(1.2f);
        Look(P(d) + (home - P(d)).normalized * 3 + Vector3.up * 0.8f, P(d) + Vector3.up * 0.2f, 45); Shot("deer-2-watch", 14);
        d = herd.deer[1];
        // Away from the other two, or it stops behind them at once.
        foreach (var x in herd.deer) x.Fear = 0;
        var off = P(d) - (P(herd.deer[0]) + P(herd.deer[2])) / 2;
        foreach (var (field, value) in new[] { ("want", 1.2f), ("wait", 9f), ("heading", Mathf.Atan2(off.x, off.z) * Mathf.Rad2Deg) }) typeof(Deer).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(d, value);
        foreach (var mate in herd.deer) if (mate != d) typeof(Deer).GetField("place", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(mate, w.OnGround(mate.Place - off.normalized * 8)); // it stops behind a mate, and the strip showed it turning on the spot
        Run(3);
        for (int i = 0; i < 8; i++) { Run(0.95f / 8); if (d.Speed < 0.5f) Debug.LogWarning("the deer does not walk"); var q = Lit(d.Body.transform); Look(P(d) + q * 4, P(d) + Vector3.down * 0.15f, 32); Shot($"walk-{i:00}", 4); }
        d.Fear = 1.5f; Run(1.8f);
        float stride = 0.46f;
        for (int i = 0; i < 12; i++)
        {
            Run(stride / 12);
            var side = Lit(d.Body.transform);
            Look(P(d) + side * 4.5f, P(d) + Vector3.down * 0.1f, 32); Shot($"run-{i:00}", 4);
        }
        Debug.Log("WILDLIFE SHOT speed " + d.Speed);
    }

    /// A songbird sitting and leaving, the hare still and running, frame by frame.
    public static void Small()
    {
        Open(1280, 720, true);
        var birds = w.Get<Songbirds>();
        var rocks = new System.Collections.Generic.List<int>();
        w.Woods.Near(home, 60, rocks);
        int rock = rocks.Where(i => !w.Woods.IsTree(i) && w.Woods[i].prototypeIndex > 4 && w.Woods.At(i).y > 0.5f).OrderBy(i => Vector3.Distance(w.Woods.At(i), home)).First();
        int tree = rocks.Where(i => w.Woods.IsTree(i)).OrderBy(i => Vector3.Distance(w.Woods.At(i), home)).First();
        var o = birds.Add(w.Woods.Spot(rock, w.perches[w.Woods[rock].prototypeIndex].at[3]));
        var t = birds.Add(w.Woods.Spot(tree, w.perches[w.Woods[tree].prototypeIndex].at.OrderBy(p => p.y).First()));
        o.wait = t.wait = 99; player.transform.position += new Vector3(-12, 0, 0);
        Look(home + Vector3.up * 1.65f, o.bird.Place); Spawn();
        Run(1);
        var at = o.bird.Place;
        Look(at + w.Sunward * 0.5f + new Vector3(0.1f, -0.02f, 0.32f), at + Vector3.up * 0.06f, 30); Shot("song-1-rock", 30);
        at = t.bird.Place; Look(at + Vector3.ProjectOnPlane(w.Sunward, Vector3.up) * 1.6f + Vector3.down * 0.1f, at + Vector3.up * 0.03f, 35); Shot("song-2-tree", 12);
        birds.Go(o, true);
        for (int i = 0; i < 8; i++) { Run(1 / 60f); if (i == 4) Run(0.15f); at = o.bird.Place; Look(at + Lit(o.bird.Body.transform) * 0.9f + Vector3.up * 0.12f, at + Vector3.up * 0.03f, 32); Shot($"song-fly-{i:00}", 4); }
        Debug.Log("WILDLIFE SHOT birds");
    }

    static Hare Alone()
    {
        Open(1280, 720, true);
        var hare = w.Get<Hare>();
        player.transform.position = home + Vector3.left * 8;
        hare.Settle(w.OnGround(home + new Vector3(12, 0, 9)));
        return hare;
    }

    /// The hare alone: feeding, reared up, sitting, and from nine metres.
    public static void OneHare()
    {
        var hare = Alone();
        void Does(float up) { foreach (var (field, value) in new[] { ("upTo", up), ("dash", 9f) }) typeof(Hare).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(hare, value); Run(1.5f); }
        var at = hare.at;
        foreach (var (name, up) in new[] { ("hare-1-feed", 0f), ("hare-1-rear", 1f), ("hare-1-sit", 0.5f) }) { Does(up); at = hare.at; Look(at + Lit(hare.body.transform) * 1.5f + Vector3.up * 0.5f, at + Vector3.up * 0.17f, 35); Shot(name, 12); }
        Look(at + Lit(hare.body.transform) * 9 + Vector3.up * 1.65f, at + Vector3.up * 0.17f, 20); Shot("hare-2-nine-metres", 8);
        Debug.Log("WILDLIFE SHOT hare");
    }

    /// One bound at full speed.
    public static void HareBound()
    {
        var hare = Alone(); Vector3 at;
        Run(1.5f); hare.fear = 1.3f; player.transform.position = hare.at + Vector3.left * 6; Run(0.8f);
        for (int i = 0; i < 8; i++) { Run(0.2f / 8); at = hare.at; Look(at + Lit(hare.body.transform) * 1.9f + Vector3.up * 0.4f, at + Vector3.up * 0.17f, 35); Shot($"hare-run-{i:00}", 4); }
        Debug.Log("WILDLIFE SHOT hare speed " + hare.speed);
    }

    /// The pair on the lake: swimming, diving, running off.
    public static void Lake()
    {
        Open(1280, 720, true);
        var loons = w.Get<Loons>();
        var spot = home; while (w.GroundAt(spot) > -3.5f) spot.x -= 1; spot.x -= 4;
        loons.Settle(spot);
        Look(home + Vector3.up * 1.65f, spot); Spawn();
        for (int i = 0; i < 40; i++) cam.Render();
        var o = loons.pair[0]; foreach (var x in loons.pair) x.dive = 99;
        Run(4);
        Vector3 Side(float m, float up) => o.bird.Place + Lit(o.bird.Body.transform) * m + Vector3.up * up;
        Look(Side(2.2f, 0.55f), o.bird.Place + Vector3.up * 0.1f, 40); Shot("loon-1-swim", 20);
        Look(new Vector3(home.x - 4, 1.7f, home.z), o.bird.Place, 40); Shot("loon-2-far", 14);
        o.dive = 0;
        for (int i = 0; i < 4; i++) { Run(0.45f); var p = o.bird.Place; p.y = 0; Look(p + Lit(o.bird.Body.transform) * 2.6f + Vector3.up * 0.6f, p, 40); Shot($"loon-dive-{i}", 5); }
        o = loons.pair[1]; loons.Startle(o.bird.Place, 5); Run(1.2f);
        for (int i = 0; i < 8; i++) { Run(i < 5 ? 0.045f : 0.8f); Look(Side(3.6f, 0.5f), o.bird.Place + Vector3.up * 0.15f, 40); Shot($"loon-go-{i}", 5); }
        Debug.Log("WILDLIFE SHOT " + o.mode + " " + o.speed);
    }

    /// Crows, the buzzard, rings, minnows.
    public static void Wide()
    {
        Open(1280, 720, true);
        var flock = w.Get<Flock>(); var raptor = w.Get<Raptor>();
        Look(home + Vector3.up * 1.65f, home + new Vector3(-50, 12, 0)); Spawn();
        flock.Come(200, 60); Run(5);
        var b = flock.birds[0].Place;
        Look(home + Vector3.up * 1.65f, flock.birds[flock.birds.Count / 2].Place, 50); Shot("crow-1-flock", 30);
        for (int i = 0; i < 4; i++) { Run(0.07f); b = flock.birds[1].Place; Look(b + Lit(flock.birds[1].Body.transform) * 3 + Vector3.down * 0.9f, b, 30); Shot($"crow-fly-{i}", 4); }
        for (int i = 0; i < 200 && raptor.bird == null; i++) Run(0.1f);
        Run(6); b = raptor.bird.Place;
        Look(b + new Vector3(-5, -5, 2), b, 22); Shot("raptor-1-close", 8);
        Look(home + Vector3.up * 1.65f, b, 25); Shot("raptor-2-usual", 8);
        Debug.Log("WILDLIFE SHOT raptor at " + b + " ground " + w.GroundAt(b));
    }

    public static void Shallows()
    {
        Open(1280, 720, true);
        var shoal = w.Get<Shoal>(); var rings = w.Get<Rings>();
        var edge = home; while (w.GroundAt(edge) > -0.62f) edge.x -= 0.25f;
        Look(home + Vector3.up * 1.65f, edge); Spawn();
        for (int i = 0; i < 40; i++) cam.Render();
        shoal.Settle(edge + Vector3.back * 1.5f); Run(5); cam.Render();
        var c = shoal.fish.Aggregate(Vector3.zero, (a, f) => a + f.at) / shoal.fish.Count;
        Look(new Vector3(c.x + 1.6f, 1.5f, c.z + 0.3f), c, 45); Shot("fish-1-shoal", 12);
        Look(new Vector3(c.x + 0.25f, 0.45f, c.z + 0.3f), c, 40); Shot("fish-2-close", 8);
        shoal.Startle(c + Vector3.right * 0.4f, 3);
        for (int i = 0; i < 3; i++) { Run(0.12f); Look(new Vector3(c.x + 1.6f, 1.5f, c.z + 0.3f), c, 45); Shot($"fish-bolt-{i}", 4); }
        var far = new Vector3(edge.x - 7, 0, edge.z);
        for (int i = 0; i < 4; i++) { if (i == 0) rings.Drop(far, 2.4f, 1); Run(i == 0 ? 0.25f : 0.6f); Look(new Vector3(edge.x + 3, 1.9f, edge.z + 2), far, 50); Shot($"ring-{i}", 6); }
        Debug.Log("WILDLIFE SHOT");
    }

    /// The two kinds of little fish from where one stands and close, and one of them as its flank flashes: four pictures.
    public static void Little()
    {
        Open(1600, 900, true);
        var edge = home; while (w.GroundAt(edge) > -0.62f) edge.x -= 0.25f;
        Look(home + Vector3.up * 1.65f, edge); Spawn();
        Object.FindAnyObjectByType<Day>().Show(36); Wildlife.Hour = () => 12; Save.Clock = () => 36;
        for (int i = 0; i < 40; i++) cam.Render();
        foreach (var (shoal, name) in new[] { (w.Get<Shoal>(), "minnow"), ((Shoal)w.Get<Smelt>(), "smelt") })
        {
            shoal.Settle(edge + Vector3.back * 1.5f); Run(4);
            Vector3 Middle() => shoal.fish.Aggregate(Vector3.zero, (a, f) => a + f.at) / shoal.fish.Count;
            // How far the water hides them is reckoned from where the eye is: it needs a moment there.
            for (int i = 0; i < 6; i++) { var c = Middle(); Look(new Vector3(c.x + 1.6f, 1.5f, c.z + 0.3f), c, 45); Run(0.3f); }
            Shot("little-" + name + "-1-eye", 12);
            Shoal.Fish flat = null;
            for (int i = 0; i < 1800 && flat == null; i++) { var c = Middle(); Look(c + new Vector3(0.4f, 0.9f, 0.2f), c, 40); Run(1 / 60f); flat = shoal.fish.FirstOrDefault(f => Mathf.Abs(Mathf.DeltaAngle(0, f.body.transform.eulerAngles.z)) > 55); }
            if (flat == null) { Debug.Log("WILDLIFE no flank turned in 30 s"); flat = shoal.fish[0]; }
            Look(flat.at + new Vector3(0.25f, 0.55f, 0.1f), flat.at, 40); Shot("little-" + name + "-2-flash", 8);
            Debug.Log($"WILDLIFE little {name}: {shoal.fish.Count} fish, tris {string.Join("/", flat.body.GetComponentsInChildren<SkinnedMeshRenderer>().Select(r => r.sharedMesh.triangles.Length / 3))}, materials {flat.body.GetComponentsInChildren<SkinnedMeshRenderer>().SelectMany(r => r.sharedMaterials).Distinct().Count()}");
        }
        Debug.Log("WILDLIFE SHOT");
    }

    /// Every kind at once: how long one tick takes, and that nothing breaks over some minutes with a walker about.
    public static void Cost()
    {
        Open(320, 180, true);
        Spawn();
        var heard = new System.Collections.Generic.Dictionary<WildSound, int>();
        Wildlife.Heard += (what, where, loud) => { heard.TryGetValue(what, out int n); heard[what] = n + 1; };
        w.Get<Herd>().Settle(w.OnGround(home + new Vector3(60, 0, 20)));
        var edge = home; while (w.GroundAt(edge) > -3.5f) edge.x -= 1;
        w.Get<Loons>().Settle(edge + Vector3.left * 30); w.Get<Flock>().Come(30, 200);
        edge = home; while (w.GroundAt(edge) > -0.6f) edge.x -= 0.25f;
        w.Get<Shoal>().Settle(edge);
        w.Get<Hare>().Settle(w.OnGround(home + new Vector3(30, 0, -14)));
        Run(6);
        var watch = new System.Diagnostics.Stopwatch();
        double worst = 0, sum = 0; const int ticks = 900;
        for (int i = 0; i < ticks; i++) { watch.Restart(); w.Tick(1 / 60f); double ms = watch.Elapsed.TotalMilliseconds; sum += ms; worst = System.Math.Max(worst, ms); }
        Debug.Log($"COST mean {sum / ticks:0.000} ms worst {worst:0.00} ms, rigs {Object.FindObjectsByType<Rig>().Length}");
        // A stroll along the shore and into the wood, at 60 and at 20 steps a second, through the hours.
        float[] low = { 9, 9, 9, 9 }, high = { -9, -9, -9, -9 };
        var slides = new System.Collections.Generic.List<float>(); int held = 0; var bad = new System.Collections.Generic.List<string>();
        foreach (float dt in new[] { 1 / 60f, 1 / 20f })
            for (float t = 0; t < 240; t += dt)
            {
                float hour = 5 + t / 240 * 19; Wildlife.Hour = () => hour % 24;
                var p = home + Quaternion.Euler(0, t * 1.5f, 0) * new Vector3(0, 0, 70 * Mathf.Sin(t * 0.06f));
                if (w.GroundAt(p) > -0.5f) player.transform.position = w.OnGround(p);
                cam.transform.rotation = Quaternion.Euler(0, t * 9, 0);
                var before = w.Get<Herd>().deer.SelectMany(d => d.Holds()).ToArray();
                w.Tick(dt);
                var after = w.Get<Herd>().deer.SelectMany(d => d.Holds()).ToArray();
                if (before.Length == after.Length) for (int i = 0; i < after.Length; i++) if (before[i].down && after[i].down && after[i].age > 0 && !w.Get<Herd>().deer[i / 4].Leaving(i % 4)) { held++; float slid = Vector3.Distance(before[i].at, after[i].at); slides.Add(slid); if (slid > 0.01f && bad.Count < 12) bad.Add($"foot {i} {slid * 1000:0} mm at {w.Get<Herd>().deer[i / 4].Speed:0.0} m/s age {after[i].age:0.00} dt {dt:0.000}"); }
                foreach (var d in w.Get<Herd>().deer) if (d.Speed > 8) { int k = 0; foreach (var h in d.Holds()) { var rel = d.Body.transform.InverseTransformPoint(h.at).z; low[k] = Mathf.Min(low[k], rel); high[k] = Mathf.Max(high[k], rel); k++; } }
                foreach (var rig in Object.FindObjectsByType<Rig>()) if (!float.IsFinite(rig.transform.position.x + rig.bones[^1].position.y)) throw new System.Exception("lost " + rig.name);
            }
        Debug.Log("COST running hooves swing from " + string.Join(" ", low.Select((l, i) => $"{l:0.00}..{high[i]:0.00}")));
        Debug.Log($"COST planted hooves {held}, slide mm median {slides.OrderBy(x => x).ElementAt(slides.Count / 2) * 1000:0.0}, 99% {slides.OrderBy(x => x).ElementAt(slides.Count * 99 / 100) * 1000:0.0}, over 1 cm {slides.Count(x => x > 0.01f)}: {string.Join("; ", bad)} | heard {string.Join(", ", heard.Select(h => h.Key + " " + h.Value))}");
        Debug.Log("WILDLIFE SHOT");
    }

    /// Midges in the low sun, the damselfly by day, moths at the lantern by night.
    public static void Insects()
    {
        Open(1280, 720, true);
        Look(home + Vector3.up * 1.65f, home + Vector3.left * 10); Spawn();
        for (int i = 0; i < 30; i++) cam.Render();
        var midges = w.Get<Midges>();
        // Outside play mode everything drawn by code stays queued, so look away until the one frame that counts.
        cam.transform.rotation = Quaternion.Euler(-89, 0, 0); Run(3);
        var spot = ((Vector3[])typeof(Midges).GetField("middle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(midges))[0];
        Look(spot + Vector3.ProjectOnPlane(-w.Sunward, Vector3.up).normalized * 4 + Vector3.down * 0.15f, spot, 50);
        w.Tick(1 / 60f); Shot("midge-1", 6); cam.transform.rotation = Quaternion.Euler(-89, 0, 0);
        Wildlife.Hour = () => 13;
        var fly = w.Get<Damselfly>();
        fly.Settle(w.OnGround(home + Vector3.left * 25)); Run(2);
        for (int i = 0; i < 4; i++) { Run(1 / 60f); var p = fly.fly.transform.position; Look(p + Lit(fly.fly.transform) * 0.22f + Vector3.up * 0.07f, p, 30); Shot($"damsel-{i}", i == 0 ? 12 : 4); }
        Wildlife.Hour = () => 23;
        var lamp = w.lamps[0]; lamp.enabled = true; foreach (Transform c in lamp.transform) c.gameObject.SetActive(true);
        var sun = Object.FindObjectsByType<Light>().First(l => l.type == LightType.Directional); sun.intensity = 0.4f;
        player.transform.position = lamp.transform.position + new Vector3(-2, 0, 0);
        Run(30);
        Look(lamp.transform.position + new Vector3(-0.9f, 0.25f, -0.5f), lamp.transform.position + Vector3.up * 0.05f, 45);
        for (int i = 0; i < 3; i++) { Run(0.15f); Shot($"moth-{i}", i == 0 ? 60 : 6); }
        Debug.Log("WILDLIFE SHOT");
    }
}
