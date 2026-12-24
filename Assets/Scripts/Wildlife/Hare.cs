using System.Collections.Generic;
using UnityEngine;

/// One hare: feeds with its mouth in the grass, sits and looks round, rears up to listen, and is gone in zigzags when someone comes near.
public class Hare : Creature
{
    public Rig body;
    public Vector3 at;
    public float speed, fear;
    readonly Quaternion[][] run = new Quaternion[10][], bound = new Quaternion[10][]; // hopping, and stretched out at full speed
    readonly float[] height = new float[10], rise = new float[10];
    Quaternion[] seat, feed;
    float low, lowFeeding;
    readonly List<int> near = new();
    float wait = 5, yaw, yawTo, phase, want, sit, up, upTo, dash, dodge, tilt, seed, step;
    int chest, neck, head, earL, earR, armL, armR, spine1, spine2, pelvis;

    public override void Tick(float dt)
    {
        if (!body)
        {
            if ((wait -= dt) > 0) return;
            wait = 4;
            if (Mathf.Max(Wildlife.During(5, 10), Wildlife.During(15.5f, 21)) > 0.5f && w.Hidden(16, 42, Open) is Vector3 p) Settle(p);
            return;
        }
        float away = Flat(at, w.Feet);
        if (away > 75 && !w.InView(at, 0.5f) || away > 130) { Wildlife.Discard(body.gameObject); body = null; wait = 60; return; }

        float reach = w.pace < 0.3f ? 5 : 8 + w.pace * 1.6f;
        fear = Mathf.Clamp(fear + (away < reach ? 2.5f : away < reach * 1.8f ? 0.3f : -0.12f) * dt, 0, 1.3f);
        if (fear > 1)
        {
            want = 9; upTo = 0;
            if ((dodge -= dt) < 0)
            {
                dodge = Random.Range(0.35f, 0.9f);
                var from = Level(at - w.Feet);
                yawTo = Clear(Mathf.Atan2(from.x, from.z) * Mathf.Rad2Deg + Random.Range(-48f, 48f));
            }
        }
        else
        {
            if (want > 2) want = fear > 0.6f ? want : 0;
            if (fear > 0.25f) { want = want > 2 ? want : 0; upTo = 1; dash = 2; }
            else if ((dash -= dt) < 0)
            {
                dash = Random.Range(1.5f, 6);
                float roll = Random.value;
                upTo = roll < 0.35f ? 0.5f : 0; // 0 feeds, 0.5 sits, 1 rears up
                want = roll > 0.6f ? 1.5f : 0;
                if (want > 0) { dash = Random.Range(0.35f, 0.9f); yawTo = Clear(yaw + Random.Range(-70f, 70f)); }
            }
        }
        speed = Mathf.MoveTowards(speed, want, (want > 5 ? 22 : 9) * dt);
        yaw = Mathf.MoveTowardsAngle(yaw, yawTo, (speed > 0.2f ? 120 + speed * 28 : 0) * dt);
        at += Quaternion.Euler(0, yaw, 0) * Vector3.forward * speed * dt;
        // A hop covers more ground the faster it goes; phase 0.8 is the crouch it sits in.
        float hop = Mathf.Lerp(0.45f, 1.9f, speed / 9);
        bool running = speed > 0.15f;
        if (running) phase = Mathf.Repeat(phase + dt * speed / hop, 1); else if (Mathf.Abs(Mathf.DeltaAngle(phase * 360, 0.8f * 360)) > 12) phase = Mathf.Repeat(phase + dt * 1.8f, 1); else phase = 0.8f;
        step -= dt * speed / hop;
        if (step < 0 && running) { step = 1; Wildlife.Say(WildSound.HareRun, at, Mathf.Clamp01(speed / 8)); }
        Pose(dt);
    }

    float Clear(float wish)
    {
        w.Woods.Near(at, 9, near);
        for (int k = 0; k < 9; k++)
        {
            float a = wish + (k % 2 == 0 ? 1 : -1) * (k + 1) / 2 * 22;
            var d = Quaternion.Euler(0, a, 0) * Vector3.forward;
            bool good = w.GroundAt(at + d * 8) > 0.7f && w.Slope(at + d * 5) < 0.8f;
            foreach (int i in near) { var to = w.Woods.At(i) - at; if (Vector3.Dot(to, d) > 0 && Mathf.Abs(to.x * d.z - to.z * d.x) < 0.6f) good = false; }
            if (good) return a;
        }
        return wish;
    }

    bool Open(Vector3 p)
    {
        if (p.y < 1.8f || w.Slope(p) > 0.35f) return false;
        w.Woods.Near(p, 14, near);
        int trees = 0;
        foreach (int i in near) { if (w.Woods.IsTree(i)) trees++; if (Flat(w.Woods.At(i), p) < 1.6f) return false; }
        return trees < 9;
    }

