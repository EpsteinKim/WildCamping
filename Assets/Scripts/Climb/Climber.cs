using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// Climbing for the player: keys, view, arm poses, pitons and rope. What happens on the wall is decided in ClimbSim.
/// E takes hold of rock or steps off. Left and right button move that hand, with Shift that foot. WASD shifts the weight, W at an edge climbs over.
/// F held drives a piton or takes out the one looked at, Space lets go. On top, F held hauls in the rope and the pitons with it.
[DefaultExecutionOrder(60)]
public class Climber : MonoBehaviour
{
    public Material rope;
    public GameObject piton, carabiner;
    public AudioClip[] touches = { }, strikes = { };

    /// Set by the automatic climb, which then calls Tick itself.
    [System.NonSerialized] public bool bot;
    public ClimbSim Sim { get; private set; }
    public bool Climbing { get; private set; }
    /// Left and right arm, for whatever draws them.
    public readonly HandPose[] Hands = { new(), new() };

    const float EyeHeight = 1.65f;

    readonly HandPose[] grips = { new(), new() };
    readonly Vector3[] gripped = new Vector3[2];
    readonly float[] closed = new float[2];
    readonly Dictionary<ClimbSim.Piton, Transform> placed = new();
    static readonly RaycastHit[] none = new RaycastHit[1];

    Transform eye, held, hatchet; // hatchet: the camper's own, whose back drives the pitons
    readonly HandHold[] onHatchet = new HandHold[2], onPiton = new HandHold[2];
    readonly Vector3[] swung = new Vector3[2]; // how far from its limb a hand is drawn: it dies away when the hatchet is back in the belt
    CharacterController body;
    Walker walker;
    Falls falls;
    Angler angler;
    Camper camper;
    LineRenderer line;
    Transform knot;
    Vector3 ease, sway;
    float yaw, pitch, roll, clock, asking; // asking: seconds F is held and no piton goes in
    bool driven; // one went in, or none is left, since F was pressed
    bool near;
    float climbed, risen, top, easing, idle; // seconds on rock since the first lesson was learnt; W held; how high the hips have been; how long the way down is spoken of
    readonly bool[] aimed = new bool[2];
    /// For the guide: the hold a hand would take where the eyes rest, and whether it lies out of reach.
    public Hold Aim { get; private set; }
    [System.NonSerialized] public bool AimFar;
    float seek;
    string fell; // why, in the words for the next time
    float haul;

    void Start()
    {
        Setup();
        Save.Part("pitons", () => Sim.Carried, n => Sim.Carried = Mathf.Clamp(n, 0, ClimbSim.Rack));
        Frame.Rested += Refresh;
        falls.Woke += Refresh;
    }

    void OnDestroy() => Frame.Rested -= Refresh;

    /// A rest in camp: fresh arms, and the spare pitons from the pack.
    void Refresh() { Sim.Rest(60); Sim.Carried = ClimbSim.Rack; }

    public void Setup()
    {
        eye = GetComponentInChildren<Camera>().transform;
        body = GetComponent<CharacterController>();
        walker = GetComponent<Walker>();
        falls = GetComponent<Falls>();
        angler = GetComponent<Angler>();
        camper = GetComponent<Camper>();
        Sim = new ClimbSim();
        Sim.Happened += On;
        line = new GameObject("Climbing rope").AddComponent<LineRenderer>();
        line.sharedMaterial = rope;
        line.startWidth = line.endWidth = 0.0095f;
        line.numCornerVertices = 3;
        line.generateLightingData = true; // or it is half as bright as its own knot
        (line.textureMode, line.textureScale) = (LineTextureMode.Tile, new Vector2(1 / 0.072f, 1)); // LONG in Tools/make_rope.py
        line.enabled = false;
        held = Make(piton);
        held.gameObject.SetActive(false);
        for (int i = 0; i < 2; i++) onPiton[i] = HandHold.Pinch(held, new Vector3(0, 0.03f, 0), Vector3.down, new Vector3(i == 0 ? 0.6f : -0.6f, 0, -0.8f)); // by its eye, the blade towards the rock, the hand below it on its own side
        if (!TryGetComponent<Chopper>(out var chopper) || !chopper.hatchet) return;
        hatchet = Make(chopper.hatchet.gameObject);
        hatchet.localScale = chopper.hatchet.lossyScale;
        foreach (var c in hatchet.GetComponentsInChildren<Collider>()) c.enabled = false;
        for (int i = 0; i < 2; i++) onHatchet[i] = new HandHold(hatchet, Held, Vector3.up, i == 0 ? Vector3.right : Vector3.left, 0.016f);
        hatchet.gameObject.SetActive(false);
    }

    static readonly Vector3 Held = new(0, 0.115f, 0.008f); // well up the handle, as one holds it for short blows

