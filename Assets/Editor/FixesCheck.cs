using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Checks for the fixes: the walk onto the ledge behind the fall, in the saved scene, without a build.
public static class FixesCheck
{
    /// The whole world anew and saved, then the walk.
    public static void Build()
    {
        WorldBuilder.Build();
        Ledge();
    }

    /// The stream anew in the saved scene, as StreamBuilder.Again does but without building a player, then the walk.
    public static void Again()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        Object.DestroyImmediate(GameObject.Find("Stream"));
        var player = GameObject.Find("Player");
        if (player.TryGetComponent<Dipper>(out var dipper)) Object.DestroyImmediate(dipper);
        StreamBuilder.Add(player, GameObject.Find("Ground").GetComponent<Terrain>());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Ledge();
    }

    public static void Ledge()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        BehindFall();
    }

    /// In the open scene, whatever has been rebuilt in it.
    internal static void BehindFall()
    {
        Physics.SyncTransforms();
        var player = GameObject.Find("Player");
        var body = player.GetComponent<CharacterController>();
        var log = new StringWriter();
        log.WriteLine($"body r {body.radius} h {body.height} step {body.stepOffset} slope {body.slopeLimit} skin {body.skinWidth}");
        Vector2 At(Vector3 p) => new(p.x, p.z);
        foreach (int side in new[] { 1, -1 })
        {
            // The ground along the way, as the feet find it.
            for (float r = 18; r >= 0; r -= 0.5f)
            {
                float o = r > 14 ? Mathf.Lerp(5.8f, 11, (r - 14) / 3) : r > 11 ? Mathf.Lerp(3.6f, 5.8f, (r - 11) / 3) : r > 8 ? Mathf.Lerp(0.6f, 3.6f, (r - 8) / 3) : r > 4 ? Mathf.Lerp(-1, 0.6f, (r - 4) / 4) : -1.1f;
                var p = Brook.Place(side * r, o);
                var hits = Physics.RaycastAll(new Vector3(p.x, Brook.Floor + 12, p.y), Vector3.down, 16).OrderBy(h => h.distance).Take(3);
                log.WriteLine($"{(side > 0 ? "R" : "L")} r {r:0.0} o {o:0.0}: " + string.Join(" | ", hits.Select(h => $"{h.point.y - Brook.Floor:0.00} {Vector3.Angle(h.normal, Vector3.up):0}deg {h.collider.name}")));
            }
            body.enabled = false;
            var s = Brook.Place(side * 18, 17);
            player.transform.position = new Vector3(s.x, Brook.Floor + 8, s.y);
            body.enabled = true;
            Physics.SyncTransforms();
            body.Move(Vector3.down * 10);
            foreach (var (r, o) in new[] { (17f, 11f), (14f, 5.8f), (11, 3.6f), (8, 0.6f), (4, -1), (0, -1.2f) })
            {
                var to = Brook.Place(side * r, o);
                float left = 0;
                for (int i = 0; i < 900 && (left = (to - At(player.transform.position)).magnitude) > 0.4f; i++)
                {
                    var way = (to - At(player.transform.position)).normalized * 2.4f;
                    body.Move(new Vector3(way.x, -5, way.y) * (1 / 60f));
                }
                var here = player.transform.position;
                var local = Brook.Local(At(here));
                string what = "";
                if (left > 0.4f)
                {
                    var dir = new Vector3(to.x - here.x, 0, to.y - here.y).normalized;
                    var c = here + body.center;
                    if (Physics.CapsuleCast(c + Vector3.up * (body.height / 2 - body.radius), c - Vector3.up * (body.height / 2 - body.radius), body.radius * 0.95f, dir, out var hit, 1, ~0, QueryTriggerInteraction.Ignore))
                        what = $" blocked by {hit.collider.name} at {hit.point.y - Brook.Floor:0.00} above pool, normal {Vector3.Angle(hit.normal, Vector3.up):0}deg, local {Brook.Local(At(hit.point))}";
                }
                log.WriteLine($"{(side > 0 ? "R" : "L")} to ({r},{o}): {left:0.0} short at local {local} y {here.y - Brook.Floor:0.00}{what}");
            }
        }
        File.WriteAllText("Logs/ledge.txt", log.ToString());
        Debug.Log("LEDGE CHECKED\n" + log);
    }

    /// Whether what the angler takes for the ground at the hot spring is the rock one sees, and not the terrain under it.
    public static void Spring()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        Physics.SyncTransforms();
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        float worstTerrain = 0;
        var off = new System.Collections.Generic.List<float>();
        for (float x = -11; x <= 11; x += 0.37f)
            for (float z = -11; z <= 11; z += 0.37f)
            {
                var p = Basins.Centre + new Vector2(x, z);
                if (!Physics.Raycast(new Vector3(p.x, Basins.Main.Level + 30, p.y), Vector3.down, out var hit, 60, ~(1 << Bather.Water), QueryTriggerInteraction.Ignore) || !hit.collider.name.StartsWith("rock warm")) continue;
                float terrain = ground.SampleHeight(new Vector3(p.x, 0, p.y)) + ground.transform.position.y;
                off.Add(Mathf.Abs(Basins.Seen(p, terrain) - hit.point.y));
                worstTerrain = Mathf.Max(worstTerrain, hit.point.y - terrain);
            }
        // The model is a grid of 12.5 cm: on sharp rims it cuts corners, so the tail is looked at, not the worst point.
        off.Sort();
        float mean = off.Average(), most = off[(int)(off.Count * 0.95f)];
        string line = $"spring ground: {off.Count} points on the rock, new ground off by {mean:0.000} m on average, {most:0.000} for 95 %, {off[^1]:0.00} at most; the terrain was up to {worstTerrain:0.00} m below, {(off.Count > 100 && mean < 0.03f && most < 0.1f ? "ok" : "FAILED")}";
        File.WriteAllText("Logs/spring-ground.txt", line);
        Debug.Log("SPRING GROUND CHECKED " + line);
    }

    /// What lies under the pale straight lines in WallCheck's far-low picture (1600 x 900, pixels from the top left).
    public static void Lines()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        foreach (var c in GameObject.Find("North wall").GetComponentsInChildren<MeshCollider>(true)) c.enabled = true;
        Physics.SyncTransforms();
        var cam = Camera.main;
        cam.targetTexture = new RenderTexture(1600, 900, 24);
        Vector3 from = WallBuilder.North(75, 520, 1560), to = WallBuilder.North(70, 500, 1650);
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
        cam.fieldOfView = 70;
        var log = new StringWriter();
        foreach (var (x, y) in new[] { (650, 470), (700, 470), (760, 470), (700, 462), (700, 478), (870, 540), (900, 570), (700, 300), (850, 300), (700, 385), (900, 385), (650, 520), (650, 420) })
        {
            var ray = cam.ScreenPointToRay(new Vector3(x, 900 - y, 0));
            var hits = Physics.RaycastAll(ray, 400).OrderBy(h => h.distance).Take(2);
            log.WriteLine($"({x},{y}): " + string.Join(" | ", hits.Select(h => $"{h.collider.name} at {h.point} {h.distance:0.0} m, up {Vector3.Angle(h.normal, Vector3.up):0}deg")));
        }
        File.WriteAllText("Logs/lines.txt", log.ToString());
        Debug.Log("LINES PROBED\n" + log);
    }

    static Camera cam;
    static RenderTexture rt;

    static void Shot(string name, Vector3 from, Vector3 to, float lens = 55, System.Action each = null)
    {
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
        cam.fieldOfView = lens;
        cam.targetTexture = rt;
        Object.FindAnyObjectByType<Trees>().Spawn();
        Object.FindAnyObjectByType<Day>().Show(13);
        for (int i = 0; i < 30; i++) { each?.Invoke(); cam.Render(); }
        RenderTexture.active = rt;
        var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        Directory.CreateDirectory("Logs/water");
        File.WriteAllBytes($"Logs/water/{name}.jpg", image.EncodeToJPG(88));
        Object.DestroyImmediate(image);
    }

    /// Rings of rising fish on the brook, a ring on the lake in a wind with and without the boost, and the trickle into the tarn.
    public static void Water()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        Physics.SyncTransforms();
        cam = Camera.main;
        rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        // On whatever is uppermost: the tarn's shore is rock laid over the terrain.
        Vector3 On(Vector2 p, float up) => new(p.x, Mathf.Max(ground.SampleHeight(new Vector3(p.x, 0, p.y)) + ground.transform.position.y, Physics.Raycast(new Vector3(p.x, 1500, p.y), Vector3.down, out var hit, 1600) ? hit.point.y : -99) + up, p.y);

        // The brook: three rises at different ages in a pool, seen from 7 m up the bank.
        var k = Brook.Down.Where(n => n.s > 200 && n.s < 380 && n.deep > 0.45f).OrderByDescending(n => n.deep).First();
        var across = new Vector2(-k.along.y, k.along.x);
        var rings = new Vector4[8];
        var force = new float[8];
        for (int i = 0; i < 8; i++) rings[i].z = -1;
        var spots = new[] { (0f, 0f, 0.5f, 1f), (1.5f, -0.3f, 1.4f, 1), (-0.8f, 0.4f, 2.4f, 0.45f) };
        for (int i = 0; i < spots.Length; i++) { var c = k.at + k.along * spots[i].Item1 + across * spots[i].Item2; rings[i] = new Vector4(c.x, c.y, spots[i].Item3, 1.2f); force[i] = spots[i].Item4; }
        Shader.SetGlobalVectorArray("_RiseRings", rings);
        Shader.SetGlobalFloatArray("_RiseForce", force);
        var water = new Vector3(k.at.x, k.level, k.at.y);
        var eye = On(k.at + across * (k.half + 6.5f) - k.along * 2, 1.65f);
        Shot("brook-rises", eye, water);
        for (int i = 0; i < 8; i++) rings[i].z = -1;
        Shader.SetGlobalVectorArray("_RiseRings", rings);
        Shot("brook-plain", eye, water);

        // The lake in a strong wind: on the left a ring as before, on the right as it is now drawn, both 7 m out.
        var lake = Object.FindAnyObjectByType<Angler>().water;
        lake.largeWindSpeed = lake.ripplesWindSpeed = Wind.Speed * 1.8f;
        var life = Object.FindAnyObjectByType<Wildlife>();
        // Where a new journey starts: on the east shore, looking out west.
        var from = GameObject.Find("Player").transform.position + Vector3.up * 1.65f;
        var out_ = Enumerable.Range(0, 32).Select(a => Quaternion.Euler(0, a * 11.25f, 0) * Vector3.forward).OrderBy(d => ground.SampleHeight(from + d * 7) + ground.transform.position.y).First();
        foreach (var (side, height, reach) in new[] { (-2f, 0.055f, 1.6f), (2f, 0.055f * (1 + 1.6f), 1.6f * 1.25f) })
        {
            var d = new GameObject("Ring try").AddComponent<UnityEngine.Rendering.HighDefinition.WaterDecal>();
            d.material = life.ring; d.resolution = new Vector2Int(256, 256);
            d.transform.position = from + out_ * 7 + new Vector3(0, 0, side);
            d.transform.position = new Vector3(d.transform.position.x, 0, d.transform.position.z);
            float wide = Mathf.Lerp(0.25f, reach, 0.6f) * 2;
            d.regionSize = new Vector2(wide, wide);
            d.amplitude = height * 0.7f;
        }

        // The snowmelt into the tarn: from the shore by the camp, and close from the water in front of it, with the stir where it enters.
        var rill = Object.FindAnyObjectByType<Rill>();
        var mouth = rill.transform.position;
        var course = GameObject.Find("Rill water").GetComponent<MeshRenderer>().bounds;
        foreach (var surface in Object.FindObjectsByType<UnityEngine.Rendering.HighDefinition.WaterSurface>()) surface.decalRegionAnchor = cam.transform;
        life.Begin();
        var walker = GameObject.Find("Player").transform;
        void Stir() { rill.SendMessage("Update"); life.Tick(1 / 20f); }
        void Stand(Vector3 eye) { walker.position = eye - Vector3.up * 1.65f; Physics.SyncTransforms(); } // rings are drawn only near the feet; the camera hangs from them
        var camp = new Vector3(Tarn.Way[^1].x, Tarn.Level, Tarn.Way[^1].y);
        var inward = new Vector3(Tarn.Centre.x, Tarn.Level, Tarn.Centre.y) - camp;
        for (int i = 0; i < 300 && Tarn.Out(new Vector2(camp.x, camp.z)) > 0.5f; i++) camp += inward.normalized * 0.5f;
        Stand(camp + Vector3.up * 1.65f);
        Shot("rill-shore", camp + Vector3.up * 1.65f, course.center + Vector3.down * 1.5f, 40, Stir);
        var into = mouth - course.center; into.y = 0; into.Normalize();
        Stand(mouth + into * 4 + Vector3.up * 1.5f);
        Shot("rill-near", mouth + into * 4 + Vector3.up * 1.5f, course.center + Vector3.down * 1.2f, 60, Stir);
        // Is the pale plate the snow mirrored in the water? (a) without screen-space reflection, (b) with the snow painted over, (c) pitched up and down.
        Vector3 nearEye = mouth + into * 4 + Vector3.up * 1.5f, nearAt = course.center + Vector3.down * 1.2f;
        var mirrors = Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None).Select(v => v.profile.TryGet(out UnityEngine.Rendering.HighDefinition.ScreenSpaceReflection r) ? r : null).Where(r => r).ToArray();
        foreach (var r in mirrors) r.enabled.Override(false);
        Shot("rill-near-a-nossr", nearEye, nearAt, 60, Stir);
        foreach (var r in mirrors) r.enabled.Override(true);
        var look = Quaternion.LookRotation(nearAt - nearEye);
        foreach (float pitch in new[] { -10f, 10f }) Shot($"rill-near-c-pitch{(pitch < 0 ? "up" : "down")}", nearEye, nearEye + look * Quaternion.Euler(pitch, 0, 0) * Vector3.forward, 60, Stir);
        {
            var snowy = GameObject.Find("Ground").GetComponent<Terrain>().terrainData;
            int res = snowy.alphamapResolution, x0 = Mathf.RoundToInt((mouth.x - 40 + Landscape.Size / 2) / snowy.size.x * res), z0 = Mathf.RoundToInt((mouth.z - 40 + Landscape.Size / 2) / snowy.size.z * res), n = Mathf.RoundToInt(80 / snowy.size.x * res);
            var paint = snowy.GetAlphamaps(x0, z0, n, n);
            var kept = (float[,,])paint.Clone();
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { paint[j, i, 2] += paint[j, i, 4]; paint[j, i, 4] = 0; } // snow to dark rock
            snowy.SetAlphamaps(x0, z0, paint);
            Shot("rill-near-b-nosnow", nearEye, nearAt, 60, Stir);
            snowy.SetAlphamaps(x0, z0, kept);
        }
        foreach (var d in Object.FindObjectsByType<UnityEngine.Rendering.HighDefinition.WaterDecal>(FindObjectsSortMode.None)) if (d.name == "Ring") d.gameObject.SetActive(false);
        Shot("rill-near-norings", mouth + into * 4 + Vector3.up * 1.5f, course.center + Vector3.down * 1.2f, 60);
        var groundSkin = GameObject.Find("Ground").GetComponent<Terrain>().materialTemplate;
        var shape = groundSkin.GetTexture("_GroundShape");
        groundSkin.SetTexture("_GroundShape", Texture2D.whiteTexture);
        Shot("rill-near-open", mouth + into * 4 + Vector3.up * 1.5f, course.center + Vector3.down * 1.2f, 60, Stir);
        groundSkin.SetTexture("_GroundShape", shape);
        Debug.Log($"WETNESS {Shader.GetGlobalFloat("_Wetness")} rain eye {Shader.GetGlobalVector("_RainEye")}");
        float wetness = Shader.GetGlobalFloat("_Wetness");
        Shader.SetGlobalFloat("_Wetness", 0);
        Shot("rill-near-dry", mouth + into * 4 + Vector3.up * 1.5f, course.center + Vector3.down * 1.2f, 60, Stir);
        Shader.SetGlobalFloat("_Wetness", wetness);
        var tarnWater = GameObject.Find("Tarn water");
        tarnWater.SetActive(false);
        Shot("rill-near-nowater", mouth + into * 4 + Vector3.up * 1.5f, course.center + Vector3.down * 1.2f, 60, Stir);
        tarnWater.SetActive(true);
        var land = GameObject.Find("Ground").GetComponent<Terrain>();
        land.drawHeightmap = false;
        Shot("rill-near-noground", mouth + into * 4 + Vector3.up * 1.5f, course.center + Vector3.down * 1.2f, 60, Stir);
        land.drawHeightmap = true;
        Debug.Log("WATER SHOT");
    }

    /// What lies under the pale band in the foreground of rill-near.jpg: colliders hit, and every renderer whose bounds the ray passes.
    public static void Band()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        Physics.SyncTransforms();
        var cam = Camera.main;
        cam.targetTexture = new RenderTexture(1600, 900, 24);
        var mouth = Object.FindAnyObjectByType<Rill>().transform.position;
        var course = GameObject.Find("Rill water").GetComponent<MeshRenderer>().bounds;
        var into = mouth - course.center; into.y = 0; into.Normalize();
        var from = mouth + into * 4 + Vector3.up * 1.5f;
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(course.center + Vector3.down * 1.2f - from));
        cam.fieldOfView = 60;
        var log = new StringWriter();
        var all = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        foreach (var (x, y) in new[] { (300, 820), (600, 780), (800, 740), (300, 690), (600, 690), (1200, 800) })
        {
            var ray = cam.ScreenPointToRay(new Vector3(x, 900 - y, 0));
            var hits = Physics.RaycastAll(ray, 30).OrderBy(h => h.distance).Take(2).Select(h => $"{h.collider.name} {h.distance:0.0} m y {h.point.y - Tarn.Level:0.00}");
            var boxes = all.Where(r => r.enabled && r.gameObject.activeInHierarchy && r.bounds.IntersectRay(ray, out float d) && d < 30).Select(r => { r.bounds.IntersectRay(ray, out float d); return (r, d); }).OrderBy(t => t.d).Take(6).Select(t => $"{t.r.name} ({t.r.GetType().Name}, {t.r.sharedMaterial?.name}) {t.d:0.0}");
            log.WriteLine($"({x},{y}) hits: {string.Join(" | ", hits)}\n   bounds: {string.Join(" | ", boxes)}");
        }
        log.WriteLine($"camera at {from}, {from.y - Tarn.Level:0.00} over the tarn");
        var spot = Physics.Raycast(cam.ScreenPointToRay(new Vector3(300, 80, 0)), out var at, 30) ? at.point : from;
        foreach (var c in Object.FindObjectsByType<Component>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string kind = c.GetType().Name;
            if (!(kind.Contains("Water") || kind.Contains("Decal") || kind.Contains("Excluder") || kind.Contains("Calm") || kind.Contains("Shallows"))) continue;
            float d = Vector3.Distance(c.transform.position, spot);
            var b = c is Renderer r ? r.bounds : new Bounds(c.transform.position, c.transform.lossyScale);
            if (d < 25 || b.SqrDistance(spot) < 4) log.WriteLine($"  {kind} on {c.name} at {c.transform.position} scale {c.transform.lossyScale}, {d:0.0} m from the band at {spot}");
        }
        File.WriteAllText("Logs/band.txt", log.ToString());
        Debug.Log("BAND PROBED");
    }

    /// Terrain heights over the tarn level round the pale band at the gully's mouth, 1 m apart, with Tarn.Out.
    public static void Shelf()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        var log = new StringWriter();
        var mid = new Vector2(-352.6f, 1836.8f) + Land.North;
        for (int z = 6; z >= -6; z--)
        {
            var row = new System.Text.StringBuilder($"z{z,3}: ");
            for (int x = -8; x <= 8; x++)
            {
                var p = mid + new Vector2(x, z);
                float y = ground.SampleHeight(new Vector3(p.x, 0, p.y)) + ground.transform.position.y - Tarn.Level;
                row.Append($"{y,6:0.00}/{Tarn.Out(p),5:0.0} ");
            }
            log.WriteLine(row);
        }
        File.WriteAllText("Logs/shelf.txt", log.ToString());
        Debug.Log("SHELF READ");
    }

    /// The dancing column of midges from the bank, 5, 15 and 30 m off, with the guide's outline, and a strip of eight pictures 0.1 s apart. Logs/midges/.
    /// Tools/unity.sh FixesCheck.MidgesDusk "MIDGES SHOT"
    public static void MidgesNoon() => Midges(12);
    public static void MidgesDusk() => Midges(18.6f);
    public static void MidgesNight() => Midges(22.5f);
    public static void MidgesLantern() => Midges(22.5f, true);

    /// What one who has the guide off sees from 5 m, and the same with its mark: in the last light, and by a lantern set down at the water.
    public static void MidgesLate() => Midges(19.5f, false, true);
    public static void MidgesDark() => Midges(21, false, true);

    static void Midges(float hour, bool lanternOnly = false, bool near = false)
    {
        var made = WildlifeBuilder.Midge(); // the saved scene may be older
        AssetDatabase.SaveAssetIfDirty(made);
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        Physics.SyncTransforms();
        const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        double clock = hour;
        while (Weather.At(clock).Rain > 0 || Weather.At(clock).Sun < 0.7f || (hour == 18.6f || near && hour < 21) && Hatches.Now(clock, 0) != Insect.Midge) clock += 24;
        Save.Clock = () => clock;
        Wildlife.Hour = () => hour;
        Object.FindAnyObjectByType<Day>().Show(clock);
        cam = Camera.main;
        var player = GameObject.Find("Player");
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        float Y(Vector3 q) => ground.SampleHeight(q) + ground.transform.position.y;
        var shore = player.transform.position;
        while (Y(shore) > -0.05f) shore.x -= 0.2f;
        shore.y = 0;
        player.transform.position = new Vector3(shore.x + 1, Y(shore + Vector3.right), shore.z);
        Physics.SyncTransforms();
        foreach (var r in player.GetComponentsInChildren<Renderer>()) r.enabled = false;
        Object.FindAnyObjectByType<Trees>()?.Spawn();
        var camper = player.GetComponent<Camper>();
        camper.fire.Begin();
        typeof(Campfire).GetMethod("LightSmoke", Hidden).Invoke(camper.fire, new object[] { 0f }); // the sun as smoke and specks have it
        var guide = player.GetComponent<Guide>();
        guide.Begin();
        guide.Think();
        if (hour >= 21)
        {
            var lantern = player.GetComponent<Lantern>();
            lantern.Begin(camper);
            typeof(Lantern).GetMethod("Drop", Hidden).Invoke(lantern, new object[] { new Pose(new Vector3(shore.x + 0.3f, Y(shore + Vector3.right * 0.3f), shore.z), Quaternion.identity) });
            typeof(Lantern).GetMethod("Light", Hidden).Invoke(lantern, new object[] { true });
            typeof(Lamplight).GetField("checkedAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, -9f); // the guide has asked for it already, and the engine's clock stands still here
        }
        var life = Object.FindAnyObjectByType<Wildlife>();
        life.Begin();
        var midges = life.Get<global::Midges>();
        T Of<T>(string field) => (T)typeof(global::Midges).GetField(field, Hidden).GetValue(midges);
        var (middle, shown, called) = (Of<Vector3[]>("middle"), Of<float[]>("shown"), Of<float[]>("called"));
        for (int i = 0; i < 600; i++) life.Tick(1 / 60f); // they find their places by themselves
        Debug.Log($"MIDGES {hour} day {(int)(clock / 24)} {Hatches.Now(clock, 0)}: {string.Join(", ", middle.Select((m, c) => $"{Vector3.Distance(m, cam.transform.position):0.0} m at {shown[c]:0.0}"))}, lamp {Lamplight.At}, sunward {life.Sunward}");
        var own = middle[0];
        Directory.CreateDirectory("Logs/midges");
        const int W = 1920, H = 1080;
        rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = rt;
        var eye = player.transform.position + Vector3.up * 1.62f;
        // Each frame moves them on, as in play.
        void Frames(int n) { for (int i = 0; i < n; i++) { if (hour < 21 && !near) for (int c = 0; c < 3; c++) shown[c] = 1; life.Tick(1 / 60f); cam.Render(); } }
        void Aim(Vector3 at) => cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at + Vector3.up * 0.5f - eye));
        void Take(string name, bool words)
        {
            RenderTexture.active = rt;
            if (words) { Ink.Begin(W, H); guide.Draw(W, H); Ink.End(); }
            var image = new Texture2D(W, H, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            File.WriteAllBytes($"Logs/midges/{hour:0.0}-{name}.jpg", image.EncodeToJPG(92));
            RenderTexture.active = null;
        }
        void Outlined(string name)
        {
            called[0] = life.Now - 3;
            life.Tick(1 / 60f);
            guide.Settle(false);
            guide.Outline(false);
            Glow.Tick(1);
            guide.glow.enabled = true;
            Frames(4);
            Take(name, true);
            Glow.Clear();
            guide.glow.enabled = false;
        }
        if (hour > 21) { Aim(own); Frames(22); Take("lantern", false); Outlined("lantern-guide"); }
        if (near) // off the eye's middle, as one comes upon it: found, not looked at
        {
            var to = own - eye; to.y = 0;
            eye = own - to.normalized * 5; eye.y = Mathf.Max(Y(eye), 0) + 1.62f;
            player.transform.position = eye - Vector3.up * 1.62f;
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(Quaternion.Euler(0, 14, 0) * to.normalized + Vector3.down * 0.12f));
            Frames(22); Take("near", false); Outlined("near-guide");
            Debug.Log("MIDGES SHOT");
            return;
        }
        if (lanternOnly) { Debug.Log("MIDGES SHOT"); return; }
        foreach (float far in new[] { 5f, 15f, 30f })
        {
            middle[0] = new Vector3(eye.x - far, 0.9f, eye.z + far * 0.1f);
            (middle[1], middle[2]) = (new Vector3(eye.x - far - 5, 0.9f, eye.z + 6), new Vector3(eye.x - far - 8, 0.9f, eye.z - 7));
            Aim(middle[0]);
            Frames(22);
            Take($"{far:0}m", false);
            if (far == 15 && hour < 21) Outlined("15m-guide");
        }
        middle[0] = new Vector3(eye.x - 5, 0.9f, eye.z);
        Aim(middle[0]);
        Frames(12);
        const int Wide = 240, High = 540;
        var strip = new Texture2D(Wide * 8, High, TextureFormat.RGB24, false);
        for (int k = 0; k < 8; k++)
        {
            Frames(6);
            RenderTexture.active = rt;
            strip.ReadPixels(new Rect(W / 2 - Wide / 2, H / 2 - High / 2, Wide, High), Wide * k, 0);
            RenderTexture.active = null;
        }
        File.WriteAllBytes($"Logs/midges/{hour:0.0}-strip.jpg", strip.EncodeToJPG(94));
        Debug.Log("MIDGES SHOT");
    }
}
