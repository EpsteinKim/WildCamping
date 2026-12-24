using UnityEngine;
using UnityEngine.InputSystem;

/// The cairn on the summit. Whoever comes up lays one stone on it, once; it stays there for good.
public class SummitStone : MonoBehaviour
{
    public Transform player, stone; // the stone lies beside the cairn until it is laid
    public Pose place;              // where it belongs on top
    public Arm hand;
    public AudioClip[] sounds;

    public static bool Laid { get; private set; }

    const float Reach = 2, Seconds = 3.4f;

    Pose ground;
    Arm arm;
    readonly HandPose pose = new();
    Transform eye;
    Walker walker;
    float t = -1;
    bool put;

    void Start()
    {
        ground = new Pose(stone.position, stone.rotation);
        eye = player.GetComponentInChildren<Camera>().transform;
        walker = player.GetComponent<Walker>();
        Save.Part("cairn", () => Laid, laid =>
        {
            Laid = laid;
            var at = laid ? place : ground;
            stone.SetPositionAndRotation(at.position, at.rotation);
        });
    }

    void LateUpdate()
    {
        if (t >= 0) { Lay(Time.deltaTime); return; }
        if (Laid || (player.position - place.position).sqrMagnitude > Reach * Reach || walker.HandsFull || walker.Seated || !walker.enabled || player.TryGetComponent<Camper>(out var camper) && !camper.HandsFree) return;
        // The page that lies here also answers to E; it wins when it is looked at.
        var to = place.position - eye.position;
        if (Vector3.Dot(to.normalized, eye.forward) < 0.8f) return;
        Hint.Offer("E  돌 하나 얹기");
        if (Cursor.lockState != CursorLockMode.Locked || !Controls.Pressed(Key.E)) return;
        Begin();
    }

    public void Begin()
    {
        t = turned = 0;
        put = false;
        walker.HandsFull = walker.Seated = true; // feet stand still meanwhile
        arm = Instantiate(hand);
    }

    static float Ease(float from, float to, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, x));

    /// Down to the stone, up before the chest, over to the top of the cairn, let go, and away.
    public void Lay(float dt)
    {
        t += dt;
        float u = t / Seconds;
        var chest = eye.position + Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(0.1f, -0.26f, 0.46f);
        var away = eye.position + Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(0.32f, -0.6f, 0.2f);
        // The eyes are 1.65 m up and the arm is short, so the body bends down and reaches over: the view goes along.
        float bend = Ease(0, 0.22f, u) * (1 - Ease(0.3f, 0.5f, u)), lean = Ease(0.5f, 0.7f, u) * (1 - Ease(0.82f, 1, u));
        // The eyes go to the stone, then to its place, as far as the mouse does not already look there.
        Face(ground.position, Ease(0, 0.2f, u) - Ease(0, 0.2f, u - dt / Seconds));
        Face(place.position, Ease(0.3f, 0.52f, u) - Ease(0.3f, 0.52f, u - dt / Seconds));
        var level = Quaternion.Inverse(player.rotation);
        eye.localPosition = Vector3.up * 1.65f + level * (Near(ground.position) * bend + Near(place.position) * lean) * Settings.HeadMovement;

        if (u > 0.24f && u < 0.78f)
        {
            var a = u < 0.5f ? ground : new Pose(chest, Quaternion.Slerp(ground.rotation, place.rotation, 0.5f));
            var b = u < 0.5f ? new Pose(chest, Quaternion.Slerp(ground.rotation, place.rotation, 0.5f)) : place;
            float k = u < 0.5f ? Ease(0.24f, 0.46f, u) : Ease(0.52f, 0.74f, u);
            var lift = Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.07f);
            stone.SetPositionAndRotation(Vector3.Lerp(a.position, b.position, k) + lift, Quaternion.Slerp(a.rotation, b.rotation, k));
        }
        if (u >= 0.76f && !put)
        {
            put = true;
            stone.SetPositionAndRotation(place.position, place.rotation);
            Voices.Play(sounds, place.position, 0.7f, 1.5f);
        }

        // The hand lies over the stone from the right, thumb on the near side and fingers round the far one.
        var box = stone.GetComponentInChildren<Renderer>().localBounds;
        var shape = stone.GetComponentInChildren<Renderer>().transform;
        var half = Vector3.Scale(box.extents, shape.lossyScale);
        float size = (half.x + half.y + half.z - Mathf.Max(half.x, half.y, half.z)) * 0.46f; // it is no cylinder: a little less than the mean of the two shorter ones
        var yaw = Quaternion.Euler(0, eye.eulerAngles.y, 0);
        float open = 1 - Ease(0.18f, 0.24f, u) + Ease(0.76f, 0.82f, u);
        var held = shape.TransformPoint(box.center);
        // From above and back up again: from the side the fingers went through it.
        var over = held + Vector3.up * 0.1f;
        var hold = u < 0.24f ? Vector3.Lerp(Vector3.Lerp(away, over, Ease(0, 0.16f, u)), held, Ease(0.12f, 0.22f, u)) : u < 0.8f ? held : Vector3.Lerp(Vector3.Lerp(held, over, Ease(0.8f, 0.88f, u)), away, Ease(0.84f, 1, u));
        Hands.Fist(pose, 1, hold, yaw * new Vector3(-0.92f, 0, 0.38f), yaw * new Vector3(0.25f, 0.95f, -0.1f), size, 0.03f);
        for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) pose.Bend[f, j] = Mathf.Lerp(pose.Bend[f, j], HandShape.Loose(f, j, 1), open);
        pose.Shoulder = eye.position + Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(0.2f, -0.28f, -0.02f);
        pose.Shoulder -= eye.forward * Mathf.Max(0, Vector3.Dot(pose.Shoulder - eye.position, eye.forward) + 0.12f); // or one looks into the sleeve
        var arm_ = pose.Wrist - pose.Shoulder;
        float most = HandShape.UpperArm + HandShape.Forearm - 0.01f;
        if (arm_.magnitude > most) pose.Shoulder = pose.Wrist - arm_.normalized * most;
        pose.Elbow = HandShape.Middle(pose.Shoulder, pose.Wrist, HandShape.UpperArm, HandShape.Forearm, player.right * 1.2f + Vector3.down);
        arm.Pose(pose);

        if (u < 1) return;
        t = -1;
        eye.localPosition = Vector3.up * 1.65f;
        if (Application.isPlaying) Destroy(arm.gameObject); else DestroyImmediate(arm.gameObject);
        walker.HandsFull = walker.Seated = false;
        Laid = true;
        Save.Write();
        Hint.Say("앞서 온 사람들의 돌 위에 하나를 얹었다");
        if (Music.Now) Music.Now.Ask(Mood.View);
    }

    float turned;

    /// Turns by a share of the way that is left, so that all shares of one look end on the target.
    void Face(Vector3 at, float step)
    {
        if (step <= 0) { if (turned > 0.999f) turned = 0; return; }
        float share = Mathf.Clamp01(step / Mathf.Max(1e-4f, 1 - turned));
        turned += step;
        var to = at - eye.position;
        player.Rotate(0, Mathf.DeltaAngle(player.eulerAngles.y, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg) * share, 0);
        walker.Pitch += (-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg - walker.Pitch) * share;
        eye.localRotation = Quaternion.Euler(walker.Pitch, 0, 0);
    }

    /// How far the eyes have to move for the arm to reach a place.
    Vector3 Near(Vector3 at)
    {
        var to = at + Vector3.up * 0.12f - (player.position + Vector3.up * 1.65f);
        return to.normalized * Mathf.Max(0, to.magnitude - 0.62f);
    }
}