    /// The hatchet comes up from the belt, is laid on the piton's head, drawn back and driven, and goes back.
    void Knock(int i, int side, float t, HandPose pose)
    {
        static float Ease(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        const float gone = 0.24f; // the hand is down at the belt
        var from = pose.Wrist;
        void Into(HandHold hold, float share)
        {
            hold.Place(side, onIt);
            pose.Wrist = Vector3.Lerp(pose.Wrist, onIt.Wrist, share);
            pose.Rotation = Quaternion.Slerp(pose.Rotation, onIt.Rotation, share);
            pose.Fingers(pose, onIt, share);
        }
        Into(onPiton[i], Ease(0, 0.2f, t));
        swung[i] = pose.Wrist - from;
        if (t < ClimbSim.Placed || !hatchet) return;
        float beat = (t - ClimbSim.Fetched) / ClimbSim.Beat, f = beat - Mathf.Floor(beat), back = beat is < 0 or >= 5 ? 0 : f < 0.72f ? Ease(0, 0.72f, f) : 1 - Mathf.Pow(Mathf.InverseLerp(0.72f, 1, f), 2);
        float up = Ease(ClimbSim.Placed + gone, ClimbSim.Fetched, t) * (1 - Ease(ClimbSim.Struck + 0.05f, ClimbSim.Stowed, t));
        // The handle lies out to the hand's own side, its end a little lower and off the rock for the knuckles: straight down, the hand was below the view. The back of the head strikes, so the edge looks away from the rock.
        var haft = (Vector3.up * 0.3f - Sim.Right * (side * 0.9f) - Sim.Out * 0.25f).normalized;
        var turn = Quaternion.AngleAxis(24 * back, Vector3.Cross(haft, Sim.Out)) * Quaternion.LookRotation(Vector3.ProjectOnPlane(Sim.Out, haft), haft);
        var level = Quaternion.LookRotation(Vector3.ProjectOnPlane(Sim.Out, haft), haft);
        float size = hatchet.localScale.x;
        var head = Sim.PitonSpot.Point + Sim.Out * (Driven + 0.036f);
        // It turns about the hand, which itself goes back a little.
        var fist = head - level * (new Vector3(0, 0.205f, -0.003f) - Held) * size + Sim.Out * (0.04f * back) + (Vector3.down * 0.42f + Sim.Right * (side * 0.12f)) * (1 - up);
        hatchet.SetPositionAndRotation(fist - turn * Held * size, turn);
        hatchet.gameObject.SetActive(t > ClimbSim.Placed + gone);
        Into(onHatchet[i], Ease(ClimbSim.Placed, ClimbSim.Placed + gone, t));
        swung[i] = pose.Wrist - from;
    }

    readonly HandPose onIt = new();
    /// How far the piton stands out of the rock.
    float Driven => Mathf.Lerp(0.1f, 0.012f, Sim.PitonDepth);

    static Transform Make(GameObject model)
    {
        var go = Instantiate(model);
        go.name = model.name;
        return go.transform;
    }

    void On(ClimbEvent e, Vector3 at, float strength)
    {
        if (e == ClimbEvent.PitonSet)
        {
            var p = Make(piton);
            p.SetPositionAndRotation(at + Sim.Out * 0.012f, Quaternion.LookRotation(Vector3.up, Sim.Out));
            var c = Make(carabiner);
            // Over the side of the eye and flat before the rock, on which it lies with the knot where the rock comes out below: across, its inner half was within.
            Vector3 top = at + Sim.Out * 0.028f + Sim.Right * 0.016f, low = top + Vector3.down * 0.15f;
            if (Physics.Raycast(low + Sim.Out * 0.3f, -Sim.Out, out var rock, 0.3f, ~0, QueryTriggerInteraction.Ignore)) low = rock.point + Sim.Out * 0.016f;
            var hang = (top - low).normalized;
            c.SetPositionAndRotation(top, Quaternion.LookRotation(Vector3.ProjectOnPlane(Sim.Out, hang), hang));
            c.SetParent(p, true);
            placed[Sim.Pitons[^1]] = p;
            Say(Sim.Carried > 0 ? $"남은 피톤 {Sim.Carried}개" : "마지막 피톤(쇠못)이었다. 박힌 것을 바라보고 F를 누르고 있으면 뺍니다");
        }
        if (e is ClimbEvent.PitonRipped or ClimbEvent.PitonPulled)
            foreach (var (piton, thing) in new List<KeyValuePair<ClimbSim.Piton, Transform>>(placed))
            {
                if (piton.Point != at) continue;
                placed.Remove(piton);
                if (Application.isPlaying) Destroy(thing.gameObject); else DestroyImmediate(thing.gameObject);
            }
        if (e is ClimbEvent.Grab or ClimbEvent.Step) Voices.Play(touches, at, e == ClimbEvent.Grab ? 0.16f : 0.28f, 1, 1.15f);
        if (e == ClimbEvent.Slip) Voices.Play(touches, at, 0.6f, 1, 0.8f);
        if (e == ClimbEvent.Slip && strength == 1) Off(Sim.Limbs[(Sim.Limbs[0].At - at).sqrMagnitude < (Sim.Limbs[1].At - at).sqrMagnitude ? 0 : 1]);
        if (e == ClimbEvent.Grab) fell = null;
        if (e is ClimbEvent.PitonStrike or ClimbEvent.PitonPulled) Voices.Play(strikes, at, 0.8f, 2, 1.2f + 0.1f * Sim.PitonDepth);
        if (e == ClimbEvent.NoPiton) Say("피톤(쇠못)이 남지 않았다. 박힌 것을 바라보고 F를 누르고 있으면 뺍니다");
        if (e == ClimbEvent.Bump) sway += Vector3.ClampMagnitude(eye.InverseTransformVector(Sim.Out), 1) * Mathf.Min(0.05f, strength * 0.01f);
        if (e == ClimbEvent.RopeCaught) Say("W 줄을 타고 오르기  /  S 내려가기  /  E 바위 잡기");
    }

    static void Say(string text) => Hint.Say(text);

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (bot || Time.timeScale == 0) return;
        bool active = Cursor.lockState == CursorLockMode.Locked && !falls.Busy;
        Sim.Warm = Warmth.Level;
        if (!Climbing)
        {
            Sim.Rest(dt);
            Settle(dt);
            if (active && walker.enabled && !walker.HandsFull && !walker.Seated && (!camper || camper.HandsFree)) Haul(dt, Controls.Held(Key.F));
            near = active && !(angler && angler.Engaged) && walker.enabled && !walker.Seated && !walker.HandsFull && (!camper || camper.HandsFree) && Physics.RaycastNonAlloc(eye.position, eye.forward, none, 1.3f, ~0, QueryTriggerInteraction.Ignore) > 0 && none[0].normal.y < 0.5f && none[0].collider is MeshCollider && !none[0].collider.GetComponentInParent<CampSpot>();
            if (near) Hint.Offer("E  바위 잡기");
            if (near && Controls.Pressed(Key.E)) Take();
            return;
        }
        ClimbInput input = default;
        if (active)
        {
            Turn(Settings.Look());
            bool use = Controls.Pressed(Key.E), hand = Controls.LeftPressed || Controls.RightPressed;
            if (Sim.State == ClimbState.OnRope && (use || hand) && !Sim.StepOff()) Regrab();
            else if (use) Sim.StepOff();
            input = new ClimbInput
            {
                Left = Controls.LeftHeld, Right = Controls.RightHeld, Feet = Controls.Held(Key.LeftShift), Piton = Controls.Held(Key.F),
                Let = Controls.Pressed(Key.Space), Lean = Controls.Axis(Key.D, Key.A), Rise = Controls.Axis(Key.W, Key.S),
            };
        }
        Tick(dt, input);
    }

