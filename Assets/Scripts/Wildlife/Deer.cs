using System.Collections.Generic;
using UnityEngine;

/// A stag and two hinds at the edge of the wood at dawn and dusk. They share their fear.
public class Herd : Creature
{
    public readonly List<Deer> deer = new();
    readonly List<int> near = new();
    float wait = 2;

    public override void Tick(float dt)
    {
        float hour = Mathf.Max(Wildlife.During(4.8f, 8), Wildlife.During(17.3f, 20.6f));
        if (deer.Count == 0)
        {
            if (hour < 0.5f || (wait -= dt) > 0) return;
            wait = 3;
            if (w.Hidden(50, 105, Edge) is Vector3 spot) { Settle(spot); wait = 90; }
            return;
        }
        float most = 0;
        foreach (var d in deer) { d.Tick(dt); most = Mathf.Max(most, d.Fear); }
        // One that bolts takes the others along a moment later.
        if (most > 1) foreach (var d in deer) d.Hear(dt);
        for (int i = deer.Count - 1; i >= 0; i--)
        {
            float away = Flat(deer[i].Place, w.Feet);
            if (away < 300 && (away < 140 && hour > 0 || w.InView(deer[i].Place + Vector3.up, 2)) && w.Inside(deer[i].Place, 20)) continue;
            Wildlife.Discard(deer[i].Body.gameObject);
            deer.RemoveAt(i);
        }
    }

    bool Edge(Vector3 p)
    {
        if (p.y < 2.5f || w.Slope(p) > 0.3f) return false;
        w.Woods.Near(p, 22, near);
        int trees = 0;
        foreach (int i in near) { if (w.Woods.IsTree(i)) trees++; if (Flat(w.Woods.At(i), p) < 3) return false; }
        return Wildlife.Raining ? trees > 11 : trees is > 3 and < 22; // out of the rain, deeper in
    }

    public void Settle(Vector3 spot)
    {
        for (int i = 0; i < 3; i++)
            deer.Add(new Deer(w, deer, i == 0 ? w.stag : w.hind, spot + Quaternion.Euler(0, i * 130 + Random.value * 40, 0) * Vector3.forward * (i * 2.8f), i == 0 ? 1.08f : 1.02f - i * 0.05f));
    }

    public override void Startle(Vector3 where, float reach) { foreach (var d in deer) if (Flat(d.Place, where) < reach * 5) d.Fear += 0.4f; }
}

public class Deer
{
    /// Hoof falls: how long a stride takes, how much of it each foot stands, and when each foot lands (left fore, right fore, left hind, right hind).
    static readonly float[] Speeds = { 0.35f, 1.3f, 2.2f, 3.2f, 6.5f, 10 }, Stride = { 1.35f, 0.86f, 0.62f, 0.5f, 0.43f, 0.46f }, Stand = { 0.74f, 0.6f, 0.48f, 0.4f, 0.24f, 0.155f };
    static readonly float[][] Lands = { new[] { 0.25f, 0.25f, 0.45f, 0.5f, 0.5f, 0.5f }, new[] { 0.75f, 0.75f, 0.95f, 1, 0.75f, 0.59f }, new[] { 1, 1, 1, 1, 0.94f, 0.88f }, new[] { 0.5f, 0.5f, 0.5f, 0.5f, 0.75f, 0.96f } };
    static readonly Vector3 Nose = new(0, 0.94f, 0.685f);

    class Foot
    {
        public int top, mid, low, hoof;
        public Vector3 tip, at, from; // `from` is seen from the body
        public bool down = true, done, far; // `far`: the leg can no longer reach where the hoof stands
        public float swing, plant, heel;
    }

    readonly Wildlife w;
    readonly List<Deer> herd;
    readonly float size, seed = Random.value * 100;
    readonly Foot[] feet = new Foot[4];
    readonly int pelvis, spine1, spine2, chest, neck1, neck2, neck3, head, jaw, tail, earL, earR, scapulaL, scapulaR;
    readonly List<int> near = new();
    public readonly Rig Body;

    Vector3 place;
    float yaw, speed, want, phase, clock, drop, bend, graze, down, alert, lookYaw, lookPitch, steer, steerWait, tilt, lean, flag, ear, stamp;
    float wait, heading, calm, spin;

    /// Above 0.25 it looks up, above 1 it runs.
    public float Fear;
    public bool Fleeing { get; private set; }
    public Vector3 Place => place;
    public float Speed => speed;

