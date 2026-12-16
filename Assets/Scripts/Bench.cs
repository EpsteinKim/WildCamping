using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

/// `-bench <folder>`: renders fixed views at 1440p, writes frame times and pictures there, then quits.
public static class Bench
{
    [RuntimeInitializeOnLoadMethod]
    static void Start()
    {
        var args = System.Environment.GetCommandLineArgs();
        int at = System.Array.IndexOf(args, "-bench");
        if (at >= 0) Camera.main.gameObject.AddComponent<Runner>().folder = args[at + 1];
    }

    class Runner : MonoBehaviour
    {
        public string folder;

        IEnumerator Start()
        {
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            // Switches for finding what a slowdown comes from.
            bool Has(string flag) => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), flag) >= 0;
            Application.targetFrameRate = Has("-uncapped") ? -1 : 60;
            if (Has("-no-upscale")) GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>().allowDynamicResolution = false;
            if (Has("-no-mirror")) foreach (var m in FindObjectsByType<Mirror>(FindObjectsSortMode.None)) m.gameObject.SetActive(false);
            if (Has("-no-cover")) FindAnyObjectByType<GroundCover>().enabled = false;
            GetComponentInParent<Angler>().bot = true;
            if (Has("-no-angler")) GetComponentInParent<Angler>().enabled = false;
            bool timings = !Has("-no-timing");
            GetComponentInParent<Walker>().enabled = false;
            var cam = GetComponent<Camera>();
            var rt = cam.targetTexture = new RenderTexture(2560, 1440, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Settings.Fit(rt.width, rt.height);
            var args = System.Environment.GetCommandLineArgs();
            int hour = System.Array.IndexOf(args, "-hour");
            if (hour >= 0) FindAnyObjectByType<Day>().Show(double.Parse(args[hour + 1], System.Globalization.CultureInfo.InvariantCulture));
            var ground = GameObject.Find("Ground").GetComponent<Terrain>();
            var home = transform.position;
            var report = new StringWriter();

            if (Has("-lastpage"))
            {
                global::Save.Folder = folder;
                yield return new WaitForSeconds(2);
                for (int i = 0; i < 3; i++)
                {
                    transform.rotation = Quaternion.Euler(0, -120 + i * 60, 0);
                    for (int f = 0; f < 60; f++) yield return null;
                    RenderTexture.active = rt;
                    var shot = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                    shot.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                    RenderTexture.active = null;
                    Photos.Keep(shot.GetPixels32(), rt.width, rt.height);
                }
                Angler.Catches.Add(new Catch { kind = "무지개송어", kg = 1.39f, hours = 18.2 });
                Angler.Catches.Add(new Catch { kind = "피라미", kg = 0.1f, hours = 30.5 });
                yield return new WaitForSeconds(2);
                var journal = GetComponentInParent<Journal>();
                for (int i = 0; i < 7; i++) journal.Take(i);
                for (int i = 0; i < 8; i++) journal.Next();
                yield return new WaitForSeconds(2);
                Save(rt, "last-page");
                Save((RenderTexture)journal.pages[7].material.GetTexture("_BaseColorMap"), "sheet");
                File.WriteAllText(Path.Combine(folder, "bench.txt"), $"photos {Photos.All.Count}\n");
                Application.Quit();
                yield break;
            }

            if (Has("-fish"))
            {
                yield return Fish(rt, report);
                File.WriteAllText(Path.Combine(folder, "bench.txt"), report.ToString());
                Application.Quit();
                yield break;
            }

            if (Has("-no-wall")) GameObject.Find("North wall").SetActive(false);
            foreach (var (name, x, z, up, yaw, pitch) in Has("-wall") ? new[]
            {
                ("foot", 46f, 1476f, 1.65f, -12f, -32f), ("ledge", 66f, 1664.5f, 1.65f, 20f, -30f), ("shoulder", 70f, 1876f, 1.65f, -75f, -22f), ("summit", -109f, 1806f, 1.65f, 100f, 12f),
                ("face", 100f, 1664.6f, 1.65f, -0.6f, -20f), ("arm", 49.6f, 1885.9f, 1.65f, -94.6f, -10f),
            } : new[]
            {
                ("shore", home.x, home.z, 1.65f, -90f, 0f), ("to-wood", home.x, home.z, 1.65f, 60f, 0f),
                ("wood", home.x + 130, home.z + 75, 1.65f, -60f, 8f), ("overlook", 1300f, 900f, 40f, 237f, 0f), ("camp", home.x, home.z, 1.65f, 45f, 10f), ("meadow", home.x + 32, home.z + 14, 1.65f, 35f, 14f),
            })
            {
                var p = new Vector3(x, 0, z);
                p.y = ground.SampleHeight(p) + Landscape.Bottom + up;
                transform.SetPositionAndRotation(p, Quaternion.Euler(pitch, yaw, 0));
                for (int i = 0; i < 200; i++) yield return null;
                var ms = new float[400];
                var gpu = new double[400];
                var timing = new FrameTiming[1];
                for (int i = 0; i < ms.Length; i++)
                {
                    if (timings) FrameTimingManager.CaptureFrameTimings();
                    yield return null;
                    ms[i] = Time.unscaledDeltaTime * 1000;
                    if (timings && FrameTimingManager.GetLatestTimings(1, timing) > 0) gpu[i] = timing[0].gpuFrameTime;
                }
                var run = string.Join(" ", ms.Skip(200).Take(24).Select(m => m.ToString("0")));
                System.Array.Sort(ms);
                report.WriteLine($"{name,-9} {1000 / ms.Average(),6:0} fps  avg {ms.Average(),5:0.0} ms  p95 {ms[380],5:0.0} ms  gpu {gpu.Average(),5:0.0} ms  | {run}");
                for (int shot = 0; shot < 2; shot++)
                {
                    Save(rt, $"{name}-{shot}");
                    yield return new WaitForSecondsRealtime(1.2f);
                }
            }
            report.WriteLine($"{SystemInfo.graphicsDeviceName}, memory {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() >> 20} MB");
            File.WriteAllText(Path.Combine(folder, "bench.txt"), report.ToString());
            Application.Quit();
        }

