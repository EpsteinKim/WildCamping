using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

/// `-tarncheck <folder> <names>`: pictures of the tarn by number, and the plays `walk`, `fish`, `signs` and `gpu`; then quits. Started by Tools/check_tarn.sh.
public static class TarnPlay
{
    [RuntimeInitializeOnLoadMethod]
    static void Begin()
    {
        var args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-tarncheck");
        if (at < 0) return;
        var runner = Camera.main.gameObject.AddComponent<Runner>();
        (runner.folder, runner.only) = (args[at + 1], args[at + 2].Split(','));
    }

    class Runner : MonoBehaviour
    {
        public string folder;
        public string[] only;
        readonly StringWriter report = new();
        RenderTexture rt;
        Terrain ground;
        Transform player;
        CharacterController body;
        Day day;

        Vector3 On(Vector2 p, float up = 0) => new(p.x, ground.SampleHeight(new Vector3(p.x, 0, p.y)) + ground.transform.position.y + up, p.y);
        static Vector2 Flat(Vector3 p) => new(p.x, p.z);
        static Vector3 Over(float x, float z, float up) => new(Tarn.Centre.x + x, Tarn.Level + up, Tarn.Centre.y + z);

        IEnumerator Start()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            player = transform.root;
            body = player.GetComponent<CharacterController>();
            player.GetComponent<Walker>().enabled = body.enabled = player.GetComponent<Camper>().enabled = false;
            player.GetComponent<Angler>().bot = true;
            rt = GetComponent<Camera>().targetTexture = new RenderTexture(2560, 1440, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Settings.Fit(rt.width, rt.height);
            day = FindAnyObjectByType<Day>();
            ground = GameObject.Find("Ground").GetComponent<Terrain>();
            yield return null;
            player.GetComponent<Angler>().enabled = false;

            Vector2 camp = new Vector2(-327, 1786) + Land.North, summit = Sites.Summit;
            var eye = On(camp, 1.65f);
            // Where the snowmelt comes in, as FixesCheck.Water takes it in the editor: four metres out over the water, looking up the runnel.
            var mouth = FindAnyObjectByType<Rill>() is { } rill ? rill.transform.position : eye;
            var runnel = GameObject.Find("Rill water") is { } course ? course.GetComponent<Renderer>().bounds.center : mouth;
            var into = Vector3.ProjectOnPlane(mouth - runnel, Vector3.up).normalized;
            foreach (var (name, hour, at, to, lens) in new (string, double, Vector3, Vector3, float)[]
            {
                ("30-inlet", 13, mouth + into * 4 + Vector3.up * 1.5f, runnel + Vector3.down * 1.2f, 60), ("31-inlet-nowater", 13, mouth + into * 4 + Vector3.up * 1.5f, runnel + Vector3.down * 1.2f, 60),
                ("01-summit", 17.2, On(summit + new Vector2(-4.2f, 1), 1.65f), Over(0, 0, 0), 60), ("02-camp-evening", 18.6, eye, Over(-12, 8, -1), 70), ("03-camp-noon", 12.5, eye, Over(-12, 8, -1), 70),
                ("04-dawn", 5.9, On(Tarn.Centre + new Vector2(-30, -22), 1.65f), Over(20, 14, 4), 70), ("05-shore", 15.5, On(Tarn.Centre + new Vector2(26, -20), 1.65f), Over(8, -6, -1.5f), 65),
                ("06-valley", 18.2, On(Tarn.Centre + new Vector2(-6, 36), 5), new Vector3(Land.North.x - 250, 300, Land.North.y + 600), 70), ("07-above", 11, Over(95, -75, 70), Over(0, 0, 0), 60), ("08-path", 16, On(new Vector2(-236, 1814) + Land.North, 1.65f), Over(10, 0, 0), 70),
                ("09-path-down", 16, On(new Vector2(-139, 1812) + Land.North, 1.65f), On(new Vector2(-160, 1767) + Land.North, 0), 70), ("10-note", 14, On(camp + new Vector2(0.3f, 0.2f), 1.65f), GameObject.Find("Tarn note").transform.position, 40), ("11-below", 16, On(new Vector2(-340, 1500) + Land.North, 1.65f), Over(0, -25, 0), 50),
                ("12-night", 23, eye, Over(-12, 8, 3), 70), ("13-rain", 24 + 15.2, eye, Over(-12, 8, -1), 70), ("14-camp-place", 17.5, On(Tarn.Centre + new Vector2(20, -20), 1.8f), On(camp, 0.5f), 65), ("15-headwall", 14, On(Tarn.Centre + new Vector2(6, -27), 1.65f), Over(0, 40, 22), 75),
                ("16-west", 17.5, Over(-110, -60, 40), Over(0, 0, 5), 60),
            })
            {
                if (!only.Any(o => name.StartsWith(o))) continue;
                day.Show(hour);
                if (Tarn.Water) Tarn.Water.enabled = !name.Contains("nowater"); // is the pale band at the inlet the water or the ground
                // The player goes along, for water and sounds follow his feet.
                for (float t = 0; t < 6; t += Time.deltaTime)
                {
                    player.position = at - Vector3.up * 1.65f;
                    transform.SetPositionAndRotation(at, Quaternion.LookRotation(to - at));
                    GetComponent<Camera>().fieldOfView = lens;
                    yield return null;
                }
                Save(name);
                report.WriteLine($"{name} from {at}, water {(Tarn.Water && Tarn.Water.enabled ? "drawn" : "off")}");
                if (Tarn.Water) Tarn.Water.enabled = true;
            }
            GetComponent<Camera>().fieldOfView = 65;
            transform.localPosition = Vector3.up * 1.65f;
            if (only.Contains("walk")) yield return Walk();
            if (only.Contains("fish")) yield return Fish(camp);
            if (only.Contains("signs")) yield return Signs(camp);
            if (only.Contains("gpu")) yield return Gpu(eye);
            File.WriteAllText(Path.Combine(folder, "tarn.txt"), report.ToString());
            Application.Quit();
        }

