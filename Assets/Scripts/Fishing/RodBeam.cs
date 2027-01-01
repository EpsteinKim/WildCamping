using System;
using UnityEngine;

/// A rod's blank as a tapered elastic beam: a chain of nodes from the end of the grip to the top guide that keeps its length, with a bending
/// stiffness and a mass that fall off along the taper, and a damping that lets a released tip swing back once or twice and settle.
/// The grip is carried by the hand (Hold); the line pulls at the top guide and, where the blank bends, at every guide between (Line).
/// Solved as XPBD in small fixed steps (Step), so that 30, 60 and 120 frames a second give the same rod. Large bends are fine: each joint
/// turns only a few degrees. Units are metres, seconds, kilograms and newtons.
public class RodBeam
{
    /// One kind of rod. `length` from the butt to the top guide, `free` where the blank leaves the grip; `hz` its first swing held still at the
    /// grip, how quick a rod is; `action` how its stiffness falls along the blank: above 1 it stays stiff and gives late (fast, bends at the
    /// tip), 1 evenly (through the middle), below 1 early (slow, into the grip); `soft` the tip's stiffness against the butt's; `mass` of the
    /// blank in kg, a tenth as heavy a metre at the tip as at the butt; `damping` of the first swing against the critical.
    [Serializable]
    public struct Taper
    {
        public float length, free, hz, action, soft, mass, damping, through, end;
        /// `through`: the share of the fall in stiffness spread evenly from the grip, the rest as `action` gives it; with a soft tip on top a
        /// light pull bends only the tip, which then lies along the line, and a heavy one carries the bend on down into the butt.
        /// `end`: a tip piece let into the blank, softer still: over the last 0.3 the stiffness falls by this much more.
        public Taper(float length, float free, float hz, float action, float soft, float mass, float damping = 0.25f, float through = 0, float end = 1)
            => (this.length, this.free, this.hz, this.action, this.soft, this.mass, this.damping, this.through, this.end) = (length, free, hz, action, soft, mass, damping, through, end);

        /// Under a fish held up at 65 degrees (offline, line 25 degrees down), where half the bend is made, from the grip: the float rod at 0.65 of
        /// its blank under 1 N and at 0.45 under 13 N, its lower third then turned 34 degrees (with action 0.9 alone 0.70 to 0.55 and 23, a little
        /// more bend in all); the spinning rod 0.70 to 0.60, the fly rod, untouched, 0.70 to 0.45. First swing and droop as before (9.5 and 2.0 cm
        /// held level). The float rod's damping back to 0.55: at 0.7 a released tip no longer swung back past straight at all (RodBeamTests).
        /// A long float rod: slow, through action. A spinning rod for spoons and minnows: fast. A 9 ft fly rod for a 5-weight line: medium-fast.
        /// The swing is a measured rod's, scaled to the length as a blank of the same make is (1/L^1.5 with its weight).
        /// First swings: a fly rod's is about 2.65 Hz and rods lie between 2 and 6 (US patent 6,092,324); a 3.7 m carbon match rod about 2.5, droops
        /// 10 to 15 cm at the tip held level; a 2.1 m spinning rod about 5.5.
        /// The tips a third as stiff as they were (0.006, 0.01, 0.012 of the butt): under a 1 kg trout the last piece pointed 20 to 50 degrees
        /// off the line (TackleCheck.RodBendFloat/Lure/Fly). A real tip of 1.5 mm against a 12 mm butt is far softer still.
        /// The float rod bent through: first swing 2.0 Hz at 3.7 m, action 1.6, tip 0.01, 0.6 of the fall spread evenly from the grip (team-lead,
        /// reckoned with these formulas). With action 6 it kept the butt's stiffness nearly to the end, a stick with a curled tip from the eye:
        /// under 5 N it turned 12/26/40/69 degrees at a quarter, half, three quarters and the end, now 13/33/61/79; droops some 15 cm held level.
        public static float SoftBy = 1, ThroughBy = 0; // all three rods: the tip's stiffness times this, the even share of the fall plus this
        // The float rod's tip three times stiffer and 0.85 of the fall spread evenly (was 0.01 and 0.6): with a fish close under the bank and
        // the line steep from the tip its last fifth turned over like a question mark, 70 degrees there and 53 in the fifth below (walk/474);
        // filmed (sZcpmW12_cg 386 to 406 s, HbT00BLsKFk 128 to 146 s) the bend runs over the upper half and more.
        public static float FloatSoft = 0.03f, FloatThrough = 0.85f;
        // At 0.03 the tip had 1.6 N m2, a solid carbon tip of 2 mm has 0.08: under 2 N it stood 61 to 90 degrees off the line, a hard corner.
        public static float FloatEnd = 0.05f;
        public static Taper Float(float length) => new(length, 0.33f, 2.0f * Mathf.Pow(3.7f / length, 1.5f), 1.6f, FloatSoft * SoftBy, 0.03f * length, 0.55f, Mathf.Min(1, FloatThrough + ThroughBy), FloatEnd); // damped more than the bare blank: carbon with a rig and line in the air (a throw left the tip hanging 0.3 s at 0.45)
        /// The spinning rod softer above its middle (first swing 4.5 Hz, action 2, was 5.5 and 3): a trout of a kilo drew only its last third over,
        /// 6/9/31 degrees, a broomstick from the eye; light trout spinning rods bend their upper half 60 degrees and more under such a fish.
        /// And through as well: 3.3 Hz, action 1.6, tip 0.006 (team-lead): under 5 N 12/30/58/80 against 7/19/43/72, droop 5 cm.
        public static Taper Lure(float length) => new(length, 0.33f, 3.3f * Mathf.Pow(2.1f / length, 1.5f), 1.6f, 0.006f * SoftBy, 0.04f * length, 0.4f, Mathf.Min(1, 0.3f + ThroughBy));
        public static Taper Fly(float length) => new(length, 0.256f, 3.0f * Mathf.Pow(2.75f / length, 1.5f), 1.4f, 0.004f * SoftBy, 0.022f * length, 0.5f, ThroughBy); // more than the others: at the stop the tip dips once and rests, it does not spring back up and lift the loop
    }

