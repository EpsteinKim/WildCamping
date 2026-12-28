using UnityEngine;

/// Where an arm and hand are. This is all a hand model needs: read it after Climber has run (execution order 60) and pose the bones.
/// Hand axes: z towards the fingers, y out of the back of the hand, x to the right. The wrist is the origin.
public class HandPose
{
    public Vector3 Shoulder, Elbow, Wrist;
    public Quaternion Rotation = Quaternion.identity;
    public Vector3 Thumb = new(0.44f, -0.3f, 0.85f); // where the thumb points before it bends; x is away from the fingers
    public readonly float[,] Bend = new float[5, 3]; // degrees towards the palm, thumb first, knuckle to tip
    public readonly float[] Splay = new float[5]; // degrees sideways at the knuckle, positive towards the little finger; the thumb has Thumb instead and turns about its own length by this, as when it comes across the palm

    public float Cup; // degrees that the bone of the little finger in the palm comes forward, half as much for the ring finger: a hollow hand

    /// Flesh pressed flat by what the hand holds: a shape of the arm's model (Tools/hands/press.py), and how much of it. Set anew for every pose.
    public (Press by, float much) Pressed;
    public enum Press { None, Rod, Fly, Crank, Line }

    /// 1 with the fingers as in the hold, 0 when they have come some ten degrees a joint away from it.
    public float Holds(HandPose hold)
    {
        float off = 0;
        for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) off += Mathf.Abs(Bend[f, j] - hold.Bend[f, j]);
        return Mathf.Clamp01(1.5f - off / 100);
    }

    public static Quaternion Own(Quaternion q, int side) => side > 0 ? q : new Quaternion(q.x, -q.y, -q.z, q.w);

    /// Where a hand lies on a thing, from another pose; side -1 mirrors it across x. The arm stays.
    public void Set(HandPose from, int side = 1)
    {
        (Wrist, Rotation) = (new Vector3(from.Wrist.x * side, from.Wrist.y, from.Wrist.z), Own(from.Rotation, side));
        Fingers(from, from, 0);
        Pressed = default;
    }

    /// Thumb and fingers between those of two poses.
    public void Fingers(HandPose a, HandPose b, float t)
    {
        Thumb = Vector3.Slerp(a.Thumb, b.Thumb, t);
        Cup = Mathf.Lerp(a.Cup, b.Cup, t);
        for (int f = 0; f < 5; f++)
        {
            Splay[f] = Mathf.Lerp(a.Splay[f], b.Splay[f], t);
            for (int j = 0; j < 3; j++) Bend[f, j] = Mathf.Lerp(a.Bend[f, j], b.Bend[f, j], t);
        }
    }
}

/// The measures of a hand and how it closes around rock. A model with other proportions only has to change the numbers.
public static class HandShape
{
    public const float PalmThick = 0.027f, Knuckles = 0.088f, UpperArm = 0.3f, Forearm = 0.27f;

    public struct Bar { public Vector3 At, Along; public float Radius, Half; } // Half: half its length

    // Thumb, index, middle, ring, little finger of a right hand; the left is its mirror image.
    static readonly Vector3[] roots = { new(-0.0225f, -0.0125f, 0.0225f), new(-0.0199f, -0.0066f, 0.0891f), new(0, 0, 0.0897f), new(0.0195f, -0.002f, 0.0845f), new(0.0371f, -0.007f, 0.0771f) };
    static readonly Vector3[] aims = { default, new(-0.07f, -0.06f, 1), new(0, -0.05f, 1), new(0.09f, -0.06f, 1), new(0.2f, -0.08f, 1) };
    public static readonly float[,] Lengths = { { 0.0418f, 0.0327f, 0.0226f }, { 0.0466f, 0.0271f, 0.0202f }, { 0.0509f, 0.0328f, 0.0231f }, { 0.0455f, 0.0281f, 0.022f }, { 0.0357f, 0.0188f, 0.0188f } };
    public static readonly float[] Radius = { 0.0105f, 0.0086f, 0.0086f, 0.0081f, 0.0071f };
    static readonly float[,] relaxed = { { 8, 15, 12 }, { 22, 28, 15 }, { 26, 32, 18 }, { 30, 34, 20 }, { 33, 34, 20 } };
    static readonly Vector3[] heels = { default, default, default, new(0.012f, -0.004f, 0.018f), new(0.020f, -0.006f, 0.016f) }; // where the palm's bones turn, as in Tools/hands/export.py
    static readonly float[] most = { 95, 105, 75 }, closed = { 60, 88, 45 };