    public Deer(Wildlife world, List<Deer> mates, Rig kind, Vector3 at, float big)
    {
        w = world; herd = mates; size = big;
        Body = w.Make(kind, big);
        yaw = heading = Random.value * 360;
        place = w.OnGround(at);
        wait = Random.Range(2f, 8f);
        down = graze = 0.8f; calm = 9;
        int J(string n) => Body[n];
        pelvis = J("pelvis"); spine1 = J("spine1"); spine2 = J("spine2"); chest = J("chest"); neck1 = J("neck1"); neck2 = J("neck2"); neck3 = J("neck3"); head = J("head"); jaw = J("jaw"); tail = J("tail");
        earL = J("earL"); earR = J("earR"); scapulaL = J("scapulaL"); scapulaR = J("scapulaR");
        for (int i = 0; i < 4; i++)
        {
            string s = i % 2 == 0 ? "L" : "R";
            var f = feet[i] = i < 2 ? new Foot { top = J("humerus" + s), mid = J("radius" + s), low = J("cannon" + s), hoof = J("hoof" + s) } : new Foot { top = J("femur" + s), mid = J("tibia" + s), low = J("hock" + s), hoof = J("toe" + s) };
            // The tip of the hoof is 5 cm ahead of the fetlock and on the ground.
            f.tip = Body.at[f.hoof] + new Vector3(0, -Body.at[f.hoof].y, 0.05f);
        }
        Stance(0);
        foreach (var f in feet) f.at = w.OnGround(Body.transform.TransformPoint(f.tip));
        Tick(0.001f);
    }

    /// Each hoof as it is drawn, for checking that a standing one stays where it is.
    public IEnumerable<(bool down, float age, Vector3 at)> Holds()
    {
        foreach (var f in feet) yield return (f.down, f.plant, Body.World(f.hoof, f.tip));
    }

    /// True in the frame before a hoof comes off the ground because the body has moved on.
    public bool Leaving(int foot) => feet[foot].far;

    public void Hear(float dt) { if (!Fleeing) Fear = Mathf.Max(Fear, 0.5f) + dt * Random.Range(1f, 5f); }

    void Sense(float dt)
    {
        var to = place - w.Feet; to.y = 0;
        float away = to.magnitude;
        // Someone still is hard to notice; scent carries down the wind.
        float scent = Vector3.Dot(to / Mathf.Max(away, 0.1f), w.Breeze.normalized);
        float reach = (w.pace < 0.3f ? 20 : 34 + w.pace * 6) * (1 + 0.45f * scent);
        if (away < reach) { Fear += dt * (0.12f + 1.6f * Mathf.Pow(1 - away / reach, 2)) * (w.pace < 0.3f ? 0.4f : 1); calm = 0; }
        else calm += dt;
        if (away < 9 + w.pace * 1.5f) Fear = Mathf.Max(Fear, 1.2f);
        if (calm > 4) Fear = Mathf.Max(0, Fear - dt * (Fleeing ? 0.05f : 0.09f));
        Fear = Mathf.Min(Fear, 1.6f);
        if (Fear > 1 && !Fleeing) { Fleeing = true; steerWait = 0; Wildlife.Say(WildSound.DeerAlarm, place + Vector3.up, 0.8f); }
        if (Fleeing && Fear < 0.5f) { Fleeing = false; want = 0; wait = 4; }
    }