    /// Standing: the rope comes up hand over hand, one piton after the other; or a single old piton within reach.
    void Haul(float dt, bool pull)
    {
        bool roped = Sim.Pitons.Count > 0;
        var old = roped ? null : Sim.Seen(eye.position, eye.forward);
        if (roped && Vector3.Distance(transform.position, Sim.StandAt) > 9) { Sim.Untie(); line.enabled = false; Say("줄을 풀고 피톤은 바위에 두었다"); return; }
        if (roped) Rope();
        if (!roped && old == null) { haul = 0; return; }
        Hint.Offer(roped ? "F  줄을 당겨 피톤 거두기" : "F  피톤 빼기");
        haul = pull ? haul + dt : 0;
        if (haul < 1.2f) return;
        haul = 0;
        Sim.Take(roped ? Sim.Pitons[^1] : old);
        if (Sim.Pitons.Count == 0) { line.enabled = false; Say($"피톤 {Sim.Carried}개를 챙겼다"); }
    }

    public void Turn(Vector2 look)
    {
        yaw = Mathf.Clamp(yaw + look.x, -120, 120);
        pitch = Mathf.Clamp(pitch - look.y, -85, 85);
    }

    void LookAlong(Vector3 forward)
    {
        yaw = Mathf.DeltaAngle(Quaternion.LookRotation(-Sim.Out).eulerAngles.y, Quaternion.LookRotation(forward).eulerAngles.y);
        pitch = -Mathf.Asin(Mathf.Clamp(forward.y, -1, 1)) * Mathf.Rad2Deg;
    }

    /// From standing to the wall. False when there is nothing to hold.
    public bool Take()
    {
        var from = eye.position;
        var look = eye.forward;
        if (!Sim.Begin(transform.position + Vector3.up * ClimbSim.Stand, from, look)) { Say("여기는 잡을 데가 없다. 금이나 턱이 있는 곳을 보고 E를 누르세요"); return false; }
        Climbing = true;
        near = false;
        walker.enabled = false;
        body.enabled = false;
        Tackle(false);
        LookAlong(look);
        roll = 0;
        ease = from - EyeAt();
        foreach (var g in Hands) g.Wrist = from - Vector3.up * 0.5f;
        (top, easing, fell, over) = (Sim.Hips.y, 0, null, false);
        return true;
    }

    public void Regrab() { if (!Sim.Begin(Sim.Hips, eye.position, eye.forward)) Say("손 닿는 데에 잡을 턱이 없다. W S로 오르내리며 다시 보세요"); }

    /// Fishing uses the same buttons, so the rod is put away on the wall.
    void Tackle(bool out_)
    {
        walker.HandsFull = !out_; // or the camp code would take the rod out again
        if (angler) angler.enabled = out_;
        foreach (Transform t in eye) if (t.name == "Rod") t.gameObject.SetActive(out_);
        foreach (var name in new[] { "Line", "Float" })
            if (GameObject.Find(name) is { } part && part.TryGetComponent<Renderer>(out var r)) r.enabled = out_;
            else if (GameObject.Find(name) is { } group) foreach (var piece in group.GetComponentsInChildren<Renderer>()) piece.enabled = out_;
    }

    Vector3 EyeAt() => Sim.Eye;

