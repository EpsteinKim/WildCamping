using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Looks at the tarn without playing.
public static class TarnCheck
{
    /// A shaded map with contours every 20 m around the summit and the raw heights, to Logs/tarn.
    public static void Map()
    {
        var data = AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/World/Ground.asset");
        Directory.CreateDirectory("Logs/tarn");
        const int w = 1500, d = 748;
        int x0 = -1100 + (int)Land.North.x, z0 = 1300 + (int)Land.North.y;
        float Y(float x, float z) => data.GetInterpolatedHeight(x / Landscape.Size + 0.5f, z / Landscape.Size + 0.5f) + Landscape.Bottom;
        var image = new Texture2D(w, d);
        var raw = new StringWriter();
        for (int z = 0; z < d; z++)
            for (int x = 0; x < w; x++)
            {
                float y = Y(x0 + x, z0 + z), gx = Y(x0 + x + 1, z0 + z) - y, gz = Y(x0 + x, z0 + z + 1) - y, steep = Mathf.Sqrt(gx * gx + gz * gz);
                float lit = Mathf.Clamp01((gx * 0.55f - gz * 0.55f + 0.65f) / Mathf.Sqrt(steep * steep + 1)) + 0.2f;
                var c = (steep < 0.45f ? new Color(0.5f, 0.75f, 0.4f) : steep < 1.1f ? new Color(0.75f, 0.7f, 0.5f) : new Color(0.75f, 0.45f, 0.4f)) * lit;
                if (Mathf.Floor(y / 100) != Mathf.Floor((y - steep) / 100)) c = Color.black; else if (Mathf.Floor(y / 20) != Mathf.Floor((y - steep) / 20)) c *= 0.6f;
                if ((x0 + x) % 100 == 0 || (z0 + z) % 100 == 0) c = Color.Lerp(c, Color.white, 0.35f);
                if ((new Vector2(x0 + x, z0 + z) - Sites.Summit).magnitude < 5) c = Color.red;
                c.a = 1;
                image.SetPixel(x, z, c);
                if (x % 20 == 0 && z % 20 == 0) raw.Write($"{y:0} {(x + 20 >= w ? "\n" : "")}");
            }
        File.WriteAllBytes("Logs/tarn/map.png", image.EncodeToPNG());
        File.WriteAllText("Logs/tarn/heights.txt", raw.ToString());
        Debug.Log("TARN MAPPED");
    }

    // At most five pictures in one run, for memory is only freed between runs.
    public static void ShootFar() => Shoot("start", "leaving", "fish");
    /// The one that lives only here, above a common char of the same weight.
    public static void ShootFish() => Shoot("fish");
    public static void ShootNear() => Shoot("shore", "headwall", "resting", "valley", "outlet");
    /// What one sees with the rod in hand, through the day.
    public static void ShootRod() => Shoot("rod-dawn", "rod-noon", "rod-evening", "wall-dawn", "wall-evening");

