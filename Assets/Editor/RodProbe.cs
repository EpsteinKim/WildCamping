using System.Linq;
using System.Reflection;
using UnityEngine;

/// The rods as RodBeam bends them, in edit mode with the game's Angler.
/// Tools/unity.sh TackleCheck.RodCast (RodFight, RodFightFloat, RodFly) "TACKLE SEEN": strips of 12 frames, from the eye and from the side, of a
/// float cast, a fight with a 1 kg rainbow trout on the lure rod and the float rod, and a fly cast. Tools/unity.sh TackleCheck.RodMeasures "RODS MEASURED": what must not
/// change with the rod: how far the float goes for each hold, how far the fly goes, and how fights end (landed, line broken, hook thrown).
public static partial class TackleCheck
{
    static readonly BindingFlags Inside = BindingFlags.Instance | BindingFlags.NonPublic;

    static void Hooked(string kind, float kg, Vector3 at)
    {
        var s = Species.Of(kind);
        typeof(Angler).GetMethod("Be", Inside).Invoke(angler, new object[] { s, kg });
        foreach (var f in new[] { "thrown", "splashed", "deep" }) typeof(Angler).GetField(f, Inside).SetValue(angler, true);
        angler.Sim.Hook(at, kg, s.might + s.pull * kg, s.nature);
    }

    /// Twelve frames `gap` seconds apart from the eye and from a camera beside the angler, as two sheets of 4 by 3.
    static void Pair(string name, float gap, System.Action step, Vector3 sideAt, Vector3 lookAt, System.Func<(Vector3 at, Vector3 look)> follow = null, int cells = 12)
    {
        int rows = cells / 4;
        var side = new GameObject("Side camera").AddComponent<Camera>();
        side.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
        (side.nearClipPlane, side.fieldOfView) = (0.05f, 55);
        side.transform.SetPositionAndRotation(sideAt, Quaternion.LookRotation(lookAt - sideAt));
        const int w = 640, h = 360;
        var eyeSheet = new Texture2D(w * 4, h * rows, TextureFormat.RGB24, false);
        var sideSheet = new Texture2D(w * 4, h * rows, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        // The eye's picture set while stepping: lines are made a pixel or two wide for the picture they are drawn into, and stepped for 1440
        // and drawn at 360 the fly line fell into dots (Angler.Pixel).
        cam.targetTexture = small; cam.fieldOfView = 60;
        for (int k = 0; k < cells; k++)
        {
            if (k > 0) for (float t = 0; t < gap - 1e-4f; t += 1 / 60f) step();
            else step(); // once after the eye's picture was set, or the first cell had the lines drawn for the one before, a third as wide
            if (follow != null) { var (fa, fl) = follow(); side.transform.SetPositionAndRotation(fa, Quaternion.LookRotation(fl - fa)); }
            foreach (var (c, sheet) in new[] { (cam, eyeSheet), (side, sideSheet) })
            {
                c.targetTexture = small;
                if (c == cam) c.fieldOfView = 60;
                // From the eye the pose is held over 8 renders, or the frame before shows through (temporal antialiasing); the side 2. One pair a run
                // keeps the renders near the limit (AGENT_RULES: memory is freed only between runs).
                // Close by, the line drawn for the eye's distance is a broad ribbon: left out of those pictures.
                var thread = follow != null && c != cam ? Of<LineRenderer>(angler, "line") : null;
                if (thread) thread.enabled = false;
                BodyCheck.Render(c, c == cam ? 8 : 2);
                if (thread) thread.enabled = true;
                RenderTexture.active = small;
                sheet.ReadPixels(new Rect(0, 0, w, h), (k % 4) * w, (rows - 1 - k / 4) * h);
                c.targetTexture = c == cam ? small : null;
            }
        }
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes($"{folder}/{name}-eye.jpg", eyeSheet.EncodeToJPG(88));
        System.IO.File.WriteAllBytes($"{folder}/{name}-side.jpg", sideSheet.EncodeToJPG(88));
        Object.DestroyImmediate(side.gameObject);
        cam.targetTexture = rt;
        cam.fieldOfView = 65;
    }

    static (Vector3 at, Vector3 look) SideOf(float back = 0.6f)
    {
        var rod = angler.Rod;
        var mid = rod.TransformPoint(0, 0, 1.2f);
        var right = Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized;
        var ahead = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
        return (mid + right * 3.2f - ahead * back + Vector3.up * 0.2f, mid + ahead * 1.2f);
    }

    // One kind of strip a run, two sheets each: the edit mode's memory is only freed between runs.
    public static void RodCast() => Cast(Tackle.Float);
    public static void RodCastLure() => Cast(Tackle.Lure);
    static void Cast(Tackle way) => Run("rods-cast", 12, () =>
    {
        var shore = Shore();
        Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
        // The float: held back, let go, the follow through and the float landing. Every 0.15 s.
        angler.TakeUp(way, true);
        for (int i = 0; i < 150; i++) Step();
        var (sideAt, lookAt) = SideOf();
        int frame = 0;
        angler.Hold = true;
        Pair($"{way.ToString().ToLower()}-cast", 0.15f, () => { if (++frame == 57) angler.Hold = false; Step(); }, sideAt, lookAt); // drawn 0.95 s, then 0.8 s of the throw
        angler.Hold = false;
    });

    /// What the player sees of the float cast from the release to the settled float, every 0.15 s, 16 cells at half the screen's size, the eye
    /// still: can the float in flight, the line and the landing be found? One picture a run. TackleCheck.RodFlightNoonNear and the rest.
    public static void RodFlightNoonNear() => Flight("noon-near", 12, 0.25f);
    public static void RodFlightNoonFar() => Flight("noon-far", 12, 1.3f);
    public static void RodFlightDuskNear() => Flight("dusk-near", 19.6, 0.25f);
    public static void RodFlightDuskFar() => Flight("dusk-far", 19.6, 1.3f);
    static void Flight(string name, double hour, float hold) => Run("rods-flight", hour, () =>
    {
        var shore = Shore();
        Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
        angler.TakeUp(Tackle.Float, true);
        for (int i = 0; i < 150; i++) Step();
        angler.Hold = true;
        for (float t = 0; t < hold - 0.15f; t += 1 / 60f) Step();
        const int w = 960, h = 540;
        int cells = hold > 1 ? 24 : 16, rows = cells / 4; // the long cast is 2.6 s in the air
        var sheet = new Texture2D(w * 4, h * rows, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var bobber = Of<Transform>(angler, "bobber");
        // The walker turns the eye in play; here its pitch is put on the eye after each step, so the eye's following the float shows.
        var walker = player.GetComponent<Walker>();
        walker.Pitch = Mathf.DeltaAngle(0, cam.transform.localEulerAngles.x);
        for (int k = 0; k < cells; k++)
        {
            if (k > 0) for (float t = 0; t < 0.15f - 1e-4f; t += 1 / 60f) { if (k == 1) angler.Hold = false; Step(); cam.transform.localRotation = Quaternion.Euler(walker.Pitch, 0, 0); }
            cam.targetTexture = small;
            cam.fieldOfView = 65;
            BodyCheck.Render(cam, 8);
            RenderTexture.active = small;
            sheet.ReadPixels(new Rect(0, 0, w, h), (k % 4) * w, (rows - 1 - k / 4) * h);
            var f = bobber.position;
            var sp = cam.WorldToViewportPoint(f);
            float d = Vector3.Distance(cam.transform.position, f);
            float px = 0.05f * bobber.localScale.x / (2 * d * Mathf.Tan(32.5f * Mathf.Deg2Rad)) * 1440;
            Debug.Log($"RODS flight {name} cell {k + 1}: float {d:0.0} m away, {f.y - angler.Sim.FloatPosition.y + angler.Sim.FloatPosition.y - shore.y:0.0} m over the shore, at ({sp.x:0.00}, {sp.y:0.00}) of the view{(sp.z < 0 ? " behind" : "")}, {px:0.0} px wide at 1440p, the eye at {walker.Pitch:0.0} deg, drawn {f.y - Of<float>(angler, "waterAt"):0.00} m over the water (the sim {angler.Sim.FloatPosition.y - Of<float>(angler, "waterAt"):0.00}), splashed {Of<bool>(angler, "splashed")}");
            cam.targetTexture = null;
        }
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes($"{folder}/flight-{name}.jpg", sheet.EncodeToJPG(90));
        cam.targetTexture = rt;
    });

    /// The 3.7 m float rod from the eye and the side, every 0.3 s: at rest, the cast (held 0.8 s), the float out, the strike, a 1 kg trout on.
    public static void RodFloat() => Run("rods-float", 12, () =>
    {
        var shore = Shore();
        Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
        angler.TakeUp(Tackle.Float, true);
        for (int i = 0; i < 150; i++) Step();
        var (sideAt, lookAt) = SideOf(0.6f);
        float t = 0;
        Pair("float-rod", 0.3f, () =>
        {
            t += 1 / 60f;
            angler.Hold = t is > 0.6f and < 1.4f || t is > 2.7f and < 2.75f; // the cast, then the strike
            if (Mathf.Abs(t - 3.0f) < 0.5f / 60) Hooked("무지개송어", 1, shore + new Vector3(-14, -1, 1));
            angler.Reel = t > 3.0f && angler.Sim.Tension < 7;
            Step();
        }, sideAt, lookAt);
        angler.Hold = angler.Reel = false;
    });

    /// A rod with a 0.5 kg and a 2 kg trout on, 14 m out, reeled whenever the line is under 7 N, every 0.25 s, from the eye and the side:
    /// four pictures, one run. TackleCheck.RodFishFloat, RodFishLure, RodFishFly.
    public static void RodFishFloat() => Fish(Tackle.Float, 0.5f, 2);
    public static void RodFishLure() => Fish(Tackle.Lure, 0.5f, 2);
    public static void RodFishFly() => Fish(Tackle.Fly, 0.5f, 2);
    /// One fish a run, now that the eye's pictures take 8 renders a cell.
    public static void RodFishFloat2() => Fish(Tackle.Float, 2);
    static void Fish(Tackle way, params float[] weights) => Run("rods-fish", 12, () =>
    {
        var shore = Shore();
        foreach (float kg in weights)
        {
            Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
            angler.TakeUp(way, true);
            for (int i = 0; i < 150; i++) Step();
            Hooked("무지개송어", kg, shore + new Vector3(-14, -1, 1));
            for (int i = 0; i < 60; i++) { angler.Reel = angler.Sim.Tension < 7; Step(); } // into the fight pose
            var (sideAt, lookAt) = SideOf(1.5f);
            float most = 0; int frame = 0; var pulls = new System.Text.StringBuilder();
            Pair($"{way.ToString().ToLower()}-{kg}kg", 0.25f, () =>
            {
                angler.Reel = angler.Sim.Tension < 7; Step(); most = Mathf.Max(most, angler.Sim.Tension);
                if (++frame % 15 == 0) pulls.Append($" {frame / 15}: {angler.Sim.Tension:0.0} N");
            }, sideAt, lookAt);
            Debug.Log($"RODS {way} {kg} kg, the pull at each cell:{pulls}");
            angler.Reel = false;
            Debug.Log($"RODS {way} {kg} kg: {angler.Sim.Fish}, the line up to {most:0.0} N");
        }
    });

    /// A fight: a 1 kg rainbow hooked 14 m out, reeled whenever the line is under 7 N, every 0.25 s.
    public static void RodFight() => Fight(Tackle.Lure);
    public static void RodFightFloat() => Fight(Tackle.Float);
    static void Fight(Tackle way) => Run("rods-fight", 12, () =>
    {
        var shore = Shore();
        Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
        angler.TakeUp(way, true);
        for (int i = 0; i < 150; i++) Step();
        Hooked("무지개송어", 1, shore + new Vector3(-14, -1, 1));
        var (sideAt, lookAt) = SideOf(1.5f);
        Pair($"fight-{(way == Tackle.Lure ? "lure" : "float")}", 0.25f, () => { angler.Reel = angler.Sim.Tension < 7; Step(); }, sideAt, lookAt);
        angler.Reel = false;
        Debug.Log($"RODS fight {way}: after 3 s {angler.Sim.Fish}, tension {angler.Sim.Tension:0.0} N, line {angler.Sim.LineLength:0.0} m");
    });

    /// The fly, as filmed: back, wait, forward, wait (a stroke and its wait about 1.1 s, reference-rods.md), from a line already out on the water. Every 0.2 s.
    public static void RodFly() => Run("rods-fly", 12, () =>
    {
        var shore = Shore();
        Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
        angler.TakeUp(Tackle.Fly, true);
        for (int i = 0; i < 150; i++) Step();
        var line = Of<FlyLine>(angler, "cast");
        // First the line out: two false casts and a delivery, not drawn.
        for (int stroke = 0; stroke < 4; stroke++) { angler.Hold = stroke % 2 == 0; float t = 0; for (; t < 0.45f || t < 1.7f && line.Straight < 0.8f; t += 1 / 60f) Step(); }
        angler.Hold = false;
        for (int i = 0; i < 180; i++) Step();
        var (sideAt, lookAt) = SideOf(0.2f);
        // Further out to the side and higher, to have the whole of both loops, behind and in front, in the picture.
        var out_ = sideAt - lookAt; out_.y = 0;
        (sideAt, lookAt) = (sideAt + out_.normalized * 6 + Vector3.up * 1.2f, lookAt + Vector3.up * 1.6f);
        float held = 0, ripe = -1;
        angler.Hold = true;
        Pair("fly-cast", 0.2f, () =>
        {
            // Forward a tenth of a second after the line lies straight behind (the tug, the sound, the rumble); back again 1.1 s after that.
            held += 1 / 60f;
            if (angler.Hold && line.Ripe && ripe < 0) ripe = held;
            if (angler.Hold && (ripe >= 0 && held > ripe + 0.1f || held > 2.5f) || !angler.Hold && held > 1.1f) { held = 0; ripe = -1; angler.Hold = !angler.Hold; }
            Step();
        }, sideAt, lookAt);
        angler.Hold = false;
        Debug.Log($"RODS fly: line {line.Length:0.0} m, fly {Vector3.Distance(line.Fly, cam.transform.position):0.0} m from the eye, wet {line.Wet}");
    });

    /// The leader turning over: a first cast from the line just tied on, forward 0.1 s after the tug, its last 1.2 s every 0.1 s from the eye
    /// and the side (fly-turn), then the line lying on the water every 0.5 s (fly-lies). Logged: when it came down, how far, and how far the
    /// leader reached past the fly line's end.
    public static void RodFlyTurn() => Run("rods-flyturn", 12, () =>
    {
        var shore = Shore();
        Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
        angler.TakeUp(Tackle.Fly, true);
        for (int i = 0; i < 150; i++) Step();
        var line = Of<FlyLine>(angler, "cast");
        var feet = angler.transform.position;
        angler.Hold = true;
        float held = 0, ripe = -1, gone = 0, down = -1;
        for (; held < 2.5f && !(ripe >= 0 && held > ripe + 0.1f); held += 1 / 60f) { if (line.Ripe && ripe < 0) ripe = held; Step(); }
        angler.Hold = false;
        float Reach() { var to = line.Fly - line.Points[line.Count - 1]; to.y = 0; return Vector3.Dot(line.Fly - line.Points[FlyLine.LeaderPieces], to.normalized); }
        void Watch() { gone += 1 / 60f; if (down < 0 && !line.Casting) { down = gone; Debug.Log($"RODS flyturn: down {gone:0.00} s after the release, line {line.Length:0.0} m, fly {Flat(line.Fly - feet):0.0} m from the feet, leader past the line's end {Reach():0.00} of {FlyLine.LeaderPieces * FlyLine.Piece:0.00} m"); } Step(); }
        for (; gone < 1.2f; ) Watch();
        var (sideAt, lookAt) = SideOf(0.2f);
        var out_ = sideAt - lookAt; out_.y = 0;
        (sideAt, lookAt) = (sideAt + out_.normalized * 6 + Vector3.up * 1.2f, lookAt + Vector3.up * 1.6f);
        Pair("fly-turn", 0.1f, Watch, sideAt, lookAt);
        Pair("fly-lies", 0.5f, Watch, sideAt, lookAt, null, 4);
        Debug.Log($"RODS flyturn: ripe at {ripe:0.00} s, after 3.6 s leader past the line's end {Reach():0.00} m, wet {line.Wet}");
    });

    /// Where the fly comes down: six casts at a mark (9.9 m, 13.5 after false casts), as WalkCheck throws (back till the tug, 0.3 s more, forward), the first
    /// from the line just tied on, then each picked up off the water, the look turned 12 degrees left, back, right between them. Logged: how
    /// far each fell aside of the mark (+ right) and beyond it. The fourth cast from the eye every 0.1 s from 1 s after the release (fly-aim).
    public static void RodFlyAim() => Run("rods-flyaim", 12, () =>
    {
        var shore = Shore();
        var stand = shore + new Vector3(1.5f, 0, 0);
        Stand(stand, shore + new Vector3(-12, 0.6f, 0));
        angler.TakeUp(Tackle.Fly, true);
        for (int i = 0; i < 150; i++) Step();
        var line = Of<FlyLine>(angler, "cast");
        var feet = angler.transform.position;
        var mark = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(mark.GetComponent<Collider>());
        mark.transform.localScale = new Vector3(0.5f, 0.01f, 0.5f);
        float[] turns = { 0, -12, 0, 12, 0, -12 };
        int[] falses = { 0, 0, 0, 0, 2, 3 }; // the last two after false casts, the line some 12 to 13 m
        string all = "";
        for (int c = 0; c < 6; c++)
        {
            var way = Quaternion.Euler(0, turns[c], 0) * Vector3.left;
            var at = feet + way * (falses[c] > 0 ? 13.5f : 9.9f); at.y = Of<float>(angler, "waterAt");
            mark.transform.position = at;
            Stand(stand, at);
            float gone = 0;
            void Fly() { gone += 1 / 60f; Step(); }
            for (int k = 0; k <= falses[c]; k++)
            {
                float held = 0, ripe = -1;
                angler.Hold = true;
                for (; held < 4 && !(ripe >= 0 && held > ripe + 0.3f); held += 1 / 60f) { if (line.Ripe && ripe < 0) ripe = held; Step(); }
                angler.Hold = false;
                if (k < falses[c]) for (float t = 0; t < 1.1f; t += 1 / 60f) Step();
            }
            if (c == 4) { for (; gone < 1; ) Fly(); Pair("fly-aim", 0.1f, Fly, cam.transform.position + Vector3.Cross(Vector3.up, way) * 4 + Vector3.up, at); }
            for (; line.Casting && gone < 6; ) Fly();
            for (int i = 0; i < 60; i++) Step();
            var off = line.Fly - feet; off.y = 0;
            float aside = Vector3.Dot(off, Vector3.Cross(Vector3.up, way)), out_ = Vector3.Dot(off, way);
            all += $" {aside:+0.00;-0.00}/{out_:0.0}";
            Debug.Log($"RODS flyaim {c}: {falses[c]} false casts, look turned {turns[c]}, down {gone:0.00} s after, line {line.Length:0.0} m, {aside:+0.00;-0.00} m aside of the look, {out_:0.0} m out along it from the feet");
            for (int i = 0; i < 120; i++) Step();
        }
        Debug.Log($"RODS flyaim: aside/out{all}");
    });

    /// Four throws at 13.5 m after three false casts each (back till the tug, 0.3 s more; 1.1 s forward), the look turned 0, -12, 0, 12.
    /// Logged for every stroke: when it was let go, a frame later the line's heading, the tip and the fly from the feet, and whether a
    /// branch behind spoiled it (Brush); for each throw where the fly came down. The first throw's delivery every 0.1 s from the lake (fly-far).
    public static void RodFlyFar() => Run("rods-flyfar", 12, () =>
    {
        var shore = Shore();
        var stand = shore + new Vector3(1.5f, 0, 0);
        Stand(stand, shore + new Vector3(-12, 0.6f, 0));
        angler.TakeUp(Tackle.Fly, true);
        for (int i = 0; i < 150; i++) Step();
        var line = Of<FlyLine>(angler, "cast");
        var feet = angler.transform.position;
        float[] turns = { 0, -12, 0, 12 };
        string all = "";
        for (int c = 0; c < 4; c++)
        {
            var way = Quaternion.Euler(0, turns[c], 0) * Vector3.left;
            var at = feet + way * 13.5f; at.y = Of<float>(angler, "waterAt");
            Stand(stand, at);
            var right = Vector3.Cross(Vector3.up, way);
            string Where(Vector3 p) { var o = p - feet; return $"({Vector3.Dot(o, right):+0.0;-0.0} aside, {Vector3.Dot(o, way):+0.0;-0.0} out, {o.y:0.0} up)"; }
            bool spoiled = false;
            void Watch() { Step(); if (Of<float>(angler, "brushed") > 0.98f) spoiled = true; }
            for (int k = 0; k <= 3; k++)
            {
                float held = 0, ripe = -1;
                angler.Hold = true; spoiled = false;
                for (; held < 4 && !(ripe >= 0 && held > ripe + 0.3f); held += 1 / 60f) { if (line.Ripe && ripe < 0) ripe = held; Watch(); }
                bool backSpoiled = spoiled; spoiled = false;
                angler.Hold = false;
                Watch();
                var heading = Of<Vector3>(line, "heading");
                Debug.Log($"RODS flyfar {c}.{k}: let go after {held:0.00} s (tug {ripe:0.00}), line {line.Length:0.0} m, straight {line.Straight:0.00}, loaded {line.Loaded:0.00}, heading {Vector3.SignedAngle(way, heading, Vector3.up):0} deg off the look ({heading.magnitude:0.0} long), tip {Where(Of<Vector3>(angler, "tip"))}, fly {Where(line.Fly)}, wet {line.Wet}, branch on the back cast {backSpoiled}");
                if (k < 3) { for (float t = 0; t < 1.1f; t += 1 / 60f) Watch(); Debug.Log($"RODS flyfar {c}.{k}: forward {(spoiled ? "SPOILED by a branch" : "clear")}, fly {Where(line.Fly)}, casting {line.Casting}"); }
            }
            float gone = 0;
            void Fly() { gone += 1 / 60f; Watch(); }
            if (c == 0) Pair("fly-far", 0.1f, Fly, feet + way * 7 + right * 7 + Vector3.up * 1.2f, feet + way * 6 + Vector3.up * 2.5f);
            for (; line.Casting && gone < 6; ) Fly();
            for (int i = 0; i < 60; i++) Step();
            var off = line.Fly - feet; off.y = 0;
            float aside = Vector3.Dot(off, right), out_ = Vector3.Dot(off, way);
            all += $" {aside:+0.00;-0.00}/{out_:0.0}";
            Debug.Log($"RODS flyfar {c}: down {gone:0.00} s after, line {line.Length:0.0} m, {aside:+0.00;-0.00} m aside of the look, {out_:0.0} m out, delivery {(spoiled ? "SPOILED by a branch" : "clear")}");
            for (int i = 0; i < 120; i++) Step();
        }
        Debug.Log($"RODS flyfar: aside/out{all}");
    });

    /// A crucian's lift bite on the float some 14 m out, from the eye, enlarged (the eye's place, 13 degrees of view on the float): a cell as it
    /// takes, then every 0.15 s; at noon (float-lift-day) and at 19:54 (float-lift-dusk), and the whole view at the last cell of each. Logged: the
    /// sim's float and Raised, the drawn float's lean from upright, and the deepest drawn point of the line within 1 m of the float.
    public static void RodFloatLift() => Run("rods-floatlift", 12, () =>
    {
        var shore = Shore();
        var bobber = Of<Transform>(angler, "bobber");
        var drawn = Of<LineRenderer>(angler, "line");
        const int w = 480, h = 480;
        foreach (var (name, hour, hold) in new[] { ("far", 12.0, 1.42f), ("day", 12.0, 1.3f), ("dusk", 19.9, 1.3f) })
        {
            Object.FindAnyObjectByType<Day>()?.Show(hour);
            Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-14, 0.6f, 0));
            angler.TakeUp(Tackle.Float, true);
            for (int i = 0; i < 150; i++) Step();
            angler.Hold = true;
            for (float t = 0; t < hold; t += 1 / 60f) Step();
            angler.Hold = false;
            for (int i = 0; i < 600; i++) Step();
            Stand(angler.transform.position, angler.Sim.FloatPosition);
            for (int i = 0; i < 240; i++) Step();
            BodyCheck.Render(cam, 8);
            Shot($"float-rest-{name}-whole"); // settled, the slack taken up, no bite
            var crucian = Species.Of("붕어");
            typeof(Angler).GetMethod("Be", Inside).Invoke(angler, new object[] { crucian, 0.4f }); // as Meet, without asking whether this water has crucians
            bool who = angler.Sim.SendFish(angler.Sim.HookPosition + new Vector3(1.5f, -0.3f, 1.5f), 0.4f, 12, crucian.nature);
            for (int i = 0; i < 60 * 40 && angler.Sim.Fish != FishState.Taking; i++) Step();
            Debug.Log($"RODS floatlift {name}: met {who}, {angler.Sim.Fish}, float {Vector3.Distance(cam.transform.position, angler.Sim.FloatPosition):0.0} m away");
            var sheet = new Texture2D(w * 4, h * 3, TextureFormat.RGB24, false);
            var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            for (int k = 0; k < 12; k++)
            {
                if (k > 0) for (float t = 0; t < 0.15f - 1e-4f; t += 1 / 60f) Step();
                var keep = (cam.transform.rotation, cam.fieldOfView);
                cam.transform.rotation = Quaternion.LookRotation(bobber.position - cam.transform.position);
                (cam.targetTexture, cam.fieldOfView) = (small, 13);
                BodyCheck.Render(cam, 8);
                RenderTexture.active = small;
                sheet.ReadPixels(new Rect(0, 0, w, h), (k % 4) * w, (2 - k / 4) * h);
                (cam.transform.rotation, cam.fieldOfView) = keep;
                float deepest = 0; var f = bobber.position;
                for (int i = 0; i < drawn.positionCount; i++) { var p = drawn.GetPosition(i); if (new Vector2(p.x - f.x, p.z - f.z).magnitude < 1) deepest = Mathf.Min(deepest, p.y - Of<float>(angler, "waterAt")); }
                if (k is 0 or 8)
                {
                    string pts = ""; var eyeFlat = new Vector2(cam.transform.position.x, cam.transform.position.z);
                    for (int i = 0; i < drawn.positionCount; i++) { var p = drawn.GetPosition(i); float from = (new Vector2(p.x, p.z) - eyeFlat).magnitude; pts += $" {from:0.0}/{p.y - Of<float>(angler, "waterAt"):+0.00;-0.00}"; }
                    var b = bobber.GetComponentInChildren<Renderer>().bounds;
                    Debug.Log($"RODS floatlift {name} line from the eye (m out/height over the water):{pts}; float at {(new Vector2(f.x, f.z) - eyeFlat).magnitude:0.0}/{f.y - Of<float>(angler, "waterAt"):+0.00}, its bounds {b.min.y - f.y:+0.00;-0.00} to {b.max.y - f.y:+0.00}, scale {bobber.localScale.y:0.0}");
                }
                Debug.Log($"RODS floatlift {name} cell {k}: {angler.Sim.Fish}, raised {angler.Sim.Raised:0.00}, sim float {angler.Sim.FloatPosition.y - Of<float>(angler, "waterAt"):+0.000;-0.000} m, drawn lean {Vector3.Angle(bobber.up, Vector3.up):0} deg, line {deepest:0.00} m at its deepest within 1 m");
            }
            RenderTexture.active = null;
            System.IO.File.WriteAllBytes($"{folder}/float-lift-{name}.jpg", sheet.EncodeToJPG(90));
            cam.targetTexture = rt;
            BodyCheck.Render(cam, 8);
            Shot($"float-lift-{name}-whole");
            angler.Sim.Break(); for (int i = 0; i < 120; i++) Step(); // the rig away for the next pass, a new one tied on by TakeUp
        }
    });