    void Choose(float dt)
    {
        var from = place - w.Feet; from.y = 0;
        if (Fleeing)
        {
            want = Mathf.Lerp(10.5f, 4, Mathf.InverseLerp(70, 130, from.magnitude));
            if ((steerWait -= dt) < 0) { steerWait = 0.2f; heading = Way(Mathf.Atan2(from.x, from.z) * Mathf.Rad2Deg, 100, 16); }
            graze = 0; alert = Mathf.MoveTowards(alert, 0.2f, dt * 2);
            return;
        }
        if (Fear > 0.22f)
        {
            // Head up, facing whatever it is, ready to go.
            want = 0; graze = 0; alert = Mathf.MoveTowards(alert, 1, dt * 3);
            float to = Mathf.Atan2(-from.x, -from.z) * Mathf.Rad2Deg;
            if (Mathf.Abs(Mathf.DeltaAngle(yaw, to)) > 100) heading = Mathf.MoveTowardsAngle(yaw, to, 45);
            wait = Mathf.Max(wait, 2.5f);
            if (Fear > 0.6f && (stamp -= dt) < 0) { stamp = Random.Range(2f, 4f); feet[Random.Range(0, 2)].done = false; Lift(feet[Random.Range(0, 2)]); Wildlife.Say(WildSound.Hoof, place, 0.6f); }
            return;
        }
        alert = Mathf.MoveTowards(alert, 0, dt * 0.7f);
        if (want > 0) foreach (var mate in herd) { var to = mate.place - place; if (mate != this && to.magnitude < 2.1f && Vector3.Dot(to, Quaternion.Euler(0, yaw, 0) * Vector3.forward) > 0.6f) want = 0; }
        if ((wait -= dt) > 0) return;
        float roll = Random.value;
        if (want > 0) { want = 0; graze = roll < 0.85f ? 1 : 0; wait = Random.Range(5f, 14f); }
        else if (roll < 0.6f) { want = graze > 0.5f ? 0.35f : 1.1f; heading = Way((Wildlife.Raining ? Thickest() : yaw) + Random.Range(-50f, 50f), 60, 4); wait = Random.Range(1.5f, 4f); }
        else if (roll < 0.8f) { graze = 0; alert = 0.5f; spin = Random.Range(-70f, 70f); wait = Random.Range(2f, 5f); }
        else { graze = 1; wait = Random.Range(4f, 10f); }
    }

    /// Towards the closest stand of trees; in one already, anywhere.
    float Thickest()
    {
        w.Woods.Near(place, 9, near);
        if (near.Count > 4) return yaw;
        w.Woods.Near(place, 32, near);
        var pull = Vector3.zero;
        foreach (int i in near) if (w.Woods.IsTree(i)) { var to = Level(w.Woods.At(i) - place); pull += to / Mathf.Max(to.sqrMagnitude, 4); }
        return pull == Vector3.zero ? yaw : Mathf.Atan2(pull.x, pull.z) * Mathf.Rad2Deg;
    }

    /// The direction nearest to `wish` that is clear of trunks, water and steep ground.
    float Way(float wish, float spread, float ahead)
    {
        w.Woods.Near(place, ahead + 2, near);
        float best = float.MaxValue, pick = wish;
        for (float off = -spread; off <= spread; off += spread / 7)
        {
            var d = Quaternion.Euler(0, wish + off, 0) * Vector3.forward;
            float cost = Mathf.Abs(off) * 0.012f + Mathf.Abs(Mathf.DeltaAngle(yaw, wish + off)) * 0.008f;
            foreach (int i in near)
            {
                var to = w.Woods.At(i) - place;
                float along = Vector3.Dot(to, d), side = Mathf.Abs(to.x * d.z - to.z * d.x);
                if (along > 0 && side < 1.3f) cost += 3 * (1 - side / 1.3f) * (1.2f - along / (ahead + 2)) + 0.3f;
            }
            foreach (var mate in herd)
            {
                var to = mate.place - place;
                float along = Vector3.Dot(to, d), side = Mathf.Abs(to.x * d.z - to.z * d.x);
                if (mate != this && along > -0.5f && along < 5 && side < 1.5f) cost += 2.5f * (1.5f - side);
            }
            float here = w.GroundAt(place), there = w.GroundAt(place + d * ahead);
            if (there < 0.6f || w.GroundAt(place + d * ahead * 0.5f) < 0.6f) cost += 20;
            cost += Mathf.Max(0, Mathf.Abs(there - here) / ahead - 0.3f) * 6;
            if (cost < best) { best = cost; pick = wish + off; }
        }
        return pick;
    }

    static float At(float[] table, float v)
    {
        for (int i = 1; i < Speeds.Length; i++) if (v < Speeds[i]) return Mathf.Lerp(table[i - 1], table[i], Mathf.InverseLerp(Speeds[i - 1], Speeds[i], v));
        return table[^1];
    }

    void Stance(float dt)
    {
        var flat = Quaternion.Euler(0, yaw, 0);
        // Lie along the slope between fore and hind feet.
        float fore = w.GroundAt(place + flat * Vector3.forward * 0.12f * size), hind = w.GroundAt(place - flat * Vector3.forward * 0.58f * size);
        float left = w.GroundAt(place - flat * Vector3.right * 0.3f), right = w.GroundAt(place + flat * Vector3.right * 0.3f);
        float k = dt > 0.01f ? 1 - Mathf.Exp(-12 * dt) : 1;
        tilt = Mathf.Lerp(tilt, Mathf.Atan2(fore - hind, 0.7f * size) * Mathf.Rad2Deg, k);
        lean = Mathf.Lerp(lean, Mathf.Atan2(right - left, 0.6f) * Mathf.Rad2Deg * 0.5f, k);
        place.y = Mathf.Lerp(dt > 0.01f ? place.y : fore, fore, k);
        Body.transform.SetPositionAndRotation(place, flat * Quaternion.Euler(-tilt, 0, lean));
    }