    static void Shoot(params string[] names)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        Vector3 On(float x, float z, float up = 1.65f) => new(x, ground.SampleHeight(new Vector3(x, 0, z)) + ground.transform.position.y + up, z);
        Vector3 First(float x, float z, float up = 1.65f) => On(x + Land.North.x, z + Land.North.y, up);
        Vector3 Over(float x, float z, float up) => new(Tarn.Centre.x + x, Tarn.Level + up, Tarn.Centre.y + z);
        Object.FindAnyObjectByType<Trees>().Spawn();
        Object.FindAnyObjectByType<Tarn>().water.enabled = true; // it does that itself when the game runs
        const System.Reflection.BindingFlags hidden = (System.Reflection.BindingFlags)36;
        var cover = Object.FindAnyObjectByType<GroundCover>();
        typeof(GroundCover).GetMethod("Start", hidden).Invoke(cover, null);
        var grow = typeof(GroundCover).GetMethod("LateUpdate", hidden);
        var day = Object.FindAnyObjectByType<Day>();
        var cam = Camera.main;
        var camp = TarnBuilder.Camp;
        // From where beside the cairn the water shows first.
        float edge = 1;
        // At the end of the gravel, with the feet just in the water.
        Vector3 Water() { var p = camp; while (Tarn.Out(p) > -0.6f) p += (Tarn.Centre - camp).normalized * 0.1f; return On(p.x, p.y); }
        Vector3 Beside() => On(Sites.Summit.x - edge, Sites.Summit.y + 1);
        while (edge < 30 && Physics.Linecast(Beside(), Over(0, 0, 0.3f))) edge += 0.5f;
        Debug.Log($"TARN seen from {edge} m west of the cairn, {Beside()}");
        var rt = cam.targetTexture = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        Directory.CreateDirectory("Logs/tarn");
        foreach (var name in names)
        {
            if (name == "fish")
            {
                var angler = Object.FindAnyObjectByType<Angler>();
                foreach (var (kind, up) in new[] { (Species.Silver, 0.14f), ("곤들매기", -0.14f) })
                {
                    var who = Species.Of(kind);
                    var fish = Object.Instantiate(angler.fishes[System.Array.IndexOf(Species.Models, who.model)]);
                    fish.Weigh(1);
                    fish.Dye(who.tint);
                    fish.transform.SetPositionAndRotation(On(camp.x, camp.y) + new Vector3(0.23f, up, 1), Quaternion.Euler(0, 90, 0));
                }
            }
            var (from, to, lens) = name switch
            {
                "summit" => (Beside(), Over(0, 0, 0), 60f),
                "above" => (Over(95, -75, 70), Over(0, 0, 0), 60),
                "path" => (First(-236, 1814), Over(10, 0, 0), 70),
                _ when name.StartsWith("rod") => (Water(), Over(-30, 18, 12), 65),
                _ when name.StartsWith("wall") => (Water(), Over(6, 34, 24), 65),
                "outlet" => (Water(), Over(-60, -30, 4), 65),
                "fish" => (On(camp.x, camp.y), On(camp.x, camp.y + 1), 34),
                "turn" => (First(-168, 1796), First(-161, 1845, 0.5f), 70),
                "start" => (First(-102.6f, 1843.6f), First(-112, 1848, 0.3f), 75),
                "leaving" => (First(-114.5f, 1836.8f), First(-107, 1845.5f, 0.3f), 75),
                "valley" => (Over(34, 14, 2.2f), Over(-30, -40, -3), 75),
                "below" => (First(-340, 1500), Over(0, -25, 0), 50),
                "west" => (Over(-110, -60, 40), Over(20, 0, 5), 60),
                "camp" => (On(camp.x, camp.y), Over(-12, 8, -1), 70),
                "shore" => (On(Tarn.Centre.x + 28, Tarn.Centre.y - 20), Over(8, -6, -1.5f), 65),
                "headwall" => (On(Tarn.Centre.x + 6, Tarn.Centre.y - 27), Over(0, 40, 22), 75),
                "resting" => (On(camp.x - 5.5f, camp.y - 4, 2.2f), On(camp.x, camp.y, 0.2f), 70),
                _ => (GameObject.Find("Tarn note").transform.position + new Vector3(-0.5f, 1.2f, 0.6f), GameObject.Find("Tarn note").transform.position, 50),
            };
            from.y = Mathf.Max(from.y, Tarn.Out(new Vector2(from.x, from.z)) < 0 ? Tarn.Level + 1.2f : from.y);
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            cam.fieldOfView = lens;
            day.Show(name.EndsWith("dawn") ? 6.3 : name.EndsWith("noon") ? 12.5 : name.EndsWith("evening") || name == "camp" ? 18.2 : 15.5);
            var profile = Object.FindAnyObjectByType<Wind>().GetComponent<UnityEngine.Rendering.Volume>().profile;
            if (profile.TryGet(out UnityEngine.Rendering.HighDefinition.Exposure exposure)) exposure.adaptationMode.Override(UnityEngine.Rendering.HighDefinition.AdaptationMode.Fixed);
            if (profile.TryGet(out UnityEngine.Rendering.HighDefinition.Fog fog)) Heights.Sea(fog, from.y);
            for (int i = 0; i < 28; i++) { grow.Invoke(cover, null); cam.Render(); }
            RenderTexture.active = rt;
            image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            File.WriteAllBytes($"Logs/tarn/{name}.png", image.EncodeToPNG());
        }
        Debug.Log("TARN SHOT");
    }

    /// Walks from beside the cairn down to the camp and back with the player's own body, without playing. A tenth of a second's work, unlike TarnPlay's.
    public static void Walk()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        float Y(Vector2 p) => ground.SampleHeight(new Vector3(p.x, 0, p.y)) + ground.transform.position.y;
        var player = GameObject.Find("Player").transform;
        var body = player.GetComponent<CharacterController>();
        var crags = Object.FindAnyObjectByType<Crags>();
        var line = new List<Vector2> { new(-112, 1811), new(-109.7f, 1817.7f), new(-112, 1822), new(-115.1f, 1828.5f), new(-117.1f, 1833.6f), new(-116.4f, 1835.7f) }.ConvertAll(p => p + Land.North);
        line.AddRange(Tarn.Curve());
        foreach (bool back in new[] { false, true })
        {
            if (back) line.Reverse();
            body.enabled = false;
            player.position = new Vector3(line[0].x, Y(line[0]) + 0.1f, line[0].y);
            body.enabled = true;
            int stuck = 0;
            float time = 0, fall = 0, aside = 0;
            for (int i = 1; i < line.Count; i++)
            {
                float since = time, closest = float.MaxValue;
                while (true)
                {
                    var to = line[i] - new Vector2(player.position.x, player.position.z);
                    if (to.magnitude < 0.8f) break;
                    if (to.magnitude < closest - 0.1f) (closest, since) = (to.magnitude, time);
                    if (time - since > 2.5f)
                    {
                        stuck++;
                        var at = new Vector2(player.position.x, player.position.z);
                        Debug.Log($"TARN stuck at {player.position} on the way to {line[i]}, touching {string.Join(", ", System.Linq.Enumerable.Select(Physics.OverlapCapsule(player.position + Vector3.up * 0.4f, player.position + Vector3.up * 1.4f, 0.55f), c => c.name))}, ahead {string.Join(" ", System.Linq.Enumerable.Select(System.Linq.Enumerable.Range(0, 12), k => Y(at + to.normalized * (k * 0.5f)).ToString("0.0")))}");
                        body.enabled = false; player.position = new Vector3(line[i].x, Y(line[i]) + 0.1f, line[i].y); body.enabled = true;
                        break;
                    }
                    if ((int)(time * 30) % 30 == 0) { crags.Wake(player.position); Physics.SyncTransforms(); }
                    fall = body.isGrounded ? -2 : fall - 9.81f / 30;
                    body.Move(new Vector3(to.normalized.x * 2.4f, fall, to.normalized.y * 2.4f) / 30);
                    time += 1 / 30f;
                }
                // How steeply the path tilts to its side half way.
                var mid = (line[i] + line[i - 1]) / 2; var across = new Vector2(line[i].y - line[i - 1].y, line[i - 1].x - line[i].x).normalized;
                aside = Mathf.Max(aside, Mathf.Abs(Y(mid + across) - Y(mid - across)) / 2);
            }
            Debug.Log($"TARN WALKED {(back ? "back up" : "down")}: {time:0} s, stuck {stuck} of {line.Count}, worst tilt to the side {aside:0.00}");
        }
        Debug.Log("TARN WALK DONE");
    }

    /// The tarn anew, the walk, and the pictures named in Logs/tarn/shots.txt, five at most, in one run. Tools: copy the two files of Logs/tarn-base back first.
    public static void Round()
    {
        TarnBuilder.Again();
        Walk();
        var land = GameObject.Find("Ground").GetComponent<Terrain>();
        for (int z = 1826 + (int)Land.North.y; z >= 1772 + (int)Land.North.y; z -= 2)
            Debug.Log($"TARN MAP {z} " + string.Join(" ", System.Linq.Enumerable.Select(System.Linq.Enumerable.Range(0, 22), i => $"{land.SampleHeight(new Vector3(Land.North.x - 336 + i * 2, 0, z)) + Landscape.Bottom - Tarn.Level,4:0}")));
        Shoot(File.ReadAllText("Logs/tarn/shots.txt").Split(new[] { ' ', '\n' }, System.StringSplitOptions.RemoveEmptyEntries));
        Debug.Log("TARN ROUND DONE");
    }

    /// Rises in half a minute on the real ground, the mean of 300 watchers at each water and hour, and then the unit tests.
    public static void Signs()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        Vector3 On(Vector2 p) => new(p.x, ground.SampleHeight(new Vector3(p.x, 0, p.y)) + ground.transform.position.y, p.y);
        float Depth(Vector3 p) => Wildlife.Still(p) - ground.SampleHeight(p) - ground.transform.position.y;
        var home = GameObject.Find("Player").transform.position;
        Vector2 Edge(Vector2 p) { while (Depth(On(p)) < 0.1f) p.x -= 0.2f; return p; }
        var rain = Weather.Of(1);
        int dry = 1;
        while (Weather.Of(dry - 1).Comes || Weather.Of(dry).Comes || Weather.Of(dry + 1).Comes) dry++;
        var hours = new (string, double)[] { ("noon", dry * 24 + 13), ("morning", dry * 24 + 9.5), ("dusk", dry * 24 + 18.5), ("night", dry * 24 + 23), ("before rain", rain.Start - 0.5), ("after rain", rain.Start + rain.Long + 0.6) };
        bool good = true;
        foreach (var (name, at) in new[] { ("first camp, at the water", Edge(new Vector2(home.x, home.z))), ("drowned trees", new Vector2(1010, 392)), ("tarn", TarnBuilder.Camp), ("pond", Sites.Pond + new Vector2(-17, -9.8f)) })
        {
            var feet = On(at);
            var line = new List<string>();
            float noon = 0;
            foreach (var (when, clock) in hours)
            {
                float sum = 0;
                for (int seed = 0; seed < 300; seed++)
                {
                    var dice = new System.Random(seed);
                    for (float t = 0; t < 30; t += Appetite.Beat) if (Appetite.Rises(feet, Depth, Wildlife.Kind, clock, () => (float)dice.NextDouble(), out _, out _)) sum++;
                }
                if (when == "noon") noon = sum / 300;
                else if (sum / 300 <= noon || when.Contains("rain") && sum / 300 < noon + 2) good = false;
                line.Add($"{when} {sum / 300:0.0}");
            }
            if (feet.y - Wildlife.Around(feet) > 12) good = false;
            Debug.Log($"TARN SIGNS {name}, {feet.y - Wildlife.Around(feet):0.0} m over the water: {string.Join(", ", line)}");
        }
        Debug.Log($"TARN SIGNS {(good ? "ok" : "WRONG")}");
        System.Type.GetType("TestRun, WildCamping.Tests").GetMethod("All").Invoke(null, null); // this assembly does not know that one
    }
}
