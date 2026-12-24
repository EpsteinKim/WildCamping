using System;
using UnityEngine;

/// Lights the fire: down on a knee, a long match struck on its box, held under the logs until the kindling takes, shaken out and thrown into the fire.
/// Walking off or a second press of the key breaks it off.
public class Matches : Chore
{
    /// Their own z runs from the held end to the head and along the box, y is up to the rubbing strip.
    public Transform box, match;
    /// Stands on the match's head, a sheet that faces the eye.
    public Transform flame;
    public Light glow;

    /// For sound: the head goes over the strip and takes.
    public event Action Struck;

    const float Strikes = 1.05f, Takes = 1.17f, There = 2.05f, Catches = 2.2f, Lights = 2.9f, Out = 3.35f, Thrown = 3.45f, Long = 4.2f;
    const float Head = 0.092f, Strip = 0.0262f;
    // Before the eyes, the box in the left hand as a small fish lies in it, and the match held to its strip.
    static readonly Vector3 Before = new(-0.05f, -0.14f, 0.36f);
    static readonly Quaternion BoxTurn = Quaternion.LookRotation(new Vector3(0.72f, 0.3f, 0.55f), new Vector3(-0.42f, 0.86f, -0.2f)),
        MatchTurn = Quaternion.LookRotation(new Vector3(-0.72f, -0.42f, 0.5f), Vector3.up),
        Low = Quaternion.Euler(20, -35, 30); // with it the wrist is straight and the arm 10 cm over the stones, from every side

    HandHold onBox, onMatch, onAhead, round;
    Transform fingers; // where the match is while it is held: thrown, it leaves them
    Renderer stick;
    MaterialPropertyBlock block;
    Vector3 lean, kindling, tipWas;
    float t = -1, yaw, yawTo, pitch, pitchTo, crouch, ahead, size, back;
    bool sat, lit, still, broken;
    Vector3 thrown;
    Quaternion spin;

