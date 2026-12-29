using System;
using UnityEngine;

/// How the rowing boat and its two oars move, without art or input. Metres, seconds, kilograms, newtons; x right and z to the bow in the boat's own space.
/// Fixed steps, so 30 and 120 frames a second give the same boat.
public class HullSim
{
    public class Oar
    {
        public float Command;  // -1 backs, 1 drives ahead
        public float Sweep;    // radians, positive with the blade towards the bow
        public float Dip;      // 0 over the water, 1 under it
        public float Feather;  // 0 blade upright, 1 flat
        public float Load;     // newtons on the blade, positive when it drives the boat ahead
        internal float stroke, from;
    }

    public enum Beat { Rest, Return, Catch, Drive, Lift }

    public const float Draft = 0.185f, LockX = 0.661f, LockZ = 0.4f, Blade = 1.75f; // Blade: from the rowlock to the middle of the blade
    /// How firmly the hands hold the oars, times the slip of the blades.
    public float Firm = 1;
    const float Step = 1 / 120f, Mass = 190, Inertia = 260, Reach = 0.46f, Slip = 1.2f, BladeDrag = 58;

    /// What carries the hull at the bow, amidships, the stern, the left and the right side: the water, and the ground that would touch the planks there.
    public static readonly Vector3[] Points = { new(0, -0.06f, 1.6f), new(0, -Draft, 0), new(0, -Draft, -1.65f), new(-0.5f, -0.02f, 0), new(0.5f, -0.02f, 0) };
    public readonly float[] Water = new float[5];
    public Func<Vector3, float> Ground = _ => -50;

    public readonly Oar[] Oars = { new(), new() };
    public Beat Now { get; private set; }
    public event Action<Beat> Began;

    public Vector3 Wind;        // m/s
    public Vector3 Pull;        // newtons in the world, a fish on the line
    public Vector3? Tow;        // the speed at which hands on the rail move it, instead of oars
    public float Lean;          // degrees the crew leans the boat to the right
    public bool Held;           // nobody aboard: it lies where it was left
    public bool Crew;
    /// A stone on the bed tied to the bow: the rope pulls the bow back once it is drawn out, so the boat swings stern to the wind and stays.
    public Vector3? Anchor;
    public float Rope;          // metres of rope out
    /// Where the rope leaves the bow.
    public Vector3 Bow => At + Turn * Points[0];

    public Vector3 At => Vector3.Lerp(before.at, now.at, blend);
    public Quaternion Turn => Quaternion.Slerp(before.turn, now.turn, blend);
    public float Yaw => yaw;
    public Vector3 Velocity => velocity;
    public float Speed => Vector3.Dot(velocity, Quaternion.Euler(0, yaw, 0) * Vector3.forward);
    /// Metres the ground stands above where the floating hull's underside would be: positive aground.
    public float Aground { get; private set; }
    public float Phase => phase;

    (Vector3 at, Quaternion turn) before, now;
    Vector3 velocity;
    float yaw, spin, height, rise, pitch, pitching, roll, rolling, phase, blend, wanted0, wanted1;
    double ahead;
    bool told;

    public void Put(Vector3 at, float heading)
    {
        (yaw, velocity, spin, rise, pitching, rolling, ahead, blend) = (heading, Vector3.zero, 0, 0, 0, 0, 0, 1);
        now.at = at;
        Support(out height, out pitch, out roll);
        before = now = (new Vector3(at.x, height, at.z), Attitude);
    }

    /// Stones push it aside.
    public void Shove(Vector3 by, float bounce)
    {
        before.at += by; now.at += by;
        var way = by.normalized;
        float into = Vector3.Dot(velocity, way);
        if (into < 0) velocity -= way * (into * (1 + bounce));
    }

    public void Kick(float rolled, float pitched) { rolling += rolled; pitching += pitched; }

    /// What each oar shall do from its next stroke on.
    public void Row(float left, float right) => (wanted0, wanted1) = (left, right);

    public void Tick(float dt)
    {
        dt = Mathf.Clamp(dt, 0, 0.1f); // after a hitch it goes slower instead of catching up
        while (ahead < dt - 1e-6)
        {
            ahead += Step;
            var last = now;
            if (Finite) Advance(Step);
            if (!Finite) { Recover(last); break; }
        }
        ahead -= dt;
        blend = 1 - (float)(ahead / Step);
    }

