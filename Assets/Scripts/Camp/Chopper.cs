using System;
using System.Collections.Generic;
using UnityEngine;

/// Splitting a log on the block. Hold left to raise the hatchet, let go to bring it down where one looks.
public class Chopper : Chore
{
    public Transform hatchet, block, rounds, woodpile;
    public GameObject round, half;
    public Pouch pouch;
    /// The cutting edge in the hatchet's own space, and the way its handle leans while it stands in the block, in degrees.
    public Vector3 edge;
    public float handle;

    /// For sound: wood stood on the block, a blow that stuck with its strength, the log falling apart, wood carried to the pile.
    public event Action Set, Split, Stacked, Missed;
    public event Action<float> Stuck;

    enum Act { None, Ready, Strike, Bite, Fallen, Stack }

    static readonly Vector3 Butt = new(0, -0.035f, 0); // where the hand holds the handle
    const float Tall = 0.34f, Wide = 0.105f;

    Act act;
    Pose rest; // in the block, where it always stands
    CharacterController body;
    Transform log;
    readonly List<Rigidbody> halves = new();
    readonly List<(Transform body, Pose from, Quaternion turn, Transform slot, int side, HandHold hold)> flying = new(); // turn: before the chest
    Vector3 top, aim;
    HandHold onHatchet;
    float t, raise, power, cracked, fetched;
    HandHold[] onRound; // both hands set a round on the block
    float crouch, ahead, set; // set: the round on its way, 0 to 1
    float stooped; // 0 to 1: how far down to the log
    float miss, bent, grasp; // grasp: the hand on its way to the handle, 0 to 1, and off it again

