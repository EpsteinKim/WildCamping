using UnityEngine;

/// How a hand holds a thing, in that thing's own space: a fist round a bar, or the open palm under it. The fingers are laid once.
public class HandHold
{
    public Transform on;
    /// 0: the open hand on its way, 1: closed round the thing.
    public float Closed = 1;
    readonly Vector3 at, index, back;
    readonly float radius, half;
    readonly bool palm;
    HandPose pose;

    /// Where the wrist is and how far the fingers are bent, in the world. The thing may be drawn larger or smaller; the hand is not.
    public void Place(int side, HandPose to)
    {
        var held = Pose(side);
        float k = Mathf.SmoothStep(0, 1, Closed);
        to.Rotation = on.rotation * held.Rotation;
        to.Thumb = held.Thumb;
        // It comes from the heel of the hand and a little above, so that the open fingers pass the thing on both sides.
        to.Wrist = on.TransformPoint(at) + on.rotation * (held.Wrist - at) + to.Rotation * new Vector3(0, 0.03f, -0.16f) * (1 - Mathf.Clamp01(Closed * 1.6f));
        for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) to.Bend[f, j] = Mathf.Lerp(HandShape.Loose(f, j, 1), held.Bend[f, j], Mathf.Clamp01(k * 2 - 1));
    }

    /// `index` is the bar's direction on the index finger's side, `back` where the back of the hand looks.
    public HandHold(Transform on, Vector3 at, Vector3 index, Vector3 back, float radius, float half = 1) => (this.on, this.at, this.index, this.back, this.radius, this.half) = (on, at, index, back, radius, half);

    /// The open hand, palm up, fingers along `ahead`, with its middle at a place.
    public HandHold(Transform on, Vector3 at, Vector3 ahead) => (this.on, this.at, index, palm) = (on, at, ahead, true);

    public HandPose Pose(int side)
    {
        if (pose != null) return pose;
        pose = new HandPose();
        if (!palm)
        {
            Hands.Hold(pose, side, at, index, back, radius, half, 0.2f, 0.002f, 0.088f, half < 0.1f ? -0.13f : 0, 1);
            return pose;
        }
        pose.Rotation = Quaternion.LookRotation(index, Vector3.down);
        pose.Wrist = at - pose.Rotation * new Vector3(0, -HandShape.PalmThick - 0.004f, 0.07f);
        for (int f = 1; f < 5; f++) (pose.Bend[f, 0], pose.Bend[f, 1], pose.Bend[f, 2]) = (-3, -1, 0);
        (pose.Bend[0, 0], pose.Bend[0, 1], pose.Bend[0, 2]) = (-6, 0, 0);
        return pose;
    }
}
