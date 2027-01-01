using System.Linq;
using UnityEngine;

/// One arm of Assets/Art/Hands/arm_L or arm_R: jacket sleeve, hand and every finger bone. Give Pose a HandPose and it stands like that.
///
/// Bones: upper > fore > twist_1..3 > hand > thumb_1..3, index_1..3, middle_1..3, palm_ring > ring_1..3, palm_little > little_1..3, each finger ending in <finger>_tip.
/// The elbow is a hinge: upper arm and forearm lie so that it bends towards the thumb's side of twist 0. The hand's turn is shared out by thirds along the forearm.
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

    Transform upper, fore, hand, ball;
    readonly Transform[] twists = new Transform[3], palms = new Transform[2];
    Quaternion upperRest, foreRest, handRest;
    readonly Quaternion[] twistRest = new Quaternion[3], palmRest = new Quaternion[2];
    float twist;
    const float MostTwist = 110; // each way from the thumb up: a little more than people turn it, the wrist and shoulder of a player give too
    readonly Transform[,] bones = new Transform[5, 3];
    readonly Quaternion[,] rest = new Quaternion[5, 3]; // bone against the frame that HandShape gives its segment

    // Shapes named <finger>_<joint>: what a bent joint of flesh does that turning bones alone do not. Made by Tools/make_hands.py for these angles.
    static readonly float[] full = { 80, 95, 65 };
    SkinnedMeshRenderer skin;
    readonly int[,] shapes = new int[5, 3];
    // <finger>_0: that finger's part of the shape of a real closed hand (Tools/hands/close.py), whole when its first two joints together are bent this far;
    // the thumb's when it lies along the thing as there. wrist_3: that hand's wrist, bent back by 43 degrees.
    static readonly float[] shut = { 0, 142, 155, 147, 134 };
    static readonly Vector3 lying = new Vector3(0.59f, -0.31f, 0.74f).normalized;
    readonly int[] closing = { -1, -1, -1, -1, -1 };

    readonly int[] pressed = { -1, -1, -1, -1, -1 }; // by HandPose.Press
    // The shade of a hold: on the skin in its vertex colours, on the thing as a shell that hangs on the hand (Tools/hands/shade.py). Channel by HandPose.Press.
    static readonly int held = Shader.PropertyToID("_Held"), muchOf = Shader.PropertyToID("_Much");
    readonly Renderer[] shades = new Renderer[5];
    Vector4 heldShown = -Vector4.one;
    readonly int[] wrists = { -1, -1, -1 };
    // The sleeve over an elbow bent 65 and 130 degrees (Tools/hands/bend.py).
    readonly int[] folds = { -1, -1, -1 };
    readonly int[] hangs = { -1, -1 }; // the cuff dropped 2.8 mm to one side and the other (Tools/hands/export.py)
    static readonly float[] stops = { 0, 30, 70, 110 }; // degrees at which the cloth of the elbow was worked out (Tools/hands/bend.py)
    static readonly int shadeLeast = Shader.PropertyToID("_AORemapMin"), shadeMost = Shader.PropertyToID("_AORemapMax"), relief = Shader.PropertyToID("_NormalScale");
    float closedShown = -1;
    SkinnedMeshRenderer coat;

    // Water darkens and smooths skin and cuff by the detail maps of their materials, and dries off them.
    const float SkinDries = 60, CuffDries = 300;
    static readonly int albedo = Shader.PropertyToID("_DetailAlbedoScale"), normal = Shader.PropertyToID("_DetailNormalScale"), smooth = Shader.PropertyToID("_DetailSmoothnessScale");
    float skinWetAt = -1e4f, cuffWetAt = -1e4f, skinShown = -1, cuffShown = -1;
    Material skinLook, coatLook;
    const float SleeveLong = 0.585f; // Tools/hands/cloth.py LONG
    static readonly int soak = Shader.PropertyToID("_DetailMap_ST"), mirror = Shader.PropertyToID("_SpecularColor");
    float soaked;

    /// HDRP mirrors the open sky in everything, also where crowns hide it, and skin turned grey in the wood. Its own shade holds the sky off; Bounce gives as much more soft light.
    public static float Open = 1;
    float openShown = 1;

    public void Bind()
    {
        if (hand) return;
        Transform Find(string name) { foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == name) return t; return null; }
        (upper, fore, hand) = (Find("upper"), Find("fore"), Find("hand"));
        // The sleeve is an open tube; a round shoulder closes it for a view straight down.
        var shoulder = Bare(PrimitiveType.Sphere);
        foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.name != "skin") coat = r;
        shoulder.GetComponent<MeshRenderer>().sharedMaterial = coat.sharedMaterial; // stays dry
        coat.sharedMaterial = coatLook = new Material(coat.sharedMaterial); // each arm gets wet by itself; Bounce already gives them a property block
        for (int k = 0; k < coat.sharedMesh.blendShapeCount; k++) for (int b = 0; b < 3; b++) if (coat.sharedMesh.GetBlendShapeName(k).EndsWith("bend_" + stops[b + 1])) folds[b] = k;
        for (int k = 0; k < coat.sharedMesh.blendShapeCount; k++) for (int b = 0; b < 2; b++) if (coat.sharedMesh.GetBlendShapeName(k).EndsWith(b == 0 ? "hang_x" : "hang_z")) hangs[b] = k;
        shoulder.name = "Shoulder";
        (ball = shoulder.transform).SetParent(upper, false);
        shoulder.transform.position = upper.position;
        shoulder.transform.localScale = Vector3.one * (0.118f / upper.lossyScale.x);
        skin = GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "skin");
        skin.sharedMaterial = skinLook = new Material(skin.sharedMaterial);
        for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) shapes[f, j] = -1;
        for (int k = 0; k < skin.sharedMesh.blendShapeCount; k++)
        {
            for (int p = 1; p < 5; p++) if (skin.sharedMesh.GetBlendShapeName(k).EndsWith("press_" + ((HandPose.Press)p).ToString().ToLower())) pressed[p] = k;
            for (int j = 0; j < 3; j++) if (skin.sharedMesh.GetBlendShapeName(k).EndsWith($"wrist_{j + 1}")) wrists[j] = k;
            for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) if (skin.sharedMesh.GetBlendShapeName(k).EndsWith($"{fingers[f]}_{j + 1}")) shapes[f, j] = k;
            for (int f = 0; f < 5; f++) if (skin.sharedMesh.GetBlendShapeName(k).EndsWith(fingers[f] + "_0")) closing[f] = k;
        }
        for (int p = 1; p < 5; p++) if (Find("shade_" + ((HandPose.Press)p).ToString().ToLower()) is { } shell)
        {
            shell.SetParent(hand, true);
            (shades[p] = shell.GetComponent<Renderer>()).sharedMaterial = new Material(shades[p].sharedMaterial);
            shades[p].enabled = false;
        }
        var back = Quaternion.Inverse(transform.rotation);
        (upperRest, foreRest, handRest) = (back * upper.rotation, back * fore.rotation, back * hand.rotation);
        for (int k = 0; k < 3; k++) twistRest[k] = back * (twists[k] = Find($"twist_{k + 1}")).rotation;
        for (int k = 0; k < 2; k++) palmRest[k] = back * (palms[k] = Find("palm_" + fingers[3 + k])).rotation;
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
        // The hinge: twist 0 has the thumb on the side to which the elbow bends.
        Vector3 along = (pose.Wrist - pose.Elbow).normalized, up = (pose.Elbow - pose.Shoulder).normalized;
        var inner = Vector3.ProjectOnPlane(-up, along);
        if (inner.sqrMagnitude < 1e-6f) inner = pose.Rotation * Vector3.left * side;
        var hinge = Vector3.Cross(along, -side * inner.normalized);
        var lower = Quaternion.LookRotation(along, hinge);
        upper.SetPositionAndRotation(pose.Shoulder, Quaternion.LookRotation(up, hinge) * upperRest);
        fore.SetPositionAndRotation(pose.Elbow, lower * foreRest);
        // The hand against the forearm: its turn about the forearm, and what is left is the wrist's bend.
        var turn = Quaternion.Inverse(lower) * pose.Rotation;
        twist = Mathf.Clamp(twist + Mathf.DeltaAngle(twist, 2 * Mathf.Rad2Deg * Mathf.Atan2(turn.z, turn.w)), -MostTwist, MostTwist);
        for (int k = 0; k < 3; k++) twists[k].rotation = lower * Quaternion.Euler(0, 0, twist * (k + 1) / 3) * twistRest[k];
        hand.SetPositionAndRotation(pose.Wrist, pose.Rotation * handRest);
        var ahead = Quaternion.Euler(0, 0, -twist) * turn * Vector3.forward;
        float bow = Mathf.Atan2(-ahead.y, Mathf.Max(ahead.z, 0.01f)) * Mathf.Rad2Deg, folded = Vector3.Angle(up, along);
        Shape(skin, wrists[0], bow / 80);
        Shape(skin, wrists[1], bow / -70);
        Shape(skin, wrists[2], Mathf.Min(1, bow / -43));
        for (int b = 0; b < 3; b++) Shape(coat, folds[b], Mathf.Min(Mathf.InverseLerp(stops[b], stops[b + 1], folded), b < 2 ? Mathf.InverseLerp(stops[b + 2], stops[b + 1], folded) : 1));
        // Slack cloth lies on the wrist from above and hangs below it, however the arm is turned.
        var down = Quaternion.Inverse(lower * Quaternion.Euler(0, 0, twist * 0.85f)) * Vector3.down;
        if (hangs[0] >= 0) { coat.SetBlendShapeWeight(hangs[0], -100 * down.x); coat.SetBlendShapeWeight(hangs[1], 100 * down.y); }
        for (int k = 0; k < 2; k++) palms[k].rotation = pose.Rotation * HandShape.Hollow(pose, side, 3 + k, out _) * palmRest[k];
        for (int p = 1; p < 5; p++) Shape(skin, pressed[p], (int)pose.Pressed.by == p ? pose.Pressed.much : 0);
        Shade(pose.Pressed.by, pose.Pressed.much);
        float water = WaterLevel.Still(pose.Wrist), low = pose.Wrist.y;
        for (int f = 0; f < 5; f++)
        {
            HandShape.Finger(pose, side, f, joints, turns);
            low = Mathf.Min(low, joints[3].y);
            if (closing[f] >= 0) skin.SetBlendShapeWeight(closing[f], Shut(pose, f > 0 ? f : 1) * (f > 0 ? 100 : 100 * Mathf.Clamp01(1.4f - Vector3.Angle(pose.Thumb, lying) / 40)));
            for (int j = 0; j < 3; j++)
            {
                bones[f, j].rotation = turns[j] * rest[f, j];
                float bent = Mathf.Clamp(pose.Bend[f, j] / full[j], 0, 1.1f);
                if (shapes[f, j] >= 0) skin.SetBlendShapeWeight(shapes[f, j], bent * bent * 100);
            }
        }
        // The skin's shadow map is that of a closed hand: an open one keeps a fifth of it.
        float closed = 0;
        for (int f = 1; f < 5; f++) closed += (pose.Bend[f, 0] + pose.Bend[f, 1]) / 600;
        closed = Mathf.Clamp01(closed);
        if (Mathf.Abs(closed - closedShown) > 0.02f || openShown != Open)
        {
            skinLook.SetFloat(shadeLeast, Mathf.Lerp(0.8f, 0.15f, closedShown = closed) * (openShown = Open));
            skinLook.SetFloat(shadeMost, Open);
            skinLook.SetFloat(relief, Mathf.Lerp(1, 0.5f, closed)); // skin drawn tight over bent joints loses its wrinkles
        }
        if (low < water) Wet(1);
        if (pose.Wrist.y < water + 0.03f) cuffWetAt = Time.time;
        Dry(pose.Wrist.y < water - 0.02f);
        if (cuffShown > 0) Soak(pose, water); else soaked = 0;
    }

    void Shade(HandPose.Press by, float much)
    {
        var now = by == HandPose.Press.None ? default : (int)by % 2 == 1 ? new Vector4(much, 0) : new Vector4(0, much); // Rod and Crank are the first channel of their arm, Fly and Line the second
        if ((now - heldShown).sqrMagnitude < 1e-4f && now != default == (heldShown != default)) return;
        skinLook.SetVector(held, heldShown = now);
        for (int p = 1; p < 5; p++) if (shades[p])
        {
            shades[p].enabled = (int)by == p && much > 0.01f;
            if (shades[p].enabled) shades[p].sharedMaterial.SetFloat(muchOf, much);
        }
    }

    /// A round thing with no collider.
    internal static GameObject Bare(PrimitiveType kind)
    {
        var made = GameObject.CreatePrimitive(kind);
        if (Application.isPlaying) Destroy(made.GetComponent<Collider>()); else DestroyImmediate(made.GetComponent<Collider>());
        return made;
    }

    /// On the wall one looks down past one's own shoulders: there the jacket's (StandInLegs) lie over the sleeve's end, and the ball would show through.
    public void Join(bool jacket) => ball.gameObject.SetActive(!jacket);

    static float Shut(HandPose pose, int f) => Mathf.Pow(Mathf.Clamp01((pose.Bend[f, 0] + pose.Bend[f, 1]) / shut[f]), 3);
    static void Shape(SkinnedMeshRenderer on, int shape, float weight) { if (shape >= 0) on.SetBlendShapeWeight(shape, Mathf.Clamp(weight, 0, 1.1f) * 100); }

    /// Water on the skin: 1 straight out of the lake, less from a wet fish. It never makes a wet hand drier.
    public void Wet(float amount) => skinWetAt = Mathf.Max(skinWetAt, Time.time - SkinDries * (1 - amount));

    bool dived;
    /// The wrist is under water.
    public bool Dived => dived;
    float deep; // 0 in the air to 1 under water, over half a second
    /// How dark the wet cloth is under water, by what it is out of it. The water's own light lies over it there: as dark as out of it, it came to 0.7 of the bed (0.45 as dark, to the very bed), and the hands seemed cut off at the wrist. Not above 1.2: at 1.6 the wet cloth over the water, which takes the same number, was a pitch black band.
    public static float Sunk = 1.2f;

    /// `under`: in the water itself nothing wet shines. Skin and sleeve looked like wax there.
    void Dry(bool under)
    {
        float wet = Mathf.Clamp01(1 - (Time.time - skinWetAt) / SkinDries), cuff = Mathf.Clamp01(1 - (Time.time - cuffWetAt) / CuffDries);
        if (Mathf.Abs(wet - skinShown) > 0.01f || under != dived)
        {
            skinShown = wet;
            skinLook.SetFloat(albedo, wet * (under ? 0.9f : 0.5f)); // in full it was orange wax in the sun
            skinLook.SetFloat(smooth, under ? 0 : wet * 0.4f); // above that every edge towards the sun flashed white
            skinLook.SetFloat(normal, wet * wet); // the drops go before the film
        }
        float sinks = Mathf.MoveTowards(deep, under ? 1 : 0, Application.isPlaying ? Time.deltaTime / 0.5f : 1);
        if (Mathf.Abs(cuff - cuffShown) > 0.01f || under != dived || sinks != deep)
        {
            (cuffShown, deep) = (cuff, sinks);
            coatLook.SetFloat(albedo, cuff * Mathf.Lerp(1, Sunk, deep));
            coatLook.SetFloat(smooth, under ? 0 : cuff);
            coatLook.SetColor(mirror, new Color(0.005f, 0.005f, 0.005f) * (under ? 0 : cuff)); // dry cloth has none
        }
        dived = under;
    }

    /// How far from the hem, in metres along the sleeve, the arm lies under `level`.
    static float Dipped(HandPose pose, float level)
    {
        float Under(float low, float high) => low >= level ? 0 : high < level ? 1 : (level - low) / (high - low);
        float below = Under(pose.Wrist.y, pose.Elbow.y);
        return below < 1 ? below * HandShape.Forearm : HandShape.Forearm + Under(pose.Elbow.y, pose.Shoulder.y) * HandShape.UpperArm;
    }

    /// Lays the wet of Tools/hands/soak.py from the hem to where water has climbed. Left out under the lake, which darkens cloth less, the arm was cut in two at its line: brown above, green below.
    void Soak(HandPose pose, float water)
    {
        float climbed = Dipped(pose, water) + 0.07f;
        if (climbed < soaked + 0.002f) return;
        soaked = climbed;
        coatLook.SetVector(soak, new Vector4(1, 3 * SleeveLong, 0, 0.75f - 3 * soaked));
    }

    void OnDestroy()
    {
        if (Application.isPlaying) { Destroy(skinLook); Destroy(coatLook); foreach (var s in shades) if (s) Destroy(s.sharedMaterial); } else { DestroyImmediate(skinLook); DestroyImmediate(coatLook); }
    }
}
