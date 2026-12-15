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
            if (Has("-no-cover")) FindAnyObjectByType<GroundCover>().enabled = false;
            bool timings = !Has("-no-timing");
            GetComponentInParent<Walker>().enabled = false;
            var cam = GetComponent<Camera>();
            var rt = cam.targetTexture = new RenderTexture(2560, 1440, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var ground = GameObject.Find("Ground").GetComponent<Terrain>();
            var home = transform.position;
            var report = new StringWriter();

            foreach (var (name, x, z, up, yaw, pitch) in new[]
            {
                ("shore", home.x, home.z, 1.65f, -90f, 0f), ("to-wood", home.x, home.z, 1.65f, 60f, 0f),
                ("wood", home.x + 130, home.z + 75, 1.65f, -60f, 8f), ("overlook", 1300f, 900f, 40f, 237f, 0f), ("meadow", home.x + 32, home.z + 14, 1.65f, 35f, 14f),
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