    public const float Step = 1 / 600f;
    const float Gravity = 9.81f, Air = 0.35f;
    public const int Nodes = 22; // two on the grip, twenty along the blank

    public readonly Taper taper;
    /// Where each node is along the blank, metres from the butt, and where it is now in the world.
    public readonly float[] Arc = new float[Nodes];
    public readonly Vector3[] Points = new Vector3[Nodes];
    public Vector3 Tip => Points[Nodes - 1];

    readonly float[] light = new float[Nodes], soft = new float[Nodes], seg = new float[Nodes];
    readonly Vector3[] at = new Vector3[Nodes], before = new Vector3[Nodes], speed = new Vector3[Nodes], push = new Vector3[Nodes];
    readonly float beta;
    Vector3 origin, butt, lastButt;
    Quaternion turn = Quaternion.identity, lastTurn = Quaternion.identity;
    double ahead;
    // The line: its pull, the way it leaves the top guide, and where each guide sits on the blank.
    float tension, stretch, reach;
    Vector3 away, anchor;
    bool anchored;
    float[] guides = new float[0];
    float reel;

    public RodBeam(Taper taper, float[] guideArcs = null, float reelArc = 0.15f)
    {
        this.taper = taper;
        if (guideArcs != null) guides = guideArcs;
        reel = reelArc;
        float blank = taper.length - taper.free, piece = blank / (Nodes - 2);
        for (int i = 0; i < Nodes; i++) Arc[i] = i == 0 ? taper.free - piece : taper.free + (i - 1) * piece;
        for (int i = 1; i < Nodes; i++) seg[i - 1] = Arc[i] - Arc[i - 1];
        // The stiffness scaled so the rod swings at its `hz`, the mass so it weighs what it should.
        float stiff = Butt(taper), kg = 0;
        for (int i = 2; i < Nodes; i++) kg += Heft(taper, Arc[i]);
        for (int i = 0; i < Nodes; i++)
        {
            light[i] = i < 2 ? 0 : 1 / (taper.mass * Heft(taper, Arc[i]) / kg + (i == Nodes - 1 ? 0.0012f : 0)); // the top guide and the tip wrap
            if (i == Nodes - 1) tipMass = 1 / light[i];
            if (i >= 1 && i < Nodes - 1) soft[i] = 0.5f * (seg[i - 1] + seg[i]) / (stiff * Stiffness(taper, Arc[i])); // compliance of the joint at i
        }
        // Damping against the hand's frame, tuned to the first swing: it takes `damping` of the critical, the quicker ones less (they are small).
        beta = 2 * taper.damping * (2 * Mathf.PI * taper.hz);
        Factor();
        Reset(Vector3.zero, Quaternion.identity);
    }