    bool Cutting => act is Act.Ready or Act.Strike or Act.Bite;
    public override bool Busy => Cutting || act == Act.Stack;
    public override string Down => act == Act.Ready ? "E로" : null;
    public override bool Wants(CampSpot spot) => Busy;

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        body = GetComponent<CharacterController>();
        onHatchet = new HandHold(hatchet, Butt, Vector3.up, Vector3.right, 0.016f);
        rest = new Pose(hatchet.position, hatchet.rotation);
        var box = block.GetComponentInChildren<Renderer>().bounds;
        top = new Vector3(box.center.x, box.max.y, box.center.z);
        if (Physics.Raycast(top + Vector3.up * 0.5f, Vector3.down, out var hit, 1.5f, ~0, QueryTriggerInteraction.Ignore) && hit.collider.transform.IsChildOf(block)) top = hit.point;
    }

    void Start()
    {
        int Standing(Transform of) { int n = 0; foreach (Transform t in of) if (t.gameObject.activeSelf) n++; return n; }
        void Leave(Transform of, int n) { for (int i = 0; i < of.childCount; i++) of.GetChild(i).gameObject.SetActive(i < n); }
        // With what is off the piles for the moment: the log in the hand, the halves by the block or on their way, the round on the block.
        Save.Part("firewood", () => new Vector2Int(Standing(woodpile) + (GetComponent<Camper>().HasLog ? 1 : 0) + halves.Count + flying.Count, Standing(rounds) + (Cutting ? 1 : 0)), n => { Leave(woodpile, n.x); Leave(rounds, n.y); });
        if (TryGetComponent<Sleeper>(out var sleeper)) sleeper.Woke += Fetch;
    }

    /// With the last round split there would never be a fire again: after a sleep some more lie there.
    void Fetch()
    {
        if (Next(rounds, true)) return;
        foreach (Transform r in rounds) r.gameObject.SetActive(true);
        Hint.Say("일어나 숲에서 통나무를 몇 개 날라 왔다. 도끼로 쪼개면 장작이 된다");
    }

    Transform Next(Transform of, bool standing)
    {
        if (standing) { for (int i = of.childCount - 1; i >= 0; i--) if (of.GetChild(i).gameObject.activeSelf) return of.GetChild(i); }
        else for (int i = 0; i < of.childCount; i++) if (!of.GetChild(i).gameObject.activeSelf) return of.GetChild(i);
        return null;
    }

    /// A round to sit on can be spared (Stool): nothing is being split.
    public bool Spare => act == Act.None && Next(rounds, true);
    /// Takes one off the pile; where it lay.
    public Pose Give()
    {
        var round = Next(rounds, true);
        round.gameObject.SetActive(false);
        return new(round.position, round.rotation);
    }

    public override string Offer(CampSpot spot)
    {
        if (act == Act.Ready) return raise > 0 ? "통나무 한가운데를 보며 놓으세요" : "왼쪽 버튼을 누르고 있으면 도끼를 들고, 놓으면 내리칩니다   E  그만두기";
        if (Busy || !Is(spot, CampSpot.Kind.Block) || camper.Seated) return "";
        if (act == Act.Fallen) return "E  장작 쌓기";
        if (act == Act.Stack) return "";
        return Next(rounds, true) ? "E  통나무 쪼개기" : "통나무가 다 떨어졌습니다. 침낭에서 자고 나면 숲에서 더 날라 옵니다";
    }

    public override void Use(CampSpot spot)
    {
        if (act == Act.Ready) { if (raise <= 0) Quit(); return; }
        if (Busy || !Is(spot, CampSpot.Kind.Block)) return;
        if (act == Act.Fallen) { Stack(true); return; }
        var from = act == Act.None ? Next(rounds, true) : null;
        if (!from) return;
        from.gameObject.SetActive(false);
        log = Instantiate(round, top + Vector3.up * Tall / 2, Quaternion.Euler(90, transform.eulerAngles.y, 0)).transform;
        foreach (var c in log.GetComponentsInChildren<Collider>()) c.enabled = false;
        (act, t, raise, cracked, fetched, set) = (Act.Ready, 0, 0, 0, 0, 0);
        // The widest fist there is goes round 6 cm: moved out to the bark and half open it lies on the log's side. Above its middle, where the arms reach.
        HandHold Side(Vector3 out_) => new(log, out_ * (Wide - 0.06f) + Vector3.back * 0.08f, Vector3.back, out_, 0.06f) { Closed = 0.66f, Full = 0.66f };
        onRound = new[] { Side(Vector3.left), Side(Vector3.right) };
        foreach (var c in hatchet.GetComponentsInChildren<Collider>()) c.enabled = false;
    }

    /// Back into the block with the hatchet, and the log back to the others.
    void Quit()
    {
        Next(rounds, false)?.gameObject.SetActive(true);
        Pot.Discard(log.gameObject);
        Lodge();
        act = Act.None;
    }

    void Lodge()
    {
        hatchet.SetPositionAndRotation(rest.position, rest.rotation);
        foreach (var c in hatchet.GetComponentsInChildren<Collider>()) c.enabled = true;
    }

    /// Half a step to where the arm reaches the log.
    void Approach(float dt)
    {
        var to = top - transform.position;
        to.y = 0;
        float off = to.magnitude - 0.82f;
        if (t < 0.8f && Mathf.Abs(off) > 0.02f) body.Move(to.normalized * Mathf.Clamp(off, -1.6f * dt, 1.6f * dt));
    }

    Vector3 LogTop => top + Vector3.up * Tall;

    public override void Tick(float dt, Press press)
    {
        t += dt;
        Fly(dt);
        if (Cutting && set < 1)
        {
            // Lifted from beside the feet, over the edge of the block and down.
            set = Mathf.Min(1, set + dt / 0.95f);
            float k = Mathf.SmoothStep(0, 1, set);
            log.position = Vector3.Lerp(eye.position + Quaternion.Euler(0, transform.eulerAngles.y, 0) * new Vector3(0, -0.8f, 0.36f), top + Vector3.up * Tall / 2, k) + Vector3.up * (0.6f * k * (1 - k));
            (camper.Held[0], camper.Held[1]) = (onRound[0], onRound[1]);
            Approach(dt);
            Stoop(true, dt);
            if (set == 1) Set?.Invoke();
            return;
        }
        Stoop(act == Act.Bite && t < 1.05f && miss <= Wide + 0.02f, dt);
        grasp = Mathf.Clamp01(grasp + (Cutting ? dt : -dt) / 0.5f);
        onHatchet.Closed = grasp;
        if (grasp > 0) camper.Held[1] ??= onHatchet;
        if (!Cutting) { if (act == Act.Fallen && (transform.position - top).sqrMagnitude > 400) Stack(false); return; }
        if (act == Act.Ready)
        {
            if (press.leave && raise <= 0 && (transform.position - top).sqrMagnitude > 9) { Quit(); return; }
            // Where the line of sight meets the top of the log.
            var look = eye.forward;
            aim = look.y < -0.05f ? eye.position + look * ((eye.position.y - LogTop.y) / -look.y) : LogTop + transform.forward;
            miss = new Vector2(aim.x - LogTop.x, aim.z - LogTop.z).magnitude;
            if (miss > 0.5f) aim = LogTop + (aim - LogTop).normalized * 0.5f;
            if (press.hold && fetched >= 1) raise = Mathf.Min(1, raise + dt / 0.75f);
            else if (raise > 0) { power = raise; raise = 0; act = Act.Strike; t = 0; }
            if (grasp >= 1) fetched = Mathf.Min(1, fetched + dt / 0.5f);
            Approach(dt);
            Swing(Mathf.SmoothStep(0, 1, raise), 0);
            Bend(0, dt); // no lift of the view here: it took the aim 15 cm beyond the log
            return;
        }
        if (act == Act.Strike)
        {
            float long_ = Mathf.Lerp(0.3f, 0.17f, power), k = Mathf.Clamp01(t / long_);
            Swing(power, k * k);
            Bend(5 * k, dt);
            if (k < 1) return;
            Hit();
            return;
        }
        // Stuck fast; the handle is rocked up and down until the edge comes loose, the other hand on the log.
        float wiggle = t > 0.6f && t < 1.05f ? Mathf.Sin((t - 0.6f) * 28) * 6 : 0;
        if (t < 1.15f && miss <= Wide + 0.02f) camper.Held[0] = onRound[0];
        Swing(0, 1 - Ease(1.05f, 1.5f, t), wiggle);
        onHatchet.Elbow = t is > 1 and < 1.5f ? Quaternion.Euler(0, transform.eulerAngles.y, 0) * new Vector3(0.72f, -0.35f, -0.6f) : null; // out to the right: between eye and hand the sleeve hid both
        Bend(0, dt);
        if (t > 1.5f) (act, t) = (Act.Ready, 0.5f);
    }

    void Hit()
    {
        (act, t) = (Act.Bite, 0);
        if (miss > Wide + 0.02f) { Hint.Say("빗맞았다. 통나무 한가운데를 보고 놓으세요"); Missed?.Invoke(); return; }
        float blow = Mathf.Pow(power, 1.4f) * (1 - 0.65f * Mathf.InverseLerp(0.025f, Wide, miss));
        cracked += blow;
        if (blow < 0.72f && cracked < 1.1f) { Hint.Say(power < 0.8f ? "도끼날이 박혔다. 끝까지 들어 올렸다가 놓으세요" : "도끼날이 박혔다. 한가운데를 보고 한 번 더 치세요"); Stuck?.Invoke(blow); return; }
        // Apart along the way it was struck.
        var across = Quaternion.Euler(0, transform.eulerAngles.y, 0) * Vector3.right;
        Pot.Discard(log.gameObject);
        for (int side = -1; side <= 1; side += 2)
        {
            var piece = Instantiate(half).transform;
            // The half's own middle tells which way its bark looks.
            float bark = Mathf.Sign(piece.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.center.x);
            piece.SetPositionAndRotation(top + Vector3.up * (Tall / 2 + 0.004f) + across * (side * 0.004f), Quaternion.LookRotation(Vector3.up, Vector3.Cross(Vector3.up, across * side * bark)));
            var body = piece.gameObject.AddComponent<Rigidbody>();
            body.mass = 2.2f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.linearVelocity = across * (side * Mathf.Lerp(0.8f, 1.7f, blow)) + Vector3.up * 0.5f;
            body.angularVelocity = Quaternion.Euler(0, transform.eulerAngles.y, 0) * new Vector3(UnityEngine.Random.Range(-0.6f, 0.6f), 0, -side * Mathf.Lerp(2.5f, 5, blow));
            halves.Add(body);
        }
        foreach (var body in halves) foreach (var other in halves) if (body != other) Physics.IgnoreCollision(body.GetComponentInChildren<Collider>(), other.GetComponentInChildren<Collider>());
        Lodge();
        act = Act.Fallen;
        if (!pouch.Has(Food.Twigs)) { pouch.Put(Food.Twigs); Hint.Say("쪼개고 남은 부스러기를 불쏘시개로 챙겼습니다"); }
        Split?.Invoke();
    }

    /// Ready before the chest, lifted beside the head by `lift`, or with its edge in the wood where one looks by `down`.
    void Swing(float lift, float down, float shake = 0)
    {
        float yaw = transform.eulerAngles.y;
        var level = Quaternion.Euler(0, yaw, 0);
        var right = level * Vector3.right;
        // In the standing hatchet the handle leans one way; turn that towards the player.
        var struck = Quaternion.Euler(0, yaw + 180 - handle, 0) * rest.rotation;
        float size = hatchet.lossyScale.x;
        // Struck too far, the handle lands on the log and the edge hangs behind it; to the side or short, the edge is in the block.
        var off = Quaternion.Inverse(level) * (aim - LogTop);
        bool past = miss > Wide + 0.02f && !(off.z > 0 && Mathf.Abs(off.x) < Wide + 0.02f);
        var contact = new Vector3(aim.x, past ? top.y : LogTop.y, aim.z);
        var hold = struck * (Butt * size);
        var bite = Quaternion.AngleAxis(shake, right);
        var hit = contact + Vector3.down * 0.03f - bite * (struck * (edge * size) - hold); // rocked about the edge, which stays in the wood
        var view = Quaternion.Euler(Mathf.DeltaAngle(0, eye.eulerAngles.x) * 0.6f, yaw, 0);
        // Lifted beside the ear, at the edge of the view: before the face the sleeve hid the log that is aimed at.
        var hand = eye.position + view * Vector3.Lerp(new Vector3(0.2f, -0.3f, 0.44f), new Vector3(0.28f, 0.04f, 0.23f), lift);
        hand = Vector3.Lerp(hand, hit, down) + (level * Vector3.forward + Vector3.up) * ((act == Act.Strike ? 0.5f : 0.05f) * down * (1 - down)); // worked loose it is drawn back low: by the way of the blow the sleeve went before the eye
        var turn = Quaternion.AngleAxis(Mathf.Lerp(Mathf.Lerp(-78, -150, lift), 0, down) + shake, right) * struck;
        float taken = act == Act.Ready ? Mathf.SmoothStep(0, 1, fetched) : 1;
        hatchet.SetPositionAndRotation(Vector3.Lerp(rest.position, hand - turn * (Butt * size), taken), Quaternion.Slerp(rest.rotation, turn, taken));
    }

    /// Down to the log on the block: standing upright the arms end above it, and the hands closed on the air beside it. As fast as a man bends, and upright again when he looks away: the view is not drawn off to where it does not look.
    void Stoop(bool down, float dt)
    {
        down &= Vector3.Angle(eye.forward, LogTop - eye.position) < 45;
        if (!down && stooped == 0) return;
        stooped = Mathf.MoveTowards(stooped, down ? 1 : 0, dt / 0.75f);
        eye.localPosition = Vector3.up * Camper.Standing + new Vector3(0, -0.32f, 0.36f) * Mathf.SmoothStep(0, 1, stooped);
    }

    void Bend(float to, float dt)
    {
        float now = Mathf.Lerp(bent, to * Settings.HeadMovement, 1 - Mathf.Exp(-14 * dt));
        walker.Pitch += now - bent;
        bent = now;
    }

    // --- to the pile

    const float Grabs = 0.55f, Rises = 1.15f, Lands = 0.55f;

    /// One half in each hand, from where they fell to the pile. `byHand` false: nobody is near, and they simply lie there.
    void Stack(bool byHand)
    {
        var level = Quaternion.Euler(0, transform.eulerAngles.y, 0);
        halves.Sort((a, b) => Vector3.Dot(a.position - b.position, level * Vector3.right) < 0 ? -1 : 1);
        float low = 0, far = 0;
        for (int n = 0; n < halves.Count; n++)
        {
            var body = halves[n];
            body.isKinematic = true;
            Transform slot = null;
            for (int i = 0; i < woodpile.childCount && !slot; i++) if (!woodpile.GetChild(i).gameObject.activeSelf && !flying.Exists(f => f.slot == woodpile.GetChild(i))) slot = woodpile.GetChild(i);
            if (!slot || !byHand)
            {
                if (slot) slot.gameObject.SetActive(true); // else the pile is full
                Pot.Discard(body.gameObject);
                continue;
            }
            int side = n == 0 ? -1 : 1;
            // From above, thumbs inward, wherever each came to lie.
            Vector3 along = body.transform.forward, inward = level * new Vector3(-side, 0, -0.4f); // pointing ahead it would have the elbows cross
            if (Vector3.Dot(along, inward) < 0) along = -along;
            var middle = body.GetComponentInChildren<Renderer>().bounds.center;
            Vector3 Own(Vector3 way) => body.transform.InverseTransformDirection(way);
            var hold = new HandHold(body.transform, body.transform.InverseTransformPoint(middle), Own(along), Own(Vector3.ProjectOnPlane(Vector3.up, along).normalized), 0.05f);
            flying.Add((body.transform, new Pose(body.position, body.rotation), Quaternion.FromToRotation(along, level * new Vector3(-side, 0.1f, 0.25f)) * body.rotation, slot, side, hold));
            var to = Quaternion.Inverse(level) * (middle - transform.position);
            (low, far) = (low + (Camper.Standing - to.y) / halves.Count, far + to.z / halves.Count);
        }
        (crouch, ahead) = (Mathf.Clamp(low - 0.72f, 0.05f, 1), Mathf.Clamp(far - 0.4f, 0, 0.7f));
        halves.Clear();
        (act, t) = (byHand ? Act.Stack : Act.None, 0);
    }

    void Fly(float dt)
    {
        if (act != Act.Stack) return;
        eye.localPosition = Vector3.up * Camper.Standing + new Vector3(0, -crouch, ahead) * (Ease(0, Grabs, t) * (1 - Ease(Grabs + 0.05f, Rises, t)));
        var level = Quaternion.Euler(0, transform.eulerAngles.y, 0);
        for (int i = flying.Count - 1; i >= 0; i--)
        {
            var (body, from, turn, slot, side, hold) = flying[i];
            float thrown = Rises + i * 0.3f, up = Ease(Grabs, Rises, t), k = Ease(thrown, thrown + Lands, t);
            var chest = eye.position + level * new Vector3(side * 0.19f, -0.4f, 0.45f);
            body.SetPositionAndRotation(Vector3.Lerp(Vector3.Lerp(from.position, chest, up), slot.position, k) + Vector3.up * (0.6f * k * (1 - k)), Quaternion.Slerp(Quaternion.Slerp(from.rotation, turn, up), slot.rotation, k));
            hold.Closed = Mathf.InverseLerp(0, Grabs, t);
            if (t < thrown + 0.12f) camper.Held[side < 0 ? 0 : 1] = hold; // then it flies the last bit
            if (k < 1) continue;
            slot.gameObject.SetActive(true);
            Pot.Discard(body.gameObject);
            flying.RemoveAt(i);
            Stacked?.Invoke();
        }
        if (flying.Count > 0) return;
        eye.localPosition = Vector3.up * Camper.Standing;
        act = Act.None;
    }

    /// New rounds lie there when the player has been away for long.
    void Update()
    {
        if (act == Act.None && (transform.position - top).sqrMagnitude > 90 * 90) foreach (Transform r in rounds) if (!r.gameObject.activeSelf) r.gameObject.SetActive(true);
    }
}
