using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// The far trees beside the near ones, without play mode: Logs/trees/NN. `mesh` draws the same trees with the third model instead of the card, which is what the card has to look like.
/// Tools/unity.sh TreeCheck.Cause "TREES SEEN"
public static class TreeCheck
{
    static Camera cam;
    static Trees trees;
    static GameObject[] looks;
    static Terrain ground;
    static string folder;
    static RenderTexture rt;

    /// What makes the cards pale and striped: one thing changed at a time.
    public static void Cause()
    {
        Open();
        Stand("brook", 17);
        Shot("brook-17-asis");
        Trees_(l => l[3].renderers[0].shadowCastingMode = ShadowCastingMode.Off);
        Shot("brook-17-no-card-shadow");
        Trees_(l => l[3].renderers[0].sharedMaterial = Dull(l[3].renderers[0].sharedMaterial));
        Shot("brook-17-no-shine");
        Trees_(Third);
        Shot("brook-17-mesh");
        Debug.Log("TREES SEEN " + Path.GetFullPath(folder));
    }

    /// The shadow maps as the running game cuts them; the scene alone has four.
    static HDShadowSettings Maps()
    {
        var maps = new GameObject("Shadow distance").AddComponent<Volume>();
        (maps.priority, maps.profile) = (10, ScriptableObject.CreateInstance<VolumeProfile>());
        var cut = maps.profile.Add<HDShadowSettings>();
        cut.maxShadowDistance.Override(900);
        cut.cascadeShadowSplitCount.Override(Settings.Cascades);
        cut.cascadeShadowSplit0.Override(18f / 900);
        return cut;
    }

    /// TackleCheck's strips of hands and rod with those maps, which the scene it opens does not have. Tools/unity.sh TreeCheck.RodNoon "TACKLE SEEN"
    public static void RodNoon() { EditorSceneManager.sceneOpened += (_, _) => Maps(); TackleCheck.RodLureEyeNoon(); }
    public static void RodDusk() { EditorSceneManager.sceneOpened += (_, _) => Maps(); TackleCheck.RodLureEyeDusk(); }

    /// Lines for eyes.txt, every 25 m along the paths from the camp where they run among trees: how many stand within 15 m comes first.
    static System.Collections.Generic.IEnumerable<string> Along(TerrainData land)
    {
        var firs = land.treeInstances.Select(t => new Vector2(t.position.x * land.size.x, t.position.z * land.size.z)).ToArray();
        foreach (var (name, line) in LandCheck.Paths())
        {
            float gone = 0, next = 0;
            for (int i = 1; i < line.Count - 6; i++)
            {
                gone += (line[i] - line[i - 1]).magnitude;
                if (gone < next) continue;
                next = gone + 25;
                int near = firs.Count(f => (f - line[i]).sqrMagnitude < 225);
                var on = line[i + 6] - line[i];
                if (near > 5) yield return System.FormattableString.Invariant($"{near} {name.Replace(' ', '-')}{gone:0} 12 {line[i].x:0.0} {line[i].y:0.0} 1.65 {Mathf.Atan2(on.x, on.y) * Mathf.Rad2Deg:0} 4 65");
            }
        }
    }

    /// The trees' prefabs, if a model or Forest.cs is newer: no built world needed.
    static void Remake()
    {
        foreach (var name in new[] { "fir_a", "fir_b", "fir_c", "alder_a", "alder_b", "alder_c" })
            if (new[] { $"Assets/Art/Trees/{name}.fbx", "Assets/Editor/Forest.cs" }.Any(f => File.GetLastWriteTime(f) > File.GetLastWriteTime($"Assets/World/{name}_look.prefab"))) Forest.Tree(name);
        Forest.BentBark();
        UnityEditor.AssetDatabase.SaveAssets();
    }