    bool Finite => float.IsFinite(now.at.x + now.at.y + now.at.z + yaw + spin + height + rise + pitch + pitching + roll + rolling + velocity.x + velocity.y + velocity.z + phase + Aground
        + Oars[0].Sweep + Oars[0].Load + Oars[1].Sweep + Oars[1].Load
        + Water[0] + Water[1] + Water[2] + Water[3] + Water[4] + Pull.x + Pull.z + Wind.x + Wind.z); // a comparison swallows NaN, and the hull would fall to the bed

    /// A step that gave no number is not taken: the boat rests where it last was.
    void Recover((Vector3 at, Quaternion turn) last)
    {
        if (!told) Debug.LogError($"The boat's step was not finite and was dropped. Water {string.Join(" ", Water)}, wind {Wind}, pull {Pull}, at {last.at}");
        told = true;
        var view = last.turn.eulerAngles;
        (yaw, pitch, roll, height) = (view.y, -Mathf.DeltaAngle(0, view.x), -Mathf.DeltaAngle(0, view.z), last.at.y);
        (velocity, spin, rise, pitching, rolling, phase, Aground, Now) = (Vector3.zero, 0, 0, 0, 0, 0, 0, Beat.Rest);
        foreach (var o in Oars) (o.Sweep, o.stroke, o.from, o.Dip, o.Load, o.Command) = (0, 0, 0, 0, 0, 0);
        before = now = last;
    }

    Quaternion Attitude => Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(-pitch, 0, -roll);

    void Advance(float h)
    {
        before = now;
        Stroke(h);

        var level = Quaternion.Euler(0, yaw, 0);
        Vector3 ahead_ = level * Vector3.forward, right = level * Vector3.right;
        float along = Vector3.Dot(velocity, ahead_), aside = Vector3.Dot(velocity, right);

        float driven = 0, torque = 0;
        for (int i = 0; i < 2; i++)
        {
            var oar = Oars[i];
            float x = (i == 0 ? -1 : 1) * (LockX + Blade * Mathf.Cos(oar.Sweep));
            driven += oar.Load;
            torque -= x * oar.Load;
        }
        // Long and narrow: easy to move ahead, hard to move aside, and the skeg aft keeps it on its way.
        float drag = 7 * along * Mathf.Abs(along) + 5 * along, leeway = 150 * aside * Mathf.Abs(aside) + 60 * aside;
        torque += 0.25f * leeway - (700 * spin * Mathf.Abs(spin) + 260 * spin);
        float blow = Vector3.Dot(Wind, ahead_), across = Vector3.Dot(Wind, right);
        var force = ahead_ * (driven - drag + 0.04f * blow * Mathf.Abs(blow)) + right * (0.3f * across * Mathf.Abs(across) - leeway);
        var pull = new Vector3(Pull.x, 0, Pull.z);
        force += pull;
        torque += 0.5f * Vector3.Dot(pull, right);
        if (Anchor is { } stone)
        {
            // The rope reaches this far along the bed; drawn straighter than that it pulls, softly at first, as its sag comes out.
            var bow = now.at + ahead_ * Points[0].z;
            float deep = Mathf.Max(0, bow.y - stone.y), reach = Mathf.Sqrt(Mathf.Max(0.25f, Rope * Rope - deep * deep));
            var off = new Vector3(stone.x - bow.x, 0, stone.z - bow.z);
            float far = off.magnitude, over = far - reach;
            // Held by the bow, the wind on the hull and on whoever sits in it swings the stern away downwind.
            if (over > -0.5f) torque -= Points[0].z * 1.2f * across * Mathf.Abs(across);
            if (over > 0 && far > 1e-3f)
            {
                var way = off / far;
                float closing = -Vector3.Dot(velocity + right * (spin * Points[0].z), way); // how fast the bow goes away from the stone
                var hold = way * Mathf.Max(0, 900 * over + 400 * Mathf.Max(0, closing));
                force += hold;
                torque += Points[0].z * Vector3.Dot(hold, right);
            }
        }

        if (Held) { velocity = Vector3.zero; spin = 0; }
        else if (Tow is { } hands) { velocity = Vector3.MoveTowards(velocity, hands, 1.1f * h); spin *= 1 - 3 * h; }
        else { velocity += force / Mass * h; spin += torque / Inertia * h; }

        // The shore: it takes the way off going up, lets go easily coming down, and nothing drives the hull far up it.
        if (Aground > 0 && !Held && Tow == null)
        {
            float grip = Mathf.Clamp01(Aground / 0.08f);
            var slope = Uphill(now.at);
            bool up = Vector3.Dot(velocity, slope) > 0;
            velocity = Vector3.MoveTowards(velocity, Vector3.zero, grip * (up ? 3 : 0.15f) * h);
            spin = Mathf.MoveTowards(spin, 0, grip * (up ? 2 : 0.1f) * h);
        }
        if (!Held)
        {
            var to = now.at + velocity * h;
            float most = Mathf.Max(0.3f, Aground);
            if (Contact(to, yaw) > most)
            {
                var slope = Uphill(now.at);
                velocity -= slope * Mathf.Max(0, Vector3.Dot(velocity, slope));
                to = now.at + velocity * h;
                if (Contact(to, yaw) > most + 0.002f) { velocity = Vector3.zero; to = now.at; }
            }
            float turned = yaw + spin * Mathf.Rad2Deg * h;
            if (Contact(to, turned) > most + 0.002f) spin = 0; else yaw = turned;
            now.at = to;
        }

        // It rides the water like a cork in honey: the waves lift and tilt it, the crew and the strokes rock it, the ground holds it still.
        Support(out float highWant, out float pitchWant, out float rollWant);
        float still = Mathf.Clamp01(Aground / 0.05f);
        rollWant += Lean * (1 - still);
        pitchWant -= driven * 0.012f * (1 - still);
        void Spring(ref float value, ref float speed, float want, float quick, float damp)
        {
            damp = Mathf.Lerp(damp, 1, still);
            speed += ((want - value) * quick * quick - speed * 2 * damp * quick) * h;
            value += speed * h;
        }
        Spring(ref height, ref rise, highWant, 6, 0.6f);
        Spring(ref pitch, ref pitching, pitchWant, 5, 0.35f);
        Spring(ref roll, ref rolling, rollWant, 4.2f, 0.16f);
        roll = Mathf.Clamp(roll, -14, 14);
        pitch = Mathf.Clamp(pitch, -20, 20);
        now = (new Vector3(now.at.x, height, now.at.z), Attitude);
    }