    /// World position and direction of the bones of one finger. `joints` gets four points: root, two joints, tip.
    public static void Finger(HandPose hand, int side, int finger, Vector3[] joints, Quaternion[] turns)
    {
        Vector3 root = roots[finger], aim = finger == 0 ? new Vector3(-hand.Thumb.x, hand.Thumb.y, hand.Thumb.z) : Quaternion.Euler(0, hand.Splay[finger], 0) * aims[finger];
        if (side < 0) { root.x = -root.x; aim.x = -aim.x; }
        var hollow = Hollow(hand, side, finger, out var heel);
        root = heel + hollow * (root - heel);
        var turn = hand.Rotation * hollow * Frame(finger, side, aim);
        if (finger == 0) turn *= Quaternion.Euler(0, 0, side * hand.Splay[0]);
        joints[0] = hand.Wrist + hand.Rotation * root;
        for (int j = 0; j < 3; j++)
        {
            turn *= Quaternion.Euler(hand.Bend[finger, j], 0, 0);
            turns[j] = turn;
            joints[j + 1] = joints[j] + turn * Vector3.forward * Lengths[finger, j];
        }
    }

    /// The turn of a finger's bone in the palm about its heel, in the hand's axes. It comes forward and rolls a little towards the thumb.
    public static Quaternion Hollow(HandPose hand, int side, int finger, out Vector3 heel)
    {
        heel = new Vector3(heels[finger].x * side, heels[finger].y, heels[finger].z);
        float turn = finger < 3 ? 0 : finger == 3 ? hand.Cup / 2 : hand.Cup;
        return Quaternion.Euler(turn, 0, side * -0.7f * turn);
    }

    /// The way the elbow goes, in the body's axes and mirrored for the left arm, by where the wrist is from the shoulder: down beside a low hand, forward and out under a
    /// raised one. Fitted to 3356 poses of people who fish, chop, drink and pick things up (CMU motion capture, Tools/hands/mocap.py), 17 degrees off on average.
    public static Vector3 Pole(Vector3 wrist, int side)
    {
        wrist /= UpperArm + Forearm;
        wrist.x *= side;
        var pole = new Vector3(0.13f, -0.19f, 0.18f) + new Vector3(-0.44f, 0, -0.47f) * wrist.x + new Vector3(0.2f, -0.02f, 1.17f) * wrist.y + new Vector3(0.53f, -0.73f, -0.23f) * wrist.z;
        pole.x *= side;
        return pole;
    }

    /// Fingers bend about the hand's x axis; the thumb's axis is turned so that it closes across the palm.
    public static Quaternion Frame(int finger, int side, Vector3 aim) => Quaternion.LookRotation(aim, finger == 0 ? new Vector3(side * -0.35f, 0.9f, 0) : Vector3.up);

    static readonly Vector3[] joints = new Vector3[4];
    static readonly Quaternion[] turns = new Quaternion[3];

    static bool Touches(HandPose hand, int side, int finger, int from, Bar? bar = null)
    {
        Finger(hand, side, finger, joints, turns);
        float r = Radius[finger];
        if (bar is { } b)
        {
            for (int j = from; j < 3; j++)
                for (float t = 0.15f; t < 1.01f; t += 0.17f)
                {
                    var off = Vector3.Lerp(joints[j], joints[j + 1], t) - b.At;
                    if ((off - b.Along * Mathf.Clamp(Vector3.Dot(off, b.Along), -b.Half, b.Half)).magnitude < b.Radius + r * 0.93f) return true; // skin gives a little
                }
            return false;
        }
        for (int j = from; j < 3; j++)
            if (Physics.CheckCapsule(joints[j] + (joints[j + 1] - joints[j]) * 0.15f, joints[j + 1] - turns[j] * Vector3.forward * r * 0.6f, r, ~0, QueryTriggerInteraction.Ignore)) return true;
        return false;
    }