    /// The bending stiffness at a place against the butt's: from 1 at the grip down to `soft` at the tip, the faster the higher `action`.
    public static float Stiffness(Taper t, float arc)
    {
        float u = Mathf.Clamp01((arc - t.free) / (t.length - t.free));
        return Mathf.Exp(Mathf.Log(t.soft) * (t.through * u + (1 - t.through) * Mathf.Pow(u, t.action)) + Mathf.Log(t.end) * Mathf.Max(0, (u - 0.7f) / 0.3f));
    }

    /// Mass a metre at a place, against the butt's: a tenth of it at the tip, as a blank's wall and width both thin out (a quarter left the tip
    /// so heavy that a float rod hung and swayed like a noodle).
    static float Heft(Taper t, float arc) => Mathf.Lerp(1, 0.1f, Mathf.Clamp01((arc - t.free) / (t.length - t.free)));

    /// Straight out of the hand, still.
    public void Reset(Vector3 grip, Quaternion holds)
    {
        origin = new Vector3(Mathf.Round(grip.x), Mathf.Round(grip.y), Mathf.Round(grip.z));
        (butt, turn, lastButt, lastTurn, lastGrip, lastHolds) = (grip - origin, holds, grip - origin, holds, grip - origin, holds);
        for (int i = 0; i < Nodes; i++) { at[i] = before[i] = butt + turn * new Vector3(0, 0, Arc[i]); speed[i] = Vector3.zero; }
        ahead = 0;
        Show(1);
    }

    /// The hand has the grip here now: the butt end is at `grip`, the blank along `holds` * +Z.
    public void Hold(Vector3 grip, Quaternion holds)
    {
        if ((grip - origin - butt).sqrMagnitude > 25) { Reset(grip, holds); return; } // carried off at once: no whip across the map
        if ((grip - origin).sqrMagnitude > 2500) Recentre(grip);
        (butt, turn) = (grip - origin, holds);
    }

    /// The line pulls at the top guide with `newtons` towards `toward` (the next piece of line), and so at every guide on the bend.
    /// A force at the tip alone, besides the line's: a weight hung there, for the test curve.
    public Vector3 Load { get; set; }

    /// What hangs at the tip and goes with it, kg: a float rig or a spoon before the cast. Its weight hangs on the tip and its inertia loads the
    /// blank as the rod is swung, as a real rig does; let go, it is 0 and the line pulls instead.
    public float Carried
    {
        get => carried;
        set
        {
            if (Mathf.Abs(value - carried) < 1e-5f) return;
            carried = Mathf.Max(0, value);
            light[Nodes - 1] = 1 / (tipMass + carried);
            Factor();
        }
    }
    float carried, tipMass;

    public void Line(float newtons, Vector3 toward) { (tension, away, anchored) = (Mathf.Max(0, newtons), toward.sqrMagnitude > 1e-8f ? toward.normalized : Vector3.zero, false); }

    /// The same for a line that stretches: it runs to `to` (its next point, in the world) and pulls `newtons` now, `stiffness` N more for every
    /// metre the tip goes away from there. Within the frame the pull then follows the tip, as the line would: a bend that brings the tip
    /// towards the fish slackens it at once, and rod and line cannot drive each other through the frame between them.
    public void Line(float newtons, Vector3 to, float stiffness)
    {
        (tension, anchor, stretch, anchored) = (Mathf.Max(0, newtons), to - origin, stiffness, true);
        reach = Vector3.Distance(anchor, at[Nodes - 1]);
    }