    public override bool Busy => t >= 0;
    public override string Offer(CampSpot spot) => t >= 0 && t < Lights && !broken ? "성냥을 그어 불을 붙이는 중" + (t > Takes && !lit ? "   E  그만두기" : "") : ""; // before that Camper says it, for it knows of the logs
    public override void Use(CampSpot spot) => broken |= !lit && t > Takes; // a key pressed again before the match burns is impatience, not a change of mind

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        block = new MaterialPropertyBlock();
        stick = match.GetComponentInChildren<Renderer>();
        onBox = HandHold.Across(box, new Vector3(0, -0.004f, 0.026f), 0.022f);
        fingers = new GameObject("Match hand").transform;
        fingers.SetParent(match.parent, false);
        // Struck, it is held as a hook is before the eyes: the tips come from below, with the thumb underneath.
        onMatch = HandHold.Pinch(fingers, new Vector3(0, 0, 0.012f), Vector3.forward, Quaternion.Inverse(MatchTurn) * HandHold.ThumbSide(1));
        // Under the wood it goes on ahead of the fingers: held across them, the elbow had to go under the ground.
        onAhead = HandHold.Pinch(fingers, new Vector3(0, 0, 0.012f), Quaternion.Euler(0, 37, 0) * Vector3.forward, Vector3.up, Grips.Line);
        round = new HandHold(box, Vector3.zero, new Vector3(0.3f, 0.92f, 0.1f), new Vector3(-0.93f, 0.33f, 0.1f), 0.042f); // as round a glass that the flame stands in
    }

    public void Light()
    {
        if (Busy) return;
        t = 0;
        (sat, walker.Seated, lit, still, broken, back) = (walker.Seated, true, false, false, false, 0); // the feet stay
        var hearth = camper.fire.transform.position;
        var from = Vector3.ProjectOnPlane(eye.position - hearth, Vector3.up).normalized;
        kindling = hearth + from * 0.18f + Vector3.up * 0.12f;
        // Where neither the flame nor the hand goes behind a log or into it: under one, the player saw only a sleeve and nothing catch.
        int least = 4;
        for (int k = 0; k < 27 && least > 0; k++)
        {
            int step = (k / 3 + 1) / 2 * (k / 3 % 2 == 0 ? 15 : -15);
            var there = hearth + Quaternion.Euler(0, step, 0) * from * (0.2f + 0.05f * (k % 3)) + Vector3.up * 0.1f;
            Vector3 head = there + from * 0.5f + Vector3.up * 0.78f, back = Quaternion.LookRotation(-from) * Low * Vector3.back;
            int hidden = 0;
            foreach (float along in new[] { 0, Head, Head + 0.1f }) if (camper.fire.Hides(head, there + back * along)) hidden++;
            if (hidden < least) (least, kindling) = (hidden, there);
        }
        // Down and forward until the arm reaches it, as in Forage.
        var to = kindling - eye.position;
        float flat = new Vector2(to.x, to.z).magnitude;
        (crouch, ahead, lean) = (Mathf.Clamp(-to.y - 0.78f, 0.05f, 1.1f), Mathf.Clamp(flat - 0.5f, 0, 0.9f), eye.localPosition);
        (yaw, pitch) = (transform.eulerAngles.y, walker.Pitch);
        yawTo = yaw + Mathf.DeltaAngle(yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
        pitchTo = Mathf.Atan2(-to.y - crouch, Mathf.Max(flat - ahead, 0.1f)) * Mathf.Rad2Deg - 6;
        block.Clear();
        stick.SetPropertyBlock(block);
        size = 0;
    }

    public override void Tick(float dt, Press press)
    {
        if (t < 0) return;
        // Only a step begun after the key breaks it off, not one still under way.
        still |= !press.leave;
        broken |= still && press.leave;
        float before = t;
        if (broken) back = Mathf.Min(1, back + dt / 0.45f); else t += dt;
        float hip = Mathf.SmoothStep(0, 1, back), down = Ease(0, 0.75f, t) * (1 - Ease(Long - 0.85f, Long, t)) * (1 - hip), turned = Ease(0, 0.7f, t) - Ease(0, 0.7f, before);
        // Only what is added each frame, so that the mouse stays free.
        transform.Rotate(0, Mathf.DeltaAngle(yaw, yawTo) * turned, 0);
        walker.Pitch += (pitchTo - pitch) * turned;
        eye.localPosition = lean + new Vector3(0, -crouch, ahead) * down;

        var view = Quaternion.Euler(walker.Pitch, transform.eulerAngles.y, 0);
        var place = transform.TransformPoint(eye.localPosition);
        // Both come up from the hips; the box goes back while the match goes to the fire.
        float up = Ease(0.35f, 0.9f, t), off = Ease(Takes + 0.1f, Takes + 0.65f, t), go = Ease(Takes + 0.15f, There, t), away = Ease(Lights + 0.1f, Out, t), gone = Ease(Thrown + 0.05f, Thrown + 0.5f, t);
        Vector3 left = new(-0.2f, -0.5f, 0.22f), right = new(0.24f, -0.5f, 0.24f);
        // The left hand gives a little as the match goes over the box.
        float stroke = Mathf.InverseLerp(Strikes, Takes, t), press_ = Mathf.Sin(stroke * Mathf.PI);
        box.SetPositionAndRotation(place + view * (Vector3.Lerp(Vector3.Lerp(left, Before, up), left, Mathf.Max(off, hip)) + new Vector3(0.006f, -0.008f, 0) * press_), view * BoxTurn);

        // The head: laid on the strip, drawn along it fast, lifted off burning.
        float draw = Mathf.Lerp(0.036f, 0.1f, stroke * stroke), lift = 0.05f * (1 - Ease(0.75f, Strikes - 0.08f, t)) + 0.05f * Ease(Takes - 0.01f, Takes + 0.3f, t);
        var tip = Vector3.Lerp(right, Before + BoxTurn * new Vector3(0, Strip + 0.0015f + lift, draw), up);
        var world = Vector3.Lerp(place + view * tip, kindling + new Vector3(Mathf.Sin(t * 5.1f), Mathf.Sin(t * 3.7f), 0) * 0.002f, go);
        var turn = Quaternion.Slerp(view * MatchTurn, Quaternion.Euler(0, view.eulerAngles.y, 0) * Low, go);
        if (away > 0)
        {
            // Back from the heat, and flicks of the wrist put it out.
            world = Vector3.Lerp(world, place + view * new Vector3(0.12f, -0.24f, 0.42f), away);
            turn = Quaternion.Slerp(turn, view * MatchTurn, away);
            turn *= Quaternion.Euler(16 * Mathf.Sin((t - Lights) * 26) * Mathf.Sin(Mathf.PI * Mathf.InverseLerp(Lights + 0.15f, Out + 0.1f, t)), 0, 0);
            // Thrown with a turn of the wrist, it lands among the flames.
            world += view * new Vector3(-0.02f, 0.05f, 0.09f) * Mathf.Sin(Mathf.PI * Mathf.InverseLerp(Out, Thrown + 0.2f, t));
        }
        (world, tip) = (Vector3.Lerp(world, place + view * right, Mathf.Max(gone, hip)), world);
        onMatch.Regrip = (onAhead, go * (1 - away));
        onBox.Elbow = Quaternion.Euler(0, view.eulerAngles.y, 0) * new Vector3(-0.45f, -0.75f, -0.48f);
        // Reaching down to the wood the arm is all but straight, from the shoulder: left to itself it bent like a hose.
        onMatch.Elbow = go > 0 && away < 1 ? (Hands.Shoulder(eye, 1) - fingers.position).normalized + view * new Vector3(0.35f, -0.35f, 0) : null;
        fingers.SetPositionAndRotation(world - turn * new Vector3(0, 0, Head), turn);
        float flight = Mathf.InverseLerp(Thrown, Thrown + 0.38f, t);
        if (flight <= 0) match.SetPositionAndRotation(fingers.position, turn);
        else
        {
            if (before < Thrown) (thrown, spin) = (match.position, match.rotation);
            match.SetPositionAndRotation(Vector3.Lerp(thrown, camper.fire.transform.position + Vector3.up * 0.12f, flight) + Vector3.up * (0.5f * flight * (1 - flight)), spin * Quaternion.Euler(300 * flight, 0, 0));
        }
        // In rain the left hand comes back without the box and is held round the flame from the side: its back to the eye, the fingers beyond the flame.
        float cup = camper.fire.Sim.Rain > 0.05f ? Ease(Takes + 0.5f, There + 0.1f, t) * (1 - Ease(Lights + 0.1f, Out, t)) * (1 - hip) : 0;
        if (cup > 0) box.SetPositionAndRotation(Vector3.Lerp(place + view * left, tip + Quaternion.Euler(0, view.eulerAngles.y, 0) * new Vector3(-0.018f, 0.004f, -0.008f), cup), Quaternion.Euler(0, view.eulerAngles.y, 0)); // level: along the view the sleeve hid the hand
        bool boxed = t > 0.35f && off < 1 && hip < 1 && cup <= 0, held = t > 0.35f && gone < 1 && hip < 1;
        if (box.gameObject.activeSelf != boxed) box.gameObject.SetActive(boxed);
        bool seen = t > 0.35f && flight < 1 && hip < 1;
        if (match.gameObject.activeSelf != seen) match.gameObject.SetActive(seen);
        camper.Held[0] = boxed ? onBox : cup > 0 ? round : null;
        camper.Held[1] = held ? onMatch : null;

        if (before < Takes && t >= Takes)
        {
            Struck?.Invoke();
            block.SetVector("_BaseColorMap_ST", new Vector4(1, 1, 0, -0.1125f)); // the burnt match lies 18 mm lower in the picture (make_matches.py)
            stick.SetPropertyBlock(block);
        }
        Burn(dt, match.position + match.rotation * new Vector3(0, 0, Head));
        if (!lit && t >= Catches) { lit = true; camper.fire.Light(kindling); }
        if (t < Long && back < 1) return;
        t = -1;
        eye.localPosition = lean;
        walker.Seated = sat;
    }

    /// It flares up at the stroke, then burns with a quiet flame that trails behind a moving hand; the last flick puts it out.
    void Burn(float dt, Vector3 at)
    {
        float burns = t < Takes || t > Out - 0.12f || broken ? 0 : 0.85f + 0.75f * Mathf.Exp(-(t - Takes) * 7);
        size = Mathf.MoveTowards(size, burns, dt * (burns > size ? 14 : 9));
        bool on = size > 0.02f;
        if (flame.gameObject.activeSelf != on) flame.gameObject.SetActive(on);
        var drift = dt > 0 ? (at - tipWas) / dt : Vector3.zero;
        tipWas = at;
        if (!on) return;
        float flicker = Mathf.PerlinNoise(t * 9, 0.3f) - 0.5f;
        // Leaning a little from the eye: straight up under one who looks down on it, and towards the eye as it is carried down, the flame was a dot.
        var rise = (Vector3.up + eye.up * 0.7f - Vector3.ClampMagnitude(drift, 0.8f) * 0.9f + eye.right * flicker * 0.25f).normalized;
        flame.SetPositionAndRotation(at - rise * 0.004f, Quaternion.LookRotation(Vector3.ProjectOnPlane(flame.position - eye.position, rise), rise));
        flame.localScale = new Vector3(0.024f * Mathf.Sqrt(size), 0.052f * size * (1 + 0.25f * flicker), 1);
        glow.intensity = 0.9f * size * (1 + 0.5f * flicker);
    }

    void OnDisable()
    {
        if (t < 0) return;
        t = -1;
        (eye.localPosition, walker.Seated) = (lean, sat);
        foreach (var o in new[] { box, match }) if (o) o.gameObject.SetActive(false);
    }
}