    void Lift(Foot f) { if (!f.down) return; f.down = false; f.from = Body.transform.InverseTransformPoint(f.at); f.swing = 0; f.done = true; }

    public void Tick(float dt)
    {
        clock += dt;
        Sense(dt);
        Choose(dt);

        speed = Mathf.MoveTowards(speed, want, (Fleeing ? 8 : want > speed ? 1.2f : 1.6f + speed) * dt);
        float turnRate = Mathf.Lerp(40, 130, speed / 6);
        float before = yaw;
        if (speed > 0.1f || Mathf.Abs(Mathf.DeltaAngle(yaw, heading)) > 12) yaw = Mathf.MoveTowardsAngle(yaw, heading, turnRate * dt);
        float turning = dt > 0 ? Mathf.DeltaAngle(before, yaw) / dt : 0;
        steer = Mathf.Lerp(steer, turning, 1 - Mathf.Exp(-6 * dt));
        place += Quaternion.Euler(0, yaw, 0) * Vector3.forward * speed * dt;
        Stance(dt);

        float stride = At(Stride, speed), stand = At(Stand, speed), run = Mathf.InverseLerp(4, 9, speed);
        bool moving = speed > 0.05f;
        if (moving) phase = Mathf.Repeat(phase + dt / stride, 1);
        Step(dt, stride, stand, moving, turning, run);
        Pose(dt, stand, run, moving);
    }

    void Step(float dt, float stride, float stand, bool moving, float turning, float run)
    {
        // Standing, only the foot that is furthest out of place moves.
        Foot worst = null; float most = 0.12f * size;
        if (!moving) foreach (var f in feet) { if (!f.down) { worst = null; break; } float off = Vector3.Distance(Level(f.at), Level(Body.transform.TransformPoint(f.tip))); if (off > most) { most = off; worst = f; } }
        for (int i = 0; i < 4; i++)
        {
            var f = feet[i];
            float p = Mathf.Repeat(phase - At(Lands[i], speed), 1);
            if (p < stand) f.done = false;
            var home = Body.transform.TransformPoint(f.tip);
            if (f.down)
            {
                f.plant = moving ? Mathf.Clamp01(p / stand) : Mathf.MoveTowards(f.plant, 0, dt * 2);
                if (f.far || moving ? f.far || p >= stand && !f.done || Vector3.Distance(Level(f.at), Level(home)) > 0.6f * size : f == worst) Lift(f);
                else continue;
            }
            float air = moving ? Mathf.Max(0.16f, (1 - stand) * stride) : 0.26f;
            f.swing += dt / air;
            float left = Mathf.Max(0, 1 - f.swing) * air;
            // Where the body will be when this foot comes down. A fore leg reaches back better than ahead, because the hoof can roll onto its toe.
            float reach = speed * stand * stride * (i < 2 ? 0.36f : 0.46f);
            var ahead = Quaternion.Euler(0, yaw + turning * left * 0.6f, 0);
            var land = place + ahead * Vector3.forward * (speed * left + reach) + ahead * new Vector3(f.tip.x * (1 - run * 0.35f), 0, f.tip.z) * size;
            land.y = w.GroundAt(land);
            if (f.swing >= 1)
            {
                f.down = true; f.at = land; f.plant = 0;
                Wildlife.Say(WildSound.Hoof, land, Mathf.Lerp(0.12f, 1, speed / 9));
                continue;
            }
            // Seen from the body the foot swings from its last hold to the next one.
            float s = f.swing * f.swing * (3 - 2 * f.swing);
            f.at = Body.transform.TransformPoint(Vector3.Lerp(f.from, f.tip + Vector3.forward * (reach / size), s));
            float lift = Mathf.Lerp(0.07f, 0.2f, run) * size * (moving ? Mathf.Clamp01(0.5f + speed) : 0.7f);
            f.at.y = Mathf.Max(f.at.y, w.GroundAt(f.at)) + lift * Mathf.Sin(Mathf.PI * Mathf.Pow(f.swing, 0.8f));
        }
    }