    float Contact(Vector3 at, float heading)
    {
        float most = -9;
        var level = Quaternion.Euler(0, heading, 0);
        for (int i = 0; i < 3; i++)
        {
            var p = Points[i];
            most = Mathf.Max(most, Ground(at + level * new Vector3(p.x, 0, p.z)) - p.y - Water[i]);
        }
        return most;
    }

    /// Level direction in which the ground under the hull rises.
    public Vector3 Uphill(Vector3 at)
    {
        const float d = 1.2f;
        var slope = new Vector3(Ground(at + Vector3.right * d) - Ground(at - Vector3.right * d), 0, Ground(at + Vector3.forward * d) - Ground(at - Vector3.forward * d));
        return slope.sqrMagnitude < 1e-8f ? Vector3.zero : slope.normalized;
    }

    void Support(out float high, out float nose, out float list)
    {
        var level = Quaternion.Euler(0, yaw, 0);
        Span<float> on = stackalloc float[5], bed = stackalloc float[5];
        Aground = -9;
        for (int i = 0; i < 5; i++)
        {
            var p = Points[i];
            float water = Water[i] + (Crew ? 0 : 0.035f), ground = Ground(now.at + level * new Vector3(p.x, 0, p.z)) - p.y;
            if (i < 3) Aground = Mathf.Max(Aground, ground - water);
            (on[i], bed[i]) = (Mathf.Max(water, ground), ground);
        }
        // What the ground carries at one end the water no longer does: the other end goes down by half of what this one is lifted. Lifted level, a boat drawn up hung over the shallows.
        float stern = on[2] - Water[2] - (Crew ? 0 : 0.035f), bow = on[0] - Water[0] - (Crew ? 0 : 0.035f);
        on[0] = Mathf.Max(bed[0], on[0] - 0.5f * Mathf.Min(stern, 0.12f));
        on[2] = Mathf.Max(bed[2], on[2] - 0.5f * Mathf.Min(bow, 0.12f));
        high = Mathf.Max((on[0] + on[2]) / 2, on[1]);
        nose = Mathf.Atan2(on[0] - on[2], Points[0].z - Points[2].z) * Mathf.Rad2Deg;
        list = Mathf.Atan2(on[3] - on[4], 1) * Mathf.Rad2Deg;
        if (Held) list += (bed[3] < bed[4] ? -5 : 5) * Mathf.Clamp01(Aground / 0.08f); // left on its keel it falls to one side until the planks lie on the stones
    }