        /// Plays one whole catch the way a careful player would.
        IEnumerator Fish(RenderTexture rt, StringWriter report)
        {
            var angler = GetComponentInParent<Angler>();
            var body = angler.transform;
            angler.bot = true;
            transform.localRotation = Quaternion.Euler(4, 0, 0);
            // Walk to the water's edge.
            GetComponentInParent<CharacterController>().enabled = false;
            while (angler.ground.SampleHeight(body.position) + Landscape.Bottom > 0.25f) body.position += Vector3.left * 0.5f;
            body.position = new Vector3(body.position.x, angler.ground.SampleHeight(body.position) + Landscape.Bottom, body.position.z);
            yield return new WaitForSeconds(2);
            float start = Time.time, biteAt = 0, told = 0;
            string last = "";
            var taken = new System.Collections.Generic.HashSet<string>();
            void Once(string name) { if (taken.Add(name)) Save(rt, "fish-" + name); }
            Once("0-ready");
            while (Time.time - start < 300 && angler.Sim.Fish != FishState.Landed)
            {
                var sim = angler.Sim;
                string now = sim.Fish + " / " + angler.Note;
                if (now != last || sim.Fish == FishState.Hooked && Time.time - told > 5) { told = Time.time; report.WriteLine($"{Time.time - start,6:0.0}s {now}  line {sim.LineLength:0.0} m, tension {sim.Tension:0.0} N, float {Vector3.Distance(sim.FloatPosition, body.position):0.0} m away, depth there {-angler.ground.SampleHeight(sim.FloatPosition) - Landscape.Bottom:0.0} m, stamina {sim.Stamina:0.00}"); }
                last = now;
                if (sim.Fish == FishState.None && sim.LineLength < 1.2f)
                {
                    angler.Reel = false;
                    angler.Hold = true;
                    yield return new WaitForSeconds(1.1f);
                    Once("1-load");
                    angler.Hold = false;
                    yield return new WaitForSeconds(0.45f);
                    Once("2-flight");
                    yield return new WaitForSeconds(4);
                    Once("3-waiting");
                }
                if (sim.Fish == FishState.Taking)
                {
                    if (biteAt == 0) biteAt = Time.time;
                    if (Time.time - biteAt > 0.4f) { Once("4-bite"); angler.Hold = true; yield return null; angler.Hold = false; biteAt = 0; }
                }
                angler.Reel = sim.Fish == FishState.Hooked && sim.Tension < 7 || angler.Note.StartsWith("너무 얕");
                if (sim.Fish == FishState.Hooked && sim.Tension > 5) Once("5-fight");
                yield return null;
            }
            report.WriteLine($"{Time.time - start,6:0.0}s end: {angler.Sim.Fish}, {angler.CaughtKg:0.00} kg");
            yield return new WaitForSeconds(0.6f);
            Once("6-landed");
        }

        void Save(RenderTexture rt, string name)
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