    /// Shapes the hand for a hold: fingertips on top of an edge with the palm hanging free below it, or the flat hand on a slope.
    public static void Grip(HandPose hand, int side, Hold hold, Vector3 shoulder)
    {
        Vector3 up = Vector3.up, outward = hold.Out, right = Vector3.Cross(up, -outward);
        // The face below the edge.
        Vector3 face = outward * 0.6f + up * 0.1f;
        for (int k = 0; k < 6; k++)
        {
            var from = hold.Point + outward * 0.2f - up * (0.02f + 0.022f * (k / 2)) + right * (k % 2 == 0 ? -0.02f : 0.02f);
            if (Physics.Raycast(from, -outward, out var hit, 0.3f, ~0, QueryTriggerInteraction.Ignore)) face += hit.normal;
        }
        bool edge = hold.Normal.y > 0.62f;
        if (!edge) face += hold.Normal * 3;
        face.Normalize();
        if (edge) face = Vector3.Slerp(face, outward, 0.6f);
        // Fingers point away from the shoulder, more upright than the arm.
        var along = Vector3.ProjectOnPlane(up + (hold.Point - shoulder).normalized * 0.45f, face).normalized;
        hand.Rotation = Quaternion.LookRotation(along, face);
        if (edge)
        {
            if (Hang(hand, side, hold, along, face)) return;
            // A shelf with no lip in reach: the flat hand on top.
            face = hold.Normal;
            along = Vector3.ProjectOnPlane(-outward, face).normalized;
            hand.Rotation = Quaternion.LookRotation(along, face);
        }

        // Knuckles just under the hold; then bring the palm in until it touches.
        var centre = hold.Point - along * 0.085f;
        var half = new Vector3(0.044f, PalmThick, 0.036f);
        float raise = Physics.BoxCast(centre + face * 0.22f, half, -face, out var touch, hand.Rotation, 0.3f, ~0, QueryTriggerInteraction.Ignore) ? 0.22f - touch.distance : -0.02f;
        raise = Mathf.Clamp(raise, -0.02f, 0.09f);
        for (int attempt = 0; attempt < 9; attempt++, raise += 0.008f)
        {
            hand.Wrist = centre + face * (raise + 0.001f) - along * 0.047f;
            int stuck = 0;
            for (int f = 0; f < 5; f++) if (!Wrap(hand, side, f)) stuck++;
            if (stuck == 0 && Sunk(hand, side) < 0.002f) break;
        }
        if (Lift(hand, side)) for (int f = 0; f < 5; f++) Wrap(hand, side, f);
    }

    static readonly Vector3[] palm = { new(-0.03f, 0, 0.004f), new(0.03f, 0, 0.004f), new(-0.034f, 0, 0.036f), new(0, 0, 0.036f), new(0.034f, 0, 0.036f), new(-0.03f, 0, 0.07f), new(0, 0, 0.074f), new(0.036f, 0, 0.066f) };

    /// How deep the palm is in the rock, in metres. The rock is an open shell, so asking whether a box touches it finds nothing once the hand is wholly
    /// inside; looking at the palm from outside does.
    public static float Sunk(HandPose hand, int side)
    {
        Vector3 back = hand.Rotation * Vector3.up;
        float deep = 0;
        foreach (var p in palm)
        {
            var under = hand.Wrist + hand.Rotation * new Vector3(p.x * side, -PalmThick * 0.8f, p.z);
            if (Physics.Raycast(under + back * 0.16f, -back, out var hit, 0.16f, ~0, QueryTriggerInteraction.Ignore)) deep = Mathf.Max(deep, 0.16f - hit.distance);
        }
        return deep;
    }