    // ---- the stroke: both hands keep one time, each oar has its own way

    void Go(Beat next)
    {
        Now = next; phase = 0;
        foreach (var o in Oars) o.from = o.Sweep;
        if (next == Beat.Return) { Oars[0].Command = wanted0; Oars[1].Command = wanted1; }
        Began?.Invoke(next);
    }

    public void Still() { wanted0 = wanted1 = 0; if (Now != Beat.Rest) Go(Beat.Rest); }

    void Stroke(float h)
    {
        bool any = wanted0 != 0 || wanted1 != 0;
        switch (Now)
        {
            case Beat.Rest:
                foreach (var o in Oars) { o.Sweep = Mathf.MoveTowards(o.Sweep, 0, 0.7f * h); o.Dip = Mathf.MoveTowards(o.Dip, 0, 4 * h); o.Feather = Mathf.MoveTowards(o.Feather, 1, 3 * h); }
                if (any && Oars[0].Dip == 0) Go(Beat.Return);
                break;
            case Beat.Return:
                phase += h / 0.95f;
                foreach (var o in Oars)
                {
                    o.Sweep = Mathf.Lerp(o.from, Reach * o.Command, Mathf.SmoothStep(0, 1, phase));
                    o.Feather = phase < 0.7f ? Mathf.MoveTowards(o.Feather, 1, 4 * h) : Mathf.MoveTowards(o.Feather, 0, 4.5f * h);
                }
                if (!any && phase < 0.5f) Go(Beat.Rest);
                else if (phase >= 1) Go(Beat.Catch);
                break;
            case Beat.Catch:
                phase += h / 0.24f;
                foreach (var o in Oars) if (o.Command != 0) { o.Dip = Mathf.SmoothStep(0, 1, phase); o.Feather = 0; }
                if (phase >= 1) Go(Beat.Drive);
                break;
            case Beat.Drive:
                // The arms give a steady push: how fast the blades go through the arc depends on how fast the water already passes them.
                float pace = 0, hands = 0;
                for (int i = 0; i < 2; i++)
                {
                    var o = Oars[i];
                    if (o.Command == 0) continue;
                    float x = (i == 0 ? -1 : 1) * (LockX + Blade), passing = (Speed - spin * x) * Mathf.Sign(o.Command);
                    pace += Mathf.Max(0.5f, passing + Slip * Firm) * Mathf.Abs(o.Command); hands += o.Command * o.Command;
                }
                float ease = Mathf.Min(1, 0.25f + phase * 6) * Mathf.Min(1, 0.35f + (1 - phase) * 5);
                phase += h * Mathf.Min(hands > 0 ? pace / hands : 1, 3) * ease / (2 * Reach * Blade);
                foreach (var o in Oars) o.Sweep = Mathf.Lerp(o.from, -o.from, phase);
                if (phase >= 1) Go(Beat.Lift);
                break;
            case Beat.Lift:
                phase += h / 0.26f;
                foreach (var o in Oars) { o.Dip = Mathf.Min(o.Dip, 1 - Mathf.SmoothStep(0, 1, phase)); if (phase > 0.4f) o.Feather = Mathf.MoveTowards(o.Feather, 1, 4 * h); }
                if (phase >= 1) Go(any ? Beat.Return : Beat.Rest);
                break;
        }

        for (int i = 0; i < 2; i++)
        {
            var o = Oars[i];
            float swing = (o.Sweep - o.stroke) / h * Blade * Mathf.Cos(o.Sweep);
            o.stroke = o.Sweep;
            float x = (i == 0 ? -1 : 1) * (LockX + Blade), through = Speed - spin * x + swing;
            o.Load = o.Dip < 0.3f ? 0 : -BladeDrag * through * Mathf.Abs(through) * o.Dip * (1 - 0.9f * o.Feather);
        }
    }
}
