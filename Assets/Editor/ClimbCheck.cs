using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// A scripted climber for ClimbBuilder.Check: ground to ledge to top, then falls with and without a piton, at 30 and 120 frames a second.
class ClimbCheck
{
    readonly GameObject player;
    readonly Climber climber;
    readonly Falls falls;
    readonly StandInLegs legs;
    readonly Hands hands;
    readonly Camera cam;
    readonly Transform cliff;
    readonly RenderTexture rt = new(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
    readonly Texture2D image = new(1600, 900, TextureFormat.RGB24, false);
    float fps = 60, clock;
    bool pictures = true;

    public ClimbCheck(GameObject player, Terrain ground)
    {
        this.player = player;
        cam = player.GetComponentInChildren<Camera>();
        climber = player.GetComponent<Climber>();
        falls = player.GetComponent<Falls>();
        legs = player.GetComponent<StandInLegs>();
        hands = player.GetComponent<Hands>();
        cliff = GameObject.Find("Practice cliff").transform;
        climber.bot = true;
        // The same start as in the game, which does not happen by itself outside play mode.
        foreach (var part in new MonoBehaviour[] { player.GetComponent<Walker>(), falls, climber, legs, hands })
            foreach (var call in new[] { "Awake", "OnEnable", "Start" })
                part.GetType().GetMethod(call, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.Invoke(part, null);
        climber.Sim.Happened += (e, at, s) => { if (e != ClimbEvent.Breath && e != ClimbEvent.Step && e != ClimbEvent.LetGo) Log($"{e} {s:0.00} at height {at.y - cliff.position.y:0.00}"); };
        Directory.CreateDirectory("Logs/climb");
    }

    void Log(string text) => Debug.Log($"CLIMB {fps:0}fps {clock,6:0.00}s {text}");

    /// In the cliff's own frame: right and height as seen by the climber, depth towards him.
    Vector3 At(float right, float up, float near) => cliff.TransformPoint(new Vector3(-right, up, near));

    void Shot(string name, Vector3? from = null, Vector3? to = null)
    {
        if (!pictures) return;
        legs.Draw();
        hands.Draw(1 / fps);
        Vector3 p = cam.transform.position; var r = cam.transform.rotation;
        if (from != null) cam.transform.SetPositionAndRotation(from.Value, Quaternion.LookRotation(to.Value - from.Value));
        cam.targetTexture = rt;
        BodyCheck.Render(cam, 40);
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        File.WriteAllBytes($"Logs/climb/{name}.jpg", image.EncodeToJPG(88));
        cam.transform.SetPositionAndRotation(p, r);
    }

    void Frame(ClimbInput input = default)
    {
        clock += 1 / fps;
        climber.Tick(1 / fps, input);
        falls.Tick(1 / fps);
    }

    void Wait(float time, ClimbInput input = default) { for (float end = clock + time; clock < end && climber.Climbing;) Frame(input); }

    void Face(Vector3 target)
    {
        var want = Quaternion.LookRotation(target - cam.transform.position).eulerAngles;
        var now = cam.transform.eulerAngles;
        climber.Turn(new Vector2(Mathf.DeltaAngle(now.y, want.y), -Mathf.DeltaAngle(now.x, want.x)));
    }

    bool StandAt(float right, float up)
    {
        var sky = At(right, up + 2.5f, 0);
        // Walk in until the rock is an arm's length away.
        for (float near = 6; near > -6; near -= 0.05f)
        {
            var p = At(right, up + 1.5f, near);
            if (!Physics.Raycast(p, -cliff.forward, out var wall, 0.75f)) continue;
            if (!Physics.Raycast(p, Vector3.down, out var floor, 3)) return false;
            player.transform.SetPositionAndRotation(floor.point, Quaternion.LookRotation(-cliff.forward));
            cam.transform.localPosition = Vector3.up * 1.65f;
            cam.transform.rotation = Quaternion.LookRotation(wall.point + Vector3.up * 0.15f - cam.transform.position);
            Log($"standing {floor.point.y - cliff.position.y:0.00} high, wall {wall.distance:0.00} m away");
            return true;
        }
        return false;
    }

    /// The holds the game itself finds on a part of the wall, and the cheapest way up over them: pairs of left and right hand, one moving at a time.
    List<(int hand, Hold hold)> Route(Vector3 left, Vector3 right, float low, float high)
    {
        var holds = new List<Hold>();
        for (float y = low; y < high + 0.5f; y += 0.13f)
            for (float x = -2.2f; x < 2.4f; x += 0.13f)
            {
                if (!Physics.Raycast(At(x, y, low > 4 ? -1.2f : 8), -cliff.forward, out var wall, 20)) continue;
                var h = Holds.Best(wall.point, cliff.forward, HoldUse.Hand, 0.14f);
                if (h.Quality > 0.18f && !holds.Exists(o => Vector3.Distance(o.Point, h.Point) < 0.07f)) holds.Add(h);
            }
        int n = holds.Count;
        var cost = new Dictionary<int, float>();
        var from = new Dictionary<int, int>();
        var open = new SortedSet<(float cost, int pair)>();
        Vector3 P(int i) => i == n ? left : i == n + 1 ? right : holds[i].Point;
        int m = n + 2, start = n * m + n + 1, end = -1;
        float highest = 0;
        cost[start] = 0;
        open.Add((0, start));
        while (open.Count > 0)
        {
            var (c, pair) = open.Min;
            open.Remove((c, pair));
            int l = pair / m, r = pair % m;
            highest = Mathf.Max(highest, Mathf.Min(P(l).y, P(r).y) - cliff.position.y);
            if (highest > high) { end = pair; break; }
            for (int hand = 0; hand < 2; hand++)
                for (int i = 0; i < n; i++)
                {
                    var stays = P(hand == 0 ? r : l);
                    var to = holds[i].Point - stays;
                    float apart = Vector3.Dot(to, -cliff.right) * (hand == 0 ? -1 : 1);
                    if (to.magnitude > 0.82f || to.y > 0.7f || apart < 0.02f || apart > 0.7f) continue;
                    int next = hand == 0 ? i * m + r : l * m + i;
                    float sum = c + 1 + 1.5f / holds[i].Quality + Vector3.Distance(holds[i].Point, P(hand == 0 ? l : r));
                    if (cost.TryGetValue(next, out var old) && old <= sum) continue;
                    if (cost.ContainsKey(next)) open.Remove((old, next));
                    cost[next] = sum;
                    from[next] = pair;
                    open.Add((sum, next));
                }
        }
        Log($"{n} holds, route {(end < 0 ? "NOT FOUND" : "found")}, up to {highest:0.0} from {left.y - cliff.position.y:0.0} {right.y - cliff.position.y:0.0}");
        var way = new List<(int, Hold)>();
        for (int at = end; at >= 0 && at != start; at = from[at]) way.Add(at / m != from[at] / m ? (0, holds[at / m]) : (1, holds[at % m]));
        way.Reverse();
        return way;
    }

    bool Climb(string name, float low, float high, int pitonAt)
    {
        List<(int hand, Hold hold)> way = null;
        for (float x = low < 4 ? -0.6f : -1.5f; x < 2.2f; x += 0.15f)
        {
            if (!StandAt(x, low < 4 ? 0 : 5) || !climber.Take()) continue;
            Wait(1);
            if (climber.Climbing && climber.Sim.Limbs[0].On && climber.Sim.Limbs[1].On && (way = Route(climber.Sim.Limbs[0].At, climber.Sim.Limbs[1].At, low, high)).Count > 0) break;
            climber.Sim.StepOff();
            Frame();
        }
        if (!climber.Climbing) { Log(name + " FAILED: no hold to start on"); return false; }
        Shot(name + "-0-start");
        var sim = climber.Sim;
        var l = sim.Limbs;
        int moves = 0;
        foreach (var (hand, hold) in way)
        {
            if (moves++ == pitonAt) Piton(name);
            for (int attempt = 0; attempt < 3 && climber.Climbing && sim.State == ClimbState.OnWall; attempt++)
            {
                // Rise under the hand that stays, then reach.
                Wait(0.5f, new ClimbInput { Rise = 1 });
                for (float end = clock + 0.8f; clock < end && climber.Climbing;) { Face(hold.Point); Frame(new ClimbInput { Left = hand == 0, Right = hand == 1, Rise = 1 }); }
                if (moves == 3 && attempt == 0) Shot(name + "-1-reach");
                Wait(0.7f, new ClimbInput { Rise = 0.4f });
                if (Vector3.Distance(l[hand].At, hold.Point) < 0.12f && l[hand].On && l[hand].Hold.Quality > hold.Quality * 0.7f) break;
            }
            if (!climber.Climbing || sim.State != ClimbState.OnWall) break;
            Log($"move {moves} {(hand == 0 ? "left" : "right")} {l[hand].State} q{l[hand].Hold.Quality:0.00} (wanted q{hold.Quality:0.00} {Vector3.Distance(l[hand].At, hold.Point):0.00} m off) hips {sim.Hips.y - cliff.position.y:0.00} strain {l[0].Strain:0.00} {l[1].Strain:0.00} | {l[2].Strain:0.00} {l[3].Strain:0.00} strength {l[0].Strength:0.00} {l[1].Strength:0.00} unbalance {sim.Unbalance:0.00} load {l[0].Load:0} {l[1].Load:0} {l[2].Load:0} {l[3].Load:0} at {string.Join(" ", System.Array.ConvertAll(l, k => { var d = k.At - sim.Hips; return $"({Vector3.Dot(d, sim.Right):0.00},{d.y:0.00},{Vector3.Dot(d, sim.Out):0.00})q{k.Hold.Quality:0.0}n{Vector3.Dot(k.Hold.Normal, Vector3.up):0.0}"; }))} gaps {Gaps()}");
            if (moves % 6 != 4) continue;
            Shot($"{name}-2-move{moves}");
            Shot($"{name}-2-move{moves}-side", sim.Hips + sim.Out * 2.3f + sim.Right * 1.8f + Vector3.up * 0.9f, sim.Hips + Vector3.up * 0.3f);
            for (int h = 0; h < 2; h++) if (l[h].On) Shot($"{name}-2-move{moves}-hand{h}", l[h].At + sim.Out * 0.32f + sim.Right * 0.2f + Vector3.up * 0.14f, l[h].At - Vector3.up * 0.03f);
        }
        for (float end = clock + 5; clock < end && climber.Climbing && sim.State != ClimbState.Mantling;) Frame(new ClimbInput { Rise = 1 });
        Wait(0.8f);
        Shot(name + "-4-over-the-edge");
        Wait(3);
        if (climber.Climbing)
            for (float into = 0.3f; into < 1.6f; into += 0.1f)
                if (Physics.SphereCast(new Vector3(sim.Hips.x, Mathf.Max(l[0].At.y, l[1].At.y) + 1, sim.Hips.z) - sim.Out * into, 0.12f, Vector3.down, out var t, 1.7f))
                    Log($"top {into:0.0}: {t.point.y - sim.Hips.y:0.00} above hips, normal {t.normal.y:0.00}, blocked {Physics.CheckCapsule(t.point + Vector3.up * 0.6f, t.point + Vector3.up * 1.5f, 0.26f)}");
        bool up = !climber.Climbing && sim.State == ClimbState.Standing && player.transform.position.y - cliff.position.y > high - 0.6f;
        Log($"{name} {(up ? "DONE" : "FAILED")} after {moves} moves, {sim.State}, feet at {player.transform.position.y - cliff.position.y:0.00}");
        return up;
    }

    /// Distance from each fingertip to the rock in millimetres, for planted hands.
    string Gaps()
    {
        string s = "";
        for (int h = 0; h < 2; h++)
            if (climber.Sim.Limbs[h].On) for (int f = 0; f < 5; f++) s += (HandShape.TipGap(climber.Hands[h], h == 0 ? -1 : 1, f) * 1000).ToString("0") + (f == 4 ? " / " : " ");
        return s;
    }

    void Piton(string name)
    {
        var sim = climber.Sim;
        Vector3 spot = default;
        float most = 0;
        for (float x = -0.35f; x <= 0.36f; x += 0.07f)
            for (float y = 0.4f; y <= 0.95f; y += 0.07f)
            {
                if (!Physics.Raycast(sim.Hips + sim.Right * x + Vector3.up * y + sim.Out * 0.5f, -sim.Out, out var wall, 1.5f)) continue;
                var h = Holds.Best(wall.point, sim.Out, HoldUse.Piton, 0.1f);
                if (h.Quality > most) { most = h.Quality; spot = h.Point; }
            }
        float[] moments = { 0.35f, 0.7f, 0.88f, 1.05f, 1.2f, 1.31f };
        int seen = 0;
        for (float end = clock + 3.2f; clock < end && climber.Climbing && sim.Pitons.Count == 0;)
        {
            if (sim.PitonHand < 0) Face(spot);
            Frame(new ClimbInput { Piton = true });
            // Set by hand, down to the belt, laid on, drawn back, struck, put away.
            if (sim.PitonHand < 0 || seen == moments.Length || sim.Limbs[sim.PitonHand].Time < moments[seen]) continue;
            Shot($"{name}-3-piton-{seen++}");
        }
        for (int i = 0; i < 0.2f * fps; i++) Frame(new ClimbInput { Piton = true });
        Shot(name + "-3-piton-away");
        Wait(0.6f);
        Face(spot - Vector3.up * 0.1f);
        Frame();
        Shot(name + "-3-roped");
        Shot(name + "-3-piton-close", spot + sim.Out * 0.4f + sim.Right * 0.3f + Vector3.up * 0.1f, spot);
    }

    void Recover() { for (int i = 0; i < 10 * fps && falls.Busy; i++) falls.Tick(1 / fps); }

    /// The same keys at the same moments at any frame rate: hang, drive a piton or not, then haul the body up the wall and let go.
    void Drop(bool roped)
    {
        clock = 0;
        climber.Sim.Untie(); // left from the climb before
        while (climber.Sim.Left.Count > 0) climber.Sim.Take(climber.Sim.Left[0]);
        for (int i = 0; i < 4; i++) climber.Sim.Rest(20);
        if (!StandAt(0.8f, 5) || !climber.Take()) { Log("FAILED to start"); return; }
        Wait(1.5f);
        var sim = climber.Sim;
        if (roped) sim.Place(new Hold { Point = sim.Hips + Vector3.up * 1.2f - sim.Out * 0.25f, Out = sim.Out, Quality = 0.85f });
        Wait(2, new ClimbInput { Rise = 1, Lean = 0.5f });
        var l = sim.Limbs;
        Log($"after 3.5 s: hips {(sim.Hips - cliff.position).ToString("0.000")}, strength {l[0].Strength:0.000} {l[1].Strength:0.000}, strain {l[0].Strain:0.000} {l[1].Strain:0.000}");
        // Moved out over the foot of the cliff, so the fall is long.
        sim.Throw(roped ? sim.Pitons[0].Point + sim.Out * 0.5f + Vector3.up * 0.8f + sim.Right * 0.6f : cliff.position + Vector3.up * 9 + cliff.forward * 1.2f);
        Wait(0.9f);
        Log($"0.9 s later: hips {(sim.Hips - cliff.position).ToString("0.000")}, tension {sim.RopeTension:0}, {sim.State}");
        Wait(5);
        Log($"end: {sim.State}, drop {sim.Drop:0.00}, hips {(sim.Hips - cliff.position).ToString("0.000")}");
        if (roped && climber.Climbing && fps == 30)
        {
            pictures = true;
            Shot("g-on-rope-own-view");
            Shot("g-on-rope", sim.Hips + sim.Out * 3 + sim.Right * 2 + Vector3.up, sim.Hips + Vector3.up * 0.8f);
            pictures = false;
        }
        Wait(10, new ClimbInput { Rise = -1 });
        Log($"lowered: {sim.State}, climbing {climber.Climbing}");
        Recover();
    }

    public void Run()
    {
        Shot("a-from-camp", falls.Camp + Vector3.up * 1.65f, cliff.position + Vector3.up * 4);
        Shot("b-cliff", At(-3, 3, 17), At(0, 5, 0));
        Shot("c-ledge", At(6, 8.5f, 5), At(0, 5, -2));
        Shot("d-top", At(-5, 14, 3), At(0, 11, -8));

        Climb("lower", 1.2f, 4.75f, -1);
        Shot("e-on-ledge");
        Climb("upper", 6, 10.3f, 4);
        Shot("f-on-top");
        pictures = false;
        foreach (var rate in new[] { 30f, 120f })
        {
            fps = rate;
            foreach (bool roped in new[] { false, true }) Drop(roped);
            falls.Land(10);
            Log($"deadly landing: busy {falls.Busy}");
            Recover();
            Log($"woke {Vector3.Distance(player.transform.position, falls.Camp):0.00} m from the camp, walker {player.GetComponent<Walker>().enabled}");
        }
    }
}