    public void Tick(float dt, ClimbInput input)
    {
        if (!Climbing) { Settle(dt); return; }
        clock += dt;
        input.Eye = eye.position;
        input.Look = eye.forward;
        if (Sim.State == ClimbState.OnWall) both = input.Left && input.Right && !input.Feet;
        bool driving = Sim.PitonHand >= 0 && Sim.Limbs[Sim.PitonHand].Time < ClimbSim.Struck, pulling = Sim.Pulled != null;
        Sim.Tick(dt, input);
        if (Sim.State is ClimbState.Standing or ClimbState.Dead) { Leave(); return; }
        if ((seek -= dt) < 0) { seek = 0.1f; Aim = Sim.State == ClimbState.OnWall && Sim.PitonHand < 0 && Settings.Now.guide > 0 && Sim.Seek(out var hold, out AimFar) ? hold : default; }

        // The view: carried by the hips, breathing, rolling a little with the lean, shaking when the grip goes.
        float tremble = 0;
        for (int i = 0; i < 2; i++) tremble = Mathf.Max(tremble, Tremble(i));
        Rumble.Hold(new Vector2(0, 0.4f * Mathf.InverseLerp(0.35f, 1, tremble) * (0.5f + Mathf.PerlinNoise(clock * 18, 63)))); // the tremor in the pad, from where the words speak of it
        Grope(dt);
        Teach(dt, input);
        if (climbed > 30) Hint.While("climb piton", "갈라진 바위틈을 보고 F를 누르고 있으면 도끼로 다섯 번 쳐 피톤(쇠못)을 박습니다. 떨어지면 거기 건 줄이 잡아 줍니다");
        driven = input.Piton && (driven || Sim.PitonHand >= 0 || Sim.Carried == 0);
        float asked = asking;
        asking = input.Piton && !driven ? asking + dt : 0;
        if (driving && Sim.PitonHand < 0 && !input.Piton && Sim.State == ClimbState.OnWall) Say($"피톤이 {(pulling ? "아직 안 빠졌다" : "덜 박혔다")}. 다섯 번 칠 때까지 F를 누르고 있으세요");
        if (asked < 0.8f && asking >= 0.8f) Say("여기는 피톤이 안 들어간다. 두 손으로 잡은 채, 갈라진 바위틈을 보고 F를 누르고 있으세요");
        float breath = Mathf.Sin(Sim.BreathPhase * Mathf.PI * 2);
        sway = Vector3.Lerp(sway, Vector3.zero, 1 - Mathf.Exp(-7 * dt));
        roll = Mathf.Lerp(roll, -input.Lean * 2.5f - Vector3.Dot(Sim.Velocity, Sim.Right) * 2, 1 - Mathf.Exp(-5 * dt));
        ease *= Mathf.Exp(-9 * dt);
        var facing = Quaternion.LookRotation(-Sim.Out);
        transform.SetPositionAndRotation(Sim.Hips - Vector3.up * ClimbSim.Stand, facing * Quaternion.Euler(0, yaw, 0));
        float move = Settings.HeadMovement;
        eye.position = EyeAt() + ease + Vector3.up * (move * breath * Mathf.Lerp(0.003f, 0.012f, Sim.Effort)) + transform.rotation * (sway + Shake(7, tremble * 0.0015f)) * move;
        eye.localRotation = Quaternion.Euler(pitch + move * breath * Mathf.Lerp(0.1f, 0.5f, Sim.Effort), 0, roll * move);
        for (int i = 0; i < 2; i++) Arm(i, dt);
        Rope();
    }

