using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

/// `-streamcheck <folder> [names]`: pictures of the stream and the fall at four times of day, in rain and behind the water, what they cost the GPU, and a few facts, then quits.
public static class StreamCheck
{
    [RuntimeInitializeOnLoadMethod]
    static void Begin()
    {
        var args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-streamcheck");
        if (at < 0) return;
        var runner = Camera.main.gameObject.AddComponent<Runner>();
        runner.folder = args[at + 1];
        runner.only = args.Length > at + 2 && !args[at + 2].StartsWith("-") ? args[at + 2].Split(',') : null;
    }

    class Runner : MonoBehaviour
    {
        public string folder;
        public string[] only;
        readonly StringWriter report = new();
        RenderTexture rt;
        Terrain ground;
        GameObject stream;

        Vector3 On(Vector2 p, float up = 1.65f)
        {
            float y = ground.SampleHeight(new Vector3(p.x, 0, p.y)) + ground.transform.position.y;
            if (Physics.Raycast(new Vector3(p.x, y + 2, p.y), Vector3.down, out var hit, 4) && hit.collider is not CharacterController) y = Mathf.Max(y, hit.point.y);
            return new Vector3(p.x, y + up, p.y);
        }

        static Vector3 High(float right, float out_, float up) { var p = Brook.Place(right, out_); return new Vector3(p.x, Brook.Floor + up, p.y); }

        static Brook.Node Node(float s) => Brook.Down.First(k => k.s >= s);