    /// The line just after the strike three ways, a row each: as it was (no normals), with normals (generateLightingData), and in an Unlit
    /// colour of the same grey, at 0.1, 0.3, 0.5 and 0.8 s after the press, from the eye at noon. A 1 kg trout on at 0.2 s, as RodStrike.
    public static void RodStrikeLook() => Run("rods-strikelook", 12, () =>
    {
        var shore = Shore();
        var drawn = Of<LineRenderer>(angler, "line");
        var lit = drawn.sharedMaterial;
        var unlit = new Material(Shader.Find("HDRP/Unlit"));
        unlit.SetColor("_UnlitColor", new Color(0.62f, 0.64f, 0.62f, 1));
        const int w = 960, h = 540;
        var sheet = new Texture2D(w * 4, h * 3, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        for (int look = 0; look < 3; look++)
        {
            Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
            angler.TakeUp(Tackle.Float, true);
            (drawn.generateLightingData, drawn.sharedMaterial) = (look == 1, look == 2 ? unlit : lit);
            for (int i = 0; i < 150; i++) Step();
            angler.Hold = true;
            for (float t = 0; t < 0.4f; t += 1 / 60f) Step();
            angler.Hold = false;
            for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
            for (int i = 0; i < 240; i++) Step();
            angler.Hold = true; Step(); Step(); Step(); angler.Hold = false;
            float since = 3 / 60f; int cell = 0;
            foreach (float at in new[] { 0.1f, 0.3f, 0.5f, 0.8f })
            {
                for (; since < at; since += 1 / 60f)
                {
                    if (since < 0.2f && since + 1 / 60f >= 0.2f) Hooked("무지개송어", 1, angler.Sim.FloatPosition + Vector3.down * 0.8f);
                    angler.Reel = since > 0.2f && angler.Sim.Tension < 7;
                    Step();
                }
                cam.targetTexture = small; cam.fieldOfView = 65;
                BodyCheck.Render(cam, 8);
                RenderTexture.active = small;
                sheet.ReadPixels(new Rect(0, 0, w, h), cell++ * w, (2 - look) * h);
                cam.targetTexture = rt;
            }
            angler.Reel = false;
            Debug.Log($"RODS strikelook {look}: {angler.Sim.Fish}, tension {angler.Sim.Tension:0.0} N");
            angler.Sim.Break(); for (int i = 0; i < 60; i++) Step();
        }
        RenderTexture.active = null;
        (drawn.generateLightingData, drawn.sharedMaterial) = (false, lit);
        System.IO.File.WriteAllBytes($"{folder}/strike-look.jpg", sheet.EncodeToJPG(90));
    });

    /// The same cast at fixed frame times (16, 33, 60, 77 ms): held 1.0 s, let go, the float's flight followed to where it comes down.
    /// Logged each: the load at release (as held, and again with the load set to exactly 1.0 s to part load from flight), where the ring said,
    /// the frame it was launched, the rig at launch from the tip, and where it came down, all from the feet. Tools/unity.sh TackleCheck.RodCastSteps.
    public static void RodCastSteps() => Run("rods-caststeps", 12, () => CastSteps(Tackle.Float));
    public static void RodCastStepsLure() => Run("rods-caststeps", 12, () => CastSteps(Tackle.Lure));
    static void CastSteps(Tackle way)
    {
        var shore = Shore();
        var stand = shore + new Vector3(1.5f, 0, 0);
        foreach (bool exact in new[] { false, true })
        foreach (float step in new[] { 1 / 60f, 1 / 30f, 0.06f, 0.077f })
        {
            Stand(stand, shore + new Vector3(-12, 0.6f, 0));
            angler.TakeUp(way, true);
            for (float t = 0; t < 3; t += step) { angler.Tick(step); hands.Draw(step); }
            var feet = angler.transform.position;
            float Off(Vector3 p) => new Vector2(p.x - feet.x, p.z - feet.z).magnitude;
            angler.Hold = true;
            int frames = Mathf.RoundToInt(1.0f / step);
            for (int i = 0; i < frames; i++) { angler.Tick(step); hands.Draw(step); }
            if (exact) typeof(Angler).GetField("load", Inside).SetValue(angler, 1.0f);
            float load = Of<float>(angler, "load");
            var said = angler.Lands;
            angler.Hold = false;
            float gone = 0; Vector3 launchRig = default, launchAt = default; float launchSwing = 0, launchAfter = -1;
            bool was = false;
            for (int i = 0; i < 6 / step; i++)
            {
                angler.Tick(step); hands.Draw(step); gone += step;
                bool thrown = Of<bool>(angler, "thrown");
                if (thrown && !was) { launchAfter = gone; launchRig = angler.Sim.FloatPosition - angler.Tip; launchAt = Of<Vector3>(angler, "throwAt"); launchSwing = Of<float>(angler, "swing"); }
                was = thrown;
                if (Of<bool>(angler, "splashed")) break;
            }
            var down = angler.Sim.FloatPosition;
            for (float t = 0; t < 2; t += step) { angler.Tick(step); hands.Draw(step); }
            Debug.Log($"RODS caststeps {way} {(exact ? "load 1.0" : "as held")} {step * 1000:0} ms: load {load:0.000} s, ring said {(said is { } r ? Off(r).ToString("0.00") : "-")} m, launched {launchAfter:0.000} s after at swing {launchSwing:0}, speed {launchAt.magnitude:0.00}, rig from tip ({launchRig.x:+0.00;-0.00}, {launchRig.y:+0.00;-0.00}, {launchRig.z:+0.00;-0.00}), came down {gone:0.00} s after at {Off(down):0.00} m; 2 s later {Off(angler.Sim.FloatPosition):0.00} m, line {angler.Sim.LineLength:0.00} m; {Angler.LaunchNote}");
            angler.Sim.Break(); for (int i = 0; i < 30; i++) Step();
        }
    }

    /// The strike on the float rod, every 0.1 s: the float out and settled, the tap at the third cell, a 1 kg trout on at the fifth.
    public static void RodStrike() => Run("rods-strike", 12, () =>
    {
        var shore = Shore();
        Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
        angler.TakeUp(Tackle.Float, true);
        for (int i = 0; i < 150; i++) Step();
        angler.Hold = true;
        for (float t = 0; t < 0.4f; t += 1 / 60f) Step();
        angler.Hold = false;
        for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
        for (int i = 0; i < 240; i++) Step();
        var (sideAt, lookAt) = SideOf(0.6f);
        int frame = 0;
        Pair("strike", 0.1f, () =>
        {
            frame++;
            angler.Hold = frame is >= 12 and < 16;
            if (frame == 24) Hooked("무지개송어", 1, angler.Sim.FloatPosition + Vector3.down * 0.8f);
            angler.Reel = frame > 24 && angler.Sim.Tension < 7;
            Step();
        }, sideAt, lookAt);
        angler.Hold = angler.Reel = false;
    });

    /// The strike and the first 1.4 s of a 1 kg trout's pull, every 0.1 s from the eye and from the side, for each rod (as against
    /// Tools/handoff/reference-rods.md): the button down at 0.1 s, the fish on at 0.3 s. Logged: the blank's turn in its butt, middle and tip
    /// thirds, and how far the tip's last piece points off the line.
    /// Numbers only: after the strike, is the bent rod seen from the eye at the usual pitch of the view (some 8 degrees down to the water)?
    /// Float and lure, a 0.3, 1 and 3 kg trout hooked 10 m out to the left, ahead and to the right, struck at 0.1 s and on at 0.3 s, then
    /// 3 s of the fight with the line wound while it is under 7 N: the share of frames from 0.3 s on in which the tip, the middle of the bend
    /// and the line a metre past the tip lie within 0.05 to 0.95 of the picture, where the tip is in it, and the mean pull.
    public static void RodStrikeView() => Run("rods-strikeview", 12, () =>
    {
        var shore = Shore();
        var log = new System.Text.StringBuilder();
        var beam = default(RodBeam);
        foreach (var pose in sweep ?? new[] { (Angler.FloatUp, Angler.FloatAcross, Angler.FloatOut, Angler.FloatLow, Angler.FloatFwd) })
        foreach (var way in new[] { Tackle.Float, Tackle.Lure })
            foreach (float kg in sweep != null ? new[] { 1f } : new[] { 0.3f, 1, 3 })
                foreach (float side in new[] { -5f, 0, 5 })
                {
                    if (sweep != null && way == Tackle.Lure && pose != sweep[0]) continue;
                    (Angler.FloatUp, Angler.FloatAcross, Angler.FloatOut, Angler.FloatLow, Angler.FloatFwd) = pose;
                    if (way == Tackle.Float && side < 0) log.Append($"\n pose up {pose.Item1}, across {pose.Item2}, out {pose.Item3}, high {pose.Item4}, forward {pose.Item5}:");
                    UnityEngine.Random.InitState(5);
                    var at = shore + new Vector3(1.5f, 0, 0);
                    Stand(at, at + new Vector3(-12, -0.1f, 0));
                    Stand(player.transform.position, cam.transform.position + new Vector3(-12, -1.7f, 0));
                    angler.TakeUp(way, true);
                    for (int i = 0; i < 150; i++) Step();
                    angler.Hold = true;
                    for (float t = 0; t < 0.6f; t += 1 / 60f) Step();
                    angler.Hold = false;
                    for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
                    for (int i = 0; i < 120; i++) Step();
                    beam = Of<RodBeam>(angler, "beam");
                    float ends = 0, lateShare = 0;
                    int frames = 0, tipIn = 0, bendIn = 0, lineIn = 0; float pull = 0, lowX = 1, highX = 0, lowY = 1, highY = 0, upper = 0, seen = 0, cork = 0;
                    // The bend as the eye has it: the turn in the picture from the lowest tenth of the blank to the last tenth of it still inside.
                    Vector2 Flat(Vector3 w) { var v = cam.WorldToViewportPoint(w); return new Vector2(v.x * cam.aspect, v.y); }
                    float Seen(Vector3[] q)
                    {
                        int first = -1, last = -1;
                        for (int k = 1; k < RodBeam.Nodes; k++) { var v = cam.WorldToViewportPoint(q[k]); if (v.z > 0 && v.x is > 0 and < 1 && v.y is > 0 and < 1) { if (first < 0) first = k; last = k; } }
                        if (first < 0 || last - first < 6) return 0;
                        // How far the drawn blank bows from the straight line between its ends in the picture, per cent of that line: a stick 0,
                        // a quarter circle about 20. (The angle between its end pieces read 80 to 166 as the tip turned away into the picture.)
                        Vector2 a = Flat(q[first]), b = Flat(q[last]), chord = b - a; float most = 0;
                        for (int k = first + 1; k < last; k++) { var d = Flat(q[k]) - a; most = Mathf.Max(most, Mathf.Abs(d.x * chord.y - d.y * chord.x) / Mathf.Max(1e-5f, chord.magnitude)); }
                        float turn = 0, late = 0; int lastFifth = last - (last - first) / 5;
                        for (int k = first + 1; k < last; k++) { float t = Vector2.Angle(Flat(q[k]) - Flat(q[k - 1]), Flat(q[k + 1]) - Flat(q[k])); turn += t; if (k >= lastFifth) late += t; }
                        ends += Vector2.Angle(Flat(q[first + 1]) - Flat(q[first]), Flat(q[last]) - Flat(q[last - 1]));
                        lateShare += turn > 1 ? late / turn : 0;
                        return 100 * most / Mathf.Max(1e-5f, chord.magnitude);
                    }
                    bool In(Vector3 w) { var v = cam.WorldToViewportPoint(w); return v.z > 0 && v.x is > 0.05f and < 0.95f && v.y is > 0.05f and < 0.95f; }
                    for (int f = 0; f < 200; f++)
                    {
                        angler.Hold = f is >= 6 and < 12;
                        if (f == 18) Hooked("무지개송어", kg, at + new Vector3(-10, -0.6f, side) + Vector3.down * 0.4f);
                        angler.Reel = f > 18 && angler.Sim.Tension < 7;
                        Step();
                        if (f < 18) continue;
                        var p = beam.Points; int n = RodBeam.Nodes;
                        frames++;
                        if (In(p[n - 1])) tipIn++;
                        if (In(p[n * 2 / 3])) bendIn++;
                        var sim = angler.Sim.Line; Vector3 metre = p[n - 1];
                        for (int k = 1; k < sim.Length; k++) if (Vector3.Distance(sim[k], p[n - 1]) >= 1) { metre = sim[k]; break; }
                        if (In(metre)) lineIn++;
                        var v = cam.WorldToViewportPoint(p[n - 1]);
                        (lowX, highX, lowY, highY) = (Mathf.Min(lowX, v.x), Mathf.Max(highX, v.x), Mathf.Min(lowY, v.y), Mathf.Max(highY, v.y));
                        pull += angler.Sim.Tension;
                        upper += Vector3.Angle(p[n / 2 + 1] - p[n / 2], p[n - 1] - p[n - 2]); // the upper half's turn
                        if (f >= 60) { seen += Seen(p); cork += cam.WorldToViewportPoint(angler.Rod.position).y; } // from 1 s on
                        if (f == 100 && kg == 1 && side == 0) { var dump = new System.Text.StringBuilder(" nodes:"); for (int k = 0; k < n; k++) { var vp = cam.WorldToViewportPoint(p[k]); dump.Append($" ({vp.x:0.00},{vp.y:0.00},{vp.z:0.0})"); } log.Append(dump.Append($" seen {Seen(p):0}")); }
                    }
                    angler.Hold = angler.Reel = false;
                    log.Append($"\n  {way} {kg} kg {(side < 0 ? "left" : side > 0 ? "right" : "ahead")}: tip in {100f * tipIn / frames:0}%, bend {100f * bendIn / frames:0}%, line {100f * lineIn / frames:0}%; the tip at x {lowX:0.00} to {highX:0.00}, y {lowY:0.00} to {highY:0.00}; pull {pull / frames:0.0} N, the upper half turned {upper / frames:0} deg, bowed in the picture {seen / (frames - 42):0.0} %, ends {ends / (frames - 42):0} deg apart, {100 * lateShare / (frames - 42):0} % of the turn in the last fifth, the grip at y {cork / (frames - 42):0.00}, {angler.Sim.Fish}");
                    for (int i = 0; i < 60; i++) Step();
                }
        Debug.Log("RODS strike view" + log);
    });

    /// Numbers only: RodStrikeView's 1 kg fish, ahead, left and right, for some fight poses (Angler.FightUp, FightAcross, FightOut, FightLow).
    public static void RodBowSweep()
    {
        sweep = new[] { (15f, 0.2f, 0.06f, 0.12f, 0.1f), (25, 0.2f, 0.06f, 0.1f, 0.1f), (20, 0.35f, 0.06f, 0.12f, 0.1f), (30, 0.35f, 0.08f, 0.08f, 0.1f), (15, 0.45f, 0.06f, 0.12f, 0.1f), (35, 0.1f, 0.1f, 0.06f, 0.1f) };
        RodStrikeView();
    }
    static (float up, float across, float outward, float low, float fwd)[] sweep;

    /// Numbers only: 20 whole fights of a 1 kg trout on the float rod as the game plays them (hooked ahead at the float, wound while the pull is
    /// under 7 N, up to 40 s), seeds 1 to 20, with the change of side led by the fish's way across (Angler.LeadCrossing) and without:
    /// seconds of slack line (under 0.3 N) and hooks thrown. Nothing is carried by hand.
    public static void RodFightCount() => Run("rods-fightcount", 12, () =>
    {
        var shore = Shore();
        var log = new System.Text.StringBuilder();
        float over = Angler.FloatOver;
        foreach (bool lead in new[] { false, true })
        {
            (Angler.FloatAheadRight, Angler.FloatOver) = lead ? (true, over) : (false, -0.14f); // before and after the float rod's side rule of 2026-12-29
            float slackAll = 0, timeAll = 0, pullAll = 0; int thrown = 0, landed = 0, frames = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                UnityEngine.Random.InitState(seed);
                var at = shore + new Vector3(1.5f, 0, 0);
                Stand(at, at + new Vector3(-12, -0.1f, 0));
                angler.TakeUp(Tackle.Float, true);
                for (int i = 0; i < 150; i++) Step();
                angler.Hold = true;
                for (float t = 0; t < 0.6f; t += 1 / 60f) Step();
                angler.Hold = false;
                for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
                for (int i = 0; i < 60; i++) Step();
                bool threw = false;
                void On(FishingEvent e) { if (e == FishingEvent.ThrewHook) threw = true; }
                angler.Sim.Happened += On;
                Hooked("무지개송어", 1, angler.Sim.FloatPosition + Vector3.down * 0.6f);
                float slack = 0, t2 = 0;
                for (; t2 < 40 && angler.Sim.Fish == FishState.Hooked; t2 += 1 / 60f)
                {
                    angler.Reel = angler.Sim.Tension < 7;
                    Step();
                    if (angler.Sim.Tension < 0.3f) slack += 1 / 60f;
                    pullAll += angler.Sim.Tension; frames++;
                }
                angler.Sim.Happened -= On;
                angler.Reel = false;
                slackAll += slack; timeAll += t2; if (threw) thrown++; if (angler.Sim.Fish == FishState.Landed) landed++;
                log.Append($"\n  {(lead ? "new" : "old")} seed {seed}: {t2:0.0} s, slack {slack:0.0} s, {(threw ? "threw the hook" : angler.Sim.Fish.ToString())}");
                for (int i = 0; i < 60; i++) Step();
            }
            log.Append($"\n {(lead ? "NEW" : "OLD")}: {timeAll / 20:0.0} s a fight, pull {pullAll / Mathf.Max(1, frames):0.00} N on average, slack {slackAll / 20:0.00} s, {thrown} hooks thrown, {landed} landed or at the net");
        }
        (Angler.FloatAheadRight, Angler.FloatOver) = (true, over);
        Debug.Log("RODS fight count" + log);
    });

    public static void RodBendFloat() => BendStrip(Tackle.Float);
    public static void RodBendLure() => BendStrip(Tackle.Lure);
    public static void RodBendFly() => BendStrip(Tackle.Fly);
    /// The fly rod with the fish hooked 2.5 m out at one's feet: does the rod fold (butt and line under 60 degrees)?
    public static void RodBendFlyNear() => BendStrip(Tackle.Fly, true);
    public static void RodBendFloatNear() => BendStrip(Tackle.Float, true);
    /// A whole float fight of a 1 kg trout from the strike to the net, wound while the pull is under 7 N: 16 cells of 1.2 s.
    public static void RodFightWhole() { wholeFight = true; BendStrip(Tackle.Float); wholeFight = false; }
    public static void RodFightWholeLure1() { wholeFight = true; BendStrip(Tackle.Lure, false, 1); wholeFight = false; }
    public static void RodFightWholeLure05() { wholeFight = true; BendStrip(Tackle.Lure, false, 0.5f); wholeFight = false; }
    public static void RodFightWholeFly1() { wholeFight = true; BendStrip(Tackle.Fly, false, 1); wholeFight = false; }
    public static void RodFightWholeFly05() { wholeFight = true; BendStrip(Tackle.Fly, false, 0.5f); wholeFight = false; }
    /// A 1.2 kg trout landed at once on the spinning rod (as HandsReview.Lift does), every 0.1 s: the tip under its weight as it is swung in.
    public static void RodLiftTip() => Run("rods-lifttip", 12, () =>
    {
        // A 1.2 kg trout fought in to the feet on the spinning rod and lifted out as it lands, every 0.1 s from the landing.
        var shore = Shore();
        UnityEngine.Random.InitState(2);
        Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
        angler.TakeUp(Tackle.Lure, true);
        for (int i = 0; i < 120; i++) Step();
        Hooked("무지개송어", 1.2f, player.transform.position + new Vector3(-6, -1.5f, 0.5f));
        for (int i = 0; i < 60 * 60 && angler.Sim.Fish == FishState.Hooked; i++) { typeof(FishingSim).GetProperty("Stamina").SetValue(angler.Sim, 0.05f); angler.Reel = angler.Sim.Tension < 7; Step(); }
        angler.Reel = false;
        Debug.Log($"RODS lift tip: {angler.Sim.Fish}, lift {Of<float>(angler, "lift"):0.00}");
        var beam = Of<RodBeam>(angler, "beam");
        var log = new System.Text.StringBuilder();
        int frame = 0;
        var (sideAt, lookAt) = SideOf(0.6f);
        Pair("lifttip", 0.1f, () =>
        {
            Step();
            cam.transform.localRotation = Quaternion.Euler(player.GetComponent<Walker>().Pitch, 0, 0); // Walker does this in play: the eyes go after the fish lifted out
            if (++frame % 3 != 0) return;
            var p = beam.Points; int n = RodBeam.Nodes;
            var lip = Of<Vector3>(angler, "lipAt");
            // The tip's last piece against the line to the lip and against the blank at the grip: past the line, it curls back.
            log.Append($"\n  {frame / 60f:0.00} s: hanging {Of<float>(angler, "hanging"):0.00}, lift {Of<float>(angler, "lift"):0.00}, last piece {Vector3.Angle(p[n - 1] - p[n - 2], lip - p[n - 1]):0} deg off the line to the lip, {Vector3.Angle(p[n - 1] - p[n - 2], p[2] - p[1]):0} deg off the butt, lip {100 * (lip - p[n - 1]).magnitude:0} cm from the tip ({100 * (lip.y - p[n - 1].y):0} cm up), the rod {Vector3.Angle(angler.Rod.forward, Vector3.ProjectOnPlane(angler.Rod.forward, Vector3.up)):0} deg up, fish at {(Vector2)cam.WorldToViewportPoint(angler.Caught.transform.position)} of the view {Vector3.Distance(angler.Caught.transform.position, cam.transform.position):0.00} m off, eye pitch {player.GetComponent<Walker>().Pitch:0}, turn per piece");
            for (int k = n - 8; k < n - 1; k++) log.Append($" {Vector3.Angle(p[k] - p[k - 1], p[k + 1] - p[k]):0}");
        }, sideAt, lookAt);
        Debug.Log($"RODS lift tip:{log}");
    });
    static bool wholeFight, release;
    /// From the hook coming out to standing up again, every 0.25 s: the rod stays under the arm until the eyes are up (after the whole fight).
    public static void RodReleaseLure() { (wholeFight, release) = (true, true); BendStrip(Tackle.Lure, false, 1); (wholeFight, release) = (false, false); }
    public static void RodReleaseFly() { (wholeFight, release) = (true, true); BendStrip(Tackle.Fly, false, 1); (wholeFight, release) = (false, false); }
    public static void RodBendLureNear() => BendStrip(Tackle.Lure, true);
    /// The float and spinning rods with the fish 5 m to the right of where it took, and with a 3 kg fish ahead.
    public static void RodBendFloatRight() => BendStrip(Tackle.Float, false, 1, 5);
    public static void RodBendLureRight() => BendStrip(Tackle.Lure, false, 1, 5);
    public static void RodBendFloat3() => BendStrip(Tackle.Float, false, 3);
    /// The float rod's lean going over from one side to the other with the fish ahead (about 4 s into the fight), from 3.7 s on.
    public static void RodBendFloatOverRollA() { Angler.ReelRoll = 30; RodBendFloatOver(); }
    public static void RodBendFloatOverRollB() { Angler.ReelRoll = -30; RodBendFloatOver(); }
    public static void RodBendFloatOver() => BendStrip(Tackle.Float, false, 1, 0, 3.4f);
    /// The float rod going over: the fish 5 m to the left for 2 s of the fight, then moved by hand 5 m to the right; 16 cells of 0.2 s.
    public static void RodBendFloatSwap() => BendStrip(Tackle.Float, false, 1, -5, 2, true);
    public static void RodBendFloatSwapBack() => BendStrip(Tackle.Float, false, 1, 5, 2, true);
    public static void RodBendFloatSwapBackOld() { Angler.LeadCrossing = false; BendStrip(Tackle.Float, false, 1, 5, 2, true); }
    /// The float rod with a 1 kg fish ahead that runs from the start, the rod let down while it runs by 12 and by 20 degrees.
    /// The fly rod, cast 13 m, with a 1 kg fish that runs from the start, let down while it runs by 30, 12 and 0 degrees.
    public static void RodBendFlyRun30() { Angler.FlyRunLower = 30; BendStrip(Tackle.Fly, false, 1, 0, 3, false, true); }
    public static void RodBendFlyRun12() { Angler.FlyRunLower = 12; BendStrip(Tackle.Fly, false, 1, 0, 3, false, true); }
    public static void RodBendFlyRun0() { Angler.FlyRunLower = 0; BendStrip(Tackle.Fly, false, 1, 0, 3, false, true); }
    /// Numbers only: the fly rod, cast 13 m, a running fish (the Angler reads 1.2 m/s of line going off), 0.3 and 1 kg, left, ahead, right,
    /// let down by 30 and by 12 degrees while it runs: the mean pull over 4 s, same seed for each.
    public static void RodFlyRunPull() => Run("rods-flyrunpull", 12, () =>
    {
        var log = new System.Text.StringBuilder();
        foreach (float lower in new[] { 30f, 12 })
            foreach (float kg in new[] { 0.3f, 1 })
                foreach (float side in new[] { -5f, 0, 5 })
                {
                    Angler.FlyRunLower = lower;
                    UnityEngine.Random.InitState(7);
                    var shore = Shore();
                    Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
                    angler.TakeUp(Tackle.Fly, true);
                    for (int i = 0; i < 150; i++) Step();
                    var cast = Of<FlyLine>(angler, "cast");
                    for (int stroke = 0; stroke < 4; stroke++)
                    {
                        angler.Hold = stroke % 2 == 0;
                        float t = 0, from = 0;
                        for (; t - from < 0.45f || angler.Lifting is > 0 and < 1 || t - from < 1.7f && cast.Straight < 0.8f; t += 1 / 60f) { Step(); if (angler.Lifting is > 0 and < 1) from = t; }
                    }
                    angler.Hold = false;
                    for (int i = 0; i < 360 && !cast.Wet; i++) Step();
                    for (int i = 0; i < 120; i++) Step();
                    var ahead = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
                    Hooked("무지개송어", kg, cast.Fly + Vector3.Cross(Vector3.up, ahead) * side + Vector3.down * 0.6f);
                    float pull = 0; int n = 0;
                    for (int i = 0; i < 300; i++)
                    {
                        typeof(FishingSim).GetField("running", Inside).SetValue(angler.Sim, true);
                        typeof(Angler).GetField("running", Inside).SetValue(angler, 1.2f);
                        angler.Reel = false;
                        Step();
                        if (i >= 60) { pull += angler.Sim.Tension; n++; }
                    }
                    log.Append($"\n  fly run lowered {lower}, {kg} kg {(side < 0 ? "left" : side > 0 ? "right" : "ahead")}: pull {pull / n:0.00} N, {angler.Sim.Fish}");
                    for (int i = 0; i < 60; i++) Step();
                }
        Angler.FlyRunLower = 12;
        Debug.Log("RODS fly run pull" + log);
    });