    /// One thing at a time, each until it has been done: a hand, then the body after it. Then by the seconds spent on rock.
    void Teach(float dt, ClimbInput input)
    {
        for (int i = 0; i < 2; i++)
        {
            var l = Sim.Limbs[i];
            if (l.State == LimbState.Reaching) aimed[i] = l.Hold.Found && i != Sim.PitonHand;
            else if (l.On && aimed[i]) { aimed[i] = false; if (l.Hold.Point != l.Last.Point) Hint.Done("climb hand"); }
        }
        risen = Hint.Told("climb hand") && input.Rise > 0 ? risen + dt : risen;
        if (risen > 1) Hint.Done("climb rise");
        top = Mathf.Max(top, Sim.Hips.y);
        over = Sim.State == ClimbState.Mantling;
        if (over) Hint.Done("climb top");
        if (Sim.State != ClimbState.OnWall) return;
        float strength = Mathf.Min(Sim.Limbs[0].Strength, Sim.Limbs[1].Strength);
        // On the way down, or wanting to be: the ground is under the feet and cannot be seen.
        easing = input.Rise < 0 || Sim.Hips.y < top - 0.4f ? 3 : easing - dt;
        bool reaching = Sim.Limbs[0].State == LimbState.Reaching || Sim.Limbs[1].State == LimbState.Reaching;
        bool low = easing > 0 && Sim.Low;
        if (low && Sim.Hips.y < top - 0.4f) Hint.Done("climb down");
        // Told to rest on an edge too shallow for it, one waits until the hands open: a second of that, and it says so instead.
        wearing = Mathf.Clamp01(wearing + (reaching || Sim.Limbs[0].Rests && Sim.Limbs[1].Rests ? -dt : dt));
        if (wearing is 0 or 1) shallow = wearing == 1;
        if (!reaching && low) Hint.Offer("E  내려서기");
        else if (strength < 0.35f && shallow) Hint.Offer("이 턱은 얕아 쉬어도 팔 힘이 빠진다. 더 깊고 넓은 턱으로 손을 옮기세요");
        else if (strength < 0.35f && !Hint.Told("rested")) Hint.Offer("팔 힘이 거의 없다. 깊은 턱에 두 손을 걸고, 움직이지 말고 쉬세요");
        else if (!reaching && !Hint.Told("climb hand")) Hint.Offer("왼쪽 버튼을 누른 채 더 높은 턱을 바라보고, 놓으면 왼손이 잡습니다.  오른쪽 버튼  오른손");
        else if (!reaching && !Hint.Told("climb rise")) Hint.Offer("W를 누르고 있으면 몸이 올라간다. 그러면 더 높은 턱에 손이 닿습니다");
        else if (!reaching && input.Rise < 0 && !Hint.Told("climb down")) Hint.Offer("내려가려면 S로 몸을 낮춘 채, 어깨 아래의 턱으로 한 손씩 옮기세요");
        // Hanging there at a loss, until the top has been reached once: eight seconds, and again after half a minute.
        idle = reaching || input.Rise != 0 || input.Lean != 0 || strength < 0.6f ? 0 : idle + dt;
        if (Hint.Told("climb rise") && !Hint.Told("climb top") && idle > 12 && (idle - 12) % 30 < 8) Hint.Offer("왼쪽 버튼  왼손   오른쪽 버튼  오른손   W  몸 올리기   S  몸 낮추기, 내려가기");
        if (strength < 0.5f) { tired = true; Hint.While("tired", "팔이 떨린다. 두 손으로 큰 턱을 잡고 가만히 매달리면 힘이 돌아온다"); }
        else if (tired && strength > 0.8f)
        {
            tired = false;
            Hint.Done("tired");
            if (Hint.First("rested")) Say("팔 힘이 돌아왔다. 다시 오를 수 있습니다");
        }
        if (!Hint.Told("climb rise")) return;
        climbed += dt;
        if (climbed > 3) Hint.While("climb feet", "발은 저절로 따라온다. Shift 와 버튼으로 발을 직접 디디면 팔이 덜 지칩니다");
        if (climbed > 16) Hint.While("climb lean", "A D  옆으로 기울이기   내려갈 때는 S로 몸을 낮추고 낮은 턱을 잡습니다. 바닥이 가까우면 E  내려서기");
    }
    float wearing; // seconds the hands have hung where they do not rest, up to one
    bool shallow;
    bool tired, both, over; // both: the two hands held out at once; over: the edge, onto a ledge or the top

    /// Why the hands came off, and what to do the next time.
    void Off(Limb l) => fell = l.Strength < 0.3f ? "팔 힘이 다해 손이 풀렸다. 팔이 떨리면 깊은 턱에 두 손으로 매달려 쉬었다 가세요" : "턱이 얕아 손이 미끄러졌다. 더 깊은 턱을 잡고, W로 발에 체중을 실으세요";

    float groping; // seconds a hand or foot has been held out to where it cannot hold
    void Grope(float dt)
    {
        string why = null;
        for (int i = 0; i < 4; i++)
        {
            var l = Sim.Limbs[i];
            if (l.State != LimbState.Reaching || i == Sim.PitonHand) continue;
            if (!l.Hold.Found) why = i < 2 ? "여기는 잡을 턱이 없다. 그대로 누른 채 튀어나온 턱이나 금으로 눈을 옮기세요" : "여기는 발 디딜 턱이 없다. 그대로 누른 채 튀어나온 턱으로 눈을 옮기세요";
            else if (i < 2 && Vector3.Distance(Sim.Shoulder(i, Sim.Hips), l.Hold.Point) > ClimbSim.ArmReach + 0.05f) why = "턱이 팔보다 멀다   W  몸 올리기   Shift 와 버튼  발 먼저 옮기기";
        }
        groping = why == null ? 0 : groping + dt;
        if (groping > 0.7f) Hint.Offer(why);
    }

    float Tremble(int hand)
    {
        var l = Sim.Limbs[hand];
        return l.On ? Mathf.Clamp01(Mathf.InverseLerp(0.55f, 1.1f, l.Strain) * 0.6f + Mathf.InverseLerp(0.55f, 0.1f, l.Strength) * 0.6f + l.Slip * 0.4f) * (1 - 0.6f * Sim.Warm) : 0;
    }

    /// Muscle tremor, about nine a second. Smooth noise of time, so it looks the same at any frame rate.
    Vector3 Shake(float seed, float size) => new Vector3(Mathf.PerlinNoise(clock * 18, seed) - 0.5f, Mathf.PerlinNoise(clock * 18, seed + 9) - 0.5f, Mathf.PerlinNoise(clock * 18, seed + 21) - 0.5f) * (2 * size);

