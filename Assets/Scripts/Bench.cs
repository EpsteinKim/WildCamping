using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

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
            // -vsync N: paced by the display (every Nth refresh) instead of Unity's frame limiter, to tell which of the two makes 58 of 60.
            int at = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-vsync");
            if (at >= 0) (QualitySettings.vSyncCount, Application.targetFrameRate) = (int.Parse(System.Environment.GetCommandLineArgs()[at + 1]), -1);
            Spikes.Install();
            if (Has("-no-upscale")) GetComponent<HDAdditionalCameraData>().allowDynamicResolution = false;
            if (Has("-no-mirror")) foreach (var m in FindObjectsByType<Mirror>(FindObjectsSortMode.None)) m.gameObject.SetActive(false);
            if (Has("-no-turns")) foreach (var f in FindObjectsByType<FarShadows>(FindObjectsInactive.Include, FindObjectsSortMode.None)) f.enabled = false;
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
            string After(string flag) { int i = System.Array.IndexOf(args, flag); return i < 0 ? null : args[i + 1]; }
            report.WriteLine($"first frame after {Time.realtimeSinceStartup:0.0} s, display {Screen.currentResolution.refreshRateRatio.value:0.#} Hz, vSyncCount {QualitySettings.vSyncCount}, target {Application.targetFrameRate}, window {Screen.width}x{Screen.height} {Screen.fullScreenMode}");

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

            if (Has("-page"))
            {
                // By the lit fire: the view without a page, the bench's page 0.5, 3 and 8 s after it is taken up, and the view 3 s after it is put away; then the same with the notebook. Only a running game holds the eye still over a page.
                // Then the bench's page with 1, 2, 4 and 8 times its night light (times `-paper k`, which holds for all of them), and with the fire out, by the moon alone, the view before and the page after 3 s.
                float paper = Journal.Night = After("-paper") is { } times ? float.Parse(times, System.Globalization.CultureInfo.InvariantCulture) : 1;
                global::Save.Folder = folder;
                const System.Reflection.BindingFlags own = (System.Reflection.BindingFlags)36;
                var (camper, bench, journal) = (GetComponentInParent<Camper>(), GetComponentInParent<Workbench>(), GetComponentInParent<Journal>());
                var table = FindObjectsByType<CampSpot>(FindObjectsSortMode.None).First(c => c.kind == CampSpot.Kind.Bench);
                var fire = camper.fire.transform.position;
                var aside = Vector3.ProjectOnPlane(table.transform.position - fire, Vector3.up).normalized * 2;
                camper.transform.position = new Vector3(fire.x + aside.x, ground.SampleHeight(fire + aside) + Landscape.Bottom + camper.transform.position.y - ground.SampleHeight(camper.transform.position) - Landscape.Bottom, fire.z + aside.z);
                transform.LookAt(fire + Vector3.up * 0.3f);
                while (camper.fire.Sim.Logs.Count < 3) camper.fire.Sim.Add();
                foreach (var log in camper.fire.Sim.Logs) (log.Burnt, log.Caught) = (0.3f, 1);
                camper.fire.Sim.Light();
                yield return new WaitForSeconds(8); // the flames grow for six
                IEnumerator Pages(string what, System.Action open, System.Action close)
                {
                    yield return new WaitForSeconds(2);
                    Save(rt, what + "-0-before");
                    open();
                    float since = Time.time;
                    foreach (float s in new[] { 0.5f, 3, 8 }) { while (Time.time - since < s) yield return null; Save(rt, System.FormattableString.Invariant($"{what}-{s}s")); }
                    report.WriteLine($"{what}: reading {Journal.Reading}, night {Day.IsNight}, hour {Day.Clock % 24:0.0}, fire {camper.fire.Lit:0} cd, {(transform.position - fire).magnitude:0.0} m off");
                    close();
                    yield return new WaitForSeconds(3);
                    Save(rt, what + "-9-after");
                    report.WriteLine($"{what} put away: reading {Journal.Reading}");
                }
                yield return Pages("bench", () => bench.Use(table), bench.Shut);
                var next = (System.Collections.Generic.Queue<int>)typeof(Journal).GetField("next", own).GetValue(journal);
                void Turn() => typeof(Journal).GetMethod("Turn", own).Invoke(journal, null);
                yield return Pages("notebook", () => { next.Enqueue(8); Turn(); }, () => { next.Clear(); Turn(); });
                yield return new WaitForSeconds(2);
                bench.Use(table);
                foreach (float f in new[] { 1, 2, 4, 8 })
                {
                    Journal.Night = paper * f;
                    yield return new WaitForSeconds(1);
                    Save(rt, System.FormattableString.Invariant($"paper-x{paper * f}"));
                }
                Journal.Night = paper;
                bench.Shut();
                var ashes = camper.fire.Sim.Keep();
                (ashes.lit, ashes.flame, ashes.coals) = (false, 0, 0);
                camper.fire.Sim.Restore(ashes);
                yield return new WaitForSeconds(12); // the eye opens
                Save(rt, "moon-0-before");
                bench.Use(table);
                yield return new WaitForSeconds(3);
                Save(rt, "moon-3s");
                report.WriteLine($"moon: reading {Journal.Reading}, fire {camper.fire.Lit:0.0} cd, lamp {(Lamplight.Lit is { } lantern ? lantern.Lux(transform.position) : 0):0.0} lux");
                bench.Shut();
                File.WriteAllText(Path.Combine(folder, "bench.txt"), report.ToString());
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

            // -smoker: the smoker built, three fish hung and its fire laid, as SmokerCheck does it; nothing saved where the player's journey is.
            // After 6 s of settling, from 4 m before its opening and from 22 m with the firs behind it. -hour sets the hour as for the other views.
            if (Has("-smoker")) { yield return Smoker(rt, report); File.WriteAllText(Path.Combine(folder, "bench.txt"), report.ToString()); Application.Quit(); yield break; }
            if (Has("-own")) { yield return Own(rt, report); File.WriteAllText(Path.Combine(folder, "bench.txt"), report.ToString()); Application.Quit(); yield break; }
            if (Has("-trader")) { yield return Trading(rt, report); File.WriteAllText(Path.Combine(folder, "bench.txt"), report.ToString()); Application.Quit(); yield break; }
            if (Has("-dispatch")) { yield return Dispatch(report); File.WriteAllText(Path.Combine(folder, "bench.txt"), report.ToString()); Application.Quit(); yield break; }
            if (Has("-who")) { yield return Who(report); File.WriteAllText(Path.Combine(folder, "bench.txt"), report.ToString()); Application.Quit(); yield break; }

            if (Has("-survey")) { yield return Survey(ground, report, int.Parse(After("-survey"))); File.WriteAllText(Path.Combine(folder, "bench.txt"), report.ToString()); Application.Quit(); yield break; }

            if (Has("-no-wall")) GameObject.Find("North wall").SetActive(false);
            // What costs how much: -off shore,blend,sharp leaves out the stones and litter of the shores, the firs' melting into their cards, the cards' sharper mips.
            if (After("-off") is { } off)
            {
                var forest = FindAnyObjectByType<Trees>();
                if (off.Contains("shore")) GameObject.Find("Shore").SetActive(false);
                if (off.Contains("blend"))
                    foreach (var g in forest.looks.Take(3).Select(l => l.GetComponent<LODGroup>()).Concat(forest.GetComponentsInChildren<LODGroup>(true)).Where(g => g.lodCount == 4))
                    {
                        var lods = g.GetLODs();
                        lods[2].fadeTransitionWidth = 0;
                        g.SetLODs(lods);
                    }
                if (off.Contains("sharp")) foreach (var m in forest.farSkins.Concat(forest.looks.Take(3).Select(l => l.GetComponent<LODGroup>().GetLODs()[3].renderers[0].sharedMaterial))) m.GetTexture("_BaseColorMap").mipMapBias = 0;
            }
            if (Has("-lamp") && GetComponentInParent<Lantern>() is { } lamp)
            {
                // Lit and set down on the bank a step from the water in front of the shore view, as a night angler would (Lamplight.At).
                var stand = home;
                while (ground.SampleHeight(stand) + Landscape.Bottom > Wildlife.Still(stand) && stand.x > home.x - 60) stand.x -= 0.25f;
                stand.x += 1.5f;
                lamp.lantern.position = new Vector3(stand.x, ground.SampleHeight(stand) + Landscape.Bottom + 0.1f, stand.z);
                typeof(Lantern).GetMethod("Light", (System.Reflection.BindingFlags)36).Invoke(lamp, new object[] { true });
            }
            if (Has("-glasses")) Glasses.Worn = true; // the polarised ones, for what they cost over water
            var day = FindAnyObjectByType<Day>();
            double start = Day.Clock;
            float[] spot = After("-at")?.Split(',').Select(n => float.Parse(n, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); // x, z, yaw and, if given, pitch of a view the survey found
            var n = Land.North;
            foreach (var (name, x, z, up, yaw, pitch) in spot != null ? new[] { ("at", spot[0], spot[1], 1.65f, spot[2], spot.Length > 3 ? spot[3] : 4f) } : Has("-wall") ? new[]
            {
                ("foot", 46f + n.x, 1476f + n.y, 1.65f, -12f, -32f), ("ledge", 66f + n.x, 1664.5f + n.y, 1.65f, 20f, -30f), ("shoulder", 70f + n.x, 1876f + n.y, 1.65f, -75f, -22f), ("summit", -109f + n.x, 1806f + n.y, 1.65f, 100f, 12f),
                ("face", 100f + n.x, 1664.6f + n.y, 1.65f, -0.6f, -20f), ("arm", 49.6f + n.x, 1885.9f + n.y, 1.65f, -94.6f, -10f),
            } : new[]
            {
                ("shore", home.x, home.z, 1.65f, -90f, 0f), ("to-wood", home.x, home.z, 1.65f, 60f, 0f),
                ("wood", home.x + 130, home.z + 75, 1.65f, -60f, 8f), ("overlook", 1290f, 500f, 40f, 237f, 0f), ("camp", home.x, home.z, 1.65f, 45f, 10f), ("meadow", home.x + 32, home.z + 14, 1.65f, 35f, 14f), ("deep", -406f, 88f, 1.65f, 90f, 4f), ("pass", Sites.BentTree.x - 1, Sites.BentTree.y - 3, 1.65f, 223f, 4f), ("top", -109f + n.x, 1806f + n.y, 1.65f, 176f, 14f),
                ("fall", 1003f + Land.Stream.x, -786f + Land.Stream.y, 1.65f, 148f, -20f), ("spring", 1016f + Land.Warm.x, -1160f + Land.Warm.y, 1.65f, 146f, 12f),
                ("bay", 989.3f, 386.1f, 1.65f, 190f, 4f), ("tarn", -336.9f + n.x, 1792.3f + n.y, 1.65f, 303f, 10f), // the tarn last: its water stays on
            })
            {
                if (After("-views") is { } chosen && !chosen.Split(',').Contains(name)) continue;
                if (name == "tarn" && FindAnyObjectByType<Tarn>() is { } tarn) { tarn.enabled = false; tarn.water.enabled = true; } // it goes by where the body is, and that stays at the camp
                day.Show(start); // every view at the same hour, however long the ones before took
                var p = new Vector3(x, 0, z);
                p.y = ground.SampleHeight(p) + Landscape.Bottom + up;
                transform.SetPositionAndRotation(p, Quaternion.Euler(pitch, yaw, 0));
                for (int i = 0; i < 200; i++) yield return null;
                if (Has("-flicker"))
                {
                    // Standing still and turning: if something is drawn only in every other frame, neighbours differ more than frames two apart.
                    foreach (float step in new[] { 0, 0.75f })
                    {
                        var seen = new System.Collections.Generic.List<float[]>();
                        for (int i = 0; i < 12; i++)
                        {
                            transform.rotation = Quaternion.Euler(pitch, yaw + i * step, 0);
                            yield return null;
                            if (i >= 4) seen.Add(Blocks(rt));
                            if (step > 0 && i >= 8) Save(rt, $"{name}-frame-{i}");
                        }
                        float Off(int lag) => Enumerable.Range(0, seen.Count - 2).Select(i => seen[i].Zip(seen[i + lag], (a, b) => Mathf.Abs(a - b)).OrderByDescending(d => d).Take(40).Average()).Average();
                        report.WriteLine($"{name,-9} {(step > 0 ? "turning" : "still")}: the 40 most different blocks differ by {Off(1):0.00} from the next frame, {Off(2):0.00} from the one after (of 255)");
                    }
                    continue;
                }
                if (After("-try") is { } tries)
                {
                    yield return Try(name, tries.Split(','), report, () => day.Show(start), rt);
                    continue;
                }
                File.WriteAllText(Path.Combine(folder, "now.txt"), name); // bench.sh notes the GPU's load for this view
                var ms = new float[400];
                var gpu = new double[400];
                var cpu = new double[400];
                var draw = new double[400];
                long made = 0, held = System.GC.GetTotalMemory(false);
                int swept = System.GC.CollectionCount(0);
                var mirror = typeof(Mirror).GetField("drawing", (System.Reflection.BindingFlags)40);
                var slow = new System.Collections.Generic.List<string>();
                var timing = new FrameTiming[1];
                // Draw calls, batches and SetPass calls, as the renderer counts them (0 where the player does not count them).
                using var setPass = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "SetPass Calls Count");
                using var drawCalls = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count");
                using var batches = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Batches Count");
                double passes = 0, calls = 0, batched = 0;
                // -watch: which renderers the GPU drawer took in, in each slow frame (as Who asks it), to name what a hitch switched on.
                object watch = null; System.Reflection.MethodInfo take = null;
                if (Has("-watch"))
                {
                    var type = typeof(Object).Assembly.GetType("UnityEngine.ObjectDispatcher");
                    watch = System.Activator.CreateInstance(type);
                    const System.Reflection.BindingFlags any = (System.Reflection.BindingFlags)52;
                    var track = type.GetMethods(any).First(m => m.Name == "EnableTypeTracking" && m.IsGenericMethod && m.GetParameters().Length == 1).MakeGenericMethod(typeof(MeshRenderer));
                    track.Invoke(watch, track.GetParameters().Select(q => q.DefaultValue).ToArray());
                    take = type.GetMethods(any).First(m => m.Name == "GetTypeChangesAndClear" && m.IsGenericMethod && m.ReturnType != typeof(void)).MakeGenericMethod(typeof(MeshRenderer));
                }
                string Changed()
                {
                    const System.Reflection.BindingFlags any = (System.Reflection.BindingFlags)52;
                    var data = take.Invoke(watch, take.GetParameters().Select((q, k) => k == 0 ? (object)Unity.Collections.Allocator.TempJob : q.DefaultValue).ToArray());
                    var changed = (Object[])(data.GetType().GetField("changed", any)?.GetValue(data) ?? data.GetType().GetProperty("changed", any).GetValue(data));
                    ((System.IDisposable)data).Dispose();
                    return changed.Length == 0 ? "" : $"{changed.Length} renderers: " + string.Join(", ", changed.OfType<Component>().GroupBy(c => c.transform.root.name + "/" + c.transform.parent?.name).OrderByDescending(g => g.Count()).Take(5).Select(g => $"{g.Key} {g.Count()}"));
                }
                for (int i = 0; i < ms.Length; i++)
                {
                    if (timings) FrameTimingManager.CaptureFrameTimings();
                    yield return null;
                    ms[i] = Time.unscaledDeltaTime * 1000;
                    (passes, calls, batched) = (passes + setPass.LastValue, calls + drawCalls.LastValue, batched + batches.LastValue);
                    if (timings && FrameTimingManager.GetLatestTimings(1, timing) > 0) (gpu[i], cpu[i], draw[i]) = (timing[0].gpuFrameTime, timing[0].cpuMainThreadFrameTime, timing[0].cpuRenderThreadFrameTime);
                    long now = System.GC.GetTotalMemory(false);
                    made += System.Math.Max(0, now - held); // what a collection takes away is not counted
                    string took = watch != null ? Changed() : "";
                    if (ms[i] > 25 && took != "") slow.Add($"{ms[i]:0} ms at frame {i}: the drawer took in {took}");
                    if (ms[i] > 25) slow.Add($"{ms[i]:0} ms at frame {i} ({System.DateTime.Now:HH:mm:ss.f}, main thread {cpu[i]:0}, gpu {gpu[i]:0}, garbage {(now - held) / 1024} KB, collections {System.GC.CollectionCount(0) - swept}{(mirror?.GetValue(null) is Mirror m && m ? ", mirror drawing" : "")}; {Spikes.Worst()})");
                    held = now;
                }
                swept = System.GC.CollectionCount(0) - swept;
                var run = string.Join(" ", ms.Skip(200).Take(24).Select(m => m.ToString("0")));
                var frames = string.Join(" ", gpu.Skip(100).Take(60).Select(g => g.ToString("0")));
                System.Array.Sort(ms);
                System.Array.Sort(gpu);
                System.Array.Sort(cpu);
                System.Array.Sort(draw);
                report.WriteLine($"{name,-9} {1000 / ms.Average(),6:0} fps  avg {ms.Average(),5:0.0} ms  p95 {ms[380],5:0.0} ms  gpu {gpu.Average(),5:0.0} ms, middle {gpu[200]:0.0}, p95 {gpu[380]:0.0}  cpu {cpu[200]:0.0}, p95 {cpu[380]:0.0}  render thread {draw[200]:0.0}  garbage {made / 400 / 1024.0:0.0} KB a frame, {swept} collections  | {run} | gpu {frames}");
                File.WriteAllText(Path.Combine(folder, "now.txt"), "");
                report.WriteLine($"{name,-9} setpass {passes / ms.Length:0}  draw calls {calls / ms.Length:0}  batches {batched / ms.Length:0}");
                foreach (var one in slow) report.WriteLine($"{name,-9} SLOW {one}");
                for (int shot = 0; shot < 2; shot++)
                {
                    Save(rt, $"{name}-{shot}");
                    yield return new WaitForSecondsRealtime(1.2f);
                }
                if (Has("-turn"))
                {
                    // Once round at 45 degrees a second: first for the time, then again for pictures.
                    var turning = new System.Collections.Generic.List<double>();
                    var worst = new System.Collections.Generic.List<float>();
                    for (int i = 0; i < 960; i++)
                    {
                        transform.rotation = Quaternion.Euler(pitch, yaw + i * 0.75f, 0);
                        bool look = i >= 480 && i % 80 == 40;
                        FrameTimingManager.CaptureFrameTimings();
                        yield return null;
                        if (look) Save(rt, $"{name}-turn-{(i - 480) * 3 / 4:000}");
                        if (i < 480 && FrameTimingManager.GetLatestTimings(1, timing) > 0) turning.Add(timing[0].gpuFrameTime);
                        if (i < 480) { float t = Time.unscaledDeltaTime * 1000; worst.Add(t); if (t > 25) report.WriteLine($"{name,-9} SLOW turning {t:0} ms at {yaw + i * 0.75f:0} degrees ({System.DateTime.Now:HH:mm:ss.f}, main thread {timing[0].cpuMainThreadFrameTime:0}, gpu {timing[0].gpuFrameTime:0}; {Spikes.Worst()})"); }
                    }
                    turning.Sort();
                    report.WriteLine($"{name,-9} turning: {1000 / worst.Average():0} fps, gpu {turning.Average():0.0} ms, p95 {turning[turning.Count * 95 / 100]:0.0} ms, {worst.Count(t => t > 20)} frames over 20 ms");
                }
            }
            report.WriteLine($"{SystemInfo.graphicsDeviceName}, memory {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() >> 20} MB");
            File.WriteAllText(Path.Combine(folder, "bench.txt"), report.ToString());
            Application.Quit();
        }

        /// `-survey 30`: looks all the way round from that many places a player can stand at, always the same ones, and lists the most expensive views.
        IEnumerator Survey(Terrain ground, StringWriter report, int places)
        {
            var rng = new System.Random(5);
            var found = new System.Collections.Generic.List<(double gpu, Vector3 at, int yaw)>();
            var timing = new FrameTiming[1];
            var data = ground.terrainData;
            for (int place = 0; place < places;)
            {
                float u = 0.1f + 0.8f * (float)rng.NextDouble(), v = 0.1f + 0.8f * (float)rng.NextDouble();
                var p = ground.transform.position + Vector3.Scale(new Vector3(u, 0, v), data.size);
                p.y = ground.SampleHeight(p) + Landscape.Bottom + 1.65f;
                if (p.y < 2 || p.y > 450 || data.GetSteepness(u, v) > 25) continue;
                place++;
                transform.position = p;
                for (int i = 0; i < 110; i++) yield return null; // the trees around come a few at a time
                for (int yaw = 0; yaw < 360; yaw += 45)
                {
                    transform.rotation = Quaternion.Euler(4, yaw, 0);
                    for (int i = 0; i < 12; i++) yield return null;
                    var gpu = new System.Collections.Generic.List<double>();
                    for (int i = 0; i < 12; i++)
                    {
                        FrameTimingManager.CaptureFrameTimings();
                        yield return null;
                        if (FrameTimingManager.GetLatestTimings(1, timing) > 0) gpu.Add(timing[0].gpuFrameTime);
                    }
                    gpu.Sort();
                    if (gpu.Count > 0) found.Add((gpu[gpu.Count / 2], p, yaw));
                }
            }
            found.Sort((a, b) => b.gpu.CompareTo(a.gpu));
            report.WriteLine($"{found.Count} views: middle {found[found.Count / 2].gpu:0.0} ms, p95 {found[found.Count / 20].gpu:0.0} ms");
            foreach (var (gpu, at, yaw) in found.Take(15)) report.WriteLine($"{gpu,6:0.0} ms  at {at.x:0} {at.y:0} {at.z:0} yaw {yaw}");
        }

        /// `-dispatch`: what switching renderers on costs the main thread in the frame after (the GPU drawer takes in changes in ObjectDispatcherPostLateUpdate).
        IEnumerator Dispatch(StringWriter report)
        {
            for (int i = 0; i < 900; i++) yield return null; // the near trees have grown
            var near = GameObject.Find("Forest").transform.Cast<Transform>().Where(t => t.name == "Near trees" && t.gameObject.activeSelf).ToArray();
            var one = near[0].GetChild(0).gameObject;
            IEnumerator Cost(string what, System.Action act)
            {
                var ms = new System.Collections.Generic.List<double>();
                for (int round = 0; round < 6; round++)
                {
                    act();
                    yield return null;
                    yield return null; // Spikes reports the last whole frame
                    ms.Add(Spikes.Step("ObjectDispatcherPostLateUpdate"));
                    for (int i = 0; i < 20; i++) yield return null;
                }
                ms.Sort();
                report.WriteLine($"{what,-40} {ms[3]:0.00} ms (from {ms[0]:0.00} to {ms[5]:0.00})");
            }
            int renderers(GameObject g) => g.GetComponentsInChildren<MeshRenderer>(true).Length;
            yield return Cost("nothing", () => { });
            yield return Cost("one tree", () => one.SetActive(!one.activeSelf));
            yield return Cost($"one cell ({renderers(near[0].gameObject)} renderers)", () => near[0].gameObject.SetActive(!near[0].gameObject.activeSelf));
            var four = near.Take(4).Select(t => t.gameObject).ToArray();
            yield return Cost($"four cells ({four.Sum(renderers)} renderers)", () => { foreach (var g in four) g.SetActive(!g.activeSelf); });
            report.WriteLine($"{near.Length} near cells, {near.Sum(t => renderers(t.gameObject))} renderers");
        }

        /// `-who`: which renderers, meshes and materials change from frame to frame. Each change of a renderer that the GPU drawer holds makes it sort its whole list again.
        IEnumerator Who(StringWriter report)
        {
            for (int i = 0; i < 400; i++) yield return null;
            const System.Reflection.BindingFlags any = (System.Reflection.BindingFlags)52;
            var type = typeof(Object).Assembly.GetType("UnityEngine.ObjectDispatcher");
            var watch = System.Activator.CreateInstance(type);
            var track = type.GetMethods(any).First(m => m.Name == "EnableTypeTracking" && m.IsGenericMethod && m.GetParameters().Length == 1);
            var take = type.GetMethods(any).First(m => m.Name == "GetTypeChangesAndClear" && m.IsGenericMethod && m.ReturnType != typeof(void));
            System.Type[] kinds = { typeof(MeshRenderer), typeof(Mesh), typeof(Material), typeof(LODGroup) };
            object[] Fill(System.Reflection.MethodInfo m, params object[] first) => m.GetParameters().Select((p, i) => i < first.Length ? first[i] : p.DefaultValue).ToArray();
            foreach (var kind in kinds) track.MakeGenericMethod(kind).Invoke(watch, Fill(track));
            var seen = new System.Collections.Generic.Dictionary<string, int>();
            int restless = 0;
            for (int i = 0; i < 300; i++)
            {
                yield return null;
                bool any_ = false;
                foreach (var kind in kinds)
                {
                    var data = take.MakeGenericMethod(kind).Invoke(watch, Fill(take, Unity.Collections.Allocator.TempJob));
                    var changed = (Object[])(data.GetType().GetField("changed", any)?.GetValue(data) ?? data.GetType().GetProperty("changed", any).GetValue(data));
                    ((System.IDisposable)data).Dispose();
                    if (i == 0) continue;
                    any_ |= kind == typeof(MeshRenderer) && changed.Length > 0;
                    foreach (var o in changed)
                    {
                        string name = kind.Name + " " + (o is Component c ? c.transform.root.name + "/" + c.transform.parent?.name + "/" : "") + (o ? o.name : "gone");
                        seen[name] = seen.TryGetValue(name, out int times) ? times + 1 : 1;
                    }
                }
                if (any_) restless++;
            }
            report.WriteLine($"a renderer changed in {restless} of 299 frames");
            foreach (var (name, times) in seen.OrderByDescending(s => s.Value).Take(80)) report.WriteLine($"{times,5}  {name}");
            foreach (var name in new[] { "Total Used Memory", "Total Reserved Memory", "Gfx Used Memory", "Gfx Reserved Memory", "GC Used Memory", "GC Reserved Memory", "Audio Used Memory", "System Used Memory" })
                using (var one = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, name))
                {
                    yield return null;
                    report.WriteLine($"{name}: {one.LastValue >> 20} MB");
                }
            foreach (var group in Resources.FindObjectsOfTypeAll<Object>().Where(o => o is Mesh or Texture or AudioClip or TerrainData).GroupBy(o => o.GetType().Name + (o is Mesh { isReadable: true } or Texture2D { isReadable: true } ? " kept twice" : "")))
            {
                var all = group.Select(o => (size: UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(o), o)).OrderByDescending(o => o.size).ToArray();
                report.WriteLine($"{group.Key}: {all.Length}, {all.Sum(a => a.size) >> 20} MB: " + string.Join(", ", all.Take(22).Select(a => $"{a.o.name} {a.size / 1048576.0:0.0}")));
            }
        }

        /// `-try a,b,c`: switches one thing at a time off and on again, so that each is compared with the frames right before and after it.
        /// A switch is a FrameSettingsField to turn off, `Component.field=value` of a volume, `no:Object name`,
        /// `hide:` or `noshadow:` and the end of renderers' names, `on:Object.Component.member=value`, or `set:_Float=1` for a shader under test.
        IEnumerator Try(string view, string[] tries, StringWriter report, System.Action hold, RenderTexture rt)
        {
            var hd = GetComponent<HDAdditionalCameraData>();
            hd.customRenderingSettings = true;
            var all = FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var what in tries)
            {
                var diffs = new System.Collections.Generic.List<double>();
                double plain = 0;
                for (int round = 0; round < 5; round++)
                {
                    double off = 0, on = 0;
                    yield return Gpu(hold, v => off = v);
                    var undo = Switch(what, hd, all);
                    yield return Gpu(hold, v => on = v);
                    if (round == 0) Save(rt, $"{view}-{string.Concat(what.Split(Path.GetInvalidFileNameChars()))}");
                    undo();
                    plain += off / 5;
                    diffs.Add(on - off);
                }
                diffs.Sort();
                report.WriteLine($"{view,-9} {plain,5:0.0} ms  {diffs[2],6:+0.00;-0.00} ({diffs[0]:+0.0;-0.0} to {diffs[4]:+0.0;-0.0})  {what}");
                File.WriteAllText(Path.Combine(folder, "partial.txt"), report.ToString());
            }
        }

        /// The lower quarter of 60 GPU times, because whatever else the Mac draws only ever adds, after the picture had time to settle.
        IEnumerator Gpu(System.Action hold, System.Action<double> done)
        {
            hold();
            for (int i = 0; i < 40; i++) yield return null;
            var timing = new FrameTiming[1];
            var gpu = new System.Collections.Generic.List<double>();
            for (int i = 0; i < 60; i++)
            {
                FrameTimingManager.CaptureFrameTimings();
                yield return null;
                if (FrameTimingManager.GetLatestTimings(1, timing) > 0) gpu.Add(timing[0].gpuFrameTime);
            }
            gpu.Sort();
            done(gpu.Count > 0 ? gpu[gpu.Count / 4] : 0);
        }

        static System.Action Switch(string what, HDAdditionalCameraData hd, GameObject[] all)
        {
            if (what.StartsWith("no:"))
            {
                var gone = all.Where(g => g && g.activeSelf && g.name == what[3..]).ToArray();
                foreach (var g in gone) g.SetActive(false);
                if (gone.Length == 0) Debug.LogWarning("nothing called " + what);
                return () => { foreach (var g in gone) g.SetActive(true); };
            }
            if (what.StartsWith("noshadow:") || what.StartsWith("hide:"))
            {
                bool hide = what.StartsWith("hide:");
                string end = what[(what.IndexOf(':') + 1)..];
                var terrain = FindObjectsByType<Terrain>(FindObjectsSortMode.None).FirstOrDefault(t => t.name == end);
                if (terrain)
                {
                    var was = terrain.shadowCastingMode;
                    terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    return () => terrain.shadowCastingMode = was;
                }
                var found = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.name.EndsWith(end)).Select(r => (r, r.shadowCastingMode)).ToArray();
                foreach (var (r, _) in found) if (hide) r.forceRenderingOff = true; else r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return () => { foreach (var (r, mode) in found) if (r) { r.forceRenderingOff = false; r.shadowCastingMode = mode; } };
            }
            if (what.StartsWith("on:"))
            {
                var part = what[3..].Split('.', '=');
                var on = GameObject.Find(part[0]).GetComponent(part[1]);
                var flags = (System.Reflection.BindingFlags)60;
                System.Reflection.FieldInfo at = on.GetType().GetField(part[2], flags);
                System.Reflection.PropertyInfo or = on.GetType().GetProperty(part[2], flags);
                var type = at?.FieldType ?? or.PropertyType;
                var was = at != null ? at.GetValue(on) : or.GetValue(on);
                string text = what[(what.IndexOf('=') + 1)..];
                void Put(object value) { if (at != null) at.SetValue(on, value); else or.SetValue(on, value); }
                Put(type.IsEnum ? System.Enum.Parse(type, text) : System.Convert.ChangeType(text, type, System.Globalization.CultureInfo.InvariantCulture));
                return () => Put(was);
            }
            if (what.StartsWith("plants:"))
            {
                // Ground cover with only its first N plants (GroundCover.Flowers, .Stones).
                var cover = FindAnyObjectByType<GroundCover>();
                var was = cover.plants;
                cover.plants = was.Take(int.Parse(what[7..])).ToArray();
                return () => cover.plants = was;
            }
            if (what is "shadow16" or "shadowlow")
            {
                // The pipeline's own shadow settings; setting them rebuilds the pipeline.
                var asset = (HDRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
                var was = asset.currentPlatformRenderPipelineSettings;
                var s = was;
                if (what == "shadow16") s.hdShadowInitParams.directionalShadowsDepthBits = UnityEngine.Rendering.DepthBits.Depth16;
                else s.hdShadowInitParams.directionalShadowFilteringQuality = HDShadowFilteringQuality.Low;
                asset.currentPlatformRenderPipelineSettings = s;
                return () => asset.currentPlatformRenderPipelineSettings = was;
            }
            if (what.StartsWith("coverlod:"))
            {
                // Where ground cover changes to its next level, `coverlod:6/14` for 6 and 14 m.
                var ends = (float[])typeof(GroundCover).GetField("LodEnds", (System.Reflection.BindingFlags)40).GetValue(null);
                var was = (float[])ends.Clone();
                var to = what[9..].Split('/');
                for (int i = 0; i < ends.Length; i++) ends[i] = float.Parse(to[i], System.Globalization.CultureInfo.InvariantCulture);
                return () => was.CopyTo(ends, 0);
            }
            if (what.StartsWith("beyond:"))
            {
                // `beyond:Far trees=800`: hides the renderers of that name farther than 800 m.
                var part = what[7..].Split('=');
                float far = float.Parse(part[1], System.Globalization.CultureInfo.InvariantCulture);
                var eye = Camera.main.transform.position;
                var gone = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.name == part[0] && r.enabled && Vector3.Distance(r.bounds.center, eye) > far).ToArray();
                foreach (var r in gone) r.forceRenderingOff = true;
                return () => { foreach (var r in gone) r.forceRenderingOff = false; };
            }
            if (what.StartsWith("set:"))
            {
                var part = what[4..].Split('=');
                Shader.SetGlobalFloat(part[0], float.Parse(part[1], System.Globalization.CultureInfo.InvariantCulture));
                return () => Shader.SetGlobalFloat(part[0], 0);
            }
            if (what.Contains('='))
            {
                var volume = new GameObject("Try").AddComponent<UnityEngine.Rendering.Volume>();
                volume.priority = 1000;
                foreach (var one in what.Split('+'))
                {
                    var part = one.Split('.', '=');
                    var kind = UnityEngine.Rendering.CoreUtils.GetAllTypesDerivedFrom<UnityEngine.Rendering.VolumeComponent>().First(t => t.Name == part[0]);
                    var component = volume.profile.TryGet(kind, out UnityEngine.Rendering.VolumeComponent there) ? there : volume.profile.Add(kind);
                    var parameter = kind.GetField(part[1], (System.Reflection.BindingFlags)52).GetValue(component);
                    var value = parameter.GetType().GetProperty("value");
                    var type = value.PropertyType;
                    string text = one[(one.IndexOf('=') + 1)..];
                    value.SetValue(parameter, type.IsEnum ? System.Enum.Parse(type, text) : System.Convert.ChangeType(text, type, System.Globalization.CultureInfo.InvariantCulture));
                    ((UnityEngine.Rendering.VolumeParameter)parameter).overrideState = true;
                }
                return () => DestroyImmediate(volume.gameObject);
            }
            var field = System.Enum.Parse<FrameSettingsField>(what);
            hd.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)field] = true;
            hd.renderingPathCustomFrameSettings.SetEnabled(field, false);
            return () => hd.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)field] = false;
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

        /// How bright each 32 by 32 block of the picture is.
        static float[] Blocks(RenderTexture rt)
        {
            const int side = 32;
            RenderTexture.active = rt;
            var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            RenderTexture.active = null;
            var pixels = image.GetPixels32();
            Destroy(image);
            int w = rt.width / side;
            var sums = new float[w * (rt.height / side)];
            for (int i = 0; i < pixels.Length; i++) { int at = i / rt.width / side * w + i % rt.width / side; if (at < sums.Length) sums[at] += pixels[i].g / (float)(side * side); }
            return sums;
        }

        IEnumerator Smoker(RenderTexture rt, StringWriter report)
        {
            global::Save.Folder = folder;
            var camper = GetComponentInParent<Camper>();
            var levels = Gear.Kept(); levels[(int)Gear.Thing.Smoker] = 1; Gear.Restore(levels);
            yield return null;
            var smoker = Drying.Of(camper.gameObject, true);
            if (!smoker) { report.WriteLine("no smoker"); yield break; }
            double now = global::Save.Clock(), from = now - 1.5;
            smoker.Restore(new System.Collections.Generic.List<Drying.Hung>
            {
                new() { kg = 0.12f, kind = "피라미", from = from, slot = 0, smoked = true },
                new() { kg = 0.18f, kind = "빙어", from = from, slot = 1, smoked = true },
                new() { kg = 0.15f, kind = "피라미", from = from, slot = 2, smoked = true },
            });
            smoker.LayFire(from);
            var built = smoker.rack.root;
            var fire = camper.fire.transform.position;
            var flap = Vector3.ProjectOnPlane(fire - built.position, Vector3.up).normalized;
            var ground = camper.ground;
            float Y(Vector3 p) => ground.SampleHeight(p) + ground.transform.position.y;
            // 22 m off where most firs stand behind it (SmokerCheck.Smoke chose the same way).
            var data = ground.terrainData; Vector3 far = built.position + flap * 22; int most = -1;
            for (int k = 0; k < 24; k++)
            {
                var away = Quaternion.Euler(0, k * 15, 0) * Vector3.forward;
                var stand = built.position - away * 22;
                if (Y(stand) < built.position.y - 1.5f) continue;
                int count = 0;
                foreach (var t in data.treeInstances)
                {
                    var at = Vector3.Scale(t.position, data.size) + ground.transform.position - built.position; at.y = 0;
                    if (at.magnitude is > 15 and < 150 && Vector3.Angle(at, away) < 3) count++;
                }
                if (count > most) (most, far) = (count, stand);
            }
            void Look(Vector3 feet, Vector3 at) { feet.y = Y(feet) + 1.65f; transform.SetPositionAndRotation(feet, Quaternion.LookRotation(at - feet)); }
            var fume = built.GetComponentInChildren<ParticleSystem>(true);
            void Count(string when)
            {
                if (!fume) { report.WriteLine($"{when}: no smoke"); return; }
                var dots = new ParticleSystem.Particle[64]; int alive = fume.GetParticles(dots); float sum = 0, top = 0;
                for (int i = 0; i < alive; i++) { float a = dots[i].GetCurrentColor(fume).a / 255f; sum += a; top = Mathf.Max(top, a); }
                report.WriteLine($"{when}: hour {Day.Hour:0.0}, {alive} smoke particles, alpha mean {(alive > 0 ? sum / alive : 0):0.00} largest {top:0.00}, visible {fume.GetComponent<ParticleSystemRenderer>().isVisible}");
            }
            Look(built.position + flap * 4, built.position + Vector3.up * 1.6f);
            yield return new WaitForSeconds(6);
            Count("4 m"); Save(rt, "smoker-4m");
            Look(far, built.position + Vector3.up * 1.4f);
            for (int f = 0; f < 30; f++) yield return null;
            Count($"22 m, {most} firs behind"); Save(rt, "smoker-22m");
            report.WriteLine($"smoker at {built.position}, fire {Vector3.Distance(built.position, fire):0.0} m, seen from {far}");
        }

        /// -own: what the camp gains by one's own work, at noon and by the fire at 22: the box, the wall, the shelf, the prints hung as the bench hangs them, the wooden fish on the bench; and the island's note in the hand at both hours.
        IEnumerator Own(RenderTexture rt, StringWriter report)
        {
            global::Save.Folder = folder;
            global::Save.Restart();
            var (day, camper, prints, note) = (FindAnyObjectByType<Day>(), GetComponentInParent<Camper>(), GetComponentInParent<PrintLine>(), GetComponentInParent<IslandNote>());
            foreach (var (kind, kg) in new[] { ("잉어", 6.2f), ("쏘가리", 2.1f), (Species.Taimen, 7.4f) }) Angler.Catches.Add(new Catch { kind = kind, kg = kg, hours = 12, where = "호수" });
            for (int i = 0; i < Recipes.Prints; i++) report.WriteLine($"print {i}: {prints.Make(Recipes.Prints)}");
            foreach (var f in new[] { Food.Cord, Food.Resin, Food.Coal, Food.Oil, Food.Leather }) Stuff.Put(f, 2);
            foreach (var t in new[] { Gear.Thing.Rest, Gear.Thing.Rest, Gear.Thing.Seat, Gear.Thing.Crook, Gear.Thing.Wall, Gear.Thing.Woodfish }) Gear.Made(t);
            yield return new WaitForSeconds(1);
            Transform Thing(string n) { var found = GameObject.Find(n); if (!found) report.WriteLine("missing: " + n); return found ? found.transform : camper.fire.transform; }
            Transform box = Thing("Box of stuffs"), bench = Thing("Bench"), wall = Thing("Wall behind the fire"), shelf = Thing("Shelf"), line = Thing("Fish prints");
            float Y(Vector3 p) => camper.ground.SampleHeight(p) + camper.ground.transform.position.y;
            IEnumerator View(Vector3 feet, Vector3 at, string name) { feet.y = Y(feet) + 1.65f; transform.SetPositionAndRotation(feet, Quaternion.LookRotation(at - feet)); yield return new WaitForSeconds(1.5f); Save(rt, name); }
            foreach (float hour in new[] { 12.5f, 22 })
            {
                string when = hour > 20 ? "-night" : "-noon";
                day.Show(hour);
                if (hour > 20)
                {
                    while (camper.fire.Sim.Logs.Count < 3) camper.fire.Sim.Add();
                    foreach (var log in camper.fire.Sim.Logs) (log.Burnt, log.Caught) = (0.3f, 1);
                    camper.fire.Sim.Light();
                }
                yield return new WaitForSeconds(2);
                var fire = camper.fire.transform.position;
                yield return View(box.position + box.forward * 1.1f, box.position, "own-box" + when);
                yield return View(bench.position + (bench.position - fire).normalized * 0.9f, bench.position + Vector3.up * 0.3f, "own-bench" + when);
                yield return View(fire + (fire - wall.position).normalized * 2.6f, wall.position + Vector3.up * 0.3f, "own-wall" + when);
                yield return View(shelf.position + shelf.forward * 1.3f, shelf.position + Vector3.up * 0.3f, "own-shelf" + when);
                yield return View(line.position + line.forward * 1.6f, line.position + Vector3.up * 1.25f, "own-prints" + when);
                var tin = note.sheet.transform.position;
                transform.SetPositionAndRotation(tin + new Vector3(0.7f, 1.3f, 0), Quaternion.LookRotation(new Vector3(-0.7f, -1.3f, 0)));
                yield return new WaitForSeconds(2);
                note.Use(null);
                yield return new WaitForSeconds(3);
                Save(rt, "own-note" + when);
                report.WriteLine($"note{when}: up {note.Busy}, hour {Day.Clock % 24:0.0}");
                note.Use(null);
                yield return new WaitForSeconds(2);
            }
        }

        /// -trader: the second day at the trader's berth. The shore an hour before and with the boat there; the trader from 3 m, the eye going round and then a nod, a quarter of a second apart;
        /// a fish handed over and a thing taken by the lines of the list, as Enter does it, with bag and tally before and after, written, forgotten and read back; and the shore as the boat has gone.
        /// The boat has no motion of coming or going: it is there or not, and changes only while nobody looks. All of it is saved in the folder of the bench.
        IEnumerator Trading(RenderTexture rt, StringWriter report)
        {
            global::Save.Folder = folder;
            global::Save.Restart();
            var (day, trader, camper) = (FindAnyObjectByType<Day>(), GetComponentInParent<Trader>(), GetComponentInParent<Camper>());
            if (!trader || !trader.boat) { report.WriteLine("no trader"); yield break; }
            var boat = trader.boat;
            Vector3 lies = boat.position, land = boat.forward, side = boat.right;
            float Y(Vector3 p) => Mathf.Max(0, camper.ground.SampleHeight(p) + camper.ground.transform.position.y);
            void From(Vector3 feet, Vector3 at) { feet.y = Y(feet) + 1.65f; transform.SetPositionAndRotation(feet, Quaternion.LookRotation(at - feet)); }
            var far = lies + land * 11 + side * 3;
            IEnumerator Hour(double clock, string name) // the eye is turned away while the boat comes or goes
            {
                From(far, far + land * 9); day.Show(clock);
                yield return new WaitForSeconds(3);
                From(far, lies + Vector3.up * 0.4f);
                yield return new WaitForSeconds(2);
                report.WriteLine($"{name}: hour {Day.Clock:0.0}, boat {(boat.gameObject.activeSelf ? "there" : "not there")}"); Save(rt, name);
            }
            yield return Hour(31, "trader-0-before");
            yield return Hour(33, "trader-1-there");
            From(lies + land * 5, lies + Vector3.up * 0.4f); yield return new WaitForSeconds(2); Save(rt, "trader-2-nearer");

            var face = trader.head.position;
            Vector3 left = face + Quaternion.Euler(0, -35, 0) * land * 3, right = face + Quaternion.Euler(0, 25, 0) * land * 3;
            From(left, face); yield return new WaitForSeconds(3);
            From(right, face);
            for (int i = 0; i < 4; i++) { Save(rt, $"trader-turn{i}"); yield return new WaitForSeconds(0.25f); }
            yield return new WaitForSeconds(2);

            for (int i = 0; i < 3; i++) camper.GiveFish(1.2f, "산천어");
            string Held() => $"{camper.FishInBag} fish, tally {Trade.Tally}, tea {Trade.Have(Ware.Tea)}";
            const System.Reflection.BindingFlags own = (System.Reflection.BindingFlags)36;
            void Enter(bool giving, string what)
            {
                var page = trader.Draw(new UnityEngine.UIElements.VisualElement(), giving);
                var lines = (System.Collections.Generic.List<Page.Line>)typeof(Page).GetField("lines", own).GetValue(page);
                var line = lines.First(l => !l.off && l.name.Contains(what));
                report.WriteLine($"{line.name}: {line.value()}"); report.WriteLine("  before: " + Held());
                line.choose(); Frame.Lift();
                report.WriteLine("  after:  " + Held());
            }
            Enter(true, "산천어"); Enter(true, "산천어"); // tea costs more than one fish
            for (int i = 0; i < 4; i++) { Save(rt, $"trader-nod{i}"); yield return new WaitForSeconds(0.25f); }
            Enter(false, Trade.Goods.First(g => g.ware == Ware.Tea).Name);
            string held = Held(); bool wrote = global::Save.Write();
            Trade.Restore(null); string bare = Held(); bool read = global::Save.Continue();
            report.WriteLine($"written {wrote}, without it: {bare}; read back {read}: {Held()}; {(Held() == held ? "the same" : "NOT THE SAME")}");
            yield return Hour(38.9, "trader-3-last");
            yield return Hour(39.5, "trader-4-gone");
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
