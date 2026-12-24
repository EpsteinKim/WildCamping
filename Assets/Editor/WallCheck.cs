using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class WallCheck
{
    static Camera cam; static RenderTexture rt; static Terrain ground;
    static float Y(float x, float z) => ground.SampleHeight(new Vector3(x, 0, z)) + ground.transform.position.y;
    static Vector3 On(float x, float z, float up = 1.65f) => new(x, Y(x, z) + up, z);

    /// The saved world with the climb put in, if it is not there yet. Nothing is saved.
    static void Open(bool wall = true)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        if (wall && !GameObject.Find("North wall")) WallBuilder.Add(GameObject.Find("Player"), ground);
        cam = Camera.main;
        Settings.Apply(); // the sun's near shadow map as sharp as in the game
        rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Directory.CreateDirectory("Logs/wall");
    }

    /// Puts the climb into the saved world, for a player build before WorldBuilder calls WallBuilder itself.
    public static void Keep()
    {
        Open();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        UnityEditor.AssetDatabase.SaveAssets();
        Debug.Log("WALL KEPT");
    }

    /// Heights in metres before and after the cuts, for drawing maps.
    public static void Dump()
    {
        Open(false);
        Write("Logs/wall/h0.raw");
        WallBuilder.Add(GameObject.Find("Player"), ground);
        Write("Logs/wall/h.raw");
        Debug.Log("DUMPED");
    }

    static void Write(string file)
    {
        var data = ground.terrainData;
        int n = data.heightmapResolution;
        using var w = new BinaryWriter(File.Create(file));
        foreach (var v in data.GetHeights(0, 0, n, n)) w.Write(v * data.size.y + ground.transform.position.y);
    }

    static void Shot(string name, Vector3 from, Vector3 to, float lens = 65, int frames = 30)
    {
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
        cam.fieldOfView = lens;
        cam.targetTexture = rt;
        Object.FindAnyObjectByType<Trees>().Spawn();
        Object.FindAnyObjectByType<Day>().Show(Day.Hour);
        Object.FindAnyObjectByType<Wind>().GetComponent<UnityEngine.Rendering.Volume>().profile.TryGet(out UnityEngine.Rendering.HighDefinition.Fog fog);
        Heights.Sea(fog, from.y);
        for (int i = 0; i < frames; i++) cam.Render();
        RenderTexture.active = rt;
        var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        File.WriteAllBytes($"Logs/wall/{name}.jpg", image.EncodeToJPG(88));
        Object.DestroyImmediate(image);
    }

    public static void Far()
    {
        Open();
        Object.FindAnyObjectByType<Day>().Show(10);
        Shot("far-low", WallBuilder.North(75, 520, 1560), WallBuilder.North(70, 500, 1650), 70);
        Shot("far-cone", WallBuilder.North(60, 1080, 1960), WallBuilder.North(-70, 1060, 1850), 60);
        var way = WallBuilder.Ways[1];
        Shot("far-ledge", On(way[4].x, way[4].z), On(way[1].x, way[1].z, 1), 70);
        Shot("far-below", WallBuilder.Find("p02").At(1, 1.65f, 2.6f), WallBuilder.Find("p02").At(0, 10, 0), 70);
        Shot("far-air", WallBuilder.North(60, 700, 1150), On(Land.North.x - 80, Land.North.y + 1720, 0), 60);
        Debug.Log("FAR SHOT");
    }

    /// The rock at arm's length, always from the same spots, measured from the surface that hands touch.
    public static void Close()
    {
        Open();
        foreach (var (name, side, up, away, aside) in new[] { ("p01", -1f, 4f, 0.35f, 0.1f), ("p01", 1.5f, 6, 0.8f, 0.5f), ("p05", 0, 8, 1.5f, -0.8f), ("p12", 0.5f, 7, 0.6f, 0.3f) })
        {
            var p = WallBuilder.Find(name);
            Object.FindAnyObjectByType<Crags>().Wake(p.foot);
            Physics.SyncTransforms();
            var from = p.At(side, up, 4);
            if (!Physics.Raycast(from, p.into, out var hit, 12)) throw new System.Exception("no rock before " + from);
            Object.FindAnyObjectByType<Day>().Show(10.5f);
            Shot($"close-{name}-{away * 100:0}", hit.point - p.into * away, hit.point + p.Right * aside);
        }
        Debug.Log("CLOSE SHOT");
    }

    /// The ground where the bench measures: at the foot of the wall and on its second ledge.
    public static void Ground()
    {
        Open();
        foreach (var (name, x, z, yaw, pitch) in new[] { ("foot", 46f, 1476f, -12f, -32f), ("foot-right", 46, 1476, 25, -35), ("ledge", 66, 1664.5f, 20, -30), ("stripe", 66, 1664.5f, 10, 12) })
        {
            Object.FindAnyObjectByType<Day>().Show(10);
            var from = On(x + Land.North.x, z + Land.North.y);
            Shot("ground-" + name, from, from + Quaternion.Euler(pitch, yaw, 0) * Vector3.forward);
        }
        Debug.Log("GROUND SHOT");
    }

    /// Climbs the pitches named in Logs/wall/climb.txt ("20 p01 p02"; all without names), each with that many different plain climbers.
    public static void Climb()
    {
        Open();
        Physics.SyncTransforms();
        var crags = Object.FindAnyObjectByType<Crags>();
        var only = File.ReadAllText("Logs/wall/climb.txt").Trim().Split(' ', System.StringSplitOptions.RemoveEmptyEntries).ToList();
        int runs = int.Parse(only[0]);
        only.RemoveAt(0);
        foreach (var p in WallBuilder.Pitches)
        {
            if (only.Count > 0 && !only.Contains(p.name)) continue;
            crags.Wake(p.foot);
            Physics.SyncTransforms();
            var watch = System.Diagnostics.Stopwatch.StartNew();
            int up = 0;
            float sum = 0;
            for (int seed = 0; seed < runs; seed++)
            {
                var bot = new WallBot(seed * 31 + System.Array.IndexOf(WallBuilder.Pitches, p) * 7) { talk = runs == 1 };
                bool done = bot.Climb(p);
                if (done) { up++; sum += bot.time; }
                Debug.Log($"WALLRUN {p.name} {(done ? "up" : "NOT")} {bot.time:0} s, {bot.moves} moves, {bot.slips} slips, {bot.falls} falls, {bot.pitons} pitons, weakest {bot.weakest:0.00}{bot.log}");
            }
            Debug.Log($"WALLRUN {p.name} {p.high:0} m: {up} of {runs}, {sum / Mathf.Max(1, up):0} s each, took {watch.Elapsed.TotalSeconds:0} s");
        }
        Debug.Log("WALL CLIMBED");
    }

    /// What hands and feet find, metre by metre from the foot up, on the pitches named in Logs/wall/survey.txt: the best hand hold in each metre of width,
    /// tenths of its quality, and how many of the 0.35 m squares offer a hand (over 0.3) or a foot (over 0.4) something.
    public static void Survey()
    {
        Open();
        foreach (var name in File.ReadAllText("Logs/wall/survey.txt").Split(new[] { ' ', '\n' }, System.StringSplitOptions.RemoveEmptyEntries))
        {
            var p = WallBuilder.Find(name);
            Object.FindAnyObjectByType<Crags>().Wake(p.foot);
            Physics.SyncTransforms();
            for (float up = p.high - 0.5f; up > 0; up -= 1)
            {
                string row = "", shape = "";
                int hands = 0, feet = 0, all = 0;
                for (float side = -p.wide / 2 + 2; side < p.wide / 2 - 2; side += 1)
                {
                    float best = 0;
                    for (int k = 0; k < 9; k++)
                    {
                        if (!Physics.Raycast(p.At(side + k % 3 * 0.35f, up + k / 3 * 0.35f, -up * p.Slope + 2.5f), p.into, out var hit, 5)) continue;
                        float hand = Holds.Best(hit.point, -p.into, HoldUse.Hand, 0.16f).Quality, foot = Holds.Best(hit.point, -p.into, HoldUse.Foot, 0.2f).Quality;
                        all++;
                        if (hand > 0.3f) hands++;
                        if (foot > 0.4f) feet++;
                        best = Mathf.Max(best, hand);
                    }
                    row += " " + Mathf.Min(9, (int)(best * 10));
                    // How far the rock stands out from the even lean there, in decimetres: a belly, or a hollow where negative.
                    float out_ = 0;
                    for (int k = 0; k < 9; k++) if (Physics.Raycast(p.At(side + k % 3 * 0.35f, up + k / 3 * 0.35f, -up * p.Slope + 2.5f), p.into, out var deep, 5)) out_ += (2.5f - deep.distance) / 0.9f;
                    shape += $"{out_,4:0}";
                }
                Debug.Log($"WALLHOLDS {name} {up,4:0.0} m:{row}   hands {100 * hands / Mathf.Max(1, all)} %, feet {100 * feet / Mathf.Max(1, all)} %   out{shape}");
            }
        }
        Debug.Log("WALL SURVEYED");
    }

    /// Walks every stretch between the pitches with the player's own body, there and back.
    public static void Walk()
    {
        Open();
        Physics.SyncTransforms();
        var player = GameObject.Find("Player");
        var body = player.GetComponent<CharacterController>();
        var crags = Object.FindAnyObjectByType<Crags>();
        float total = 0;
        int bad = 0;
        foreach (bool back in new[] { false, true })
            for (int w = 0; w < WallBuilder.Ways.Length; w++)
            {
                var way = back ? WallBuilder.Ways[w].Reverse().ToArray() : WallBuilder.Ways[w];
                body.enabled = false;
                player.transform.position = On(way[0].x, way[0].z, 0.1f);
                body.enabled = true;
                float fall = 0, time = 0, steepest = 0;
                string trouble = "";
                for (int i = 1; i < way.Length && trouble == ""; i++)
                {
                    var goal = new Vector3(way[i].x, way[i].y, way[i].z);
                    float closest = float.MaxValue, since = time;
                    while (true)
                    {
                        var p = player.transform.position;
                        var to = Vector3.ProjectOnPlane(goal - p, Vector3.up);
                        if (to.magnitude < 0.8f) break;
                        if (to.magnitude < closest - 0.1f) { closest = to.magnitude; since = time; }
                        if (time - since > 2.5f) { trouble = $"stuck at {p} on the way to {goal}, ground {Y(p.x, p.z):0.0}, touching {string.Join(", ", Physics.OverlapCapsule(p + Vector3.up * 0.4f, p + Vector3.up * 1.4f, 0.5f).Select(c => c.name))}, heights ahead {string.Join(" ", Enumerable.Range(0, 8).Select(k => p + to.normalized * (k * 0.5f)).Select(a => Y(a.x, a.z).ToString("0.0")))}"; break; }
                        if (p.y < Mathf.Min(way[i].y, way[i - 1].y) - 5) { trouble = $"fell off near {p} on the way to {goal}"; break; }
                        if ((int)(time * 30) % 30 == 0) { crags.Wake(p); Physics.SyncTransforms(); }
                        fall = body.isGrounded ? -2 : fall - 9.81f / 30;
                        var before = p;
                        body.Move((to.normalized * 2.4f + Vector3.up * fall) / 30);
                        time += 1 / 30f;
                        var step = player.transform.position - before;
                        steepest = Mathf.Max(steepest, Mathf.Atan2(step.y, new Vector2(step.x, step.z).magnitude) * Mathf.Rad2Deg);
                    }
                }
                if (trouble != "") bad++;
                if (!back) total += time;
                Debug.Log($"WALLWALK {(back ? "down" : "up")} {w}: {(trouble == "" ? "ok" : trouble)} {time:0} s, steepest step {steepest:0} deg");
            }
        Debug.Log($"WALL WALKED {total:0} s up, {bad} troubles");
    }

    static string[] only = { }; // the pictures wanted, all without names: a full set is eight a pitch

    /// Whether rock stands before the middle of the forearm: the sleeve goes in on one side of a ledge and comes out on the other.
    static bool Through(HandPose arm, Vector3 outward)
    {
        for (float t = 0; t < 0.8f; t += 0.2f) if (Physics.Raycast(Vector3.Lerp(arm.Elbow, arm.Wrist, t) + outward * 0.3f, -outward, 0.285f, ~0, QueryTriggerInteraction.Ignore)) return true;
        return false;
    }

    /// One plain climber as the real player on the pitches named in Logs/wall/eyes.txt, with pictures from below, through his eyes and from beside him. Also how deep palms sink.
    /// "p01 p02 only d-down-1 e-shoe" takes just those two of each.
    public static void Eyes()
    {
        Open();
        Physics.SyncTransforms();
        var day = Object.FindAnyObjectByType<Day>();
        day.Show(12);
        var player = GameObject.Find("Player");
        var climber = player.GetComponent<Climber>();
        ClimbBuilder.Dress(player.GetComponent<StandInLegs>()); // as they are now, not as the saved world has them
        climber.rope = ClimbBuilder.Rope();
        (climber.piton, climber.carabiner) = (ClimbBuilder.Gear("piton"), ClimbBuilder.Gear("carabiner"));
        climber.bot = true;
        foreach (var part in new MonoBehaviour[] { player.GetComponent<Walker>(), player.GetComponent<Falls>(), climber, player.GetComponent<StandInLegs>(), player.GetComponent<Hands>() })
            foreach (var call in new[] { "Awake", "OnEnable", "Setup" })
                part.GetType().GetMethod(call, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)?.Invoke(part, null);
        var crags = Object.FindAnyObjectByType<Crags>();
        var asked = File.ReadAllText("Logs/wall/eyes.txt").Split(new[] { ' ', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
        only = asked.SkipWhile(a => a != "only").Skip(1).ToArray();
        foreach (var name in asked.TakeWhile(a => a != "only"))
        {
            var p = WallBuilder.Find(name);
            crags.Wake(p.foot);
            Physics.SyncTransforms();
            if (only.Length == 0 || only.Contains("a-below")) Shot(name + "-a-below", p.At(-2, 1.65f, 3.4f), p.At(0.5f, p.high * 0.6f, 0));
            var bot = new WallBot(5, climber);
            int shots = 0, palms = 0, sunk = 0, through = 0;
            float deepest = 0;
            bot.Moved = () =>
            {
                var sim = climber.Sim;
                for (int h = 0; h < 2; h++)
                    if (sim.Limbs[h].On) { float deep = HandShape.Sunk(climber.Hands[h], h == 0 ? -1 : 1); palms++; if (deep > 0.004f) sunk++; deepest = Mathf.Max(deepest, deep); if (Through(climber.Hands[h], sim.Out)) through++; }
                if (sim.Hips.y - p.foot.y < p.high * (0.3f + 0.4f * shots) || shots > 1) return;
                shots++;
                player.GetComponent<StandInLegs>().Draw();
                player.GetComponent<Hands>().Draw(1 / 30f);
                var (at, turn) = (cam.transform.position, cam.transform.rotation);
                cam.targetTexture = rt;
                Body(name + "-b-eyes-" + shots);
                if (shots == 1) { day.Show(19.5f); Body(name + "-b-eyes-dusk"); day.Show(12); }
                cam.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(-sim.Out, Vector3.up)) * Quaternion.Euler(72, 0, 0);
                Lay(climber); // the shoulders lie elsewhere for one who looks down
                player.GetComponent<StandInLegs>().Draw();
                player.GetComponent<Hands>().Draw(0);
                Body(name + "-d-down-" + shots);
                if (shots == 1) { day.Show(19.5f); Body(name + "-d-down-dusk"); day.Show(12); }
                else // the shoe as he sees it, but near
                {
                    float wide = cam.fieldOfView;
                    cam.transform.LookAt(sim.LimbAt(3)); cam.fieldOfView = 18; Body(name + "-e-shoe"); cam.fieldOfView = wide;
                }
                cam.transform.SetPositionAndRotation(sim.Hips + sim.Out * 2.6f + sim.Right * 2 + Vector3.up * 0.9f, default);
                cam.transform.LookAt(sim.Hips + Vector3.up * 0.2f);
                if (shots == 2) Body(name + "-c-beside");
                cam.transform.SetPositionAndRotation(at, turn);
            };
            bool up = bot.Climb(p);
            Debug.Log($"WALLEYES {name} {(up ? "up" : "NOT")} {bot.time:0} s, {bot.moves} moves,{bot.log} palms in the rock {sunk} of {palms}, deepest {deepest * 1000:0} mm, forearms {through}; weakest hand {bot.weakest:0.00} at {bot.weakAt - p.foot.y:0.0} m, longest without a rest {bot.longest:0.0} m at {bot.longAt - p.foot.y:0.0} of {p.high:0.0} m, {bot.slips} slips, {bot.falls} falls");
        }
        Debug.Log("WALL SEEN");
    }

    static void Lay(Climber climber)
    {
        var arm = typeof(Climber).GetMethod("Arm", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        for (int h = 0; h < 2; h++) arm.Invoke(climber, new object[] { h, 0f });
    }

    static void Body(string name)
    {
        if (only.Length > 0 && !only.Any(name.EndsWith)) return;
        BodyCheck.Render(cam, 30);
        RenderTexture.active = rt;
        var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        File.WriteAllBytes($"Logs/wall/{name}.jpg", image.EncodeToJPG(88));
        Object.DestroyImmediate(image);
    }

    static void Wisps(float seconds)
    {
        foreach (var ps in Object.FindObjectsByType<ParticleSystem>()) ps.Simulate(seconds, true, false);
    }

    /// The three bivouacs: from the side, and what one sees sitting there.
    public static void Camps()
    {
        Open();
        var day = Object.FindAnyObjectByType<Day>();
        var hours = new[] { 18.2, 8.0, 5.9 };
        for (int i = 0; i < 3; i++)
        {
            var (name, at, yaw) = WallBuilder.Camps[i];
            day.Show(hours[i]);
            var turn = Quaternion.Euler(0, yaw, 0);
            var spot = new Vector3(at.x, Y(at.x, at.z), at.z);
            if (i < 2) Shot($"camp-{name}", spot + turn * new Vector3(3.4f, 1.9f, 1.3f), spot + turn * new Vector3(-0.8f, 0.2f, -0.6f), 70);
            Shot($"camp-{name}-view", spot + Vector3.up * 1.05f, spot + Vector3.up * 0.85f + turn * Vector3.forward * 4, 65);
        }
        Debug.Log("CAMPS SEEN");
    }

    /// Dawn on the summit, and the hand that lays the stone.
    public static void Summit()
    {
        Open();
        Physics.SyncTransforms();
        var day = Object.FindAnyObjectByType<Day>();
        var top = On(Sites.Summit.x, Sites.Summit.y, 0);
        day.Show(5.75);
        Shot("summit-dawn", On(Sites.Summit.x - 4.5f, Sites.Summit.y + 1.5f), top + new Vector3(8, 0.4f, -1.5f));
        day.Show(6.1);
        Shot("summit-mist", On(Sites.Summit.x + 4, Sites.Summit.y - 14), WallBuilder.North(500, 500, 300));
        Shot("camp-summit", WallBuilder.Camps[2].at + new Vector3(0.5f, 2, 4.2f), WallBuilder.Camps[2].at + new Vector3(0, 0.4f, -1));
        var player = GameObject.Find("Player");
        var stone = Object.FindAnyObjectByType<SummitStone>();
        var side = Holds.Flat(stone.stone.position - top, Vector3.right);
        side = Holds.Flat(stone.place.position - top, Vector3.right);
        player.transform.SetPositionAndRotation(On(stone.place.position.x + side.x * 0.75f, stone.place.position.z + side.z * 0.75f, 0.05f), Quaternion.LookRotation(-side));
        cam.transform.localPosition = Vector3.up * 1.65f;
        cam.transform.localRotation = Quaternion.Euler(28, 0, 0);
        foreach (var part in new MonoBehaviour[] { player.GetComponent<Walker>(), stone })
            foreach (var call in new[] { "Awake", "Start" })
                part.GetType().GetMethod(call, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.Invoke(part, null);
        stone.Begin();
        cam.targetTexture = rt;
        cam.fieldOfView = 65;
        for (int i = 0; i < 75; i++)
        {
            stone.Lay(1 / 30f);
            if (i is 26 or 50 or 71) Body("summit-stone-" + i);
            if (i == 50) Debug.Log($"STONE {stone.stone.GetComponentInChildren<Renderer>().bounds.size} at {cam.transform.InverseTransformPoint(stone.stone.position)} from the eye");
        }
        Debug.Log("SUMMIT SEEN");
    }

    /// Rope and pitons: the rope runs round the rock and not through it, it holds a long fall, and every piton comes back.
    public static void Rope()
    {
        Open();
        void Must(bool ok, string what) { if (!ok) throw new System.Exception("ROPE FAILED: " + what); }
        foreach (var name in new[] { "p07", "p05" })
        {
            var p = WallBuilder.Find(name);
            Object.FindAnyObjectByType<Crags>().Wake(p.foot);
            Physics.SyncTransforms();
            var bot = new WallBot(4);
            var sim = bot.sim;
            int pieces = 0, through = 0, turns = 0;
            bool thrown = false, caught = false;
            sim.Happened += (e, _, _) => caught |= thrown && e == ClimbEvent.RopeCaught;
            bot.Moved = () =>
            {
                Must(sim.Carried + sim.Pitons.Count + sim.Left.Count == ClimbSim.Rack, "pitons are neither lost nor made");
                for (int i = 0; i <= sim.Rope.Count && sim.Rope.Count > 0; i++)
                {
                    if (i == 0) continue;
                    var to = i == sim.Rope.Count ? sim.Hips + sim.Out * 0.1f : sim.Rope[i].At;
                    pieces++;
                    if (Physics.Linecast(sim.Rope[i - 1].At, to)) through++;
                }
                turns = Mathf.Max(turns, sim.Rope.Count - sim.Pitons.Count);
                if (thrown || sim.Pitons.Count < 2) return;
                thrown = true;
                sim.Throw(sim.Hips + sim.Out * 0.7f);
            };
            bool up = bot.Climb(p);
            Must(thrown, "two pitons were set");
            Must(caught, "the rope caught the fall");
            while (sim.Left.Count > 0) sim.Take(sim.Left[0]);
            Must(sim.Carried == ClimbSim.Rack && sim.Rope.Count == 0 && sim.Pitons.Count == 0, "all pitons are back");
            Debug.Log($"ROPE {name} {(up ? "up" : "not up")}: {through} of {pieces} stretches of rope touch rock, up to {turns} turns over edges");
        }
        Debug.Log("ROPE HOLDS");
    }

    /// The whole safer line, twenty times or as often as Logs/wall/line.txt says: each climber does every pitch in turn. Who finds no way on for a quarter of an hour goes down to the ledge
    /// and tries again, up to three times; a death ends his day.
    public static void Line()
    {
        Open();
        Physics.SyncTransforms();
        var crags = Object.FindAnyObjectByType<Crags>();
        int top = 0, runs = File.Exists("Logs/wall/line.txt") ? int.Parse(File.ReadAllText("Logs/wall/line.txt")) : 20;
        var times = new System.Collections.Generic.List<float>();
        for (int seed = 0; seed < runs; seed++)
        {
            float time = 0;
            int falls = 0, tries = 0;
            string end = "";
            foreach (var p in WallBuilder.Pitches.Where(p => !p.bold))
            {
                crags.Wake(p.foot);
                Physics.SyncTransforms();
                bool up = false, dead = false;
                for (int k = 0; k < 3 && !up && !dead; k++, tries++)
                {
                    var bot = new WallBot(1000 + seed * 101 + k * 7 + System.Array.IndexOf(WallBuilder.Pitches, p) * 13);
                    up = bot.Climb(p);
                    dead = bot.sim.State == ClimbState.Dead;
                    time += bot.time;
                    falls += bot.falls;
                }
                if (!up) { end = $"{(dead ? "died on" : "beaten by")} {p.name}"; break; }
            }
            if (end == "") { top++; times.Add(time); }
            Debug.Log($"WALLLINE {seed}: {(end == "" ? "summit" : end)}, {time / 60:0} min of climbing, {tries} starts, {falls} falls into the rope");
        }
        times.Sort();
        Debug.Log($"WALL LINED {top} of {runs}" + (top > 0 ? $", {times[0] / 60:0} to {times[^1] / 60:0} min, half under {times[top / 2] / 60:0}" : ""));
    }
}