    /// Backs the palm out of the rock. False if it was not in it.
    static bool Lift(HandPose hand, int side)
    {
        bool moved = false;
        for (int k = 0; k < 4 && Sunk(hand, side) is var deep && deep > 0.002f; k++, moved = true) hand.Wrist += hand.Rotation * Vector3.up * deep;
        return moved;
    }

    /// Hooks the four fingers over an edge, each tip on the rock where that finger comes down. False if fewer than two find a place.
    static bool Hang(HandPose hand, int side, Hold hold, Vector3 along, Vector3 face)
    {
        int best = -1;
        float most = float.MinValue;
        var flat = hand.Rotation;
        for (int attempt = 0; attempt <= 40; attempt++)
        {
            bool again = attempt == 40; // none was perfect: go back to the best
            if (again && best < 0) return false;
            // Further out each time, then again with the wrist lifted off the rock.
            int k = again ? best : attempt;
            float off = 0.048f + 0.008f * (k % 8);
            hand.Rotation = flat * Quaternion.Euler(k / 8 * 16, 0, 0);
            hand.Wrist = hold.Point - hand.Rotation * Vector3.forward * (0.04f + Knuckles) + face * off;
            int on = 0;
            for (int f = 1; f < 5; f++) if (Press(hand, side, f, hold)) on++; else Wrap(hand, side, f);
            // A palm a centimetre in the rock is as bad as three fingers in the air.
            float sunk = Sunk(hand, side), worth = on - sunk * 300;
            if (on > 1 && worth > most) { most = worth; best = attempt; }
            if (on == 4 && sunk < 0.002f || again) break;
        }
        // A lump below the edge on every way in: lay the palm on the lump and let the fingers find what they can.
        if (Lift(hand, side)) for (int f = 1; f < 5; f++) if (!Press(hand, side, f, hold)) Wrap(hand, side, f);
        // One that found nothing, or began in the rock, stood straight up beside the others: it curls with the one next to it.
        foreach (int f in fromMiddle)
        {
            int next = f < 3 ? f + 1 : f - 1; // the forefinger last, by a middle one that is right
            if (hand.Bend[f, 0] + hand.Bend[f, 1] + hand.Bend[f, 2] > hand.Bend[next, 0] + hand.Bend[next, 1] + hand.Bend[next, 2] - 45) continue;
            for (int j = 0; j < 3; j++) hand.Bend[f, j] = hand.Bend[next, j] - (j == 0 ? 6 : 3);
        }
        Wrap(hand, side, 0);
        return true;
    }
    static readonly int[] fromMiddle = { 2, 3, 4, 1 };