    static Vector3 Level(Vector3 v) => new(v.x, 0, v.z);
    static Quaternion Nod(float down) => Quaternion.Euler(down, 0, 0);
    static float Bump(float a, float b, float v) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, v));

    void Pose(float dt, float stand, float run, bool moving)
    {
        var r = Body;
        r.Clear();
        float round = phase * Mathf.PI * 2, walk = moving ? Mathf.Clamp01(speed * 1.5f) * (1 - run) : 0;
        float breath = Mathf.Sin(clock * (1.3f + 3 * run) + seed);
        // Bounding: the hind feet throw the body up, it hangs, and the fore feet catch it.
        float hang = Mathf.Cos(round - 0.3f * Mathf.PI * 2), rear = Mathf.Cos(round - 0.06f * Mathf.PI * 2);
        float bob = run * (0.09f * hang + 0.015f) - walk * 0.012f * Mathf.Cos(round * 2);
        down = Mathf.MoveTowards(down, graze, dt * (graze > down ? 0.75f : Fear > 0.22f ? 2.4f : 0.9f));
        float eat = Mathf.SmoothStep(0, 1, down);
        r.shift = new Vector3(walk * 0.008f * Mathf.Sin(round), bob - drop - 0.05f * eat, 0);

        float sway = Mathf.Clamp(steer * 0.05f, -9, 9), tuck = Mathf.Cos(round - 0.82f * Mathf.PI * 2);
        r.Set(pelvis, Quaternion.Euler(run * (-5.5f * rear + 4 * tuck) + 1.5f * eat, -sway * 0.5f, walk * 1.6f * Mathf.Sin(round) + steer * 0.05f * run));
        r.Set(spine1, Quaternion.Euler(run * 11 * -tuck, sway * 0.5f, 0));
        r.Set(spine2, Quaternion.Euler(run * 11 * -tuck + 1.5f * eat, sway * 0.5f, 0));
        r.Set(chest, Quaternion.Euler(run * 5 * rear + 10 * eat + 0.25f * breath, sway * 0.5f, -walk * 1.6f * Mathf.Sin(round)));

        float worst = 0;
        for (int i = 0; i < 4; i++)
        {
            var f = feet[i];
            var tip = r.transform.InverseTransformPoint(f.at);
            if (i < 2)
            {
                // The shoulder blade slides with the leg.
                int blade = i == 0 ? scapulaL : scapulaR;
                r.Set(blade, Nod(Mathf.Clamp((r.at[f.hoof].z - tip.z) * 45, -24, 26)));
                r.Set(f.top, Quaternion.identity);
            }
            else r.Set(f.top, Quaternion.identity);
            // The slower the step, the less the hoof folds under: standing, he set his feet like one walking on his ankles.
            float fold = Mathf.Lerp(28, 78, speed / 1.3f), heel = f.down ? f.heel = 52 * Bump(0.55f, 1, f.plant) : f.swing < 0.35f ? Mathf.Lerp(f.heel, fold, f.swing / 0.35f) : Mathf.Lerp(fold, -6, Bump(0.35f, 0.95f, f.swing));
            var tilted = Nod(heel);
            var goal = tip + tilted * (r.at[f.hoof] - f.tip);
            float over = r.Reach(f.top, f.mid, f.low, r.at[f.hoof], goal, Quaternion.identity);
            if (f.down && over > 0)
            {
                // Rising further onto the toe buys a few centimetres before the hoof has to leave the ground.
                for (int k = 0; k < 5 && over > 0.002f; k++) { heel += 9; tilted = Nod(heel); r.Set(f.top, Quaternion.identity); over = r.Reach(f.top, f.mid, f.low, r.at[f.hoof], tip + tilted * (r.at[f.hoof] - f.tip), Quaternion.identity); }
                worst = Mathf.Max(worst, over);
            }
            f.far = f.down && over > 0.004f && tip.z < f.tip.z;
            r.Set(f.hoof, Quaternion.identity);
            r.SetAll(f.hoof, tilted);
        }
        drop = Mathf.Lerp(drop, Mathf.Min(drop + worst, Mathf.Lerp(0.16f, 0.07f, run)), 1 - Mathf.Exp(-25 * dt));
        if (worst <= 0) drop = Mathf.Max(0, drop - dt * 0.12f);

        Head(dt, run, walk, round, eat);
        r.Apply();
        r.bones[neck2].position = r.transform.TransformPoint(r.now[neck2]); r.bones[neck3].position = r.transform.TransformPoint(r.now[neck3]); r.bones[head].position = r.transform.TransformPoint(r.now[head]);
    }

    void Head(float dt, float run, float walk, float round, float eat)
    {
        var r = Body;
        float yawTo = spin * (1 - eat), pitchTo = 0;
        if (Fear > 0.22f && !Fleeing)
        {
            var to = Quaternion.Inverse(Quaternion.Euler(0, yaw, 0)) * (w.Feet + Vector3.up * 1.5f - (place + Vector3.up));
            yawTo = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -105, 105);
            pitchTo = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
        }
        else if (alert < 0.05f) spin = 0;
        if (Fleeing) yawTo = Mathf.Clamp(steer * 0.2f, -25, 25);
        lookYaw = Mathf.Lerp(lookYaw, yawTo, 1 - Mathf.Exp(-(Fear > 0.22f ? 6 : 2.2f) * dt));
        lookPitch = Mathf.Lerp(lookPitch, pitchTo, 1 - Mathf.Exp(-4 * dt));
        float tear = eat > 0.8f ? Mathf.PerlinNoise(clock * 0.8f, seed) * 10 - 5 : 0, side = eat * 16 * Mathf.Sin(clock * 0.31f + seed);
        float nod = walk * 2.5f * Mathf.Sin(round * 2), up = alert * (1 - eat), q = lookYaw;

        Quaternion Part(float share, float down_, float raise, float gallop) => Quaternion.Euler(0, q * share + side * 0.3f, 0) * Nod((down_ + bend * 0.33f) * eat - raise * up + gallop * run + nod * 0.5f);
        // Grazing, the neck slopes forward from the withers and stretches, the muzzle stands upright in the grass; without the stretch it hung down like a tube and ended above it.
        r.longer[neck2] = r.longer[neck3] = r.longer[head] = 1 + 0.35f * eat;
        r.Set(neck1, Part(0.22f, 58, 9, 9 + 5 * Mathf.Cos(round)));
        r.Set(neck2, Part(0.24f, 30, 8, 6));
        r.Set(neck3, Part(0.24f, 12, 5, 2));
        r.Set(head, Quaternion.Euler(0, q * 0.3f, 0) * Nod((-51 - bend * 0.8f) * eat + 17 * up - 15 * run - nod + tear + lookPitch * (1 - eat)));
        // The neck keeps the mouth at the grass, whatever the slope.
        var nose = r.World(head, Nose);
        if (eat > 0.5f) bend = Mathf.Clamp(bend + Mathf.Clamp(nose.y - w.GroundAt(nose) - 0.015f, -0.1f, 0.1f) * 160 * dt, -40, 40);

        float chew = eat > 0.9f ? Mathf.Max(0, Mathf.Sin(clock * 11)) * 6 : Fear < 0.2f && Mathf.PerlinNoise(seed, clock * 0.1f) > 0.45f ? (1 + Mathf.Sin(clock * 9)) * 2.5f : run * 3;
        r.Set(jaw, Nod(chew));
        ear += dt;
        float turnL = Mathf.PerlinNoise(seed + 5, clock * 0.5f) * 70 - 35, turnR = Mathf.PerlinNoise(seed + 9, clock * 0.5f) * 70 - 35;
        turnL = Mathf.Lerp(turnL, 25, alert); turnR = Mathf.Lerp(turnR, -25, alert);
        float flick = Mathf.PerlinNoise(seed + 3, clock * 0.9f) > 0.72f ? Mathf.Sin(clock * 34) * 16 : 0;
        r.Set(earL, Quaternion.Euler(0, -turnL - run * 50, 8 * alert + flick)); r.Set(earR, Quaternion.Euler(0, -turnR + run * 50, -8 * alert - flick * 0.4f));
        flag = Mathf.MoveTowards(flag, Fleeing ? 1 : Fear > 0.6f ? 0.5f : 0, dt * 3);
        float wag = Mathf.PerlinNoise(seed + 7, clock * 0.4f) > 0.62f ? Mathf.Sin(clock * 16) * 18 : 0;
        r.Set(tail, Quaternion.Euler(Mathf.Lerp(-38, -24, flag), wag * (1 - flag) + flag * run * 14 * Mathf.Sin(clock * 15), 0));
    }
}