        void Put(Vector3 p) { body.enabled = false; player.position = p; body.enabled = true; }

        /// Pace, slope and step as Walker's. Returns how far from the goal it ended.
        float Go(Vector2 to, ref float seconds)
        {
            float left = 0;
            for (int i = 0; i < 1200 && (left = (to - Flat(player.position)).magnitude) > 0.5f; i++, seconds += 1 / 60f)
            {
                var way = (to - Flat(player.position)).normalized * 2.4f;
                body.Move(new Vector3(way.x, -5, way.y) / 60);
            }
            return left;
        }

        IEnumerator Walk()
        {
            // From beside the cairn over the last stretch of the climb, where the path leaves it, to the camp and the water.
            var line = new Vector2[] { new(-112, 1811), new(-109.7f, 1817.7f), new(-112, 1822), new(-115.1f, 1828.5f), new(-117.1f, 1833.6f), new(-117, 1835.5f), new(-110, 1840), new(-103, 1843.9f) }.Select(p => p + Land.North).Concat(Tarn.Curve()).ToArray();
            Put(On(line[0], 0.2f));
            foreach (bool back in new[] { false, true })
            {
                float seconds = 0, start = player.position.y;
                int stuck = 0;
                foreach (var p in back ? line.Reverse() : line)
                {
                    if (Go(p, ref seconds) > 1) { stuck++; report.WriteLine($"  stuck at {player.position} on the way to {p}"); Put(On(p, 0.2f)); }
                    yield return null;
                }
                report.WriteLine($"{(back ? "back up" : "down")}: {seconds:0} s at a walk, from {start:0.0} to {player.position.y:0.0} m, stuck {stuck} of {line.Length}, {(stuck == 0 ? "ok" : "WRONG")}");
                if (back) break;
                // Into the water until Walker would stop.
                var shore = Flat(player.position);
                var in_ = (Tarn.Centre - shore).normalized;
                float far = 0;
                while (Tarn.Level - On(shore + in_ * far).y < 0.5f) far += 0.25f;
                Put(On(shore + in_ * far, 0.1f));
                var walker = player.GetComponent<Walker>();
                yield return null; yield return null;
                walker.enabled = true;
                yield return new WaitForSeconds(0.6f);
                report.WriteLine($"stands {WaterLevel.Still(player.position) - player.position.y:0.00} m deep, {far:0.0} m from the camp, {(Mathf.Abs(WaterLevel.Still(player.position) - player.position.y - 0.5f) < 0.2f ? "ok" : "WRONG")}");
                player.position = Over(0, 0, 0.5f); // out in the deep: he must not sink to the bottom
                yield return new WaitForSeconds(2);
                report.WriteLine($"out in the deep: {Tarn.Level - player.position.y:0.0} m under, {(Tarn.Level - player.position.y < 1.3f ? "ok" : "WRONG")}");
                walker.enabled = false;
                Put(On(line[^1], 0.2f));
            }
        }

