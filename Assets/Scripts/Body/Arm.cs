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

    // The sleeve over a bent elbow, bent 80 degrees to each of four sides (Tools/hands/bend.py): +x, -x, +y, -y of the right forearm.
    static readonly string[] sides = { "xp", "xm", "yp", "ym" };
    readonly int[] folds = { -1, -1, -1, -1 };
    SkinnedMeshRenderer coat;

    // Water darkens and smooths skin and cuff by the detail maps of their materials, and dries off them.
    const float SkinDries = 60, CuffDries = 300;
    static readonly int albedo = Shader.PropertyToID("_DetailAlbedoScale"), normal = Shader.PropertyToID("_DetailNormalScale"), smooth = Shader.PropertyToID("_DetailSmoothnessScale");
    float skinWetAt = -1e4f, cuffWetAt = -1e4f, skinShown = -1, cuffShown = -1;
    Material skinLook, coatLook;

    void Bind()
    {
        if (hand) return;
        Transform Find(string name) { foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == name) return t; return null; }
        (upper, fore, hand) = (Find("upper"), Find("fore"), Find("hand"));
        // The sleeve is an open tube; a round shoulder closes it for a view straight down.
        var shoulder = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        if (Application.isPlaying) Destroy(shoulder.GetComponent<Collider>()); else DestroyImmediate(shoulder.GetComponent<Collider>());
        foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.name != "skin") coat = r;
        coat.sharedMaterial = coatLook = new Material(coat.sharedMaterial); // each arm gets wet by itself; Bounce already gives them a property block
        shoulder.GetComponent<MeshRenderer>().sharedMaterial = coatLook;
        for (int k = 0; k < coat.sharedMesh.blendShapeCount; k++) for (int d = 0; d < 4; d++) if (coat.sharedMesh.GetBlendShapeName(k).EndsWith("bend_" + sides[d])) folds[d] = k;
        shoulder.name = "Shoulder";
        shoulder.transform.SetParent(upper, false);
        shoulder.transform.position = upper.position;
        shoulder.transform.localScale = Vector3.one * (0.134f / upper.lossyScale.x);
        skin = GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "skin");
        skin.sharedMaterial = skinLook = new Material(skin.sharedMaterial);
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
        Fold(pose, back);
        float water = WaterLevel.Still(pose.Wrist), low = pose.Wrist.y;
        for (int f = 0; f < 5; f++)
        {
            HandShape.Finger(pose, side, f, joints, turns);
            low = Mathf.Min(low, joints[3].y);
            for (int j = 0; j < 3; j++)
            {
                bones[f, j].rotation = turns[j] * rest[f, j];
                float bent = Mathf.Clamp(pose.Bend[f, j] / full[j], 0, 1.1f);
                if (shapes[f, j] >= 0) skin.SetBlendShapeWeight(shapes[f, j], bent * bent * 100);
            }
        }
        if (low < water) Wet(1);
        if (pose.Wrist.y < water + 0.03f) cuffWetAt = Time.time;
        Dry();
    }

    void Fold(HandPose pose, Vector3 back)
    {
        var fore = pose.Wrist - pose.Elbow;
        var to = Quaternion.Inverse(Quaternion.LookRotation(fore, back)) * (pose.Shoulder - pose.Elbow);
        float x = to.x * side, y = to.y, all = Mathf.Max(x * x + y * y, 1e-8f), bent = Mathf.Min(Vector3.Angle(pose.Elbow - pose.Shoulder, fore) / 80, 1.15f) * 100;
        for (int d = 0; d < 4; d++)
        {
            float part = (d < 2 ? x : y) * (d % 2 == 0 ? 1 : -1);
            if (folds[d] >= 0) coat.SetBlendShapeWeight(folds[d], part > 0 ? bent * part * part / all : 0);
        }
    }

    /// Water on the skin: 1 straight out of the lake, less from a wet fish. It never makes a wet hand drier.
    public void Wet(float amount) => skinWetAt = Mathf.Max(skinWetAt, Time.time - SkinDries * (1 - amount));

    void Dry()
    {
        float wet = Mathf.Clamp01(1 - (Time.time - skinWetAt) / SkinDries), cuff = Mathf.Clamp01(1 - (Time.time - cuffWetAt) / CuffDries);
        if (Mathf.Abs(wet - skinShown) > 0.01f)
        {
            skinShown = wet;
            skinLook.SetFloat(albedo, wet);
            skinLook.SetFloat(smooth, wet);
            skinLook.SetFloat(normal, wet * wet); // the drops go before the film
        }
        if (Mathf.Abs(cuff - cuffShown) > 0.01f)
        {
            cuffShown = cuff;
            coatLook.SetFloat(albedo, cuff);
            coatLook.SetFloat(smooth, cuff);
        }
    }

    void OnDestroy()
    {
        if (Application.isPlaying) { Destroy(skinLook); Destroy(coatLook); } else { DestroyImmediate(skinLook); DestroyImmediate(coatLook); }
    }
}