    /// Numbers only: 20 float-rod fights of a 1 kg trout from a fish 6 m out to the net, seeds 1 to 20, the rod over a fish within 6 m as
    /// it was (50 down, 40 aside in 0.3 s) and as now (Angler.NearPitch, NearSide, NearTime): seconds to the net, slack, hooks thrown.
    public static void RodNearCount() => NearCount(Tackle.Float, 1);
    public static void RodNearCountLure() { NearCount(Tackle.Lure, 0.5f); NearCount(Tackle.Lure, 1); }
    public static void RodNearCountFly() => NearCount(Tackle.Fly, 0.5f);
    /// Pumping the spinning rod (Angler.PumpUp) against none: 0.5 and 1 kg trout hooked where the lure lies after a cast, 20 seeds each,
    /// wound while the pull is under 7 N. Seconds to the net, slack, hooks thrown, lines broken, and how far the rod was pumped.
    public static void RodPumpCount() => Run("rods-pumpcount", 12, () =>
    {
        var shore = Shore();
        var log = new System.Text.StringBuilder();
        float was = Angler.PumpUp;
        foreach (bool pauses in new[] { false, true }) // wound whenever the pull allows, or 2 s winding and 1.5 s off the handle, as one pumps
        foreach (float kg in new[] { 0.5f, 1f })
            foreach (float pumpUp in new[] { 0f, was })
            {
                Angler.PumpUp = pumpUp;
                float slackAll = 0, timeAll = 0, pumped = 0, most = 0; int thrown = 0, broke = 0, landed = 0, frames = 0;
                for (int seed = 1; seed <= 20; seed++)
                {
                    UnityEngine.Random.InitState(seed);
                    var at = shore + new Vector3(1.5f, 0, 0);
                    Stand(at, at + new Vector3(-12, -0.1f, 0));
                    angler.TakeUp(Tackle.Lure, true);
                    for (int i = 0; i < 150; i++) Step();
                    angler.Hold = true;
                    for (float t = 0; t < 0.6f; t += 1 / 60f) Step();
                    angler.Hold = false;
                    for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
                    for (int i = 0; i < 60; i++) Step();
                    bool threw = false, snapped = false;
                    void On(FishingEvent e) { if (e == FishingEvent.ThrewHook) threw = true; if (e == FishingEvent.LineBroke) snapped = true; }
                    angler.Sim.Happened += On;
                    Hooked("무지개송어", kg, player.transform.position + new Vector3(-16, -1.5f, 0)); // far enough to pump: the lure lands some 8 m out here
                    float slack = 0, t2 = 0;
                    for (; t2 < 60 && angler.Sim.Fish == FishState.Hooked; t2 += 1 / 60f)
                    {
                        angler.Reel = angler.Sim.Tension < 7 && (!pauses || t2 % 3.5f < 2);
                        Step();
                        if (angler.Sim.Tension < 0.3f) slack += 1 / 60f;
                        float p = Of<float>(angler, "pump"); pumped += p; most = Mathf.Max(most, p); frames++;
                    }
                    angler.Sim.Happened -= On;
                    angler.Reel = false;
                    slackAll += slack; timeAll += t2; if (threw) thrown++; if (snapped) broke++; if (angler.Sim.Fish == FishState.Landed) landed++;
                    for (int i = 0; i < 60; i++) Step();
                }
                log.Append($"\n  lure {kg} kg, {(pauses ? "pausing" : "steady")}, pump {pumpUp}: {timeAll / 20:0.0} s to the net, slack {slackAll / 20:0.00} s, {thrown} hooks thrown, {broke} lines broken, {landed} landed, the rod pumped {pumped / Mathf.Max(1, frames):0.0} deg on average, {most:0} at most");
            }
        Angler.PumpUp = was;
        Debug.Log("RODS pump count" + log);
    });
    /// One pump from the eye and the side: a 1 kg trout 4 s into the fight, 2 s winding and 1.5 s off the handle, every 0.25 s.
    public static void RodPumpStrip() => Run("rods-pumpstrip", 12, () =>
    {
        var shore = Shore();
        UnityEngine.Random.InitState(3);
        var at = shore + new Vector3(1.5f, 0, 0);
        Stand(at, at + new Vector3(-12, -0.1f, 0));
        angler.TakeUp(Tackle.Lure, true);
        for (int i = 0; i < 150; i++) Step();
        angler.Hold = true;
        for (float t = 0; t < 0.6f; t += 1 / 60f) Step();
        angler.Hold = false;
        for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
        for (int i = 0; i < 60; i++) Step();
        Hooked("무지개송어", 1, player.transform.position + new Vector3(-16, -1.5f, 0));
        float t2 = 0;
        void Play() { angler.Reel = angler.Sim.Tension < 7 && t2 % 3.5f < 2; Step(); t2 += 1 / 60f; }
        while (t2 < 1.9f) Play();
        var log = new System.Text.StringBuilder(); int frame = 0;
        var (sideAt, lookAt) = SideOf(0.6f);
        Pair("pump", 0.25f, () => { Play(); if (++frame % 15 == 0) log.Append($" {t2:0.0} s: pump {Of<float>(angler, "pump"):0}, {angler.Sim.Tension:0.0} N, {(angler.Reel ? "winding" : "off")}, running {Of<float>(angler, "running"):0.00}, low {Of<float>(angler, "lowered2"):0.00}, pulled {Of<float>(angler, "pulled"):0.00}, winding {Of<float>(angler, "winding"):0.00}, {Vector3.Distance(angler.Sim.HookPosition, cam.transform.position):0.0} m, {angler.Sim.Fish};"); }, sideAt, lookAt, null, 16);
        // One frame at full size, the fish still on: do tip and line still break up into one dotted thread there (judge, 2026-12-29)?
        { var big = new RenderTexture(2560, 1440, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = big; cam.fieldOfView = 65;
          for (int i = 0; i < 8; i++) { Play(); BodyCheck.Render(cam, 1); }
          BodyCheck.Render(cam, 8); RenderTexture.active = big; var full = new Texture2D(2560, 1440, TextureFormat.RGB24, false); full.ReadPixels(new Rect(0, 0, 2560, 1440), 0, 0);
          System.IO.File.WriteAllBytes($"{folder}/fight-full.jpg", full.EncodeToJPG(92)); RenderTexture.active = null; cam.targetTexture = rt; Object.DestroyImmediate(big); }
        angler.Reel = false;
        Debug.Log("RODS pump strip:" + log);
    });
    /// The bend from the eye: rows float, lure, fly; columns a 1.2 kg fish 9 m out to the left, ahead and to the right, 1.5 s held then 1 s
    /// wound, and ahead 3 s later. One picture. Logs the bend as the eye sees it (degrees between butt half and tip half on the screen).
    public static void RodEyeBends() => Run("rods-eyebends", 12, () =>
    {
        var shore = Shore();
        const int w = 640, h = 360;
        var sheet = new Texture2D(w * 4, h * 3, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var ways = new[] { Tackle.Float, Tackle.Lure, Tackle.Fly };
        var log = new System.Text.StringBuilder();
        for (int row = 0; row < 3; row++)
            for (int col = 0; col < 4; col++)
            {
                float right = col == 0 ? -5 : col == 2 ? 5 : 0;
                UnityEngine.Random.InitState(1);
                var at = shore + new Vector3(1.5f, 0, 0);
                Stand(at, at + new Vector3(-12, -0.1f, 0));
                angler.TakeUp(ways[row], true);
                for (int i = 0; i < 150; i++) Step();
                if (ways[row] != Tackle.Fly)
                {
                    angler.Hold = true;
                    for (float t = 0; t < 0.6f; t += 1 / 60f) Step();
                    angler.Hold = false;
                    for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
                    for (int i = 0; i < 60; i++) Step();
                }
                typeof(Angler).GetMethod("Be", Inside).Invoke(angler, new object[] { Species.Of("잉어"), 1.2f });
                foreach (var f in new[] { "thrown", "splashed", "deep" }) typeof(Angler).GetField(f, Inside).SetValue(angler, true);
                var fishAt = player.transform.position + new Vector3(-9, 0, right); fishAt.y = Of<float>(angler, "waterAt") - 0.5f;
                angler.Sim.Hook(fishAt, 1.2f, 26);
                typeof(FishingSim).GetField("running", Inside).SetValue(angler.Sim, false); typeof(FishingSim).GetField("timer", Inside).SetValue(angler.Sim, 99f);
                for (int i = 0; i < 90; i++) Step();
                angler.Reel = true;
                for (int i = 0; i < (col == 3 ? 240 : 60); i++) Step();
                cam.targetTexture = small; cam.fieldOfView = 60;
                BodyCheck.Render(cam, 8);
                RenderTexture.active = small;
                sheet.ReadPixels(new Rect(0, 0, w, h), col * w, (2 - row) * h);
                cam.targetTexture = null;
                var q = Of<RodBeam>(angler, "beam").Points; int n = RodBeam.Nodes, mid = (n + 1) / 2;
                Vector2 S(Vector3 v) { var c = cam.WorldToViewportPoint(v); return new Vector2(c.x * 16, c.y * 9); }
                float screen = Vector2.Angle(S(q[mid]) - S(q[1]), S(q[n - 1]) - S(q[mid])), whole = Vector3.Angle(q[mid] - q[1], q[n - 1] - q[mid]);
                var toFish = angler.Sim.HookPosition - cam.transform.position;
                float az = Vector3.SignedAngle(Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up), Vector3.ProjectOnPlane(toFish, Vector3.up), Vector3.up);
                var rodWay = q[mid] - q[1];
                log.Append($"\n  {ways[row]} {(col == 0 ? "left" : col == 2 ? "right" : col == 1 ? "ahead" : "ahead later")}: {angler.Sim.Fish}, {angler.Sim.Tension:0.0} N, fish {az:0} deg, butt half {Vector3.Angle(rodWay, Vector3.ProjectOnPlane(rodWay, Vector3.up)):0} deg up and {Vector3.SignedAngle(Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up), Vector3.ProjectOnPlane(rodWay, Vector3.up), Vector3.up):0} deg round, bend {whole:0} deg, seen {screen:0} deg");
                angler.Reel = false;
            }
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes($"{folder}/eyebends.jpg", sheet.EncodeToJPG(88));
        cam.targetTexture = rt;
        cam.fieldOfView = 65;
        Debug.Log("RODS eye bends" + log);
    });
    /// The float rod's bend from the eye with the fish ahead and to the right, for several ways off the fish (Angler.FloatAway, FloatLeft):
    /// the angle on the screen between butt half and tip half (180 folded onto itself, as a stick) and the pull on the line.
    public static void RodFloatAwaySweep() => Run("rods-floataway", 12, () =>
    {
        var shore = Shore();
        const int w = 640, h = 360;
        var overs = new[] { -0.14f, -0.3f, -0.45f }; var yaws = new[] { float.NaN, float.NaN, -15, -30 }; float over0 = Angler.FloatOver;
        var sheet = new Texture2D(w * 4, h * 3, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var log = new System.Text.StringBuilder();
        var was = (Angler.FloatAway, Angler.FloatLeft);
        for (int row = 0; row < 3; row++)
            for (int col = 0; col < 4; col++)
            {
                (Angler.YawTest, Angler.FloatOver) = (yaws[col], overs[row]);
                float right = col == 1 ? 2.5f : 5;
                UnityEngine.Random.InitState(1);
                var at = shore + new Vector3(1.5f, 0, 0);
                Stand(at, at + new Vector3(-12, -0.1f, 0));
                angler.TakeUp(Tackle.Float, true);
                for (int i = 0; i < 150; i++) Step();
                angler.Hold = true;
                for (float t = 0; t < 0.6f; t += 1 / 60f) Step();
                angler.Hold = false;
                for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
                for (int i = 0; i < 60; i++) Step();
                typeof(Angler).GetMethod("Be", Inside).Invoke(angler, new object[] { Species.Of("잉어"), 1.2f });
                foreach (var f in new[] { "thrown", "splashed", "deep" }) typeof(Angler).GetField(f, Inside).SetValue(angler, true);
                var fishAt = player.transform.position + new Vector3(-9, 0, right); fishAt.y = Of<float>(angler, "waterAt") - 0.5f;
                angler.Sim.Hook(fishAt, 1.2f, 26);
                typeof(FishingSim).GetField("running", Inside).SetValue(angler.Sim, false); typeof(FishingSim).GetField("timer", Inside).SetValue(angler.Sim, 99f);
                float pull = 0;
                for (int i = 0; i < 150; i++) { Step(); pull += angler.Sim.Tension / 150; }
                cam.targetTexture = small; cam.fieldOfView = 60;
                BodyCheck.Render(cam, 8);
                RenderTexture.active = small;
                sheet.ReadPixels(new Rect(0, 0, w, h), col * w, (2 - row) * h);
                cam.targetTexture = null;
                var q = Of<RodBeam>(angler, "beam").Points; int n = RodBeam.Nodes, mid = (n + 1) / 2;
                Vector2 S(Vector3 v) { var c = cam.WorldToViewportPoint(v); return new Vector2(c.x * 16, c.y * 9); }
                var toFish = angler.Sim.HookPosition - cam.transform.position;
                float az = Vector3.SignedAngle(Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up), Vector3.ProjectOnPlane(toFish, Vector3.up), Vector3.up);
                var rodWay = q[mid] - q[1];
                var tipOn = cam.WorldToViewportPoint(q[n - 1]);
                log.Append($"\n  over {Angler.FloatOver}, turned {Angler.YawTest}, fish {az:0} deg: pull {pull:0.0} N, rod {Vector3.SignedAngle(Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up), Vector3.ProjectOnPlane(rodWay, Vector3.up), Vector3.up):0} deg round {Vector3.Angle(rodWay, Vector3.ProjectOnPlane(rodWay, Vector3.up)):0} up, bend {Vector3.Angle(q[mid] - q[1], q[n - 1] - q[mid]):0} deg, seen {Vector2.Angle(S(q[mid]) - S(q[1]), S(q[n - 1]) - S(q[mid])):0} deg, tip at {tipOn.x:0.00},{tipOn.y:0.00} of the view");
            }
        (Angler.FloatAway, Angler.FloatLeft) = was; (Angler.YawTest, Angler.FloatOver) = (float.NaN, over0);
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes($"{folder}/floataway.jpg", sheet.EncodeToJPG(88));
        cam.targetTexture = rt;
        cam.fieldOfView = 65;
        Debug.Log("RODS float away" + log);
    });
    /// The spinning and fly rods with a fish to the right (and ahead), the hand over to the left by Angler.LureOver / FlyOver 0, 0.25 and 0.4 m.
    public static void RodOverSweep() => Run("rods-oversweep", 12, () =>
    {
        var shore = Shore();
        const int w = 640, h = 360;
        var sheet = new Texture2D(w * 4, h * 3, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var log = new System.Text.StringBuilder();
        var ups = new[] { 15f, 8, 0, 8 }; float up0 = Angler.FightUp;
        for (int row = 0; row < 2; row++)
            for (int col = 0; col < 4; col++)
            {
                var way = Tackle.Lure;
                (Angler.LureOver, Angler.FightUp) = (row == 0 ? -0.25f : -0.4f, ups[col]);
                float right = col == 3 ? 0 : 5;
                UnityEngine.Random.InitState(1);
                var at = shore + new Vector3(1.5f, 0, 0);
                Stand(at, at + new Vector3(-12, -0.1f, 0));
                angler.TakeUp(way, true);
                for (int i = 0; i < 150; i++) Step();
                if (way != Tackle.Fly)
                {
                    angler.Hold = true;
                    for (float t = 0; t < 0.6f; t += 1 / 60f) Step();
                    angler.Hold = false;
                    for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
                    for (int i = 0; i < 60; i++) Step();
                }
                typeof(Angler).GetMethod("Be", Inside).Invoke(angler, new object[] { Species.Of("잉어"), 1.2f });
                foreach (var f in new[] { "thrown", "splashed", "deep" }) typeof(Angler).GetField(f, Inside).SetValue(angler, true);
                var fishAt = player.transform.position + new Vector3(-9, 0, right); fishAt.y = Of<float>(angler, "waterAt") - 0.5f;
                angler.Sim.Hook(fishAt, 1.2f, 26);
                typeof(FishingSim).GetField("running", Inside).SetValue(angler.Sim, false); typeof(FishingSim).GetField("timer", Inside).SetValue(angler.Sim, 99f);
                float pull = 0;
                for (int i = 0; i < 150; i++) { Step(); pull += angler.Sim.Tension / 150; }
                cam.targetTexture = small; cam.fieldOfView = 60;
                BodyCheck.Render(cam, 8);
                RenderTexture.active = small;
                sheet.ReadPixels(new Rect(0, 0, w, h), col * w, (2 - row) * h);
                cam.targetTexture = null;
                var q = Of<RodBeam>(angler, "beam").Points; int n = RodBeam.Nodes, mid = (n + 1) / 2;
                Vector2 S(Vector3 v) { var c = cam.WorldToViewportPoint(v); return new Vector2(c.x * 16, c.y * 9); }
                var toFish = angler.Sim.HookPosition - cam.transform.position;
                float az = Vector3.SignedAngle(Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up), Vector3.ProjectOnPlane(toFish, Vector3.up), Vector3.up);
                log.Append($"\n  {way} over {Angler.LureOver}, up {Angler.FightUp}, fish {az:0} deg: pull {pull:0.0} N, bend {Vector3.Angle(q[mid] - q[1], q[n - 1] - q[mid]):0} deg, seen {Vector2.Angle(S(q[mid]) - S(q[1]), S(q[n - 1]) - S(q[mid])):0} deg");
            }
        (Angler.LureOver, Angler.FightUp) = (0, up0);
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes($"{folder}/oversweep.jpg", sheet.EncodeToJPG(88));
        cam.targetTexture = rt;
        cam.fieldOfView = 65;
        Debug.Log("RODS over sweep" + log);
    });
    /// The spinning and fly rods before and after going over to the left for a fish to the right (Angler.LureOver, FlyOver): a 1 kg trout
    /// hooked 9 m out, to the right on odd seeds and ahead on even, wound while the pull is under 7 N, 20 seeds.
    public static void RodSideCount() => Run("rods-sidecount", 12, () =>
    {
        var shore = Shore();
        var log = new System.Text.StringBuilder();
        var now = Angler.RightOut;
        foreach (var way in new[] { Tackle.Float, Tackle.Lure })
        foreach (float kg in new[] { 0.3f, 1f, 3f })
            foreach (bool after in new[] { false, true })
            {
                // Before: the hand where it was on 2026-12-29; after: as now (Angler.RightOut, 2026-12-30).
                Angler.RightOut = after ? now : 0;
                float slackAll = 0, timeAll = 0, pullAll = 0; int thrown = 0, broke = 0, landed = 0, frames = 0;
                for (int seed = 1; seed <= 20; seed++)
                {
                    UnityEngine.Random.InitState(seed);
                    var at = shore + new Vector3(1.5f, 0, 0);
                    Stand(at, at + new Vector3(-12, -0.1f, 0));
                    angler.TakeUp(way, true);
                    for (int i = 0; i < 150; i++) Step();
                    bool threw = false, snapped = false;
                    void On(FishingEvent e) { if (e == FishingEvent.ThrewHook) threw = true; if (e == FishingEvent.LineBroke) snapped = true; }
                    angler.Sim.Happened += On;
                    Hooked("무지개송어", kg, player.transform.position + new Vector3(-9, -1.5f, seed % 2 == 1 ? 0.95f : 0)); // ahead, or 6 degrees right
                    float slack = 0, t2 = 0;
                    for (; t2 < 60 && angler.Sim.Fish == FishState.Hooked; t2 += 1 / 60f)
                    {
                        angler.Reel = angler.Sim.Tension < 7;
                        Step();
                        if (angler.Sim.Tension < 0.3f) slack += 1 / 60f;
                        pullAll += angler.Sim.Tension; frames++;
                    }
                    angler.Sim.Happened -= On;
                    angler.Reel = false;
                    slackAll += slack; timeAll += t2; if (threw) thrown++; if (snapped) broke++; if (angler.Sim.Fish == FishState.Landed) landed++;
                    for (int i = 0; i < 60; i++) Step();
                }
                log.Append($"\n  {way} {kg} kg {(after ? "after" : "before")}: {timeAll / 20:0.0} s a fight, pull {pullAll / Mathf.Max(1, frames):0.00} N on average, slack {slackAll / 20:0.00} s, {thrown} hooks thrown, {broke} lines broken, {landed} landed");
            }
        Angler.RightOut = now;
        Debug.Log("RODS side count" + log);
    });
    /// Two poses for a fish ahead and 6 degrees right, 1.5 s after the strike (the last 0.5 s wound): A upright on the right (the side rule),
    /// B the film's (Angler.PoseB). Rows float, lure, fly; columns A at 5, 10, 16 m, then B at 5, 10, 16 m. One picture.
    public static void RodPoseAB() => Run("rods-poseab", 12, () =>
    {
        var shore = Shore();
        const int w = 640, h = 360;
        var sheet = new Texture2D(w * 6, h * 3, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var ways = new[] { Tackle.Float, Tackle.Lure, Tackle.Fly };
        var log = new System.Text.StringBuilder();
        for (int row = 0; row < 3; row++)
            for (int col = 0; col < 6; col++)
            {
                Angler.PoseB = false;
                float far = 10, deg = new[] { 6f, 12, 16, 19, 22, 28 }[col];
                UnityEngine.Random.InitState(1);
                var at = shore + new Vector3(1.5f, 0, 0);
                Stand(at, at + new Vector3(-12, -0.1f, 0));
                angler.TakeUp(ways[row], true);
                for (int i = 0; i < 150; i++) Step();
                typeof(Angler).GetMethod("Be", Inside).Invoke(angler, new object[] { Species.Of("잉어"), 1.2f });
                foreach (var f in new[] { "thrown", "splashed", "deep" }) typeof(Angler).GetField(f, Inside).SetValue(angler, true);
                var fishAt = player.transform.position + new Vector3(-far, 0, far * Mathf.Tan(deg * Mathf.Deg2Rad)); fishAt.y = Of<float>(angler, "waterAt") - 0.5f;
                angler.Sim.Hook(fishAt, 1.2f, 26);
                typeof(FishingSim).GetField("running", Inside).SetValue(angler.Sim, false); typeof(FishingSim).GetField("timer", Inside).SetValue(angler.Sim, 99f);
                for (int i = 0; i < 120; i++) Step();
                angler.Reel = true;
                for (int i = 0; i < 30; i++) Step();
                cam.targetTexture = small; cam.fieldOfView = 60;
                BodyCheck.Render(cam, 8);
                RenderTexture.active = small;
                sheet.ReadPixels(new Rect(0, 0, w, h), col * w, (2 - row) * h);
                cam.targetTexture = null;
                var q = Of<RodBeam>(angler, "beam").Points; int n = RodBeam.Nodes, mid = (n + 1) / 2;
                Vector2 S(Vector3 v) { var c = cam.WorldToViewportPoint(v); return new Vector2(c.x * 16, c.y * 9); }
                var toFish = angler.Sim.HookPosition - cam.transform.position;
                float az = Vector3.SignedAngle(Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up), Vector3.ProjectOnPlane(toFish, Vector3.up), Vector3.up);
                var left = Of<Arm[]>(hands, "arms")[0].GetComponentsInChildren<Transform>(true).First(t => t.name == "hand");
                var tipOn = cam.WorldToViewportPoint(q[n - 1]);
                log.Append($"\n  {ways[row]} set {deg} deg right, 2.5 s: fish {az:0} deg, {angler.Sim.Tension:0.0} N, bend {Vector3.Angle(q[mid] - q[1], q[n - 1] - q[mid]):0} deg, seen {Vector2.Angle(S(q[mid]) - S(q[1]), S(q[n - 1]) - S(q[mid])):0} deg, tip at {tipOn.x:0.00},{tipOn.y:0.00}, left hand {100 * Vector3.Distance(left.position, cam.transform.position):0} cm from the eye, lean {Of<float>(angler, "leanSide"):0.00}, last {Of<float>(angler, "lastSide"):0}, across {Of<float>(angler, "acrossTo"):0}, struck side {Of<float>(angler, "strikeSide"):0}");
                angler.Reel = false;
            }
        Angler.PoseB = false;
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes($"{folder}/poseab.jpg", sheet.EncodeToJPG(88));
        cam.targetTexture = rt;
        cam.fieldOfView = 65;
        Debug.Log("RODS pose ab" + log);
    });
    /// 2026-12-30: the bend from the eye before and with the rod hand further out to the right (Angler.RightOut, RightTurn): rows as now,
    /// out 8 cm, out 8 cm and turned 8 degrees; columns float 0.3, 1, 3 kg and spinning 1 kg, a fish 9 m ahead, 2.5 s after the strike. Also:
    /// the float rod's tip while waiting and in the first 1.5 s of the fight, a fish at the feet, and the float wound home from 5, 15, 25 m.
    public static void RodRound() => Run("rods-round", 12, () =>
    {
        var shore = Shore();
        const int w = 640, h = 360;
        var sheet = new Texture2D(w * 4, h * 3, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var log = new System.Text.StringBuilder();
        var tries = new[] { (0f, 0f), (0.08f, 0f), (0.08f, 8f) };
        var was = (Angler.RightOut, Angler.RightTurn);
        void Cast(Tackle way)
        {
            var at = shore + new Vector3(1.5f, 0, 0);
            Stand(at, at + new Vector3(-12, -0.1f, 0));
            angler.TakeUp(way, true);
            for (int i = 0; i < 150; i++) Step();
            angler.Hold = true;
            for (float t = 0; t < 0.6f; t += 1 / 60f) Step();
            angler.Hold = false;
            for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
        }
        void Hook(float kg, Vector3 off)
        {
            typeof(Angler).GetMethod("Be", Inside).Invoke(angler, new object[] { Species.Of("잉어"), kg });
            foreach (var f in new[] { "thrown", "splashed", "deep" }) typeof(Angler).GetField(f, Inside).SetValue(angler, true);
            var fishAt = player.transform.position + off; fishAt.y = Of<float>(angler, "waterAt") - 0.5f;
            angler.Sim.Hook(fishAt, kg, 10 + 13 * kg);
            typeof(FishingSim).GetField("running", Inside).SetValue(angler.Sim, false); typeof(FishingSim).GetField("timer", Inside).SetValue(angler.Sim, 99f);
        }
        for (int row = 0; row < 3; row++)
            for (int col = 0; col < 4; col++)
            {
                (Angler.RightOut, Angler.RightTurn) = tries[row];
                var way = col == 3 ? Tackle.Lure : Tackle.Float;
                float kg = col == 0 ? 0.3f : col == 2 ? 3 : 1;
                UnityEngine.Random.InitState(1);
                Cast(way);
                for (int i = 0; i < 180; i++) Step();
                var q0 = Of<RodBeam>(angler, "beam").Points;
                float waitX = cam.WorldToViewportPoint(q0[RodBeam.Nodes - 1]).x;
                Hook(kg, new Vector3(-9, 0, 0.3f));
                float least = 9;
                for (int i = 0; i < 120; i++) { Step(); least = Mathf.Min(least, cam.WorldToViewportPoint(Of<RodBeam>(angler, "beam").Tip).x); }
                angler.Reel = true;
                for (int i = 0; i < 30; i++) Step();
                cam.targetTexture = small; cam.fieldOfView = 60;
                BodyCheck.Render(cam, 8);
                RenderTexture.active = small;
                sheet.ReadPixels(new Rect(0, 0, w, h), col * w, (2 - row) * h);
                cam.targetTexture = null;
                var q = Of<RodBeam>(angler, "beam").Points; int n = RodBeam.Nodes, mid = (n + 1) / 2;
                Vector2 S(Vector3 v) { var c = cam.WorldToViewportPoint(v); return new Vector2(c.x * 16, c.y * 9); }
                var right = Of<Arm[]>(hands, "arms")[1].GetComponentsInChildren<Transform>(true);
                var left = Of<Arm[]>(hands, "arms")[0].GetComponentsInChildren<Transform>(true).First(t => t.name == "hand");
                log.Append($"\n  out {tries[row].Item1}, turned {tries[row].Item2}: {way} {kg} kg: {angler.Sim.Tension:0.0} N, seen {Vector2.Angle(S(q[mid]) - S(q[1]), S(q[n - 1]) - S(q[mid])):0} deg, tip at {cam.WorldToViewportPoint(q[n - 1]).x:0.00},{cam.WorldToViewportPoint(q[n - 1]).y:0.00}, waiting tip x {waitX:0.00}, least tip x in the first 2 s {least:0.00}, left hand {100 * Vector3.Distance(left.position, cam.transform.position):0} cm off, right hand {cam.WorldToViewportPoint(right.First(t => t.name == "hand").position).x:0.00} across");
                angler.Reel = false;
            }
        (Angler.RightOut, Angler.RightTurn) = was;
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes($"{folder}/round.jpg", sheet.EncodeToJPG(88));
        cam.targetTexture = rt; cam.fieldOfView = 65;
        // A fish at the feet on the float rod: butt and line, and how high the rod stands.
        foreach (float kg in new[] { 0.3f, 1, 3 })
        {
            UnityEngine.Random.InitState(1);
            Cast(Tackle.Float);
            for (int i = 0; i < 60; i++) Step();
            Hook(kg, new Vector3(-2.5f, 0, 0.2f));
            float lowOpen = 180, highOpen = 0, up = 0;
            for (int i = 0; i < 240; i++)
            {
                angler.Reel = angler.Sim.Tension < 7 && i > 60; Step();
                if (i < 120 || angler.Sim.Fish != FishState.Hooked || angler.Sim.Line.Length < 2) continue;
                var p = Of<RodBeam>(angler, "beam").Points; float open = Vector3.Angle(p[1] - p[RodBeam.Nodes - 1], angler.Sim.Line[1] - p[RodBeam.Nodes - 1]);
                (lowOpen, highOpen) = (Mathf.Min(lowOpen, open), Mathf.Max(highOpen, open));
                up += Vector3.Angle(angler.Rod.forward, Vector3.ProjectOnPlane(angler.Rod.forward, Vector3.up)) / 120;
            }
            angler.Reel = false;
            log.Append($"\n  at the feet, float {kg} kg: butt and line {lowOpen:0} to {highOpen:0} deg apart, the rod {up:0} deg up, {angler.Sim.Fish}");
        }
        // The float wound home with nothing on, the button held, from 5, 15 and 25 m.
        var lineOf = typeof(FishingSim).GetField("line", Inside);
        foreach (float far in new[] { 5f, 15, 25 })
        {
            UnityEngine.Random.InitState(1);
            Cast(Tackle.Float);
            for (int i = 0; i < 120; i++) Step();
            var ahead = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            var bob = angler.Sim.FloatPosition; var flat = Vector3.ProjectOnPlane(bob - angler.Tip, Vector3.up);
            var by = ahead * (far - flat.magnitude); by.y = 0;
            angler.Sim.Shift(by);
            var fl = lineOf.GetValue(angler.Sim); fl.GetType().GetField("Length").SetValue(fl, Vector3.Distance(angler.Sim.FloatPosition, angler.Tip));
            for (int i = 0; i < 60; i++) Step();
            float t = 0, began = Flat(angler.Sim.FloatPosition - player.transform.position); angler.Reel = true;
            for (; t < 60 && Of<bool>(angler, "thrown"); t += 1 / 60f) Step();
            angler.Reel = false;
            log.Append($"\n  float home from {far} m ({began:0.0} m out when it began): {t:0.0} s from the button to the float at the tip");
        }
        Debug.Log("RODS round" + log);
    });
    /// 2026-12-30: the line from the tip to the water before and after (Angler.MonoPixels, MonoDay), and the fly rod in a fight: rows before,
    /// after; columns float 1 kg, float 3 kg, fly 0.3 kg, fly 1 kg, a fish 9 m ahead, 2.5 s after the strike. Then the fly rod at 1 kg at full size.
    public static void RodLines() => Run("rods-lines", 12, () =>
    {
        var shore = Shore();
        const int w = 640, h = 360;
        var sheet = new Texture2D(w * 4, h * 2, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var log = new System.Text.StringBuilder();
        var now = (Angler.MonoPixels, Angler.MonoDay);
        void Fight(Tackle way, float kg)
        {
            UnityEngine.Random.InitState(1);
            var at = shore + new Vector3(1.5f, 0, 0);
            Stand(at, at + new Vector3(-12, -0.1f, 0));
            angler.TakeUp(way, true);
            for (int i = 0; i < 150; i++) Step();
            if (way != Tackle.Fly)
            {
                angler.Hold = true;
                for (float t = 0; t < 0.6f; t += 1 / 60f) Step();
                angler.Hold = false;
                for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
                for (int i = 0; i < 60; i++) Step();
            }
            typeof(Angler).GetMethod("Be", Inside).Invoke(angler, new object[] { Species.Of("잉어"), kg });
            foreach (var f in new[] { "thrown", "splashed", "deep" }) typeof(Angler).GetField(f, Inside).SetValue(angler, true);
            var fishAt = player.transform.position + new Vector3(-9, 0, 0.3f); fishAt.y = Of<float>(angler, "waterAt") - 0.5f;
            angler.Sim.Hook(fishAt, kg, 10 + 13 * kg);
            typeof(FishingSim).GetField("running", Inside).SetValue(angler.Sim, false); typeof(FishingSim).GetField("timer", Inside).SetValue(angler.Sim, 99f);
            for (int i = 0; i < 120; i++) Step();
            angler.Reel = true;
            for (int i = 0; i < 30; i++) Step();
        }
        for (int row = 0; row < 2; row++)
            for (int col = 0; col < 4; col++)
            {
                (Angler.MonoPixels, Angler.MonoDay) = row == 0 ? (1.25f, 0.25f) : now;
                typeof(Angler).GetField("lineLit", Inside).SetValue(angler, -1f);
                var way = col < 2 ? Tackle.Float : Tackle.Fly;
                float kg = col == 1 ? 3 : col == 2 ? 0.3f : 1;
                Fight(way, kg);
                cam.targetTexture = small; cam.fieldOfView = 60;
                BodyCheck.Render(cam, 8);
                RenderTexture.active = small;
                sheet.ReadPixels(new Rect(0, 0, w, h), col * w, (1 - row) * h);
                cam.targetTexture = null;
                var q = Of<RodBeam>(angler, "beam").Points; int n = RodBeam.Nodes, mid = (n + 1) / 2;
                Vector2 S(Vector3 v) { var c = cam.WorldToViewportPoint(v); return new Vector2(c.x * 16, c.y * 9); }
                log.Append($"\n  {(row == 0 ? "before" : "after")} {way} {kg} kg: {angler.Sim.Tension:0.0} N, seen {Vector2.Angle(S(q[mid]) - S(q[1]), S(q[n - 1]) - S(q[mid])):0} deg, tip at {cam.WorldToViewportPoint(q[n - 1]).x:0.00},{cam.WorldToViewportPoint(q[n - 1]).y:0.00}");
                angler.Reel = false;
            }
        (Angler.MonoPixels, Angler.MonoDay) = now;
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes($"{folder}/lines.jpg", sheet.EncodeToJPG(90));
        // The fly rod at 1 kg and the float rod at 3 kg at full size: the fly line's edge, the mono line from the tip.
        foreach (var (way, kg, name) in new[] { (Tackle.Fly, 1f, "fly-full"), (Tackle.Float, 3f, "float3-full") })
        {
            Fight(way, kg);
            var big = new RenderTexture(2560, 1440, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = big; cam.fieldOfView = 65;
            for (int i = 0; i < 8; i++) { Step(); BodyCheck.Render(cam, 1); }
            BodyCheck.Render(cam, 8); RenderTexture.active = big; var full = new Texture2D(2560, 1440, TextureFormat.RGB24, false); full.ReadPixels(new Rect(0, 0, 2560, 1440), 0, 0);
            System.IO.File.WriteAllBytes($"{folder}/{name}.jpg", full.EncodeToJPG(92)); RenderTexture.active = null; cam.targetTexture = rt; Object.DestroyImmediate(big);
            angler.Reel = false;
        }
        cam.fieldOfView = 65;
        Debug.Log("RODS lines" + log);
    });
    /// 2026-12-30: the float rod's tip hooking over (met.jpg). Rows: as before; a blank that bends further down (RodBeam.Taper.FloatSoft 0.03,
    /// FloatThrough 0.85); the old blank with line given as the fish is drawn to the feet (Angler.LandGives). Columns 0.3, 1.5, 4 kg 9 m out
    /// 2.5 s after the strike, then the same landed at the feet 0.4 s after. Logs the share of the bend in the last fifth of the blank.
    public static void RodHookOver() => Run("rods-hookover", 12, () =>
    {
        var shore = Shore();
        const int w = 640, h = 360;
        var sheet = new Texture2D(w * 6, h * 2, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var log = new System.Text.StringBuilder();
        var was = (RodBeam.Taper.FloatSoft, RodBeam.Taper.FloatThrough, Angler.LandGives);
        var rows = new[] { (0.01f, 0.6f, false), (0.01f, 0.6f, true) };
        for (int row = 0; row < 2; row++)
            for (int col = 0; col < 6; col++)
            {
                (RodBeam.Taper.FloatSoft, RodBeam.Taper.FloatThrough, Angler.LandGives) = rows[row];
                typeof(Angler).GetField("beam", Inside).SetValue(angler, null);
                float kg = new[] { 0.3f, 1.5f, 4 }[col % 3]; bool feet = col >= 3;
                UnityEngine.Random.InitState(1);
                var at = shore + new Vector3(1.5f, 0, 0);
                Stand(at, at + new Vector3(-12, -0.1f, 0));
                angler.TakeUp(Tackle.Float, true);
                for (int i = 0; i < 150; i++) Step();
                angler.Hold = true;
                for (float t = 0; t < 0.6f; t += 1 / 60f) Step();
                angler.Hold = false;
                for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
                for (int i = 0; i < 60; i++) Step();
                typeof(Angler).GetMethod("Be", Inside).Invoke(angler, new object[] { Species.Of("잉어"), kg });
                foreach (var f in new[] { "thrown", "splashed", "deep" }) typeof(Angler).GetField(f, Inside).SetValue(angler, true);
                var fishAt = player.transform.position + new Vector3(feet ? -4 : -9, 0, 0.3f); fishAt.y = Of<float>(angler, "waterAt") - 0.5f;
                angler.Sim.Hook(fishAt, kg, 10 + 13 * kg);
                typeof(FishingSim).GetField("running", Inside).SetValue(angler.Sim, false); typeof(FishingSim).GetField("timer", Inside).SetValue(angler.Sim, 99f);
                if (!feet) { for (int i = 0; i < 120; i++) Step(); angler.Reel = true; for (int i = 0; i < 30; i++) Step(); }
                else
                {
                    // Wound in till it is 2.5 m from the feet, still on: the fish under the rod.
                    for (int i = 0; i < 60 * 60 && angler.Sim.Fish == FishState.Hooked && Flat(angler.Sim.FishPosition - player.transform.position) > 2.5f; i++) { typeof(FishingSim).GetProperty("Stamina").SetValue(angler.Sim, 0.05f); angler.Reel = angler.Sim.Tension < 7; Step(); }
                    angler.Reel = false;
                    for (int i = 0; i < 20; i++) Step();
                }
                cam.targetTexture = small; cam.fieldOfView = 60;
                BodyCheck.Render(cam, 8);
                RenderTexture.active = small;
                sheet.ReadPixels(new Rect(0, 0, w, h), col * w, (1 - row) * h);
                cam.targetTexture = null;
                var q = Of<RodBeam>(angler, "beam").Points; int n = RodBeam.Nodes;
                float all = 0, top = 0; int fifth = n - 1 - (n - 2) / 5;
                for (int k = 2; k < n - 1; k++) { float a = Vector3.Angle(q[k] - q[k - 1], q[k + 1] - q[k]); all += a; if (k >= fifth) top += a; }
                var lineTo = angler.Sim.Line.Length > 1 ? angler.Sim.Line[1] - q[n - 1] : Vector3.down;
                log.Append($"\n  {(row == 0 ? "before" : "after")} {kg} kg {(feet ? "at the feet" : "9 m out")}: {angler.Sim.Fish}, {angler.Sim.Tension:0.0} N, bend {all:0} deg, {100 * top / Mathf.Max(1, all):0} % of it in the last fifth, butt and line {Vector3.Angle(q[1] - q[n - 1], lineTo):0} deg apart, the rod {Vector3.Angle(angler.Rod.forward, Vector3.ProjectOnPlane(angler.Rod.forward, Vector3.up)):0} deg up, ashore {Of<bool>(angler, "ashore")}, netted {Of<bool>(angler, "netted")}, drawn {Of<float>(angler, "landedPull"):0.0} N on the tip");
                angler.Reel = false;
            }
        (RodBeam.Taper.FloatSoft, RodBeam.Taper.FloatThrough, Angler.LandGives) = was;
        typeof(Angler).GetField("beam", Inside).SetValue(angler, null);
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes($"{folder}/hookover.jpg", sheet.EncodeToJPG(88));
        cam.targetTexture = rt; cam.fieldOfView = 65;
        Debug.Log("RODS hook over" + log);
    });
    /// 2026-12-30: a fish fought close under the bank, and a small one lifted hanging. Rows: as before; a blank stiffer at the tip and bent
    /// more evenly (RodBeam.Taper.SoftBy 3, ThroughBy 0.25); the rod not raised for a near fish (Angler.NearPitch +6 instead of -10); both.
    /// Columns: float 1 kg, float 4 kg, spinning 2.5 kg, fly 1.5 kg, all 3.5 m out held 2 s; float 0.3 kg lifted hanging. Eye and side sheets.
    public static void RodNearBends() => Run("rods-nearbends", 12, () =>
    {
        var shore = Shore();
        const int w = 640, h = 360;
        var eyeSheet = new Texture2D(w * 5, h * 4, TextureFormat.RGB24, false);
        var sideSheet = new Texture2D(w * 5, h * 4, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var side = new GameObject("Side camera").AddComponent<Camera>();
        side.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
        (side.nearClipPlane, side.fieldOfView) = (0.05f, 55);
        var log = new System.Text.StringBuilder();
        var was = (RodBeam.Taper.SoftBy, RodBeam.Taper.ThroughBy, Angler.NearPitch);
        var rows = new[] { (1f, 0f, -10f), (3f, 0.25f, -10f), (1f, 0f, 6f), (3f, 0.25f, 6f) };
        for (int row = 0; row < 4; row++)
            for (int col = 0; col < 5; col++)
            {
                (RodBeam.Taper.SoftBy, RodBeam.Taper.ThroughBy, Angler.NearPitch) = rows[row];
                typeof(Angler).GetField("beam", Inside).SetValue(angler, null);
                var way = col == 2 ? Tackle.Lure : col == 3 ? Tackle.Fly : Tackle.Float;
                float kg = new[] { 1f, 4, 2.5f, 1.5f, 0.3f }[col];
                UnityEngine.Random.InitState(1);
                var at = shore + new Vector3(1.5f, 0, 0);
                Stand(at, at + new Vector3(-12, -0.1f, 0));
                angler.TakeUp(way, true);
                for (int i = 0; i < 150; i++) Step();
                typeof(Angler).GetMethod("Be", Inside).Invoke(angler, new object[] { Species.Of(col == 4 ? "무지개송어" : "잉어"), kg });
                foreach (var f in new[] { "thrown", "splashed", "deep" }) typeof(Angler).GetField(f, Inside).SetValue(angler, true);
                var fishAt = player.transform.position + new Vector3(col == 4 ? -6 : -3.5f, 0, 0.3f); fishAt.y = Of<float>(angler, "waterAt") - 0.6f;
                angler.Sim.Hook(fishAt, kg, 10 + 13 * kg);
                typeof(FishingSim).GetField("running", Inside).SetValue(angler.Sim, false); typeof(FishingSim).GetField("timer", Inside).SetValue(angler.Sim, 99f);
                if (col < 4) for (int i = 0; i < 120; i++) Step();
                else
                {
                    for (int i = 0; i < 60 * 60 && angler.Sim.Fish == FishState.Hooked; i++) { typeof(FishingSim).GetProperty("Stamina").SetValue(angler.Sim, 0.05f); angler.Reel = angler.Sim.Tension < 7; Step(); }
                    angler.Reel = false;
                    for (int i = 0; i < 30 && Of<float>(angler, "lift") < 0.4f; i++) Step(); // half way up on the line
                }
                var (sa, sl) = SideOf(0.6f);
                side.transform.SetPositionAndRotation(sa, Quaternion.LookRotation(sl - sa));
                foreach (var (c, sheet) in new[] { (cam, eyeSheet), (side, sideSheet) })
                {
                    c.targetTexture = small; if (c == cam) c.fieldOfView = 60;
                    BodyCheck.Render(c, c == cam ? 8 : 2);
                    RenderTexture.active = small;
                    sheet.ReadPixels(new Rect(0, 0, w, h), col * w, (3 - row) * h);
                    c.targetTexture = null;
                }
                var q = Of<RodBeam>(angler, "beam").Points; int n = RodBeam.Nodes;
                float all = 0, top = 0, below = 0; int fifth = n - 1 - (n - 2) / 5, second = fifth - (n - 2) / 5;
                for (int k = 2; k < n - 1; k++) { float a = Vector3.Angle(q[k] - q[k - 1], q[k + 1] - q[k]); all += a; if (k >= fifth) top += a; else if (k >= second) below += a; }
                var lineTo = angler.Sim.Line.Length > 1 ? angler.Sim.Line[1] - q[n - 1] : Vector3.down;
                log.Append($"\n  soft x{rows[row].Item1}, through +{rows[row].Item2}, near pitch {rows[row].Item3}: {way} {kg} kg: {angler.Sim.Fish}, {angler.Sim.Tension:0.0} N, bend {all:0} deg, last fifth {top:0}, the one below {below:0}, butt and line {Vector3.Angle(q[1] - q[n - 1], lineTo):0} deg, the rod {Vector3.Angle(angler.Rod.forward, Vector3.ProjectOnPlane(angler.Rod.forward, Vector3.up)):0} deg up, closing {Of<float>(angler, "closing"):0.00}, grip {cam.transform.InverseTransformPoint(angler.Rod.position)}");
            }
        (RodBeam.Taper.SoftBy, RodBeam.Taper.ThroughBy, Angler.NearPitch) = was;
        typeof(Angler).GetField("beam", Inside).SetValue(angler, null);
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes($"{folder}/nearbends-eye.jpg", eyeSheet.EncodeToJPG(88));
        System.IO.File.WriteAllBytes($"{folder}/nearbends-side.jpg", sideSheet.EncodeToJPG(88));
        Object.DestroyImmediate(side.gameObject);
        cam.targetTexture = rt; cam.fieldOfView = 65;
        Debug.Log("RODS near bends" + log);
    });
    /// 2026-12-30, second: the float rod's blank before and after; since 2027-01-01 without and with its soft tip piece (Taper.FloatEnd). Strips: a float fish of 0.4 kg
    /// wound in at 6 m, 1 and 4 kg brought to 3.5 m and held, and 0.3 kg lifted hanging; eye and side. Then the casts (10 a blank) and 20 fights of 0.4, 1, 3 kg a blank.
    public static void RodFloatBlank() => Run("rods-floatblank", 12, () =>
    {
        var shore = Shore();
        const int w = 640, h = 360;
        var eyeSheet = new Texture2D(w * 4, h * 2, TextureFormat.RGB24, false);
        var sideSheet = new Texture2D(w * 4, h * 2, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var side = new GameObject("Side camera").AddComponent<Camera>();
        side.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
        (side.nearClipPlane, side.fieldOfView) = (0.05f, 55);
        var log = new System.Text.StringBuilder();
        float now = RodBeam.Taper.FloatEnd;
        void Blank(bool after) { RodBeam.Taper.FloatEnd = after ? now : 1; typeof(Angler).GetField("beam", Inside).SetValue(angler, null); }
        void Cast()
        {
            var at = shore + new Vector3(1.5f, 0, 0);
            Stand(at, at + new Vector3(-12, -0.1f, 0));
            angler.TakeUp(Tackle.Float, true);
            for (int i = 0; i < 150; i++) Step();
            angler.Hold = true;
            for (float t = 0; t < 0.6f; t += 1 / 60f) Step();
            angler.Hold = false;
            for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
        }
        var tired = typeof(FishingSim).GetProperty("Stamina");
        for (int row = 0; row < 2; row++)
            for (int col = 0; col < 4; col++)
            {
                Blank(row == 1);
                float kg = new[] { 0.4f, 1, 4, 0.3f }[col];
                UnityEngine.Random.InitState(1);
                Cast();
                for (int i = 0; i < 60; i++) Step();
                Hooked(col == 3 ? "무지개송어" : "잉어", kg, angler.Sim.FloatPosition + Vector3.down * 0.6f);
                if (col < 3)
                {
                    // Wound in to 3.5 m from the feet, then held there on a tight line, the fish boring under the bank.
                    for (int i = 0; i < 60 * 60 && angler.Sim.Fish == FishState.Hooked && Flat(angler.Sim.FishPosition - player.transform.position) > (col == 0 ? 6 : 3.5f); i++) { tired.SetValue(angler.Sim, 0.3f); angler.Reel = angler.Sim.Tension < 7; Step(); }
                    if (col > 0) { angler.Reel = false; for (int i = 0; i < 40; i++) Step(); }
                }
                else
                {
                    for (int i = 0; i < 60 * 60 && angler.Sim.Fish == FishState.Hooked; i++) { tired.SetValue(angler.Sim, 0.05f); angler.Reel = angler.Sim.Tension < 7; Step(); }
                    angler.Reel = false;
                    for (int i = 0; i < 30 && Of<float>(angler, "lift") < 0.4f; i++) Step();
                }
                var (sa, sl) = SideOf(0.6f);
                side.transform.SetPositionAndRotation(sa, Quaternion.LookRotation(sl - sa));
                foreach (var (c, sheet) in new[] { (cam, eyeSheet), (side, sideSheet) })
                {
                    c.targetTexture = small; if (c == cam) c.fieldOfView = 60;
                    BodyCheck.Render(c, c == cam ? 8 : 2);
                    RenderTexture.active = small;
                    sheet.ReadPixels(new Rect(0, 0, w, h), col * w, (1 - row) * h);
                    c.targetTexture = null;
                }
                var q = Of<RodBeam>(angler, "beam").Points; int n = RodBeam.Nodes;
                float all = 0, top = 0, below = 0; int fifth = n - 1 - (n - 2) / 5, second = fifth - (n - 2) / 5;
                for (int k = 2; k < n - 1; k++) { float a = Vector3.Angle(q[k] - q[k - 1], q[k + 1] - q[k]); all += a; if (k >= fifth) top += a; else if (k >= second) below += a; }
                var lineTo = angler.Sim.Line.Length > 1 ? angler.Sim.Line[1] - q[n - 1] : Vector3.down;
                log.Append($"\n  {(row == 0 ? "before" : "after")} float {kg} kg: {angler.Sim.Fish} {Flat(angler.Sim.FishPosition - player.transform.position):0.0} m off, {angler.Sim.Tension:0.0} N, bend {all:0} deg, last fifth {top:0}, last piece off the line {Vector3.Angle(q[n - 1] - q[n - 2], lineTo):0}, the one below {below:0}, butt and line {Vector3.Angle(q[1] - q[n - 1], lineTo):0} deg, the rod {Vector3.Angle(angler.Rod.forward, Vector3.ProjectOnPlane(angler.Rod.forward, Vector3.up)):0} deg up");
            }
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes($"{folder}/floatblank-eye.jpg", eyeSheet.EncodeToJPG(88));
        System.IO.File.WriteAllBytes($"{folder}/floatblank-side.jpg", sideSheet.EncodeToJPG(88));
        Object.DestroyImmediate(side.gameObject);
        cam.targetTexture = rt; cam.fieldOfView = 65;
        // Casts: where the float comes down, ten a blank.
        foreach (bool after in new[] { false, true })
        {
            Blank(after);
            float far = 0;
            for (int k = 0; k < 10; k++) { UnityEngine.Random.InitState(k + 1); Cast(); for (int i = 0; i < 30; i++) Step(); far += Flat(angler.Sim.FloatPosition - player.transform.position) / 10; }
            log.Append($"\n  {(after ? "after" : "before")}: the float comes down {far:0.00} m out on average");
        }
        // Fights, 20 a weight and blank, wound while the pull is under 7 N.
        foreach (float kg in new[] { 0.4f, 1f, 3f })
            foreach (bool after in new[] { false, true })
            {
                Blank(after);
                float timeAll = 0, pullAll = 0, slackAll = 0; int frames = 0, thrown = 0, broke = 0, landed = 0;
                for (int seed = 1; seed <= 20; seed++)
                {
                    UnityEngine.Random.InitState(seed);
                    Cast(); for (int i = 0; i < 60; i++) Step();
                    bool threw = false, snapped = false;
                    void On(FishingEvent e) { if (e == FishingEvent.ThrewHook) threw = true; if (e == FishingEvent.LineBroke) snapped = true; }
                    angler.Sim.Happened += On;
                    Hooked("무지개송어", kg, angler.Sim.FloatPosition + Vector3.down * 0.6f);
                    float t2 = 0;
                    for (; t2 < 90 && angler.Sim.Fish == FishState.Hooked; t2 += 1 / 60f) { angler.Reel = angler.Sim.Tension < 7; Step(); pullAll += angler.Sim.Tension; frames++; if (angler.Sim.Tension < 0.3f) slackAll += 1 / 60f; }
                    angler.Sim.Happened -= On; angler.Reel = false;
                    timeAll += t2; if (threw) thrown++; if (snapped) broke++; if (angler.Sim.Fish == FishState.Landed) landed++;
                    for (int i = 0; i < 60; i++) Step();
                }
                log.Append($"\n  {(after ? "after" : "before")} {kg} kg: {timeAll / 20:0.0} s a fight, pull {pullAll / Mathf.Max(1, frames):0.00} N, slack {slackAll / 20:0.00} s, {thrown} thrown, {broke} broken, {landed} landed");
            }
        RodBeam.Taper.FloatEnd = now;
        typeof(Angler).GetField("beam", Inside).SetValue(angler, null);
        Debug.Log("RODS float blank" + log);
    });
    /// 2026-12-30: the float rod laid in its rest with its blank's own pale matt tip (RodBuilder "tip", 55 cm): by day at 13:00, and at 21:30 with
    /// the lantern set down beside the rest. From where one stands and from beside the rest. Four pictures.
    public static void RodLaidLook() => Run("rods-laid", 13, () =>
    {
        var shore = Shore();
        var at = shore + new Vector3(1.5f, 0, 0);
        Stand(at, at + new Vector3(-12, -0.1f, 0));
        angler.TakeUp(Tackle.Float, true);
        typeof(Angler).GetProperty("Ledger").SetValue(angler, true);
        Call(angler, "NewRig");
        for (int i = 0; i < 150; i++) Step();
        angler.Hold = true; for (float t = 0; t < 0.6f; t += 1 / 60f) Step(); angler.Hold = false;
        for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
        for (int i = 0; i < 120; i++) Step();
        Call(angler, "Lay");
        for (int i = 0; i < 150; i++) Step();
        var tipAt = angler.Tip; var butt = Of<Vector3>(angler, "layButt");
        Debug.Log($"RODS laid look: laid {angler.Laid}, tip {tipAt}, butt {butt}");
        void Look() { cam.transform.rotation = Quaternion.LookRotation(Vector3.Lerp(butt, tipAt, 0.6f) - cam.transform.position); }
        void Beside() { var side = Vector3.Cross(Vector3.up, (tipAt - butt).normalized); cam.transform.position = Vector3.Lerp(butt, tipAt, 0.5f) + side * 1.6f + Vector3.up * 1.2f; cam.transform.rotation = Quaternion.LookRotation(Vector3.Lerp(butt, tipAt, 0.6f) - cam.transform.position); }
        var stood = (cam.transform.position, cam.transform.rotation);
        Look(); Shot("laid-day", 65, () => { Step(); Look(); }, 8);
        // Without and with the soft tip piece, from the same place.
        float end = RodBeam.Taper.FloatEnd;
        foreach (bool after in new[] { false, true })
        {
            RodBeam.Taper.FloatEnd = after ? end : 1; typeof(Angler).GetField("beam", Inside).SetValue(angler, null);
            for (int i = 0; i < 240; i++) Step();
            Debug.Log($"RODS laid {(after ? "after" : "before")}: tip {angler.Tip}, {angler.Tip.y - Of<float>(angler, "waterAt"):0.000} m over the water, fish {angler.Sim.Fish}");
            Beside(); Shot(after ? "laid-day-side" : "laid-day-side-before", 65, () => { Step(); Beside(); }, 8);
        }
        Object.FindAnyObjectByType<Day>().Show(21.5f);
        var lamp = player.GetComponent<Lantern>();
        var lampAt = butt + (tipAt - butt).normalized * 0.8f + Vector3.Cross(Vector3.up, (tipAt - butt).normalized) * 0.5f; lampAt.y = Ground(lampAt);
        if (lamp) { typeof(Lantern).GetMethod("Drop", Inside).Invoke(lamp, new object[] { new Pose(lampAt, Quaternion.identity) }); typeof(Lantern).GetMethod("Light", Inside).Invoke(lamp, new object[] { true }); }
        for (int i = 0; i < 60; i++) Step();
        (cam.transform.position, cam.transform.rotation) = stood;
        Look(); Shot("laid-lantern", 65, () => { Step(); Look(); }, 8);
        Beside(); Shot("laid-lantern-side", 65, () => { Step(); Beside(); }, 8);
        Debug.Log("RODS laid look done");
    });
    /// 2026-12-30: the strike from the laid ledger rod at 21:30, every 0.1 s for 1 s, then 3 s on in the fight: where the drawn tip ring, the
    /// line's first point, its second, the bead and the beam's tip are, after the hands have done (Step), and the angle of tip to line.
    public static void RodLaidStrike() => Run("rods-laidstrike", 21.5, () =>
    {
        var shore = Shore();
        var at = shore + new Vector3(1.5f, 0, 0);
        Stand(at, at + new Vector3(-12, -0.1f, 0));
        angler.TakeUp(Tackle.Float, true);
        typeof(Angler).GetProperty("Ledger").SetValue(angler, true);
        Call(angler, "NewRig");
        for (int i = 0; i < 150; i++) Step();
        angler.Hold = true; for (float t = 0; t < 0.6f; t += 1 / 60f) Step(); angler.Hold = false;
        for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
        for (int i = 0; i < 120; i++) Step();
        Call(angler, "Lay");
        for (int i = 0; i < 150; i++) Step();
        Hooked("잉어", 1.5f, angler.Sim.FloatPosition + Vector3.down * 0.3f);
        var line = Of<LineRenderer>(angler, "line"); var bead = Of<Transform>(angler, "bead"); var beam = Of<RodBeam>(angler, "beam");
        var made = (RodModel)typeof(Angler).GetProperty("Made", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(angler);
        var log = new System.Text.StringBuilder(); int frame = 0;
        void Note(string at)
        {
            var ring = made.guides[^1].position; var l0 = line.GetPosition(0); var l1 = line.GetPosition(1);
            var last = made.bones[^1].position - made.bones[^3].position;
            log.Append($"\n  {at}: laid {angler.Laid}, line[0] {100 * (l0 - ring).magnitude:0.0} cm from the drawn ring, line[1] {100 * (l1 - ring).magnitude:0.0} cm, bead {(bead.gameObject.activeSelf ? $"{100 * (bead.position - ring).magnitude:0.0} cm" : "off")}, beam tip {100 * (beam.Tip - ring).magnitude:0.0} cm, last piece to line {Vector3.Angle(last, l1 - l0):0} deg, {angler.Sim.Tension:0.0} N");
        }
        var (sideAt, lookAt) = SideOf(0.6f);
        Pair("laidstrike", 0.1f, () =>
        {
            frame++;
            angler.Hold = frame == 2; // the strike, pressed once
            angler.Reel = frame > 20 && angler.Sim.Tension < 7;
            Step();
            if (frame % 6 == 0) Note($"{frame / 60f:0.0} s");
        }, sideAt, lookAt);
        for (int i = 0; i < 180; i++) { angler.Reel = angler.Sim.Tension < 7; Step(); if (i % 30 == 29) Note($"fight {1 + (i + 1) / 60f:0.0} s"); }
        angler.Reel = false;
        Shot("laidstrike-fight", 65, () => { angler.Reel = angler.Sim.Tension < 7; Step(); }, 8);
        Debug.Log("RODS laid strike" + log);
    });
    /// 2026-12-30: the bell rung hard on the laid ledger rod at 21:30 (a fish drawing the bait off, Taking), every 0.1 s: the line tight from the
    /// tip ring to the water, the tip nodding.
    public static void RodLaidBell() => Run("rods-laidbell", 21.5, () =>
    {
        var shore = Shore();
        var at = shore + new Vector3(1.5f, 0, 0);
        Stand(at, at + new Vector3(-12, -0.1f, 0));
        angler.TakeUp(Tackle.Float, true);
        typeof(Angler).GetProperty("Ledger").SetValue(angler, true);
        Call(angler, "NewRig");
        angler.PutOn(Food.Worm); // a bare hook is not taken
        for (int i = 0; i < 150; i++) Step();
        angler.Hold = true; for (float t = 0; t < 0.6f; t += 1 / 60f) Step(); angler.Hold = false;
        for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
        for (int i = 0; i < 120; i++) Step();
        Call(angler, "Lay");
        for (int i = 0; i < 150; i++) Step();
        angler.Meet(Species.Of("잉어"), 1.5f, 8 + 5 * 1.5f, angler.Sim.HookPosition + new Vector3(2, -0.5f, 2));
        int k = 0; for (; k < 60 * 90 && angler.Sim.Fish != FishState.Taking; k++) Step();
        Debug.Log($"RODS laid bell: {angler.Sim.Fish} after {k / 60f:0.0} s, laid {angler.Laid}");
        var line = Of<LineRenderer>(angler, "line");
        var log = new System.Text.StringBuilder(); int frame = 0;
        var (sideAt, lookAt) = SideOf(0.6f);
        Pair("laidbell", 0.1f, () =>
        {
            Step();
            if (++frame % 6 == 0)
            {
                var pts = new Vector3[line.positionCount]; line.GetPositions(pts);
                float worst = 0; for (int i = 1; i < pts.Length - 1; i++) worst = Mathf.Max(worst, Vector3.Angle(pts[i] - pts[i - 1], pts[i + 1] - pts[i]));
                log.Append($" {frame / 60f:0.0} s: {angler.Sim.Fish}, laid {angler.Laid}, sharpest corner {worst:0} deg;");
            }
        }, sideAt, lookAt);
        Debug.Log("RODS laid bell strip:" + log);
    });
    static void NearCount(Tackle way, float kg) => Run("rods-nearcount", 12, () =>
    {
        var shore = Shore();
        var log = new System.Text.StringBuilder();
        var now = (Angler.NearPitch, Angler.NearSide, Angler.NearTime);
        foreach (var pose in new[] { (50f, 40f, 0.3f), now })
        {
            (Angler.NearPitch, Angler.NearSide, Angler.NearTime) = pose;
            float slackAll = 0, timeAll = 0; int thrown = 0, landed = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                UnityEngine.Random.InitState(seed);
                var at = shore + new Vector3(1.5f, 0, 0);
                Stand(at, at + new Vector3(-12, -0.1f, 0));
                angler.TakeUp(way, true);
                for (int i = 0; i < 150; i++) Step();
                if (way != Tackle.Fly)
                {
                    angler.Hold = true;
                    for (float t = 0; t < 0.6f; t += 1 / 60f) Step();
                    angler.Hold = false;
                    for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
                }
                for (int i = 0; i < 60; i++) Step();
                bool threw = false;
                void On(FishingEvent e) { if (e == FishingEvent.ThrewHook) threw = true; }
                angler.Sim.Happened += On;
                var ahead = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
                Hooked("무지개송어", kg, cam.transform.position + ahead * 6 + Vector3.down * 2);
                float slack = 0, t2 = 0;
                for (; t2 < 40 && angler.Sim.Fish == FishState.Hooked; t2 += 1 / 60f)
                {
                    angler.Reel = angler.Sim.Tension < 7;
                    Step();
                    if (angler.Sim.Tension < 0.3f) slack += 1 / 60f;
                }
                angler.Sim.Happened -= On;
                angler.Reel = false;
                slackAll += slack; timeAll += t2; if (threw) thrown++; if (angler.Sim.Fish == FishState.Landed) landed++;
                for (int i = 0; i < 60; i++) Step();
            }
            log.Append($"\n  {way} {kg} kg near {pose.Item1}/{pose.Item2}/{pose.Item3}: {timeAll / 20:0.0} s to the net, slack {slackAll / 20:0.00} s, {thrown} hooks thrown, {landed} landed");
        }
        (Angler.NearPitch, Angler.NearSide, Angler.NearTime) = now;
        Debug.Log("RODS near count" + log);
    });

    public static void RodBendFloatRun12() { Angler.RunLower = 12; BendStrip(Tackle.Float, false, 1, 0, 0, false, true); }
    public static void RodBendFloatRun20() { Angler.RunLower = 20; BendStrip(Tackle.Float, false, 1, 0, 0, false, true); }
    public static void RodBendLureLeft() => BendStrip(Tackle.Lure, false, 1, -5);
    public static void RodBendLure3() => BendStrip(Tackle.Lure, false, 3);
    static void BendStrip(Tackle way, bool near = false, float kg = 1, float right = 0, float later = 0, bool swap = false, bool runs = false) => Run("rods-bendstrip", 12, () =>
    {
        UnityEngine.Random.InitState(7); // the same fish each run, so that two poses can be compared
        var shore = Shore();
        Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
        angler.TakeUp(way, true);
        for (int i = 0; i < 150; i++) Step();
        if (way != Tackle.Fly)
        {
            angler.Hold = true;
            for (float t = 0; t < 0.6f; t += 1 / 60f) Step();
            angler.Hold = false;
            for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
        }
        else if (!near)
        {
            // Cast out with three false casts, some 13 m, as one fishes: tied on, the fly lay 4 m off and the fish came in under the rod.
            var cast = Of<FlyLine>(angler, "cast");
            for (int stroke = 0; stroke < 4; stroke++)
            {
                angler.Hold = stroke % 2 == 0;
                float t = 0, from = 0;
                for (; t - from < 0.45f || angler.Lifting is > 0 and < 1 || t - from < 1.7f && cast.Straight < 0.8f; t += 1 / 60f) { Step(); if (angler.Lifting is > 0 and < 1) from = t; }
            }
            angler.Hold = false;
            for (int i = 0; i < 360 && !cast.Wet; i++) Step();
            Debug.Log($"RODS bend strip: the fly {Vector3.Distance(cast.Fly, cam.transform.position):0.0} m out, the line {cast.Length:0.0} m");
        }
        for (int i = 0; i < 240; i++) Step();
        var beam = Of<RodBeam>(angler, "beam");
        var log = new System.Text.StringBuilder();
        float Turn(int a, int b) { var p = beam.Points; return Vector3.Angle(p[a + 1] - p[a], p[b] - p[b - 1]); }
        var (sideAt, lookAt) = SideOf(0.6f);
        int frame = 0; bool skipped = false; Vector3 lastTipAt = default;
        Pair($"bend-{way.ToString().ToLower()}", release ? 0.25f : wholeFight ? 1.2f : swap ? 0.25f : 0.1f, () =>
        {
            frame++;
            if (release && frame == 19)
            {
                for (int i = 0; i < 60 * 90 && angler.Unhooking < 0.01f; i++) { angler.Reel = angler.Sim.Tension < 7 && angler.Sim.Fish == FishState.Hooked; Step(); }
                Debug.Log($"RODS release: unhooking from {Of<float>(angler, "letting"):0.00} s into kneeling, {angler.Caught.name}");
            }
            if (frame == 19 && later > 0) for (float t = 0; t < later; t += 1 / 60f) { angler.Reel = angler.Sim.Tension < 7; Step(); }
            angler.Hold = frame is >= 6 and < 12;
            var ahead = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            var aside = Vector3.Cross(Vector3.up, ahead) * right;
            if (frame == 18) Hooked("무지개송어", kg, aside + (near ? cam.transform.position + ahead * 2.5f + Vector3.down * 2.2f : (way == Tackle.Fly ? Of<FlyLine>(angler, "cast").Fly : angler.Sim.FloatPosition) + Vector3.down * 0.6f));
            // Over to the other side by hand, at 3 m/s, so that the line stays tight (in one frame it lay slack and the rod rested), till it is
            // 5 m over on the other side: swimming on its own the fish held its side against 10 m of carrying.
            if (swap && frame >= 25 && frame < 25 + 400 && Vector3.Dot(angler.Sim.HookPosition - cam.transform.position, Vector3.Cross(Vector3.up, ahead)) * Mathf.Sign(right) > -5) angler.Sim.Shift(-Vector3.Cross(Vector3.up, ahead) * Mathf.Sign(right) * (3 / 60f));
            if ((near && way != Tackle.Fly || wholeFight) && frame > 18) angler.Reel = angler.Sim.Tension < 7; // the line cast out is wound in to the fish at the feet
            if (runs && frame > 18) { typeof(FishingSim).GetField("running", Inside).SetValue(angler.Sim, true); typeof(Angler).GetField("running", Inside).SetValue(angler, 1.2f); } // what the Angler reads for a run: line going off at 1.2 m/s
            Step();
            // Unhooked, the fish rests in the hands for seconds while nothing happens to the rod: on to where the eyes begin to come up.
            if (release && !skipped && frame > 40 && angler.Kneeling && Of<bool>(angler, "unhooked") && angler.Unhooking <= 0)
            {
                skipped = true; float from = Of<float>(angler, "letting");
                for (int i = 0; i < 60 * 30 && angler.Kneeling && Of<float>(angler, "sunk") > 0.97f; i++) Step();
                log.Append($"\n  (skipped from {from:0.00} to {Of<float>(angler, "letting"):0.00} s of kneeling, where the eyes start up)");
            }
            if (release) cam.transform.localRotation = Quaternion.Euler(player.GetComponent<Walker>().Pitch, 0, 0); // Walker does this in play: kneeling the eyes go down to the fish
            if (frame == 90 && way == Tackle.Float)
            {
                // Each ring against the blank and against the line drawn through the rod: does the line touch every ring after the roll?
                var made = typeof(Angler).GetProperty("Made", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(angler) as RodModel;
                var inner = Of<LineRenderer>(angler, "inner");
                var pts = new Vector3[inner.positionCount]; inner.GetPositions(pts);
                var q = beam.Points; var ring = new System.Text.StringBuilder("\n  rings (cm from the blank / from the drawn line):");
                foreach (var g in made.guides)
                {
                    float toBlank = 1e9f, toLine = 1e9f;
                    for (int k = 1; k < q.Length; k++) toBlank = Mathf.Min(toBlank, Vector3.Distance(g.position, q[k]));
                    foreach (var pnt in pts) toLine = Mathf.Min(toLine, Vector3.Distance(g.position, pnt));
                    ring.Append($" {toBlank * 100:0.0}/{toLine * 100:0.0}");
                }
                // The turn of the blank piece by piece, degrees: where the bend sits.
                ring.Append("\n  turn per piece:");
                for (int k = 2; k < q.Length - 1; k++) ring.Append($" {Vector3.Angle(q[k] - q[k - 1], q[k + 1] - q[k]):0}");
                log.Append(ring);
            }
            if (wholeFight && frame % (release ? 15 : 6) == 0)
            {
                var spoon = Of<Transform>(angler, "lure");
                if (angler.Kneeling)
                {
                    var right = Of<Arm[]>(hands, "arms")[1];
                    Vector3 E(Vector3 w) => cam.transform.InverseTransformPoint(w);
                    Transform Bone(string n) => right.GetComponentsInChildren<Transform>(true).First(t => t.name == n);
                    log.Append($"\n  kneeling: grip {E(angler.Rod.position)}, butt {E(angler.Rod.TransformPoint(0, 0, -0.25f))}, right shoulder {E(Bone("upper").position)}, elbow {E(Bone("fore").position)}, hand {E(Bone("hand").position)}");
                }
                log.Append($"\n  {frame / 6}: {angler.Sim.Fish}, fish shown {angler.Caught.gameObject.activeSelf}, letting {Of<float>(angler, "letting"):0.00}, unhooking {angler.Unhooking:0.00}, kneeling {angler.Kneeling}, yaw {player.transform.eulerAngles.y:0}, tip {(beam.Tip - lastTipAt).magnitude * 60 / 15:0.00} m/s over the cell, lure {Vector3.Angle(Of<Transform>(angler, "lure").position - beam.Tip, Vector3.down):0} deg off plumb, eye pitch {player.GetComponent<Walker>().Pitch:0}, rod at the eye {cam.transform.InverseTransformPoint(angler.Rod.position)}, lure {Vector3.Distance(spoon.position, Of<Vector3>(angler, "lipAt")) * 100:0} cm from the lip, lure {Vector3.Distance(spoon.position, beam.Tip):0.00} m from the tip");
                lastTipAt = beam.Tip;
            }
            if (swap && frame % 15 == 0)
                log.Append($"\n  {frame / 60f:0.00} s: pull {angler.Sim.Tension:0.0} N, tip to fish {Vector3.Distance(beam.Tip, angler.Sim.HookPosition):0.0} m, line out {angler.Sim.LineLength:0.0} m, reel {angler.Reel}, lean {Of<float>(angler, "leanSide"):0.00}");
            if (frame % 6 == 0)
            {
                var p = beam.Points; int n = RodBeam.Nodes, third = (n - 2) / 3;
                var lineWay = angler.Sim.Line.Length > 1 ? angler.Sim.Line[1] - p[n - 1] : Vector3.zero; // from the blank's tip, which the beam is pulled from
                float opens = lineWay == Vector3.zero ? 180 : Vector3.Angle(p[1] - p[n - 1], lineWay);
                log.Append($"\n  {frame / 60f:0.0} s: butt and line {opens:0} deg apart (lowered {Of<float>(angler, "closing"):0.00}, the rod {Vector3.Angle(angler.Rod.forward, Vector3.ProjectOnPlane(angler.Rod.forward, Vector3.up)):0} deg off level), turn butt {Turn(1, 1 + third):0} mid {Turn(1 + third, 1 + 2 * third):0} tip {Turn(1 + 2 * third, n - 1):0} deg, the tip {(lineWay == Vector3.zero ? "-" : Vector3.Angle(p[n - 1] - p[n - 2], lineWay).ToString("0"))} deg off the line, pull {angler.Sim.Tension:0.0} N, {angler.Sim.Fish}");
            }
        }, sideAt, lookAt, null, release ? 32 : 16);
        angler.Hold = false;
        Debug.Log($"RODS bend strip {way}{(near ? " near" : "")}:{log}");
    });

    /// A 2 kg trout on the float rod as one who plays it right: holding (RodFightHold), and from the start of its first run (RodFightRun), every
    /// 0.15 s. The hand lets go 0.7 s into a hard pull and winds 0.7 s after it eases.
    public static void RodFightHold() => Fought(false);
    public static void RodFightRun() => Fought(true);
    static void Fought(bool run) => Run("rods-fought", 12, () =>
    {
        var shore = Shore();
        UnityEngine.Random.InitState(7);
        Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
        angler.TakeUp(Tackle.Float, true);
        for (int i = 0; i < 150; i++) Step();
        // Cast out first, and the fish takes under the float: hooked without a cast, the float hung under the tip as if the fish were there.
        angler.Hold = true;
        for (float t = 0; t < 0.6f; t += 1 / 60f) Step();
        angler.Hold = false;
        for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
        for (int i = 0; i < 120; i++) Step();
        Hooked("무지개송어", 2, angler.Sim.FloatPosition + Vector3.down * 0.8f);
        float hard = 0, soft = 9;
        void Play() { (hard, soft) = angler.Sim.Tension > 7.8f ? (hard + 1 / 60f, 0f) : (0f, soft + 1 / 60f); angler.Reel = hard < 0.7f && soft > 0.7f; Step(); }
        for (int i = 0; i < 90; i++) Play();
        // Holding: the fish bores on a tight line without running off. The run: its first rush, line going out (a 2 kg trout makes no second before it is in, Logs/tackle-edit/05-rods-fought).
        for (int i = 0; i < 2400 && angler.Sim.Fish == FishState.Hooked && (run ? Of<float>(angler, "running") < 0.15f : Of<float>(angler, "running") > 0.05f || angler.Sim.Tension < 3); i++) Play();
        Debug.Log($"RODS fought: from {(run ? "the run" : "holding")}, {angler.Sim.Fish}, running {Of<float>(angler, "running"):0.00} m/s");
        var (sideAt, lookAt) = SideOf(1.5f);
        var pulls = new System.Text.StringBuilder(); int frame = 0;
        Pair(run ? "fight-run" : "fight-hold", 0.15f, () => { Play(); if (++frame % 9 == 0) pulls.Append($" {frame / 9}: {angler.Sim.Tension:0.0} N {Of<float>(angler, "running"):0.0} m/s{(angler.Reel ? " winding" : "")}"); }, sideAt, lookAt);
        angler.Reel = false;
        Debug.Log($"RODS fought each cell:{pulls}");
    });

    /// The bend under a fish from the eye: rows float, lure, fly; columns 0.5, 2 and 5 kg trout 2.5 s into the fight, played right, and the 2 kg
    /// one again from the side. One picture.
    public static void RodBendEye() => Run("rods-bend", 12, () =>
    {
        var shore = Shore();
        const int w = 640, h = 360;
        var sheet = new Texture2D(w * 4, h * 3, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var side = new GameObject("Side camera").AddComponent<Camera>();
        side.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
        (side.nearClipPlane, side.fieldOfView) = (0.05f, 55);
        var ways = new[] { Tackle.Float, Tackle.Lure, Tackle.Fly };
        for (int row = 0; row < 3; row++)
            for (int col = 0; col < 4; col++)
            {
                float kg = col == 0 ? 0.5f : col == 2 ? 5 : 2;
                UnityEngine.Random.InitState(3);
                Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
                angler.TakeUp(ways[row], true);
                for (int i = 0; i < 150; i++) Step();
                if (ways[row] != Tackle.Fly)
                {
                    angler.Hold = true;
                    for (float t = 0; t < 0.6f; t += 1 / 60f) Step();
                    angler.Hold = false;
                    for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
                    for (int i = 0; i < 60; i++) Step();
                }
                Hooked("무지개송어", kg, ways[row] != Tackle.Fly ? angler.Sim.FloatPosition + Vector3.down * 0.8f : shore + new Vector3(-14, -1, 1));
                float hard = 0, soft = 9;
                for (int i = 0; i < 150; i++) { (hard, soft) = angler.Sim.Tension > 7.8f ? (hard + 1 / 60f, 0f) : (0f, soft + 1 / 60f); angler.Reel = hard < 0.7f && soft > 0.7f; Step(); }
                angler.Reel = false;
                var c = cam;
                if (col == 3) { var (at, look) = SideOf(1.5f); side.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look - at)); c = side; }
                c.targetTexture = small;
                if (c == cam) c.fieldOfView = 60;
                BodyCheck.Render(c, c == cam ? 8 : 2);
                RenderTexture.active = small;
                sheet.ReadPixels(new Rect(0, 0, w, h), col * w, (2 - row) * h);
                c.targetTexture = null;
                Debug.Log($"RODS bend {ways[row]} {kg} kg: {angler.Sim.Fish}, pull {angler.Sim.Tension:0.0} N");
            }
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes($"{folder}/bend.jpg", sheet.EncodeToJPG(88));
        Object.DestroyImmediate(side.gameObject);
        cam.targetTexture = rt;
        cam.fieldOfView = 65;
    });

    /// The spoon worked, every 0.15 s: wound steadily (cells 1 to 4), a pause (5 to 8), twitched while wound (9 to 12, twitches at 9 and 11).
    public static void RodLureWork() => Run("rods-lurework", 12, () =>
    {
        var shore = Shore();
        Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
        angler.TakeUp(Tackle.Lure, true);
        for (int i = 0; i < 150; i++) Step();
        angler.Hold = true;
        for (float t = 0; t < 0.3f; t += 1 / 60f) Step();
        angler.Hold = false;
        for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
        for (int i = 0; i < 60; i++) Step();
        // Wound in to some 7 m, where a spoon in clear water can be made out from the bank.
        angler.Reel = true;
        for (int i = 0; i < 1800 && Vector3.Distance(cam.transform.position, angler.Sim.FloatPosition) > 6.5f; i++) Step();
        var (sideAt, lookAt) = SideOf(0.6f);
        int frame = 0;
        var log = new System.Text.StringBuilder();
        Pair("lure-work", 0.15f, () =>
        {
            frame++;
            angler.Reel = frame < 36 || frame > 72;
            angler.Hold = frame is > 72 and < 76 or > 90 and < 94;
            Step();
            if (frame % 9 == 0) log.Append($" {frame / 9}: {Vector3.Distance(cam.transform.position, angler.Sim.FloatPosition):0.0} m, {Of<float>(angler, "moving"):0.00} m/s, {angler.Sim.FloatPosition.y - Of<float>(angler, "waterAt"):0.00} m under");
        }, sideAt, lookAt, () =>
        {
            // The second sheet from close by, a metre over the water beside the spoon, to judge how it swims, flutters and darts.
            var l = angler.Sim.FloatPosition; var home = cam.transform.position - l; home.y = 0;
            return (l + home.normalized * 0.9f + Vector3.Cross(Vector3.up, home.normalized) * 0.6f + Vector3.up * 0.7f, l);
        });
        angler.Reel = angler.Hold = false;
        var spoon = Of<Transform>(angler, "lure");
        Debug.Log($"RODS lure work:{log}; the lure {(spoon.gameObject.activeInHierarchy ? "shown" : "hidden")} {Vector3.Distance(spoon.position, angler.Sim.FloatPosition):0.00} m from where the sim has it, {spoon.GetComponentsInChildren<Renderer>().Length} renderers, {spoon.lossyScale.x:0.00} scale");
    });

    /// Numbers only: is the spoon drawn where the sim has it, after a cast and some winding.
    public static void RodLureSeen() => Run("rods-lureseen", 12, () =>
    {
        var shore = Shore();
        Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
        angler.TakeUp(Tackle.Lure, true);
        for (int i = 0; i < 150; i++) Step();
        var spoon = Of<Transform>(angler, "lure");
        var near = new GameObject("Near camera").AddComponent<Camera>();
        near.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
        (near.nearClipPlane, near.fieldOfView) = (0.02f, 40);
        var sheet = new Texture2D(640 * 3, 360, TextureFormat.RGB24, false);
        var small = new RenderTexture(640, 360, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        int shot = 0;
        void Say(string when)
        {
            var l = spoon.position; var home = cam.transform.position - l; home.y = 0;
            var at = l + home.normalized * 0.5f + Vector3.Cross(Vector3.up, home.normalized) * 0.3f + Vector3.up * 0.35f;
            near.transform.SetPositionAndRotation(at, Quaternion.LookRotation(l - at));
            if (when == "wound 2 s") foreach (var m in Of<Material[]>(angler, "glints")) m.SetColor("_EmissiveColor", Color.white * 9 * Mathf.Max(1, Vector3.Distance(cam.transform.position, spoon.position) / 4)); // forced: does a flash show at all, as bright as Glint gives it
            near.targetTexture = small; BodyCheck.Render(near, 2); RenderTexture.active = small;
            sheet.ReadPixels(new Rect(0, 0, 640, 360), 640 * shot++, 0); near.targetTexture = null; RenderTexture.active = null;
            if (when == "wound 2 s")
            {
                cam.targetTexture = rt; BodyCheck.Render(cam, 8); RenderTexture.active = rt;
                var eyeShot = new Texture2D(2560, 1440, TextureFormat.RGB24, false); eyeShot.ReadPixels(new Rect(0, 0, 2560, 1440), 0, 0);
                System.IO.File.WriteAllBytes($"{folder}/eye-flash.jpg", eyeShot.EncodeToJPG(90)); RenderTexture.active = null;
            }
            Say2(when);
        }
        void Say2(string when) => Debug.Log($"RODS lure seen {when}: {(spoon.gameObject.activeInHierarchy ? "shown" : "hidden")}, bare {angler.Bare}, {Vector3.Distance(spoon.position, angler.Sim.FloatPosition):0.00} m from the sim's, {spoon.GetComponentsInChildren<Renderer>(true).Length} renderers ({spoon.GetComponentsInChildren<Renderer>().Length} on), scale {spoon.lossyScale.x:0.00}, at {spoon.position}");
        Say("in the hand");
        angler.Hold = true;
        for (float t = 0; t < 0.3f; t += 1 / 60f) Step();
        angler.Hold = false;
        for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
        Say("landed");
        angler.Reel = true;
        for (int i = 0; i < 120; i++) Step();
        Say("wound 2 s");
        angler.Reel = false;
        System.IO.File.WriteAllBytes($"{folder}/lure-near.jpg", sheet.EncodeToJPG(90));
        Object.DestroyImmediate(near.gameObject);
        Debug.Log($"RODS MEASURED {System.IO.Path.GetFullPath(folder)}");
    });

    /// The spoon from the eye, from landing to the bank, every 1.5 s or at the first flash in half a second more: wound 2 s, a pause of 1, wound with a twitch, and so on. Half the screen's
    /// size a cell. Logs per cell how far, how deep, how long it is drawn in pixels of 1440 and the brightest flash in the second before.
    public static void RodLureEyeNoon() => LureEye("noon", 12);
    public static void RodLureEyeDusk() => LureEye("1742", 17.7);
    static void LureEye(string name, double hour) => Run("rods-lureeye", hour, () =>
    {
        var shore = Shore();
        Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
        angler.TakeUp(Tackle.Lure, true);
        for (int i = 0; i < 150; i++) Step();
        angler.Hold = true;
        for (float t = 0; t < 0.35f; t += 1 / 60f) Step();
        angler.Hold = false;
        for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
        const int w = 1280, h = 720;
        var sheet = new Texture2D(w * 4, h * 3, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var lure = Of<Transform>(angler, "lure");
        var log = new System.Text.StringBuilder();
        int frame = 0;
        for (int k = 0; k < 12; k++)
        {
            float bright = 0; int flashes = 0; bool was = false;
            if (k > 0) for (int i = 0; i < 90; i++)
                {
                    frame++;
                    int phase = frame % 240; // wound 2 s, still 1 s, wound 1 s with a twitch in it
                    angler.Reel = phase < 120 || phase >= 180;
                    angler.Hold = phase is >= 200 and < 204;
                    Step();
                    float g = Of<float>(angler, "glinted");
                    bright = Mathf.Max(bright, g);
                    if (g > 0.3f && !was) flashes++;
                    was = g > 0.3f;
                }
            // Drawn at a flash when one comes within half a second more (the picture is to show how it is seen, at its moment).
            int waited = 0;
            for (; k > 0 && waited < 30 && Of<float>(angler, "glinted") < 0.6f; waited++) { frame++; int phase = frame % 240; angler.Reel = phase < 120 || phase >= 180; Step(); }
            angler.Reel = angler.Hold = false;
            cam.targetTexture = small;
            cam.fieldOfView = 65;
            BodyCheck.Render(cam, 8);
            RenderTexture.active = small;
            sheet.ReadPixels(new Rect(0, 0, w, h), (k % 4) * w, (2 - k / 4) * h);
            cam.targetTexture = null;
            float d = Vector3.Distance(cam.transform.position, lure.position);
            log.Append($"\n  cell {k + 1}: {d:0.0} m, {Of<float>(angler, "waterAt") - lure.position.y:0.00} m under, {0.055f * lure.lossyScale.x / (d * 2 * Mathf.Tan(32.5f * Mathf.Deg2Rad)) * 1440:0} px long, flashes {flashes} up to {bright:0.00}, drawn at {Of<float>(angler, "glinted"):0.00} after {waited / 60f:0.00} s more");
            if (d < 2.5f || angler.Sim.Fish != FishState.None) break;
        }
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes($"{folder}/lure-eye-{name}.jpg", sheet.EncodeToJPG(88));
        cam.targetTexture = rt;
        Debug.Log($"RODS lure eye {name}:{log}");
    });

    /// 24 frames 0.05 s apart from close by, the line left out: wound (1 to 8), the pause (9 to 16), a twitch at 17 and wound on.
    public static void RodLureMotion() => Run("rods-luremotion", 12, () =>
    {
        var shore = Shore();
        Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
        angler.TakeUp(Tackle.Lure, true);
        for (int i = 0; i < 150; i++) Step();
        angler.Hold = true;
        for (float t = 0; t < 0.3f; t += 1 / 60f) Step();
        angler.Hold = false;
        for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
        for (int i = 0; i < 60; i++) Step();
        angler.Reel = true;
        for (int i = 0; i < 1800 && Vector3.Distance(cam.transform.position, angler.Sim.FloatPosition) > 7; i++) Step();
        var near = new GameObject("Near camera").AddComponent<Camera>();
        near.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
        (near.nearClipPlane, near.fieldOfView) = (0.02f, 40);
        const int w = 480, h = 270;
        var sheet = new Texture2D(w * 6, h * 4, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var lure = Of<Transform>(angler, "lure");
        var thread = Of<LineRenderer>(angler, "line");
        int frame = 0;
        for (int k = 0; k < 24; k++)
        {
            for (int i = 0; i < 3; i++)
            {
                frame++;
                angler.Reel = frame <= 24 || frame > 48;
                angler.Hold = frame is > 48 and < 52;
                Step();
            }
            var l = lure.position; var home = cam.transform.position - l; home.y = 0;
            var at = l + home.normalized * 0.7f + Vector3.Cross(Vector3.up, home.normalized) * 0.45f + Vector3.up * 0.5f;
            near.transform.SetPositionAndRotation(at, Quaternion.LookRotation(l - at));
            thread.enabled = false;
            near.targetTexture = small; BodyCheck.Render(near, 2); RenderTexture.active = small;
            sheet.ReadPixels(new Rect(0, 0, w, h), (k % 6) * w, (3 - k / 6) * h);
            near.targetTexture = null; RenderTexture.active = null;
            thread.enabled = true;
        }
        angler.Reel = angler.Hold = false;
        System.IO.File.WriteAllBytes($"{folder}/lure-motion.jpg", sheet.EncodeToJPG(88));
        Object.DestroyImmediate(near.gameObject);
        Debug.Log($"TACKLE SEEN {System.IO.Path.GetFullPath(folder)}");
    });

    /// The minnow wound, the dry fly and the nymph's yarn on the water from the eye where each is fished, every 0.5 s, noon: rows minnow, dry, nymph.
    public static void RodBaitsEye() => Run("rods-baitseye", 12, () =>
    {
        var shore = Shore();
        const int w = 960, h = 540;
        var sheet = new Texture2D(w * 4, h * 3, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var log = new System.Text.StringBuilder();
        for (int row = 0; row < 3; row++)
        {
            Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
            if (row == 0)
            {
                angler.TakeUp(Tackle.Lure, true, true);
                for (int i = 0; i < 150; i++) Step();
                angler.Hold = true;
                for (float t = 0; t < 0.45f; t += 1 / 60f) Step();
                angler.Hold = false;
                for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
                angler.Reel = true;
                for (int i = 0; i < 90; i++) Step();
            }
            else
            {
                angler.TakeUp(Tackle.Fly, true);
                if (row == 2) { typeof(Angler).GetProperty("Nymph").SetValue(angler, true); typeof(Angler).GetMethod("LookNymph", Inside).Invoke(angler, null); }
                for (int i = 0; i < 150; i++) Step();
                var line = Of<FlyLine>(angler, "cast");
                for (int stroke = 0; stroke < 4; stroke++) { angler.Hold = stroke % 2 == 0; float t = 0; for (; t < 0.45f || t < 1.7f && line.Straight < 0.8f; t += 1 / 60f) Step(); }
                angler.Hold = false;
                for (int i = 0; i < 120; i++) Step();
            }
            for (int col = 0; col < 4; col++)
            {
                if (col > 0) for (int i = 0; i < 30; i++) Step();
                cam.targetTexture = small; cam.fieldOfView = 65;
                BodyCheck.Render(cam, 8);
                RenderTexture.active = small;
                sheet.ReadPixels(new Rect(0, 0, w, h), col * w, (2 - row) * h);
                cam.targetTexture = null;
            }
            angler.Reel = false;
            var at = row == 0 ? angler.Sim.FloatPosition : Of<FlyLine>(angler, "cast").Fly;
            log.Append($"\n  {(row == 0 ? "minnow" : row == 1 ? "dry fly" : "nymph")}: {Vector3.Distance(cam.transform.position, at):0.0} m out");
        }
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes($"{folder}/baits-eye.jpg", sheet.EncodeToJPG(88));
        cam.targetTexture = rt;
        Debug.Log($"RODS baits eye:{log}");
        Debug.Log($"TACKLE SEEN {System.IO.Path.GetFullPath(folder)}");
    });

    /// The line on the reel and the rod: rows float, lure, fly (the fly with line out, at rest on the water); columns the eye, beside the reel,
    /// under the grip, from 0.4 m. Noon.
    public static void RodReels() => Run("rods-reels", 12, () =>
    {
        var shore = Shore();
        const int w = 960, h = 540;
        var sheet = new Texture2D(w * 3, h * 3, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var near = new GameObject("Near camera").AddComponent<Camera>();
        near.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
        (near.nearClipPlane, near.fieldOfView) = (0.01f, 50);
        var ways = new[] { Tackle.Float, Tackle.Lure, Tackle.Fly };
        for (int row = 0; row < 3; row++)
        {
            Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
            angler.TakeUp(ways[row], true);
            for (int i = 0; i < 150; i++) Step();
            if (ways[row] == Tackle.Fly)
            {
                var line = Of<FlyLine>(angler, "cast");
                for (int stroke = 0; stroke < 4; stroke++) { angler.Hold = stroke % 2 == 0; float t = 0; for (; t < 0.45f || t < 1.7f && line.Straight < 0.8f; t += 1 / 60f) Step(); }
                angler.Hold = false;
                for (int i = 0; i < 180; i++) Step();
            }
            var model = (RodModel)typeof(Angler).GetProperty("Made", Inside).GetValue(angler);
            var reel = model.spool.position;
            var rod = angler.Rod;
            for (int col = 0; col < 3; col++)
            {
                var c = cam;
                if (col > 0)
                {
                    var at = col == 1 ? reel - rod.right * 0.35f + rod.up * 0.05f + rod.forward * 0.1f : reel - rod.up * 0.3f - rod.right * 0.15f + rod.forward * 0.25f;
                    near.transform.SetPositionAndRotation(at, Quaternion.LookRotation(reel + rod.forward * 0.15f - at, rod.up));
                    c = near;
                }
                c.targetTexture = small;
                if (c == cam) c.fieldOfView = 65;
                BodyCheck.Render(c, c == cam ? 8 : 4);
                RenderTexture.active = small;
                sheet.ReadPixels(new Rect(0, 0, w, h), col * w, (2 - row) * h);
                c.targetTexture = null;
            }
        }
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes($"{folder}/reels.jpg", sheet.EncodeToJPG(90));
        Object.DestroyImmediate(near.gameObject);
        cam.targetTexture = rt;
    });

    /// The lure rod's bail: loading (open, the finger on the line), 0.25 s into the throw (coils off the lip), the spoon sinking (open), the
    /// handle turned (shut). Top row beside the reel from 0.35 m, bottom row the eye. Logs each click.
    public static void RodBail() => Run("rods-bail", 12, () =>
    {
        var shore = Shore();
        Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
        angler.TakeUp(Tackle.Lure, true);
        for (int i = 0; i < 150; i++) Step();
        // As NightCheck steps it: no picture set. The line's widths must still be those of a 1440 picture.
        var was = cam.targetTexture; cam.targetTexture = null; Step();
        var thread = Of<LineRenderer>(angler, "line");
        Debug.Log($"RODS bail: stepped with no picture, the camera {cam.pixelHeight} px high, the line {thread.startWidth * 1000:0.00} mm at the tip, a pixel a metre off {Angler.Pixel(cam) * 1000:0.000} mm");
        cam.targetTexture = was;
        int clicks = 0;
        angler.Did += (what, at) => { if (what == TackleSound.Bail) clicks++; };
        const int w = 960, h = 540;
        var sheet = new Texture2D(w * 4, h * 2, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var near = new GameObject("Near camera").AddComponent<Camera>();
        near.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
        (near.nearClipPlane, near.fieldOfView) = (0.01f, 50);
        var model = (RodModel)typeof(Angler).GetProperty("Made", Inside).GetValue(angler);
        var log = new System.Text.StringBuilder();
        void Shot(int col, string when)
        {
            var rod = angler.Rod; var reel = model.spool.position;
            var at = reel - rod.right * 0.33f + rod.up * 0.06f + rod.forward * 0.12f;
            near.transform.SetPositionAndRotation(at, Quaternion.LookRotation(reel + rod.forward * 0.12f - at, rod.up));
            foreach (var (c, row) in new[] { (near, 0), (cam, 1) })
            {
                c.targetTexture = small;
                if (c == cam) c.fieldOfView = 65;
                BodyCheck.Render(c, c == cam ? 6 : 4);
                RenderTexture.active = small;
                sheet.ReadPixels(new Rect(0, 0, w, h), col * w, (1 - row) * h);
                c.targetTexture = null;
            }
            var tipAt = typeof(Angler).GetMethod("Fingertip", Inside).Invoke(angler, null);
            var hand = player.GetComponent<Hands>();
            var fe = Of<Transform>(angler, "fingerEnd"); var fb = Of<Transform>(angler, "fingerBone");
            log.Append($"\n  end {(fe ? fe.name + " " + fe.gameObject.activeInHierarchy : "null")} bone {(fb ? fb.name + " " + fb.gameObject.activeInHierarchy : "null")}");
            log.Append($"\n  {when}: bail {Of<float>(angler, "bailShown"):0.00}, clicks {clicks}, fingertip {tipAt}, right arm {(hand && hand.right ? hand.right.name : "none")}, bones named index: {(hand && hand.right ? string.Join(",", hand.right.GetComponentsInChildren<Transform>(true).Where(t => t.name.Contains("index")).Select(t => t.name)) : "")}, load {Of<float>(angler, "load"):0.00}");
        }
        angler.Hold = true;
        for (float t = 0; t < 0.4f; t += 1 / 60f) Step();
        Shot(0, "loading");
        for (float t = 0; t < 0.1f; t += 1 / 60f) Step();
        angler.Hold = false;
        for (int i = 0; i < 15; i++) Step();
        Shot(1, "0.25 s thrown");
        for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
        for (int i = 0; i < 60; i++) Step();
        Shot(2, "sinking");
        angler.Reel = true;
        for (int i = 0; i < 20; i++) Step();
        Shot(3, "wound");
        angler.Reel = false;
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes($"{folder}/bail.jpg", sheet.EncodeToJPG(90));
        Object.DestroyImmediate(near.gameObject);
        cam.targetTexture = rt;
        Debug.Log($"RODS bail:{log}");
    });

    /// The float's line from the eye by night: 12:00, 19:24, 21:30, each as the game has it, without the line's own light, and with the blending
    /// of earlier frames on. Columns those three, rows the hours. Crops round the float are what to look at.
    public static void RodNightLine() => Run("rods-nightline", 12, () =>
    {
        var shore = Shore();
        Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
        angler.TakeUp(Tackle.Float, true);
        for (int i = 0; i < 150; i++) Step();
        angler.Hold = true;
        for (float t = 0; t < 0.25f; t += 1 / 60f) Step();
        angler.Hold = false;
        for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
        for (int i = 0; i < 180; i++) Step();
        const int w = 1280, h = 720;
        var sheet = new Texture2D(w * 3, h * 3, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var skin = angler.lineSkin; // Start made it the angler's own copy
        var day = Object.FindAnyObjectByType<Day>();
        double[] hours = { 12, 19.4, 21.5 };
        for (int row = 0; row < 3; row++)
            for (int col = 0; col < 3; col++)
            {
                day.Show(hours[row]);
                cam.targetTexture = small; cam.fieldOfView = 65;
                Step();
                if (col == 1) skin.SetColor("_EmissiveColor", Color.black);
                skin.SetFloat("_ExcludeFromTUAndAA", col == 2 ? 0 : 1);
                UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(skin);
                BodyCheck.Render(cam, 8);
                RenderTexture.active = small;
                sheet.ReadPixels(new Rect(0, 0, w, h), col * w, (2 - row) * h);
                cam.targetTexture = null;
                var line = Of<LineRenderer>(angler, "line");
                Debug.Log($"RODS night line {hours[row]} col {col}: widths {line.startWidth * 1000:0.00} to {line.endWidth * 1000:0.00} mm, emissive {skin.GetColor("_EmissiveColor")}, float {Vector3.Distance(cam.transform.position, angler.Sim.FloatPosition):0.0} m");
            }
        skin.SetFloat("_ExcludeFromTUAndAA", 1);
        UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(skin);
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes($"{folder}/night-line.jpg", sheet.EncodeToJPG(90));
        cam.targetTexture = rt;
    });

    /// A small crucian brought to the hand on the float rod, and the lure rod: the line from its mouth to the float by the eye. Two pictures in a
    /// row, the widths at the line's keys logged.
    public static void RodLineHeld() => Run("rods-lineheld", 12, () =>
    {
        var shore = Shore();
        const int w = 1280, h = 720;
        var sheet = new Texture2D(w * 2, h, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var ways = new[] { Tackle.Float, Tackle.Lure };
        for (int col = 0; col < 2; col++)
        {
            Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
            angler.TakeUp(ways[col], true);
            for (int i = 0; i < 150; i++) Step();
            Hooked("붕어", 0.2f, shore + new Vector3(-5, -0.5f, 0.5f));
            for (int i = 0; i < 3600 && angler.Sim.Fish == FishState.Hooked; i++) { angler.Reel = true; Step(); }
            angler.Reel = false;
            for (int i = 0; i < 150; i++) Step();
            cam.targetTexture = small; cam.fieldOfView = 65;
            Step();
            BodyCheck.Render(cam, 8);
            RenderTexture.active = small;
            sheet.ReadPixels(new Rect(0, 0, w, h), col * w, 0);
            cam.targetTexture = null;
            var line = Of<LineRenderer>(angler, "line");
            var keys = string.Join(" ", line.widthCurve.keys.Select(k => $"{k.time:0.00}:{k.value * 1000:0.0}"));
            Debug.Log($"RODS line held {ways[col]}: {angler.Sim.Fish}, {line.positionCount} points, widths (share of length: mm) {keys}");
        }
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes($"{folder}/line-held.jpg", sheet.EncodeToJPG(90));
        cam.targetTexture = rt;
    });

    /// The rig hanging from the tip while the angler walks at 2.5 m/s along the shore, turns 90 degrees in 0.3 s, walks on and stops dead:
    /// 16 cells 0.1 s apart from the eye. Logs each frame's highest the float stood over the tip and how far it swung behind.
    public static void RodWalkFloat() => Walk(Tackle.Float);
    public static void RodWalkLure() => Walk(Tackle.Lure);
    public static void RodWalkNumbers() { numbersOnly = true; Walk(Tackle.Float); }
    static bool numbersOnly;
    static void Walk(Tackle way) => Run("rods-walk", 12, () =>
    {
        var shore = Shore();
        var from = shore + new Vector3(4, 0, 0);
        Stand(from, from + new Vector3(0, 1.3f, 12));
        angler.TakeUp(way, true);
        for (int i = 0; i < 240; i++) Step();
        const int w = 640, h = 360;
        var sheet = new Texture2D(w * 4, h * 4, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        float t = 0, yaw = player.transform.eulerAngles.y, over = -9, behind = 0, tipSpeed = 0, floatSpeed = 0;
        var log = new System.Text.StringBuilder();
        void Move()
        {
            t += 1 / 60f;
            float speed = 2.5f * Mathf.Clamp01(t / 0.4f) * Mathf.Clamp01((1.1f - t) / 0.2f); // under way in 0.4 s, the turn at 0.5 to 0.8 s, stopped within 0.2 s at 1.1 s
            if (t is > 0.5f and < 0.8f) yaw += 90 / 0.3f / 60f;
            var p = player.transform.position + Quaternion.Euler(0, yaw, 0) * Vector3.forward * speed / 60f;
            p.y = Ground(p);
            player.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));
            Physics.SyncTransforms();
            var tip0 = angler.Sim.Line[0]; var f0 = angler.Sim.FloatPosition;
            Step();
            var tip = angler.Sim.Line[0]; var f = angler.Sim.FloatPosition;
            (tipSpeed, floatSpeed) = ((tip - tip0).magnitude * 60, (f - f0).magnitude * 60);
            over = Mathf.Max(over, f.y - tip.y);
            var flat = f - tip; flat.y = 0;
            behind = Mathf.Max(behind, Vector3.Dot(flat, -(Quaternion.Euler(0, yaw, 0) * Vector3.forward)));
        }
        for (int k = 0; k < (numbersOnly ? 45 : 16); k++)
        {
            if (k > 0) for (int i = 0; i < 6; i++) Move();
            if (numbersOnly) { var tp = angler.Sim.Line[0]; var fp = angler.Sim.FloatPosition; log.Append($"\n  {t:0.0} s: float {fp.y - tp.y:+0.00;-0.00}, tip {tipSpeed:0.0} m/s, float {floatSpeed:0.0} m/s, player {player.transform.position}"); continue; }
            cam.targetTexture = small; cam.fieldOfView = 65;
            BodyCheck.Render(cam, 8);
            RenderTexture.active = small;
            sheet.ReadPixels(new Rect(0, 0, w, h), (k % 4) * w, (3 - k / 4) * h);
            cam.targetTexture = null;
            var tip = angler.Sim.Line[0]; var f = angler.Sim.FloatPosition;
            log.Append($"\n  {t:0.0} s: float {f.y - tip.y:+0.00;-0.00} m under/over the tip, {Vector3.Distance(f, tip):0.00} m from it, highest so far {over:+0.00;-0.00}, furthest behind {behind:0.00}, tip {tipSpeed:0.0} m/s, float {floatSpeed:0.0} m/s, the player at {player.transform.position}");
        }
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes($"{folder}/walk-{way.ToString().ToLower()}.jpg", sheet.EncodeToJPG(88));
        cam.targetTexture = rt;
        Debug.Log($"RODS walk {way}: line {angler.Sim.LineLength:0.00} m{log}");
    });

    /// The lure rod's throw every 0.05 s, from 0.15 s before the release: side and eye. Logs per cell the tip's bend, line out and whether the
    /// finger still holds the line.
    public static void RodThrowLure() => Run("rods-throw", 12, () =>
    {
        var shore = Shore();
        Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
        angler.TakeUp(Tackle.Lure, true);
        for (int i = 0; i < 150; i++) Step();
        var (sideAt, lookAt) = SideOf();
        angler.Hold = true;
        for (int i = 0; i < 39; i++) Step(); // held 0.8 s in all, the last 0.15 s drawn
        int frame = 0;
        var log = new System.Text.StringBuilder();
        var beam = Of<RodBeam>(angler, "beam");
        Pair("lure-throw", 0.05f, () =>
        {
            if (++frame == 9) angler.Hold = false;
            Step();
            if (frame % 3 == 0)
            {
                var p = beam.Points; int n = RodBeam.Nodes;
                float bend = Vector3.Angle(p[n - 8] - p[1], p[n - 1] - p[n - 8]);
                log.Append($"\n  {frame / 60f:0.00} s: tip against the butt {bend:0} deg, line out {angler.Sim.LineLength:0.00} m, held by the finger {Of<float>(angler, "load") > 0}, bail {Of<float>(angler, "bailShown"):0.0}");
            }
        }, sideAt, lookAt);
        angler.Hold = false;
        Debug.Log($"RODS throw (released at 0.15 s):{log}");
    });

    /// A trout takes the spoon hard at some 8 m while it is wound: the tip's bend every 0.05 s from 0.2 s before the take to 1.2 s after, and
    /// from the eye at it, 0.1 s and 0.3 s after. Is the rod still pulled down 0.35 s after "덜컥!", as a real one is till the strike.
    public static void RodLureTake() => Run("rods-luretake", 12, () =>
    {
        var shore = Shore();
        Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
        angler.TakeUp(Tackle.Lure, true);
        for (int i = 0; i < 150; i++) Step();
        angler.Hold = true;
        for (float t = 0; t < 0.6f; t += 1 / 60f) Step();
        angler.Hold = false;
        for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
        for (int i = 0; i < 60; i++) Step();
        angler.Reel = true;
        for (int i = 0; i < 1800 && Vector3.Distance(cam.transform.position, angler.Sim.FloatPosition) > 8.5f; i++) Step();
        var trout = Species.Of("무지개송어");
        Call(angler, "Be", trout, 0.6f);
        typeof(Angler).GetField("comer", Inside).SetValue(angler, trout); typeof(Angler).GetField("might", Inside).SetValue(angler, trout.might + trout.pull * 0.3f);
        var lureAt = angler.Sim.FloatPosition;
        UnityEngine.Random.InitState(3);
        Call(angler, "Begin", lureAt + Vector3.left * 1.2f + Vector3.down * 0.5f, lureAt, true);
        typeof(Angler).GetField("soft", Inside).SetValue(angler, false);
        var beam = Of<RodBeam>(angler, "beam");
        float Bend() { var p = beam.Points; int n = RodBeam.Nodes; return Vector3.Angle(p[n - 8] - p[1], p[n - 1] - p[n - 8]); }
        var log = new System.Text.StringBuilder();
        float taken = -1, clock = 0; int shots = 0; Vector3 tipWas = default;
        for (int i = 0; i < 1200 && (taken < 0 || clock < taken + 1.2f); i++)
        {
            Step(); clock += 1 / 60f;
            if (taken < 0 && angler.Pursuit?.State == ChaseState.Taken) { taken = clock; tipWas = cam.transform.InverseTransformPoint(beam.Tip); log.Append($"\n  taken at {clock:0.00} s, winding {angler.Reel}"); }
            if (taken >= 0 && i % 3 == 0) { var moved = (cam.transform.InverseTransformPoint(beam.Tip) - tipWas) * 100; log.Append($" {clock - taken:0.00}:{Bend():0} deg, tip {moved.x:0} right {moved.y:0} up cm;"); }
            if (taken >= 0 && (shots == 0 || shots == 1 && clock - taken >= 0.1f || shots == 2 && clock - taken >= 0.3f)) { shots++; cam.fieldOfView = 65; EyeShot($"take-{clock - taken:0.0}s"); }
        }
        angler.Reel = false;
        Debug.Log($"RODS lure take: {(taken < 0 ? "no take" : "")} deg of the tip against the butt after the take:{log}");
    });

    /// Numbers only: the fly line's widths in a back cast, keys and points.
    public static void RodFlyWidths() => Run("rods-flywidths", 12, () =>
    {
        var shore = Shore();
        Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
        angler.TakeUp(Tackle.Fly, true);
        for (int i = 0; i < 150; i++) Step();
        var fl = Of<FlyLine>(angler, "cast");
        for (int stroke = 0; stroke < 3; stroke++) { angler.Hold = stroke % 2 == 0; float t = 0; for (; t < 0.45f || t < 1.7f && fl.Straight < 0.8f; t += 1 / 60f) Step(); }
        cam.targetTexture = rt;
        for (int i = 0; i < 12; i++) Step();
        var line = Of<LineRenderer>(angler, "line");
        var pts = new Vector3[line.positionCount]; line.GetPositions(pts);
        float gaps = 0, most = 0; for (int i = 1; i < pts.Length; i++) { float g = Vector3.Distance(pts[i - 1], pts[i]); gaps += g; most = Mathf.Max(most, g); }
        Debug.Log($"RODS fly widths: {line.positionCount} points, {gaps:0.0} m, longest piece {most:0.00} m, multiplier {line.widthMultiplier:0.00}, keys " + string.Join(" ", line.widthCurve.keys.Select(k => $"{k.time:0.00}:{k.value * 1000:0.0}")) + $", a pixel at 1 m {Angler.Pixel(cam) * 1000:0.00} mm");
        angler.Hold = false;
        cam.targetTexture = null;
        Debug.Log("RODS MEASURED");
    });

    /// One whole false cast and the laying down, every 0.1 s, eye and side, 24 cells: the line lying out, picked up into the back cast at 0.3 s,
    /// forward 0.1 s after it lies straight behind, a second back cast, forward again and laid down.
    /// The fly cast out and lying, the eye on the fly, the rod at rest: what the three fly strips begin from.
    static (FlyLine line, Vector3 sideAt, Vector3 lookAt) FlyLaid()
    {
        var shore = Shore();
        Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
        angler.TakeUp(Tackle.Fly, true);
        for (int i = 0; i < 150; i++) Step();
        var line = Of<FlyLine>(angler, "cast");
        for (int stroke = 0; stroke < 4; stroke++) { angler.Hold = stroke % 2 == 0; float t = 0; for (; t < 0.45f || t < 1.7f && line.Straight < 0.8f; t += 1 / 60f) Step(); }
        angler.Hold = false;
        for (int i = 0; i < 90; i++) Step();
        cam.transform.rotation = Quaternion.LookRotation(line.Fly - cam.transform.position); // looking at the fly
        for (int i = 0; i < 150; i++) Step();
        var (sideAt, lookAt) = SideOf(0.2f);
        var out_ = sideAt - lookAt; out_.y = 0;
        return (line, sideAt + out_.normalized * 6 + Vector3.up * 1.2f, lookAt + Vector3.up * 1.6f);
    }

    /// One picture from the eye at 2560x1440, the light bounced onto hands and sleeves new as the game makes it every 0.25 s (hands: without it
    /// the sleeve's underside lay black).
    static void EyeShot(string file)
    {
        const int w = 2560, h = 1440;
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var was = cam.targetTexture;
        cam.targetTexture = small;
        // One frame at this size and lens before it is drawn: lines are as wide as Angler.Pixel reckons for the picture they are drawn into, and
        // reckoned for the 640 x 360 cells of the fight sheets the line came out four times as thick here as the game draws it (lip-float-hand).
        Step();
        BodyCheck.Render(cam, 4);
        player.GetComponent<Bounce>().Refresh();
        BodyCheck.Render(cam, 8);
        var sheet = new Texture2D(w, h, TextureFormat.RGB24, false);
        RenderTexture.active = small;
        sheet.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes($"{folder}/{file}.jpg", sheet.EncodeToJPG(92));
        cam.targetTexture = was;
        Object.DestroyImmediate(sheet); small.Release(); Object.DestroyImmediate(small);
    }

    /// The take and the strike at full size from the eye: just before the take, the rod coming up 0.2 s after the strike, the trout on 1.2 s after.
    public static void RodFlyTakeFull() => Run("rods-flytakefull", 12, () =>
    {
        var (line, _, _) = FlyLaid();
        var trout = Species.Of("무지개송어");
        Call(angler, "Be", trout, 1.2f);
        typeof(Angler).GetField("comer", Inside).SetValue(angler, trout); typeof(Angler).GetField("might", Inside).SetValue(angler, trout.might + trout.pull * 1.2f);
        var from = line.Fly + Quaternion.Euler(0, 40, 0) * (line.Fly - cam.transform.position).normalized * 1.6f;
        from.y = Of<float>(angler, "waterAt") - 0.8f;
        UnityEngine.Random.InitState(3);
        Call(angler, "Begin", from, line.Fly, true);
        cam.targetTexture = new RenderTexture(2560, 1440, 24); cam.fieldOfView = 60; // stepped for the size it is drawn at (Angler.Pixel)
        for (int i = 0; i < 84; i++) Step();
        float had = -1, t = 0;
        bool rest = false, rising = false;
        for (int i = 0; i < 60 * 6; i++)
        {
            t += 1 / 60f;
            if (had < 0 && angler.Pursuit?.State == ChaseState.Taken) had = t;
            angler.Hold = had >= 0 && t > had + 0.25f && t < had + 0.45f;
            angler.Reel = had >= 0 && t > had + 0.6f && angler.Sim.Tension < 6;
            Step();
            if (had >= 0 && Mathf.Repeat(t, 0.1f) < 1 / 60f)
            {
                // How bent: the tip's last stretch against the butt, and against the line's way out of it.
                var made = (RodModel)typeof(Angler).GetProperty("Made", Inside).GetValue(angler);
                var end = made.guides[^1].position - made.guides[^2].position;
                Debug.Log($"RODS fly take {t - had:0.0} s after: {angler.Sim.Fish}, {angler.Sim.Tension:0.0} N, running {Of<float>(angler, "running"):0.00} m/s, lowered for a run {Of<float>(angler, "lowered2"):0.00}, the tip {Vector3.Angle(angler.Rod.forward, end):0} deg off the butt, the line {Vector3.Angle(end, angler.Sim.Line[1] - angler.Sim.Line[0]):0} deg off the tip, reel {angler.Reel}");
            }
            if (!rest && t > 0.45f) { rest = true; EyeShot("take-1-rest"); }
            if (!rising && had >= 0 && t > had + 0.45f) { rising = true; EyeShot("take-2-strike"); }
            if (had >= 0 && t > had + 1.45f) { EyeShot("take-3-on"); break; }
        }
        angler.Hold = angler.Reel = false;
        Debug.Log($"RODS fly take full: taken at {had:0.00} s, {angler.Sim.Fish}, tension {angler.Sim.Tension:0.0} N");
    });

    /// The whole fight from the eye, from the bite to the net, a cell every 0.25 s, sheets of 24: the float, the spinning and the fly rod each
    /// with a 1.2 kg rainbow trout, played as one who knows how (winding while it eases, letting it run on the drag), the net put in when it is
    /// offered. The fly's trout rises and takes and is struck; on the others it is hooked under the float or at the lure (a bite waits for its time).
    public static void RodFightsNoon() => Fights("1200", 12, Tackle.Float, Tackle.Lure, Tackle.Fly);
    public static void RodFightsDusk() => Fights("1930", 19.5, Tackle.Float, Tackle.Lure, Tackle.Fly);
    public static void RodFightFlyNoon() => Fights("1200", 12, Tackle.Fly);
    public static void RodFightFloatNoon() => Fights("1200", 12, Tackle.Float);
    public static void RodFightLureDusk() => Fights("1930", 19.5, Tackle.Lure);
    /// The same three fights without pictures, for the share of moments from the strike to the net with the rod's tip inside a 16:9 view at the
    /// narrowest, the usual and the widest field of view of the settings (50, 65, 85).
    public static void RodFightShares() { sharesOnly = true; Fights("shares", 12, Tackle.Float, Tackle.Lure, Tackle.Fly); }
    static bool sharesOnly;
    /// The fly line between ring, finger, left hand and reel: its sharpest turn and where, and how far the left hand has it (Thread).
    static string LooseBend()
    {
        var pts = new System.Collections.Generic.List<Vector3>();
        foreach (var f in new[] { "loose", "looseOn" })
        {
            var r = (LineRenderer)typeof(Angler).GetField(f, Inside).GetValue(angler);
            if (!r || !r.enabled) continue;
            for (int i = 0; i < r.positionCount; i++) pts.Add(r.GetPosition(i));
        }
        float most = 0; int at = -1;
        for (int i = 1; i + 1 < pts.Count; i++)
        {
            Vector3 a = pts[i] - pts[i - 1], b = pts[i + 1] - pts[i];
            if (a.sqrMagnitude < 1e-8f || b.sqrMagnitude < 1e-8f) continue;
            float bend = Vector3.Angle(a, b);
            if (bend > most) (most, at) = (bend, i);
        }
        return $", loose line: sharpest {most:0} deg at point {at} of {pts.Count}, the hand has it {Of<float>(angler, "heldLine"):0.00}, gripping {Of<float>(angler, "gripping"):0.00}";
    }
    /// Where the spoon and the float rod's hook sit on the fish: the same fights at noon, a picture from the eye when the tired trout is at the surface within
    /// 3.5 m (the eye turned to it), and one 1.5 s after it is in the hand. Four pictures.
    public static void RodLip() { sharesOnly = lipShots = true; Fights("lip", 12, Tackle.Lure, Tackle.Float); }
    public static void RodLipLure() { sharesOnly = lipShots = true; Fights("lip", 12, Tackle.Lure); }
    /// The float rod's: also swung in on the line to the hand ("wing"), the tip over the mouth and the float on the line between.
    public static void RodLipFloat() { sharesOnly = lipShots = swungIn = true; Fights("lip", 12, Tackle.Float); }
    /// Only the strip of the fish hanging on the float rod's line.
    public static void RodHangFloat() { sharesOnly = lipShots = swungIn = hangStrip = true; Fights("lip", 12, Tackle.Float); }
    static bool hangStrip;
    static bool swungIn; // a small trout, 0.35 kg, swung in on the line to the hand, no net
    static bool lipShots;
    static void Fights(string name, double hour, params Tackle[] ways) => Run("rods-fights", hour, () =>
    {
        const int w = 640, h = 360, per = 24;
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var sheet = new Texture2D(w * 4, h * (per / 4), TextureFormat.RGB24, false);
        var black = new Color32[w * 4 * h * (per / 4)];
        var shore = Shore();
        var trout = Species.Of("무지개송어");
        var shot = new System.Collections.Generic.HashSet<string>();
        foreach (var way in ways)
        {
            UnityEngine.Random.InitState(7);
            cam.targetTexture = small; cam.fieldOfView = 60; // stepped for the size it is drawn at (Angler.Pixel)
            if (way == Tackle.Fly)
            {
                var (fly, _, _) = FlyLaid();
                Call(angler, "Be", trout, 1.2f);
                typeof(Angler).GetField("comer", Inside).SetValue(angler, trout); typeof(Angler).GetField("might", Inside).SetValue(angler, trout.might + trout.pull * 1.2f);
                var from = fly.Fly + Quaternion.Euler(0, 40, 0) * (fly.Fly - cam.transform.position).normalized * 1.6f;
                from.y = Of<float>(angler, "waterAt") - 0.8f;
                UnityEngine.Random.InitState(3);
                Call(angler, "Begin", from, fly.Fly, true);
                for (int i = 0; i < 84; i++) Step();
            }
            else
            {
                Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
                angler.TakeUp(way, true);
                for (int i = 0; i < 150; i++) Step();
                angler.Hold = true;
                for (float u = 0; u < 0.6f; u += 1 / 60f) Step();
                angler.Hold = false;
                for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
                for (int i = 0; i < 120; i++) Step();
            }
            float t = 0, had = -1, hard = 0, soft = 9, landed = -1;
            int cell = 0, page = 0, counted = 0;
            var inside = new int[3];
            float[] views = { 50, 65, 85 };
            var log = new System.Text.StringBuilder();
            sheet.SetPixels32(black);
            while (true)
            {
                for (int i = 0; i < 15; i++)
                {
                    t += 1 / 60f;
                    if (way == Tackle.Fly)
                    {
                        if (had < 0 && angler.Pursuit?.State == ChaseState.Taken) had = t;
                        angler.Hold = had >= 0 && t > had + 0.25f && t < had + 0.45f;
                    }
                    else if (had < 0 && t >= 1) { had = t; Hooked("무지개송어", swungIn ? 0.4f : 1.2f, angler.Sim.FloatPosition + Vector3.down * 0.8f); }
                    if (angler.Sim.Fish == FishState.Hooked && t > had + 0.6f)
                    {
                        (hard, soft) = angler.Sim.Tension > 7.8f ? (hard + 1 / 60f, 0f) : (0f, soft + 1 / 60f);
                        angler.Reel = hard < 0.7f && soft > 0.7f;
                        var off = angler.Sim.FishPosition - player.transform.position; off.y = 0;
                        if (angler.Sim.Stamina < 0.4f && off.magnitude < 10 && !swungIn) typeof(Angler).GetField("netDown", Inside).SetValue(angler, true); // F, as the hint offers it
                    }
                    else if (angler.Sim.Fish != FishState.Hooked) angler.Reel = false;
                    Step();
                    if (landed < 0 && angler.Sim.Fish == FishState.Landed) landed = t;
                }
                if (lipShots)
                {
                    var body = ((Component)typeof(Angler).GetField("fish", Inside).GetValue(angler)).transform;
                    var to = body.position - cam.transform.position;
                    bool up = angler.Sim.FishPosition.y > Of<float>(angler, "waterAt") - 0.35f;
                    string shoot = angler.Sim.Fish == FishState.Hooked && new Vector2(to.x, to.z).magnitude < 3.5f && up && !shot.Contains(way + "s") ? "surface"
                        : landed >= 0 && !angler.InHand && Of<float>(angler, "hanging") > 0.9f && Of<float>(angler, "lift") >= 0.55f && !shot.Contains(way + "w") ? "wing"
                        : landed >= 0 && t > landed + 2.5f && !shot.Contains(way + "h") ? "hand" : null;
                    if (shoot != null && hangStrip && shoot != "wing") { shot.Add(way + shoot[0].ToString()); shoot = null; }
                    if (shoot == "wing" && hangStrip)
                    {
                        // Swung in on the line: 15 pictures 0.1 s apart from the eye, how the rod bows and nods under the hanging fish.
                        shot.Add(way + "w");
                        // At the fish and a little down: looked at from under, the noon sun stood in the picture and burnt it white.
                        Stand(player.transform.position, body.position + Vector3.down * 0.15f);
                        // In the sheets' own cells, whose light has settled: a new picture of its own came out white for the first seconds.
                        var hangCell = cam.targetTexture;
                        int sw = hangCell.width, shh = hangCell.height;
                        var strip = new Texture2D(sw * 4, shh * 2, TextureFormat.RGB24, false);

                        // The light settled first, as EyeShot does it: drawn at once, the cells came out white.
                        BodyCheck.Render(cam, 4);
                        player.GetComponent<Bounce>().Refresh();
                        BodyCheck.Render(cam, 8);
                        var model = (RodModel)typeof(Angler).GetProperty("Made", Inside).GetValue(angler);
                        var bends = new System.Text.StringBuilder();
                        for (int k = 0; k < 8; k++)
                        {
                            for (int i = 0; i < 6; i++) { t += 1 / 60f; Step(); }
                            // From the eye: from the side the first-person arms hang in the air and the fish is not drawn for another camera.
                            BodyCheck.Render(cam, 8);
                            RenderTexture.active = hangCell;
                            strip.ReadPixels(new Rect(0, 0, sw, shh), (k % 4) * sw, (1 - k / 4) * shh);
                            RenderTexture.active = null;
                            var last = model.guides[^1].position - model.guides[^2].position;
                            bends.Append($" {Vector3.Angle(angler.Rod.forward, last):0}{(angler.InHand ? "h" : "")}/{(float)typeof(Angler).GetProperty("Slackened", Inside).GetValue(angler):0.0}");
                        }
                        System.IO.File.WriteAllBytes($"{folder}/hang-{way.ToString().ToLower()}.jpg", strip.EncodeToJPG(88));
                        cam.fieldOfView = 60;
                        Debug.Log($"RODS hang {way}: the tip's last piece off the butt's line, every 0.1 s (deg, h once in the hand, / the slack given):{bends}");
                        shoot = null;
                    }
                    if (shoot != null)
                    {
                        shot.Add(way + shoot[0].ToString());
                        // The eye turned to the fish as one looks at it, and the body after it over a third of a second, so rod and hands follow.
                        // Swung in on the line ("wing"), up between the fish and the tip, so that the whole line is seen.
                        Stand(player.transform.position, shoot == "wing" ? body.position + Vector3.up * 0.25f : body.position);
                        for (int i = 0; i < (shoot == "wing" ? 4 : 20); i++) { t += 1 / 60f; Step(); }
                        cam.fieldOfView = 65;
                        EyeShot($"lip-{way.ToString().ToLower()}-{shoot}");
                        if (shoot == "surface")
                        {
                            // Near, too: led in head first it is a hand long in the picture and of the stones' colours, and was twice taken for a fish that is not drawn.
                            var stood = cam.transform.rotation;
                            cam.transform.LookAt(body.position); cam.fieldOfView = 14;
                            EyeShot($"lip-{way.ToString().ToLower()}-near");
                            cam.transform.rotation = stood;
                        }
                        cam.fieldOfView = 60;
                        var drawnLine = (LineRenderer)typeof(Angler).GetField("line", Inside).GetValue(angler);
                        var bends = new System.Text.StringBuilder();
                        for (int i = Mathf.Max(1, drawnLine.positionCount - 8); i < drawnLine.positionCount - 1; i++)
                        {
                            Vector3 p0 = drawnLine.GetPosition(i - 1), p1 = drawnLine.GetPosition(i), p2 = drawnLine.GetPosition(i + 1);
                            bends.Append($" {Vector3.Angle(p1 - p0, p2 - p1):0}deg/{Vector3.Distance(p1, p2):0.00}m/{p1.y - Of<float>(angler, "waterAt"):0.00}");
                        }
                        Debug.Log($"RODS lip {way} {shoot}: the line's last joints (bend, piece, over the water):{bends}, the end {drawnLine.GetPosition(drawnLine.positionCount - 1).y - Of<float>(angler, "waterAt"):0.00} over the water, {Vector3.Distance(drawnLine.GetPosition(drawnLine.positionCount - 1), body.position):0.00} m from the fish's middle{(typeof(Angler).GetField("rigHook", Inside).GetValue(angler) is Transform hook && hook.gameObject.activeInHierarchy ? $", the float's hook {Vector3.Distance(hook.position, Of<Vector3>(angler, "lipAt")) * 100:0} cm from the line's end on the fish" : "")}");
                        var overMouth = Of<Vector3>(angler, "tip") - Of<Vector3>(angler, "lipAt");
                        Debug.Log($"RODS lip {way} {shoot}: the tip {overMouth.y:0.00} m over the mouth and {new Vector2(overMouth.x, overMouth.z).magnitude:0.00} m aside, the line {Vector3.Angle(overMouth, Vector3.up):0} deg off upright");
                        Debug.Log($"RODS lip {way} {shoot}: the fish {(body.gameObject.activeInHierarchy ? "shown" : "hidden")} {Vector3.Distance(body.position, cam.transform.position):0.0} m from the eye, {Vector3.Distance(body.position, angler.Sim.FishPosition):0.00} m from the sim's, {body.position.y - Of<float>(angler, "waterAt"):0.00} m over the water");
                    }
                }
                var made = (RodModel)typeof(Angler).GetProperty("Made", Inside).GetValue(angler);
                // The tip inside the view, from the strike on (the fly: from the hook) to the net: at each field of view, on a 16:9 screen.
                bool seen50 = false; Vector3 at50 = default;
                if (angler.Sim.Fish == FishState.Hooked && t > had + 0.5f)
                {
                    counted++;
                    float was = cam.fieldOfView;
                    for (int v = 0; v < 3; v++)
                    {
                        cam.fieldOfView = views[v];
                        var vp = cam.WorldToViewportPoint(made.guides[^1].position);
                        if (v == 0) at50 = vp;
                        if (vp.z > 0 && vp.x is > 0 and < 1 && vp.y is > 0 and < 1) { inside[v]++; if (v == 0) seen50 = true; }
                    }
                    cam.fieldOfView = was;
                }
                if (!sharesOnly)
                {
                    BodyCheck.Render(cam, 8);
                    RenderTexture.active = small;
                    sheet.ReadPixels(new Rect(0, 0, w, h), (cell % 4) * w, (per / 4 - 1 - cell % per / 4) * h);
                    RenderTexture.active = null;
                }
                var end = made.guides[^1].position - made.guides[^2].position;
                log.Append($"\n  {cell + 1} {t:0.00} s: {angler.Sim.Fish}, {angler.Sim.Tension:0.0} N, running {Of<float>(angler, "running"):0.00} m/s, lowered {Of<float>(angler, "lowered2"):0.00}, tip {Vector3.Angle(angler.Rod.forward, end):0} deg off the butt, stamina {angler.Sim.Stamina:0.00}{(angler.Reel ? ", winding" : "")}{(seen50 ? "" : $", tip out at 50 ({at50.x:0.00}, {at50.y:0.00})")}{(Of<bool>(angler, "netDown") ? ", net" : "")}{(way == Tackle.Fly ? LooseBend() : "")}");
                cell++;
                bool done = landed >= 0 && t > landed + (lipShots ? 3.5f : 2) || had >= 0 && t > had + 1.5f && angler.Sim.Fish == FishState.None || t > 120;
                if (!sharesOnly && (cell % per == 0 || done))
                {
                    System.IO.File.WriteAllBytes($"{folder}/fight-{way.ToString().ToLower()}-{name}-{++page:00}.jpg", sheet.EncodeToJPG(88));
                    sheet.SetPixels32(black);
                }
                if (done) break;
            }
            angler.Hold = angler.Reel = false;
            Debug.Log($"RODS fight {way} {name}: bite at {had:0.00} s, landed at {landed:0.00} s, {page} sheets, {angler.Sim.Fish}, the tip in view at 50/65/85 degrees in {inside[0] * 100 / Mathf.Max(1, counted)}/{inside[1] * 100 / Mathf.Max(1, counted)}/{inside[2] * 100 / Mathf.Max(1, counted)} % of {counted} moments{log}");
        }
        cam.targetTexture = rt;
    });

    /// Resting, nothing pressed, 1.2 s.
    public static void RodFlyRest() => Run("rods-flyrest", 12, () =>
    {
        var (line, sideAt, lookAt) = FlyLaid();
        Pair("fly-rest", 0.1f, () => Step(), sideAt, lookAt, null, 12);
    });

    /// A rainbow trout rises to the resting fly and takes it; struck a quarter of a second after it has it, as one watching does.
    public static void RodFlyTake() => Run("rods-flytake", 12, () =>
    {
        var (line, sideAt, lookAt) = FlyLaid();
        var trout = Species.Of("무지개송어");
        Call(angler, "Be", trout, 1.2f);
        typeof(Angler).GetField("comer", Inside).SetValue(angler, trout); typeof(Angler).GetField("might", Inside).SetValue(angler, trout.might + trout.pull * 1.2f);
        var from = line.Fly + Quaternion.Euler(0, 40, 0) * (line.Fly - cam.transform.position).normalized * 1.6f;
        from.y = Of<float>(angler, "waterAt") - 0.8f;
        UnityEngine.Random.InitState(3);
        Call(angler, "Begin", from, line.Fly, true);
        // The rise takes some 2 s: the strip begins 0.6 s before the take, so that rest, take and strike are all in it.
        for (int i = 0; i < 84; i++) Step();
        float had = -1, struck = -1, t = 0;
        var log = new System.Text.StringBuilder();
        Pair("fly-take", 0.1f, () =>
        {
            t += 1 / 60f;
            var chase = angler.Pursuit;
            if (had < 0 && chase?.State == ChaseState.Taken) had = t;
            angler.Hold = had >= 0 && t > had + 0.25f && t < had + 0.45f;
            if (angler.Hold && struck < 0) struck = t;
            Step();
            if (Mathf.Repeat(t, 0.1f) < 1 / 60f) log.Append($"\n  {t:0.0} s: {chase?.State.ToString() ?? "no chase"}, fish {angler.Sim.Fish}, lowered {angler.FlyRest:0.00}");
        }, sideAt, lookAt, null, 24);
        angler.Hold = false;
        Debug.Log($"RODS fly take: taken at {had:0.00} s, struck at {struck:0.00} s, {angler.Sim.Fish}{log}");
    });

    /// The back cast and the forward cast from the eye at noon, the eye aimed straight out and 20 degrees to either side: six pictures of each,
    /// 0.1 s apart, from 0.6 s into the stroke, where the loop unrolls. Two sheets a run. Turned, the eye turns after a false cast straight out,
    /// so the line lies off the new aim: where the loop crossed the tip worst.
    public static void RodFlyAimAhead() => FlyAim(0);
    public static void RodFlyAimLeft() => FlyAim(-20);
    public static void RodFlyAimRight() => FlyAim(20);
    static void FlyAim(float turn) => Run("rods-flyaim", 12, () =>
    {
        var shore = Shore();
        var way = Quaternion.Euler(0, turn, 0) * Vector3.left;
        Stand(shore + new Vector3(1.5f, 0, 0), shore + Vector3.left * 12 + Vector3.up * 0.6f);
        angler.TakeUp(Tackle.Fly, true);
        const int w = 640, h = 360;
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = small; cam.fieldOfView = 60; // stepped for the size it is drawn at (Angler.Pixel)
        for (int i = 0; i < 150; i++) Step();
        var line = Of<FlyLine>(angler, "cast");
        var sheet = new Texture2D(w * 3, h * 2, TextureFormat.RGB24, false);
        var aside = new Texture2D(w * 3, h * 2, TextureFormat.RGB24, false);
        // A camera of its own, on the water's side and a little high: the eye's camera carries the arms with it, and on the bank a pine stood in front.
        var by = new GameObject("side eye", typeof(Camera), typeof(UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData)).GetComponent<Camera>();
        by.CopyFrom(cam);
        by.targetTexture = small;
        // The forward cast also from the side, square to the cast 8 m off: what shape the loop has, apart from how the eye sees it.
        void Six(string name, bool side = false)
        {
            for (int k = 0; k < 6; k++)
            {
                if (k > 0) for (int i = 0; i < 6; i++) Step();
                // How far the line in the air lies off the plane the rod is swung in (its normal is the rod's right), the leg nearest the tip
                // apart from the rest: what the eye sees cross the tip.
                var rod = angler.Rod; float off = 0, near = 0;
                for (int i = 0; i < line.Count; i++)
                {
                    var q = line.Points[i] - rod.position;
                    if (line.Points[i].y < Mathf.Max(Ground(line.Points[i]), WaterLevel.Still(line.Points[i])) + 0.3f) continue; // what lies on the water or the bank is out of it
                    float d = Mathf.Abs(Vector3.Dot(q, rod.right));
                    off = Mathf.Max(off, d);
                    if (Vector3.Distance(line.Points[i], ((RodModel)typeof(Angler).GetProperty("Made", Inside).GetValue(angler)).guides[^1].position) < 3) near = Mathf.Max(near, d);
                }
                // The loop's front, the point furthest out along the cast, and how far apart its legs are a metre and two metres behind it.
                int front = 0;
                for (int i = 1; i < line.Count; i++) if (Vector3.Dot(line.Points[i] - line.Points[front], way) > 0) front = i;
                string legs = front >= 8 && front + 8 < line.Count ? $", the front {Vector3.Dot(line.Points[front] - player.transform.position, way):0.0} m out, its legs {Vector3.Distance(line.Points[front - 4], line.Points[front + 4]):0.00} and {Vector3.Distance(line.Points[front - 8], line.Points[front + 8]):0.00} m apart 1 and 2 m behind it" : "";
                // The drawn line's tightest turn in space: the angle between two drawn pieces over their length, as a radius.
                var shown = (LineRenderer)typeof(Angler).GetField("line", Inside).GetValue(angler);
                float tightest = 99, sharpest = 0; int tightAt = -1;
                for (int i = 1; i + 1 < shown.positionCount; i++)
                {
                    Vector3 a = shown.GetPosition(i) - shown.GetPosition(i - 1), b = shown.GetPosition(i + 1) - shown.GetPosition(i);
                    float turnBy = Vector3.Angle(a, b) * Mathf.Deg2Rad;
                    if (turnBy < 1e-4f || a.magnitude < 1e-4f) continue;
                    float radius = 0.5f * (a.magnitude + b.magnitude) / turnBy;
                    if (radius < tightest) (tightest, tightAt, sharpest) = (radius, i, turnBy * Mathf.Rad2Deg);
                }
                legs += $", drawn tightest {tightest * 100:0} cm round ({sharpest:0} deg) at point {tightAt} of {shown.positionCount}";
                Debug.Log($"RODS fly aim {turn} {name} {k}: the line off the rod's plane by {off:0.00} m at most, {near:0.00} m within 3 m of the tip{legs}");
                BodyCheck.Render(cam, 8);
                RenderTexture.active = small;
                sheet.ReadPixels(new Rect(0, 0, w, h), (k % 3) * w, (1 - k / 3) * h);
                RenderTexture.active = null;
                if (side)
                {
                    var look = player.transform.position + way * 5 + Vector3.up * 2.2f;
                    var across = Vector3.Cross(way, Vector3.up);
                    by.transform.SetPositionAndRotation(look + across * 8 + Vector3.up * 0.3f, Quaternion.LookRotation(-across));
                    BodyCheck.Render(by, 8);
                    RenderTexture.active = small;
                    aside.ReadPixels(new Rect(0, 0, w, h), (k % 3) * w, (1 - k / 3) * h);
                    RenderTexture.active = null;
                }
            }
            System.IO.File.WriteAllBytes($"{folder}/{name}.jpg", sheet.EncodeToJPG(88));
            if (side) System.IO.File.WriteAllBytes($"{folder}/{name}-side.jpg", aside.EncodeToJPG(88));
        }
        // A false cast first, as Newcomer does, then the back cast and the forward cast that are shown.
        for (int stroke = 0; stroke < 2; stroke++) { angler.Hold = stroke == 0; float t = 0; for (; t < 0.45f || t < 1.7f && line.Straight < 0.8f; t += 1 / 60f) Step(); }
        var stands = player.transform.position;
        Stand(stands, stands + way * 12 + Vector3.up * 1.2f);
        angler.Hold = true;
        for (int i = 0; i < 36; i++) Step();
        Six($"back-{turn:0}");
        for (float t = 0; t < 1.7f && !line.Ripe; t += 1 / 60f) Step();
        angler.Hold = false;
        for (int i = 0; i < 36; i++) Step();
        Six($"forward-{turn:0}", true);
        for (int i = 0; i < 300 && !line.Wet; i++) Step();
        var p = line.Fly - player.transform.position;
        Debug.Log($"RODS fly aim {turn}: the fly {new Vector2(p.x, p.z).magnitude:0.0} m out, {Vector3.SignedAngle(way, new Vector3(p.x, 0, p.z), Vector3.up):0.0} deg off the aim");
        cam.targetTexture = rt;
    });

    /// The forward cast seen from behind as it flies out: from the release, 1.2 s.
    public static void RodFlyForward() => Run("rods-flyforward", 18.5, () =>
    {
        var (line, sideAt, lookAt) = FlyLaid();
        angler.Hold = true;
        float held = 0, after = 0;
        for (; after < 0.45f || angler.Lifting is > 0 and < 1 || after < 1.7f && !line.Ripe; held += 1 / 60f) { Step(); after = angler.Lifting is > 0 and < 1 ? 0 : after + 1 / 60f; }
        angler.Hold = false;
        Pair("fly-forward", 0.1f, () => Step(), sideAt, lookAt, null, 12);
    });

    /// From rest: the lift, the back cast, the wait and the forward cast, 2.4 s.
    public static void RodFlyStrip() => Run("rods-flystrip", 12, () =>
    {
        var (line, sideAt, lookAt) = FlyLaid();
        int frame = 0, strokes = 0; float held = 0, ripe = -1;
        var log = new System.Text.StringBuilder();
        Pair("fly-strip", 0.1f, () =>
        {
            frame++;
            if (frame == 6) { angler.Hold = true; held = 0; ripe = -1; strokes = 1; }
            else if (strokes > 0 && strokes < 4)
            {
                held += 1 / 60f;
                if (angler.Hold && line.Ripe && ripe < 0) ripe = held;
                if (angler.Hold && (ripe >= 0 && held > ripe + 0.1f || held > 2.5f) || !angler.Hold && held > 1.0f) { held = 0; ripe = -1; angler.Hold = !angler.Hold; strokes++; }
            }
            else if (strokes >= 4) angler.Hold = false;
            Step();
            if (frame % 6 == 0) log.Append($"\n  {frame / 60f:0.0} s: {(angler.Hold ? "back" : "forward")}, stroke {strokes}, straight {line.Straight:0.00}, reach {line.Reach:0.00}, wet {line.Wet}");
        }, sideAt, lookAt, null, 24);
        angler.Hold = false;
        Debug.Log($"RODS fly strip:{log}");
    });

    /// The float and the spinning rod held while their rig lies out, from the eye, noon and 19:30: can the blank be followed to its tip.
    public static void RodsRestNoon() => RodsRest("1200", 12);
    public static void RodsRestDusk() => RodsRest("1930", 19.5);
    public static void RodsRestNight() => RodsRest("2200", 22);
    /// By night with the camp's lantern set down lit a step to the left, as one fishing by it does.
    public static void RodsRestLantern() { lanternBeside = true; RodsRest("2200-lantern", 22); }
    static bool lanternBeside;
    static void RodsRest(string name, double hour) => Run("rods-rest", hour, () =>
    {
        const int w = 2560, h = 1440;
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var sheet = new Texture2D(w, h, TextureFormat.RGB24, false);
        foreach (var way in new[] { Tackle.Float, Tackle.Lure })
        {
            var shore = Shore();
            Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
            angler.TakeUp(way, true);
            if (lanternBeside && Object.FindAnyObjectByType<Lantern>() is { } lamp)
            {
                var at = player.transform.position + player.transform.rotation * new Vector3(-0.9f, 0, 0.6f);
                at.y = Terrain.activeTerrain.SampleHeight(at) + Terrain.activeTerrain.transform.position.y;
                lamp.lantern.SetPositionAndRotation(at, Quaternion.identity);
                typeof(Lantern).GetMethod("Light", Inside).Invoke(lamp, new object[] { true });
            }
            cam.targetTexture = small; cam.fieldOfView = 65;
            for (int i = 0; i < 150; i++) Step();
            angler.Hold = true;
            for (float t = 0; t < 0.5f; t += 1 / 60f) Step();
            angler.Hold = false;
            for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
            for (int i = 0; i < 240; i++) Step();
            BodyCheck.Render(cam, 8);
            RenderTexture.active = small;
            sheet.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = null;
            System.IO.File.WriteAllBytes($"{folder}/rest-{way.ToString().ToLower()}-{name}.jpg", sheet.EncodeToJPG(92));
        }
        cam.targetTexture = rt;
    });

    /// The float rod laid on its rest after the cast, as one fishing on the ground does, a second and three seconds after the hand lets go: looking
    /// out over the water, and down to the rod. Noon and night.
    public static void RodLaidNoon() => RodLaid("1200", 12, false);
    public static void RodLaidNight() => RodLaid("2230", 22.5, false);
    /// The same with the lead on the bottom: the rod in its forked stick with the glowing bead on its tip.
    public static void RodLedgerNoon() => RodLaid("ledger-1200", 12, true);
    public static void RodLedgerNight() => RodLaid("ledger-2230", 22.5, true);
    static void RodLaid(string name, double hour, bool ledger) => Run("rods-laid", hour, () =>
    {
        var shore = Shore();
        Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
        angler.TakeUp(Tackle.Float, true);
        if (ledger) { typeof(Angler).GetProperty("Ledger").SetValue(angler, true); Call(angler, "NewRig"); }
        cam.targetTexture = new RenderTexture(2560, 1440, 24); cam.fieldOfView = 65; // stepped for the size it is drawn at (Angler.Pixel)
        for (int i = 0; i < 150; i++) Step();
        angler.Hold = true;
        for (float u = 0; u < 0.5f; u += 1 / 60f) Step();
        angler.Hold = false;
        for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
        for (int i = 0; i < 120; i++) Step();
        Call(angler, "Lay");
        for (int i = 0; i < 60 * 3; i++) Step();
        EyeShot($"laid-{name}-out");
        var tip = angler.Rod.TransformPoint(0, 0, 2.6f);
        cam.transform.rotation = Quaternion.LookRotation(tip - cam.transform.position);
        for (int i = 0; i < 30; i++) Step();
        EyeShot($"laid-{name}-down");
        Debug.Log($"RODS laid {name}: laid {angler.Laid}, the tip {cam.WorldToViewportPoint(tip)} in view");
    });

    /// A rig thrown onto the bank instead of the water, lure and float: it is wound in to the tip, and thrown again. Before, winding stopped as
    /// soon as it was drawn off the ground into the air (the brook's stone, WalkCheck.FirstFly).
    public static void RodOnLand() => Run("rods-onland", 12, () =>
    {
        var shore = Shore();
        int wrong = 0;
        void Must(bool so, string what) { if (!so) wrong++; Debug.Log($"RODS on land {(so ? "ok   " : "WRONG")} {what}"); }
        foreach (var way in new[] { Tackle.Lure, Tackle.Float })
        {
            Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(14, 1.6f, 0)); // the back to the water
            angler.TakeUp(way, true);
            for (int i = 0; i < 150; i++) Step();
            angler.Hold = true;
            for (float u = 0; u < 0.5f; u += 1 / 60f) Step();
            angler.Hold = false;
            for (int i = 0; i < 180; i++) Step();
            // The float has no ground of its own in the sim: it sinks through the bank to the water's level and counts as down there (drawn on the bank).
            Must(Of<bool>(angler, "thrown") && (Of<bool>(angler, "splashed") || Of<bool>(angler, "cameDown")), $"{way}: came down on the bank, {angler.Sim.LineLength:0.0} m out, {(Of<bool>(angler, "cameDown") ? "on the ground" : "in the sim's water under it")}");
            angler.Reel = true;
            float t = 0;
            for (; t < 40 && Of<bool>(angler, "thrown"); t += 1 / 60f) Step();
            angler.Reel = false;
            Must(!Of<bool>(angler, "thrown"), $"{way}: wound in to {angler.Sim.LineLength:0.00} m in {t:0.0} s, ready to throw");
            for (int i = 0; i < 30; i++) Step();
            angler.Hold = true;
            for (float u = 0; u < 0.5f; u += 1 / 60f) Step();
            angler.Hold = false;
            for (int i = 0; i < 30; i++) Step();
            Must(Of<bool>(angler, "thrown"), $"{way}: thrown again");
        }
        Debug.Log($"RODS on land: {wrong} wrong");
    });

    /// The fly line lying on the water from the eye, noon and 19:30, at half the screen's size.
    public static void RodFlyWaterNoon() => FlyWater("1200", 12);
    public static void RodFlyWaterDusk() => FlyWater("1930", 19.5);
    static void FlyWater(string name, double hour) => Run("rods-flywater", hour, () =>
    {
        var shore = Shore();
        Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
        angler.TakeUp(Tackle.Fly, true);
        for (int i = 0; i < 150; i++) Step();
        var line = Of<FlyLine>(angler, "cast");
        const int w = 2560, h = 1440;
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = small; cam.fieldOfView = 65;
        for (int stroke = 0; stroke < 4; stroke++) { angler.Hold = stroke % 2 == 0; float t = 0; for (; t < 0.45f || t < 1.7f && line.Straight < 0.8f; t += 1 / 60f) Step(); }
        angler.Hold = false;
        var log = new System.Text.StringBuilder();
        var flyAt = line.Fly;
        for (int i = 0; i < 240; i++)
        {
            Step();
            if (i == 150) cam.transform.rotation = Quaternion.LookRotation(line.Fly - cam.transform.position); // looking at the fly, as one fishing does; early enough for arm, rod and line to follow (turned on the last step they were left behind in pieces)
            if (i % 30 == 29) log.Append($"\n  {(i + 1) / 60f:0.0} s: tip {Of<Vector3>(angler, "tip").y - Of<float>(angler, "waterAt"):0.00} m over the water, line {line.Length:0.00} m for {Vector3.Distance(Of<Vector3>(angler, "tip"), line.Fly):0.00} m to the fly, pulls {angler.Strips}, the fly moved {Vector3.Distance(flyAt, line.Fly):0.00} m");
        }
        BodyCheck.Render(cam, 8);
        var sheet = new Texture2D(w, h, TextureFormat.RGB24, false);
        RenderTexture.active = small;
        sheet.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes($"{folder}/fly-water-{name}.jpg", sheet.EncodeToJPG(92));
        // The pieces nearest the tip, where the line fell apart in the picture: over the water, over the ground, where in the picture.
        log.Append("\n  from the tip:");
        for (int k = line.Count - 1; k >= Mathf.Max(0, line.Count - 14); k--)
        {
            var sp = cam.WorldToScreenPoint(line.Points[k]);
            var ask = new UnityEngine.Rendering.HighDefinition.WaterSearchParameters { startPositionWS = line.Points[k], targetPositionWS = line.Points[k], error = 0.005f, maxIterations = 8 };
            float wave = angler.water.ProjectPointOnWaterSurface(ask, out var got) ? got.projectedPositionWS.y - line.Water[k] : float.NaN;
            log.Append($" [{line.Count - 1 - k}: {line.Points[k].y - line.Water[k]:0.000} over water, the wave {wave:0.000}, ground {line.Ground[k] - line.Water[k]:0.00}, at {sp.x:0},{h - sp.y:0}]");
        }
        cam.targetTexture = rt;
        Debug.Log($"RODS fly water {name}: line {line.Length:0.0} m, wet {line.Wet}, fly {Vector3.Distance(cam.transform.position, line.Fly):0.0} m off{log}");
    });

    public static void RodMeasures() => Measure(true, true, true);
    /// Only the fly casts, only the float casts.
    public static void RodFlyCasts() => Measure(false, true, false);
    /// A forward cast let go too early (0.3 s into the back stroke) and too late (1.2 s after the line lay straight behind), with some 9 m of
    /// line out after one false cast: eight pictures 0.15 s apart from the release, from the eye and from 8 m to the side on the water. Four sheets.
    public static void RodFlyHurried() => Run("rods-flyhurried", 12, () =>
    {
        var shore = Shore();
        const int w = 480, h = 270;
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var by = new GameObject("side eye", typeof(Camera), typeof(UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData)).GetComponent<Camera>();
        by.CopyFrom(cam);
        by.targetTexture = small;
        var log = new System.Text.StringBuilder();
        foreach (var (name, early) in new[] { ("early", true), ("late", false) })
        {
            UnityEngine.Random.InitState(5);
            var way = Vector3.left;
            Stand(shore + new Vector3(1.5f, 0, 0), shore + way * 12 + Vector3.up * 0.8f);
            angler.TakeUp(Tackle.Fly, true);
            cam.targetTexture = small; cam.fieldOfView = 60;
            for (int i = 0; i < 90; i++) Step();
            var line = Of<FlyLine>(angler, "cast");
            // One false cast as a caster makes it, back until straight and forward, to have line out.
            for (int stroke = 0; stroke < 2; stroke++)
            {
                angler.Hold = stroke == 0; float t = 0, from = 0;
                for (; t - from < 0.45f || angler.Lifting is > 0 and < 1 || t - from < 1.7f && line.Straight < 0.8f; t += 1 / 60f) { Step(); if (angler.Lifting is > 0 and < 1) from = t; }
            }
            // The back stroke that is shown, let go early or late.
            angler.Hold = true;
            float held = 0;
            if (early) for (; held < 0.3f; held += 1 / 60f) Step();
            else
            {
                for (; held < 1.7f && !line.Ripe; held += 1 / 60f) Step();
                for (float more = 0; more < 1.2f; more += 1 / 60f, held += 1 / 60f) Step();
            }
            var behind = line.Fly - player.transform.position;
            log.Append($"\n  {name}: let go {held:0.00} s into the back stroke, straight {line.Straight:0.00}, the fly {Vector3.Dot(behind, way):0.0} m along the cast, {behind.y:0.0} m up, line {line.Length:0.0} m");
            angler.Hold = false;
            var eyeSheet = new Texture2D(w * 4, h * 2, TextureFormat.RGB24, false);
            var sideSheet = new Texture2D(w * 4, h * 2, TextureFormat.RGB24, false);
            for (int k = 0; k < 8; k++)
            {
                if (k > 0) for (int i = 0; i < 9; i++) Step();
                BodyCheck.Render(cam, 8);
                RenderTexture.active = small;
                eyeSheet.ReadPixels(new Rect(0, 0, w, h), (k % 4) * w, (1 - k / 4) * h);
                RenderTexture.active = null;
                var look = player.transform.position + Vector3.up * 1.6f;
                var across = Vector3.Cross(way, Vector3.up);
                by.transform.SetPositionAndRotation(look + across * 9 + Vector3.up * 0.5f, Quaternion.LookRotation(-across - Vector3.up * 0.05f));
                BodyCheck.Render(by, 8);
                RenderTexture.active = small;
                sideSheet.ReadPixels(new Rect(0, 0, w, h), (k % 4) * w, (1 - k / 4) * h);
                RenderTexture.active = null;
                var f = line.Fly - player.transform.position;
                log.Append($"\n    {k * 0.15f:0.00} s: the fly {Vector3.Dot(f, way):0.0} m along the cast, {f.y:0.0} m up, straight {line.Straight:0.00}, wet {line.Wet}");
            }
            System.IO.File.WriteAllBytes($"{folder}/{name}-eye.jpg", eyeSheet.EncodeToJPG(88));
            System.IO.File.WriteAllBytes($"{folder}/{name}-side.jpg", sideSheet.EncodeToJPG(88));
            for (int i = 0; i < 400 && !line.Wet; i++) Step();
            var lands = line.Fly - player.transform.position;
            log.Append($"\n  {name}: the fly comes down {Vector3.Dot(lands, way):0.0} m along the cast, said \"{angler.Note}\"");
            angler.Hold = false;
            for (int i = 0; i < 120; i++) Step();
        }
        cam.targetTexture = rt;
        Debug.Log("RODS fly hurried" + log);
    });

    /// How far the fly comes down for a forward cast let go at each moment of the back stroke, with some 9 m out after one false cast: early
    /// (0.3 to 0.9 s into it), at the moment the line lies straight behind, and late (0.6 to 1.8 s after). No pictures.
    public static void RodFlyTimings() => Run("rods-flytimings", 12, () =>
    {
        var shore = Shore();
        var log = new System.Text.StringBuilder();
        foreach (float when in new[] { 0.3f, 0.45f, 0.6f, 0.75f, 0.9f, -0.01f, -0.6f, -1.2f, -1.8f })
        {
            UnityEngine.Random.InitState(5);
            var way = Vector3.left;
            Stand(shore + new Vector3(1.5f, 0, 0), shore + way * 12 + Vector3.up * 0.8f);
            angler.TakeUp(Tackle.Fly, true);
            for (int i = 0; i < 90; i++) Step();
            var line = Of<FlyLine>(angler, "cast");
            for (int stroke = 0; stroke < 2; stroke++)
            {
                angler.Hold = stroke == 0; float t = 0, from = 0;
                for (; t - from < 0.45f || angler.Lifting is > 0 and < 1 || t - from < 1.7f && line.Straight < 0.8f; t += 1 / 60f) { Step(); if (angler.Lifting is > 0 and < 1) from = t; }
            }
            angler.Hold = true;
            float held = 0;
            if (when > 0) for (; held < when; held += 1 / 60f) Step();
            else
            {
                for (; held < 1.7f && !line.Ripe; held += 1 / 60f) Step();
                for (float more = 0; more < -when; more += 1 / 60f, held += 1 / 60f) Step();
            }
            var at = line.Fly - player.transform.position;
            angler.Hold = false;
            float back = 0;
            string trace = "";
            for (int i = 0; i < 480 && !line.Wet; i++)
            {
                Step(); back = Mathf.Min(back, Vector3.Dot(line.Fly - player.transform.position, way));
                // Late, every 0.1 s: where the fly is along the cast and over the ground, and the line's state.
                if (when < -1 && i % 6 == 0 && i < 150)
                {
                    var pts = line.Points; int lying = 0;
                    for (int k = 0; k < line.Count; k++) if (pts[k].y < line.Ground[k] + 0.02f) lying++;
                    trace += $"\n    {i / 60f:0.0}s fly {Vector3.Dot(line.Fly - player.transform.position, way):0.0} m, {line.Fly.y - line.Ground[0]:0.00} up, {lying}/{line.Count} down, casting {line.Casting} back {line.Back} loaded {line.Loaded:0.00} heading {Of<Vector3>(line, "heading")}";
                }
            }
            log.Append(trace);
            var lands = line.Fly - player.transform.position;
            log.Append($"\n  {(when > 0 ? $"{when:0.00} s into the back stroke" : $"{-when:0.0} s after the line lay straight behind")} ({held:0.00} s): the fly {Vector3.Dot(at, way):0.0} m along the cast, comes down {Vector3.Dot(lands, way):0.0} m out, at most {-back:0.0} m behind, the line {line.Length:0.0} m, said \"{angler.Note}\"");
            angler.Hold = false;
            for (int i = 0; i < 120; i++) Step();
        }
        Debug.Log("RODS fly timings" + log);
    });

    /// The float and the lure cast with the eye level, straight out and 20 degrees to either side: where the rig touches the water for a
    /// click and for holds of 0.2 to 1.2 s, and where Angler.Lands said it would, the frame before the button was let go. No pictures.
    public static void RodCastCurve() => Run("rods-castcurve", 12, () =>
    {
        var shore = Shore();
        var log = new System.Text.StringBuilder();
        foreach (var rig in new[] { Tackle.Float, Tackle.Lure })
            foreach (float load in new[] { 0.05f, 0.3f, 0.6f, 0.9f, 1.05f, 1.15f, 1.25f, 1.35f, 1.45f, 1.5f, 1.55f, 1.6f }) // the keys of FishingSim.Loads, and between them where the curve is steep
            {
                string row = "";
                float sum = 0, along = 0, aside = 0, worst = 0;
                foreach (float turn in new[] { -20f, 0, 20 })
                {
                    UnityEngine.Random.InitState(5);
                    var way = Quaternion.Euler(0, turn, 0) * Vector3.left;
                    var at = shore + new Vector3(1.5f, 0, 0);
                    Stand(at, at + way * 12);
                    Stand(player.transform.position, player.transform.position + way * 12 + Vector3.up * (cam.transform.position.y - player.transform.position.y));
                    angler.TakeUp(rig, true);
                    for (int i = 0; i < 120; i++) Step();
                    angler.Hold = true;
                    Vector3? said = null;
                    // Held until the load is reached, whatever the time held takes to make it (Angler.load).
                    for (int i = 0; i < 600 && Of<float>(angler, "load") < load - 1e-4f; i++) { Step(); said = angler.Lands; }
                    float made = Of<float>(angler, "load");
                    angler.Hold = false;
                    for (int i = 0; i < 600 && !Of<bool>(angler, "splashed"); i++) Step();
                    var p = angler.Sim.FloatPosition - player.transform.position;
                    float far = new Vector2(p.x, p.z).magnitude;
                    sum += far;
                    if (said is { } s)
                    {
                        var off = angler.Sim.FloatPosition - s; off.y = 0;
                        float a = Vector3.Dot(off, way), b = Vector3.Dot(off, Vector3.Cross(Vector3.up, way));
                        (along, aside) = (along + a / 3, aside + b / 3);
                        if (Mathf.Abs(a) > Mathf.Abs(worst)) worst = a;
                    }
                    row += $" {far:0.0}";
                    for (int i = 0; i < 60; i++) Step();
                }
                log.Append($"\n  {rig} load {load:0.00} s: comes down{row} m (mean {sum / 3:0.0}), the ring off by {along:+0.00;-0.00} m along (worst {worst:+0.0;-0.0}), {aside:+0.00;-0.00} m aside (+ right)");
            }
        Debug.Log("RODS cast curve" + log);
    });

    /// A small trout rising to the dry fly on the brook's first pool at 9:00, from the eye with a narrow lens: twelve pictures 0.15 s apart
    /// from a second after it is sent, so that the ring, the fly going and the leader are in them. One sheet.
    public static void RodBrookTake() => BrookTake("0900", 9);
    public static void RodBrookTakeDusk() => BrookTake("1830", 18.5);
    /// The dry fly lying on the brook's first pool, from the eye: with its own lens and a narrow one, by 9:00 and 18:30. Two pictures a run.
    public static void RodBrookFly() => BrookTake("0900", 9, false);
    public static void RodBrookFlyDusk() => BrookTake("1830", 18.5, false);
    public static void RodBrookFlyNight() => BrookTake("2200", 22, false);
    static void BrookTake(string name, double hour, bool fish = true) => Run(fish ? "rods-brooktake" : "rods-brookfly", hour, () =>
    {
        angler.TakeUp(Tackle.Fly, true);
        var edge = global::Brook.Place(5, global::Brook.PoolOut + global::Brook.PoolLong + 0.3f);
        var aim = global::Brook.Place(-1, global::Brook.PoolOut + 3.5f);
        Stand(new Vector3(edge.x, 0, edge.y), new Vector3(aim.x, global::Brook.Floor + 1.2f, aim.y));
        for (int i = 0; i < 90; i++) Step();
        var line = Of<FlyLine>(angler, "cast");
        for (int stroke = 0; stroke < 2; stroke++)
        {
            angler.Hold = stroke == 0;
            for (float t = 0; t < 0.45f || angler.Lifting is > 0 and < 1 || t < 1.7f && line.Straight < 0.8f; t += 1 / 60f) Step();
        }
        angler.Hold = false;
        for (int i = 0; i < 400 && !(line.Wet && !line.Casting); i++) Step();
        for (int i = 0; i < 60; i++) Step();
        if (!fish)
        {
            Stand(player.transform.position, line.Fly);
            for (int i = 0; i < 10; i++) Step();
            foreach (var (lens, what) in new[] { (65f, "eye"), (22f, "near") })
            {
                cam.fieldOfView = lens;
                EyeShot($"fly-{name}-{what}");
            }
            Debug.Log($"RODS brook fly: the fly {Vector3.Distance(line.Fly, cam.transform.position):0.0} m from the eye");
            return;
        }
        var trout = Species.Of("무지개송어");
        Call(angler, "Be", trout, 0.3f);
        typeof(Angler).GetField("comer", Inside).SetValue(angler, trout); typeof(Angler).GetField("might", Inside).SetValue(angler, trout.might + trout.pull * 0.3f);
        var from = line.Fly + Quaternion.Euler(0, 40, 0) * (line.Fly - cam.transform.position).normalized * 1.2f;
        from.y = Of<float>(angler, "waterAt") - 0.6f;
        UnityEngine.Random.InitState(3);
        Call(angler, "Begin", from, line.Fly, true);
        Stand(player.transform.position, line.Fly);
        const int w = 640, h = 360;
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = small; cam.fieldOfView = 35;
        // The water's rings age with the wildlife, which the angler's step alone does not move.
        void Live() { Step(); life.Tick(1 / 60f); }
        for (int i = 0; i < 60; i++) Live();
        var sheet = new Texture2D(w * 4, h * 3, TextureFormat.RGB24, false);
        var log = new System.Text.StringBuilder();
        float taken = -1;
        for (int k = 0; k < 12; k++)
        {
            if (k > 0) for (int i = 0; i < 9; i++) Live();
            if (taken < 0 && angler.Pursuit?.State == ChaseState.Taken) taken = k * 0.15f;
            BodyCheck.Render(cam, 8);
            RenderTexture.active = small;
            sheet.ReadPixels(new Rect(0, 0, w, h), (k % 4) * w, (2 - k / 4) * h);
            RenderTexture.active = null;
            log.Append($" {k * 0.15f:0.00}s:{angler.Pursuit?.State}");
            // From the eye with its own lens (65 degrees) at the screen's size, 0.3 s and 0.9 s after the take: is it seen at all.
            if (taken >= 0 && (Mathf.Abs(k * 0.15f - taken - 0.3f) < 0.07f || Mathf.Abs(k * 0.15f - taken - 0.9f) < 0.07f))
            {
                cam.fieldOfView = 65;
                EyeShot($"rise-{name}-eye-{k * 0.15f - taken:0.0}s");
                cam.fieldOfView = 35;
                cam.targetTexture = small;
            }
        }
        System.IO.File.WriteAllBytes($"{folder}/rise-{name}-narrow.jpg", sheet.EncodeToJPG(88));
        cam.targetTexture = rt;
        Debug.Log($"RODS brook take: the fly {Vector3.Distance(line.Fly, cam.transform.position):0.0} m from the eye, in running water {!float.IsNaN(global::Brook.Level(line.Fly))};{log}");
    });

    /// The back cast at the brook's first pool with a short line, as a beginner makes it there: the line laid on the water, then held back
    /// for 3 s, every 0.1 s how straight it lies, how far behind the tip the fly is, how high over the ground, and when Ripe comes. No pictures.
    public static void RodBrookRipe() => Run("rods-brookripe", 9, () =>
    {
        angler.TakeUp(Tackle.Fly, true);
        var edge = global::Brook.Place(5, global::Brook.PoolOut + global::Brook.PoolLong + 0.3f);
        var aim = global::Brook.Place(-1, global::Brook.PoolOut + 3.5f);
        Stand(new Vector3(edge.x, 0, edge.y), new Vector3(aim.x, global::Brook.Floor + 1.2f, aim.y));
        for (int i = 0; i < 90; i++) Step();
        var line = Of<FlyLine>(angler, "cast");
        var log = new System.Text.StringBuilder();
        for (int round = -1; round < 2; round++)
        {
            // The very first, from the line hanging at the tip as the rod is taken up; then laid out first, back once and forward.
            if (round >= 0)
            {
                for (int stroke = 0; stroke < 2; stroke++)
                {
                    angler.Hold = stroke == 0;
                    for (float t = 0; t < 0.45f || angler.Lifting is > 0 and < 1 || t < 1.7f && line.Straight < 0.8f; t += 1 / 60f) Step();
                }
                angler.Hold = false;
                for (int i = 0; i < 400 && !(line.Wet && !line.Casting); i++) Step();
                for (int i = 0; i < 60; i++) Step();
            }
            log.Append($"\n  round {round}, line {line.Length:0.0} m {(line.Wet ? "on the water" : "hanging")}; held back:");
            angler.Hold = true;
            float ripeAt = -1;
            for (int f = 0; f < 180; f++)
            {
                Step();
                if (ripeAt < 0 && line.Ripe) ripeAt = f / 60f;
                if (f % 6 == 5)
                {
                    var tip = Of<Vector3>(angler, "tip");
                    var heading = Of<Vector3>(line, "heading");
                    float behind = Vector3.Dot(line.Fly - tip, heading != Vector3.zero ? heading : -new Vector3(line.Aim.x, 0, line.Aim.z).normalized);
                    log.Append($" {f / 60f + 1 / 60f:0.0}s:{line.Straight:0.00}/{behind / line.Length:0.00}/{line.Fly.y - Of<float>(angler, "waterAt"):0.0}{(line.Back ? "" : "f")}{(angler.Lifting is > 0 and < 1 ? "L" : "")}");
                }
            }
            log.Append($" Ripe at {ripeAt:0.00} s");
            angler.Hold = false;
            for (int i = 0; i < 120; i++) Step();
        }
        Debug.Log("RODS brook ripe (straight / fly behind the tip in lengths / fly over the water m, f forward, L lifting):" + log);
    });

    /// Where the fly comes down against where the eye aims: straight out and 20 degrees either side, with two strokes (some 8 m of line) and
    /// four (13 m), each let go when the line is straight behind and once early (a hurried stroke). No pictures.
    public static void RodFlyLandings() => Run("rods-flylandings", 12, () =>
    {
        var shore = Shore();
        var log = new System.Text.StringBuilder();
        foreach (int strokes in new[] { 2, 4 })
            foreach (bool hurried in new[] { false, true })
                foreach (float turn in new[] { -20f, 0, 20 })
                {
                    UnityEngine.Random.InitState(5);
                    var way = Quaternion.Euler(0, turn, 0) * Vector3.left;
                    Stand(shore + new Vector3(1.5f, 0, 0), shore + way * 12 + Vector3.up * 0.8f);
                    angler.TakeUp(Tackle.Fly, true);
                    for (int i = 0; i < 90; i++) Step();
                    var line = Of<FlyLine>(angler, "cast");
                    string heads = "";
                    for (int stroke = 0; stroke < strokes; stroke++)
                    {
                        angler.Hold = stroke % 2 == 0;
                        if (stroke == strokes - 1)
                        {
                            var behind = line.Fly - player.transform.position;
                            heads = $"the fly behind {Vector3.SignedAngle(-way, new Vector3(behind.x, 0, behind.z), Vector3.up):0.0} deg off straight behind, {new Vector2(behind.x, behind.z).magnitude:0.0} m";
                        }
                        float t = 0, from = 0, least = hurried && stroke == strokes - 2 ? 0.3f : 0.45f;
                        for (; t - from < least || angler.Lifting is > 0 and < 1 || !(hurried && stroke == strokes - 2) && t - from < 1.7f && line.Straight < 0.8f; t += 1 / 60f)
                        {
                            Step();
                            if (angler.Lifting is > 0 and < 1) from = t;
                        }
                        if (stroke == strokes - 1) heads += $", heading {Vector3.SignedAngle(way, Of<Vector3>(line, "heading"), Vector3.up):0.0} deg";
                    }
                    angler.Hold = false;
                    for (int i = 0; i < 360 && !line.Wet; i++) Step();
                    var p = line.Fly - player.transform.position;
                    log.Append($"\n  {strokes} strokes{(hurried ? ", hurried" : "")}, aim {turn:0}: line {line.Length:0.0} m, fly {new Vector2(p.x, p.z).magnitude:0.0} m out, {Vector3.SignedAngle(way, new Vector3(p.x, 0, p.z), Vector3.up):0.0} deg off the aim; {heads}");
                    angler.Hold = false;
                    for (int i = 0; i < 120; i++) Step();
                }
        Debug.Log("RODS fly landings" + log);
    });
    /// The same, each cast then cast again from the water (in one run with the casts they changed what came after them).
    public static void RodFlyPickups() { pickups = true; Measure(false, true, false); }
    static bool pickups;
    public static void RodFloatCasts() => Measure(true, false, false);
    public static void RodLureCasts() { lureCasts = true; Measure(true, false, false); }
    static bool lureCasts;

    static void Measure(bool floats, bool flies, bool fights) => Run("rodmeasures", 12, () =>
    {
        var shore = Shore();
        // The float cast: four holds, three ways out, how far from the feet it lands.
        var thrown = lureCasts ? Tackle.Lure : Tackle.Float;
        foreach (float hold in floats ? new[] { 0.1f, 0.4f, 0.8f, 1.3f } : new float[0])
        {
            float sum = 0; int n = 0;
            foreach (float turn in new[] { -20f, 0, 20 })
            {
                UnityEngine.Random.InitState(5);
                var way = Quaternion.Euler(0, turn, 0) * Vector3.left;
                Stand(shore + new Vector3(1.5f, 0, 0), shore + way * 12 + Vector3.up * 1.5f);
                angler.TakeUp(thrown, true);
                for (int i = 0; i < 120; i++) Step();
                angler.Hold = true;
                for (float t = 0; t < hold; t += 1 / 60f) Step();
                angler.Hold = false;
                for (int i = 0; i < 360 && !Of<bool>(angler, "splashed"); i++) Step();
                var p = angler.Sim.FloatPosition - player.transform.position;
                sum += new Vector2(p.x, p.z).magnitude; n++;
            }
            Debug.Log($"RODS {thrown} cast held {hold:0.0} s: lands {sum / n:0.00} m out");
        }
        // The fly cast as Newcomer makes it, at the camp shore three ways out: how much line, how far the fly.
        foreach (float turn in flies ? new[] { -20f, 0, 20 } : new float[0])
        {
            UnityEngine.Random.InitState(5);
            var way = Quaternion.Euler(0, turn, 0) * Vector3.left;
            Stand(shore + new Vector3(1.5f, 0, 0), shore + way * 12 + Vector3.up * 0.8f);
            angler.TakeUp(Tackle.Fly, true);
            for (int i = 0; i < 90; i++) Step();
            var line = Of<FlyLine>(angler, "cast");
            var trace = new System.Text.StringBuilder();
            int f = 0;
            for (int stroke = 0; stroke < 4; stroke++)
            {
                angler.Hold = stroke % 2 == 0; float t = 0;
                var path = new System.Collections.Generic.List<Vector3>();
                float ripe = -1;
                // Held through the lift off the water and then as before, as one does who waits for the line behind; let go in it, nothing is cast.
                float from = 0;
                for (; t - from < 0.45f || angler.Lifting is > 0 and < 1 || t - from < 1.7f && line.Straight < 0.8f; t += 1 / 60f)
                {
                    Step();
                    if (angler.Lifting is > 0 and < 1) { if (from == 0) Debug.Log($"RODS fly {turn} stroke {stroke}: lifted off the water first, the line {line.Length:0.0} m"); from = t; }
                    if (ripe < 0 && line.Ripe) { ripe = t; Debug.Log($"RODS fly {turn} stroke {stroke}: the pull behind (Ripe) after {t:0.00} s"); }
                    if (t < 0.36f) path.Add(Of<Vector3>(angler, "tip"));
                    if (t + 1 / 60f >= 0.36f && t < 0.36f && turn == 0)
                    {
                        // How level the tip runs in the stroke: the most it leaves the straight way from where it began to where it stopped.
                        var ch = path[^1] - path[0]; float off = 0;
                        foreach (var q in path) { var d = q - path[0]; off = Mathf.Max(off, (d - ch.normalized * Vector3.Dot(d, ch.normalized)).magnitude); }
                        Debug.Log($"RODS fly stroke {stroke}: the tip went {ch.magnitude:0.00} m and left the straight way by {off:0.00} m ({off / Mathf.Max(0.01f, ch.magnitude):0%})");
                    }
                    if (turn != 0 || f++ % 3 != 0) continue;
                    var eyeAt = cam.transform.InverseTransformPoint(Of<Vector3>(angler, "tip"));
                    float low = 9; for (int i = 0; i < line.Count; i++) low = Mathf.Min(low, line.Points[i].y - line.Ground[i]);
                    var plane = Vector3.Cross(angler.Rod.right, Vector3.up); plane.y = 0;
                    trace.Append($"\n  stroke {stroke} {t:0.00} s swing {line.Swing:0} straight {line.Straight:0.00} pull {line.Tension:0.0} tip from the eye {eyeAt} line {line.Length:0.0} m, lowest over the ground {low:0.00} m, aimed {Of<float>(angler, "aimed"):0.00}, the rod's plane {Vector3.SignedAngle(way, plane, Vector3.up):0.0} deg and the aim {Vector3.SignedAngle(way, line.Aim, Vector3.up):0.0} deg off the way, the fly {Vector3.SignedAngle(way, Vector3.ProjectOnPlane(line.Fly - player.transform.position, Vector3.up), Vector3.up):0} deg");
                }
            }
            if (turn == 0) Debug.Log("RODS fly trace" + trace);
            angler.Hold = false;
            for (int i = 0; i < 300 && !line.Wet; i++) Step();
            var p = line.Fly - player.transform.position;
            Debug.Log($"RODS fly cast {turn}: line {line.Length:0.0} m, fly {new Vector2(p.x, p.z).magnitude:0.0} m out, {Vector3.SignedAngle(way, new Vector3(p.x, 0, p.z), Vector3.up):0.0} deg off the aim, straight {line.Straight:0.00}, wet {line.Wet}, said \"{angler.Note}\"");
            // Cast again from the water as one fishing does: a second to lie, the lift, held until the line is behind, then forward.
            if (!pickups) continue;
            for (int i = 0; i < 60; i++) Step();
            angler.Hold = true;
            float held = 0, after = 0, gotRipe = -1;
            for (; after < 0.45f || angler.Lifting is > 0 and < 1 || after < 1.7f && !line.Ripe; held += 1 / 60f)
            {
                Step();
                after = angler.Lifting is > 0 and < 1 ? 0 : after + 1 / 60f;
                if (gotRipe < 0 && line.Ripe) gotRipe = held;
            }
            angler.Hold = false;
            for (int i = 0; i < 300 && (line.Casting || !line.Wet); i++) Step();
            p = line.Fly - player.transform.position;
            Debug.Log($"RODS fly pickup {turn}: held {held:0.00} s, the pull behind after {gotRipe:0.00} s, line {line.Length:0.0} m, fly {new Vector2(p.x, p.z).magnitude:0.0} m out, straight {line.Straight:0.00}");
        }
        // Fights: each kind at its usual weight, 12 seeds, on the lure rod and the float rod, reeled whenever the line is under 7 N.
        foreach (var way in fights ? new[] { Tackle.Lure, Tackle.Float } : new Tackle[0])
            foreach (var (kind, kg) in new[] { ("피라미", 0.06f), ("무지개송어", 1f), ("무지개송어", 2.5f), ("잉어", 4f), (Species.Taimen, 9f) })
            {
                if (Species.Of(kind) == null) continue;
                int landed = 0, broke = 0, threw = 0; float peak = 0, time = 0, pulled = 0, slack = 0, frames = 0;
                for (int seed = 1; seed <= 12; seed++)
                {
                    UnityEngine.Random.InitState(seed);
                    Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 1.5f, 0));
                    angler.TakeUp(way, true);
                    for (int i = 0; i < 90; i++) Step();
                    Hooked(kind, kg, shore + new Vector3(-14, -1, (seed % 3 - 1) * 3));
                    float t = 0;
                    for (; t < 150 && angler.Sim.Fish == FishState.Hooked; t += 1 / 60f) { angler.Reel = angler.Sim.Tension < 7; angler.Tick(1 / 60f); peak = Mathf.Max(peak, angler.Sim.Tension); pulled += angler.Sim.Tension; frames++; if (angler.Sim.Tension < 0.2f) slack++; }
                    angler.Reel = false;
                    if (angler.Sim.Fish == FishState.Landed) landed++; else if (angler.Sim.LineBroken) broke++; else threw++;
                    time += t;
                }
                Debug.Log($"RODS fight {way} {kind} {kg} kg: landed {landed}, broke {broke}, thrown or still on {threw} of 12, mean {time / 12:0} s, peak {peak:0.0} N, mean pull {pulled / Mathf.Max(1, frames):0.0} N, slack {slack / Mathf.Max(1, frames):0%}");
            }
        Debug.Log("RODS MEASURED");
    });

    /// The loop of the fly line, false casting as filmed (a stroke and its wait 1.1 s), at the camp shore: for each stroke how level the tip
    /// ran, and 0.35 and 0.6 s after the stop where the loop's front is and how far apart its two legs are, up and to the side, halfway out.
    /// Tools/unity.sh TackleCheck.RodLoop "RODS MEASURED"
    public static void RodLoop() => Run("rodloop", 12, () =>
    {
        var shore = Shore();
        Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
        angler.TakeUp(Tackle.Fly, true);
        for (int i = 0; i < 150; i++) Step();
        var line = Of<FlyLine>(angler, "cast");
        for (int stroke = 0; stroke < 4; stroke++) { angler.Hold = stroke % 2 == 0; float t = 0; for (; t < 0.45f || t < 1.7f && line.Straight < 0.8f; t += 1 / 60f) Step(); }
        angler.Hold = false;
        for (int i = 0; i < 180; i++) Step();
        var ahead = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
        var right = Vector3.Cross(Vector3.up, ahead);
        for (int stroke = 0; stroke < 4; stroke++)
        {
            angler.Hold = stroke % 2 == 0;
            var way = angler.Hold ? -ahead : ahead;
            var path = new System.Collections.Generic.List<Vector3>();
            for (float t = 0; t < 1.1f; t += 1 / 60f)
            {
                Step();
                var tip = Of<Vector3>(angler, "tip");
                if (t < 0.36f) path.Add(tip);
                if (Mathf.Abs(t - 0.36f) < 0.5f / 60)
                {
                    var ch = path[^1] - path[0]; float off = 0;
                    foreach (var q in path) { var d = q - path[0]; off = Mathf.Max(off, (d - ch.normalized * Vector3.Dot(d, ch.normalized)).magnitude); }
                    Debug.Log($"RODS loop stroke {stroke} ({(angler.Hold ? "back" : "forward")}): the tip went {ch.magnitude:0.00} m, {off / Mathf.Max(0.01f, ch.magnitude):0%} off straight, ending {(path[^1] - cam.transform.position).y:0.00} m over the eye");
                }
                foreach (float at in new[] { 0.7f, 0.95f })
                    if (Mathf.Abs(t - at) < 0.5f / 60) Debug.Log($"RODS loop stroke {stroke} at {at:0.00} s: " + Loop(line, tip, way, right));
            }
        }
        Debug.Log("RODS MEASURED");
    });

    static string Loop(FlyLine line, Vector3 tip, Vector3 way, Vector3 right)
    {
        int n = line.Count, front = 0; float most = -9;
        for (int i = 0; i < n; i++) { float a = Vector3.Dot(line.Points[i] - tip, way); if (a > most) (most, front) = (a, i); }
        // The rod's leg runs from the tip (the last point) out to the front, the fly's back from the front to the fly (0).
        bool Leg(int from, int to, float along, out Vector3 at)
        {
            int step = from < to ? 1 : -1;
            for (int i = from; i != to; i += step)
            {
                float a0 = Vector3.Dot(line.Points[i] - tip, way), a1 = Vector3.Dot(line.Points[i + step] - tip, way);
                if ((a0 - along) * (a1 - along) <= 0 && a0 != a1) { at = Vector3.Lerp(line.Points[i], line.Points[i + step], (along - a0) / (a1 - a0)); return true; }
            }
            at = default; return false;
        }
        float half = most / 2;
        bool r = Leg(n - 1, front, half, out var rodLeg), f = Leg(front, 0, half, out var flyLeg);
        var fly = line.Points[0];
        string legs = r && f ? $"legs {flyLeg.y - rodLeg.y:+0.00;-0.00} m apart up, {Vector3.Dot(flyLeg - rodLeg, right):+0.00;-0.00} m aside, the rod's leg rising {(rodLeg.y - tip.y) / Mathf.Max(0.1f, half):+0.00;-0.00} a metre out" : "the fly's leg does not reach halfway: no loop yet or it has turned over";
        return $"front {most:0.0} m out at {line.Points[front].y - tip.y:+0.00;-0.00} m against the tip, fly {Vector3.Dot(fly - tip, way):0.0} m out at {fly.y - tip.y:+0.00;-0.00} m; {legs}; straight {line.Straight:0.00}";
    }

    /// What stands in the view by the fly rod as it is taken up: every thing a ray through there meets, with a picture.
    public static void RodPole() => Run("rods-pole", 12, () =>
    {
        var shore = Shore();
        Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
        angler.TakeUp(Tackle.Fly, true);
        for (int i = 0; i < 150; i++) Step();
        Shot("fly-taken-up", 60);
        foreach (float x in new[] { 0.40f, 0.44f, 0.47f, 0.5f })
            foreach (float y in new[] { 0.45f, 0.8f })
            {
                var ray = cam.ViewportPointToRay(new Vector3(x, y, 0));
                foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                    if (r.enabled && r.gameObject.activeInHierarchy && r.bounds.IntersectRay(ray, out float d) && d < 60 && r.bounds.size.magnitude < 60)
                        Debug.Log($"RODS in view at {x} {y}: {r.name} ({r.GetType().Name}) under {r.transform.parent?.name}, {d:0.0} m, bounds {r.bounds.center} {r.bounds.size}, {r.sharedMaterial?.name}");
            }
        Debug.Log("RODS MEASURED");
    });

    /// A 2 kg trout on the float rod and the lure rod, played as Tools/fights plays right: let go 0.7 s into a run, wound 0.7 s after it,
    /// 30 s. Each frame with more than 2 N on the line: d, how far the tip lies off the straight rod towards the line (the line's way square to
    /// the rod); below 0 the blank bends away from a taut line. With d the rod's pitch, how fast it turns, `running` and the run's lowering.
    /// No pictures. Tools/unity.sh TackleCheck.RodRun "RODS MEASURED"
    public static void RodRun() => Run("rodrun", 12, () =>
    {
        var shore = Shore();
        foreach (var way in new[] { Tackle.Float, Tackle.Lure })
        {
            Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
            angler.TakeUp(way, true);
            for (int i = 0; i < 150; i++) Step();
            Hooked("무지개송어", 2, shore + new Vector3(-14, -1, 1));
            float hard = 0, soft = 9, t = 0, lowFor = 0, taut = 0, wrong = 0, least = 9, runs = 0;
            var rows = new System.Text.StringBuilder(); var worst = new System.Text.StringBuilder();
            var was = angler.Rod.forward; bool running0 = false;
            for (; t < 30 && angler.Sim.Fish == FishState.Hooked; t += 1 / 60f)
            {
                (hard, soft) = angler.Sim.Tension > 7.8f ? (hard + 1 / 60f, 0f) : (0f, soft + 1 / 60f);
                angler.Reel = hard < 0.7f && soft > 0.7f;
                angler.Tick(1 / 60f);
                var rod = angler.Rod; var axis = rod.forward;
                float turn = Vector3.Angle(was, axis) * 60, pitch = Mathf.Asin(Mathf.Clamp(axis.y, -1, 1)) * Mathf.Rad2Deg; was = axis;
                float run = Of<float>(angler, "running"), low = Of<float>(angler, "lowered2");
                if (run > 0.3f && !running0) runs++; running0 = run > 0.3f;
                if (low > 0.5f) lowFor += 1 / 60f;
                var line = angler.Sim.Line;
                var way2 = (line[1] - line[0]).normalized;
                var square = way2 - axis * Vector3.Dot(way2, axis);
                if (angler.Sim.Tension <= 2 || square.sqrMagnitude < 1e-4f) continue;
                taut += 1 / 60f;
                float d = Vector3.Dot(Of<Vector3>(angler, "bend"), square.normalized);
                least = Mathf.Min(least, d);
                string row = $"\n  {t:0.00} s d {d:+0.00;-0.00} m, pull {angler.Sim.Tension:0.0} N, pitch {pitch:0} deg turning {turn:0} deg/s, running {run:0.00} m/s, lowered {low:0.00}";
                if (d < -0.02f) { wrong += 1 / 60f; if (worst.Length < 1400) worst.Append(row); }
                if (Mathf.Repeat(t, 1) < 1 / 60f) rows.Append(row);
            }
            angler.Reel = false;
            Debug.Log($"RODS run {way} 2 kg, {t:0} s, {runs} runs: taut {taut:0.0} s, lowered {lowFor:0.0} s ({lowFor / Mathf.Max(1, t):0%}); d below -0.02 m for {wrong:0.00} s, least {least:+0.00;-0.00} m" + (worst.Length > 0 ? "\n wrong:" + worst : "") + "\n each second:" + rows);
        }
        Debug.Log("RODS MEASURED");
    });

    /// The float rod with its 15 g rig drawn back for 0.8 s and thrown: each 0.05 s how far the upper third lags behind the butt's line (degrees),
    /// the whole bend, and how fast the butt turns; after the throw when the tip is within 8 degrees of straight for good. Numbers only.
    /// Tools/unity.sh TackleCheck.RodDraw "RODS MEASURED"
    public static void RodDraw() => Draw(Tackle.Float);
    public static void RodDrawLure() => Draw(Tackle.Lure);
    static void Draw(Tackle way) => Run("roddraw", 12, () =>
    {
        var shore = Shore();
        Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
        angler.TakeUp(way, true);
        for (int i = 0; i < 150; i++) Step();
        var beam = Of<RodBeam>(angler, "beam");
        int n = RodBeam.Nodes;
        var rows = new System.Text.StringBuilder();
        var was = angler.Rod.forward; float straightAt = -1, most = 0, mostAll = 0, released = -1, pullMost = 0;
        for (float t = 0; t < 2.4f; t += 1 / 60f)
        {
            angler.Hold = t < 0.8f;
            if (!angler.Hold && released < 0) released = t;
            angler.Tick(1 / 60f);
            beam = Of<RodBeam>(angler, "beam");
            var axis = angler.Rod.forward;
            float third = Vector3.Angle(beam.Points[n - 8] - beam.Points[1], beam.Points[n - 1] - beam.Points[n - 8]);
            float whole = Vector3.Angle(axis, beam.Points[n - 1] - beam.Points[n - 3]);
            float turn = Vector3.Angle(was, axis) * 60; was = axis;
            if (t < 0.8f) { most = Mathf.Max(most, third); mostAll = Mathf.Max(mostAll, whole); pullMost = Mathf.Max(pullMost, angler.Sim.Tension); }
            if (released >= 0) { if (whole > 8) straightAt = -1; else if (straightAt < 0) straightAt = t - released; }
            if (Mathf.Repeat(t, 0.05f) < 1 / 60f) rows.Append($"\n  {t:0.00} s{(angler.Hold ? " back" : "")}: upper third {third:0} deg, tip against the butt {whole:0} deg, the butt turning {turn:0} deg/s, tip {Vector3.Dot(beam.Tip - angler.Rod.position, Vector3.up):0.00} m up, line {angler.Sim.Tension:0.00} N, line out {angler.Sim.LineLength:0.0} m");
        }
        Debug.Log($"RODS draw {way}: drawn back 0.8 s, the upper third lagged at most {most:0} deg (the tip against the butt {mostAll:0}), the line pulling up to {pullMost:0.00} N; after the throw straight within 8 deg for good after {straightAt:0.00} s" + rows);
        Debug.Log("RODS MEASURED");
    });
}