    void Arm(int i, float dt)
    {
        var limb = Sim.Limbs[i];
        var pose = Hands[i];
        int side = i == 0 ? -1 : 1;
        bool driving = i == Sim.PitonHand, roped = Sim.State == ClimbState.OnRope, fist = driving || roped;
        var at = Sim.LimbAt(i);
        pose.Shoulder = Sim.Shoulder(i, Sim.Hips) - Sim.Out * 0.02f;

        bool onto = limb.On || limb.State == LimbState.Closing;
        if (onto && gripped[i] != limb.Hold.Point)
        {
            gripped[i] = limb.Hold.Point;
            HandShape.Grip(grips[i], side, limb.Hold, pose.Shoulder);
        }
        // How much the hand has taken the shape of the hold: opens on the way, closes on arrival.
        float left = onto ? Vector3.Distance(at, limb.Hold.Point) : 1;
        float target = limb.On ? 1 : onto ? Mathf.InverseLerp(0.1f, 0.01f, left) : 0;
        closed[i] = Mathf.MoveTowards(closed[i], target, dt * 9);
        float shaped = closed[i] * closed[i] * (3 - 2 * closed[i]);

        // Off the rock the hand follows the forearm, palm to the wall.
        var reach = (at - pose.Shoulder).normalized;
        var palm = Vector3.ProjectOnPlane(Sim.Out, reach);
        var along = limb.State == LimbState.Free ? Vector3.Lerp(reach, -Sim.Out, 0.35f) : Vector3.Lerp(reach, Vector3.up - Sim.Out * 0.3f, 0.45f);
        var free = Quaternion.LookRotation(along, palm.sqrMagnitude > 0.01f ? Sim.Out + Sim.Right * (side * 0.4f) : Vector3.up);
        if (driving) free = Quaternion.LookRotation(Sim.Right * (-side * 0.55f) + Vector3.up * 0.8f, Sim.Out + Sim.Right * (side * 0.25f));
        if (roped) free = Quaternion.LookRotation(-Sim.Right * side - Sim.Out * 0.5f, Vector3.up * -0.1f + Sim.Right * side + Sim.Out * 0.6f);
        var grip = grips[i];
        var wristFree = driving ? at + Vector3.down * 0.045f - free * new Vector3(0, -0.03f, 0.075f) : roped ? at - free * new Vector3(0, -0.028f, 0.095f) : at - free * new Vector3(0, 0, 0.15f);
        // In the last centimetres it is the gripping pose, moved by what is left of the way.
        bool known = onto || shaped > 0;
        var wristGrip = grip.Wrist + (at - gripped[i]);
        float blend = known ? Mathf.Max(shaped, onto ? Mathf.InverseLerp(0.3f, 0.03f, left) : 0) : 0;
        var turn = known ? Quaternion.Slerp(free, grip.Rotation, blend) : free;
        var wrist = known ? Vector3.Lerp(wristFree, wristGrip, blend) : wristFree;
        float ready = limb.State == LimbState.Free ? 0 : 1;
        for (int f = 0; f < 5; f++)
            for (int j = 0; j < 3; j++)
            {
                float loose = fist ? (f == 0 ? 20 : j == 2 ? 50 : 72) : HandShape.Loose(f, j, ready);
                pose.Bend[f, j] = Mathf.Lerp(Mathf.Lerp(pose.Bend[f, j], loose, 1 - Mathf.Exp(-14 * dt)), grip.Bend[f, j], shaped);
            }
        if (shaped < 0.999f) { pose.Wrist = wrist; pose.Rotation = turn; }
        else { pose.Wrist = wristGrip; pose.Rotation = grip.Rotation; }
        if (limb.On && limb.Spent > 0) // the fingers of a hand with nothing left open bit by bit and draw to the brink
        {
            for (int f = 1; f < 5; f++) for (int j = 1; j < 3; j++) pose.Bend[f, j] -= 14 * limb.Spent;
            pose.Wrist += (Sim.Out * 0.009f + Vector3.down * 0.014f) * limb.Spent;
        }
        if (i == 0 || driving) held.gameObject.SetActive(Sim.PitonHand >= 0 && Sim.Limbs[Sim.PitonHand].Time < ClimbSim.Struck);
        if (driving)
        {
            var spot = Sim.PitonSpot.Point;
            float deep = Vector3.Dot(at - spot, Sim.Out);
            var tip = limb.Time < ClimbSim.Placed ? at + Sim.Out * (Mathf.Max(deep - 0.02f, 0.1f) - deep) : spot + Sim.Out * Driven;
            held.SetPositionAndRotation(tip, Quaternion.LookRotation(Vector3.up, Sim.Out));
            Knock(i, side, limb.Time, pose);
        }
        else pose.Wrist += swung[i] *= Mathf.Exp(-12 * dt);

        // An arm starts behind the eyes, never in front of them, or one looks into the sleeve. Looking down, behind them is up, and the shoulder hung in the middle
        // of the view, a round ball before the upper arm: there it goes out over the lower edge.
        float half = Settings.Now.fieldOfView * 0.5f * Mathf.Deg2Rad, low = Mathf.InverseLerp(0, -0.5f, eye.forward.y);
        var away = Vector3.Slerp(-eye.forward, -eye.up * Mathf.Cos(half) - eye.forward * Mathf.Sin(half), low);
        float shown = Mathf.Lerp(0.12f, 0.075f, low) - Vector3.Dot(pose.Shoulder - eye.position, away);
        if (shown > 0)
        {
            var back = pose.Shoulder + away * shown;
            pose.Shoulder = pose.Wrist + Vector3.ClampMagnitude(back - pose.Wrist, HandShape.UpperArm + HandShape.Forearm - 0.01f);
        }

        // The shoulder goes along with a long reach; the tremor shows in the arm, the fingers stay on the rock.
        var arm = pose.Wrist - pose.Shoulder;
        float length = arm.magnitude, full = HandShape.UpperArm + HandShape.Forearm - 0.005f;
        if (length > full * 0.85f) pose.Shoulder += arm / length * Mathf.Max(length - full, Mathf.Min(0.05f, length - full * 0.85f));
        float shake = Tremble(i);
        var hint = Vector3.down * 0.8f + Sim.Right * (side * 0.55f) + Sim.Out * 0.45f;
        pose.Elbow = HandShape.Middle(pose.Shoulder, pose.Wrist, HandShape.UpperArm, HandShape.Forearm, hint + Shake(i * 40 + 3, shake * 0.16f));
        // An arm that comes up beside the eye keeps clear of it (Gap): shoulder and elbow give way, the hand stays on the rock.
        for (int n = 0; n < 4; n++)
        {
            float above = Nearest(pose.Shoulder, pose.Elbow, eye, out var off), below = Nearest(pose.Elbow, Cuff(pose), eye, out var aside);
            float lacks = Clear - Mathf.Min(above, below);
            if (lacks <= 0) break;
            var give = above < below ? off : aside;
            give = give.sqrMagnitude > 1e-4f ? give.normalized : (eye.right * side - eye.up).normalized;
            if (above < Clear) pose.Shoulder = pose.Wrist + Vector3.ClampMagnitude(pose.Shoulder + give * ((Clear - above) * 1.5f) - pose.Wrist, full);
            hint += give * (lacks * 12);
            pose.Elbow = HandShape.Middle(pose.Shoulder, pose.Wrist, HandShape.UpperArm, HandShape.Forearm, hint);
        }
        if (!limb.On) pose.Wrist += Shake(i * 40, shake * 0.004f);

        if (i == 0 && Sim.PitonHand < 0 && hatchet) hatchet.gameObject.SetActive(false);
    }

