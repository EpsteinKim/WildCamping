using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEngine;

/// `-soundcheck <folder>`: plays through every place, surface and event faster than real time with the speakers off, records the
/// mix to WAV files there and writes what sounded to sound.txt. Run it with Tools/check_sound.sh. With `-new` only the rods, the fish, the waterside and the hot stone (SoundCheckNew).
public static partial class SoundCheck
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Start()
    {
        var args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-soundcheck");
        if (at < 0) return;
        // While AudioRenderer records, nothing reaches the speakers.
        Time.captureFramerate = 60;
        AudioRenderer.Start();
        var go = new GameObject("Sound check");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.AddComponent<Runner>().folder = args[at + 1];
    }

    [DefaultExecutionOrder(1000)]
    partial class Runner : MonoBehaviour
    {
        public string folder;

        readonly StringWriter report = new();
        readonly Dictionary<AudioSource, (AudioClip, int)> seen = new();
        readonly Dictionary<string, (int times, float loudest)> heard = new();
        readonly List<string> order = new();
        readonly List<float> mix = new();
        AudioSource[] sources = Array.Empty<AudioSource>();
        Transform ear;
        bool keep;
        /// The loudest 50 ms of the last recording, in dB: a short sound in a long recording hardly moves its rms.
        double burst;
        float peak;

        void Update()
        {
            int n = AudioRenderer.GetSampleCountForCaptureFrame() * 2;
            using var block = new NativeArray<float>(n, Allocator.Temp);
            AudioRenderer.Render(block);
            foreach (var v in block) { if (keep) mix.Add(v); peak = Mathf.Max(peak, Mathf.Abs(v)); }
            if (Time.frameCount % 10 == 0) sources = FindObjectsByType<AudioSource>();
            foreach (var s in sources)
            {
                if (!s || !s.clip || !s.isPlaying || s.mute) continue;
                bool fresh = !seen.TryGetValue(s, out var old) || old.Item1 != s.clip || !s.loop && s.timeSamples < old.Item2;
                seen[s] = (s.clip, s.timeSamples);
                heard.TryGetValue(s.clip.name, out var h);
                // As loud as it reaches the ear: a loop on the far shore at full volume is not heard at full volume.
                if (!ear) ear = FindAnyObjectByType<AudioListener>()?.transform;
                float far = ear ? Vector3.Distance(s.transform.position, ear.position) : 0;
                float reach = Mathf.Lerp(1, Mathf.Min(1, s.minDistance / Mathf.Max(far, 0.01f)), s.spatialBlend);
                heard[s.clip.name] = (h.times + (fresh ? 1 : 0), Mathf.Max(h.loudest, s.volume * reach));
                if (fresh && !s.loop) order.Add(s.clip.name);
            }
        }

        void Open() { heard.Clear(); order.Clear(); seen.Clear(); mix.Clear(); peak = 0; keep = true; }

        /// Returns the level of the recording in dB.
        double Close(string name)
        {
            keep = false;
            double power = 0;
            foreach (var v in mix) power += v * v;
            double rms = 10 * Math.Log10(power / Math.Max(1, mix.Count) + 1e-12);
            int step = AudioSettings.outputSampleRate / 20 * 2;
            double most = 0;
            for (int a = 0; a + step <= mix.Count; a += step / 2) { double p = 0; for (int i = a; i < a + step; i++) p += mix[i] * mix[i]; most = Math.Max(most, p / step); }
            burst = 10 * Math.Log10(most + 1e-12);
            report.WriteLine($"\n[{name}] {mix.Count / 2f / AudioSettings.outputSampleRate:0.0} s, rms {rms:0.0} dB, loudest 50 ms {burst:0.0} dB, peak {20 * Mathf.Log10(peak + 1e-6f):0.0} dB");
            foreach (var h in heard.OrderByDescending(h => h.Value.loudest)) report.WriteLine($"  {h.Key,-24} x{h.Value.times,-3} loudest {h.Value.loudest:0.00}");
            int twice = 0;
            for (int i = 1; i < order.Count; i++) if (order[i] == order[i - 1]) twice++;
            report.WriteLine($"  one-shots {order.Count}, same take twice in a row {twice}");
            using var f = new BinaryWriter(File.Create(Path.Combine(folder, name + ".wav")));
            int bytes = mix.Count * 2, rate = AudioSettings.outputSampleRate;
            f.Write("RIFF".ToCharArray()); f.Write(36 + bytes); f.Write("WAVEfmt ".ToCharArray()); f.Write(16); f.Write((short)1); f.Write((short)2); f.Write(rate); f.Write(rate * 4); f.Write((short)4); f.Write((short)16); f.Write("data".ToCharArray()); f.Write(bytes);
            foreach (var v in mix) f.Write((short)(Mathf.Clamp(v, -1, 1) * 32767));
            File.WriteAllText(Path.Combine(folder, "so-far.txt"), report.ToString());
            return rms;
        }

        static IEnumerator For(float seconds, Action each = null)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime) { each?.Invoke(); yield return null; }
        }

        IEnumerator Start()
        {
            var work = Array.IndexOf(Environment.GetCommandLineArgs(), "-new") < 0 ? Play() : New();
            // An exception must not leave a silent player behind.
            var stack = new Stack<IEnumerator>();
            stack.Push(work);
            while (stack.Count > 0)
            {
                object step;
                try
                {
                    if (!stack.Peek().MoveNext()) { stack.Pop(); continue; }
                    step = stack.Peek().Current;
                }
                catch (Exception e) { report.WriteLine("WRONG " + e); break; }
                if (step is IEnumerator inner) stack.Push(inner); else yield return step;
            }
            AudioRenderer.Stop();
            AudioListener.volume = 0;
            File.WriteAllText(Path.Combine(folder, "sound.txt"), report.ToString());
            Application.Quit();
        }

        IEnumerator Play()
        {
            yield return null;
            var cam = Camera.main;
            cam.enabled = false; // nothing to see, and far faster
            Application.targetFrameRate = -1;
            var player = FindAnyObjectByType<Walker>().gameObject;
            player.GetComponent<Walker>().enabled = false;
            var body = player.GetComponent<CharacterController>();
            var angler = player.GetComponent<Angler>();
            var camper = player.GetComponent<Camper>();
            var fire = FindAnyObjectByType<Campfire>();
            var music = FindAnyObjectByType<Music>();
            var ambience = FindAnyObjectByType<Ambience>();
            var ground = angler.ground;
            angler.bot = true;
            camper.enabled = angler.enabled = false; // being moved across the map would snap the line
            music.enabled = false;
            var home = player.transform.position;
            float hour = 18.5f;
            Ambience.Hour = () => hour;
            float High(Vector3 p) => ground.SampleHeight(p) + ground.transform.position.y;
            void Put(Vector3 p)
            {
                body.enabled = false;
                p.y = High(p) + 0.05f;
                player.transform.position = p;
                body.enabled = true;
            }

            // --- places
            var woods = new Woods(ground);
            Vector3 wood = home, top = home, meadow = home;
            float dense = 0, highest = 0;
            for (float x = -1900; x < 1900; x += 40)
                for (float z = -1900; z < 1900; z += 40)
                {
                    var p = new Vector3(x, 0, z);
                    float y = High(p), d = woods.Density(p), shore = Ambience.Shore(p, out _);
                    if (y > 2 && y < 200 && shore > 150 && d > dense) (dense, wood) = (d, p);
                    if (y > highest) (highest, top) = (y, p);
                    if (y > 3 && y < 60 && shore is > 70 and < 130 && d < 0.02f) meadow = p;
                }
            report.WriteLine($"wood density {dense:0.00}, top {highest:0} m, trees at home {woods.Density(home):0.00}");
            foreach (var (name, at, when) in new[] { ("place-shore-dusk", home, 18.5f), ("place-shore-dawn", home, 6f), ("place-wood-day", wood, 13f), ("place-wood-dawn", wood, 6f), ("place-wood-night", wood, 23.5f), ("place-meadow-day", meadow, 13f), ("place-top-day", top, 13f) })
            {
                hour = when;
                Put(at);
                yield return For(3);
                Open();
                yield return For(Array.IndexOf(Environment.GetCommandLineArgs(), "-short") < 0 ? 40 : 2);
                report.WriteLine($"\n{name}: shore {Ambience.Shore(player.transform.position, out _):0} m, height {player.transform.position.y:0} m, gust {Wind.Gust(player.transform.position):0.00}, force {Wind.Force}");
                Close(name);
            }
            hour = 13;

            // --- every ground, walking and running
            ambience.gameObject.SetActive(false);
            var data = ground.terrainData;
            var paint = data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight);
            float fall = -2;
            IEnumerator Walk(Vector3 way, float speed, float seconds) => For(seconds, () =>
            {
                fall = body.isGrounded ? -2 : fall - 9.81f * Time.deltaTime;
                body.Move((way * speed + Vector3.up * fall) * Time.deltaTime);
            });
            for (int layer = 0; layer < data.terrainLayers.Length; layer++)
            {
                // The purest and flattest patch of this ground.
                float best = -9; var spot = home;
                for (int j = 20; j < data.alphamapHeight - 20; j += 8)
                    for (int i = 20; i < data.alphamapWidth - 20; i += 8)
                    {
                        float pure = (paint[j, i, layer] + paint[j, i + 1, layer] + paint[j, i - 1, layer]) / 3;
                        float u = i / (float)data.alphamapWidth, v = j / (float)data.alphamapHeight;
                        if (pure < 0.5f || data.GetInterpolatedHeight(u, v) + ground.transform.position.y < 0.5f) continue;
                        float score = pure * 2 - data.GetSteepness(u, v) / 40;
                        if (score > best) (best, spot) = (score, new Vector3((u - 0.5f) * data.size.x, 0, (v - 0.5f) * data.size.z));
                    }
                var slope = data.GetInterpolatedNormal(spot.x / data.size.x + 0.5f, spot.z / data.size.z + 0.5f);
                var level = Vector3.Cross(slope, Vector3.up) is { sqrMagnitude: > 1e-4f } across ? across.normalized : Vector3.right;
                Put(spot); yield return For(0.5f);
                Open();
                yield return Walk(level, 3.2f, 5);
                Put(spot); yield return Walk(-level, 8, 3);
                Close("steps-" + data.terrainLayers[layer].name);
            }
            var edge = home;
            while (High(edge) > -0.35f) edge.x -= 0.5f;
            Put(edge); Open(); yield return Walk(Vector3.forward, 2, 6); Close("steps-water");
            Put(home); Open(); fall = 5; body.Move(Vector3.up * 0.3f); yield return Walk(Vector3.zero, 0, 3); Close("jump");

            // --- fishing: one whole catch, then every way to lose a fish
            edge = home;
            while (High(edge) > -0.6f) edge.x -= 0.5f; // from the dry shore here a cast ends in water too shallow for fish
            Put(edge);
            angler.enabled = true;
            player.transform.rotation = Quaternion.Euler(0, -90, 0);
            yield return For(1);
            var events = new Dictionary<FishingEvent, int>();
            FishingSim watched = null;
            void Watch() { if (angler.Sim == watched) return; watched = angler.Sim; watched.Happened += e => { events.TryGetValue(e, out int k); events[e] = k + 1; }; }
            IEnumerator Fish(string name, FishingEvent until, Action<FishingSim> play)
            {
                Open();
                int had = events.GetValueOrDefault(until);
                float strain = 0, limit = 400, rest = 0;
                var started = Time.time;
                string note = "";
                while (events.GetValueOrDefault(until) == had && Time.time - started < limit)
                {
                    Watch();
                    var sim = angler.Sim;
                    if (angler.Note != note) report.WriteLine($"  {Time.time - started,5:0.0} s {note = angler.Note}, line {sim.LineLength:0.0} m, float at {sim.FloatPosition}, bottom {High(sim.FloatPosition):0.0} m, fish {sim.Fish}");
                    angler.Reel = false;
                    if (sim.Fish == FishState.None && sim.LineLength < 1.2f && (rest -= Time.deltaTime) < 0)
                    {
                        angler.Reel = true; yield return null; angler.Reel = false; // the line is in: ready for another cast
                        angler.Hold = true; yield return For(1); angler.Hold = false; yield return For(4.5f); rest = 4;
                    }
                    else if (angler.Note.StartsWith("너무 얕")) angler.Reel = true;
                    else play(sim);
                    strain = Mathf.Max(strain, sim.Tension);
                    yield return null;
                }
                angler.Hold = angler.Reel = false;
                yield return For(3);
                report.WriteLine($"\n{name}: {until} {(events.GetValueOrDefault(until) > had ? "fired" : "WRONG, did not fire")} after {Time.time - started:0} s, highest tension {strain:0.0} N");
                Close(name);
                // Put the rig away.
                angler.Hold = true; yield return null; angler.Hold = false;
                yield return For(5, () => angler.Reel = true);
                for (float t = 0; t < 90 && !(angler.Sim.Fish == FishState.None && angler.Sim.LineLength < 1.2f); t += Time.deltaTime) { angler.Reel = true; yield return null; }
                angler.Reel = false;
            }
            float taking = 0;
            void Strike(FishingSim sim)
            {
                angler.Hold = false;
                taking = sim.Fish == FishState.Taking ? taking + Time.deltaTime : 0;
                if (taking > 0.4f) { angler.Hold = true; taking = -9; }
            }
            yield return Fish("fish-landed", FishingEvent.Landed, sim => { Strike(sim); angler.Reel = sim.Fish == FishState.Hooked && sim.Tension < 7; });
            yield return Fish("fish-spooked", FishingEvent.Spooked, sim => angler.Hold = sim.Fish == FishState.Nibbling);
            yield return Fish("fish-spat", FishingEvent.SpatHook, sim => { });
            yield return Fish("fish-threw", FishingEvent.ThrewHook, sim => { Strike(sim); if (sim.Fish == FishState.Hooked) sim.Drag = 0.01f; });
            yield return Fish("fish-broke", FishingEvent.LineBroke, sim => { Strike(sim); if (sim.Fish == FishState.Hooked) { sim.Drag = 99; sim.BreakingLoad = 11; angler.Reel = true; } });
            report.WriteLine("\nfishing events: " + string.Join(", ", events.Select(e => e.Key + " " + e.Value)));

            // --- camp
            DestroyImmediate(player.GetComponent<FishingSounds>());
            DestroyImmediate(angler);
            var fired = new Dictionary<string, int>();
            void Count(string e) { fired.TryGetValue(e, out int k); fired[e] = k + 1; }
            fire.Ignited += () => Count("Ignited"); fire.LogLanded += () => Count("LogLanded"); fire.WentOut += () => Count("WentOut"); fire.Crackle += _ => Count("Crackle");
            camper.TookLog += () => Count("TookLog"); camper.Turned += () => Count("Turned"); camper.Sizzle += _ => Count("Sizzle"); camper.Ate += d => Count("Ate " + d); camper.Sat += d => Count("Sat " + d);
            var eye = cam.transform;
            void Face(Vector3 from, Vector3 at)
            {
                Put(from);
                var d = at - eye.position;
                player.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0);
                eye.localRotation = Quaternion.Euler(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, 0, 0);
                Physics.SyncTransforms();
            }
            IEnumerator Do(float seconds, bool use = false, bool turn = false, bool leave = false) => For(seconds, () => { camper.Tick(Time.deltaTime, use, turn, 0, leave); use = false; });
            Vector3 hearth = fire.transform.position, coals = hearth + Vector3.up * 0.25f, beside = hearth + new Vector3(-1.1f, 0, -1), pile = camper.woodpile.position;
            Open();
            Face(beside, coals); yield return Do(1, use: true); yield return Do(15);
            Face(pile + new Vector3(-1.2f, 0, -0.4f), pile + Vector3.up * 0.2f); yield return Do(1.5f, use: true);
            Face(beside, coals); yield return Do(1.5f, use: true); yield return Do(50);
            Close("camp-fire");
            Open();
            camper.GiveFish(0.6f);
            Face(beside, coals); yield return Do(1, use: true);
            Face(beside, hearth + Vector3.up * 0.62f); yield return Do(34); yield return Do(1.45f, turn: true); yield return Do(30);
            Face(beside, hearth + new Vector3(-6, 1.2f, -1)); yield return Do(5.5f, use: true);
            Close("camp-cooking");
            Open();
            var stool = FindObjectsByType<CampSpot>().First(s => s.kind == CampSpot.Kind.Seat).transform;
            Face(stool.position + new Vector3(-0.5f, 0, -0.9f), stool.position + Vector3.up * 0.4f); yield return Do(3, use: true); yield return Do(3, leave: true);
            Close("camp-sitting");
            Open();
            for (float t = 0; t < 1500 && fire.Sim.Lit; t += 0.1f) { fire.Tick(0.1f); if (t % 5 < 0.05f) yield return null; }
            keep = true; yield return Do(6);
            Close("camp-out");
            report.WriteLine("\ncamp events: " + string.Join(", ", fired.Select(e => e.Key + " " + e.Value)));

            // --- levels
            ambience.gameObject.SetActive(true);
            Put(home); hour = 18.5f;
            yield return For(2);
            foreach (var (name, set) in new (string, Action)[] { ("levels-all", () => { }), ("levels-no-ambience", () => SoundLevels.Ambience = 0), ("levels-no-master", () => { SoundLevels.Ambience = 1; SoundLevels.Master = 0; }) })
            { set(); yield return For(1); Open(); yield return For(4); Close(name); }
            SoundLevels.Master = 1;

            // --- music: two and a half days, only noting what plays when
            music.enabled = true;
            hour = 4;
            AudioClip was = null; float since = 0, silentSince = Time.time, start = Time.time; bool asked = false;
            report.WriteLine("\n[music] two and a half days on the shore, with a fire, a summit and a question from another feature");
            while (Time.time - start < 6000)
            {
                hour = Mathf.Repeat(4 + (Time.time - start) / 100, 24);
                float into = Time.time - start;
                if (Time.frameCount % 30 == 0) Put(into is > 3000 and < 3700 ? beside : into is > 4700 and < 5500 ? top : home);
                if (into > 5800 && !asked) { asked = true; report.WriteLine($"  {into,5:0} s: playing {music.Playing}, asked for a dawn: {music.Ask(Mood.Dawn)}"); }
                if (into is > 3000 and < 3700 && !fire.Sim.Lit) { for (int i = 0; i < 4; i++) fire.Feed(Instantiate(fire.logShapes[0]).transform); fire.Light(); }
                var now = music.Playing ? Playing() : null;
                if (now != was)
                {
                    if (was) report.WriteLine($"  {into,5:0} s, hour {hour,4:0.0}: ends   {was.name}, {Time.time - since:0} of {was.length:0} s");
                    if (now) { report.WriteLine($"  {into,5:0} s, hour {hour,4:0.0}: starts {now.name} after {Time.time - silentSince:0} s of silence; asking again gives {music.Ask(Mood.View)}"); since = Time.time; }
                    else silentSince = Time.time;
                    was = now;
                }
                yield return null;
            }
            AudioClip Playing() => music.GetComponentInChildren<AudioSource>().clip;
            report.WriteLine("SOUND CHECK DONE");
        }
    }
}
