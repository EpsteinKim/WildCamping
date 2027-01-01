using UnityEngine;

/// How a hand holds a thing, in that thing's own space: a fist round a bar, or the open palm under it. The fingers are laid once.
public class HandHold
{
    public Transform on;
    /// 0: the open hand on its way, 1: closed round the thing.
    public float Closed = 1;
    /// How far `Closed` goes on this thing. Round one wider than any fist the hand is there with its fingers still open: counted as on its way, it stayed up to 9 cm off the wood.
    public float Full = 1;
    public float Arrived => Mathf.Clamp01(Closed / Full);
    /// Where the hand comes from, seen from the eye and level; without it from beside the hip.
    public Vector3? From;
    /// How far the fingers are bent on the way already, of how they will lie: 0 open, as by one that reaches out.
    public float Curled;
    /// Degrees a fist may be turned about the bar, towards where the elbow hangs.
    public float Turns;
    /// Where the elbow lies from the wrist, in the world, for work that the sleeve would hide; without it the elbow goes where people's usually does.
    public Vector3? Elbow;
    /// Another hold of the same thing, and how far the hand is on its way to it.
    public (HandHold to, float t) Regrip;
    public Vector3 Middle => on.TransformPoint(at);
    public Vector3 Along => on.rotation * index;
    readonly Vector3 at, index, back;
    readonly float radius, half;
    readonly bool palm, pinch, over;
    bool across, leaf, gathers;
    /// A fist on something small and light: each finger curled for itself, the index finger a little off the rest.
    public bool Easy;
    /// The shoulder stays behind the lower edge of the view, whatever the elbow would like: bent low over water one saw into the sleeve's open end.
    public bool Tucked;
    /// Degrees an open palm under something has turned over towards the thumb up, to slip out from under it. The forearm turns with it (Arm.Pose).
    public float Rolled;
    /// Nothing is in the hand: what it takes up next it goes over to from here.
    public bool Empty;
    HandPose pose, grip, mixed;

