using UnityEngine;

/// Where an arm and hand are. This is all a hand model needs: read it after Climber has run (execution order 60) and pose the bones.
/// Hand axes: z towards the fingers, y out of the back of the hand, x to the right. The wrist is the origin.
public class HandPose
{
    public Vector3 Shoulder, Elbow, Wrist;
    public Quaternion Rotation = Quaternion.identity;
    public readonly float[,] Bend = new float[5, 3]; // degrees towards the palm, thumb first, knuckle to tip
}

/// The measures of a hand and how it closes around rock. A model with other proportions only has to change the numbers.
public static class HandShape
{
    public const float PalmThick = 0.013f, Knuckles = 0.092f, UpperArm = 0.3f, Forearm = 0.27f;

    // Thumb, index, middle, ring, little finger of a right hand; the left is its mirror image.
    static readonly Vector3[] roots = { new(-0.026f, -0.006f, 0.03f), new(-0.032f, 0, 0.092f), new(-0.01f, 0.001f, 0.095f), new(0.012f, 0, 0.09f), new(0.032f, -0.002f, 0.081f) };
    static readonly Vector3[] aims = { new(-0.55f, -0.3f, 0.78f), new(-0.07f, 0, 1), new(-0.01f, 0, 1), new(0.06f, 0, 1), new(0.14f, 0, 1) };
    public static readonly float[,] Lengths = { { 0.04f, 0.032f, 0.026f }, { 0.041f, 0.025f, 0.021f }, { 0.045f, 0.028f, 0.022f }, { 0.041f, 0.026f, 0.022f }, { 0.032f, 0.02f, 0.02f } };
    public static readonly float[] Radius = { 0.0105f, 0.0088f, 0.009f, 0.0085f, 0.0075f };
    static readonly float[,] relaxed = { { 8, 15, 12 }, { 22, 28, 15 }, { 26, 32, 18 }, { 30, 34, 20 }, { 33, 34, 20 } };
    static readonly float[] most = { 95, 105, 75 };

    /// World position and direction of the bones of one finger. `joints` gets four points: root, two joints, tip.
    public static void Finger(HandPose hand, int side, int finger, Vector3[] joints, Quaternion[] turns)
    {
        Vector3 root = roots[finger], aim = aims[finger];
        if (side < 0) { root.x = -root.x; aim.x = -aim.x; }
        // Fingers bend about the hand's x axis; the thumb's axis is turned so that it closes across the palm.
        var frame = finger == 0 ? Quaternion.LookRotation(aim, new Vector3(side * -0.35f, 0.9f, 0)) : Quaternion.LookRotation(aim, Vector3.up);
        var turn = hand.Rotation * frame;
        joints[0] = hand.Wrist + hand.Rotation * root;
        for (int j = 0; j < 3; j++)
        {
            turn *= Quaternion.Euler(hand.Bend[finger, j], 0, 0);
            turns[j] = turn;
            joints[j + 1] = joints[j] + turn * Vector3.forward * Lengths[finger, j];
        }
    }

    static readonly Vector3[] joints = new Vector3[4];
    static readonly Quaternion[] turns = new Quaternion[3];

    static bool Touches(HandPose hand, int side, int finger, int from)
    {
        Finger(hand, side, finger, joints, turns);
        float r = Radius[finger];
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
        var half = new Vector3(0.036f, PalmThick, 0.036f);
        float raise = Physics.BoxCast(centre + face * 0.22f, half, -face, out var touch, hand.Rotation, 0.3f, ~0, QueryTriggerInteraction.Ignore) ? 0.22f - touch.distance : -0.02f;
        raise = Mathf.Clamp(raise, -0.02f, 0.09f);
        for (int attempt = 0; attempt < 5; attempt++, raise += 0.008f)
        {
            hand.Wrist = centre + face * (raise + 0.001f) - along * 0.047f;
            int stuck = 0;
            for (int f = 0; f < 5; f++) if (!Wrap(hand, side, f)) stuck++;
            if (stuck == 0) break;
        }
    }

    /// Hooks the four fingers over an edge, each tip on the rock where that finger comes down. False if fewer than two find a place.
    static bool Hang(HandPose hand, int side, Hold hold, Vector3 along, Vector3 face)
    {
        int best = -1, most = 1;
        for (int attempt = 0; attempt <= 5; attempt++)
        {
            bool again = attempt == 5; // no distance was clean: go back to the one with the most fingers on
            if (again && best < 0) return false;
            float off = 0.048f + 0.008f * (again ? best : attempt);
            hand.Wrist = hold.Point - along * (0.04f + Knuckles) + face * off;
            int on = 0;
            for (int f = 1; f < 5; f++) if (Press(hand, side, f, hold)) on++; else Wrap(hand, side, f);
            if (on > most) { most = on; best = attempt; }
            if (on == 4 || again) break;
        }
        Wrap(hand, side, 0);
        return true;
    }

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
    static bool Wrap(HandPose hand, int side, int f)
    {
        float open = -30;
        hand.Bend[f, 1] = hand.Bend[f, 2] = f == 0 ? 22 : 6;
        hand.Bend[f, 0] = open;
        if (Touches(hand, side, f, 0)) { hand.Bend[f, 1] = hand.Bend[f, 2] = -4; return false; }
        for (int j = 0; j < 3; j++)
        {
            float from = hand.Bend[f, j], last = from;
            bool met = false;
            for (float a = from + 5; a <= most[j]; a += 5)
            {
                hand.Bend[f, j] = a;
                if (!Touches(hand, side, f, j)) { last = a; continue; }
                float low = last, high = a;
                for (int k = 0; k < 5; k++)
                {
                    hand.Bend[f, j] = (low + high) / 2;
                    if (Touches(hand, side, f, j)) high = hand.Bend[f, j]; else low = hand.Bend[f, j];
                }
                last = low;
                met = true;
                break;
            }
            // With nothing under it a finger stays loosely curled.
            hand.Bend[f, j] = met ? last : Mathf.Max(from, relaxed[f, j]);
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
