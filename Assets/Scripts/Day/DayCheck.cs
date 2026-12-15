using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

/// `-daycheck <folder>`: pictures through the day, one skip over the night, and how even the frames are, then quits.
public static class DayCheck
{
    [RuntimeInitializeOnLoadMethod]
    static void Begin()
    {
        var args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-daycheck");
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
            GetComponentInParent<Walker>().enabled = false;
            GetComponentInParent<Angler>().bot = true;
            var rt = GetComponent<Camera>().targetTexture = new RenderTexture(2560, 1440, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var day = FindAnyObjectByType<Day>();
            transform.rotation = Quaternion.Euler(-10, -105, 0);

            foreach (var (name, hour) in new[] { ("evening", 17.7), ("dusk", 19.1), ("midnight", 24.0), ("starlight", 27.0), ("dawn", 29.4), ("sunlit-mist", 30.3), ("noon", 36.0) })
            {
                day.Show(hour);
                yield return new WaitForSeconds(7);
                Save(rt, name);
            }

            yield return Frames("steady", 300);
            string events = "";
            Day.Sunset += () => events += $" sunset {Day.Hour:0.00}";
            Day.Sunrise += () => events += $" sunrise {Day.Hour:0.00}";
            day.Show(18);
            yield return new WaitForSeconds(3);
            float largest = 0, gust = Wind.Gust(transform.position);
            Day.SkipTo(6.5f);
            StartCoroutine(Frames("skip", 480));
            while (Day.Skipping)
            {
                yield return null;
                float now = Wind.Gust(transform.position);
                largest = Mathf.Max(largest, Mathf.Abs(now - gust) / Mathf.Max(Time.deltaTime, 0.001f));
                gust = now;
            }
            report.WriteLine($"skipped to {Day.Hour:0.00}, night {Day.IsNight},{events}; wind {Wind.Force:0.0} m/s, gusts changed at most {largest:0.00} per second");
            yield return new WaitForSeconds(2);
            File.WriteAllText(Path.Combine(folder, "day.txt"), report.ToString());
            Application.Quit();
        }

        IEnumerator Frames(string name, int count)
        {
            var ms = new float[count];
            var gpu = new double[count];
            var timing = new FrameTiming[1];
            for (int i = 0; i < count; i++)
            {
                FrameTimingManager.CaptureFrameTimings();
                yield return null;
                ms[i] = Time.unscaledDeltaTime * 1000;
                if (FrameTimingManager.GetLatestTimings(1, timing) > 0) gpu[i] = timing[0].gpuFrameTime;
            }
            report.WriteLine($"{name}: avg {ms.Average():0.0} ms, worst {ms.Max():0.0} ms; gpu avg {gpu.Average():0.0} ms, worst {gpu.Max():0.0} ms | {string.Join(" ", gpu.Skip(count / 2).Take(64).Select(g => g.ToString("0.0")))}");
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