        /// Whole catches from the gravel by the camp: whatever comes first, and then the one that lives only here.
        IEnumerator Fish(Vector2 camp)
        {
            var angler = player.GetComponent<Angler>();
            day.Show(18.2);
            var in_ = (Tarn.Centre - camp).normalized;
            var p = camp;
            while (On(p).y > Tarn.Level - 0.12f) p += in_ * 0.1f;
            player.SetPositionAndRotation(On(p, 0.02f), Quaternion.LookRotation(new Vector3(in_.x, 0, in_.y)));
            transform.localRotation = Quaternion.Euler(8, 0, 0);
            yield return null; yield return null;
            angler.enabled = true;
            while (angler.Sim == null) yield return null; // its line is laid only once it runs
            foreach (string kind in new[] { null, Species.Silver })
            {
                angler.only = kind;
                int had = Angler.Catches.Count;
                float start = Time.time, bite = 0;
                bool waited = false, fought = false;
                string last = "";
                while (Time.time - start < 220 && Angler.Catches.Count == had)
                {
                    var sim = angler.Sim;
                    Time.timeScale = sim.Fish is FishState.None or FishState.Approaching ? 3 : 1;
                    string now = sim.Fish + " / " + angler.Note;
                    if (now != last) report.WriteLine($"  {Time.time - start:0}s {now}, float {sim.FloatPosition.y - Tarn.Level:0.00} over the level, depth {Tarn.Level - On(Flat(sim.FloatPosition)).y:0.0}");
                    last = now;
                    if (sim.Fish == FishState.None && sim.LineLength < 1.2f)
                    {
                        angler.Reel = false; angler.Hold = true;
                        yield return new WaitForSeconds(0.9f);
                        angler.Hold = false;
                        yield return new WaitForSeconds(5);
                        if (!waited && kind == null) { waited = true; Time.timeScale = 1; yield return null; Save("fish-1-waiting"); }
                        continue;
                    }
                    if (sim.Fish == FishState.Taking) { if (bite == 0) bite = Time.time; if (Time.time - bite > 0.5f) { angler.Hold = true; yield return null; angler.Hold = false; bite = 0; } }
                    if (sim.Fish == FishState.Hooked && sim.Tension > 5 && !fought) { fought = true; Save("fish-2-fight-" + (kind ?? "any")); }
                    angler.Reel = sim.Fish == FishState.Hooked && sim.Tension < 7 || angler.Note.StartsWith("너무 얕");
                    yield return null;
                }
                Time.timeScale = 1;
                angler.Reel = false;
                yield return new WaitForSeconds(1.8f);
                Save("fish-3-landed-" + (kind ?? "any"));
                bool got = Angler.Catches.Count > had;
                report.WriteLine($"fishing for {kind ?? "anything"}: {(got ? $"{Angler.Catches[^1].kind} {Angler.Catches[^1].kg:0.00} kg at {Angler.Catches[^1].where}" : "nothing")}, {(got && Angler.Catches[^1].where == "산정 호수" && (kind == null || Angler.Catches[^1].kind == kind) ? "ok" : "WRONG")}");
                angler.Hold = true; yield return null; yield return null; angler.Hold = false;
                yield return new WaitForSeconds(1);
            }
            angler.only = null;
            angler.enabled = false;
        }