        IEnumerator Start()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            var player = transform.root;
            player.GetComponent<Walker>().enabled = false;
            player.GetComponent<CharacterController>().enabled = false;
            player.GetComponent<Angler>().bot = true;
            player.GetComponent<Camper>().enabled = false;
            rt = GetComponent<Camera>().targetTexture = new RenderTexture(2560, 1440, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Settings.Fit(rt.width, rt.height);
            var day = FindAnyObjectByType<Day>();
            ground = GameObject.Find("Ground").GetComponent<Terrain>();
            stream = GameObject.Find("Stream");
            var shore = player.position + Vector3.up * 1.65f;
            yield return null;
            player.GetComponent<Angler>().enabled = false;

            // Along the stream: from its bank, looking up or down it.
            (Vector3, Vector3) Bank(float s, float side, float back, float ahead)
            {
                var k = Node(s);
                var p = k.at + new Vector2(k.along.y, -k.along.x) * (side * (k.half + 1.2f)) + k.along * back;
                var to = Node(Mathf.Clamp(s - ahead, 0, 440));
                return (On(p), new Vector3(to.at.x, to.level + 0.3f, to.at.y));
            }
            Vector3 fall = High(0, 5, 14), pool = High(-9.5f, 23, 2.3f);
            float evening = 17.9f, noon = 12.3f, dawn = 5.7f, night = 23.5f;
            var up1 = Bank(120, 1, 3, 22); var up2 = Bank(262, -1, 2, 20); var close = Bank(150, 1, 0.5f, 3.5f); var steep = Bank(48, -1, 4, 25); var mouth = Node(Brook.Down[^1].s - 30);
            (Vector3 at, Vector3 to) delta = (On(mouth.at + new Vector2(5, 3)), new Vector3(Brook.Down[^1].at.x, 0, Brook.Down[^1].at.y));
            var pass = On(Sites.BentTree + new Vector2(-1, -3));
            var across = On(new Vector2(-900, 420));
            var shots = new (string name, double hour, Vector3 at, Vector3 to, float lens)[]
            {
                ("01-shore-evening", evening, shore, fall, 65), ("02-shore-evening-near", evening, shore, fall, 14), ("03-shore-noon-near", noon, shore, fall, 14), ("04-pass-noon", noon, pass, fall, 40),
                ("05-foot-evening", evening, pool, fall, 65), ("06-foot-noon", noon, pool, fall, 65), ("07-foot-dawn", dawn, pool, fall, 65), ("08-foot-night", night, pool, fall, 65), ("09-foot-wide", evening, High(6, 34, 3), High(0, 5, 15), 75),
                ("10-behind", evening, High(-3.5f, -0.4f, 0) + Vector3.up * (Brook.Ledge(-3.5f) - Brook.Floor + 1.6f), High(6, 24, 1), 75), ("11-behind-in", noon, High(-9, 1.6f, 0) + Vector3.up * (Brook.Ledge(-9) - Brook.Floor + 1.6f), High(2, -1, 3), 70),
                ("12-cup", noon, High(0.9f, -0.8f, 3.6f), High(1.75f, -1.95f, 2.85f), 40),
                ("13-steep", evening, steep.Item1, steep.Item2, 65), ("14-stream-up", noon, up1.Item1, up1.Item2, 65), ("15-meadow", evening, up2.Item1, up2.Item2, 65), ("16-bed", noon, close.Item1, close.Item2, 55),
                ("17-delta", evening, delta.at, delta.to, 65), ("18-lip", noon, High(-4.5f, -2, 36.8f), High(2, 16, 14), 75),
                ("19-rain", 24 + 15.2, pool, fall, 65), ("20-bow", 24 + 18.0, High(-11, 20, 2.2f), High(6, 4, 6), 70), ("21-foam", noon, High(4, 18, 2.2f), High(0, 5, 1), 60), ("22-close-fall", evening, High(-6, 12, 2.4f), High(0, 4.5f, 5), 60),
                ("23-stream-night", night, up1.Item1, up1.Item2, 65), ("24-stream-dawn", dawn, up2.Item1, up2.Item2, 65),
            };
            var cam = GetComponent<Camera>();
            foreach (var (name, hour, at, to, lens) in shots)
            {
                if (only != null && !only.Any(o => name.StartsWith(o))) continue;
                transform.SetPositionAndRotation(at, Quaternion.LookRotation(to - at));
                cam.fieldOfView = lens;
                day.Show(hour);
                for (float t = 0; t < 5; t += Time.deltaTime) { transform.SetPositionAndRotation(at, Quaternion.LookRotation(to - at)); yield return null; }
                Save(name);
                report.WriteLine($"{name} flow {Stream.Flow:0.00} from {at} shade {Shader.GetGlobalVector("_FallShade")} sun {Shader.GetGlobalVector("_FallSun")}");
            }
            cam.fieldOfView = 65;
            if (only == null || only.Contains("gpu"))
                foreach (var (name, at, to) in new[] { ("foot", pool, fall), ("close fall", High(-6, 12, 2.4f), High(0, 4.5f, 5)), ("stream", up1.Item1, up1.Item2), ("shore", shore, fall) })
                {
                    transform.SetPositionAndRotation(at, Quaternion.LookRotation(to - at));
                    double[] sum = new double[2];
                    for (int round = 0; round < 6; round++)
                    {
                        bool on = round % 2 == 0;
                        // Only what moves: the bed and the rock would be ground otherwise.
                        stream.GetComponent<Stream>().enabled = on;
                        foreach (var r in stream.GetComponentsInChildren<Renderer>(true)) if (r.name.Contains("water")) r.enabled = on;
                        day.Show(evening);
                        for (float t = 0; t < 2.5f; t += Time.deltaTime) yield return null;
                        double gpu = 0;
                        int n = 0;
                        var timing = new FrameTiming[1];
                        for (int i = 0; i < 180; i++)
                        {
                            FrameTimingManager.CaptureFrameTimings();
                            yield return null;
                            if (FrameTimingManager.GetLatestTimings(1, timing) > 0) { gpu += timing[0].gpuFrameTime; n++; }
                        }
                        sum[on ? 0 : 1] += gpu / n / 3;
                    }
                    report.WriteLine($"{name}: gpu {sum[0]:0.00} ms with water, {sum[1]:0.00} without, costs {sum[0] - sum[1]:0.00}");
                }
            File.WriteAllText(Path.Combine(folder, "stream.txt"), report.ToString());
            Application.Quit();
        }

        void Save(string name)
        {
            RenderTexture.active = rt;
            var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), image.EncodeToJPG(92));
            Destroy(image);
        }
    }
}