    /// What a player sees of trees, grass and shore: Logs/trees/eyes.txt, five lines a run at most: name, hour, x, z, height above the ground, yaw, pitch (down is positive), lens.
    /// "name hour alder 40 5" looks from 5 m on the camp's side at the 40th of the light trees along the brook. "name hour fire 60 2" stands 2 m behind the lit campfire and looks past it at 60 degrees. Night before day, and reeds first: the picture before leaves traces. A line "+ alder_a x z size" stands a tree there. Trees whose model is newer than their prefab are made anew. The scene is not saved.
    public static void Eyes()
    {
        Remake();
        Open();
        foreach (var s in Object.FindObjectsByType<Shallows>(FindObjectsSortMode.None)) { s.plants = ShallowsBuilder.Plants(); s.Sow(); }
        var lines = File.ReadAllLines("Logs/trees/eyes.txt").Where(l => l.Trim() != "").ToArray();
        foreach (var w in lines.Where(l => l[0] == '+').Select(l => l.Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries)))
        {
            float x = float.Parse(w[2], System.Globalization.CultureInfo.InvariantCulture), z = float.Parse(w[3], System.Globalization.CultureInfo.InvariantCulture);
            if (w[1] == "seedling") // a young spruce of the floor, x and z metres from the campfire, or a place on the map
            {
                var by = new Vector3(x, 0, z) + (x < 100 ? Object.FindAnyObjectByType<Campfire>().transform.position : Vector3.zero);
                by.y = ground.SampleHeight(by) + Landscape.Bottom;
                if (Physics.Raycast(by + Vector3.up * 3, Vector3.down, out var floor, 6)) by.y = floor.point.y; // the camp lies on ground of its own
                var young = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Cover/seedling_0.fbx"), by, Quaternion.Euler(0, x * 57, 0));
                if (young.TryGetComponent<LODGroup>(out var levels)) Object.DestroyImmediate(levels); // it would choose a level that is off
                foreach (var r in young.GetComponentsInChildren<MeshRenderer>()) { r.enabled = r.name.EndsWith("0"); r.sharedMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/World/seedling.mat"); }
                young.transform.localScale *= float.Parse(w[4], System.Globalization.CultureInfo.InvariantCulture);
                Debug.Log($"EYES seedling at {by} on {floor.collider?.name}, fire at {Object.FindAnyObjectByType<Campfire>().transform.position}");
                continue;
            }
            var tree = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/World/{w[1]}_look.prefab"), new Vector3(x, ground.SampleHeight(new Vector3(x, 0, z)) + Landscape.Bottom, z), Quaternion.Euler(0, x * 57, 0));
            tree.transform.localScale = Vector3.one * float.Parse(w[4], System.Globalization.CultureInfo.InvariantCulture);
        }
        var line = Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.InstanceID).Where(l => l.name == "Alder").Select(l => l.transform).OrderBy(t => t.position.x).ThenBy(t => t.position.z).ToArray();
        Debug.Log($"ALDERS {line.Length}: {string.Join(" ", line.Select((t, i) => $"{i}({t.position.x:0},{t.position.z:0})"))}");
        var lantern = Object.FindAnyObjectByType<Lantern>();
        lantern.lantern.GetPositionAndRotation(out var place, out var turned);
        bool fine = lines.Contains("1440p"); // a line of its own: as large as the game is played
        cam.targetTexture = rt = new RenderTexture(fine ? 2560 : 1600, fine ? 1440 : 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        foreach (var water in Object.FindObjectsByType<WaterSurface>(FindObjectsSortMode.None)) if (water.geometryType == WaterGeometryType.Custom) water.gameObject.SetActive(false); // far ones, whose shape only a freshly built world has
        cam.transform.SetParent(null);
        const System.Reflection.BindingFlags hidden = (System.Reflection.BindingFlags)36;
        var cover = Object.FindAnyObjectByType<GroundCover>();
        typeof(GroundCover).GetMethod("Start", hidden).Invoke(cover, null);
        Forest.Plants().CopyTo(cover.plants, 0);
        MeadowBuilder.Flowers().CopyTo(cover.plants, GroundCover.Flowers);
        var shallows = Object.FindAnyObjectByType<Shallows>();
        shallows.Sow();
        var grow = typeof(GroundCover).GetMethod("LateUpdate", hidden);
        var cut = Maps();
        // Without the fall's place the ground takes the hill over the brook for a mountain's wall and draws it as bare rock (Ground.hlsl, `hill`).
        var stream = Object.FindAnyObjectByType<Stream>();
        void Fall(string name, object with) => typeof(Stream).GetMethod(name, hidden).Invoke(stream, with == null ? null : new[] { with });
        if (stream) { Fall("Start", null); Shader.SetGlobalVector("_Brook", new Vector4(0.85f, 100, 85, 0)); Fall("Draw", 50f); } // once for all pictures: what is drawn so stays until the editor's frame ends, and 26 times over the spray was a white ball
        bool failed = false;
        Application.logMessageReceived += (_, _, type) => failed |= type == LogType.Exception; // a picture that cannot be drawn fills the memory at each try
        if (lines.Contains("puddles")) RainBuilder.Settle(ground); // a line of its own: the puddles laid anew
        if (lines.Contains("ways")) File.WriteAllLines("Logs/trees/ways.txt", Along(ground.terrainData));
        foreach (var shot in lines.Where(l => l[0] != '+' && l != "puddles" && l != "ways" && l != "1440p").Take(5))
        {
            HDCamera.GetOrCreate(cam).Reset(); // or clouds of the hour before stay in blocks along the ridges, white in the dusk
            var w = shot.Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries);
            var n = w.Skip(1).Where(t => t != "alder" && t != "fire" && t != "lantern" && t != "cards" && !t.StartsWith("cut=")).Select(t => float.Parse(t, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var ends = (w.FirstOrDefault(t => t.StartsWith("cut="))?[4..] ?? "18,135,0").Split(',').Select(t => float.Parse(t, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            cut.cascadeShadowSplit0.Override(ends[0] / 900);
            cut.cascadeShadowSplit1.Override(ends[1] / 900);
            cut.cascadeShadowBorder0.Override(ends[2]);
            if (w[2] == "fire")
            {
                var fire = Object.FindAnyObjectByType<Campfire>();
                if (!fire.Sim.Lit) { Object.FindAnyObjectByType<Day>().Show(n[0]); fire.Begin(); fire.Light(); for (float t = 0; t < 60; t += 0.1f) fire.Tick(0.1f); } // it hands the sun to the cliff: lit before the hour was set, the cliff burnt white by night
                var from = fire.transform.position - Quaternion.Euler(0, n[1], 0) * Vector3.forward * n[2] + Vector3.up * 1.65f;
                cam.transform.SetPositionAndRotation(from, Quaternion.Euler(8, n[1], 0));
            }
            else if (n.Length == 3)
            {
                var to = line[(int)n[1]].position;
                var from = to + Vector3.ProjectOnPlane(new Vector3(1036, 0, 52) - to, Vector3.up).normalized * n[2];
                from.y = Mathf.Max(0, ground.SampleHeight(from) + Landscape.Bottom) + 1.65f;
                cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to + Vector3.up * 3 - from));
            }
            else cam.transform.SetPositionAndRotation(new Vector3(n[1], Mathf.Max(0, ground.SampleHeight(new Vector3(n[1], 0, n[2])) + Landscape.Bottom) + n[3], n[2]), Quaternion.Euler(n[5], n[4], 0));
            cam.fieldOfView = n.Length > 3 ? n[6] : 65;
            Object.FindAnyObjectByType<Day>().Show(n[0]);
            trees.Spawn();
            TellRain(cam);
            if (Object.FindAnyObjectByType<FoamLane>() is { } lane) { typeof(FoamLane).GetMethod("OnEnable", hidden).Invoke(lane, null); lane.Tick(100); } // as thick as the wind and as bright as the hour make it
            bool lit = w.Contains("lantern"); // carried in the hand, as in ShoreCheck.Night
            typeof(Lantern).GetField("carried", hidden).SetValue(lantern, lit);
            lantern.lantern.SetPositionAndRotation(place, turned);
            if (lit) lantern.lantern.SetPositionAndRotation(cam.transform.TransformPoint(new Vector3(-0.3f, -0.4f, 0.62f)), Quaternion.Euler(0, cam.transform.eulerAngles.y + 20, 0));
            if (lit) foreach (var r in lantern.lantern.GetComponentsInChildren<Renderer>()) r.enabled = true;
            typeof(Lantern).GetMethod("Light", hidden).Invoke(lantern, new object[] { lit });
            if (w.Contains("cards")) // dark grey (3 %, as bright as the needles; a brighter one burns out and loses its hue), grey (18 %) and white (90 %) on the floor before the eye: which red is the lamp's and which the floor's
                foreach (var (tone, side) in new[] { (0.03f, -0.32f), (0.18f, 0), (0.9f, 0.32f) })
                {
                    var card = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                    var spot = cam.transform.position + Quaternion.Euler(0, cam.transform.eulerAngles.y, 0) * new Vector3(side, 0, 1.7f);
                    spot.y = ground.SampleHeight(spot) + Landscape.Bottom + 0.05f;
                    (card.position, card.rotation, card.localScale) = (spot, Quaternion.Euler(0, cam.transform.eulerAngles.y, 0), new Vector3(0.28f, 0.01f, 0.28f));
                    var plain = card.GetComponent<Renderer>().material = new Material(Shader.Find("HDRP/Lit"));
                    plain.SetColor("_BaseColor", new Color(tone, tone, tone).gamma); plain.SetFloat("_Smoothness", 0);
                }
            if (stream) Fall("Light", true);
            MirrorBuilder.Keep(cam); // or at both edges of the picture the water mirrors bare sky instead of the mountains
            for (int i = 0; i < 26; i++)
            {
                if (i % 10 == 0) ((HDRenderPipeline)RenderPipelineManager.currentPipeline)?.RequestSkyEnvironmentUpdate();
                grow.Invoke(cover, null);
                shallows.Draw(cam);
                MirrorBuilder.Fresh();
                if (Weather.Now.Rain > 0) // it falls while the picture settles, as in the game
                {
                    Vector4 fall = Shader.GetGlobalVector("_RainFall");
                    Shader.SetGlobalVector("_RainMove", Shader.GetGlobalVector("_RainMove") + new Vector4(fall.x, fall.y, fall.z, 1) / 60);
                }
                if (w[0].EndsWith("strip") && i > 21) Shot(w[0] + i, 1); else cam.Render();
                if (failed) throw new System.Exception("not drawn: " + w[0]);
            }
            Shot(w[0], 1);
            Debug.Log($"EYES {w[0]} at {cam.transform.position} {cam.transform.eulerAngles} eye set for {Light(cam):0.0} EV, sky's light {Sky(Vector3.up)} from above, {Sky(Vector3.down)} from below");
            Debug.Log($"COVER {w[0]} {Grown(cover, cam.transform.position)}");
        }
        Debug.Log("TREES SEEN " + Path.GetFullPath(folder));
    }

    /// What GroundCover has grown round a place, in sight or behind: pieces and triangles, the wood's floor by itself.
    static string Grown(GroundCover cover, Vector3 from)
    {
        var cells = (System.Collections.IDictionary)typeof(GroundCover).GetField("cells", (System.Reflection.BindingFlags)36).GetValue(cover);
        var (pieces, faces) = (new int[cover.plants.Length], new long[cover.plants.Length]);
        foreach (var patch in cells.Values)
        {
            if (patch == null) continue;
            var at = (Matrix4x4[][])patch.GetType().GetField("at").GetValue(patch);
            for (int k = 0; k < at.Length; k++)
                foreach (var m in at[k])
                {
                    float away = Vector3.Distance(from, m.GetPosition());
                    int level = GroundCover.Level(k, away);
                    if (away < GroundCover.Reach && level < 3) (pieces[k], faces[k]) = (pieces[k] + 1, faces[k] + cover.plants[k].lods[level].triangles.Length / 3);
                }
        }
        return $"all {pieces.Sum()} pieces {faces.Sum()} triangles; " + string.Join(", ", Enumerable.Range(0, pieces.Length).Select(k => $"{cover.plants[k].lods[0].name} {pieces[k]}/{faces[k]}"));
    }

    /// The sky's soft light on a face turned that way, red green blue, before Day raises it.
    static string Sky(Vector3 way)
    {
        var c = new Color[1];
        RenderSettings.ambientProbe.Evaluate(new[] { way }, c);
        return $"({c[0].r:0.####} {c[0].g:0.####} {c[0].b:0.####})";
    }

    /// The three places at noon, in the evening and under a full moon. Two runs, because pictures pile up in memory.
    public static void Views() => Look(("brook", 12), ("brook", 17), ("brook", Moonlit), ("camp", 17));
    public static void MoreViews() => Look(("meadow", 12), ("meadow", 17), ("meadow", Moonlit), ("camp", 12), ("camp", Moonlit));
    /// The same with the third model in place of every card: what the pictures above should look like.
    public static void Goal() => Look(Third, ("brook", 12), ("brook", Moonlit), ("meadow", 12), ("meadow", 17), ("camp", 17));
    static void Third(LOD[] l) => (l[2].screenRelativeTransitionHeight, l[3].screenRelativeTransitionHeight) = (0.003f, 0.002f);
    const double Moonlit = 8 * 24 + 23;

    static void Look(params (string place, double hours)[] views) => Look(null, views);
    static void Look(System.Action<LOD[]> change, params (string place, double hours)[] views)
    {
        Open();
        if (change != null) Trees_(change);
        foreach (var (place, hours) in views)
        {
            Stand(place, hours);
            Shot($"{place}-{hours % 24:0}{(change == null ? "" : "-goal")}");
        }
        Debug.Log("TREES SEEN " + Path.GetFullPath(folder));
    }

    /// The drowned firs from where the crucian is landed, while walking along, in a small window where they broke up worst: without Twigs.hlsl and with it, two frames of each.
    public static void Twigs()
    {
        Open();
        var wood = new[] { "deadwood", "lies_wood_wet", "lies_wood_dry" }.Select(n => UnityEditor.AssetDatabase.LoadAssetAtPath<Material>($"Assets/World/{n}.mat")).ToArray();
        cam.targetTexture = rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Settings.Fit(rt.width, rt.height);
        Object.FindAnyObjectByType<Day>().Show(9.5);
        var firs = Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(g => g.name.StartsWith("dead_fir") && (new Vector2(g.transform.position.x, g.transform.position.z) - Sites.Bay).magnitude < 65).ToArray();
        var from = new Vector2(1033, 319);
        var way = Sites.Bay + new Vector2(0, -8) - from;
        void Put(float aside) => cam.transform.SetPositionAndRotation(new Vector3(from.x + aside, Mathf.Max(0, ground.SampleHeight(new Vector3(from.x, 0, from.y)) + Landscape.Bottom) + 1.65f, from.y), Quaternion.Euler(-3, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg, 0));
        Put(0);
        trees.Spawn();
        foreach (var g in firs)
        {
            float away = (g.transform.position - cam.transform.position).magnitude, tall = g.size * g.transform.lossyScale.y / (2 * away * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2)) * QualitySettings.lodBias;
            var lods = g.GetLODs();
            int level = System.Array.FindIndex(lods, l => tall > l.screenRelativeTransitionHeight);
            Debug.Log($"TREES {g.name} {away:0} m, level {level}, {lods[Mathf.Max(0, level)].renderers[0].GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3} triangles, a pixel is {away * 2 * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2) / 720 * 100:0.0} cm");
        }
        foreach (bool whole in new[] { false, true })
        {
            foreach (var m in wood) if (whole) m.EnableKeyword("_TWIGS"); else m.DisableKeyword("_TWIGS");
            for (int i = 0; i < 16; i++) { Put(i * 0.03f); cam.Render(); }
            Shot(whole ? "twigs-kept" : "twigs-bare", 1);
            Put(0.51f);
            Shot(whole ? "twigs-kept-step" : "twigs-bare-step", 1);
        }
        Debug.Log("TREES SEEN " + Path.GetFullPath(folder));
    }

