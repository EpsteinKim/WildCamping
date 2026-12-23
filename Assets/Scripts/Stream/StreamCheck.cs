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
            var up1 = Bank(120, 1, 3, 22); var up2 = Bank(262, -1, 2, 20); var close = Bank(150, 1, 0.5f, 3.5f); var steep = Bank(48, -1, 4, 25); var riffle = Bank(146, 1, 0.3f, 1.5f); var step = Bank(139, 1, 1.5f, 2.5f); var mouth = Node(Brook.Down[^1].s - 30);
            (Vector3 at, Vector3 to) delta = (On(mouth.at + new Vector2(5, 3)), new Vector3(Brook.Down[^1].at.x, 0, Brook.Down[^1].at.y));
            var pass = On(Sites.BentTree + new Vector2(-1, -3));
            var across = On(new Vector2(-60, 281));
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
                ("25-near-fall", noon, High(-4.2f, 0.9f, 0) + Vector3.up * (Brook.Ledge(-4.2f) - Brook.Floor + 1.6f), High(0, 4.6f, 5.5f), 65), ("26-near-fall-evening", evening, High(4.4f, 1.1f, 0) + Vector3.up * (Brook.Ledge(4.4f) - Brook.Floor + 1.6f), High(0, 4.8f, 2.5f), 65),
                ("27-riffle", noon, riffle.Item1, riffle.Item2, 55), ("28-step", noon, step.Item1, step.Item2, 55), ("29-step-evening", evening, step.Item1, step.Item2, 55), ("30-rim", evening, pool, High(1, -3, 36), 32), ("31-right-rock", evening, pool, High(13, 3, 5), 60), ("32-rim-above", noon, High(-16, 4, 46), High(1, -14, 38), 65), ("33-hollow-right", dawn, High(3, 19, 2.3f), High(15, 3, 6), 65), ("34-hollow-left", dawn, High(-3, 19, 2.3f), High(-11, 2, 6), 65),
                // The other fishing places at the hours people fish.
                ("40-bay-dawn", dawn, new Vector3(985, 1.3f, 330), new Vector3(1000, 12, 240), 65), ("41-island-dusk", 18.6, On(new Vector2(622, -112)), new Vector3(560, 4, -30), 65), ("42-pond-dawn", dawn, On(Sites.Pond + new Vector2(-19, -16)), new Vector3(Sites.Pond.x + 7, 380, Sites.Pond.y - 2), 65),
                ("43-shore-dusk", 18.9, shore, shore + new Vector3(-40, -2, 8), 65), ("44-shore-night", night, shore, shore + new Vector3(-40, -2, -12), 65), ("45-meadow-evening", evening, On(new Vector2(793, -585) + Land.Stream), On(new Vector2(796, -600) + Land.Stream, 0), 65),
            };
            var moves = new[] { "11", "16", "22", "25", "26", "27", "28" };
            var cam = GetComponent<Camera>();
            foreach (var (name, hour, at, to, lens) in shots)
            {
                if (only != null && !only.Any(o => name.StartsWith(o))) continue;
                transform.SetPositionAndRotation(at, Quaternion.LookRotation(to - at));
                cam.fieldOfView = lens;
                day.Show(hour);
                for (float t = 0; t < 5; t += Time.deltaTime) { transform.SetPositionAndRotation(at, Quaternion.LookRotation(to - at)); yield return null; }
                Save(name);
                if (moves.Any(name.StartsWith))
                {
                    // A second and a third picture a tenth of a second of the game apart, however long saving takes.
                    Time.captureDeltaTime = 1 / 60f;
                    foreach (string next in new[] { "-b", "-c" })
                    {
                        for (int i = 0; i < 6; i++) yield return null;
                        Save(name + next);
                    }
                    Time.captureDeltaTime = 0;
                }
                report.WriteLine($"{name} flow {Stream.Flow:0.00} from {at} shade {Shader.GetGlobalVector("_FallShade")} sun {Shader.GetGlobalVector("_FallSun")}");
            }
            cam.fieldOfView = 65;
            if (only != null && only.Contains("walk")) yield return Walk(player);
            if (only != null && only.Contains("walk")) yield return Listen(shore, day);
            if (only != null && (only.Contains("walk") || only.Contains("cup"))) yield return Cup(player, player.GetComponent<CharacterController>());
            if (only != null && only.Contains("fish")) yield return Fish(player);
            if (only == null || only.Contains("gpu"))
                foreach (var (name, at, to) in new[] { ("foot", pool, fall), ("close fall", High(-6, 12, 2.4f), High(0, 4.5f, 5)), ("stream", up1.Item1, up1.Item2), ("shore", shore, fall) })
                {
                    transform.SetPositionAndRotation(at, Quaternion.LookRotation(to - at));
                    // On and off in quick turns, so that whatever else the machine does falls on both alike; the middle value of each.
                    var took = new[] { new System.Collections.Generic.List<double>(), new System.Collections.Generic.List<double>() };
                    var timing = new FrameTiming[1];
                    day.Show(evening);
                    yield return new WaitForSeconds(2);
                    for (int round = 0; round < 12; round++)
                    {
                        bool on = round % 2 == 0;
                        // Only what moves: the bed and the rock would be ground otherwise.
                        stream.GetComponent<Stream>().enabled = on;
                        foreach (var r in stream.GetComponentsInChildren<Renderer>(true)) if (r.name.Contains("water")) r.enabled = on;
                        for (int i = 0; i < 130; i++)
                        {
                            FrameTimingManager.CaptureFrameTimings();
                            yield return null;
                            if (i > 40 && FrameTimingManager.GetLatestTimings(1, timing) > 0 && timing[0].gpuFrameTime > 0.5) took[on ? 0 : 1].Add(timing[0].gpuFrameTime);
                        }
                    }
                    double with = took[0].OrderBy(t => t).ElementAtOrDefault(took[0].Count / 2), without = took[1].OrderBy(t => t).ElementAtOrDefault(took[1].Count / 2);
                    report.WriteLine($"{name}: gpu {with:0.00} ms with water, {without:0.00} without, costs {with - without:0.00} ({took[0].Count} and {took[1].Count} frames)");
                }
            File.WriteAllText(Path.Combine(folder, "stream.txt"), report.ToString());
            Application.Quit();
        }

        /// Whether feet get up along the stream, round the pool and behind the fall, what the water does to them, and whether the cup is drunk from.
        IEnumerator Walk(Transform player)
        {
            var body = player.GetComponent<CharacterController>();
            transform.localPosition = Vector3.up * 1.65f;
            Vector2 At(Vector3 p) => new(p.x, p.z);
            void Put(Vector2 p) { body.enabled = false; player.position = On(p, 0.15f); body.enabled = true; }
            // The same pace, slope and step as Walker's, a little at a time. Returns how far from the goal it ended.
            float Go(Vector2 to)
            {
                float left = 0;
                for (int i = 0; i < 900 && (left = (to - At(player.position)).magnitude) > 0.4f; i++)
                {
                    var way = (to - At(player.position)).normalized * 2.4f;
                    body.Move(new Vector3(way.x, -5, way.y) * (1 / 60f));
                }
                return left;
            }
            foreach (int side in new[] { 1, -1 })
            {
                var stops = Enumerable.Range(0, 43).Select(i => Node(430 - i * 10)).Select(k => k.at + new Vector2(k.along.y, -k.along.x) * (side * (k.half + 2))).ToArray();
                Put(stops[0]);
                int stuck = 0;
                // Round a boulder on one side or the other, as anyone would.
                bool Reach(Vector2 s)
                {
                    if (Go(s) < 1) return true;
                    var here = At(player.position);
                    var aside = new Vector2(s.y - here.y, here.x - s.x).normalized;
                    foreach (float off in new[] { 2.5f, -2.5f, 5, -5 }) { Go(here + aside * off); if (Go(s + aside * off * 0.5f) < 1 && Go(s) < 1) return true; }
                    return false;
                }
                foreach (var s in stops.Skip(1)) if (!Reach(s)) { stuck++; report.WriteLine($"  stuck near {player.position} on the way to {s}"); Put(s); }
                report.WriteLine($"up the {(side > 0 ? "left" : "right")} bank: stuck {stuck} of 42, {(stuck <= 3 ? "ok" : "WRONG")}");
                yield return null;
            }
            foreach (int side in new[] { 1, -1 })
            {
                Put(Brook.Place(side * 18, 17));
                float worst = 0;
                foreach (var (r, o) in new[] { (17f, 11f), (14f, 5.8f), (11, 3.6f), (8, 0.6f), (4, -1), (0, -1.2f) }) worst = Mathf.Max(worst, Go(Brook.Place(side * r, o)));
                report.WriteLine($"onto the ledge from {(side > 0 ? "right" : "left")}: {worst:0.0} m short, now {player.position.y - Brook.Floor:0.0} m above the pool, {(worst < 1 && player.position.y > Brook.Floor + 1.5f ? "ok" : "WRONG")}");
                yield return null;
            }
            // Standing in a riffle, with Walker awake.
            var quick = Brook.Down.Where(k => k.s is > 150 and < 400 && k.deep > 0.15f).OrderByDescending(k => k.speed * k.deep).First();
            Put(quick.at);
            yield return null; // or the way here would count as a fall
            yield return null;
            player.GetComponent<Walker>().enabled = true;
            yield return new WaitForSeconds(0.5f);
            var from = player.position;
            Brook.Push(from, out float depth);
            yield return new WaitForSeconds(1);
            report.WriteLine($"standing {depth:0.00} m deep in {quick.speed:0.0} m/s: carried {(player.position - from).magnitude:0.00} m in a second, wet {Stream.Damp}");
            // Off the ledge into the pool.
            player.GetComponent<Walker>().enabled = body.enabled = false;
            player.position = High(0, 7, 12);
            yield return null;
            yield return null;
            player.GetComponent<Walker>().enabled = body.enabled = true;
            yield return new WaitForSeconds(16);
            report.WriteLine($"fallen into the pool: after 16 s at {Brook.Local(At(player.position))}, {player.position.y - Brook.Floor:0.0} m from its level, grounded {body.isGrounded}, {(body.isGrounded && !player.GetComponent<Falls>().Busy ? "ok" : "WRONG")}");
            player.GetComponent<Walker>().enabled = false;
        }

        IEnumerator Cup(Transform player, CharacterController body)
        {
            var camper = player.GetComponent<Camper>();
            var cup = player.GetComponent<Dipper>().cup;
            body.enabled = false;
            player.position = new Vector3(cup.position.x + Brook.Face.x * 1.1f, Brook.Ledge(0) + 0.25f, cup.position.z + Brook.Face.y * 1.1f);
            body.enabled = true;
            player.GetComponent<Angler>().bot = false;
            transform.localPosition = Vector3.up * 1.65f;
            var look = Quaternion.LookRotation(cup.position + Vector3.up * -0.03f - transform.position).eulerAngles;
            player.rotation = Quaternion.Euler(0, look.y, 0);
            var walker = player.GetComponent<Walker>();
            walker.enabled = true; // it turns the eyes, and on waking takes over their angle
            walker.Pitch = Mathf.DeltaAngle(0, look.x);
            yield return null;
            var stood = cup.position;
            camper.Tick(0.02f, false, false, 0, false);
            camper.Tick(0.02f, true, false, 0, false);
            bool busy = player.GetComponent<Dipper>().Busy;
            for (float t = 0; t < 7.8f; t += Time.deltaTime)
            {
                camper.Tick(Time.deltaTime, false, false, 0, false);
                yield return null;
                if (t < 1.8f && t + Time.deltaTime >= 1.8f) Save("cup-out");
                if (t < 3.7f && t + Time.deltaTime >= 3.7f) Save("cup-full");
                if (t < 5 && t + Time.deltaTime >= 5) Save("cup-drink");
            }
            walker.enabled = false;
            report.WriteLine($"cup: taken {busy}, back {(cup.position - stood).magnitude < 0.01f && !player.GetComponent<Dipper>().Busy}, {(busy ? "ok" : "WRONG")}");
        }

        /// What is heard where: the volume of each of the stream's voices.
        IEnumerator Listen(Vector3 shore, Day day)
        {
            foreach (var (name, hour, at) in new[] { ("shore, evening", 19.5, shore), ("shore, noon", 14.0, shore), ("meadow", 14.0, On(Node(260).at, 1.65f)), ("foot", 14.0, High(-9.5f, 23, 2.3f)), ("behind", 14.0, High(0, -0.5f, 4.2f)), ("foot in rain", 24 + 15.2, High(-9.5f, 23, 2.3f)) })
            {
                day.Show(hour);
                for (float t = 0; t < 2.5f; t += Time.deltaTime) { transform.position = at; yield return null; }
                report.WriteLine($"heard at {name}: " + string.Join(", ", stream.GetComponentsInChildren<AudioSource>().Select(s => $"{s.name} {(s.isPlaying ? s.volume : 0):0.00}")) + $", wind {Wind.Force:0.0}");
            }
        }

        /// One whole catch from the rim of the plunge pool.
        IEnumerator Fish(Transform player)
        {
            var angler = player.GetComponent<Angler>();
            var place = Brook.Place(-6, 19.5f);
            player.position = On(place, 0.05f);
            var to = Brook.Pool - player.position;
            player.rotation = Quaternion.LookRotation(new Vector3(to.x, 0, to.z));
            transform.localPosition = Vector3.up * 1.65f;
            transform.localRotation = Quaternion.Euler(8, 0, 0);
            angler.enabled = angler.bot = true;
            float start = Time.time, bite = 0;
            string last = "";
            bool shown = false;
            Time.timeScale = 2;
            while (Time.time - start < 230 && angler.Sim.Fish != FishState.Landed)
            {
                var sim = angler.Sim;
                string now = sim.Fish + " / " + angler.Note;
                if (now != last) report.WriteLine($"  {Time.time - start:0}s {now}, float in the pool {Brook.InPool(sim.FloatPosition)}, level {sim.FloatPosition.y - Brook.Floor:0.00}");
                last = now;
                if (sim.Fish == FishState.None && sim.LineLength < 1.2f)
                {
                    angler.Reel = false; angler.Hold = true;
                    yield return new WaitForSeconds(0.42f);
                    angler.Hold = false;
                    yield return new WaitForSeconds(4);
                    if (!shown) { shown = true; Save("fish-waiting"); }
                }
                if (sim.Fish == FishState.Taking) { if (bite == 0) bite = Time.time; if (Time.time - bite > 0.4f) { angler.Hold = true; yield return null; angler.Hold = false; bite = 0; } }
                angler.Reel = sim.Fish == FishState.Hooked && sim.Tension < 7 || angler.Note.StartsWith("너무 얕");
                yield return null;
            }
            Time.timeScale = 1;
            yield return new WaitForSeconds(1.5f);
            Save("fish-landed");
            report.WriteLine($"fishing: {angler.Sim.Fish}, {angler.CaughtKg:0.00} kg, {(Angler.Catches.Count > 0 ? Angler.Catches[^1].kind + " " + Angler.Catches[^1].where : "none")}, {(angler.Sim.Fish == FishState.Landed ? "ok" : "WRONG")}");
            angler.enabled = false;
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