    /// How far the middle of a sleeve stays from the small window, 10 cm before the eye, through which the picture is seen: nearer than a sleeve is
    /// thick (7 cm), the window cuts it open and one looks into it.
    public static float Gap(HandPose pose, Transform eye) => Mathf.Min(Nearest(pose.Shoulder, pose.Elbow, eye, out _), Nearest(pose.Elbow, Cuff(pose), eye, out _));

    /// The way the back goes from the hips to the shoulders, 38 cm up it. The chest keeps behind the eye, or it would hide the feet.
    public Vector3 Spine => Vector3.up * 0.38f + Sim.Out * Mathf.Max(-0.1f, Vector3.Dot(Sim.Eye - Sim.Hips, Sim.Out) + 0.05f);

    const float Clear = 0.085f;
    static Vector3 Cuff(HandPose pose) => Vector3.Lerp(pose.Elbow, pose.Wrist, 0.85f); // the hand itself stays on the rock, however near

    static float Nearest(Vector3 a, Vector3 b, Transform eye, out Vector3 away)
    {
        const float Near = 0.1f;
        float up = Near * Mathf.Tan(Settings.Now.fieldOfView * 0.5f * Mathf.Deg2Rad), wide = up * 16 / 9;
        (a, b, away) = (eye.InverseTransformPoint(a), eye.InverseTransformPoint(b), default);
        float least = 9;
        for (int i = 0; i <= 16; i++)
        {
            var p = Vector3.Lerp(a, b, i / 16f);
            var off = p - new Vector3(Mathf.Clamp(p.x, -wide, wide), Mathf.Clamp(p.y, -up, up), Near);
            if (off.magnitude < least) (least, away) = (off.magnitude, off);
        }
        away = eye.TransformDirection(away);
        return least;
    }

    readonly List<Vector3> path = new(), fixed_ = new();
    Vector3 last;
    int laid;

    /// A point of the rope, brought out to the face of the rock when it is inside.
    Vector3 Off(Vector3 p) => Physics.Raycast(p + Sim.Out * 0.5f, -Sim.Out, out var wall, 0.5f, ~0, QueryTriggerInteraction.Ignore) ? wall.point + Sim.Out * 0.008f : p;

    /// The rope's end over the bow of a carabiner and twice round itself, a short tail before it; the origin lies on the bow.
    static Mesh Knot()
    {
        var path = new List<Vector3> { new(0.007f, -0.095f, 0.005f), new(0.003f, -0.07f, 0.002f), new(0, -0.045f, 0), new(0, -0.025f, 0.004f) };
        for (int i = 0; i <= 6; i++) path.Add(new Vector3(0, -0.01f + 0.01f * Mathf.Sin(i * Mathf.PI / 6), 0.0102f * Mathf.Cos(i * Mathf.PI / 6)));
        for (int i = 0; i <= 24; i++) { float a = i / 24f * 4 * Mathf.PI; path.Add(new Vector3(Mathf.Sin(a) * 0.0095f, -0.02f - 0.0195f * i / 24, -Mathf.Cos(a) * 0.0095f)); }
        path.Add(new Vector3(0, -0.06f, -0.0095f));
        const int Sides = 8;
        var mesh = Tube.Along(path, _ => 0.00475f, Sides);
        var uv = new Vector2[mesh.vertexCount];
        float way = 0;
        for (int i = 0; i < path.Count; i++)
        {
            if (i > 0) way += Vector3.Distance(path[i], path[i - 1]);
            for (int s = 0; s < Sides; s++) uv[i * Sides + s] = new Vector2(way / 0.072f, 0.5f + 0.5f * Mathf.Sin(s * Mathf.PI * 2 / Sides)); // the picture is half the way round, seen from the front
        }
        mesh.uv = uv;
        return mesh;
    }

