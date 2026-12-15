using UnityEngine;

/// How a hand holds a thing, in that thing's own space: a fist round a bar, or the open palm under it. The fingers are laid once.
public class HandHold
{
    public Transform on;
    readonly Vector3 at, index, back;
    readonly float radius, half;
    readonly bool palm;
    HandPose pose;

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
        for (int f = 1; f < 5; f++) (pose.Bend[f, 0], pose.Bend[f, 1], pose.Bend[f, 2]) = (8 + f, 12, 8);
        (pose.Bend[0, 0], pose.Bend[0, 1], pose.Bend[0, 2]) = (4, 10, 8);
        return pose;
    }
}