    static bool Press(HandPose hand, int side, int f, Hold hold)
    {
        var across = hand.Rotation * Vector3.right;
        float x = (roots[f].x + aims[f].x * 0.07f) * side;
        float r = Radius[f];
        for (int k = 0; k < 5; k++)
        {
            float shift = (k % 2 == 0 ? 1 : -1) * ((k + 1) / 2) * 0.007f; // further in or out when there is no tread right there
            var from = hold.Point + across * x - hold.Out * shift + Vector3.up * 0.045f;
            if (!Physics.SphereCast(from, r, Vector3.down, out var hit, 0.085f, ~0, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.5f) continue;
            var target = from + Vector3.down * hit.distance;
            // The tip's round end is centred a little before the end of the bone.
            float near = 8, far = 115;
            for (int step = 0; step < 14; step++)
            {
                float curl = (near + far) / 2;
                hand.Bend[f, 0] = 0; hand.Bend[f, 1] = curl; hand.Bend[f, 2] = curl * 0.5f;
                Finger(hand, side, f, joints, turns);
                if (Vector3.Distance(joints[0], joints[3]) > Vector3.Distance(joints[0], target)) near = curl; else far = curl;
            }
            var axis = turns[0] * Vector3.right;
            float turn = Vector3.SignedAngle(Vector3.ProjectOnPlane(joints[3] - joints[0], axis), Vector3.ProjectOnPlane(target - joints[0], axis), axis);
            if (turn < -35 || turn > 85) continue;
            hand.Bend[f, 0] = turn;
            Finger(hand, side, f, joints, turns);
            if (Vector3.Distance(joints[3], target) > 0.006f) continue;
            // The bones behind the tip must clear the lip.
            if (Physics.CheckCapsule(joints[0], joints[1], r * 0.8f, ~0, QueryTriggerInteraction.Ignore) || Physics.CheckCapsule(joints[1], joints[2], r * 0.7f, ~0, QueryTriggerInteraction.Ignore)) continue;
            return true;
        }
        return false;
    }

    /// False if the finger starts inside the rock however far it is opened.
    public static bool Wrap(HandPose hand, int side, int f, Bar? bar = null)
    {
        float open = -30;
        hand.Bend[f, 1] = hand.Bend[f, 2] = f == 0 ? 22 : 6;
        hand.Bend[f, 0] = open;
        if (Touches(hand, side, f, 0, bar)) { hand.Bend[f, 1] = hand.Bend[f, 2] = -4; return false; }
        for (int j = 0; j < 3; j++)
        {
            float from = hand.Bend[f, j], last = from;
            bool met = false;
            for (float a = from + 5; a <= most[j]; a += 5)
            {
                hand.Bend[f, j] = a;
                if (!Touches(hand, side, f, j, bar)) { last = a; continue; }
                float low = last, high = a;
                for (int k = 0; k < 5; k++)
                {
                    hand.Bend[f, j] = (low + high) / 2;
                    if (Touches(hand, side, f, j, bar)) high = hand.Bend[f, j]; else low = hand.Bend[f, j];
                }
                last = low;
                met = true;
                break;
            }
            // With nothing under it a finger stays loosely curled.
            // Round a bar it closes all the way instead.
            hand.Bend[f, j] = met ? last : bar != null ? closed[j] : Mathf.Max(from, relaxed[f, j]);
        }
        return true;
    }

    /// A hand off the rock: open when about to grab, loose otherwise.
    public static float Loose(int finger, int joint, float ready) => Mathf.Lerp(relaxed[finger, joint], joint == 0 ? -8 : 12, ready);

    /// How far the tip of each finger is from rock it could press on; for checking.
    public static float TipGap(HandPose hand, int side, int finger)
    {
        Finger(hand, side, finger, joints, turns);
        for (float r = 0; r < 0.05f; r += 0.001f)
            for (int j = 0; j < 3; j++)
                if (Physics.CheckCapsule(joints[j], joints[j + 1], Radius[finger] + r, ~0, QueryTriggerInteraction.Ignore)) return r;
        return 0.05f;
    }

    /// The same elbow turned about the line from shoulder to hand, only as far as it takes to be at `height`.
    public static Vector3 Above(float height, Vector3 a, Vector3 c, Vector3 elbow)
    {
        if (elbow.y >= height) return elbow;
        var line = (c - a).normalized;
        var centre = a + Vector3.Project(elbow - a, line);
        var off = elbow - centre;
        var up = Vector3.ProjectOnPlane(Vector3.up, line); // its length: how much of the turn is a rise
        float rise = Mathf.Clamp((height - centre.y) / Mathf.Max(1e-4f, off.magnitude * up.magnitude), -1, 1);
        return centre + (up.normalized * rise + Vector3.ProjectOnPlane(off, up).normalized * Mathf.Sqrt(1 - rise * rise)) * off.magnitude;
    }

    /// Two bones from a to c. The elbow or knee points towards `hint`.
    public static Vector3 Middle(Vector3 a, Vector3 c, float upper, float lower, Vector3 hint)
    {
        var line = c - a;
        float d = Mathf.Clamp(line.magnitude, Mathf.Abs(upper - lower) + 1e-3f, upper + lower - 1e-3f);
        line.Normalize();
        float along = (upper * upper - lower * lower + d * d) / (2 * d);
        return a + line * along + Vector3.ProjectOnPlane(hint, line).normalized * Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
    }
}