    /// Walking up to three firs that stand alone, eight steps over the distance where the card becomes the model: a strip of each.
    public static void Walk()
    {
        Open();
        Object.FindAnyObjectByType<Day>().Show(15);
        cam.targetTexture = rt = new RenderTexture(2560, 1440, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Settings.Fit(rt.width, rt.height);
        Trees_(l => l[2].fadeTransitionWidth = Forest.CardFade);
        Stand("meadow", 15);
        var all = trees.GetComponentsInChildren<LODGroup>().Where(g => g.lodCount == 4).ToArray();
        var spots = all.Select(g => g.transform.position).ToArray();
        float Up(Vector3 p) => ground.SampleHeight(p) + Landscape.Bottom;
        var taken = new HashSet<string>();
        const int wide = 320, high = 640;
        foreach (var g in all)
        {
            string kind = g.GetLODs()[3].renderers[0].GetComponent<MeshFilter>().sharedMesh.name;
            if (taken.Contains(kind)) continue;
            var foot = g.transform.position;
            float change = g.size * g.transform.lossyScale.y * QualitySettings.lodBias / (2 * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2) * g.GetLODs()[2].screenRelativeTransitionHeight);
            Vector3 Way(int a) => Quaternion.Euler(0, a * 20, 0) * Vector3.forward;
            bool Clear(Vector3 way) => Enumerable.Range(1, 12).All(k => Up(foot + way * change * k / 10) is var y && y > 0.3f && Mathf.Abs(y - foot.y) < 6)
                && spots.All(p => p == foot || Vector3.Dot(p - foot, way) is var along && (along < -25 || along > change * 1.2f || Vector3.Cross(p - foot, way).magnitude > 9));
            int free = System.Array.FindIndex(Enumerable.Range(0, 18).ToArray(), a => Clear(Way(a)));
            if (free < 0) continue;
            taken.Add(kind);
            var strip = new Texture2D(wide * 8, high, TextureFormat.RGB24, false);
            for (int i = 0; i < 8; i++)
            {
                var at = foot + Way(free) * change * (1.03f - i * 0.03f);
                cam.transform.position = new Vector3(at.x, Up(at) + 1.65f, at.z);
                cam.transform.LookAt(g.transform.TransformPoint(g.localReferencePoint));
                for (int k = 0; k < 10; k++) cam.Render();
                RenderTexture.active = rt;
                strip.ReadPixels(new Rect(rt.width / 2 - wide / 2, rt.height / 2 - high / 2, wide, high), i * wide, 0);
                RenderTexture.active = null;
            }
            File.WriteAllBytes($"{folder}/walk-{kind}.jpg", strip.EncodeToJPG(93));
            Debug.Log($"TREES walk {kind}: changes at {change:0} m, a step is {change * 0.03f:0.0} m");
        }
        Debug.Log("TREES SEEN " + Path.GetFullPath(folder));
    }

