using System.Linq;
using UnityEngine;

/// One arm of Assets/Art/Hands/arm_L or arm_R: jacket sleeve, hand and every finger bone. Give Pose a HandPose and it stands like that.
///
/// Bones: upper > fore > hand > thumb_1..3, index_1..3, middle_1..3, ring_1..3, little_1..3, each finger ending in <finger>_tip.
/// Hand space: origin at the wrist, +z to the fingers, +y out of the back of the hand, +x to the right. The left arm mirrors the right across x.
/// Bending: index to little turn about the hand's own +x, positive towards the palm. The thumb turns about +x of a frame
/// that looks along HandPose.Thumb, so it closes across the palm. HandShape.Finger does this; the imported bone axes are never used.
/// The elbow and wrist are placed, not turned: use HandShape.Middle for the elbow.
public class Arm : MonoBehaviour
{
    static readonly string[] fingers = { "thumb", "index", "middle", "ring", "little" };
    static readonly Vector3[] joints = new Vector3[4];
    static readonly Quaternion[] turns = new Quaternion[3];

    public int side = 1; // -1 left, 1 right

    Transform upper, fore, hand;
    Quaternion upperRest, foreRest, handRest;
    readonly Transform[,] bones = new Transform[5, 3];
    readonly Quaternion[,] rest = new Quaternion[5, 3]; // bone against the frame that HandShape gives its segment

    // Shapes named <finger>_<joint>: what a bent joint of flesh does that turning bones alone do not. Made by Tools/make_hands.py for these angles.
    static readonly float[] full = { 80, 95, 65 };
    SkinnedMeshRenderer skin;
    readonly int[,] shapes = new int[5, 3];

    void Bind()
    {
        if (hand) return;
        Transform Find(string name) { foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == name) return t; return null; }
        (upper, fore, hand) = (Find("upper"), Find("fore"), Find("hand"));
        // The sleeve is an open tube; a round shoulder closes it for a view straight down.
        var shoulder = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        if (Application.isPlaying) Destroy(shoulder.GetComponent<Collider>()); else DestroyImmediate(shoulder.GetComponent<Collider>());
        foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.name != "skin") shoulder.GetComponent<MeshRenderer>().sharedMaterial = r.sharedMaterial;
        shoulder.name = "Shoulder";
        shoulder.transform.SetParent(upper, false);
        shoulder.transform.position = upper.position;
        shoulder.transform.localScale = Vector3.one * (0.134f / upper.lossyScale.x);
        skin = GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "skin");
        for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) shapes[f, j] = -1;
        for (int k = 0; k < skin.sharedMesh.blendShapeCount; k++)
            for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) if (skin.sharedMesh.GetBlendShapeName(k).EndsWith($"{fingers[f]}_{j + 1}")) shapes[f, j] = k;
        var back = Quaternion.Inverse(transform.rotation);
        (upperRest, foreRest, handRest) = (back * upper.rotation, back * fore.rotation, back * hand.rotation);
        for (int f = 0; f < 5; f++)
        {
            for (int j = 0; j < 3; j++) bones[f, j] = Find($"{fingers[f]}_{j + 1}");
            var tip = Find(fingers[f] + "_tip");
            var frame = Quaternion.identity;
            for (int j = 0; j < 3; j++)
            {
                var along = back * ((j < 2 ? bones[f, j + 1] : tip).position - bones[f, j].position);
                frame = j == 0 ? HandShape.Frame(f, side, along) : Quaternion.FromToRotation(frame * Vector3.forward, along) * frame;
                rest[f, j] = Quaternion.Inverse(frame) * back * bones[f, j].rotation;
            }
        }
    }

    public void Pose(HandPose pose)
    {
        Bind();
        var back = pose.Rotation * Vector3.up;
        upper.SetPositionAndRotation(pose.Shoulder, Quaternion.LookRotation(pose.Elbow - pose.Shoulder, back) * upperRest);
        fore.SetPositionAndRotation(pose.Elbow, Quaternion.LookRotation(pose.Wrist - pose.Elbow, back) * foreRest);
        hand.SetPositionAndRotation(pose.Wrist, pose.Rotation * handRest);
        for (int f = 0; f < 5; f++)
        {
            HandShape.Finger(pose, side, f, joints, turns);
            for (int j = 0; j < 3; j++)
            {
                bones[f, j].rotation = turns[j] * rest[f, j];
                float bent = Mathf.Clamp(pose.Bend[f, j] / full[j], 0, 1.1f);
                if (shapes[f, j] >= 0) skin.SetBlendShapeWeight(shapes[f, j], bent * bent * 100);
            }
        }
    }
}