    void Rope()
    {
        line.enabled = Sim.Pitons.Count > 0;
        if (knot) knot.gameObject.SetActive(line.enabled && Sim.Rope[0].Piton != null);
        if (!line.enabled) return;
        if (laid != Sim.Rope.Count) // what hangs between pitons changes only with them
        {
            laid = Sim.Rope.Count;
            fixed_.Clear();
            foreach (var t in Sim.Rope)
            {
                var at = t.At;
                if (t.Piton != null && placed.TryGetValue(t.Piton, out var set))
                {
                    var clip = set.GetChild(set.childCount - 1);
                    at = clip.TransformPoint(0, -0.086f, 0); // on its bow
                    if (fixed_.Count == 0) // the first one: tied there
                    {
                        if (!knot)
                        {
                            var round = new Material(rope); // it has its own roundness, the line's lies in the picture
                            round.SetTexture("_NormalMap", null);
                            round.DisableKeyword("_NORMALMAP");
                            knot = Angler.Part("Knot", Knot(), round, null);
                        }
                        knot.SetPositionAndRotation(at, clip.rotation);
                        at = knot.TransformPoint(0, -0.058f, -0.0095f);
                    }
                }
                int parts = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(last, at) / 0.2f), 8, 60); // eight for four metres ran through every bump, and stubs of rope lay on the rock
                for (int i = 1; i < parts && fixed_.Count > 0; i++) fixed_.Add(Off(Vector3.Lerp(last, at, i / (float)parts)));
                fixed_.Add(last = at);
            }
        }
        path.Clear();
        path.AddRange(fixed_);
        Vector3 from = path[^1], to = Climbing ? Sim.Hips - Sim.Out * 0.13f + Vector3.up * 0.04f : transform.position + transform.forward * 0.16f + Vector3.up;
        float straight = Vector3.Distance(from, to), slack = Sim.RopeTension > 0 ? 0 : Climbing ? Mathf.Max(0, Sim.RopeLength - straight) : 0.3f;
        // A shallow hanging curve with this much spare length.
        float sag = Mathf.Sqrt(0.375f * straight * Mathf.Min(slack, 1.5f));
        for (int i = 1; i <= 18; i++)
        {
            float t = i / 18f;
            var p = Vector3.Lerp(from, to, t) + Vector3.down * (sag * 4 * t * (1 - t));
            path.Add(i < 17 ? Off(p) : p);
        }
        line.positionCount = path.Count;
        for (int i = 0; i < path.Count; i++) line.SetPosition(i, path[i]);
    }

    void Leave()
    {
        Climbing = false;
        bool dead = Sim.State == ClimbState.Dead;
        var seen = eye.position;
        var look = eye.forward;
        if (dead) { Sim.Untie(); line.enabled = false; if (knot) knot.gameObject.SetActive(false); }
        held.gameObject.SetActive(false);
        if (hatchet) hatchet.gameObject.SetActive(false);
        transform.SetPositionAndRotation(dead ? Sim.Hips - Vector3.up * ClimbSim.Stand : Sim.StandAt + Vector3.up * 0.05f, Quaternion.LookRotation(Holds.Flat(look, -Sim.Out)));
        eye.localPosition = Vector3.up * EyeHeight;
        eye.localRotation = Quaternion.Euler(pitch, 0, 0);
        ease = dead ? Vector3.zero : transform.InverseTransformVector(seen - eye.position);
        body.enabled = !dead;
        Tackle(true);
        if (Sim.Drop > 0.5f) fell ??= both ? "두 손을 함께 떼어 떨어졌다. 손은 한 번에 하나씩 옮기세요" : "손을 놓아 떨어졌다. 한 손은 늘 바위를 잡고 있으세요"; else fell = null;
        if (dead) { falls.Die(fell); return; }
        walker.enabled = true;
        Hint.Over(); // it spoke of hanging on the rock
        if (fell != null) Hint.Explain(fell);
        // Rock goes on behind the ledge, some way in; the trees on the top do not count.
        else if (over && System.Array.Exists(Physics.RaycastAll(eye.position + Vector3.up, -Sim.Out, 8, ~0, QueryTriggerInteraction.Ignore), h => h.normal.y < 0.5f && h.collider is not CapsuleCollider)) { if (Hint.First("climb ledge")) Hint.Explain("중간 턱에 올라섰다. 위쪽 바위로 다가가 E를 누르면 이어서 오릅니다. 걸어 내려가는 길은 꼭대기에 있습니다"); }
        else if (over && Hint.First("climb over")) Hint.Explain("꼭대기에 섰다. 내려갈 때는 뛰어내리지 말고, 뒤쪽 비탈로 돌아서 걸어 내려가세요");
        falls.Land(Sim.Drop);
    }

    /// After stepping off, the view glides from where it was to standing height.
    void Settle(float dt)
    {
        if (ease == Vector3.zero || falls.Busy) { ease = Vector3.zero; return; }
        ease *= Mathf.Exp(-6 * dt);
        if (ease.sqrMagnitude < 1e-7f) ease = Vector3.zero;
        eye.localPosition = Vector3.up * EyeHeight + ease;
    }
}