    /// Where the wrist is and how far the fingers are bent, in the world. The thing may be drawn larger or smaller; the hand is not.
    public void Place(int side, HandPose to)
    {
        var held = Pose(side);
        if (Regrip.t > 0)
        {
            var other = Regrip.to.Pose(side);
            mixed ??= new HandPose();
            // The hand turns about what it holds: with wrist and turn each going its own way, the thing left the fingers in between.
            Vector3 From(HandPose p, HandHold of) => Quaternion.Inverse(p.Rotation) * (of.at - p.Wrist);
            mixed.Rotation = Quaternion.Slerp(held.Rotation, other.Rotation, Regrip.t);
            mixed.Wrist = Vector3.Lerp(at, Regrip.to.at, Regrip.t) - mixed.Rotation * Vector3.Lerp(From(held, this), From(other, Regrip.to), Regrip.t);
            mixed.Fingers(held, other, Regrip.t);
            held = mixed;
        }
        float k = Mathf.SmoothStep(0, 1, Closed);
        to.Set(held);
        to.Rotation = on.rotation * held.Rotation * Quaternion.Euler(0, 0, side * Rolled);
        // It comes from the heel of the hand and a little above, so that the open fingers pass the thing on both sides.
        to.Wrist = on.TransformPoint(at) + on.rotation * (held.Wrist - at) + to.Rotation * new Vector3(0, 0.03f, -0.16f) * (1 - Mathf.Clamp01(Arrived * 1.6f)) + Vector3.down * (0.04f * Mathf.Sin(Rolled * Mathf.Deg2Rad)); // the thumb's edge stays under what it carried
        if (gathers) { to.Wrist += on.rotation * new Vector3(0, 0.05f, 0.05f) * (1 - Mathf.Clamp01(Closed * 1.6f)); to.Fingers(Grips.Gaping, held, Mathf.Clamp01(k * 2 - 1)); return; } // from above, half open, and closing as it meets them
        // Fingertips part by an inch and no more; opened as a fist is, the index finger alone shot up straight.
        for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) to.Bend[f, j] = Mathf.Lerp(pinch ? held.Bend[f, j] - (f is 1 or 2 ? 14 - 3 * j : 3) : HandShape.Loose(f, j, 1), held.Bend[f, j], Mathf.Max(Curled, k * 2 - 1));
    }

    /// `index` is the bar's direction on the index finger's side, `back` where the back of the hand looks.
    public HandHold(Transform on, Vector3 at, Vector3 index, Vector3 back, float radius, float half = 1) => (this.on, this.at, this.index, this.back, this.radius, this.half) = (on, at, index, back, radius, half);

    /// The open hand, palm up, fingers along `ahead`, with its middle at a place; `over`: the thumb comes up round the edge and lies on what the palm carries.
    public HandHold(Transform on, Vector3 at, Vector3 ahead, bool over = false) => (this.on, this.at, index, palm, this.over) = (on, at, ahead, true, over);

    /// Between the tips of thumb and index finger. The thing sticks out along `ahead`; the thumb lies on its `thumb` side.
    public static HandHold Pinch(Transform on, Vector3 at, Vector3 ahead, Vector3 thumb, HandPose grip = null) => new(on, at, ahead, thumb) { grip = grip };
    HandHold(Transform on, Vector3 at, Vector3 ahead, Vector3 thumb) => (this.on, this.at, index, back, pinch) = (on, at, ahead, thumb, true);

    /// A flat thing `high` half its height, lying along its own z across the fingers as a small fish does: their tips come up its near side, its upper edge stays free.
    public static HandHold Across(Transform on, Vector3 at, float high) => new(on, at, Vector3.forward, Vector3.up, high) { across = true };

    /// Small slim things picked up off the ground, palm down: fish, twigs, pebbles. `on` lies where the thing under forefinger and middle finger is to be, its z along the fingers; tip it some 40 degrees down over
    /// level ground, 4 cm above it, for the fingertips. Closed from 0.75 to 1 is the closing.
    public static HandHold Gather(Transform on) => new(on, Vector3.zero, Vector3.forward, Vector3.up, 0) { gathers = true };

    /// The lower corner of a sheet or an open book `half` its width, lying face up in its own space with its top towards -z: it goes between the thumb, which comes up
    /// over the lower edge onto the page, and the fingers behind it.
    public static HandHold Leaf(Transform on, int side, float half, float foot) => new(on, new Vector3(-side * half, -0.002f, foot), new Vector3(side * 0.25f, 0, -1)) { leaf = true };

    /// The left hand holding a hook, lure or fly before the eyes, and the right one what it brings to it, in the view's own axes: the things point at each
    /// other, the fingers come up from below with the thumb underneath. Turned so by a search for the wrists' ease; the pads towards the eye would break them.
    public static Vector3 Ahead(int side) => new(-0.93f * side, -0.25f, 0.12f);
    public static Vector3 ThumbSide(int side) => new(0.1f * side, -1, -0.7f);

    /// How the hand is turned whose thumb and index finger hold a thing that sticks out along `ahead`, and where the wrist lies from there.
    public static (Quaternion turn, Vector3 wrist) Pinched(int side, Vector3 ahead, Vector3 thumb, HandPose grip = null)
    {
        var (own, on) = (new HandPose(), Quaternion.LookRotation(ahead, thumb));
        own.Set(grip ?? Grips.Pinch, side);
        return (on * own.Rotation, on * own.Wrist);
    }

    public HandPose Pose(int side)
    {
        if (pose != null) return pose;
        pose = new HandPose();
        if (across)
        {
            Grips.Lying(pose, side, radius);
            pose.Wrist += at;
            return pose;
        }
        if (gathers) { pose.Set(Grips.Gathering, side); return pose; }
        if (leaf)
        {
            // The hand is rolled so that the thumb's side is before the page and the little finger's behind it. `face`: where the page looks, in the hand's axes.
            const float roll = 35 * Mathf.Deg2Rad;
            var face = new Vector3(-side * Mathf.Sin(roll), -Mathf.Cos(roll), 0);
            var beside = new Vector3(side * Mathf.Cos(roll), -Mathf.Sin(roll), 0);
            pose.Rotation = Quaternion.LookRotation(index, Vector3.up) * Quaternion.Inverse(Quaternion.LookRotation(Vector3.forward, face));
            pose.Wrist = at - pose.Rotation * (face * 0.034f - beside * 0.012f + Vector3.forward * 0.058f);
            pose.Thumb = new Vector3(0.15f, -0.24f, 0.96f);
            float[] bends = { 4, 8, 6, 0, 3, 3, 6, 10, 6, 12, 16, 10, 22, 22, 14 }; // each until it touches the back of the page
            for (int k = 0; k < 15; k++) pose.Bend[k / 3, k % 3] = bends[k];
            return pose;
        }
        if (pinch)
        {
            pose.Set(grip ?? Grips.Pinch, side);
            var (turn, wrist) = Pinched(side, index, back, grip);
            (pose.Rotation, pose.Wrist) = (turn, at + wrist);
            return pose;
        }
        if (!palm)
        {
            Hands.Fist(pose, side, at, index, back, radius, half);
            if (Easy) Grips.Ease(pose);
            return pose;
        }
        pose.Rotation = Quaternion.LookRotation(index, Vector3.down);
        pose.Wrist = at - pose.Rotation * new Vector3(0, -0.026f, 0.07f);
        for (int f = 1; f < 5; f++) (pose.Bend[f, 0], pose.Bend[f, 1], pose.Bend[f, 2]) = (4, 9, 6); // flat, but not a board
        (pose.Bend[0, 0], pose.Bend[0, 1], pose.Bend[0, 2]) = (-6, 6, 4);
        if (over) (pose.Thumb, pose.Bend[0, 0], pose.Bend[0, 1], pose.Bend[0, 2]) = (new Vector3(0.55f, -0.75f, 0.5f), 12, 34, 26);
        return pose;
    }
}