    /// Newtons at the tip of a float rod in its rest: knocks while the bait is mouthed, and drawn down as well once it is taken.
    public static float Nod(bool taken, float clock) => (taken ? 0.25f : 0) + 0.3f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(clock * 11)), 6);

    /// A knock given to the blank: `velocity` at the tip, less down towards the grip.
    public void Kick(Vector3 velocity)
    {
        for (int i = 2; i < Nodes; i++) { float u = (Arc[i] - taper.free) / (taper.length - taper.free); speed[i] += velocity * (u * u); }
    }

    /// `from` and `to`: only that part of the frame, so that the line can be worked out between (Angler.Together).
    public void Tick(float dt, float from = 0, float to = 1)
    {
        if (!(dt > 0)) return;
        dt = Mathf.Min(dt, 0.1f) * (to - from);
        while (ahead < dt - 1e-7)
        {
            ahead += Step;
            float t = Mathf.Lerp(from, to, (float)(ahead / dt));
            Advance(Vector3.Lerp(lastButt, butt, t), Quaternion.Slerp(lastTurn, turn, t));
        }
        ahead -= dt;
        if (to >= 1) (lastButt, lastTurn) = (butt, turn);
        Show(1 - (float)(ahead / Step));
    }

    void Advance(Vector3 grip, Quaternion holds)
    {
        const float h = Step;
        for (int i = 0; i < Nodes; i++) before[i] = at[i];
        at[0] = grip + holds * new Vector3(0, 0, Arc[0]);
        at[1] = grip + holds * new Vector3(0, 0, Arc[1]);
        Forces(grip, holds);
        for (int i = 2; i < Nodes; i++)
        {
            var v = speed[i] + (Vector3.down * Gravity + push[i] * light[i]) * h;
            v /= 1 + Air * h;
            speed[i] = v;
            at[i] += v * h;
        }
        // All joints at once: the curvature is linear in the positions, so one banded solve meets them exactly (XPBD), the stiff butt as well as
        // the tip; one joint at a time, the light tip let the butt bend several times too far. Then the pieces' lengths.
        Bend();
        for (int pass = 0; pass < 3; pass++) for (int i = 1; i < Nodes - 1; i++) Keep(i);
        // Each node's speed as the blank would have it held rigid in the hand, and what it has besides that dies away.
        float keep = Mathf.Exp(-beta * h);
        for (int i = 2; i < Nodes; i++)
        {
            var rigid = (grip + holds * new Vector3(0, 0, Arc[i]) - lastGrip - lastHolds * new Vector3(0, 0, Arc[i])) / h;
            speed[i] = rigid + ((at[i] - before[i]) / h - rigid) * keep;
        }
        (lastGrip, lastHolds) = (grip, holds);
    }
    Vector3 lastGrip;
    Quaternion lastHolds = Quaternion.identity;

    /// The line's pull: at the top guide along the line, and at each guide the line bent through, the sum of its two ways out.
    void Forces(Vector3 grip, Quaternion holds)
    {
        for (int i = 0; i < Nodes; i++) push[i] = Vector3.zero;
        push[Nodes - 1] = Load;
        float pull = tension;
        if (anchored)
        {
            var gap = anchor - at[Nodes - 1];
            pull = Mathf.Clamp(tension + stretch * (gap.magnitude - reach), 0, 30);
            away = Unit(gap);
        }
        if (pull <= 0) return;
        var from = grip + holds * new Vector3(0, 0, reel);
        for (int g = 0; g <= guides.Length; g++)
        {
            float arc = g < guides.Length ? guides[g] : taper.length;
            var here = Along(arc);
            var next = g + 1 < guides.Length ? Along(guides[g + 1]) : g + 1 == guides.Length ? Along(taper.length) : here + away;
            var f = pull * (Unit(from - here) + Unit(next - here));
            Spread(arc, f);
            from = here;
        }
    }

    static Vector3 Unit(Vector3 v) => v.sqrMagnitude > 1e-10f ? v.normalized : Vector3.zero;

    Vector3 Along(float arc)
    {
        int i = Index(arc);
        return Vector3.Lerp(at[i], at[i + 1], Mathf.InverseLerp(Arc[i], Arc[i + 1], arc));
    }

    int Index(float arc)
    {
        int i = 1;
        while (i < Nodes - 2 && Arc[i + 1] < arc) i++;
        return i;
    }

    void Spread(float arc, Vector3 f)
    {
        int i = Index(arc);
        float u = Mathf.Clamp01(Mathf.InverseLerp(Arc[i], Arc[i + 1], arc));
        push[i] += f * (1 - u);
        push[i + 1] += f * u;
    }

    // The joints' system, rows j = 1 .. Nodes - 2, kept as a band five wide (a joint shares nodes with the two either side).
    // The joints' system, rows j = 1 .. Nodes - 2, a band five wide (a joint shares nodes with the two either side). It does not change: the
    // masses, the pieces and the step are fixed, so it is factored once (Factor) and each step only carries the right side through.
    readonly float[,] band = new float[Nodes, 5], below = new float[Nodes, 2];
    readonly float[,] coef = new float[Nodes, 3]; // the curvature's weights on nodes j - 1, j, j + 1
    readonly Vector3[] rhs = new Vector3[Nodes], lambda = new Vector3[Nodes];

    void Factor()
    {
        const int J = Nodes - 2;
        for (int j = 1; j <= J; j++) (coef[j, 0], coef[j, 1], coef[j, 2]) = (1 / seg[j - 1], -(1 / seg[j - 1] + 1 / seg[j]), 1 / seg[j]);
        float G(int j, int n) => n >= j - 1 && n <= j + 1 ? coef[j, n - j + 1] : 0;
        for (int r = 0; r < J; r++)
        {
            int j = r + 1;
            for (int k = 0; k < 5; k++)
            {
                int q = j + k - 2; // the other joint
                if (q < 1 || q > J) { band[r, k] = 0; continue; }
                float sum = 0;
                for (int n = Mathf.Max(j, q) - 1; n <= Mathf.Min(j, q) + 1; n++) sum += G(j, n) * light[n] * G(q, n);
                band[r, k] = sum + (q == j ? soft[j] / (Step * Step) : 0);
            }
        }
        // Banded elimination without pivoting: the matrix is symmetric and positive.
        for (int r = 0; r < J; r++)
            for (int d = 1; d <= 2 && r + d < J; d++)
            {
                float m = below[r + d, d - 1] = band[r + d, 2 - d] / band[r, 2];
                for (int k = 0; k <= 2; k++) band[r + d, 2 - d + k] -= m * band[r, 2 + k];
            }
    }

    /// Each joint's curvature, the turn of one piece's way into the next, (x[j+1] - x[j]) / l1 - (x[j] - x[j-1]) / l0, drawn back to straight with
    /// the joint's compliance (XPBD): (J W Jᵀ + α̃) Δλ = -C.
    void Bend()
    {
        const int J = Nodes - 2;
        for (int r = 0; r < J; r++)
        {
            int j = r + 1;
            rhs[r] = (at[j] - at[j - 1]) / seg[j - 1] - (at[j + 1] - at[j]) / seg[j];
            for (int d = 1; d <= 2 && r - d >= 0; d++) rhs[r] -= below[r, d - 1] * rhs[r - d];
        }
        for (int r = J - 1; r >= 0; r--)
        {
            var v = rhs[r];
            for (int k = 1; k <= 2 && r + k < J; k++) v -= band[r, 2 + k] * lambda[r + k];
            lambda[r] = v / band[r, 2];
        }
        for (int r = 0; r < J; r++)
        {
            int j = r + 1;
            at[j - 1] += lambda[r] * (light[j - 1] * coef[j, 0]);
            at[j] += lambda[r] * (light[j] * coef[j, 1]);
            at[j + 1] += lambda[r] * (light[j + 1] * coef[j, 2]);
        }
    }

    /// The piece from node i to i + 1 keeps its length.
    void Keep(int i)
    {
        var gap = at[i + 1] - at[i];
        float size = gap.magnitude, w = light[i] + light[i + 1];
        if (size < 1e-9f || w <= 0) return;
        var fix = gap * ((size - seg[i]) / size / w);
        at[i] += fix * light[i];
        at[i + 1] -= fix * light[i + 1];
    }

    void Show(float alpha)
    {
        for (int i = 0; i < Nodes; i++) Points[i] = origin + Vector3.LerpUnclamped(before[i], at[i], Mathf.Clamp01(alpha));
    }

    void Recentre(Vector3 grip)
    {
        var to = new Vector3(Mathf.Round(grip.x), Mathf.Round(grip.y), Mathf.Round(grip.z));
        var by = origin - to;
        for (int i = 0; i < Nodes; i++) { at[i] += by; before[i] += by; }
        (butt, lastButt, lastGrip, origin) = (butt + by, lastButt + by, lastGrip + by, to);
    }

    /// Where the blank is at `arc` metres from the butt, in the frame of a grip at `grip` turned `holds`: (0, 0, arc) when straight.
    public Vector3 Local(float arc, Vector3 grip, Quaternion holds)
    {
        if (arc <= Arc[1]) return new Vector3(0, 0, arc);
        int i = Index(Mathf.Min(arc, taper.length));
        float u = Mathf.InverseLerp(Arc[i], Arc[i + 1], arc);
        // Between the nodes along a curve through them, not a straight piece: twenty nodes still show corners at the tip of a hooked rod.
        var p0 = Points[Mathf.Max(i - 1, 0)]; var p1 = Points[i]; var p2 = Points[i + 1]; var p3 = Points[Mathf.Min(i + 2, Nodes - 1)];
        float u2 = u * u, u3 = u2 * u;
        var p = 0.5f * (2 * p1 + (p2 - p0) * u + (2 * p0 - 5 * p1 + 4 * p2 - p3) * u2 + (3 * p1 - p0 - 3 * p2 + p3) * u3);
        return Quaternion.Inverse(holds) * (p - grip);
    }

    // ---- the taper's numbers, worked out once per kind of rod

    static readonly System.Collections.Generic.Dictionary<Taper, (float stiff, float test)> known = new();

    /// The butt's bending stiffness EI, N m², that gives the rod its first swing.
    public static float Butt(Taper t) => Worked(t).stiff;
    /// The test curve that follows, kg: held level, the weight at the tip that turns its last piece straight down.
    public static float TestCurve(Taper t) => Worked(t).test;

    static (float stiff, float test) Worked(Taper t)
    {
        if (known.TryGetValue(t, out var k)) return k;
        int n = 120;
        float blank = t.length - t.free, l = blank / n;
        var ei = new float[n]; var mass = new double[n];
        double msum = 0;
        for (int i = 0; i < n; i++) { float at = t.free + (i + 0.5f) * l; ei[i] = Stiffness(t, at); mass[i] = Heft(t, at); msum += mass[i]; }
        for (int i = 0; i < n; i++) mass[i] *= t.mass / msum;
        // Rayleigh's quotient over the deflection under its own weight, for EI = 1 at the butt; the swing goes as the root of EI.
        var moment = new double[n];
        double shear = 0, mo = 0;
        for (int i = n - 1; i >= 0; i--) { double w = mass[i] * Gravity; mo += shear * l + w * l / 2; shear += w; moment[i] = mo; }
        var y = new double[n + 1]; double slope = 0;
        for (int i = 0; i < n; i++) { slope += moment[i] / ei[i] * l; y[i + 1] = y[i] + slope * l; }
        double top = 0, bottom = 0;
        for (int i = 0; i < n; i++) { double yy = (y[i] + y[i + 1]) / 2; top += mass[i] * Gravity * yy; bottom += mass[i] * yy * yy; }
        double one = Math.Sqrt(top / bottom) / (2 * Math.PI);
        float stiff = (float)Math.Pow(t.hz / one, 2);
        // The test curve: bisection on the weight, the bend solved exactly for large angles.
        float lo = 0.01f, hi = 50;
        for (int it = 0; it < 50; it++)
        {
            float mid = Mathf.Sqrt(lo * hi);
            if (TipAngle(ei, stiff, l, mid * Gravity) > Mathf.PI / 2) hi = mid; else lo = mid;
        }
        return known[t] = (stiff, Mathf.Sqrt(lo * hi));
    }
    /// The angle from level of the last piece of a cantilever with stiffness `scale` * ei per piece and `force` down at the end, large bends.
    static float TipAngle(float[] ei, float scale, float l, float force)
    {
        int n = ei.Length;
        var angle = new float[n];
        var x = new float[n + 1];
        for (int pass = 0; pass < 400; pass++)
        {
            float a = 0;
            for (int i = 0; i < n; i++) { x[i + 1] = x[i] + l * Mathf.Cos(a + angle[i] / 2); a += angle[i]; }
            float change = 0;
            for (int i = 0; i < n; i++)
            {
                float want = force * (x[n] - (x[i] + x[i + 1]) / 2) * l / (scale * ei[i]);
                float was = angle[i];
                angle[i] = Mathf.Lerp(angle[i], Mathf.Max(0, want), 0.3f);
                change = Mathf.Max(change, Mathf.Abs(angle[i] - was));
            }
            if (change < 1e-6f) break;
        }
        float sum = 0;
        foreach (var a in angle) sum += a;
        return sum;
    }
}