    public void Settle(Vector3 p)
    {
        body = w.Make(w.hare, Random.Range(0.95f, 1.08f));
        for (int i = 0; i < 10; i++) { var q = body.Find("run" + i); run[i] = q.turn; height[i] = q.move.y; q = body.Find("bound" + i) ?? q; bound[i] = q.turn; rise[i] = q.move.y; }
        { var q = body.Find("sit") ?? body.Find("run0"); /* a world built before has no such pose */ seat = q.turn; low = q.move.y; q = body.Find("feed") ?? q; feed = q.turn; lowFeeding = q.move.y; }
        int J(string n) => body[n];
        pelvis = J("pelvis"); spine1 = J("spine1"); spine2 = J("spine2"); chest = J("chest"); neck = J("neck"); head = J("head"); earL = J("earL"); earR = J("earR"); armL = J("armL"); armR = J("armR");
        at = p; yaw = yawTo = Random.value * 360; seed = Random.value * 100; fear = 0; speed = want = 0; phase = 0.8f; dash = 3;
        Pose(0.02f);
    }

    void Pose(float dt)
    {
        var r = body;
        float t = phase * 10, f = t - Mathf.Floor(t), time = w.Now;
        int a = (int)t % 10, b = (a + 1) % 10;
        float still = 1 - Mathf.Clamp01(speed / 0.8f);
        sit = Mathf.MoveTowards(sit, still, dt * 4); up = Mathf.Lerp(up, upTo * sit, 1 - Mathf.Exp(-7 * dt));
        float feeds = 1 - Mathf.Clamp01(up * 2), rears = Mathf.Max(0, up * 2 - 1);
        var flat = Quaternion.Euler(0, yaw, 0);
        float fore = w.GroundAt(at + flat * Vector3.forward * 0.15f), hind = w.GroundAt(at - flat * Vector3.forward * 0.15f);
        tilt = Mathf.Lerp(tilt, Mathf.Atan2(fore - hind, 0.3f) * Mathf.Rad2Deg, 1 - Mathf.Exp(-14 * dt));
        at.y = (fore + hind) / 2;
        r.Clear();
        float full = Mathf.InverseLerp(3, 7, speed);
        Quaternion Turn(int i) => Quaternion.Slerp(Quaternion.Slerp(Quaternion.Slerp(run[a][i], run[b][i], f), Quaternion.Slerp(bound[a][i], bound[b][i], f), full), Quaternion.Slerp(seat[i], feed[i], feeds), sit);
        // `height` sets the lowest paw on the ground; in a run it leaves it between the push (0.15) and the landing (0.55).
        r.shift = Vector3.up * (Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(height[a], height[b], f), Mathf.Lerp(rise[a], rise[b], f), full), Mathf.Lerp(low, lowFeeding, feeds), sit) + 0.1f * (1 - full) * Mathf.Clamp01(speed / 6) * Mathf.Max(0, Mathf.Sin((phase - 0.15f) / 0.4f * Mathf.PI)) * (phase is > 0.15f and < 0.55f ? 1 : 0));
        r.transform.SetPositionAndRotation(at, flat * Quaternion.Euler(-tilt, 0, 0));
        // Sitting up: the back rises from the haunches and the fore paws leave the ground.
        float laid = sit * feeds, chew = sit * (1 - rears) * Mathf.Max(0, Mathf.Sin(time * 13)) * 2, breath = Mathf.Sin(time * 5) * 0.8f * sit;
        float look = Wave(seed, time * 0.3f) * 45 * Mathf.Clamp01(up * 2);
        for (int i = 0; i < r.bones.Length; i++)
        {
            var q = Turn(i);
            int p = r.parents[i];
            var own = p < 0 ? q : Quaternion.Inverse(Turn(p)) * q;
            if (i == spine1) own = Quaternion.Euler(-16 * rears + breath, 0, 0) * own;
            else if (i == spine2) own = Quaternion.Euler(-16 * rears, 0, 0) * own;
            else if (i == chest) own = Quaternion.Euler(-12 * rears, 0, 0) * own;
            else if (i == neck) own = Quaternion.Euler(14 * rears, look * 0.5f, 0) * own;
            else if (i == head) own = Quaternion.Euler(20 * rears + chew, look * 0.5f, 0) * own;
            else if (i == armL || i == armR) own = Quaternion.Euler(48 * rears, 0, 0) * own; // reared up they hang before the chest
            else if (i == earL || i == earR) { float g = i == earL ? 1 : -1; own = Quaternion.Euler(-57 * Mathf.Clamp01(speed / 9) - 95 * laid, Wave(seed + g, time * 0.5f) * 24 * sit, 0) * own; }
            r.Set(i, own);
        }
        r.Apply();
    }
}