        /// How many feeding fish show in half a minute, here and at the drowned trees. One run is chance; AppetiteTests has the proof over many.
        IEnumerator Signs(Vector2 camp)
        {
            var rings = FindAnyObjectByType<Wildlife>().Get<Rings>();
            double rain = Weather.Of(1).Start, clears = rain + Weather.Of(1).Long;
            var lake = On(new Vector2(1010, 392));
            var seen = new System.Collections.Generic.List<int>();
            foreach (var (name, hour, at) in new[] { ("drowned trees, noon", 12.5, lake), ("drowned trees, night", 23.0, lake), ("drowned trees, before rain", rain - 0.5, lake), ("drowned trees, after rain", clears + 0.6, lake), ("tarn, noon", 12.5, On(camp)), ("tarn, before rain", rain - 0.5, On(camp)) })
            {
                player.SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.ProjectOnPlane((at == lake ? new Vector3(Sites.Bay.x, 0, Sites.Bay.y) : Over(0, 0, 0)) - at, Vector3.up)));
                transform.localRotation = Quaternion.Euler(9, 0, 0);
                int before = rings.Shown;
                // At its own pace: the animals' clock takes no more than a twentieth of a second a frame.
                for (float t = 0; t < 30; t += Mathf.Min(Time.deltaTime, 0.05f)) { day.Show(hour); yield return null; }
                seen.Add(rings.Shown - before);
                report.WriteLine($"{name}: {seen[^1]} rises in half a minute, {Appetite.PerMinute(Appetite.At(Wildlife.Kind(at == lake ? at : Over(0, 0, 0)), 2.5f, hour)) / 2:0.0} expected");
                if (name.Contains("rain")) Save("signs-" + name.Replace(", ", "-").Replace(' ', '-'));
            }
            report.WriteLine($"signs: {(Mathf.Min(seen[2], seen[3]) > seen[0] + 1 && seen[5] > seen[4] + 1 ? "ok" : "WRONG")}");
        }

        /// What the water and the rock round it cost: each off and on again in quick turns, the middle value of each.
        IEnumerator Gpu(Vector3 eye)
        {
            var tarn = FindAnyObjectByType<Tarn>();
            var rock = tarn.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.enabled && r.GetComponentInParent<LODGroup>()).ToArray();
            var timing = new FrameTiming[1];
            foreach (var (name, at, to) in new[] { ("camp", eye, Over(-12, 8, -1)), ("wall", eye, Over(6, 34, 24)), ("summit", On(Sites.Summit + new Vector2(-4.2f, 1), 1.65f), Over(0, 0, 0)) })
            {
                var took = new[] { new System.Collections.Generic.List<double>(), new System.Collections.Generic.List<double>(), new System.Collections.Generic.List<double>() };
                for (int round = 0; round < 12; round++)
                {
                    int off = round % 3; // 0 nothing, 1 the water, 2 the rock
                    tarn.enabled = off != 1;
                    if (off == 1) tarn.water.enabled = false;
                    foreach (var r in rock) r.forceRenderingOff = off == 2;
                    for (int i = 0; i < 110; i++)
                    {
                        day.Show(17.5);
                        player.position = at - Vector3.up * 1.65f;
                        transform.SetPositionAndRotation(at, Quaternion.LookRotation(to - at));
                        FrameTimingManager.CaptureFrameTimings();
                        yield return null;
                        if (i > 40 && FrameTimingManager.GetLatestTimings(1, timing) > 0 && timing[0].gpuFrameTime > 0.5) took[off].Add(timing[0].gpuFrameTime);
                    }
                }
                foreach (var l in took) l.Sort();
                double Middle(int k) => took[k].Count == 0 ? 0 : took[k][took[k].Count / 2];
                report.WriteLine($"gpu at {name}: {Middle(0):0.00} ms, without the water {Middle(1):0.00}, without its {rock.Length} rocks {Middle(2):0.00}");
            }
            foreach (var r in rock) r.forceRenderingOff = false;
            tarn.enabled = true;
        }

        void Save(string name)
        {
            RenderTexture.active = rt;
            var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), image.EncodeToJPG(90));
            Destroy(image);
        }
    }
}
