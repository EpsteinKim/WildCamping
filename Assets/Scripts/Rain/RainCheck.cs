using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

/// `-raincheck <folder> [names]`: pictures of every weather from the shore, under the tarp, in the wood and at the hut, and what rain costs the GPU, then quits.
public static class RainCheck
{
    [RuntimeInitializeOnLoadMethod]
    static void Begin()
    {
        var args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-raincheck");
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
        Day day;
        Terrain ground;

        Vector3 On(float x, float z, float up) => new(x, ground.SampleHeight(new Vector3(x, 0, z)) + ground.transform.position.y + up, z);

        IEnumerator Start()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            var player = transform.root;
            player.GetComponent<Walker>().enabled = false;
            player.GetComponent<CharacterController>().enabled = false;
            player.GetComponent<Angler>().enabled = false;
            rt = GetComponent<Camera>().targetTexture = new RenderTexture(2560, 1440, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            day = FindAnyObjectByType<Day>();
            ground = GameObject.Find("Ground").GetComponent<Terrain>();
            yield return null;
            var fire = FindAnyObjectByType<Campfire>();
            fire.Light();

            // Where to stand.
            Vector3 shore = player.position + Vector3.up * 1.65f, hearth = fire.transform.position;
            var tarp = GameObject.Find("camp_tarp").GetComponentInChildren<Renderer>().bounds;
            var tent = On(tarp.center.x, tarp.center.z, 0.85f);
            var hut = GameObject.Find("Hut").transform;
            var wood = Densest(shore);
            var wade = shore;
            while (ground.SampleHeight(wade) + ground.transform.position.y > -0.5f) wade.x -= 0.5f;
            wade.y = 1.5f;
            var toLake = Quaternion.Euler(-2, -80, 0);
            double dusk = Rainy(19.1), noon = 24 + 15.2;

            var shots = new (string name, double hour, Vector3 at, Quaternion turn)[]
            {
                ("01-shore-highcloud", 24 + 10.6, shore, Quaternion.Euler(-10, -105, 0)),
                ("02-shore-heavy", 24 + 12.0, shore, Quaternion.Euler(-10, -105, 0)),
                ("03-shore-curtain", 24 + 12.45, shore, Quaternion.Euler(-8, -105, 0)),
                ("04-shore-drizzle", 24 + 13.3, shore, toLake),
                ("05-shore-rain", noon, shore, Quaternion.Euler(8, -80, 0)),
                ("06-shore-rings", noon, wade, Quaternion.Euler(24, -85, 0)),
                ("07-tarp-rain", noon, tent, Quaternion.LookRotation(hearth + Vector3.up * 0.4f - tent)),
                ("08-tarp-out", noon, On(tent.x, tent.z, 0.85f), Quaternion.Euler(4, -75, 0)),
                ("09-wood-rain", noon, wood, Quaternion.Euler(2, -80, 0)),
                ("10-hut-rain", noon + 0.5, hut.TransformPoint(3.6f, 1.75f, 7.5f), Quaternion.LookRotation(hut.TransformPoint(0, 1.5f, 0) - hut.TransformPoint(3.6f, 1.75f, 7.5f))),
                ("11-hut-inside", noon + 0.5, hut.TransformPoint(-0.5f, 1.7f, -0.6f), Quaternion.LookRotation(hut.TransformPoint(0.4f, 1.4f, 6) - hut.TransformPoint(-0.5f, 1.7f, -0.6f))),
                ("12-shore-clearing", 24 + 17.2, shore, Quaternion.Euler(-6, -95, 0)),
                ("13-shore-rainbow", 24 + 17.35, shore, Quaternion.Euler(-14, 75, 0)),
                ("14-wood-steam", 24 + 17.8, wood, Quaternion.Euler(0, -80, 0)),
                ("15-shore-steam", 24 + 17.9, shore, Quaternion.Euler(-5, 30, 0)),
                ("16-trail-puddles", 24 + 17.5, Vector3.zero, Quaternion.identity),
                ("17-shore-dusk", dusk, shore, toLake),
                ("18-tarp-dusk", dusk, tent, Quaternion.LookRotation(hearth + Vector3.up * 0.4f - tent)),
                ("19-wood-dusk", dusk, wood, Quaternion.Euler(2, -80, 0)),
                ("20-hut-dusk", dusk + 0.3, hut.TransformPoint(3.6f, 1.75f, 7.5f), Quaternion.LookRotation(hut.TransformPoint(0, 1.5f, 0) - hut.TransformPoint(3.6f, 1.75f, 7.5f))),
            };
            foreach (var (name, hour, at, turn) in shots)
            {
                if (only != null && !only.Any(o => name.StartsWith(o))) continue;
                if (name.StartsWith("16"))
                {
                    var puddle = FindAnyObjectByType<Rain>().puddles.GetComponent<MeshFilter>().sharedMesh.vertices.Where((_, i) => i % 25 == 12).OrderBy(p => Mathf.Abs((p - shore).magnitude - 60)).First();
                    var from = puddle + new Vector3(2.6f, 0, 0.8f);
                    transform.position = On(from.x, from.z, 1.65f);
                    transform.rotation = Quaternion.LookRotation(puddle - transform.position);
                }
                else transform.SetPositionAndRotation(at, turn);
                day.Show(hour);
                if (!fire.Sim.Lit || fire.Sim.Logs.Count < 3) fire.Feed(Instantiate(fire.logShapes[0], hearth + Vector3.up, Quaternion.identity).transform);
                fire.Light();
                for (float t = 0; t < 9; t += Time.deltaTime) yield return null;
                Save(name);
                var w = Weather.Now;
                report.WriteLine($"{name} {Day.Clock:0.00}: rain {w.Rain:0.00} cloud {w.Cloud:0.00} wet {w.Wet:0.00} puddles {w.Puddles:0.00} drip {w.Drip:0.00} steam {w.Steam:0.00} wind {Wind.Force:0.0} shelter {Rain.Shelter:0.00} {Rain.Above} fire {fire.Sim.Flame:0.00} hiss {fire.Hiss:0.00}");
            }

            if (only == null)
                foreach (var (name, at, turn) in new[] { ("wood", wood, Quaternion.Euler(2, -80, 0)), ("shore", shore, Quaternion.Euler(8, -80, 0)) })
                {
                    transform.SetPositionAndRotation(at, turn);
                    var rain = FindAnyObjectByType<Rain>();
                    for (int round = 0; round < 2; round++)
                        foreach (bool on in new[] { true, false })
                        {
                            day.Show(noon);
                            rain.enabled = on;
                            if (!on) { Shader.SetGlobalVector("_Rain", Vector4.zero); Shader.SetGlobalFloat("_Wetness", 0); }
                            for (float t = 0; t < 4; t += Time.deltaTime) yield return null;
                            yield return Frames($"{name} rain {(on ? "on" : "off")}", 240);
                        }
                    rain.enabled = true;
                }
            File.WriteAllText(Path.Combine(folder, "rain.txt"), report.ToString());
            Application.Quit();
        }

        static double Rainy(double hour)
        {
            for (int d = 1; d < 400; d++) if (Weather.At(d * 24 + hour).Rain > 0.7f && Weather.At(d * 24 + hour + 0.5).Rain > 0.5f) return d * 24 + hour;
            throw new Exception("no rain at " + hour);
        }

        Vector3 Densest(Vector3 from)
        {
            var data = ground.terrainData;
            var trees = data.treeInstances.Where(t => t.prototypeIndex < 3).Select(t => Vector3.Scale(t.position, data.size) + ground.transform.position).Where(p => (p - from).sqrMagnitude < 350 * 350 && p.y < 60).ToArray();
            var best = trees.OrderByDescending(t => trees.Count(o => (o - t).sqrMagnitude < 18 * 18)).First();
            return On(best.x + 2.5f, best.z + 2.5f, 1.65f);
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
            report.WriteLine($"{name}: frame {ms.Average():0.0} ms, gpu {gpu.Average():0.00} ms, worst {gpu.Max():0.0}");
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
