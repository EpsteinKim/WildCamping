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
    /// Nothing is taken up, though the hands are empty (the first sight of the lake, lying in the sleeping bag): nothing is said of them.
    [System.NonSerialized] public bool Gazing;
    public float Pitch { get => pitch; set => pitch = Mathf.Clamp(value, -85, 85); }

    void Awake()
    {
        body = GetComponent<CharacterController>();
        eye = GetComponentInChildren<Camera>().transform;
        eye.gameObject.AddComponent<ClearEye>();
    }

    /// Climbing and falls switch this off and on; carry on from where they left the view, standing still.
    void OnEnable()
    {
        pitch = Mathf.DeltaAngle(0, eye.localEulerAngles.x);
        fall = 0;
        move = Vector3.zero;
    }

    void OnDisable() => Level();

    /// Turns the view a share of what is missing towards `look`: called every frame it follows softly what the hands do, and the mouse stays free besides.
    public void Toward(Vector3 look, float share)
    {
        transform.Rotate(0, Mathf.DeltaAngle(transform.eulerAngles.y, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg) * share, 0);
        Pitch += (-Mathf.Atan2(look.y, new Vector2(look.x, look.z).magnitude) * Mathf.Rad2Deg - Pitch) * share;
    }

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

    /// Whether a body with its feet there would be inside a boulder: its shell all round and overhead, seen from behind. Overlap tests only meet the shell itself.
    public static bool Buried(Vector3 feet) => Shell(feet + Vector3.up) || Shell(feet + Vector3.up * 0.35f); // the second for one that ends below the breast

    /// Rocks and hollow logs only: a tent, the hut and the hot spring's water look the same from within.
    static Collider Shell(Vector3 at)
    {
        bool were = Physics.queriesHitBackfaces;
        Physics.queriesHitBackfaces = true;
        Collider shell = null;
        int behind = 0;
        for (int i = 0; i < 9; i++)
        {
            var way = i == 0 ? Vector3.up : Quaternion.Euler(0, i * 45, 0) * Vector3.forward;
            bool back = Physics.Raycast(at, way, out var hit, 30, ~0, QueryTriggerInteraction.Ignore) && Vector3.Dot(hit.normal, way) > 0;
            if (i == 0) { if (!back || !(hit.collider.name.StartsWith("rock") || hit.collider.name is "snag" or "cairn")) break; shell = hit.collider; }
            else if (back && hit.collider == shell) behind++;
        }
        Physics.queriesHitBackfaces = were;
        return behind >= 6 ? shell : null; // a fold of the shell may show its front
    }

    /// The same place; inside a boulder, its top if one can stand there and climb down unhurt, or else the nearest open ground.
    public static Vector3 Free(Vector3 feet)
    {
        if (!Buried(feet)) return feet;
        if (Open(feet, out var top) && top.collider is not TerrainCollider && top.normal.y > 0.8f && top.point.y - feet.y < ClimbSim.StumbleDrop && Roomy(top.point)) return top.point;
        for (float r = 0.5f; r < 20; r += 0.25f)
            for (int i = 0; i < 24; i++)
            {
                if (!Open(feet + Quaternion.Euler(0, i * 15, 0) * Vector3.forward * r, out var hit) || hit.collider is not TerrainCollider || hit.normal.y < 0.7f) continue;
                var p = hit.point;
                if (Mathf.Abs(p.y - feet.y) > 5) continue; // not down a cliff
                if (p.y > WaterLevel.Still(p) - 0.5f && Roomy(p)) return p;
            }
        return feet;

        static bool Open(Vector3 p, out RaycastHit hit) => Physics.Raycast(new Vector3(p.x, 2000, p.z), Vector3.down, out hit, 4000, ~0, QueryTriggerInteraction.Ignore);
        static bool Roomy(Vector3 p) => !Buried(p) && !Physics.CheckCapsule(p + Vector3.up * 0.8f, p + Vector3.up * 1.3f, 0.5f, ~0, QueryTriggerInteraction.Ignore);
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
        if (tooDeep && !stood && !outside && !float.IsNaN(water) && !Brook.InPool(p))
        {
            // Jumped into the deep bend of the brook: one floats, and gets out where one likes.
            (body.enabled, fall) = (false, 0);
            transform.position = new Vector3(p.x, Mathf.Max(before.y, water + Wade + 0.05f), p.z);
            body.enabled = true;
            return;
        }
        body.enabled = false;
        // Whoever fell into the plunge pool is washed to its outflow, a little higher than Wade: with the feet set down right at that limit, every step out was taken back.
        float afloat = Mathf.Max(before.y, water + Wade + 0.05f);
        transform.position = tooDeep && !stood && !float.IsNaN(water) ? Vector3.MoveTowards(new Vector3(before.x, afloat, before.z), new Vector3(Brook.Down[4].at.x, afloat, Brook.Down[4].at.y), 1.8f * Time.deltaTime) : before;
        body.enabled = true;
        move = Vector3.zero;
    }
}