    /// Which tree jumps as one walks? Logs/trees/steps.txt: name, hour, x and z of the start and of the end, and a step in metres. Every 4 m the same view is drawn twice, with the levels as they were a step before and as they are: what differs is the jump alone.
    /// The log names the worst; steps.jpg shows the ten worst, before above and after below.
    public static void Steps()
    {
        var w = File.ReadAllText("Logs/trees/steps.txt").Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries);
        var n = w.Skip(1).Take(6).Select(t => float.Parse(t, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        Remake();
        Open();
        Maps();
        const int wide = 1600, high = 900, cell = 300;
        cam.targetTexture = rt = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.fieldOfView = 65;
        cam.transform.SetParent(null);
        var plain = cam.GetComponent<HDAdditionalCameraData>();
        (plain.antialiasing, plain.allowDynamicResolution) = (HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing, false); // no ghosts of the other level
        Object.FindAnyObjectByType<Day>().Show(n[0]);
        Vector2 from = new(n[1], n[2]), to = new(n[3], n[4]);
        Vector3 At(float metres) { var p = Vector2.MoveTowards(from, to, metres); return new Vector3(p.x, Mathf.Max(0, ground.SampleHeight(new Vector3(p.x, 0, p.y)) + Landscape.Bottom) + 1.65f, p.y); }
        // 1.3: the second level, three tenths melted into the third.
        float Level(LODGroup g, LOD[] l, Vector3 eye)
        {
            float size = g.size * g.transform.lossyScale.y * QualitySettings.lodBias / (2 * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2)), away = Vector3.Distance(eye, g.transform.TransformPoint(g.localReferencePoint));
            int i = System.Array.FindIndex(l, k => size / away >= k.screenRelativeTransitionHeight);
            if (i < 0) return l.Length;
            float high = l[i].screenRelativeTransitionHeight, end = size / high, melt = end - size / (high + l[i].fadeTransitionWidth * ((i > 0 ? l[i - 1].screenRelativeTransitionHeight : 1) - high));
            return i + (melt > 0 ? Mathf.Clamp01(1 - (end - away) / melt) : 0);
        }
        Texture2D Draw(int frames)
        {
            for (int i = 0; i < frames; i++) { if (i == 0) ((HDRenderPipeline)RenderPipelineManager.currentPipeline)?.RequestSkyEnvironmentUpdate(); cam.Render(); }
            RenderTexture.active = rt;
            var t = new Texture2D(wide, high, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
            RenderTexture.active = null;
            return t;
        }
        var worst = new List<(float jump, string what, Color[] before, Color[] after)>();
        var kinds = new Dictionary<string, (int count, float jump)>();
        for (int k = 0; k <= 10; k++)
        {
            cam.transform.SetPositionAndRotation(At(k * 4), Quaternion.LookRotation(new Vector3(to.x - from.x, 0, to.y - from.y)));
            trees.Spawn();
            if (k == 0) { Object.DestroyImmediate(Draw(16)); continue; }
            var all = trees.GetComponentsInChildren<LODGroup>().Concat(Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(g => g.name == "Alder")).Select(g => (g, was: Level(g, g.GetLODs(), At(k * 4 - n[5])), now: Level(g, g.GetLODs(), At(k * 4)))).ToArray();
            var back = At(k * 4) - At(k * 4 - n[5]); // the trees that much further off
            foreach (var t in all) t.g.localReferencePoint += t.g.transform.InverseTransformVector(back);
            var a = Draw(4);
            foreach (var t in all) t.g.localReferencePoint -= t.g.transform.InverseTransformVector(back);
            var b = Draw(4);
            foreach (var t in all.Where(t => Mathf.Abs(t.was - t.now) > 0.01f))
            {
                var box = t.g.GetLODs()[0].renderers[0].bounds;
                var ends = Enumerable.Range(0, 8).Select(i => cam.WorldToScreenPoint(box.center + Vector3.Scale(box.extents, new Vector3(i % 2 * 2 - 1, i / 2 % 2 * 2 - 1, i / 4 * 2 - 1)))).ToArray();
                if (ends.Any(p => p.z < 1)) continue;
                int x0 = (int)Mathf.Clamp(ends.Min(p => p.x), 0, wide), x1 = (int)Mathf.Clamp(ends.Max(p => p.x), 0, wide), y0 = (int)Mathf.Clamp(ends.Min(p => p.y), 0, high), y1 = (int)Mathf.Clamp(ends.Max(p => p.y), 0, high);
                if (x1 - x0 < 8 || y1 - y0 < 12) continue;
                Color[] pa = a.GetPixels(x0, y0, x1 - x0, y1 - y0), pb = b.GetPixels(x0, y0, x1 - x0, y1 - y0);
                float jump = 0, share = 0;
                for (int i = 0; i < pa.Length; i++) { float d = Mathf.Abs(pa[i].grayscale - pb[i].grayscale); jump += d; if (d > 0.08f) share++; }
                string kind = $"{t.g.name.Split('(')[0]} {(int)t.was}>{(int)t.now}";
                var sum = kinds.GetValueOrDefault(kind);
                kinds[kind] = (sum.count + 1, sum.jump + jump);
                if (worst.Count >= 10 && jump <= worst[^1].jump) continue;
                int mx = Mathf.Clamp((x0 + x1 - cell) / 2, 0, wide - cell), my = Mathf.Clamp((y0 + y1) / 2 - cell, 0, high - 2 * cell);
                worst.Add((jump, $"{kind} ({t.was:0.0} to {t.now:0.0}), {Vector3.Distance(cam.transform.position, t.g.transform.position):0} m off, {t.g.size * t.g.transform.lossyScale.y:0.0} m tall, {x1 - x0} x {y1 - y0} px, {share / pa.Length:P0} of them changed, light {pa.Average(c => c.grayscale):0.000} to {pb.Average(c => c.grayscale):0.000}", a.GetPixels(mx, my, cell, 2 * cell), b.GetPixels(mx, my, cell, 2 * cell)));
                worst.Sort((x, y) => y.jump.CompareTo(x.jump));
                if (worst.Count > 10) worst.RemoveAt(10);
            }
            if (k == 5) File.WriteAllBytes($"{folder}/{w[0]}-midway.jpg", b.EncodeToJPG(92));
            Object.DestroyImmediate(a); Object.DestroyImmediate(b);
        }
        var sheet = new Texture2D(cell * 10, cell * 4, TextureFormat.RGB24, false);
        for (int i = 0; i < worst.Count; i++) { sheet.SetPixels(i * cell, 2 * cell, cell, 2 * cell, worst[i].before); sheet.SetPixels(i * cell, 0, cell, 2 * cell, worst[i].after); Debug.Log($"STEP {i + 1}: {worst[i].jump:0} {worst[i].what}"); }
        File.WriteAllBytes($"{folder}/{w[0]}-steps.jpg", sheet.EncodeToJPG(92));
        foreach (var (kind, sum) in kinds.OrderByDescending(p => p.Value.jump)) Debug.Log($"STEP KIND {kind}: {sum.count} trees, {sum.jump:0} in all");
        Debug.Log("TREES SEEN " + Path.GetFullPath(folder));
    }

    /// Do an alder's leaves blink in a strong wind? Eight frames some 0.05 s apart, 4 and 15 m from one, with the leaves shrinking away edge-on (above) and without (below). A pixel blinks if it leaps in one frame and is back in the next.
    public static void Flutter()
    {
        Remake();
        Open();
        Maps();
        const int wide = 1600, high = 900, cell = 400;
        cam.targetTexture = rt = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.fieldOfView = 65;
        cam.transform.SetParent(null);
        var plain = cam.GetComponent<HDAdditionalCameraData>();
        (plain.antialiasing, plain.allowDynamicResolution) = (HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing, false); // nothing smooths over time: worse than in the game
        Object.FindAnyObjectByType<Day>().Show(12);
        Object.FindAnyObjectByType<Wind>().Blow(12);
        trees.Spawn();
        var alder = Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.InstanceID).Where(l => l.name == "Alder").OrderBy(l => l.transform.position.x).ThenBy(l => l.transform.position.z).ElementAt(10).transform;
        var leaves = alder.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).First(m => m.name == "leafy_leaf");
        float own = leaves.GetFloat("_Thickness");
        var way = Vector3.ProjectOnPlane(new Vector3(1036, 0, 52) - alder.position, Vector3.up).normalized;
        // Outside the running game HDRP stops the shaders' clock, but for a camera that belongs to a preview.
        const System.Reflection.BindingFlags hidden = (System.Reflection.BindingFlags)36;
        var preview = new GameObject("clock").AddComponent<Camera>();
        (preview.enabled, preview.cameraType) = (false, CameraType.Preview);
        var eye = HDCamera.GetOrCreate(cam);
        typeof(HDCamera).GetField("m_parentCamera", hidden).SetValue(eye, preview);
        foreach (float away in new[] { 4f, 15f })
        {
            cam.transform.position = alder.position + way * away + Vector3.up * 1.65f;
            cam.transform.LookAt(alder.position + Vector3.up * 3);
            var sheet = new Texture2D(cell * 8, cell * 2, TextureFormat.RGB24, false);
            foreach (bool shrinks in new[] { true, false })
            {
                leaves.SetFloat("_Thickness", shrinks ? own : 0.501f);
                var frames = new List<Color[]>();
                for (int i = -12; i < 8; i++)
                {
                    if (i == -12) ((HDRenderPipeline)RenderPipelineManager.currentPipeline)?.RequestSkyEnvironmentUpdate();
                    typeof(HDCamera).GetProperty("animateMaterialsTime", hidden).SetValue(eye, 40 + i * 0.05f);
                    typeof(HDCamera).GetProperty("animateMaterialsTimeLast", hidden).SetValue(eye, 39.95f + i * 0.05f);
                    cam.Render();
                    if (i < 0) continue;
                    RenderTexture.active = rt;
                    sheet.ReadPixels(new Rect(wide / 2 - cell / 2, high / 2 - cell / 2, cell, cell), i * cell, shrinks ? cell : 0);
                    RenderTexture.active = null;
                    frames.Add(sheet.GetPixels(i * cell, shrinks ? cell : 0, cell, cell));
                }
                int blinks = 0, leaps = 0;
                for (int i = 1; i < 7; i++) for (int p = 0; p < cell * cell; p++)
                {
                    float a = frames[i - 1][p].grayscale, b = frames[i][p].grayscale, c = frames[i + 1][p].grayscale;
                    if (Mathf.Abs(b - a) < 0.15f) continue;
                    leaps++;
                    if (Mathf.Abs(c - a) < 0.05f) blinks++;
                }
                Debug.Log($"FLUTTER {away} m, {(shrinks ? "shrinking" : "as they are")}: leaps {100f * leaps / 6 / cell / cell:0.00} %, of them back at once {100f * blinks / 6 / cell / cell:0.00} %");
            }
            leaves.SetFloat("_Thickness", own);
            File.WriteAllBytes($"{folder}/flutter-{away}.jpg", sheet.EncodeToJPG(93));
        }
        Debug.Log("TREES SEEN " + Path.GetFullPath(folder));
    }

    /// The tallest drowned fir from 20 to 80 m in twelve steps, to see its side twigs go; then the drowned wood at dusk and by moonlight.
    public static void TwigsAway()
    {
        Open();
        cam.targetTexture = rt = new RenderTexture(2560, 1440, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Settings.Fit(rt.width, rt.height);
        Object.FindAnyObjectByType<Day>().Show(9.5);
        var fir = Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(g => g.name.StartsWith("dead_fir") && (new Vector2(g.transform.position.x, g.transform.position.z) - Sites.Bay).magnitude < 65 && g.transform.up.y > 0.98f).OrderByDescending(g => g.transform.lossyScale.y).First();
        var foot = fir.transform.position;
        var way = Vector3.Normalize(new Vector3(1033 - foot.x, 0, 319 - foot.z));
        trees.Spawn();
        const int wide = 400, high = 400;
        var strip = new Texture2D(wide * 6, high * 2, TextureFormat.RGB24, false);
        for (int i = 0; i < 12; i++)
        {
            float away = 20 * Mathf.Pow(4, i / 11f);
            cam.transform.position = new Vector3(foot.x, 1.65f, foot.z) + way * away;
            cam.transform.LookAt(new Vector3(foot.x, 5, foot.z));
            for (int k = 0; k < 10; k++) cam.Render();
            RenderTexture.active = rt;
            strip.ReadPixels(new Rect(rt.width / 2 - wide / 2, rt.height / 2 - high / 2, wide, high), i % 6 * wide, (1 - i / 6) * high);
            RenderTexture.active = null;
            Debug.Log($"TREES step {i}: {away:0} m");
        }
        File.WriteAllBytes($"{folder}/twigs-away.jpg", strip.EncodeToJPG(93));
        cam.targetTexture = rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Settings.Fit(rt.width, rt.height);
        cam.transform.position = new Vector3(1033, Mathf.Max(0, ground.SampleHeight(new Vector3(1033, 0, 319)) + Landscape.Bottom) + 1.65f, 319);
        cam.transform.rotation = Quaternion.Euler(-3, Mathf.Atan2(Sites.Bay.x - 1033, Sites.Bay.y - 8 - 319) * Mathf.Rad2Deg, 0);
        foreach (var (name, hours) in new[] { ("dusk", 19.0), ("moon", Moonlit) })
        {
            Object.FindAnyObjectByType<Day>().Show(hours);
            Shot("twigs-" + name);
        }
        Debug.Log("TREES SEEN " + Path.GetFullPath(folder));
    }

    /// What a dusk leaves behind in the clouds' memory after a night slept through, where twigs stand before the sky.
    public static void DuskLeft()
    {
        Open();
        cam.transform.position = new Vector3(1033, Mathf.Max(0, ground.SampleHeight(new Vector3(1033, 0, 319)) + Landscape.Bottom) + 1.65f, 319);
        cam.transform.rotation = Quaternion.Euler(-3, Mathf.Atan2(Sites.Bay.x - 1033, Sites.Bay.y - 8 - 319) * Mathf.Rad2Deg, 0);
        var day = Object.FindAnyObjectByType<Day>();
        trees.Spawn();
        // Asleep at 19:00 until 23:00, as Sleeper and Day.SkipTo do it: 3.5 s at 60 frames, and the lids open half a second later.
        double from = Moonlit - 4;
        day.Show(from);
        for (int i = 0; i < 16; i++) cam.Render();
        for (int i = 1; i <= 210; i++) { day.Show(from + 4 * Mathf.SmoothStep(0, 1, i / 210f)); if (i % 2 == 0) cam.Render(); } // every other one, for memory: a little harder than the game
        Shot("woken-half-second", 30);
        HDCamera.GetOrCreate(cam).Reset();
        Shot("woken-reset", 8);
        Debug.Log("TREES SEEN " + Path.GetFullPath(folder));
    }

    /// The drowned wood from 80, 120, 180 and 300 m, in a small window and at 1440p: the upper row without Twigs.hlsl, the lower with it.
    public static void TwigsFar() => Far("noon", 12);
    public static void TwigsFarDusk() => Far("dusk", 18.6);
    static void Far(string name, double hours)
    {
        Open();
        var wood = new[] { "deadwood", "lies_wood_wet", "lies_wood_dry" }.Select(n => UnityEditor.AssetDatabase.LoadAssetAtPath<Material>($"Assets/World/{n}.mat")).ToArray();
        Object.FindAnyObjectByType<Day>().Show(hours);
        var mid = new Vector3(Sites.Bay.x, 5, Sites.Bay.y);
        var way = Vector3.Normalize(new Vector3(994.75f, 5, 105.58f) - mid);
        cam.transform.position = mid + way * 180;
        trees.Spawn();
        foreach (var (w, h) in new[] { (1280, 720), (2560, 1440) })
        {
            cam.targetTexture = rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Settings.Fit(w, h);
            int wide = w / 4, high = h / 4;
            var strip = new Texture2D(wide * 4, high * 2, TextureFormat.RGB24, false);
            for (int row = 0; row < 2; row++)
            {
                foreach (var m in wood) if (row == 1) m.EnableKeyword("_TWIGS"); else m.DisableKeyword("_TWIGS");
                for (int i = 0; i < 4; i++)
                {
                    var at = mid + way * new[] { 80, 120, 180, 300 }[i];
                    cam.transform.position = new Vector3(at.x, Mathf.Max(0, ground.SampleHeight(at) + Landscape.Bottom) + 1.65f, at.z);
                    cam.transform.LookAt(mid);
                    for (int k = 0; k < 10; k++) cam.Render();
                    RenderTexture.active = rt;
                    strip.ReadPixels(new Rect(w / 2 - wide / 2, h / 2 - high / 2, wide, high), i * wide, (1 - row) * high);
                    RenderTexture.active = null;
                }
            }
            File.WriteAllBytes($"{folder}/far-{name}-{h}.jpg", strip.EncodeToJPG(95));
        }
        Debug.Log("TREES SEEN " + Path.GetFullPath(folder));
    }

    /// What costs how much where the bench's `shore` view stands: each thing off in turn, several rounds, the whole time of a frame with the wait for the GPU. Only the differences mean something.
    public static void ShoreCost()
    {
        Open();
        cam.targetTexture = rt = new RenderTexture(2560, 1440, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Settings.Fit(rt.width, rt.height);
        Object.FindAnyObjectByType<Day>().Show(Day.Start);
        Trees_(l => l[2].fadeTransitionWidth = 0);
        var hard = trees.gameObject; hard.SetActive(false);
        var home = GameObject.Find("Player").transform.position;
        cam.transform.SetPositionAndRotation(new Vector3(home.x, ground.SampleHeight(home) + Landscape.Bottom + 1.65f, home.z), Quaternion.Euler(0, -90, 0));
        hard.SetActive(true);
        trees.Spawn();
        var soft = new GameObject("Forest, blending").AddComponent<Trees>();
        (soft.ground, soft.cards, soft.farSkins, soft.looks) = (trees.ground, trees.cards, trees.farSkins, looks);
        soft.Spawn();
        var shore = GameObject.Find("Shore");
        var wood = new[] { "deadwood", "lies_wood_wet", "lies_wood_dry" }.Select(n => UnityEditor.AssetDatabase.LoadAssetAtPath<Material>($"Assets/World/{n}.mat")).ToArray();
        var cards = new[] { "fir_a", "fir_b", "fir_c" }.SelectMany(f => { var (near, far) = Forest.Card(f); return new[] { near.GetTexture("_BaseColorMap"), far.GetTexture("_BaseColorMap") }; }).Distinct().ToArray();
        void Set(string off)
        {
            hard.SetActive(off == "blend"); soft.gameObject.SetActive(off != "blend" && off != "trees");
            shore.SetActive(off != "shore");
            foreach (var m in wood) if (off == "twigs") m.DisableKeyword("_TWIGS"); else m.EnableKeyword("_TWIGS");
            foreach (var t in cards) t.mipMapBias = off == "sharp" ? 0 : -0.5f;
        }
        var kinds = new[] { "blend", "shore", "sharp" };
        Pairs(kinds, Set);
        Set("nothing");
        Debug.Log("TREES SEEN " + Path.GetFullPath(folder));
    }

    /// Walking from 95 to 45 m towards the tallest drowned fir in a small window, a metre a picture: do branches appear so that it catches the eye?
    public static void TwigsWalk()
    {
        Open();
        Object.FindAnyObjectByType<Day>().Show(12);
        var fir = Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(g => g.name.StartsWith("dead_fir") && (new Vector2(g.transform.position.x, g.transform.position.z) - Sites.Bay).magnitude < 65 && g.transform.up.y > 0.98f).OrderByDescending(g => g.transform.lossyScale.y).First();
        var foot = fir.transform.position;
        var way = Vector3.Normalize(new Vector3(994.75f - foot.x, 0, 105.58f - foot.z));
        // Every branch must begin where its third UV says: some corner of it lies within its thickness of that.
        var mesh = fir.GetLODs()[1].renderers[0].GetComponent<MeshFilter>().sharedMesh;
        var (points, thick, begins) = (mesh.vertices, mesh.uv2, mesh.uv3);
        float off = Enumerable.Range(0, points.Length).Where(i => thick[i].y > 0).GroupBy(i => begins[i]).Max(g => g.Min(i => (new Vector2(points[i].x, points[i].z) - g.Key).magnitude - thick[i].x));
        if (off > 0.002f) throw new System.Exception($"a branch begins {off} m from its third UV");
        cam.transform.position = foot + way * 70;
        trees.Spawn();
        const int wide = 140, high = 230, row = 17;
        var strip = new Texture2D(wide * row, high * 3, TextureFormat.RGB24, false);
        for (int i = 0; i < 51; i++)
        {
            cam.transform.position = new Vector3(foot.x, 1.65f, foot.z) + way * (95 - i);
            cam.transform.LookAt(new Vector3(foot.x, 8, foot.z));
            for (int k = 0; k < 4; k++) cam.Render();
            RenderTexture.active = rt;
            strip.ReadPixels(new Rect(rt.width / 2 - wide / 2, rt.height / 2 - high / 2, wide, high), i % row * wide, (2 - i / row) * high);
            RenderTexture.active = null;
        }
        File.WriteAllBytes($"{folder}/twigs-walk.png", strip.EncodeToPNG());
        Debug.Log("TREES SEEN " + Path.GetFullPath(folder));
    }

    /// The deep wood as the bench stands in it: what each thing costs. Only the differences mean something, and shadows cost more here than in the game, where the widest map is drawn every other frame.
    public static void DeepCost() => Deep("shadows", "card-shadows", "far-cells");
    public static void DeepCostMore() => Deep("levels", "distance", "near-shadows");
    public static void DeepCostFar() => Deep("cells-to-700", "cells-to-1500", "cells-beyond", "card-shadows-beyond-150", "far-half-of-near-shadows");
    static void Deep(params string[] things)
    {
        Open();
        cam.targetTexture = rt = new RenderTexture(2560, 1440, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Settings.Fit(rt.width, rt.height);
        Object.FindAnyObjectByType<Day>().Show(Day.Start);
        var volume = new GameObject("Shadow distance").AddComponent<Volume>();
        (volume.priority, volume.profile) = (10, ScriptableObject.CreateInstance<VolumeProfile>());
        var reach = volume.profile.Add<HDShadowSettings>();
        reach.maxShadowDistance.Override(900);
        reach.cascadeShadowSplitCount.Override(Settings.Cascades);
        var at = new Vector3(-406, 0, 88);
        cam.transform.SetPositionAndRotation(new Vector3(at.x, ground.SampleHeight(at) + Landscape.Bottom + 1.65f, at.z), Quaternion.Euler(4, 90, 0));
        trees.Spawn();
        var firs = trees.GetComponentsInChildren<LODGroup>().Where(g => g.lodCount == 4).ToArray();
        var casters = firs.Select(g => g.GetLODs()[0].renderers[1]).ToArray();
        var cards = firs.Select(g => g.GetLODs()[3].renderers[0]).ToArray();
        float Away(Component c) => (c.transform.position - cam.transform.position).magnitude;
        var cells = trees.GetComponentsInChildren<MeshRenderer>().Where(r => r.name == "Far trees").ToArray();
        Debug.Log($"TREES cells {string.Join(" / ", cells.GroupBy(c => Away(c) < 700 ? "to 700 m" : Away(c) < 1500 ? "to 1500 m" : "beyond").Select(g => g.Key + ": " + g.Count() + ", triangles " + g.Sum(c => Enumerable.Range(0, 3).Sum(i => (long)c.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(i)) / 3)))}");
        Debug.Log($"TREES {firs.Length} firs, {firs.Count(g => Away(g) < 40)} within 40 m, {firs.Count(g => Away(g) < 70)} within 70, {firs.Count(g => Away(g) < 150)} within 150; {cells.Length} far cells; triangles per level {string.Join(" / ", firs.GroupBy(g => g.name).Select(k => string.Join(" ", k.First().GetLODs().Select(l => l.renderers[0].GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3)) + " shadow " + k.First().GetLODs()[0].renderers[1].GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3))}");
        void Set(string off)
        {
            foreach (var r in casters) r.enabled = off != "shadows" && (off != "near-shadows" || Away(r) > 40) && (off != "far-half-of-near-shadows" || Away(r) < 40);
            foreach (var r in cards) r.shadowCastingMode = off is "shadows" or "card-shadows" || off == "card-shadows-beyond-150" && Away(r) > 150 ? ShadowCastingMode.Off : ShadowCastingMode.On;
            foreach (var r in cells)
            {
                float away = Away(r);
                r.enabled = off != "far-cells" && off != (away < 700 ? "cells-to-700" : away < 1500 ? "cells-to-1500" : "cells-beyond");
            }
            reach.maxShadowDistance.Override(off == "distance" ? 450 : 900);
            QualitySettings.lodBias = off == "levels" ? 0.85f : 1;
        }
        Pairs(things, Set);
        foreach (var k in things.Prepend("nothing")) { Set(k); Shot("deep-without-" + k, 5); }
        // The sharpest shadows: noon, on the ground before the feet.
        Object.FindAnyObjectByType<Day>().Show(12);
        cam.transform.rotation = Quaternion.Euler(18, 60, 0);
        foreach (var k in things.Prepend("nothing")) { Set(k); Shot("noon-without-" + k, 5); }
        QualitySettings.lodBias = 1;
        Debug.Log("TREES SEEN " + Path.GetFullPath(folder));
    }

    /// Takes away each of `things` in turn, in another order each round, for the machine slows and quickens, and logs how much shorter a frame gets.
    static void Pairs(string[] things, System.Action<string> set)
    {
        var kinds = things.Prepend("nothing").ToArray();
        var took = kinds.ToDictionary(k => k, _ => new List<double>());
        var gpu = kinds.ToDictionary(k => k, _ => new List<double>());
        var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
        for (int round = 0; round < 12; round++)
            for (int j = 0; j < kinds.Length; j++)
            {
                var k = kinds[(j + round) % kinds.Length]; // another order each round: the machine slows and quickens
                set(k);
                (double best, double own, double last) = (1e9, 0, 0);
                for (int i = 0; i < 4; i++)
                {
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    cam.Render();
                    if (i > 0) last = watch.Elapsed.TotalMilliseconds;
                    RenderTexture.active = rt; pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null;
                    if (i > 0 && watch.Elapsed.TotalMilliseconds < best) (best, own) = (watch.Elapsed.TotalMilliseconds, last);
                }
                took[k].Add(best);
                gpu[k].Add(best - own);
            }
        foreach (var k in kinds.Skip(1))
        {
            double[] Gain(Dictionary<string, List<double>> of) => of["nothing"].Zip(of[k], (all, less) => all - less).Skip(2).OrderBy(x => x).ToArray();
            var (gain, main) = (Gain(took), Gain(gpu));
            Debug.Log($"TREES {k} costs: median {gain[gain.Length / 2]:0.00} ms, between {gain[2]:0.00} and {gain[^3]:0.00}; of it on the GPU {main[main.Length / 2]:0.00}");
        }
    }

    static Material Dull(Material m)
    {
        var shader = m.shader;
        m = new Material(m) { shader = Shader.Find("HDRP/Lit") };
        m.SetFloat("_MaterialID", 4);
        m.SetColor("_SpecularColor", Color.black);
        HDMaterial.ValidateMaterial(m);
        m.shader = shader;
        return m;
    }

    static void Open()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        Forest.ListNeedles(); // before the volume is copied
        if (Object.FindAnyObjectByType<Wind>().GetComponent<Volume>().profile.TryGet(out Exposure exposure)) exposure.adaptationMode.Override(AdaptationMode.Fixed);
        UnityEditor.ShaderUtil.allowAsyncCompilation = false;
        Shader.SetGlobalVector("_Walker", new Vector4(1e6f, 0, 1e6f, 55));
        Shader.SetGlobalVector("_ShallowsHull", new Vector4(1e6f, 1e6f, 0, 1));
        cam = Camera.main;
        foreach (var r in cam.transform.root.GetComponentsInChildren<Renderer>()) r.enabled = false;
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        trees = Object.FindAnyObjectByType<Trees>();
        looks = trees.looks;
        foreach (var fir in new[] { "fir_a", "fir_b", "fir_c" }) Forest.Card(fir); // as they are now, also in a world built before
        cam.targetTexture = rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        int n = 1;
        while (Directory.Exists(folder = $"Logs/trees/{n:00}")) n++;
        Directory.CreateDirectory(folder);
    }

    static void Stand(string place, double hours)
    {
        Object.FindAnyObjectByType<Day>().Show(hours);
        var camp = GameObject.Find("Player").transform.position;
        var brook = Brook.Down.OrderBy(n => Mathf.Abs((n.at - Brook.Foot).magnitude - 260)).First();
        var (at, yaw, pitch) = place switch
        {
            "brook" => (brook.at, Mathf.Atan2((Brook.Foot - brook.at).x, (Brook.Foot - brook.at).y) * Mathf.Rad2Deg, 0f),
            "meadow" => (new Vector2(camp.x + 32, camp.z + 14), 35f, 2f),
            _ => (new Vector2(camp.x, camp.z), 60f, 0f),
        };
        cam.transform.SetPositionAndRotation(new Vector3(at.x, Mathf.Max(0, ground.SampleHeight(new Vector3(at.x, 0, at.y)) + Landscape.Bottom) + 1.65f, at.y), Quaternion.Euler(pitch, yaw, 0));
        trees.Spawn();
    }

    /// The trees anew, each fir with its levels changed.
    static void Trees_(System.Action<LOD[]> change)
    {
        var old = trees;
        var fresh = new GameObject("Forest").AddComponent<Trees>();
        (fresh.ground, fresh.cards, fresh.farSkins) = (old.ground, old.cards, old.farSkins);
        fresh.looks = looks.Select((look, i) =>
        {
            if (i > 2) return look;
            var copy = Object.Instantiate(look, Vector3.down * 5000, Quaternion.identity);
            var group = copy.GetComponent<LODGroup>();
            var lods = group.GetLODs();
            change(lods);
            group.SetLODs(lods);
            return copy;
        }).ToArray();
        Object.DestroyImmediate(old.gameObject);
        trees = fresh;
        trees.Spawn();
    }

    /// What the eye has set itself for, in EV100, read back from HDRP.
    static float Light(Camera cam)
    {
        const System.Reflection.BindingFlags hidden = (System.Reflection.BindingFlags)36;
        var sets = typeof(HDCamera).GetProperty("currentExposureTextures", hidden).GetValue(HDCamera.GetOrCreate(cam));
        var got = AsyncGPUReadback.Request(((RTHandle)sets.GetType().GetField("current").GetValue(sets)).rt, 0, TextureFormat.RGBAFloat);
        got.WaitForCompletion();
        return got.GetData<Color>()[0].g;
    }

    static void Shot(string name, int frames = 16)
    {
        for (int i = 0; i < frames; i++)
        {
            if (i % 10 == 0) ((HDRenderPipeline)RenderPipelineManager.currentPipeline)?.RequestSkyEnvironmentUpdate();
            cam.Render();
        }
        RenderTexture.active = rt;
        var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        RenderTexture.active = null;
        File.WriteAllBytes($"{folder}/{name}.jpg", image.EncodeToJPG(93));
        // The band the wood stands in, over the whole width.
        var band = image.GetPixels(0, (int)(rt.height * 0.52f), rt.width, (int)(rt.height * 0.16f));
        Debug.Log($"TREES {name}: band {band.Average(c => c.r) * 255:0} {band.Average(c => c.g) * 255:0} {band.Average(c => c.b) * 255:0}");
        Object.DestroyImmediate(image);
    }

    /// What the running game tells the shaders of rain. Drops and curtain are asked for once: no frame ends here, and asked again they lie over each other, whiter with every picture.
    internal static void TellRain(Camera cam)
    {
        const System.Reflection.BindingFlags own = (System.Reflection.BindingFlags)36;
        if (Weather.Now.Wet <= 0 && Shader.GetGlobalFloat("_Wetness") <= 0) return;
        var rain = Object.FindAnyObjectByType<Rain>();
        void Tell(string what, params object[] with) => typeof(Rain).GetMethod(what, own).Invoke(rain, with);
        var at = cam.transform.position;
        bool first = UnityEditor.AssetDatabase.Contains(rain.puddle);
        if (first) { rain.puddle = new Material(rain.puddle); Tell("Awake"); }
        typeof(Rain).GetField("eye", own).SetValue(rain, cam.transform);
        for (int i = 0; i < 20; i++) Tell("Chart", at);
        if (first) Tell("Update");
        var sky = Weather.Now;
        var spell = Weather.Near(Day.Clock);
        Tell("Pool", sky.Puddles);
        Shader.SetGlobalFloat("_Wetness", sky.Wet);
        Shader.SetGlobalVector("_Rain", new Vector4(sky.Rain, sky.Puddles, sky.Drip, sky.Steam));
        Shader.SetGlobalVector("_RainEye", new Vector4(at.x, at.y, at.z, Shader.GetGlobalVector("_RainEye").w));
        Shader.SetGlobalVector("_Spell", new Vector4((float)(Day.Clock - spell.Start), spell.Long, spell.Strength, sky.Steam));
        Debug.Log($"EYES rain {sky.Rain:0.00} wet {sky.Wet:0.00} puddles {sky.Puddles:0.00} sun {sky.Sun:0.000}");
    }
}
