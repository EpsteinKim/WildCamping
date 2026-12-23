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
    static void Pair(string name, float gap, System.Action step, Vector3 sideAt, Vector3 lookAt)
    {
        var side = new GameObject("Side camera").AddComponent<Camera>();
        side.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
        (side.nearClipPlane, side.fieldOfView) = (0.05f, 55);
        side.transform.SetPositionAndRotation(sideAt, Quaternion.LookRotation(lookAt - sideAt));
        const int w = 640, h = 360;
        var eyeSheet = new Texture2D(w * 4, h * 3, TextureFormat.RGB24, false);
        var sideSheet = new Texture2D(w * 4, h * 3, TextureFormat.RGB24, false);
        var small = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        for (int k = 0; k < 12; k++)
        {
            if (k > 0) for (float t = 0; t < gap - 1e-4f; t += 1 / 60f) step();
            foreach (var (c, sheet) in new[] { (cam, eyeSheet), (side, sideSheet) })
            {
                c.targetTexture = small;
                if (c == cam) c.fieldOfView = 60;
                BodyCheck.Render(c, 2); // 24 renders a sheet: memory is freed only between runs (AGENT_RULES)
                RenderTexture.active = small;
                sheet.ReadPixels(new Rect(0, 0, w, h), (k % 4) * w, (2 - k / 4) * h);
                c.targetTexture = null;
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
    public static void RodCast() => Run("rods-cast", 12, () =>
    {
        var shore = Shore();
        Stand(shore + new Vector3(1.5f, 0, 0), shore + new Vector3(-12, 0.6f, 0));
        // The float: held 0.8 s back, let go, the follow through and the float landing. Every 0.1 s.
        angler.TakeUp(Tackle.Float, true);
        for (int i = 0; i < 150; i++) Step();
        var (sideAt, lookAt) = SideOf();
        int frame = 0;
        angler.Hold = true;
        Pair("float-cast", 0.1f, () => { if (++frame == 48) angler.Hold = false; Step(); }, sideAt, lookAt);
        angler.Hold = false;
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
        float held = 0;
        angler.Hold = true;
        Pair("fly-cast", 0.2f, () =>
        {
            if ((held += 1 / 60f) > 1.1f) { held = 0; angler.Hold = !angler.Hold; }
            Step();
        }, sideAt, lookAt);
        angler.Hold = false;
        Debug.Log($"RODS fly: line {line.Length:0.0} m, fly {Vector3.Distance(line.Fly, cam.transform.position):0.0} m from the eye, wet {line.Wet}");
    });

    public static void RodMeasures() => Measure(true, true, true);
    /// Only the fly casts, only the float casts.
    public static void RodFlyCasts() => Measure(false, true, false);
    public static void RodFloatCasts() => Measure(true, false, false);

    static void Measure(bool floats, bool flies, bool fights) => Run("rodmeasures", 12, () =>
    {
        var shore = Shore();
        // The float cast: four holds, three ways out, how far from the feet it lands.
        angler.TakeUp(Tackle.Float, true);
        foreach (float hold in floats ? new[] { 0.1f, 0.4f, 0.8f, 1.3f } : new float[0])
        {
            float sum = 0; int n = 0;
            foreach (float turn in new[] { -20f, 0, 20 })
            {
                UnityEngine.Random.InitState(5);
                var way = Quaternion.Euler(0, turn, 0) * Vector3.left;
                Stand(shore + new Vector3(1.5f, 0, 0), shore + way * 12 + Vector3.up * 1.5f);
                angler.TakeUp(Tackle.Float, true);
                for (int i = 0; i < 120; i++) Step();
                angler.Hold = true;
                for (float t = 0; t < hold; t += 1 / 60f) Step();
                angler.Hold = false;
                for (int i = 0; i < 360 && !Of<bool>(angler, "splashed"); i++) Step();
                var p = angler.Sim.FloatPosition - player.transform.position;
                sum += new Vector2(p.x, p.z).magnitude; n++;
            }
            Debug.Log($"RODS float cast held {hold:0.0} s: lands {sum / n:0.00} m out");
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
                for (; t < 0.45f || t < 1.7f && line.Straight < 0.8f; t += 1 / 60f)
                {
                    Step();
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
                    trace.Append($"\n  stroke {stroke} {t:0.00} s swing {line.Swing:0} straight {line.Straight:0.00} pull {line.Tension:0.0} tip from the eye {eyeAt} line {line.Length:0.0} m, lowest over the ground {low:0.00} m");
                }
            }
            if (turn == 0) Debug.Log("RODS fly trace" + trace);
            angler.Hold = false;
            for (int i = 0; i < 300 && !line.Wet; i++) Step();
            var p = line.Fly - player.transform.position;
            Debug.Log($"RODS fly cast {turn}: line {line.Length:0.0} m, fly {new Vector2(p.x, p.z).magnitude:0.0} m out, straight {line.Straight:0.00}, wet {line.Wet}, said \"{angler.Note}\"");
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
}
