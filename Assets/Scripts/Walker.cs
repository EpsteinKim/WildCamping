using UnityEngine;
using UnityEngine.InputSystem;

/// First-person exploring: WASD, mouse, Shift to run, Space to jump. Wading stops at waist depth.
[RequireComponent(typeof(CharacterController))]
public class Walker : MonoBehaviour
{
    const float Walk = 2.4f, Run = 6.2f, Jump = 3.1f, Wade = -0.9f, // a jump is half a metre
        Steepest = 1.2f, // rise over run that can still be walked, the controller's 50 degrees
        Edge = Landscape.Size / 2 - 30;

    CharacterController body;
    Transform eye;
    float pitch, fall, lag; // lag: how far the eyes still are from where a step up or down has put the body
    bool seated, held; // held: the feet were kept on the ground in the last frame
    Vector3 move, rest, shown, ground = Vector3.up;

    /// While seated the view stays free but the legs do nothing.
    public bool Seated { get => seated; set { if (value) Level(); seated = value; } }
    /// Camera, prints or rock in the hands: the other tools stay away until it is false again.
    [System.NonSerialized] public bool HandsFull;
    public float Pitch { get => pitch; set => pitch = Mathf.Clamp(value, -85, 85); }

    void Awake()
    {
        body = GetComponent<CharacterController>();
        eye = GetComponentInChildren<Camera>().transform;
    }

    /// Climbing and falls switch this off and on; carry on from where they left the view, standing still.
    void OnEnable()
    {
        pitch = Mathf.DeltaAngle(0, eye.localEulerAngles.x);
        fall = 0;
        move = Vector3.zero;
    }

    void OnDisable() => Level();

    /// The eyes at their own height again, before something else takes them over.
    void Level()
    {
        if (lag != 0 && eye.localPosition == shown) eye.localPosition = rest;
        lag = 0;
    }

    /// A stone lifts the body at once; the eyes follow it softly.
    void Follow(float jolt)
    {
        if (lag != 0 && eye.localPosition != shown) lag = 0; // something else has moved them
        if (lag == 0 && jolt == 0) return;
        if (lag == 0) rest = eye.localPosition;
        lag = Mathf.Clamp(lag * Mathf.Exp(-9 * Time.deltaTime) - jolt, -0.4f, 0.4f);
        if (Mathf.Abs(lag) < 0.001f) lag = 0;
        eye.localPosition = shown = rest + Vector3.up * lag;
    }

    void OnControllerColliderHit(ControllerColliderHit hit) { if (hit.normal.y > 0.6f) ground = Vector3.Slerp(ground, hit.normal, 0.2f); }

    void Update()
    {
        if (Time.timeScale == 0) return;

        bool free = Cursor.lockState == CursorLockMode.Locked;
        if (free)
        {
            var look = Settings.Look();
            transform.Rotate(0, look.x, 0);
            pitch = Mathf.Clamp(pitch - look.y, -85, 85);
        }
        eye.localRotation = Quaternion.Euler(pitch, 0, 0);
        if (seated) { move = Vector3.zero; return; }

        float Axis(Key plus, Key minus) => !free ? 0 : Controls.Axis(plus, minus);
        var want = transform.rotation * Vector3.ClampMagnitude(new Vector3(Axis(Key.D, Key.A), 0, Axis(Key.W, Key.S)), 1);
        want *= Controls.Running ? Run : Walk;
        // The same pace along the ground on a slope, and slower the steeper it climbs.
        float rise = -Vector3.Dot(ground, want.normalized) / ground.y;
        want *= (1 - 0.35f * Mathf.Clamp01(rise)) / Mathf.Sqrt(1 + rise * rise);
        // A stream slows the legs and carries them a little.
        var push = Brook.Push(transform.position, out float wading);
        want = want * (1 - 0.5f * Mathf.Clamp01(wading / 0.8f)) + push;
        move = Vector3.Lerp(move, want, 1 - Mathf.Exp(-8 * Time.deltaTime));

        bool stood = body.isGrounded, jumps = stood && free && Controls.Pressed(Key.Space);
        // Walking down a slope, the feet stay on it; stepping off an edge, the fall begins from rest.
        if (stood) fall = jumps ? Jump : -2 - move.magnitude * Steepest;
        else fall = (held ? 0 : fall) - 9.81f * Time.deltaTime;
        held = stood && !jumps;

        var before = transform.position;
        body.Move((move + Vector3.up * fall) * Time.deltaTime);
        var p = transform.position;
        float up = p.y - before.y, slope = new Vector2(p.x - before.x, p.z - before.z).magnitude * 0.35f; // the eyes keep up with gentle ground
        Follow(held && body.isGrounded ? up - Mathf.Clamp(up, -slope, slope) : 0);
        float water = Brook.Level(p);
        bool tooDeep = p.y < WaterLevel.Still(p) + Wade && p.y < before.y;
        bool outside = Mathf.Abs(p.x) > Edge || Mathf.Abs(p.z) > Edge;
        if (!tooDeep && !outside) return;
        body.enabled = false;
        // Whoever fell into the plunge pool is washed to its outflow, a little higher than Wade: with the feet set down right at that limit, every step out was taken back.
        float afloat = Mathf.Max(before.y, water + Wade + 0.05f);
        transform.position = tooDeep && !stood && !float.IsNaN(water) ? Vector3.MoveTowards(new Vector3(before.x, afloat, before.z), new Vector3(Brook.Down[4].at.x, afloat, Brook.Down[4].at.y), 1.8f * Time.deltaTime) : before;
        body.enabled = true;
        move = Vector3.zero;
    }
}
