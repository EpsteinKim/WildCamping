using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// The flat stone at the fire ring. Both hands lay it over the edge of the coals; what lies on it is put down, turned over and eaten with the fingers.
/// How hot it is, FireSim knows; how things cook on it, Platter and CookingSim.
public class HotStone : Chore
{
    /// The middle of its top is the origin, +z looks to the fire and +x to the right of whoever cooks on it.
    public Transform slab;
    /// Where it bridges the ring and the coals.
    public Pose laid;
    public GameObject embers;
    public ParticleSystem steam;
    bool plumeMade;
    static readonly int SlabId = Shader.PropertyToID("_Slab");
    Vector4 slabShown = new(0, 0, 0, -1);
    /// Steaks, for the two pieces of a larger fish in a save from before 2026-12-25 (no new ones are cut: Room): 3 cm thick, lying flat on a cut
    /// face (Tools/make_steaks.py), from a 40 cm trout and a 30 cm crucian; white-fleshed kinds take the crucian's. Per steak: whole, bitten once,
    /// bitten twice; the one from behind the head first.
    public Mesh[] steaks, whiteSteaks;
    public Material steak, whiteSteak; // one picture each: the two sections and the skin of their walls (Tools/make_steak_faces.py)
    const float SteakFrom = 0.40f, WhiteSteakFrom = 0.30f; // the length of the fish they were cut from
    /// Three slices of one mushroom, and a handful of wild garlic. All of these have a blend shape for being cooked; see FoodBuilder.
    public Mesh[] slices;
    public Mesh leaves;
    public Material slice, leaf;
    public Material stain; // the fat run out of a whole fish: a dark greasy patch on the stone a little larger than it (FoodBuilder)
    readonly Renderer[] stains = new Renderer[Platter.Slots / 2];
    readonly float[] stainShown = new float[Platter.Slots / 2];
    MaterialPropertyBlock stainBlock;
    static readonly int StainColour = Shader.PropertyToID("_BaseColor"), StainGloss = Shader.PropertyToID("_Smoothness");
    public Texture2D cooked; // every fish's cooked skin (Tools/make_cooked_skin.py): Heat.hlsl's _Cooked, for the stick too
    public AudioClip[] thuds, scrapes, pats, bites;

    public const float Wide = 0.56f, Deep = 0.36f, Thick = 0.045f;

    public Platter On { get; private set; } = new();
    public bool Laid => camper.fire.Sim.Slab;
    public override bool Busy => act != Act.None;
    /// The meal is over: the line about its taste.
    public event Action<string> Ate;

    enum Act { None, Lay, Put, Turn, Eat }

    /// One thing on the stone as it is seen. Mushroom slices are three bodies that are taken one after the other.
    class Shown
    {
        public Platter.Piece piece;
        public Transform[] bodies;
        public Vector3[] places;   // on the stone, at half their thickness
        public Quaternion rest;    // the untouched side up, seen from the stone
        public Vector3 middle;     // of the mesh, in its own space
        public float size, far;    // far: from the middle to where the fingers take it
        public float round;        // radius that the fingers close on
        public float aside;        // that much beyond its middle: the thumb comes down on a broad piece, not beside it on the stone
        public Transform bones;
        public Camper.OnStick look;
        public SkinnedMeshRenderer[] soft; // what shrinks and curls
        public float high;         // of the places over the stone, as long as it is raw
        public int told;
        public Vector4 eaten, eatenFar; // eatenFar: the other flank, after it is turned over (Heat.hlsl Flesh)
        public float side; // the flank towards the eye at the first bite, eaten first
        public FishBend bend;
        public float flank;        // a whole fish's half thickness, without its fins
    }

