using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;

/// The small land of Land.cs: every place can be walked to on the paths, old journeys land on dry ground, and pictures of it all in Logs/land.
/// Tools/unity.sh LandCheck.Run "LAND CHECKED ok"
public static class LandCheck
{
    static Terrain ground;
    static Transform player;
    static float Y(Vector2 p) => ground.SampleHeight(new Vector3(p.x, 0, p.y)) + ground.transform.position.y;
    static Vector3 On(Vector2 p, float up = 1.65f) => new(p.x, Mathf.Max(0, Y(p)) + up, p.y);
    static Vector2 Flat(Vector3 p) => new(p.x, p.z);

    static void Open()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        player = GameObject.Find("Player").transform;
        Physics.SyncTransforms();
        Directory.CreateDirectory("Logs/land");
    }

    /// The paths from the camp as PlacesBuilder lays them, on the finished ground.
    internal static Dictionary<string, List<Vector2>> Paths()
    {
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        player = GameObject.Find("Player").transform;
        var data = ground.terrainData;
        const int n = 2049;
        var fine = data.GetHeights(0, 0, data.heightmapResolution, data.heightmapResolution);
        int per = (data.heightmapResolution - 1) / (n - 1);
        var h = new float[n, n];
        for (int z = 0; z < n; z++) for (int x = 0; x < n; x++) h[z, x] = fine[z * per, x * per];
        var camp = Flat(player.position);
        var before = PlacesBuilder.Ways(h, camp, 50, out _);
        return PlacesBuilder.Goals(camp).ToDictionary(g => g.name, g => { var l = PlacesBuilder.Trace(before, g.at, n); l.Reverse(); return l; });
    }

    public static void Run()
    {
        Open();
        var log = new StringWriter();
        bool good = true;
        void Must(bool ok, string what) { good &= ok; log.WriteLine((ok ? "ok    " : "WRONG ") + what); }

        // --- on foot, with the player's own body
        var start = player.position;
        var body = player.GetComponent<CharacterController>();
        foreach (var (name, line) in Paths())
        {
            body.enabled = false; player.position = start; body.enabled = true;
            float time = 0, fall = 0, steepest = 0, metres = 0;
            int stuck = 0;
            for (int i = 1; i < line.Count; i++)
            {
                float since = time, closest = float.MaxValue;
                float step = (line[i] - line[i - 1]).magnitude, rise = Mathf.Abs(Y(line[i]) - Y(line[i - 1])) / step;
                metres += step; steepest = Mathf.Max(steepest, rise);
                while (true)
                {
                    var to = line[i] - Flat(player.position);
                    if (to.magnitude < 0.8f) break;
                    if (to.magnitude < closest - 0.1f) (closest, since) = (to.magnitude, time);
                    if (time - since > 2.5f)
                    {
                        stuck++;
                        log.WriteLine($"      {name}: stuck at {player.position}, touching {string.Join(", ", Physics.OverlapCapsule(player.position + Vector3.up * 0.4f, player.position + Vector3.up * 1.4f, 0.55f).Select(c => c.name))}");
                        body.enabled = false; player.position = On(line[i], 0.1f); body.enabled = true;
                        break;
                    }
                    float up = Mathf.Clamp01(rise), pace = 2.4f * (1 - 0.35f * up) / Mathf.Sqrt(1 + up * up);
                    fall = body.isGrounded ? -2 : fall - 9.81f / 30;
                    body.Move(new Vector3(to.normalized.x * pace, fall, to.normalized.y * pace) / 30);
                    time += 1 / 30f;
                }
            }
            Must(line.Count > 1 && stuck == 0, $"on foot to the {name}: {metres:0} m, {time / 60:0.0} min, steepest {Mathf.Atan(steepest) * Mathf.Rad2Deg:0} deg, stuck {stuck}");
            File.WriteAllLines($"Logs/land/way-{name}.txt", line.Where((_, i) => i % 5 == 0 || i == line.Count - 1).Select(p => $"new({p.x:0}, {p.y:0}),"));
        }
        body.enabled = false; player.position = start; body.enabled = true;

        // --- journeys saved on the first land
        int wet = 0, steep = 0, asked = 0;
        for (float z = -1900; z <= 1900; z += 38)
            for (float x = -1900; x <= 1900; x += 38)
            {
                if (Landscape.FirstShore(x, z) < 3) continue;
                asked++;
                var to = Land.At(new Vector3(x, 0, z), ground);
                Land.At(new Vector3(x, 0, z), out bool same);
                if (same) continue;
                if (Y(Flat(to)) < 0.2f) wet++;
                if (Mathf.Abs(to.x) > Landscape.Size / 2 - 30 || Mathf.Abs(to.z) > Landscape.Size / 2 - 30) steep++;
            }
        Must(wet == 0 && steep == 0, $"of {asked} dry places on the first land {wet} come to lie in the water and {steep} beyond the edge");
        int lake = 0, dry = 0;
        for (float z = -1900; z <= 1900; z += 38)
            for (float x = -1900; x <= 1900; x += 38)
                if (Landscape.FirstShore(x, z) < -15) { lake++; if (Y(Flat(Land.At(new Vector3(x, 0, z), out _))) > -0.8f) dry++; }
        log.WriteLine($"      of {lake} places on the first lake {dry} are dry now: a boat left there lies at the camp again");
        foreach (var (what, first, now) in new[]
        {
            ("the camp", new Vector2(1036, 52), new Vector2(1036, 52)), ("the island", new Vector2(644.5f, -106.5f), Island.Centre + new Vector2(4.5f, 3.5f)), ("the pass", new Vector2(985, 1092), Sites.Pass),
            ("the hut", new Vector2(180, 1254), Sites.Hut), ("the summit", new Vector2(-112, 1808), Sites.Summit), ("the tarn's camp", new Vector2(-327, 1786), TarnBuilder.Camp),
            ("the low camp in the wall", new Vector2(66, 1663), Flat(WallBuilder.Camps[0].at)), ("the hot spring", new Vector2(1020, -1166), Basins.Centre), ("the falls", new Vector2(1018, -811), Brook.Foot),
        })
        {
            var to = Land.At(new Vector3(first.x, 0, first.y), out bool same);
            Must(same && (Flat(to) - now).magnitude < 0.01f, $"{what} of an old journey is {what} still, {to}");
        }

        // --- in sight
        var eye = On(Flat(start));
        void See(string what, Vector3 at)
        {
            bool blocked = Physics.Linecast(eye, at, out var hit, ~0, QueryTriggerInteraction.Ignore) && (hit.point - at).magnitude > 12;
            log.WriteLine($"      from the camp {what} {(blocked ? $"is hidden by {hit.collider.name} at {hit.point}" : "is in sight")}, {(at - eye).magnitude:0} m");
        }
        See("the brook's mouth", On(Brook.Mouth, 1)); See("the bay", On(Sites.Bay, 6)); See("the falls' lip", new Vector3(Brook.Foot.x + Brook.Face.x * 3, Brook.Lip - 4, Brook.Foot.y + Brook.Face.y * 3)); See("the hut's lamp", GameObject.Find("Hut").transform.position + Vector3.up * 2.5f);
        See("the spring's steam", new Vector3(Basins.Centre.x, Basins.Main.Level + 40, Basins.Centre.y)); See("the bent tree", On(Sites.BentTree, 6)); See("the summit", On(Sites.Summit, 1));
        Must(Shown(eye) > 0.6f, $"the brook's water shows from the camp over {Shown(eye) * 100:0} % of its fan");

        File.WriteAllText("Logs/land/check.txt", log.ToString());
        Debug.Log("LAND\n" + log + $"LAND CHECKED {(good ? "ok" : "WRONG")}");
    }

    /// How much of the brook's water on its fan is to be seen from a place over the bare ground: a bank 6 cm too high hides all of it. Trees and stones do not count.
    static float Shown(Vector3 eye)
    {
        int seen = 0, all = 0;
        foreach (var k in Brook.Down)
        {
            if (k.fan < 1) continue;
            all++;
            var at = new Vector3(k.at.x, k.level + 0.03f, k.at.y);
            bool free = true;
            for (float m = k.half; m < (eye - at).magnitude - 5 && free; m++) { var p = Vector3.MoveTowards(at, eye, m); free = Y(Flat(p)) < p.y; }
            if (free) seen++;
        }
        return seen / (float)all;
    }

    /// The ground against that of a world built on the first land, put in Assets/Compare/OldGround.asset for this only.
    public static void Compare()
    {
        Open();
        var log = new StringWriter();
        var old = UnityEditor.AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/Compare/OldGround.asset");
        var data = ground.terrainData;
        int n = data.heightmapResolution, half = n / 2;
        log.WriteLine($"{old.heightmapResolution} {old.size} {n} {data.size}");
        var was = old.GetHeights(0, 0, n, n); var now = data.GetHeights(0, 0, n, n);
        void See(string name, Vector2 move, float lift, int x0, int x1, int z0, int z1)
        {
            float most = 0, sum = 0; int count = 0, off = 0; Vector2 at = default, low = Vector2.one * 9999, top = -low;
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    float d = (now[z + half + (int)move.y, x + half + (int)move.x] - was[z + half, x + half]) * Landscape.Height - lift;
                    count++; sum += Mathf.Abs(d);
                    if (Mathf.Abs(d) > 0.1f) { off++; low = Vector2.Min(low, new Vector2(x, z)); top = Vector2.Max(top, new Vector2(x, z)); }
                    if (Mathf.Abs(d) > Mathf.Abs(most)) (most, at) = (d, new Vector2(x, z));
                }
            log.WriteLine($"{name}: most {most:0.00} m at {at} of the first land, mean {sum / count:0.000}, {off} of {count} off by 0.1 m, within {low} to {top}");
        }
        See("wall", Land.North, 0, -100, 200, 1560, 1700); See("wall's north", Land.North, 0, -200, 100, 1800, 1960); See("summit", Land.North, 0, -140, -80, 1780, 1850); See("tarn", Land.North, 0, -480, -240, 1700, 1930); See("foot", Land.North, 0, 0, 80, 1440, 1520);
        See("hut", Land.North, 0, 150, 210, 1225, 1285); See("pond", Land.North, 0, 440, 560, 1430, 1520); See("pass", Land.Gap, 0, 960, 1010, 1040, 1120); See("brook", Land.Stream, 0, 740, 980, -740, -490); See("falls", Land.Stream, 0, 980, 1060, -850, -760); See("spring", Land.Warm, Land.WarmLift, 1002, 1038, -1184, -1148);
        See("shore", Vector2.zero, 0, 960, 1090, -40, 400);
        for (int z = 1980; z >= 1460; z -= 20) // the wall and, to its west, the tarn
        {
            log.Write($"{z} ");
            for (int x = -490; x <= 230; x += 20)
            {
                float most = 0;
                for (int b = 0; b < 20; b++) for (int a = 0; a < 20; a++) most = Mathf.Max(most, Mathf.Abs(now[z + b + half - 440, x + a + half + 440] - was[z + b + half, x + a + half]) * Landscape.Height);
                log.Write($" {most,5:0.0}");
            }
            log.WriteLine();
        }
        File.WriteAllText("Logs/land/compare.txt", log.ToString());
        Debug.Log("LAND COMPARED\n" + log);
    }

    /// The older checks that walk or measure on the ground, in one run: Tools/unity.sh LandCheck.Others "OTHERS CHECKED". Read their words in the log.
    public static void Others()
    {
        foreach (var (name, check) in new (string, System.Action)[] { ("wall", WallCheck.Walk), ("tarn", TarnCheck.Walk), ("buried", BuriedCheck.Saves), ("shallows", ShallowsCheck.Ask), ("spring", FixesCheck.Spring), ("ledge", FixesCheck.Ledge) })
            try { Debug.Log("OTHER " + name); check(); }
            catch (System.Exception e) { Debug.LogError($"OTHER {name} broke: {e}"); }
        Debug.Log("OTHERS CHECKED");
    }

    // At most five pictures in one run: memory is only freed between runs.
    public static void Above() => Shoot("above", "above-near", "brook-from-camp", "brook-path", "mouth");
    public static void Near() => Shoot("bay", "boat", "falls", "spring", "mountains");
    public static void Far() => Shoot("pass", "pond", "hut", "foot", "summit");
    /// Those named in Logs/land/shots.txt.
    public static void Some() => Shoot(File.ReadAllText("Logs/land/shots.txt").Split(new[] { ' ', '\n' }, System.StringSplitOptions.RemoveEmptyEntries));

    static void Shoot(params string[] names)
    {
        Open();
        UnityEditor.ShaderUtil.allowAsyncCompilation = false;
        const BindingFlags hidden = (BindingFlags)36;
        var cover = Object.FindAnyObjectByType<GroundCover>();
        typeof(GroundCover).GetMethod("Start", hidden).Invoke(cover, null);
        var grow = typeof(GroundCover).GetMethod("LateUpdate", hidden);
        var cam = Camera.main;
        var rt = cam.targetTexture = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        var camp = Flat(player.position);
        var brook = Paths()["brook"];
        Vector3 At(Vector2 p, float up) => On(p, up);
        foreach (var name in names)
        {
            var (from, to, lens) = name switch
            {
                "above" => (new Vector3(500, 2600, -1500), new Vector3(600, 0, 400), 50f),
                "above-near" => (new Vector3(1250, 420, 420), new Vector3(930, 0, -90), 55),
                "brook-from-camp" => (At(camp, 1.65f), At(Brook.Mouth, 1), 60),
                "brook-path" => (At(brook[brook.Count / 3], 1.65f), At(brook[brook.Count * 2 / 3], 0.5f), 65),
                "mouth" => (At(brook[^12], 1.65f), At(Brook.Mouth, 0), 65),
                "bay" => (At(new Vector2(1013, 394), 1.65f), new Vector3(975, 2, 345), 65),
                "boat" => (At(camp, 1.65f), GameObject.Find("Boat").transform.position, 65),
                "tarn" => (At(TarnBuilder.Camp, 1.65f), new Vector3(Tarn.Centre.x, Tarn.Level + 6, Tarn.Centre.y), 75),
                "falls" => (At(Brook.Place(9.5f, 26), 1.8f), At(Brook.Place(0, 4), 12), 70),
                "spring" => (At(Basins.Place(-9, -9), 2.4f), At(Basins.Centre, 0.3f), 65),
                "mountains" => (At(camp, 1.65f), At(Sites.Summit, -300), 70),
                "pass" => (At(Sites.BentTree + new Vector2(-1, -3), 1.65f), new Vector3(Land.Lake.x, 0, Land.Lake.y), 70),
                "pond" => (At(Sites.Pond + new Vector2(-25, -5), 1.9f), At(Sites.Pond + new Vector2(12, 4), 5), 65),
                "hut" => (At(Sites.Hut + new Vector2(14, -16), 1.8f), At(Sites.Hut, 2), 65),
                "foot" => (At(Sites.Foot + new Vector2(1, -25), 1.65f), At(Sites.Foot, 40), 70),
                "summit" => (At(Sites.Summit + new Vector2(16, -16), 40), new Vector3(Land.Lake.x, 0, Land.Lake.y), 65),
                _ => (At(new Vector2(-40, 281), 1.65f), At(camp, 0), 60), // from the west shore
            };
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            cam.fieldOfView = lens;
            Object.FindAnyObjectByType<Day>().Show(name == "falls" ? 16.8f : 10.5f); // the fall looks north-west
            Object.FindAnyObjectByType<Trees>().Spawn();
            for (int i = 0; i < 28; i++) { grow.Invoke(cover, null); MirrorBuilder.Fresh(); cam.Render(); } // or the sky's soft light is missing
            RenderTexture.active = rt;
            image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            File.WriteAllBytes($"Logs/land/{name}.png", image.EncodeToPNG());
        }
        Debug.Log("LAND SHOT");
    }
}
