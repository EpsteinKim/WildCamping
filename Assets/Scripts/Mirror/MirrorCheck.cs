using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

/// `-mirrorcheck <folder>`: pictures of the lake and the pond through the day, still and turning, and what the mirror costs, then quits.
public static class MirrorCheck
{
    [RuntimeInitializeOnLoadMethod]
    static void Begin()
    {
        var args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-mirrorcheck");
        if (at >= 0) Camera.main.gameObject.AddComponent<Runner>().folder = args[at + 1];
    }

    class Runner : MonoBehaviour
    {
        public string folder;
        readonly StringWriter report = new();

        IEnumerator Start()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            var body = GetComponentInParent<Walker>().transform;
            body.GetComponent<Walker>().enabled = body.GetComponent<CharacterController>().enabled = false;
            body.GetComponent<Angler>().bot = true;
            var rt = GetComponent<Camera>().targetTexture = new RenderTexture(2560, 1440, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Settings.Fit(rt.width, rt.height);
            var day = FindAnyObjectByType<Day>();
            var ground = body.GetComponent<Angler>().ground;
            Vector3 On(Vector2 p) => new(p.x, ground.SampleHeight(new Vector3(p.x, 0, p.y)) + Landscape.Bottom, p.y);
            var shore = body.position;
            while (ground.SampleHeight(shore) + Landscape.Bottom > 0.25f) shore += Vector3.left * 0.5f;
            shore = On(new Vector2(shore.x, shore.z));
            Vector3 rim = On(Sites.Pond + new Vector2(-25, -5));
            var hours = new[] { ("dawn", 5.4), ("mist", 6.2), ("noon", 12.0), ("dusk", 19.1), ("midnight", 24.0) };

            body.SetPositionAndRotation(shore, Quaternion.Euler(0, -100, 0));
            yield return new WaitForSeconds(6);
            Memory("at the lake");
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-memory") >= 0)
            {
                body.position = rim;
                yield return new WaitForSeconds(6);
                Memory("at the pond");
                body.position = shore;
                yield return new WaitForSeconds(6);
                Memory("back at the lake");
                File.WriteAllText(Path.Combine(folder, "mirror.txt"), report.ToString());
                Application.Quit();
                yield break;
            }

            foreach (var (place, at, yaw, pitch) in new[] { ("shore", shore, -100f, 0f), ("pond", rim, 76f, 2f), ("feet", On(new Vector2(1006, 44)), 180f, 42f) })
            {
                body.position = at;
                transform.localRotation = Quaternion.Euler(pitch, 0, 0);
                foreach (var (name, hour) in hours)
                {
                    if (place == "feet" && name != "noon") continue; // the sun's glints in the water at one's feet: pictures from the editor show a raster of dots in them
                    body.rotation = Quaternion.Euler(0, yaw, 0);
                    day.Show(hour);
                    yield return new WaitForSeconds(9);
                    Save(rt, $"{place}-{name}");
                    if (name is "noon" or "midnight" && place == "pond") continue;
                    for (float t = 0; t < 0.7f; t += Time.deltaTime) { body.Rotate(0, 60 * Time.deltaTime, 0); yield return null; }
                    Save(rt, $"{place}-{name}-turning");
                }
            }

            body.SetPositionAndRotation(shore, Quaternion.Euler(0, -100, 0));
            transform.localRotation = Quaternion.identity;
            FindAnyObjectByType<Wind>().GetComponent<UnityEngine.Rendering.Volume>().profile.TryGet(out UnityEngine.Rendering.HighDefinition.ScreenSpaceReflection screen);
            int steps = screen.rayMaxIterations;
            // In turns, so that whatever else the machine does spoils all of them alike.
            var along = Quaternion.Euler(0, -15, 0); // the beach, with woods and water both in view
            foreach (var (name, hour, look, walk) in new[] { ("dawn", 5.4, body.rotation, false), ("noon", 12, body.rotation, false), ("beach", 12, along, false), ("walk", 12, along, true) })
                for (int round = 0; round < 3; round++)
                    foreach (var (way, probes, rays) in new[] { ("without", false, 32), ("long rays", false, steps), ("with", true, steps) })
                    {
                        foreach (var m in FindObjectsByType<Mirror>(FindObjectsInactive.Include)) m.gameObject.SetActive(probes);
                        screen.rayMaxIterations = rays;
                        body.SetPositionAndRotation(shore, look);
                        day.Show(hour);
                        yield return new WaitForSeconds(1.5f);
                        yield return Frames($"{name,-5} {way,-9}", 600, walk ? () => body.position = On(new Vector2(body.position.x, body.position.z + 2 * Time.deltaTime)) : null);
                        if (walk && probes && round == 0) Save(rt, "shore-walking");
                    }
            File.WriteAllText(Path.Combine(folder, "mirror.txt"), report.ToString());
            Application.Quit();
        }

        /// What the pictures that are drawn into take, the largest kinds first.
        void Memory(string when)
        {
            report.WriteLine($"{when}: {Resources.FindObjectsOfTypeAll<Camera>().Count(c => c.cameraType == CameraType.Reflection)} cameras draw mirrors");
            static long Size(Texture t) => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t);
            var all = Resources.FindObjectsOfTypeAll<RenderTexture>().Where(t => t.IsCreated()).ToArray();
            foreach (var t in all.Where(t => t.name.StartsWith("ProbeReal"))) report.WriteLine($"  {t.name} {t.dimension} {t.mipmapCount} {Size(t) / 1048576f:0.0} MB");
            report.WriteLine($"{when}: allocated {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() >> 20} MB, graphics {UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() >> 20} MB, render textures {all.Sum(Size) >> 20} MB");
            foreach (var kind in all.GroupBy(t => $"{t.name} {t.width}x{t.height}x{t.volumeDepth} {t.graphicsFormat} {t.depthStencilFormat}").OrderByDescending(g => g.Sum(Size)).Take(25))
                report.WriteLine($"  {kind.Sum(Size) / 1048576f,7:0.0} MB in {kind.Count(),2}  {kind.Key}");
        }

        IEnumerator Frames(string name, int count, Action step)
        {
            var ms = new float[count];
            var gpu = new double[count];
            var timing = new FrameTiming[1];
            for (int i = 0; i < count; i++)
            {
                step?.Invoke();
                FrameTimingManager.CaptureFrameTimings();
                yield return null;
                ms[i] = Time.unscaledDeltaTime * 1000;
                if (FrameTimingManager.GetLatestTimings(1, timing) > 0) gpu[i] = timing[0].gpuFrameTime;
            }
            string Spread(double[] all) { Array.Sort(all); return $"avg {all.Average():0.00} p50 {all[count / 2]:0.00} p95 {all[count * 95 / 100]:0.00} p99 {all[count * 99 / 100]:0.00} worst {all[^1]:0.00}"; }
            report.WriteLine($"{name}: frame {Spread(ms.Select(m => (double)m).ToArray())} ms; gpu {Spread(gpu)} ms");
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