    readonly Dictionary<Platter.Piece, Shown> shown = new();
    readonly Queue<(Shown thing, int body)> jobs = new();
    readonly HandHold[] edges = new HandHold[2];
    readonly Dictionary<(float, float), HandHold> pinches = new();
    static readonly int Colour = Shader.PropertyToID("_BaseColor"), Smooth = Shader.PropertyToID("_Smoothness");
    MaterialPropertyBlock block;
    Renderer[] looks;
    Collider solid;
    Transform tip;
    Pose lies, from, start;
    Act act;
    float t, kneel, shownWet = -1;
    bool was, done, kneeling;
    int bitten;

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        block = new MaterialPropertyBlock(); stainBlock = new MaterialPropertyBlock();
        if (cooked) Shader.SetGlobalTexture("_Cooked", cooked);
        looks = slab.GetComponentsInChildren<Renderer>();
        solid = slab.GetComponent<Collider>();
        lies = new Pose(slab.position, slab.rotation);
        tip = new GameObject("Fingertips").transform;
        for (int i = 0; i < 2; i++)
        {
            var edge = new GameObject("Edge").transform;
            edge.SetParent(slab, false);
            edge.localPosition = new Vector3((i * 2 - 1) * (Wide / 2 - 0.012f), -Thick / 2, 0);
            edges[i] = new HandHold(edge, Vector3.zero, Vector3.forward, new Vector3(i * 2 - 1, 0.3f, 0), Thick / 2, 0.06f);
        }
        Step(0);
    }

    void Start()
    {
        Save.Part("stone", () => On, p =>
        {
            On = p ?? new();
            On.pieces.RemoveAll(q => q.slot < 0 || q.slot >= Platter.Slots || !(q.kg > 0 && q.kg < 99) || q.food == Food.Twigs);
            jobs.Clear();
            if (act != Act.None) End();
            Step(0);
        });
    }

    // --- looking

    /// Where the view meets its top, seen from the stone, for one who stands near enough and not behind the flames.
    bool Looked(out Vector3 at)
    {
        at = default;
        if (camper.Seated || !walker.enabled) return false;
        var to = slab.position - transform.position;
        to.y = 0;
        if (to.magnitude > 1.45f || Laid && Vector3.Dot(to.normalized, slab.forward) < 0.1f) return false;
        Vector3 eyes = slab.InverseTransformPoint(eye.position), way = slab.InverseTransformDirection(eye.forward);
        if (eyes.y < 0.05f || way.y > -0.05f) return false;
        at = eyes - way * (eyes.y / way.y);
        return Mathf.Abs(at.x) < Wide / 2 + 0.02f && Mathf.Abs(at.z) < Deep / 2 + 0.03f;
    }

    const float Row = 0.1f, Column = 0.118f;
    static Vector3 Place(int slot, bool whole) => new(whole ? 0 : (slot % 2 * 2 - 1) * Column, 0, (slot / 2 - 1) * Row);
    Platter.Piece Under(Vector3 at) => On.At(Mathf.Clamp(Mathf.RoundToInt(at.z / Row) + 1, 0, 2) * 2 + (at.x > 0 ? 1 : 0)) ?? (Room ? null : Nearest(at));

    /// Looked at between the pieces with nothing more to put down, the nearest answers: the empty middle of the stone said nothing at all.
    Platter.Piece Nearest(Vector3 at)
    {
        Platter.Piece best = null;
        float least = float.MaxValue;
        foreach (var p in On.pieces)
        {
            var off = Place(p.slot, p.whole) - at;
            off.y = 0;
            if (off.sqrMagnitude < least) (best, least) = (p, off.sqrMagnitude);
        }
        return best;
    }

    /// The next fish in the bag finds room. Only a fish that lies on the stone whole goes on it: steaks cut from a longer one never looked like
    /// fish in two rounds of judging (2026-12-25), so a longer one goes on the stick, and the stone says so (TooLong).
    bool Room => camper.Holds(Platter.Whole) && On.Free(true) >= 0;
    bool TooBig => camper.FishInBag > 0 && !camper.Holds(Platter.Whole); // the line about the stick only when none in the bag fits
    const string TooLong = "이 물고기는 돌판에 다 눕지 않습니다. 모닥불을 보고 E로 꼬치에 꿰어 구우세요";

    public override bool Wants(CampSpot spot) => Busy || kneel > 0 || Laid && On.pieces.Count > 0 && Looked(out _);

    public override string Offer(CampSpot spot)
    {
        if (act != Act.None || Is(spot, CampSpot.Kind.Pot) || !Looked(out var at)) return "";
        if (!Laid) return "E  돌판을 불가에 걸치기";
        var piece = Under(at);
        string use = piece is { Edible: true } ? "E  집어 먹기" : Room ? "E  생선 올리기" : TooBig && piece == null ? TooLong : "", turn = piece is { Herb: false } ? "왼쪽 버튼  뒤집기" : "";
        // How the piece looked at is doing on its side down, plainly (CookingSim.Line), before what the keys do.
        string state = piece is { Herb: false, held: false } ? piece.Sim.Is == Doneness.Right ? (piece.turned ? piece.Sim.Left : piece.Sim.Right).Brown > 1.25f ? "다 익었고 아래쪽이 타기 직전입니다" : "다 익었습니다" : (piece.whole ? piece.Sim.Line(piece.turned, false, "거의 익음. 꼬리가 들리고 지글거리는 소리가 커지면 뒤집을 때") : piece.Sim.Line(piece.turned)).Replace("불에서 떼세요", "집어 내세요") : ""; // the stick's words; a piece on the stone is taken up, not drawn from the fire
        // A stone gone cool does not cook: the cook must know why, and that wood helps (the same words as at the fire).
        if (state != "" && piece.Sim.Is != Doneness.Right && camper.fire.Sim.SlabHeat < 90 && camper.fire.Sim.Flame + camper.fire.Sim.Coals < 0.6f) state = "돌판이 식어 익지 않습니다. 장작더미에서 장작을 가져와 모닥불에 넣으세요";
        string keys = use != "" && turn != "" ? use + "   " + turn : use + turn;
        return state != "" && keys != "" ? state + "   " + keys : state + keys;
    }

    public override void Use(CampSpot spot)
    {
        if (act != Act.None || !Looked(out var at)) return;
        if (!Laid) { from = new Pose(slab.position, slab.rotation); Go(Act.Lay); return; }
        var piece = Under(at);
        if (piece is { Edible: true }) Work(Act.Eat, piece);
        else if (Room)
        {
            var (kg, kind) = camper.TakeFish(Platter.Whole, out var was);
            // Half roasted on the stick and put down: it goes on as it was, flank for flank.
            CookingSim.Side From(CookingSim.Side a) => a == null ? new() : new() { Temperature = a.Temperature, Wet = a.Wet, Cooked = a.Cooked, Brown = a.Brown };
            Add(new Platter.Piece { food = Food.Fish, kg = kg, kind = kind, whole = true, left = From(was?.Left), right = From(was?.Right) });
        }
        else if (TooBig) Hint.Say(TooLong);
    }

    /// Whether this would go onto the stone, for what is picked out of the pouch.
    public bool Takes(Food food) => Laid && food is Food.Mushroom or Food.Garlic or Food.Berries && Looked(out _);

    /// Puts a find onto the stone. False when the hand is busy or there is no room.
    public bool Drop(Food food)
    {
        if (act != Act.None) return false;
        if (On.Free(false) < 0) { Hint.Say("돌판에 자리가 없습니다"); return false; }
        Add(new Platter.Piece { food = food, kg = 0.05f });
        return true;
    }

    void Add(Platter.Piece piece)
    {
        piece.slot = On.Free(piece.whole);
        piece.held = true;
        On.pieces.Add(piece);
        Work(Act.Put, piece);
    }

    void Work(Act what, Platter.Piece piece)
    {
        var thing = See(piece);
        bool idle = act == Act.None;
        // The right one first, so that the hand does not reach across what it has just laid down.
        for (int i = thing.bodies.Length - 1; i >= 0; i--) { jobs.Enqueue((thing, i)); if (what == Act.Put) thing.bodies[i].gameObject.SetActive(false); }
        if (idle) Go(what);
    }

    void Go(Act next)
    {
        (act, t, done, bitten) = (next, 0, false, 0);
        if (!kneeling) { kneeling = true; walker.Seated = true; } // the feet stay while one kneels at the fire
        if (next is Act.None or Act.Lay) return;
        var (thing, i) = jobs.Peek();
        var body = thing.bodies[i];
        body.gameObject.SetActive(true);
        if (next == Act.Put) body.SetPositionAndRotation(eye.position + Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(0.3f, -0.62f, 0.2f), slab.rotation * Turned(thing, 0));
        start = new Pose(Middle(thing, i), body.rotation);
        if (next != Act.Put) thing.piece.held = thing.piece.held || next == Act.Eat;
    }

    void Next()
    {
        jobs.Dequeue();
        if (jobs.Count > 0) Go(act); else End();
    }

    void End()
    {
        act = Act.None;
        foreach (var p in On.pieces) p.held = false;
    }

    // --- the hands

    public override void Tick(float dt, Press press)
    {
        t += dt;
        bool click = press.hold && !was;
        was = press.hold;
        if (act == Act.None && click && camper.HandsFree && Laid && Looked(out var at) && Under(at) is { Herb: false } piece) Work(Act.Turn, piece);
        if (Laid && On.pieces.Count > 0 && Looked(out var seen)) camper.fire.Show(slab.TransformPoint(seen), eye.position, false, 2600, 0.05f, true); // what lies on it shows by night (raw flank 0.69 of white at 0.1, asked 0.6): the narrow cone from above, as the stick's (from the cook's side it lit the ring's stones, and the fish was one with the slab). Looked gives the slab's own frame: given as it was the cone stood a kilometre off, and the stone by night had only the fire
        switch (act)
        {
            case Act.Lay: Lay(dt); break;
            case Act.Put: Watch(slab.TransformPoint(jobs.Peek().thing.places[jobs.Peek().body]), dt); Put(); break;
            case Act.Turn: Watch(slab.TransformPoint(jobs.Peek().thing.places[jobs.Peek().body]), dt); Turn(); break;
            case Act.Eat: Eat(dt); break;
        }
        Kneel(dt, press.leave);
    }

    /// Once down at the stone one stays there until one walks off, or the hands go to something else.
    void Kneel(float dt, bool leave)
    {
        if (!kneeling) return;
        if (camper.Seated) { (kneeling, kneel) = (false, 0); return; }
        bool stay = act != Act.None || !leave && kneelTo && !camper.kettle.Stirs && (camper.HandsFree || GetComponent<Pouch>().Busy);
        kneelTo = stay;
        kneel = Mathf.MoveTowards(kneel, stay ? 1 : 0, dt / 0.75f);
        var to = slab.position;
        var way = to - transform.position;
        way.y = 0;
        // Once it lies at the fire one kneels before it, wherever one stood: from the side the arm reached across and hid what the hand did.
        before = Mathf.MoveTowards(before, Laid && act != Act.Lay ? 1 : 0, dt / 0.6f);
        float near = Mathf.SmoothStep(0, 1, before);
        var front = Vector3.Slerp(way.normalized, Vector3.ProjectOnPlane(laid.rotation * Vector3.forward, Vector3.up).normalized, 0.85f * near);
        var down = to - front * Mathf.Min(way.magnitude, Mathf.Lerp(0.5f, 0.42f, near)) + Vector3.up * Mathf.Lerp(0.58f, 0.48f, near);
        // Upright first when rising, and not further than one can lean.
        var there = Vector3.ClampMagnitude(transform.InverseTransformPoint(down) - Vector3.up * Camper.Standing, 1.5f);
        var stands = Vector3.up * Camper.Standing;
        eye.localPosition = Vector3.Lerp(camper.kettle.Stirs ? eye.localPosition : stands, stands + there, Mathf.SmoothStep(0, 1, kneel)); // from down here the hand did not reach the spoon in the hanging pot: one rises into Kettle's lean
        if (camper.kettle.Stirs) walker.Toward(camper.kettle.pot.transform.position + Vector3.up * 0.1f - eye.position, 1 - Mathf.Exp(-12 * dt)); // and looks at the pot all the while, or it sinks from view and the stirring ends
        if (kneel > 0) return;
        kneeling = walker.Seated = false;
    }

    bool kneelTo = true;
    float before; // 0 where one came to the stone, 1 in front of it

    /// The eyes go to the piece as the hand sets out for it, and lie a little above it: what is done stands in the lower half of the view.
    void Watch(Vector3 piece, float dt) { if (t < 0.9f) walker.Toward(piece + slab.forward * 0.06f - eye.position, 1 - Mathf.Exp(-5 * dt)); }

    void Lay(float dt)
    {
        kneelTo = true;
        const float gripped = 0.95f, lifted = 1.25f, over = 2.75f, down = 3.15f, let = 3.6f, end = 4.2f;
        float closed = Ease(0.25f, gripped, t) * (1 - Ease(let, end, t));
        for (int i = 0; i < 2; i++) { edges[i].Closed = closed; camper.Held[i] = t is > 0.2f and < end - 0.05f ? edges[i] : null; }
        solid.enabled = false;
        // It is heavy: it comes off the ground slowly, dips once it hangs in the arms, and settles with a push.
        float k = Ease(lifted, over, t), pull = Ease(gripped, lifted, t) * (1 - k), sway = Mathf.Sin(t * 5.2f) * Mathf.Sin(Mathf.PI * k);
        var to = laid.position + laid.forward * (-0.018f * (1 - Ease(down + 0.08f, let - 0.1f, t)));
        slab.SetPositionAndRotation(
            Vector3.Lerp(from.position, to, k) + Vector3.up * (0.015f * pull + 0.15f * Mathf.Sin(Mathf.PI * Mathf.Min(1, k * 1.05f)) * (k < 0.95f ? 1 : 0) + 0.045f * k * (1 - Ease(over, down, t)) - 0.008f * Mathf.Max(0, sway)),
            Quaternion.Slerp(from.rotation, laid.rotation, k) * Quaternion.Euler(2 * sway, 0, 1.6f * sway));
        // The head follows what both arms hold.
        walker.Toward(slab.position - eye.position, 1 - Mathf.Exp(-3.5f * dt));
        if (bitten == 0 && t > gripped) { bitten = 1; Sound(scrapes, 0.5f, 0.75f); }
        if (!done && t > down)
        {
            done = true;
            camper.fire.Sim.Slab = true;
            Sound(thuds, 0.9f, 0.6f);
            if (camper.fire.Sim.Lit) camper.fire.sparks.Emit(16);
        }
        if (bitten == 1 && t > down + 0.1f) { bitten = 2; Sound(scrapes, 0.4f, 0.65f); }
        if (t < end) return;
        solid.enabled = true;
        End();
    }

    void Sound(AudioClip[] takes, float volume, float pitch = 1) => Voices.Play(takes, slab.position, volume, 1.2f, pitch, 0.07f);

    static Quaternion Turned(Shown s, float roll) => Quaternion.AngleAxis((s.piece.turned ? 180 : 0) + roll, Vector3.right) * s.rest;
    Vector3 Middle(Shown s, int i) => s.bodies[i].TransformPoint(s.middle);
    static void Set(Shown s, int i, Vector3 middle, Quaternion turn) => s.bodies[i].SetPositionAndRotation(middle - turn * (s.middle * s.size), turn);

    /// The hand comes round from the player's side to the right, a little from above: straight from the player the sleeve lay over the piece.
    static readonly Quaternion Grasp = Quaternion.Euler(0, 45, 0) * Quaternion.Euler(0, 0, 25) * Quaternion.Euler(15, 0, 0);
    /// The elbow beside the hand and a little towards the player, over the stone; and before the mouth, below it to the right.
    static readonly Vector3 Beside = new(0.7f, 0.3f, -0.65f), Below = new(0.62f, -0.6f, -0.5f);
    /// Before the mouth a piece shows its face, in degrees about its length, and its free end points up to the left.
    const float Lie = -75, Rolled = -20;

    /// The fingers come over it from the right and take it at its right end. `raised`: how far it is up before the mouth.
    void Pinch(Shown s, Vector3 middle, Quaternion frame, float closed, float raised = 0)
    {
        if (!pinches.TryGetValue((s.round, s.aside), out var hold)) pinches[(s.round, s.aside)] = hold = new HandHold(tip, new Vector3(0, 0.3f * s.round + 0.011f, s.aside), Grasp * Vector3.back, Grasp * Vector3.up, s.round, 0.03f) { Easy = true };
        // Lifted, the fingers slide to its two faces, the thumb on the near one, so that it is seen whole.
        if (raised > 0 && hold.Regrip.to == null) hold.Regrip.to = HandHold.Pinch(tip, Vector3.zero, Vector3.left, Quaternion.Euler(Lie + 12, 0, 0) * Vector3.up, Grips.Knob);
        hold.Regrip.t = raised;
        hold.Elbow = Vector3.Slerp(slab.rotation * Beside, Quaternion.Euler(0, eye.eulerAngles.y, 0) * Below, raised);
        tip.SetPositionAndRotation(middle + frame * Vector3.right * s.far + Vector3.up * (0.22f * (1 - closed) + (s.bodies.Length > 1 ? 0.009f : 0)), frame); // in from above, not through the stone
        hold.Closed = closed;
        if (closed > 0) camper.Held[1] = hold;
    }

    /// How far the hand is closed on one of several slices: between two of them it stays close above.
    float Closed(Shown s, int i, float on, float off)
    {
        const float close = 0.6f;
        return Mathf.Lerp(i == s.bodies.Length - 1 ? 0 : close, 1, on) * (1 - off * (jobs.Count == 1 ? 1 : 1 - close));
    }

    float Pace(Shown s) => s.bodies.Length > 1 ? 1.5f : 1;

    void Put()
    {
        var (s, i) = jobs.Peek();
        float u = t * Pace(s), over = Ease(0, 0.65f, u), down = Ease(0.65f, 0.95f, u);
        var to = slab.TransformPoint(s.places[i]);
        Vector3 at = Vector3.Lerp(start.position, to + Vector3.up * 0.08f, over) + Vector3.down * (0.08f * down);
        Set(s, i, at, slab.rotation * Turned(s, 0));
        float away = Ease(1.1f, 1.5f, u);
        Pinch(s, at, slab.rotation, 1 - away);
        if (!done && u > 0.95f) { done = true; Land(s, i == 0); }
        if (u >= 1.5f) Next();
    }

    /// It touches the stone: wet flesh hisses on it and takes some of its heat.
    void Land(Shown s, bool all)
    {
        if (all) s.piece.held = false;
        float hot = Mathf.InverseLerp(90, 180, camper.fire.Sim.SlabHeat);
        camper.fire.Sim.SlabHeat -= s.piece.food == Food.Fish ? 6 * hot : hot;
        Sound(pats, 0.3f, s.piece.food == Food.Fish ? 0.8f : 1.2f);
    }

    void Turn()
    {
        var (s, i) = jobs.Peek();
        float u = t * Pace(s);
        const float held = 0.45f, let = 1.2f, fell = 1.36f, end = 1.75f;
        // Loosened and lifted, rolled over to its edge, and let fall onto the other side.
        float rise = Ease(held + 0.12f, 0.95f, u), roll = 95 * Ease(0.7f, let, u), fall = Mathf.Pow(Mathf.InverseLerp(let, fell, u), 2);
        var to = slab.TransformPoint(s.places[i]);
        float high = Mathf.Max(0.045f, s.round + 0.02f) * rise;
        if (!done)
        {
            Set(s, i, to + Vector3.up * (high * (1 - fall)), slab.rotation * Turned(s, Mathf.Lerp(roll, 180, fall)));
            if (bitten == 0 && u > held + 0.1f) { bitten = 1; Sound(scrapes, 0.2f, 1.3f); }
            if (i == 0 && u > held) s.piece.held = true;
        }
        // The hand stays above while it falls, opens and draws back from the heat. It rolls in the fingers: turned with it, the elbow swung over the fire.
        float off = Ease(let, end, u);
        Pinch(s, to + Vector3.up * (high + 0.05f * off), slab.rotation * Quaternion.Euler(35 * Ease(0.7f, let, u) * (1 - off), 0, 0), Closed(s, i, Ease(0, held, u), off));
        if (!done && u >= fell)
        {
            done = true;
            if (i == 0) { s.piece.turned = !s.piece.turned; s.told = 0; }
            Land(s, i == 0);
        }
        if (u >= end) Next();
    }

    void Eat(float dt)
    {
        var (s, i) = jobs.Peek();
        bool slices = s.bodies.Length > 1, first = !slices || i == s.bodies.Length - 1;
        // A whole fish as off the stick (Camper's meal): three bites off the flank towards the eye, turned over, two off the other; the spine
        // comes out, head and tail stay, and the bones are put down. A steak or a cut piece as before.
        const float held = 0.45f, up = 1.2f, bite = 1.3f, turn = 0.7f;
        bool whole = s.piece.whole && s.piece.food == Food.Fish;
        float blown = first ? 2.1f : up, end = blown + (slices ? 0.9f : whole ? 5 * bite + turn : 3 * bite), gone = slices ? end : end + (s.piece.whole ? 1.1f : 0.3f);
        var yaw = Quaternion.Euler(0, eye.eulerAngles.y, 0);
        float tb = Mathf.Max(t - blown, 0);
        float along = whole ? (tb < 3 * bite ? tb / bite : tb < 3 * bite + turn ? 3 - 0.001f : Mathf.Min(3 + (tb - 3 * bite - turn) / bite, 5 - 0.001f)) : Mathf.Min(tb, 3 * bite - 0.001f) / (slices ? 0.9f : bite);
        bool turning = whole && tb >= 3 * bite && tb < 3 * bite + turn;
        float raised = Ease(held + 0.1f, up, t), near = t < blown || t > end || turning ? 0 : Mathf.Pow(Mathf.Sin(along % 1 * Mathf.PI), 2);
        int count = slices ? 1 : whole ? 5 : 3;
        for (int n = 0; n < count; n++) if (along > n + 0.42f && bitten == n) { bitten++; Voices.Play(bites, eye.position + eye.forward * 0.3f, s.piece.Sim.Is == Doneness.Raw ? 0.2f : 0.5f, 1, s.piece.Sim.Is == Doneness.Burnt ? 1.2f : 1); Bite(s, i); }
        // The end that is bitten next lies before the mouth.
        float length = s.far * 2, next = s.piece.whole ? Mathf.Lerp(Mathf.Lerp(0.12f, -0.2f, Ease(0.8f, 1.2f, along % 3)), 0, Ease(1.8f, 2.2f, along % 3)) : slices ? 0.1f : Mathf.Lerp(0.36f, -0.3f, along / 3);
        var before = yaw * Quaternion.Euler(Mathf.DeltaAngle(0, eye.eulerAngles.x) * 0.6f, 0, 0);
        var at = eye.position + before * Vector3.Lerp(new Vector3(0.02f, -0.15f, 0.4f), Quaternion.Euler(0, 0, Rolled) * Vector3.right * (next * length) + new Vector3(0, -0.125f, 0.27f), t < blown ? 0 : Mathf.Lerp(0.35f, 1, near));
        // Too hot to bite at once: it is held off and blown on.
        float breath = first ? Ease(up + 0.1f, up + 0.35f, t) * (1 - Ease(blown - 0.25f, blown, t)) : 0;
        float down = s.piece.whole ? Ease(end + 0.35f, gone, t) : 0; // only bones are left to put down
        at += Vector3.down * (0.5f * down) + before * Vector3.forward * (0.02f * breath);
        var lie = Quaternion.AngleAxis(s.piece.whole ? Mathf.Lerp(180 + Lie, Lie, whole ? Ease(blown + 3 * bite, blown + 3 * bite + turn, t) : Ease(1.75f, 2.1f, along)) : Lie, Vector3.right) * s.rest; // turned over after the third bite
        var middle = Vector3.Lerp(start.position, at, raised) + Vector3.up * (0.06f * Mathf.Sin(Mathf.PI * raised));
        if (s.bodies[i].gameObject.activeSelf) Set(s, i, middle, Quaternion.Slerp(start.rotation, before * Quaternion.Euler(0, 0, Rolled) * lie, raised)); // its free end up, for the hand has it from below
        Pinch(s, middle, Quaternion.Slerp(slab.rotation, before * Quaternion.Euler(-12, 0, Rolled), raised), Ease(0, held, t) * (1 - (s.piece.whole ? 0 : Ease(end - 0.3f, gone, t))), raised);
        if (t > blown) camper.Nod(near);
        if (t < gone) return;
        s.bodies[i].gameObject.SetActive(false);
        if (jobs.Count == 1)
        {
            string taste = On.Taste(s.piece);
            Warmth.Add(On.Warms(s.piece));
            On.Eat(s.piece);
            Hint.Say(taste);
            Ate?.Invoke(taste);
        }
        Next();
    }

    void Bite(Shown s, int i)
    {
        if (s.piece.food == Food.Fish && s.piece.whole)
        {
            // Bitten as the fish on the stick (Heat.hlsl Flesh): the flank towards the eye first, fixed then, the other after it is turned over.
            if (bitten == 1) s.side = Vector3.Dot(s.bodies[i].right, eye.position - s.bodies[i].GetComponent<Renderer>().bounds.center) < 0 ? -1 : 1;
            if (bitten <= 3) s.eaten[bitten - 1] = 1;
            else if (bitten == 4) s.eatenFar.x = s.eatenFar.y = 1;
            else s.eatenFar.z = 1;
        }
        else if (s.piece.food == Food.Fish && bitten < 3) s.bodies[i].GetComponent<MeshFilter>().sharedMesh = SteaksOf(s.piece)[s.piece.slot % 2 * 3 + bitten]; // a steak: from the belly towards the back the hand holds
        else s.bodies[i].gameObject.SetActive(false);
    }

    // --- the stone

    void Update() { if (Time.timeScale > 0) Step(Mathf.Min(Time.deltaTime, 0.1f)); }

    /// Time going by for what lies on it, seen or not.
    public void Pass(float seconds) => On.Tick(seconds, camper.fire.Sim.SlabHeat);

    /// One frame of cooking, steam, smell and looks. It goes on while the hands are elsewhere.
    public void Step(float dt)
    {
        if (!camper) return;
        var sim = camper.fire.Sim;
        if (Laid) Pass(dt);
        if (act != Act.Lay)
        {
            var at = Laid ? laid : lies;
            if (slab.position != at.position) slab.SetPositionAndRotation(at.position, at.rotation);
        }
        if (embers.activeSelf != Laid) embers.SetActive(Laid);
        var shownSlab = Laid ? new Vector4(slab.position.x, slab.position.y, slab.position.z, 0.3f) : Vector4.zero;
        if (shownSlab != slabShown) Shader.SetGlobalVector(SlabId, slabShown = shownSlab); // Smoke.shader keeps its smoke low by the fire

        foreach (var gone in shown.Where(s => !On.pieces.Contains(s.Key)).ToArray())
        {
            foreach (var b in gone.Value.bodies) Pot.Discard(b.gameObject);
            shown.Remove(gone.Key);
        }
        foreach (var p in On.pieces)
        {
            var s = See(p);
            for (int i = 0; i < s.bodies.Length; i++) if (!jobs.Any(j => j.thing == s && j.body == i) || act == Act.Turn && !(jobs.Peek().thing == s && jobs.Peek().body == i)) Rest(s, i);
            Soften(s);
            Paint(s);
            Smell(s);
        }

        // Steam and smoke off the fish, as the stick's (Camper.steam, whose puffs it takes): the steam thickens as the side below comes to the turn,
        // and turns into a thin dark thread of smoke when it is about to burn; by night the fire lights it from behind. That is how one knows by night.
        if (!plumeMade && camper.steam)
        {
            FishBend.Wisps(steam);
            plumeMade = true;
        }
        Shown fumes = null; float turnSteam = 0, burnSmoke = 0;
        foreach (var p in On.pieces)
        {
            if (p.held || p.food != Food.Fish || !shown.TryGetValue(p, out var s)) continue;
            float st = p.Down.Near, sm = p.Down.Burning;
            if (st + sm * 2 > turnSteam + burnSmoke * 2) (fumes, turnSteam, burnSmoke) = (s, st, sm);
        }
        var rate = steam.emission;
        rate.rateOverTime = fumes != null ? 3 + turnSteam * 10 + burnSmoke * 12 : 0; // few thin threads
        if (fumes != null && act != Act.Eat) FishBend.Along(steam, Middle(fumes, 0) + Vector3.up * (fumes.high + 0.005f), fumes.bodies[0].rotation, fumes.look.shape.bounds.size.z * fumes.size, eye.position, fumes.look.shape.bounds.extents.y * fumes.size, burnSmoke);
        var look = steam.main;
        float grey = Mathf.Lerp(0.9f, 0.6f, burnSmoke); // burning fat smokes a pale blue-grey; dark it was lost against the slab by night
        look.startColor = new Color(grey, grey, grey, Mathf.Clamp01((Day.IsNight ? 0.14f : 0.03f) + (Day.IsNight ? 0.55f : 0.12f) * turnSteam + 0.6f * burnSmoke)); // torn threads cover a third of what the puffs did: by night they must still be seen against the dark

        // The fat a whole fish gives off darkens the stone round it as it cooks, and stays when the fish is taken (until the stone is lifted): it
        // also parts the fish from the slab by night.
        if (stain)
            for (int row = 0; row < stains.Length; row++)
            {
                var p = On.pieces.Find(x => x.whole && x.food == Food.Fish && x.slot / 2 == row);
                float wetness = !Laid ? 0 : Mathf.Max(stainShown[row] > 0 && p == null ? stainShown[row] : 0, p == null ? 0 : 0.18f + 0.55f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.15f, 1.0f, Mathf.Max(p.Sim.Left.Cooked, p.Sim.Right.Cooked))));
                if (p != null && shown.TryGetValue(p, out var sp) && !stains[row])
                {
                    var fat = new GameObject("Fat on the stone", typeof(MeshFilter), typeof(MeshRenderer));
                    fat.transform.SetParent(slab, false);
                    var box = sp.look.shape.bounds;
                    fat.GetComponent<MeshFilter>().sharedMesh = Patch(Place(row * 2, true), box.size.z * sp.size * 1.15f, box.size.y * sp.size * 1.6f);
                    stains[row] = fat.GetComponent<MeshRenderer>();
                    stains[row].sharedMaterial = stain;
                    stains[row].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                if (!stains[row] || Mathf.Abs(wetness - stainShown[row]) < 0.02f) continue;
                stainShown[row] = wetness;
                if (stains[row].enabled != wetness > 0) stains[row].enabled = wetness > 0;
                stainBlock.SetColor(StainColour, new Color(0.03f, 0.024f, 0.018f, wetness));
                stainBlock.SetFloat(StainGloss, 0.4f); // at 0.75 the cone above shone in it as a lamp's halo beside the fish
                stains[row].SetPropertyBlock(stainBlock);
            }

        // Wet stone is dark and shines; heat drives the damp out and leaves it pale.
        float dry = Laid ? Mathf.InverseLerp(40, 160, sim.SlabHeat) : 0, wet = Mathf.Max(sim.SlabWet, Laid ? 0 : Weather.Now.Wet) - dry * 0.25f;
        if (Mathf.Abs(wet - shownWet) < 0.01f) return;
        shownWet = wet;
        block.Clear();
        block.SetColor(Colour, Color.Lerp(new Color(0.88f, 0.76f, 0.63f), new Color(0.34f, 0.34f, 0.35f), Mathf.InverseLerp(-0.25f, 0.8f, wet)));
        block.SetFloat(Smooth, Mathf.Lerp(0.22f, 0.74f, wet));
        foreach (var r in looks) r.SetPropertyBlock(block);
    }

    /// A patch lying on the slab's own rough top, in its frame: a grid dropped on to its mesh once (a flat quad sank into its bumps and was not seen).
    Mesh Patch(Vector3 centre, float length, float width)
    {
        const int nx = 12, nz = 6;
        var feel = new List<MeshCollider>();
        foreach (var f in slab.GetComponentsInChildren<MeshFilter>())
            if (f.sharedMesh && !f.transform.IsChildOf(embers.transform) && !f.name.StartsWith("Fat")) { var c = f.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = f.sharedMesh; feel.Add(c); }
        Physics.SyncTransforms();
        var v = new Vector3[(nx + 1) * (nz + 1)]; var uv = new Vector2[v.Length]; var tri = new int[nx * nz * 6];
        for (int j = 0, k = 0; j <= nz; j++)
            for (int i = 0; i <= nx; i++, k++)
            {
                var local = centre + new Vector3((i / (float)nx - 0.5f) * length, 0, (j / (float)nz - 0.5f) * width);
                float top = 0;
                foreach (var c in feel) if (c.Raycast(new Ray(slab.TransformPoint(local + Vector3.up * 0.2f), -slab.up), out var hit, 0.5f)) top = Mathf.Max(top, slab.InverseTransformPoint(hit.point).y);
                (v[k], uv[k]) = (new Vector3(local.x, top + 0.002f, local.z), new Vector2(i / (float)nx, j / (float)nz));
            }
        for (int j = 0, t = 0; j < nz; j++)
            for (int i = 0; i < nx; i++, t += 6)
            {
                int k = j * (nx + 1) + i;
                (tri[t], tri[t + 1], tri[t + 2], tri[t + 3], tri[t + 4], tri[t + 5]) = (k, k + nx + 1, k + 1, k + 1, k + nx + 1, k + nx + 2);
            }
        foreach (var c in feel) if (Application.isPlaying) Destroy(c); else DestroyImmediate(c);
        var m = new Mesh { name = "Fat on the stone", vertices = v, uv = uv, triangles = tri };
        m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        return m;
    }

    /// Heat draws the water out: it shrinks, the flakes part, and the ends of a fillet rise on the side of the flesh. Lying on that side it stands on its ends.
    void Soften(Shown s)
    {
        if (s.soft == null) return;
        var p = s.piece;
        float done = Mathf.SmoothStep(0, 1, p.Herb ? p.cooked / 1.2f : (p.left.Cooked + p.right.Cooked) * 0.55f);
        foreach (var r in s.soft) r.SetBlendShapeWeight(0, done * 100);
        for (int i = 0; i < s.places.Length; i++) s.places[i].y = s.high + done * s.size * (p.food == Food.Fish ? p.turned ? 0.0055f : 0.001f : p.food == Food.Mushroom ? 0.0015f : 0);
    }

    void Rest(Shown s, int i)
    {
        if (!s.bodies[i].gameObject.activeSelf) return;
        // A slice that was turned before the others lies on its other side already.
        bool ahead = act == Act.Turn && jobs.Peek().thing == s && i > jobs.Peek().body;
        Set(s, i, slab.TransformPoint(s.places[i]), slab.rotation * Turned(s, ahead ? 180 : 0));
    }

    /// Nothing says how far it is but colour, sound and what the nose notices.
    void Smell(Shown s)
    {
        var p = s.piece;
        int now = p.Herb ? p.cooked > 4 ? 2 : p.cooked > 0.6f ? 1 : 0 : p.Down.Brown > 1.35f ? 2 : p.Down.Brown > 0.6f ? 1 : 0;
        if (now <= s.told) return;
        s.told = now;
        if (act == Act.Eat || (eye.position - slab.position).sqrMagnitude > 3 * 3) return;
        Hint.Say(now == 2 ? Where(s) + Name(p.food) + "에서 매캐한 탄내가 난다. 검어지는 조각을 뒤집거나 집으세요" : p.food switch { Food.Garlic => "산마늘 향이 알싸하게 퍼진다", Food.Berries => "베리가 터지며 달큰한 김이 오른다", Food.Mushroom => "버섯에서 구수한 흙내가 올라온다", _ => "아래쪽에서 노릇하게 익는 냄새가 올라온다" });
    }

    /// Which of several it is, from where the player is: "먼 쪽 왼쪽 " and the like; nothing when it lies alone.
    string Where(Shown s)
    {
        if (On.pieces.Count < 2) return "";
        var off = Middle(s, 0) - slab.position;
        var ahead = Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized;
        float across = Vector3.Dot(off, eye.right), along = Vector3.Dot(off, ahead);
        return (along > 0.05f ? "먼 쪽 " : along < -0.05f ? "가까운 쪽 " : "") + (across < -0.03f ? "왼쪽 " : across > 0.03f ? "오른쪽 " : "가운데 ");
    }

    static string Name(Food food) => food switch { Food.Garlic => "산마늘", Food.Berries => "베리", Food.Mushroom => "버섯", _ => "생선" };

    Shown See(Platter.Piece piece)
    {
        if (shown.TryGetValue(piece, out var s)) return s;
        shown[piece] = s = new Shown { piece = piece };
        var place = Place(piece.slot, piece.whole);
        if (piece.food == Food.Fish)
        {
            s.look = Camper.RoastFor(camper.roasts, piece.kind);
            // A steak: the two pieces of one fish are its two steaks, as large as the fish they were cut from.
            bool white = Species.Of(piece.kind) is { white: true } && whiteSteaks is { Length: > 0 };
            var mesh = piece.whole ? Lying(s.look.shape, out s.flank) : SteaksOf(piece)[piece.slot % 2 * 3];
            var box = piece.whole ? s.look.shape.bounds : mesh.bounds;
            s.size = piece.whole ? Mathf.Pow(piece.kg, 1 / 3f) * s.look.lengthAtKg / box.size.z : Mathf.Pow(piece.kg / 0.3f, 1 / 3f) * s.look.lengthAtKg / (white ? WhiteSteakFrom : SteakFrom); // a piece weighs 0.3 of its fish (Use)
            var body = Body("Fish on the stone", mesh, piece.whole ? s.look.skin : white ? whiteSteak : steak);
            if (piece.whole)
            {
                s.bones = Body("Bones", s.look.bones, s.look.skin);
                s.bones.SetParent(body, false);
                s.bones.gameObject.SetActive(false);
            }
            body.localScale = Vector3.one * s.size;
            s.bodies = new[] { body };
            s.middle = box.center;
            // A steak lies flat on a cut face (its x down, as a whole fish's flank), its back to the right where the hand takes it, the two
            // never turned alike.
            s.rest = piece.whole ? Quaternion.LookRotation(Vector3.left, Vector3.forward) : Quaternion.Euler(0, piece.slot % 2 == 0 ? -11 : 14, 0) * Quaternion.LookRotation(Vector3.forward, Vector3.right);
            s.eaten = new Vector4(0, 0, 0, -1); // on the stone: Heat.hlsl sears the side that touched it
            s.high = (piece.whole ? s.flank : box.extents.x) * s.size;
            s.places = new[] { place + Vector3.up * s.high };
            (s.round, s.aside) = (piece.whole ? 0.02f : 0.015f, 0); // a whole one at the root of its tail, a steak at its back
            s.far = piece.whole ? box.extents.z * s.size - 0.17f * box.size.z * s.size : box.max.y * s.size - 0.012f;
            return s;
        }
        if (piece.food is Food.Mushroom or Food.Garlic)
        {
            bool leafy = piece.food == Food.Garlic;
            s.size = leafy ? 1.1f : 1.25f;
            s.rest = leafy ? Quaternion.Euler(0, piece.slot % 2 * 16 - 8, 0) : Quaternion.LookRotation(Vector3.left, Vector3.forward);
            (s.round, s.far) = (0.024f, leafy ? 0.02f : 0.004f);
            s.bodies = (leafy ? new[] { leaves } : slices).Select(m => Body(leafy ? "Garlic on the stone" : "Mushroom on the stone", m, leafy ? leaf : slice, true)).ToArray();
            s.soft = s.bodies.Select(b => b.GetComponent<SkinnedMeshRenderer>()).ToArray();
            foreach (var b in s.bodies) b.localScale = Vector3.one * s.size;
            s.high = leafy ? 0.0005f : 0.0032f;
            s.places = s.bodies.Select((_, i) => place + new Vector3(leafy ? 0 : (i - 1) * 0.07f, s.high, leafy ? 0 : 0.005f * (i % 2 * 2 - 1))).ToArray();
            return s;
        }
        s.size = 0.52f;
        s.rest = Quaternion.Euler(0, 40 * piece.slot, 0);
        (s.round, s.far) = (0.026f, 0.02f);
        s.bodies = new[] { Instantiate(camper.kettle.pot.bits[(int)piece.food]).transform };
        Bounce.By(s.bodies[0]);
        s.bodies[0].localScale = Vector3.one * s.size;
        s.places = new[] { place + Vector3.up * 0.004f };
        return s;
    }

    Mesh[] SteaksOf(Platter.Piece piece) => Species.Of(piece.kind) is { white: true } && whiteSteaks is { Length: > 0 } ? whiteSteaks : steaks;

    /// A whole fish as it lies on its flank: its fins folded flat against the body (they stood out below it, through the stone, and held the body
    /// up off it by their length: a bright triangle under the fish by night). One copy per kind of fish.
    static readonly Dictionary<Mesh, (Mesh mesh, float half)> lying = new();
    static Mesh Lying(Mesh shape, out float half)
    {
        if (lying.TryGetValue(shape, out var made)) { half = made.half; return made.mesh; }
        var at = shape.vertices;
        float mid = shape.bounds.center.x;
        var off = at.Select(v => Mathf.Abs(v.x - mid)).OrderBy(x => x).ToArray();
        half = off[(int)(off.Length * 0.85f)]; // the body; the fins are the outermost few
        for (int i = 0; i < at.Length; i++) at[i].x = mid + Mathf.Clamp(at[i].x - mid, -half, half);
        var mesh = Instantiate(shape);
        mesh.SetVertices(at);
        mesh.RecalculateBounds();
        lying[shape] = (mesh, half);
        return mesh;
    }

    /// A whole fish's form as it cooks (FishBend): held by the tail its head droops about 10 degrees; on the stone the skin below shrinks and
    /// bows it, the tail's end lifting 5 cm and turning away from the cook, the head a little, so that its outline itself says it is time to
    /// turn, from the seat and by night (a little more than life); near burnt it curls further and draws in a tenth.
    void Sag(Shown s, Renderer fish, bool held, Platter.Piece p)
    {
        s.bend ??= new FishBend();
        float shrunk = FishBend.Shrunk(p.Sim), burning = FishBend.Burning(p.Down);
        var toCook = Vector3.ProjectOnPlane(eye.position - fish.bounds.center, Vector3.up);
        float droop = held ? 0.043f * s.look.shape.bounds.size.z * fish.transform.lossyScale.x : 0;
        s.bend.Apply(fish, s.look.shape, block, droop, held ? 0 : 0.05f * shrunk + 0.02f * burning, held ? Vector3.zero : -toCook.normalized, held ? 0 : 0.012f * shrunk, 0.09f * burning); // aside away from the cook: from the seat lifting and turning then both move it up the picture (towards the cook they cancelled)
    }


    static Transform Body(string name, Mesh mesh, Material skin, bool soft = false)
    {
        if (soft)
        {
            var r = new GameObject(name).AddComponent<SkinnedMeshRenderer>();
            (r.sharedMesh, r.sharedMaterial, r.localBounds) = (mesh, skin, new Bounds(mesh.bounds.center, mesh.bounds.size * 1.4f));
            Bounce.By(r);
            return r.transform;
        }
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = skin;
        Bounce.By(go.transform);
        return go.transform;
    }

    /// Tells Heat.hlsl that this is no whole fish.
    static readonly Vector3 Cut = new(-1, 0, 0), WhiteCut = new(-1, 0, 1), Shroom = new(-1, 1, 0); // a steak is cooked from below and from its rim

    void Paint(Shown s)
    {
        var p = s.piece;
        if (p.food == Food.Fish)
        {
            var fish = s.bodies[0].GetComponent<Renderer>();
            var steaks = p.whole ? null : SteaksOf(p);
            Camper.Paint(block, fish, p.Sim, p.whole ? s.look.shape.bounds : steaks[p.slot % 2 * 3].bounds, p.whole ? s.look.spine : steaks == whiteSteaks ? WhiteCut : Cut, s.eaten, s.bones ? s.bones.GetComponent<Renderer>() : null, p.held && act == Act.Eat ? (1 - Bounce.Held) * Mathf.Max(Bounce.AtHearth, Bounce.FireBeside) : 0, s.eatenFar, s.side); // in the hand before the eye it keeps what the hand keeps of the fire
            if (p.whole) Sag(s, fish, p.held, p);
            return;
        }
        if (p.food == Food.Mushroom)
        {
            for (int i = 0; i < s.bodies.Length; i++) Camper.Paint(block, s.soft[i], p.Sim, slices[i].bounds, Shroom, Vector4.zero, null);
            return;
        }
        foreach (var body in s.bodies)
        {
            Color tint;
            if (p.food == Food.Garlic) tint = Color.Lerp(Color.Lerp(Color.white, new Color(1.3f, 1.15f, 0.6f), p.cooked), new Color(0.12f, 0.08f, 0.05f), Mathf.InverseLerp(2.2f, 4.5f, p.cooked));
            else tint = Color.Lerp(new Color(1.2f, 0.9f, 1.1f), new Color(1.6f, 0.3f, 0.5f), p.cooked);
            if (p.food == Food.Berries) body.localScale = new Vector3(1, Mathf.Lerp(1, 0.45f, p.cooked), 1) * s.size;
            foreach (var r in body.GetComponentsInChildren<Renderer>())
                for (int m = 0; m < r.sharedMaterials.Length; m++)
                {
                    r.GetPropertyBlock(block); // the light Bounce gave the whole: a material's own block hides it
                    block.SetColor(Colour, r.sharedMaterials[m].GetColor(Colour) * tint);
                    r.SetPropertyBlock(block, m);
                }
        }
    }
}
