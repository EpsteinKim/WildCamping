using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

/// What the player does in camp with one key: light and feed the fire, roast a fish on a stick, eat it, sit. Everything else the hands can do is a Chore beside it.
[DefaultExecutionOrder(60)]
public class Camper : MonoBehaviour
{
    public Campfire fire;
    public Terrain ground;
    public Transform woodpile;
    public Mesh[] cobbles; // that hold the tarpaulin over it (CampBuilder.Strewn)
    public Material cobbled;
    public GameObject stickShape;
    /// How each kind lies on the stick; whatever is not listed looks like the first.
    public OnStick[] roasts;
    public ParticleSystem steam;

    /// For sound. Sizzle gives 0..1 every time the level moves; Sat gives true on sitting down, false on getting up.
    public event Action Turned, TookLog;
    public event Action<float> Sizzle;
    /// How near to burning the side below of what roasts on the stick is, 0 to 1 (CampSounds crackles).
    public float Charring { get; private set; }
    public event Action<Doneness> Bit, Ate;
    public event Action<bool> Sat;

    [Serializable]
    public struct OnStick
    {
        public string kind;
        public Mesh shape, bones;
        public Material skin;
        public float lengthAtKg;
        /// Height of the backbone at the tail and at the snout, and 1 for white flesh. Heat.hlsl cuts along it.
        public Vector3 spine;
    }

    /// Puts a caught fish into the bag; it can then be roasted at a burning fire.
    public void GiveFish(float kg, string kind = "")
    {
        bag.Enqueue((kg, kind));
        // By night one who has eaten is sent to bed next (Goals): the fire waits for the morning.
        Say(Flavour.Tasted.Count == 0 ? "물고기를 챙겼습니다. 모닥불에서 구울 수 있습니다" : $"물고기를 챙겼습니다. {(Day.Hour is > 19.5f or < 4.5f ? "아침에 " : "")}구워 먹거나, 상인이 오면 물건과 바꿀 수 있습니다");
    }

    public int FishInBag => bag.Count;
    /// The kept fish, the next to be cooked first: the stringer in the shallows shows them. Not the one half roasted.
    public IEnumerable<(float kg, string kind)> Bag => rested != null ? bag.Skip(1) : bag;
    public (float kg, string kind) TakeFish() { rested = null; return bag.Dequeue(); }
    /// The same, with how far it was roasted if it was put down half done (null if raw), for the stone to go on from there.
    public (float kg, string kind) TakeFish(out CookingSim was) { was = rested; return TakeFish(); }
    /// This one out of the bag, the rest kept in their order; not the one half roasted.
    public void TakeFish((float kg, string kind) fish)
    {
        var all = bag.ToList(); int i = all.FindIndex(rested != null ? 1 : 0, f => f == fish);
        if (i < 0) return;
        all.RemoveAt(i); bag.Clear(); foreach (var f in all) bag.Enqueue(f);
    }
    public (float kg, string kind) NextFish => bag.Peek();
    /// Whether any fish in the bag is light enough, for the stone: a perch behind a pike may go on it.
    public bool Holds(float most) => bag.Any(f => f.kg <= most);
    /// The first fish in the bag that is light enough, taken out of it, the rest kept in their order; with how far it was roasted if it is the one
    /// put down half done (null otherwise).
    public (float kg, string kind) TakeFish(float most, out CookingSim was)
    {
        if (bag.Peek().kg <= most) return TakeFish(out was);
        var all = bag.ToList(); int i = all.FindIndex(f => f.kg <= most);
        var fish = all[i]; all.RemoveAt(i);
        bag.Clear(); foreach (var f in all) bag.Enqueue(f);
        was = null; // the one half roasted is the first, and stays first
        return fish;
    }
    /// The next raw fish that is light enough, or null; never the one half roasted. `take`: out of the bag, the rest kept in their order.
    public (float kg, string kind)? RawFish(float most, bool take = false)
    {
        int i = 0, at = -1;
        (float kg, string kind) fish = default;
        foreach (var f in bag) { if (at < 0 && f.kg <= most && (i > 0 || rested == null)) (at, fish) = (i, f); i++; }
        if (at < 0) return null;
        if (take) { var all = bag.ToList(); all.RemoveAt(at); bag.Clear(); foreach (var f in all) bag.Enqueue(f); }
        return fish;
    }
    public Kettle kettle { get; private set; }
    public HotStone stone { get; private set; }
    /// How the left and the right hand hold things right now; null for an empty hand.
    public readonly HandHold[] Held = new HandHold[2];
    /// How they hold the book, sheet or prints that fill them (Walker.HandsFull).
    public readonly HandHold[] Reading = new HandHold[2];
    public CookingSim Cooking { get; private set; }
    public bool Seated => seat;
    /// What one sits on.
    public CampSpot On => seat;
    public bool HasLog => log;
    public bool HandsFree => !log && Cooking == null && !Busy;

    readonly Warming warming = new();

    public const float Standing = 1.65f;
    const float Sitting = 0.74f, SitSeconds = 1.5f, BiteSeconds = 1.4f, TurnSeconds = 0.8f, BitesEnd = 0.6f + 5 * BiteSeconds + TurnSeconds, MealSeconds = BitesEnd + 2.3f, Arm = 2.7f;
    // The model is 1.15 m long and drawn longer: from the seats a shorter one would not reach the fire.
    const float Stretch = 1.25f, StickLength = 1.15f * Stretch, FistFromEnd = 0.09f;

    readonly Queue<(float kg, string kind)> bag = new();
    CookingSim rested; // the next fish of the bag, when it was put down half roasted: it goes on from there
    FishBend bend = new();
    MaterialPropertyBlock stickBlock; float stickShown = -1;
    static readonly int StickColour = Shader.PropertyToID("_BaseColor");
    static readonly int DimId = Shader.PropertyToID("_Dim"), EatenFarId = Shader.PropertyToID("_EatenFar");
    bool wisps; // the fish on the stick's form as it cooks
    OnStick roast;
    CampWeather weather;
    float damp; // of the log in the hands
    Chore[] chores = Array.Empty<Chore>();
    Pouch pouch;
    Flask flask;
    Stool stool;
    Trap trap;
    Anchoring anchor;
    readonly RaycastHit[] hits = new RaycastHit[8];
    Transform eye, log, stick, fish, bones, stickEnd;
    HandHold onLog, offPile, underLog, onStick;
    float empty = 1; // seconds since the hands held something
    float given;     // while they still guide the log towards the fire
    Walker walker;
    Angler angler;
    CharacterController body;
    MaterialPropertyBlock block;
    CampSpot seat;
    Vector3 stoodAt, satAt;
    Vector3 seatedEye, leaned; // leaned: how far the eye has come forward over the knees while roasting, in the world
    float lean;
    float spin, spinSpeed, reach, meal = -1, sit, sizzle, holdAge, swayed, turnTo, pitchTo;
    float lift; // metres the wheel has raised the fish over the raked coals, or lowered it
    bool beyond; // the stick does not reach the coals from here
    float stroke = 0.35f; // of the wrist, as it turns the stick: 0 to 0.7 over with it, then back
    const float Stroke = 75; // degrees of the stick to each
    float cool; // seconds the side down has not been hot enough to cook
    float brought; // how far the stick has come from the coals to before the body, 0 to 1
    int bitten;
    float eatSide; // which flank was towards the eye at the first bite: it is eaten first, the other after turning it over (Heat.hlsl Flesh)
    Vector3 mealFrom; // where the meal began: walking off ends it, nothing lost
    bool sitting, turning;
    Quaternion hand;
    bool fetches;           // getting up from the seat for a log
    Vector3 stride;         // the step to the pile
    Vector3 logFrom, stoop; // as it lies on the pile, in the world; how far the eye has to come down for the hand to get there, in the player's axes
    Quaternion logTurn;
    float grabs, bow;       // seconds until the hand is there; 0 to 1: how far down the eye is
    (Vector3 at, Quaternion turn) logMiddle;

    void Start()
    {
        Begin();
        // The fish on the stick, not bitten into yet, is written back into the bag as the next one. The save knows only weight and kind: there it is raw again, as is one put down half roasted.
        IEnumerable<(float kg, string kind)> Whole() => Cooking != null && meal < 0 ? bag.Prepend((Cooking.Kg, roasting)) : bag;
        Save.Part("bag", () => Whole().Select(f => f.kg).ToList(), list => { bag.Clear(); rested = null; foreach (float kg in list) bag.Enqueue((kg, "")); });
        Save.Part("tasted", () => Flavour.Tasted.ToList(), list => { Flavour.Tasted.Clear(); if (list != null) Flavour.Tasted.UnionWith(list); });
        // Of its own, after the weights: saves from before the catfish have only those.
        Save.Part("bagKinds", () => Whole().Select(f => f.kind).ToList(), list =>
        {
            var fish = bag.Select((f, i) => (f.kg, i < list.Count ? list[i] : "")).ToArray();
            bag.Clear();
            foreach (var f in fish) bag.Enqueue(f);
        });
    }

    public void Begin()
    {
        eye = GetComponentInChildren<Camera>().transform;
        walker = GetComponent<Walker>();
        angler = GetComponent<Angler>();
        body = GetComponent<CharacterController>();
        // One steps over the pieces by the block: only the look meets them, or the half step to the block (Chopper) hopped onto one.
        foreach (var spot in FindObjectsByType<CampSpot>(FindObjectsSortMode.None)) if (spot.kind == CampSpot.Kind.Wood && spot.TryGetComponent<Collider>(out var piece)) Physics.IgnoreCollision(body, piece);
        block = new MaterialPropertyBlock();
        kettle = GetComponent<Kettle>();
        stone = GetComponent<HotStone>();
        pouch = GetComponent<Pouch>();
        flask = GetComponent<Flask>();
        if (!TryGetComponent(out stool)) stool = gameObject.AddComponent<Stool>(); // in no world built before 2026-12-30
        if (!TryGetComponent(out trap)) trap = gameObject.AddComponent<Trap>(); // as the stool: no world needs building for it
        if (!GetComponent<Workbench>()) gameObject.AddComponent<Workbench>(); // nor this
        if (!GetComponent<Belongings>()) gameObject.AddComponent<Belongings>(); // nor this
        if (!GetComponent<PrintLine>()) gameObject.AddComponent<PrintLine>(); // nor this
        if (!GetComponent<Peering>()) gameObject.AddComponent<Peering>(); // nor this
        if (!GetComponent<Sounding>()) gameObject.AddComponent<Sounding>(); // nor this
        if (!GetComponent<HoopAfloat>()) gameObject.AddComponent<HoopAfloat>(); // nor this
        if (!GetComponent<Adrift>()) gameObject.AddComponent<Adrift>(); // nor this
        Drying.Smoker(this); // as the trap
        if (!TryGetComponent(out weather)) weather = gameObject.AddComponent<CampWeather>(); // nor this; last, so that everything else is asked first
        anchor = GetComponent<Anchoring>();
        chores = GetComponents<Chore>();
        foreach (var c in chores) c.Begin(this);
        if (!GetComponent<ReflectorWall>()) gameObject.AddComponent<ReflectorWall>().Begin(this); // nor this
        if (!GetComponent<Shelf>()) gameObject.AddComponent<Shelf>().Begin(this); // nor this
        if (!GetComponent<StuffBox>()) gameObject.AddComponent<StuffBox>().Begin(this); // nor this; beside the bench, which stands by now
    }

    Chore Busy { get { foreach (var c in chores) if (c.Busy) return c; return null; } }

    /// The key that frees the hands now (Chore.Down); null when they are free, or only the work's end frees them, as at the roast.
    public string Down => Cooking != null ? null : log ? "E로" : Busy is { } chore ? chore.Down : null;

    /// Fine work before the eyes: nothing behind it is to be pointed out.
    public bool AtWork { get { foreach (var c in chores) if (c.Fine) return true; return false; } }

    void LateUpdate()
    {
        if (Time.timeScale == 0) return;
        bool free = Cursor.lockState == CursorLockMode.Locked;
        bool leave = free && (Controls.Held(Key.W) || Controls.Held(Key.A) || Controls.Held(Key.S) || Controls.Held(Key.D));
        Tick(Mathf.Min(Time.deltaTime, 0.1f), free && Controls.Pressed(Key.E), free && Controls.LeftHeld, free ? Controls.Step : 0, leave, free && Controls.Pressed(Key.Tab), free && Controls.Pressed(Key.T),
            free ? Controls.Axis(Key.D, Key.A) : 0);
    }

    readonly Closer closer = new();

    /// The head bends closer over fine work and rises again after it (Closer). The mouse turns as much slower.
    void Bend(float dt)
    {
        bool fine = false;
        if (!walker.HandsFull) foreach (var c in chores) fine |= c.Fine;
        fine |= Cooking != null && meal < 0 && brought == 0; // roasting too: the cook leans in to see how it does
        fine |= angler && angler.Fine; // a small fish held up to take the hook out
        if (!closer.On && !fine) return;
        var cam = eye.GetComponent<Camera>();
        if (cam.usePhysicalProperties) { closer.Drop(); return; } // the photo camera has its own lens, and puts the view back itself
        Settings.Steady = closer.Tick(fine, Settings.HeadMovement, dt);
        cam.fieldOfView = Settings.Now.fieldOfView * Settings.Steady;
    }

    /// Switched off or loaded anew in the middle of it: Settings outlives the scene.
    void OnDisable()
    {
        if (!closer.On) return;
        closer.Drop();
        Settings.Steady = 1;
        if (eye && eye.GetComponent<Camera>() is { usePhysicalProperties: false } cam) cam.fieldOfView = Settings.Now.fieldOfView;
    }

    /// One frame. `push` is one notch of the wheel: away from the body or towards it.
    public void Tick(float dt, bool use, bool turn, float push, bool leave, bool tab = false, bool thermos = false, float roll = 0)
    {
        Settle(dt, leave);
        Bend(dt);
        rested?.Tick(dt, 0, 0);
        empty = Held[0] != null && !(anchor && anchor.Moving) || Held[1] != null ? 0 : empty + dt; // the anchor leaves the rod in the right hand
        Held[0] = Held[1] = null;

        // With the rod put away the fight would stand still, and a fish in the hands be gone: until it is over nothing in camp is seen, taken up or opened.
        bool fights = HandsFree && angler && angler.Engaged;
        if (fights) turn = tab = thermos = false;
        var spot = walker.HandsFull || fights || Rower.Under ? null : Looked(); // from the boat nothing ashore is taken up: it could not be put down again there
        bool rod = HandsFree && !walker.HandsFull && empty > 0.3f; // they let go and sink first
        foreach (var c in chores) rod &= fights || !c.Wants(spot);
        rod &= !warming.Here;
        // Laid down on its rest the rod stays there and goes on fishing, whatever the hands do meanwhile.
        if (angler) { angler.Elsewhere = !rod; if (angler.enabled != (rod || angler.Laid)) angler.enabled = rod || angler.Laid; }
        if (walker.HandsFull) { (Held[0], Held[1]) = (Reading[0], Reading[1]); if (pouch) pouch.Fly(dt); return; } // bait just thrown falls on

        // Whoever has something in the hands answers; with free hands, the first that has an offer.
        var chore = Busy;
        string offer = chore ? chore.Offer(spot) : "";
        if (!chore && HandsFree && sit is 0 or 1)
            foreach (var c in chores) if ((!fights || c is Anchoring) && (offer = c.Offer(spot)) != "") { chore = c; break; } // the anchor leaves the rod in the hand
        if (!chore) offer = Offer(spot);
        if (flask && HandsFree) offer += flask.Aside(spot);
        if (stool) offer += stool.Aside(spot);
        if (trap) offer += trap.Aside(spot);
        if (offer != "") Hint.Offer(offer);
        if (use && meal < 0 && sit is 0 or 1) { if (chore) chore.Use(spot); else Use(spot); }
        else if (use && meal > 0.3f && meal < MealSeconds) meal = MealSeconds; // pressed again: it is eaten, at once, nothing lost; the meal never holds one up
        foreach (var c in chores) c.Tick(dt, new Chore.Press { spot = spot, hold = turn, leave = leave, pouch = tab, flask = thermos, push = push, roll = roll });

        bool near = seat && sit == 1 && (fire.transform.position - eye.position).sqrMagnitude < 9;
        warming.Tick(dt, near && Chilly && HandsFree && !(angler && angler.Thrown), eye, fire, Held);
        if (near && fire.Sim.Lit) { Warmth.Glow(warming.Out ? dt : dt / 2); Gear.Used(Gear.Thing.Wall); }
        if (fetches && !seat)
        {
            fetches = false;
            if (HandsFree && Pile()) TakeLog(Pile());
        }
        if (log) Carry(dt); else bow = Mathf.MoveTowards(bow, 0, dt / 0.8f);
        if (!log && given > 0) { given -= dt; Held[0] ??= underLog; Held[1] ??= onLog; }
        if (Cooking != null) Roast(dt, turn, push, spot && spot.kind == CampSpot.Kind.Fire);
        else if (heldShown) { fire.Rake(null, 0, dt); Shader.SetGlobalVector(HeldId, Vector4.zero); heldShown = false; }
        else Hiss(0);
    }

    /// What lies in the middle of the view within arm's reach. A thick ray, so a thin edge is enough.
    CampSpot Looked()
    {
        int n = Physics.SphereCastNonAlloc(eye.position, 0.07f, eye.forward, hits, Arm, ~0, QueryTriggerInteraction.Ignore);
        CampSpot best = null;
        float near = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            if (hits[i].collider == body || hits[i].distance >= near) continue;
            near = hits[i].distance;
            best = hits[i].collider.GetComponentInParent<CampSpot>();
            // The slab and the loose stones of the hearth are the fire too: after the match the eyes rested there, and nobody said that the fish goes on now.
            if (!best && Vector3.ProjectOnPlane(hits[i].point - fire.transform.position, Vector3.up).sqrMagnitude < 0.65f * 0.65f) best = fire.GetComponent<CampSpot>();
            // The bare ground of the pile is the pile too: only its logs can be hit, and once they were gone nothing said where wood comes from.
            if (!best && Bare && (hits[i].point - woodpile.position).sqrMagnitude < 0.55f * 0.55f) best = woodpile.GetComponent<CampSpot>();
        }
        return best && best == seat ? null : best;
    }

    string Offer(CampSpot spot)
    {
        if (meal >= 0 || sit is > 0 and < 1) return "";
        var kind = spot ? spot.kind : (CampSpot.Kind)(-1);
        if (Cooking != null) return Skewer(kind == CampSpot.Kind.Fire);
        if (log) return kind != CampSpot.Kind.Fire ? "모닥불을 보면 넣을 수 있습니다   E  장작 내려놓기" : fire.Sim.Logs.Count < FireSim.Most ? "E  장작 넣기" : "장작이 가득 찼습니다";
        return kind switch
        {
            CampSpot.Kind.Fire when !fire.Sim.Lit => fire.Sim.Logs.Count > 0 ? Dry ? bag.Count > 0 ? rested != null ? "E  불 붙이기. 불이 붙으면 굽던 물고기를 마저 굽습니다" : "E  불 붙이기. 불이 붙으면 가방의 물고기를 굽습니다" : "E  불 붙이기" : "E  불 붙이기. 숲에서 마른 가지를 주워 오면 더 잘 붙습니다" : Bare ? "장작이 없습니다. 도끼로 통나무를 쪼개세요" : "장작이 없습니다. 장작더미를 보고 E로 가져와 넣으세요",
            CampSpot.Kind.Fire when fire.Sim.Low => (Bare ? "장작이 거의 다 탔습니다. 도끼로 통나무를 쪼개 넣으세요" : "장작이 거의 다 탔습니다. 장작더미에서 가져와 넣으세요") + (bag.Count > 0 ? "   " + Roasting : seat ? "   E  일어나기" : ""),
            CampSpot.Kind.Fire when bag.Count > 0 => Roasting,
            CampSpot.Kind.Wood => !Wood(spot) ? "장작더미가 비었습니다. 도끼로 통나무를 쪼개면 다시 쌓입니다" : bag.Count > 0 && !fire.Sim.Lit && fire.Sim.Logs.Count == 0 ? "E  장작 들기. 모닥불에 넣고 불을 붙이면 물고기를 굽습니다" : weather && weather.Wet > 0.3f && spot.transform == woodpile ? "E  젖은 장작 들기" : "E  장작 들기",
            CampSpot.Kind.Seat => Chilly && (fire.transform.position - spot.transform.position).sqrMagnitude < 9 ? "E  앉기. 앉으면 불에 손을 녹입니다" : "E  앉기",
            _ => seat ? "E  일어나기" : "",
        };
    }

    string Roasting => rested != null ? "E  굽던 물고기 마저 굽기" : "E  가방의 물고기 굽기";

    string Skewer(bool atFire)
    {
        if (holdAge < 9) return "아래쪽이 익으면 왼쪽 버튼을 길게 눌러 꼬치를 뒤집습니다   휠  들기, 낮추기";
        if (Cooking.Is == Doneness.Right) return atFire && fire.Sim.Lit ? Cooking.Line(downLeft, true) : "다 익었습니다   E  먹기";
        if (atFire) return !fire.Sim.Lit ? "불이 꺼졌습니다   E  꼬치 내려놓기" : cool <= 12 ? Cooking.Line(downLeft, true, Almost) : Cold;
        if (Cooking.Is == Doneness.Burnt) return "탔습니다   E  그래도 먹기";
        var way = fire.transform.position - transform.position;
        int side = Mathf.RoundToInt(Vector3.SignedAngle(transform.forward, new Vector3(way.x, 0, way.z), Vector3.up) / 90) & 3;
        return Elsewhere[side * 4 + (!fire.Sim.Lit || Dying ? 2 : 0) + (Far ? 1 : 0)];
    }

    /// When to turn it by what is seen of it, the eye and the brown at the rim (Heat.hlsl: both are there when the side down is done). Without the guide it is thought once, until it has been turned in time.
    static string Almost => Settings.Now.guide > 0 ? "거의 익음. 갈색이 옆구리로 번지고 지글거리는 소리가 커지면 뒤집을 때" : Hint.Told("turn by eye") ? "아래쪽: 거의 익음" : "갈색이 옆구리로 번지고 크게 지글거리면 뒤집자";

    const string NoHeat = "불이 약해 잘 익지 않습니다   E  꼬치를 내려놓고, 장작더미에서 장작을 가져와 넣으세요";
    /// Why the side down does not get hot, and what helps: a sinking fire is first followed down with the wheel, then fed.
    string Cold => beyond ? "꼬치가 숯에 닿지 않습니다. 불을 보며 W로 한 걸음 다가서세요"
        : fire.Sim.Flame + fire.Sim.Coals > 0.1f && fire.Sim.Logs.Exists(l => l.Caught < 1) ? "장작에 불이 옮겨붙는 중입니다. 조금만 기다리세요"
        : lift > Lowest + 0.01f ? "불이 약해 잘 익지 않습니다. 휠로 꼬치를 낮춰 숯에 가까이 대세요" : NoHeat;

    /// Not done yet, and the eyes are not on the fire: where it is, by quarter turns to the right; whether it still cooks; whether the cook has walked off, and may put the stick down.
    static readonly string[] Elsewhere = (from place in new[] { "앞의", "오른쪽", "등 뒤의", "왼쪽" } from low in new[] { false, true } from far in new[] { false, true }
        select (low ? $"불이 약해 익지 않습니다. {place} 모닥불을 보세요" : $"아직 덜 익었습니다. {place} 모닥불을 보며 더 구우세요") + (far ? "   E  꼬치 내려놓기" : "")).ToArray();
    bool Far => Vector3.ProjectOnPlane(fire.transform.position - transform.position, Vector3.up).sqrMagnitude > 2.5f * 2.5f;

    void Use(CampSpot spot)
    {
        var kind = spot ? spot.kind : (CampSpot.Kind)(-1);
        if (Cooking != null)
        {
            // Done on both sides it is eaten wherever one looks, burnt only away from the fire, raw never: a stray press should not end the roast.
            bool atFire = kind == CampSpot.Kind.Fire;
            if (Cooking.Is == Doneness.Right || Cooking.Is == Doneness.Burnt && !atFire) { meal = 0; bitten = 0; holdAge = 99; eatSide = 0; mealFrom = transform.position; }
            else if (atFire ? !fire.Sim.Lit || cool > 12 && Cold == NoHeat : Far && holdAge >= 9) PutUp(); // where Skewer says so: or the hands were never free for the wood it asks for
        }
        else if (log)
        {
            if (kind == CampSpot.Kind.Fire) { if (fire.Feed(log))
                {
                    (log, given, fire.Sim.Logs[^1].Wet) = (null, 0.2f, damp);
                    if (damp > 0.3f) Hint.Say(fire.Sim.Lit ? "비에 젖은 장작이다. 연기를 내며 마르고 나면 천천히 붙는다" : "비에 젖은 장작이다. 마른 가지를 주워 와 E로 불을 붙이면 연기를 내며 천천히 붙는다");
                }
            }
            else PutBack();
        }
        else if (kind == CampSpot.Kind.Fire && !fire.Sim.Lit)
        {
            if (fire.Sim.Kindling < 0.5f && pouch && pouch.Spend(Food.Twigs)) fire.Sim.Lay();
            if (fire.Sim.Logs.Count > 0 && TryGetComponent(out Matches matches)) matches.Light(); else fire.Light();
        }
        else if (kind == CampSpot.Kind.Fire && bag.Count > 0) TakeStick(bag.Dequeue());
        else if (kind == CampSpot.Kind.Wood && Wood(spot))
        {
            // From the seat no arm gets there: up first, then to the pile.
            if (seat) (sitting, fetches) = (false, true); else TakeLog(Wood(spot));
        }
        else if (kind == CampSpot.Kind.Seat) SitDown(spot);
        else if (seat) sitting = false;
    }

    /// Too low to cook on wherever the stick is held: it wants wood.
    /// Cold enough to hold the hands to the fire, and it burns.
    bool Chilly => fire.Sim.Lit && Warmth.ColdAt(eye.position.y) > 0.1f;
    bool Dying => fire.Sim.Flame < 0.15f && fire.Sim.Coals < 0.5f;

    /// There is kindling under the logs or in the pouch.
    bool Dry => fire.Sim.Kindling >= 0.5f || !pouch || pouch.Has(Food.Twigs);

    // --- wood

    /// No log is left on the pile.
    public bool Bare => !Pile();

    /// The last log still lying on the pile; the pile is laid from the bottom up.
    Transform Pile()
    {
        for (int i = woodpile.childCount - 1; i >= 0; i--) if (woodpile.GetChild(i).gameObject.activeSelf) return woodpile.GetChild(i);
        return null;
    }

    /// The pile's topmost log, or the piece lying by the block that one looks at.
    Transform Wood(CampSpot spot) => spot.transform == woodpile ? Pile() : spot.transform;

    void TakeLog(Transform from)
    {
        damp = from.parent == woodpile && weather ? weather.Wet : 0;
        if (weather) weather.TurnBack(); // before the log is copied: in the hand it casts a shadow again
        log = Instantiate(from.gameObject, from.position, from.rotation).transform;
        if (log.TryGetComponent(out CampSpot own)) own.enabled = false; // in the hand it is nothing to look for (Guide)
        foreach (var c in log.GetComponentsInChildren<Collider>()) c.enabled = false;
        from.gameObject.SetActive(false);
        log.SetParent(eye, true);
        Bounce.On(log); // until the fire takes it (Campfire.Tick)
        // Taken from above by the right hand, near its end; the left one comes under the other. However a wedge lies on the pile, the hands go by its own top and right end.
        float end = Mathf.Sign(Vector3.Dot(log.forward, eye.right + 0.5f * eye.forward)); // lying away from the player it is taken from the right too
        var lies = Quaternion.LookRotation(Vector3.forward * end, log.InverseTransformDirection(Vector3.up));
        var wood = log.GetComponentInChildren<MeshFilter>();
        var box = new Bounds();
        for (int i = 0; i < 8; i++)
        {
            var corner = wood.sharedMesh.bounds.min + Vector3.Scale(wood.sharedMesh.bounds.size, new Vector3(i & 1, i >> 1 & 1, i >> 2));
            corner = Quaternion.Inverse(lies) * log.InverseTransformPoint(wood.transform.TransformPoint(corner));
            if (i == 0) box = new Bounds(corner, Vector3.zero); else box.Encapsulate(corner);
        }
        var middle = new GameObject("Middle of the log").transform;
        middle.SetParent(log, false);
        middle.SetLocalPositionAndRotation(lies * box.center, lies);
        float thick = Mathf.Clamp(box.extents.y, 0.035f, 0.06f);
        onLog = new HandHold(middle, new Vector3(0, box.extents.y - thick, 0.09f), Vector3.back, new Vector3(0.25f, 0.97f, 0), thick) { Closed = 0 };
        // On the pile it is taken aslant, the heel of the hand up and towards the player: square across it the wrist gave out, and shoulder and all came into view.
        var side = middle.InverseTransformDirection(Hands.Shoulder(eye, 1) - middle.position);
        side.y = 0;
        var aslant = Quaternion.AngleAxis(Mathf.Clamp(Vector3.SignedAngle(Vector3.right, side, Vector3.up), -40, 40), Vector3.up);
        offPile = new HandHold(middle, new Vector3(0, box.extents.y - thick, 0.09f), aslant * Vector3.back, aslant * new Vector3(-0.4f, 0.92f, 0), thick);
        underLog = new HandHold(middle, new Vector3(0, -box.extents.y, -0.1f), new Vector3(-1, 0.1f, 0.35f), true) { Closed = 0 };
        logMiddle = (middle.localPosition, lies);
        (logFrom, logTurn, holdAge) = (log.position, log.rotation, 0);
        // Standing the arm ends short of the pile, and the log came to the hand: one goes down on the knees, leaning a little, and steps up to it for what is still missing.
        // An arm's length before it and above it, not over it: there it had gone from sight below.
        var way = middle.TransformPoint(0, box.extents.y, 0.09f) + Vector3.up * 0.05f - Hands.Shoulder(eye, 1);
        var level = Vector3.ProjectOnPlane(way, Vector3.up).normalized;
        way -= (level + Vector3.down) * (0.7f * (Hands.Grasp - 0.05f));
        float ahead = Mathf.Max(0, Vector3.Dot(way, level)), leans = Mathf.Min(ahead, 0.3f);
        stride = level * (ahead - leans);
        stoop = transform.InverseTransformVector(level * leans + Vector3.down * Mathf.Clamp(-way.y, 0, 0.8f));
        grabs = 0.3f + 0.6f * stoop.magnitude + 0.3f * stride.magnitude;
    }

    void PutBack()
    {
        for (int i = 0; i < woodpile.childCount; i++)
            if (!woodpile.GetChild(i).gameObject.activeSelf) { woodpile.GetChild(i).gameObject.SetActive(true); break; }
        Discard(log.gameObject);
        log = null;
    }

    void Carry(float dt)
    {
        holdAge += dt;
        if (holdAge < grabs)
        {
            body.Move(stride * (dt / grabs));
            walker.Toward(onLog.Middle + Vector3.up * 0.4f - eye.position, 1 - Mathf.Exp(-3 * dt)); // a little above it: looking straight down one saw the arm end at the shoulder
        }
        if (holdAge >= grabs && holdAge - dt < grabs) TookLog?.Invoke();
        float up = holdAge - grabs, t = Mathf.SmoothStep(0, 1, up / 0.65f);
        bow = up < 0 ? holdAge / grabs : Mathf.MoveTowards(bow, 0, dt / 0.8f);
        onLog.Closed = holdAge / grabs;
        onLog.Regrip = (offPile, 1 - t);
        underLog.Closed = Mathf.InverseLerp(0.2f, 0.75f, up);
        (Held[0], Held[1]) = (up > 0.2f ? underLog : null, onLog);
        // Across before the chest, its top a little towards the face, so that one sees the hand on it.
        var turn = Quaternion.LookRotation(new Vector3(0.96f, -0.06f, -0.12f), new Vector3(0, 0.94f, -0.34f)) * Quaternion.Inverse(logMiddle.turn);
        log.SetPositionAndRotation(Vector3.Lerp(logFrom, eye.TransformPoint(new Vector3(0.03f, -0.29f + 0.006f * Mathf.Sin(holdAge * 2), 0.46f) - turn * logMiddle.at), t), Quaternion.Slerp(logTurn, eye.rotation * turn, t));
    }

    // --- roasting

    string roasting = "";

    void TakeStick((float kg, string kind) caught)
    {
        Cooking = rested ?? new CookingSim(caught.kg);
        rested = null;
        roasting = caught.kind;
        roast = RoastFor(roasts, caught.kind);
        stick = Instantiate(stickShape).transform;
        stickShown = -1;
        // The stick rolls in the fingers, so the hand has a place of its own.
        stickEnd = new GameObject("Stick end").transform;
        onStick = HandHold.Pinch(stickEnd, Vector3.zero, Vector3.forward, Vector3.up, Grips.Stick);
        stick.localScale = new Vector3(1, 1, Stretch);
        foreach (var c in stick.GetComponentsInChildren<Collider>()) c.enabled = false;
        fish = new GameObject("Fish on the stick", typeof(MeshFilter), typeof(MeshRenderer)).transform;
        fish.GetComponent<MeshFilter>().sharedMesh = roast.shape;
        bend = new FishBend(); // its own copy to bend as it cooks
        fish.GetComponent<MeshRenderer>().sharedMaterial = roast.skin;
        bones = new GameObject("Bones", typeof(MeshFilter), typeof(MeshRenderer)).transform;
        bones.SetParent(fish, false);
        bones.GetComponent<MeshFilter>().sharedMesh = roast.bones;
        bones.GetComponent<MeshRenderer>().sharedMaterial = roast.skin;
        bones.gameObject.SetActive(false);
        Bounce.On(stick, true); Bounce.On(fish, true); // under the bare sky of dusk the trout was lilac beside a warm hand
        hand = eye.rotation * Quaternion.Euler(50, 0, 0);
        // Start with the fish over the fire when it is looked at.
        float near = Vector3.Distance(eye.position, fire.transform.position + Vector3.up * (fire.Top + 0.35f));
        (spin, spinSpeed, reach, meal, holdAge) = (Cooking.Right.Cooked > Cooking.Left.Cooked ? 270 : 90, 0, Mathf.Clamp(near, 0.8f, 1.7f), -1, 0); // the side that needs it more goes down
        brought = cool = lift = 0;
    }

    /// Whether something saved as standing there can be come to again: a save is a file anyone can edit, and the land may have changed since.
    public bool Within(Vector3 at) => new Boat.Berth { at = at }.Sound && at.y < 3000 && at.y > ground.SampleHeight(at) + ground.transform.position.y - 0.3f;

    /// The look on the stick or the stone of a kind; the first stands for any kind without one of its own.
    public static OnStick RoastFor(OnStick[] roasts, string kind) => roasts.FirstOrDefault(r => r.kind == kind) is { shape: { } } own ? own : roasts[0];

    /// The middle of the crooked stick at a distance from its thick end, in the model's space. Tools/make_stick.py draws it so.
    public static Vector3 StickAt(float from)
    {
        float t = from / StickLength;
        return new Vector3(-0.012f * Mathf.Sin(t * 5) * (1 - t), 0.01f * Mathf.Sin(t * 8 + 1) * (1 - t), -from / Stretch);
    }

    void Roast(float dt, bool turn, float push, bool atFire)
    {
        holdAge += dt;
        swayed += dt;
        if (turn && !turning && meal < 0) { Turned?.Invoke(); if ((downLeft ? Cooking.Left : Cooking.Right).Cooked > 0.56f) Hint.First("turn by eye"); }
        turning = turn;
        spinSpeed += ((turn && meal < 0 ? 130 : 0) - spinSpeed) * (1 - Mathf.Exp(-7 * dt));
        spin += spinSpeed * dt;
        if (meal < 0) lift = Mathf.Clamp(lift + push * 0.02f, Lowest, Highest);
        if (push < 0 && lift <= Lowest + 0.01f) cool = 0; // all the way down: whether that is enough shows only after a while

        var box = roast.shape.bounds;
        float size = Mathf.Pow(Cooking.Kg, 1 / 3f) * roast.lengthAtKg / box.size.z;
        float length = box.size.z * size, along = StickLength - length * 0.5f - 0.05f;

        // The stick comes in from low on the right, so that a whole flank of the fish faces the player.
        // This is how one would hold it in the hand alone, and where the meal begins; over the coals it is held as Broadside has it, and cooks there.
        var toward = eye.forward;
        var upright = eye.position - leaned; // the stick is held from where one sits: leaning in to watch moves neither the fish nor its heat
        var overCoals = fire.transform.position + Vector3.up * (fire.Top + 0.12f) - upright;
        float least = overCoals.y / Mathf.Max(overCoals.magnitude, 1e-3f);
        if (toward.y < least) toward = Vector3.ProjectOnPlane(toward, Vector3.up).normalized * Mathf.Sqrt(1 - least * least) + Vector3.up * least;
        var aim = upright + toward * reach;
        var grip = aim + eye.TransformDirection(new Vector3(0.72f, -0.28f, -0.62f)) * along;
        // Never through the logs or the ground.
        var off = aim - fire.transform.position;
        float clear = box.size.y * size * 0.5f + 0.03f, floor = new Vector2(off.x, off.z).magnitude < 0.55f ? fire.transform.position.y + fire.Top + clear : ground.SampleHeight(aim) + ground.transform.position.y + clear;
        if (stone && stone.Laid && new Vector2(off.x, off.z).magnitude < 0.8f) floor = Mathf.Max(floor, stone.laid.position.y + clear);
        aim.y = Mathf.Max(aim.y, floor);
        if (kettle && kettle.pot.Hung)
        {
            // Beside the hanging pot, not through it.
            var past = aim - kettle.pot.transform.position;
            float clearance = 0.13f + length * 0.5f;
            if (past.y is > -0.1f and < 0.3f && new Vector2(past.x, past.z).magnitude < clearance) aim += new Vector3(past.x, 0, past.z).normalized * (clearance - new Vector2(past.x, past.z).magnitude);
        }
        var eaten = Vector4.zero;
        float fist = along - FistFromEnd; // from the middle of the fish to the hand
        var eatenFar = Vector4.zero;
        if (meal >= 0)
        {
            // Some ten seconds, never holding one up (the button again, or walking off, ends it with nothing lost): held across the view some
            // 35 cm before the eyes, its broad side to them; three bites off the flank towards the eye (the back behind the head, the back
            // towards the tail, the belly), turned over, two off the other; the spine comes out, head and tail stay on the stick; a look at what
            // is left, the bones go into the fire, the stick is laid down.
            meal += dt;
            Hint.Hold();
            if ((transform.position - mealFrom).sqrMagnitude > 0.16f) meal = Mathf.Max(meal, MealSeconds);
            float t = meal - 0.6f, firstEnd = 3 * BiteSeconds, secondFrom = firstEnd + TurnSeconds;
            float low = Mathf.SmoothStep(0, 1, meal / 0.6f);
            float bite = t < firstEnd ? Mathf.Max(t, 0) / BiteSeconds : t < secondFrom ? 3 - 1e-3f : Mathf.Min(3 + (t - secondFrom) / BiteSeconds, 5 - 1e-3f);
            float up = t >= 0 && (t < firstEnd || t >= secondFrom) && t < firstEnd + TurnSeconds + 2 * BiteSeconds ? Mathf.Pow(Mathf.Sin(bite % 1 * Mathf.PI), 2) : 0;
            fist = Mathf.Lerp(fist, length * 0.5f + 0.13f, low); // the hand slides up the stick close to the fish: within reach of the mouth, and seen
            grip = Vector3.Lerp(grip, eye.TransformPoint(Vector3.Lerp(new Vector3(0.62f, -0.3f, 0.3f), new Vector3(0.58f, -0.26f, 0.25f), up)), low);
            aim = Vector3.Lerp(aim, eye.TransformPoint(Vector3.Lerp(new Vector3(-0.02f, -0.06f, 0.36f), new Vector3(0.0f, -0.05f, 0.27f), up)), low); // the whole fish in the picture: lower its head and belly were cut off
            Nod(up);
            for (int i = 0; i < 5; i++) if (bite > i + 0.42f && bitten == i) { bitten++; Bit?.Invoke(Cooking.Is); }
            for (int i = 0; i < 3; i++) eaten[i] = Mathf.Clamp01((bite - i - 0.42f) / 0.12f);
            eatenFar.x = eatenFar.y = Mathf.Clamp01((bite - 3 - 0.42f) / 0.12f);
            eatenFar.z = Mathf.Clamp01((bite - 4 - 0.42f) / 0.12f);
            // Its broad side to the eye: the turn about the stick that faces the flank to it, the other flank after it is turned over.
            var along_ = (aim - grip).normalized;
            var toEye = Quaternion.Inverse(Quaternion.LookRotation(along_)) * Vector3.ProjectOnPlane(eye.position - aim, along_);
            float facing = Mathf.Atan2(-toEye.y, -toEye.x) * Mathf.Rad2Deg + (t >= firstEnd + TurnSeconds * 0.5f ? 180 : 0);
            spin = Mathf.MoveTowardsAngle(spin, facing, (t >= firstEnd && t < secondFrom ? 260 : 400) * dt);
            // What is bitten next lies before the mouth; the head points back along the stick.
            float next = Mathf.Lerp(Mathf.Lerp(0.12f, -0.2f, Mathf.SmoothStep(0, 1, (bite % 3 - 0.8f) / 0.4f)), 0, Mathf.SmoothStep(0, 1, (bite % 3 - 1.8f) / 0.4f));
            var slide = (aim - grip).normalized * (next * length * low);
            // A look at what is left; then the bones go off the stick into the fire, and the stick is laid down.
            float shown = Mathf.SmoothStep(0, 1, (meal - BitesEnd) / 0.4f), gone = Mathf.SmoothStep(0, 1, (meal - BitesEnd - 1.6f) / 0.6f);
            var show = eye.TransformDirection(new Vector3(0, 0.05f, 0.03f)) * shown + Vector3.down * (0.6f * gone);
            aim += slide + show;
            grip += slide + show;
        }
        hand = Quaternion.Slerp(hand, Quaternion.LookRotation(aim - grip), 1 - Mathf.Exp(-9 * dt));
        // The stick turns towards the shoulder until the fist can close round it, and comes nearer if even that is not enough.
        var shoulder = Hands.Shoulder(eye, 1);
        var back = shoulder - aim;
        float most = Hands.Grasp, off_ = back.magnitude;
        if (off_ > fist + most) (aim, off_) = (shoulder - back * ((fist + most) / off_), fist + most);
        float wide = Mathf.Acos(Mathf.Clamp((off_ * off_ + fist * fist - most * most) / (2 * off_ * fist), -1, 1));
        hand = Quaternion.FromToRotation(hand * Vector3.back, Vector3.RotateTowards(back.normalized, hand * Vector3.back, wide, 0)) * hand;
        var at = aim - hand * Vector3.forward * fist;
        // Rolled about the line from the fist to the fish; the model points along -z.
        var roll = hand * Quaternion.Euler(0, 0, spin) * Quaternion.Euler(0, 180, 0);

        bool cooking = meal < 0;
        // Drawn broadside: across the view before the fire, over the near coals, lying on its side as it is turned, its upper flank to the eye.
        // It eases back to the stick's own pose as the meal begins.
        float keep = meal < 0 ? 1 : 1 - Mathf.SmoothStep(0, 1, meal / 0.6f);
        // Turned away from the fire, as the game says when it is done, the player keeps the fish in view: it comes along, held low before the body.
        if (cooking) brought = Mathf.MoveTowards(brought, !atFire && holdAge > 1.2f && new Vector2(off.x, off.z).magnitude > 0.6f ? 1 : 0, dt / 0.6f);
        var (drawnMid, drawnRoll, drawnAt, drawnHand, drawnFist, bed) = Broadside(spin + 90, fist, length * 0.5f + 0.2f);
        // The heat is that of the place where it is seen, over the raked coals, and of the flank seen to face them.
        float half = box.extents.x * size;
        Vector3 from = (drawnMid - bed) * Raked, left = Quaternion.AngleAxis(spin + 90, Vector3.forward) * Vector3.down;
        downLeft = left.y < 0; // the flank that faces the coals
        cool = cooking && Cooking.Cool(downLeft) ? cool + dt : 0;
        Cooking.Tick(dt, cooking ? fire.Sim.HeatAt(from + left * half, left) : 0, cooking ? fire.Sim.HeatAt(from - left * half, -left) : 0);
        if (cooking && holdAge < 1.2f) walker.Toward(Vector3.Lerp(drawnMid, drawnAt, 0.35f) - eye.position, 1 - Mathf.Exp(-4 * dt)); // the eyes go to the fish as it is held to the fire, and the hand stays in view
        float useFist = Mathf.Lerp(fist, drawnFist, keep);
        aim = Vector3.Lerp(aim, drawnMid, keep);
        at = Vector3.Lerp(at, drawnAt, keep);
        hand = Quaternion.Slerp(hand, drawnHand, keep);
        roll = Quaternion.Slerp(roll, drawnRoll, keep);
        // A stick held out is never dead still: breath lifts the fist a little, and the far end wanders with the arm. The heat above does not know of it.
        float tires = keep * Mathf.Clamp01(holdAge - 1);
        var sway = Quaternion.Euler(new Vector3(Mathf.PerlinNoise(0.7f * swayed, 5) - 0.5f, Mathf.PerlinNoise(0.5f * swayed, 9) - 0.5f, 0) * (3 * tires));
        at += Vector3.up * (0.004f * tires * Mathf.Sin(1.7f * swayed));
        (aim, hand, roll) = (at + sway * (aim - at), sway * hand, sway * roll);
        // The wrist lies on the shoulder's side of the stick, and turns it stroke by stroke: over with it, then back with the fingers a little open.
        stroke = spinSpeed > 8 ? (stroke + spinSpeed * dt / Stroke) % 1 : Mathf.MoveTowards(stroke, stroke < 0.35f ? 0.35f : 0.85f, dt);
        float goes = stroke < 0.7f ? Mathf.SmoothStep(-22, 22, stroke / 0.7f) : Mathf.SmoothStep(22, -22, (stroke - 0.7f) / 0.3f), loose = Mathf.Sin(Mathf.PI * Mathf.Clamp01((stroke - 0.7f) / 0.3f)) * Mathf.Clamp01(spinSpeed / 60);
        for (int f = 1; f < 5; f++) onStick.Pose(1).Bend[f, 0] = Grips.Stick.Bend[f, 0] - 9 * loose;
        stickEnd.SetPositionAndRotation(at, Quaternion.LookRotation(hand * Vector3.forward, shoulder - at) * Quaternion.Euler(0, 0, goes));
        Held[1] = onStick;
        Vector3 inFist = Vector3.Scale(StickAt(along - useFist), stick.localScale), inFish = Vector3.Scale(StickAt(along), stick.localScale);
        stick.rotation = roll * Quaternion.FromToRotation(inFish - inFist, Vector3.back);
        stick.position = at - stick.rotation * inFist;
        fish.localScale = Vector3.one * size;
        fish.rotation = roll;
        fish.position = aim - fish.rotation * box.center * size;
        if (meal >= 0)
        {
            // The bones (head, spine, tail) slide off into the fire in an arc, and are gone in it.
            float toss = Mathf.SmoothStep(0, 1, (meal - BitesEnd - 0.9f) / 0.6f);
            if (toss > 0) fish.position = Vector3.Lerp(fish.position, fire.transform.position + Vector3.up * (fire.Top * 0.5f), toss) + Vector3.up * (0.25f * Mathf.Sin(toss * Mathf.PI));
            if (fish.gameObject.activeSelf != toss < 1) fish.gameObject.SetActive(toss < 1);
        }
        var middle = aim;

        if (meal >= 0 && eatSide == 0 && bitten > 0) eatSide = Vector3.Dot(fish.right, eye.position - fish.GetComponent<Renderer>().bounds.center) < 0 ? -1 : 1;
        float dim = (1 - Bounce.Held) * Mathf.Max(Bounce.AtHearth, Bounce.FireBeside) * Mathf.Max(brought, meal >= 0 ? 1 : 0);
        Paint(block, fish.GetComponent<MeshRenderer>(), Cooking, box, roast.spine, eaten, bones.GetComponent<MeshRenderer>(), dim, eatenFar, eatSide);
        // The peeled stick keeps what the fish and the hand keep of the fire (in the bite it blazed white beside them), and over the fire it has
        // browned and gone greasy: darker the more the fish has cooked.
        float wood = (1 - dim) * Mathf.Lerp(1, 0.62f, Mathf.Clamp01((Cooking.Left.Cooked + Cooking.Right.Cooked) * 0.6f));
        if (Mathf.Abs(wood - stickShown) > 0.02f)
        {
            stickShown = wood;
            stickBlock ??= new MaterialPropertyBlock();
            foreach (var r in stick.GetComponentsInChildren<Renderer>())
            {
                r.GetPropertyBlock(stickBlock);
                stickBlock.SetColor(StickColour, new Color(wood, wood * 0.9f, wood * 0.75f, 1));
                r.SetPropertyBlock(stickBlock);
            }
        } // only the fire's share: by day the sun's turned down made it nearly black beside the done one
        // As it cooks the skin below shrinks: the tail, which points at the fire, lifts and curls to the cook's side, near burnt further (FishBend).
        {
            var fishR = fish.GetComponent<MeshRenderer>();
            float shrunk = FishBend.Shrunk(Cooking), burning = FishBend.Burning(downLeft ? Cooking.Left : Cooking.Right);
            bend.Apply(fishR, roast.shape, block, 0, 0.025f * shrunk + 0.015f * burning, Vector3.ProjectOnPlane(eye.position - fishR.bounds.center, Vector3.up).normalized * 2.6f, 0.01f * shrunk, 0.09f * burning); // the cook looks down on it: a lift is not seen, the tail turning aside is
        }
        Shader.SetGlobalVector(HeldId, cooking ? new Vector4(middle.x, middle.y, middle.z, length * 0.75f) : Vector4.zero); // the flames part round it (Flame.shader)
        heldShown = true;
        // A soft outline round it while it roasts, golden when the side down is done (and when it all is): the eye knows when without reading.
        if (cooking)
        {
            var downSide = downLeft ? Cooking.Left : Cooking.Right;
            bool ready = Cooking.Is == Doneness.Right || downSide.Is == Doneness.Right && downSide.Brown <= 1.25f;
            Glow.Show(fish.GetComponent<MeshRenderer>(), ready ? new Color(Glow.Bright.r, Glow.Bright.g, Glow.Bright.b, Day.IsNight ? 0.5f : 0.25f) : new Color(Glow.Warm.r, Glow.Warm.g, Glow.Warm.b, Day.IsNight ? 0.25f : 0.1f), 0.3f); // by day the eye needs it less // faint: the fins are too thin for the half-sized outline picture and break it into dots
        }
        // The flames round it light its near side too: the cook sees what he is roasting, by night as by day.
        if (cooking && atFire && brought < 0.5f) { fire.Show(middle, eye.position, false, 2600, 0.02f, true); /* at 0.07 its 800 lux from above made raw silver porcelain at dusk */ fire.Grill(); } // only over the fire: turned away with it, the light that stands for the flames' went along and lit it white by night

        // Fat runs and drips as the flesh sets, so the spits on the coals come quicker towards the turn too.
        fire.Rake(cooking ? bed : null, Cooking.Sizzle(downLeft), dt);
        // Steam and smoke rise from it and lean away from the cook.
        if (!wisps) { FishBend.Wisps(steam); wisps = true; }
        var rate = steam.emission;
        // The steam thickens as the side below comes to the turn, and a dark thread of smoke rises when it is about to burn: by night that is what one
        // sees from the seat (HotStone's plume does the same on the stone).
        var below = downLeft ? Cooking.Left : Cooking.Right;
        float turnSteam = below.Near, burnSmoke = below.Burning;
        FishBend.Along(steam, middle + Vector3.up * half, fish.rotation, length, eye.position, box.extents.y * size, burnSmoke); // off its upper side, the whole length of it
        rate.rateOverTime = cooking ? Cooking.Steam * 16 + Cooking.Smoke * 24 + turnSteam * 8 + burnSmoke * 14 : 0; // fewer threads
        var look = steam.main;
        float grey = Mathf.Lerp(0.9f, 0.62f, Mathf.Max(Cooking.Smoke, burnSmoke)); // a pale blue-grey: dark it was lost against the ash and the stones
        look.startColor = new Color(grey, grey, grey, Mathf.Clamp01((0.3f * Cooking.Steam + 0.25f * turnSteam) * (Day.IsNight ? 1.6f : 0.45f) + 0.4f * Cooking.Smoke + 0.7f * burnSmoke)); // by day the steam is all but unseen: dense it hung by the fish as white balls
        Hiss(cooking ? Cooking.Sizzle(downLeft) : 0);
        Charring = cooking ? burnSmoke : 0;

        if (meal >= MealSeconds) Finish();
    }

    /// Where the fish on the stick is drawn while it roasts: over coals raked to the near edge inside the ring (Campfire.Rake), low over them,
    /// the flames behind it. The right fist closes round the stick where the arm reaches, and of those places the one that turns the stick most
    /// across the view, so that as much of the flank is seen as a held stick allows. It lies on its side as the stick turns it: `turn` is how many
    /// degrees the left flank stands away from the coals, and the flank towards them faces away and down, so that a turn brings the browned side up.
    /// Returns the fish's middle, its turn, the fist, the hand's turn, how far the fist is from the middle, and the middle of the raked coals.
    (Vector3 middle, Quaternion roll, Vector3 fist, Quaternion hand, float along, Vector3 bed) Broadside(float turn, float fist, float close)
    {
        var ahead = Vector3.ProjectOnPlane(fire.Coals - eye.position, Vector3.up);
        float toFire = ahead.magnitude;
        ahead = toFire > 1e-3f ? ahead / toFire : Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized;
        var right = Vector3.Cross(Vector3.up, ahead);
        var bed = fire.Coals - ahead * Mathf.Min(RakedFromMiddle, toFire * 0.5f);
        var mid = bed + Vector3.up * (0.16f + lift);
        // The fist: on the arm's reach round the shoulder, to the right, forward and down; the stick from it through the fish.
        var shoulder = Hands.Shoulder(eye, 1);
        float most = Hands.Grasp - 0.03f, flattest = 9;
        // From too far off it hangs short of the coals, as far as arm and stick go.
        var held = shoulder + Vector3.ClampMagnitude(mid - shoulder, most + fist);
        beyond = (mid - held).sqrMagnitude > 0.05f * 0.05f;
        mid = held;
        var sight = (mid - eye.position).normalized;
        var at = shoulder + (mid - shoulder).normalized * most;
        for (int i = 0; i < 64; i++)
        {
            float a = (i % 8) / 7f, b = (i / 8) / 7f;
            var f = shoulder + (ahead * Mathf.Lerp(0.05f, 1, a) + right * Mathf.Lerp(0, 0.9f, 1 - a) + Vector3.down * Mathf.Lerp(0.15f, 1, b)).normalized * most;
            var d = mid - f;
            float len = d.magnitude, across = Mathf.Abs(Vector3.Dot(d / Mathf.Max(len, 1e-4f), sight));
            if (len > fist || len < 0.3f || f.y < mid.y - 0.05f) continue; // the fish is on the stick no further than that from the hand, and the hand above it
            across += 0.02f * Mathf.Max(0, Vector3.Angle(f - eye.position, sight) - 34); // and in the view of one who looks at the fish
            if (across < flattest) (flattest, at) = (across, f);
        }
        if (brought > 0)
        {
            // At once it follows the eyes at the edge of the view, wherever they turn, and from there it comes before the body.
            float o = Mathf.SmoothStep(0, 1, brought), follows = Mathf.Clamp01(brought * 4);
            Vector3 seen = eye.InverseTransformPoint(mid), stickTo = eye.InverseTransformDirection((at - mid).normalized), low = new(-0.06f, -0.2f, 0.55f);
            float deep = Mathf.Clamp(seen.z, 0.5f, 0.8f);
            var edge = new Vector3(Mathf.Clamp(seen.x / deep, -0.35f, 0.35f), Mathf.Clamp(seen.y / deep, -0.3f, 0.3f), 1) * deep;
            float far = Mathf.Lerp(Vector3.Distance(mid, at), close, follows);
            mid = Vector3.Lerp(mid, eye.TransformPoint(Vector3.Lerp(edge, low, o)), follows);
            at = mid + eye.TransformDirection(Vector3.Slerp(stickTo, new Vector3(1, -0.12f, -0.1f).normalized, follows)) * far;
            at = shoulder + Vector3.ClampMagnitude(at - shoulder, most);
            sight = (mid - eye.position).normalized;
        }
        var tip = (mid - at).normalized;
        // The flank towards the coals faces away from the eye and down, so the other is seen whole.
        var away = Vector3.ProjectOnPlane(sight + Vector3.down * 0.3f, tip).normalized;
        var leftDir = Quaternion.AngleAxis(turn, tip) * away;
        var roll = Quaternion.LookRotation(-tip, Vector3.Cross(-tip, -leftDir));
        return (mid, roll, at, Quaternion.LookRotation(tip, Vector3.up), Vector3.Distance(mid, at), bed);
    }

    /// How far from the middle of the fire the coals are raked for roasting: to the near edge, inside the ring (whose stones stand at 0.5 m).
    public const float RakedFromMiddle = 0.33f;
    /// The raked bed is about a third as wide as the heap FireSim.HeatAt knows, so its heat falls off over as much shorter a way. At the height the fish begins with it cooks as 0.45 m over the heap (CookingTests).
    const float Raked = 2.8f;
    const float Lowest = -0.05f, Highest = 0.12f; // from 0.14 on the tail leaves the top of the view

    /// Shows how far a fish is and what was bitten off. `box` is the whole mesh; the bones appear with the first bite.
    public static void Paint(MaterialPropertyBlock block, Renderer fish, CookingSim sim, Bounds box, Vector3 spine, Vector4 eaten, Renderer bones, float dim = 0, Vector4 eatenFar = default, float side = 0)
    {
        if (fish.lightProbeUsage == UnityEngine.Rendering.LightProbeUsage.CustomProvided) fish.GetPropertyBlock(block); else block.Clear(); // the light Bounce gave it stays: without it it is black
        block.SetFloat(DimId, dim); // held before the eye it keeps what the hand keeps of the fire (Bounce.Held): by night, eaten, it was a white board beside a hand that was not
        block.SetVector("_Left", new Vector4(sim.Left.Wet, sim.Left.Cooked, sim.Left.Brown));
        block.SetVector("_Right", new Vector4(sim.Right.Wet, sim.Right.Cooked, sim.Right.Brown));
        block.SetVector("_Low", (Vector4)box.min + new Vector4(0, 0, 0, 1 / box.size.z));
        block.SetVector("_High", box.max);
        // w: which flank faces the eye, the one that is bitten (Heat.hlsl Flesh). shortcut: follows the eye while it is eaten; fix it at the first bite if a turned fish shows its bite jump to the other side.
        var eye = Camera.main;
        block.SetVector("_Spine", new Vector4(spine.x, spine.y, spine.z, side != 0 ? side : eye && Vector3.Dot(fish.transform.right, eye.transform.position - fish.bounds.center) < 0 ? -1 : 1)); // side: fixed at the first bite (the meal turns it over)
        block.SetVector("_Eaten", eaten);
        block.SetVector(EatenFarId, eatenFar);
        fish.SetPropertyBlock(block);
        if (eaten.x <= 0 || !bones) return;
        bones.gameObject.SetActive(true);
        eaten.w = 1;
        block.SetVector("_Eaten", eaten);
        bones.SetPropertyBlock(block);
    }

    /// The head comes a little towards what is eaten. Walker sets the view anew every frame, so nothing of it stays.
    public void Nod(float how) => eye.localRotation *= Quaternion.Euler(2.2f * how * Settings.HeadMovement, 0, 0);

    void Finish()
    {
        var (l, r, done) = (Cooking.Left.Is, Cooking.Right.Is, Cooking.Is);
        bool muddy = done == Doneness.Right && Flavour.StillMuddy(roasting, Cooking.Left.Cooked, Cooking.Right.Cooked, false);
        if (done == Doneness.Right && !muddy) Flavour.Ate(roasting);
        Say(muddy ? "익긴 했는데 흙내가 난다. 불에서 더 오래 돌릴 걸 그랬다"
            : done == Doneness.Right && Flavour.For(roasting).line is { } line ? line + ". 몸이 따뜻해진다"
            : done == Doneness.Right ? "껍질은 바삭하고 속살은 촉촉하다. 몸이 따뜻해진다"
            : l != r && done == Doneness.Burnt ? "한쪽이 새까맣게 탔다. 입안이 쓰다"
            : done == Doneness.Burnt ? "겉이 온통 탔다. 숯을 씹는 것 같다"
            : l != r ? "한쪽은 잘 익었는데 다른 쪽은 아직 물컹하다" : "거의 날것이다. 비리고 차갑다");
        Warmth.Add(done == Doneness.Raw ? 0.1f : 0.45f + 0.15f * Flavour.For(roasting).oily); // oily fish keep one warm longer
        Lower();
        Ate?.Invoke(done);
    }

    /// The fire is out: with the stick in the hand no wood could be fetched, so the fish goes back into the bag, to be the next one, as far done as it is.
    void PutUp()
    {
        rested = Cooking;
        var rest = bag.ToArray();
        bag.Clear();
        bag.Enqueue((Cooking.Kg, roasting));
        foreach (var f in rest) bag.Enqueue(f);
        Lower();
    }

    /// A thin thread off something small and hot beside the fire (Melting), `much` 0 to 1; not while something roasts on the stick.
    public void Wisp(Vector3 at, float much)
    {
        if (Cooking != null) return;
        if (!wisps) { FishBend.Wisps(steam); wisps = true; }
        FishBend.Along(steam, at, Quaternion.identity, 0.03f);
        var rate = steam.emission;
        rate.rateOverTime = 6 * much;
        var look = steam.main;
        look.startColor = new Color(0.85f, 0.85f, 0.85f, much * (Day.IsNight ? 0.3f : 0.16f));
    }

    void Lower()
    {
        var rate = steam.emission;
        rate.rateOverTime = 0;
        Discard(stick.gameObject);
        Discard(stickEnd.gameObject);
        Discard(fish.gameObject);
        Cooking = null;
        meal = -1;
        Hiss(Charring = 0);
    }

    void Hiss(float level)
    {
        if (Mathf.Abs(level - sizzle) > 0.01f || level == 0 && sizzle > 0) Sizzle?.Invoke(sizzle = level);
    }

    // --- sitting

    void SitDown(CampSpot spot)
    {
        if (seat) return;
        seat = spot;
        sitting = true;
        stoodAt = transform.position;
        var top = spot.transform.TransformPoint(spot.top);
        satAt = new Vector3(top.x, ground.SampleHeight(top) + ground.transform.position.y, top.z);
        seatedEye = Vector3.up * (top.y + Sitting - satAt.y);
        walker.Seated = true;
        body.enabled = false;
        // Turn towards the fire while going down.
        var look = (spot.facing ? spot.facing : fire.transform).position + Vector3.up * 0.35f - (satAt + seatedEye);
        turnTo = Mathf.DeltaAngle(transform.eulerAngles.y, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg);
        pitchTo = Mathf.DeltaAngle(eye.localEulerAngles.x, -Mathf.Atan2(look.y, new Vector2(look.x, look.z).magnitude) * Mathf.Rad2Deg);
        Sat?.Invoke(true);
    }

    void Settle(float dt, bool leave)
    {
        leaned = Vector3.zero;
        var knee = Crouch(dt, !seat && !leave);
        if (!seat)
        {
            knee += stoop * Mathf.SmoothStep(0, 1, bow);
            if (knee != Vector3.zero || crouched) eye.localPosition = Vector3.up * Standing + knee;
            crouched = knee != Vector3.zero;
            leaned = transform.TransformVector(knee);
            return;
        }
        if ((leave || angler && angler.Sim?.Fish == FishState.Hooked) && sit == 1) sitting = false; // nobody plays a fish sitting down
        if (!sitting && sit == 1) Sat?.Invoke(false);
        float before = Mathf.SmoothStep(0, 1, sit);
        sit = Mathf.MoveTowards(sit, sitting ? 1 : 0, dt / SitSeconds);
        float now = Mathf.SmoothStep(0, 1, sit);
        // Only the change is added, so the mouse stays free throughout.
        if (sitting)
        {
            transform.Rotate(0, turnTo * (now - before), 0);
            walker.Pitch += pitchTo * (now - before);
        }
        // Over the seat first, then down; the reverse on getting up.
        transform.position = Vector3.Lerp(stoodAt, satAt, Mathf.SmoothStep(0, 1, sit * 1.35f));
        eye.localPosition = Vector3.Lerp(Vector3.up * Standing, seatedEye, Mathf.SmoothStep(0, 1, (sit - 0.2f) / 0.8f)) + knee;
        // Roasting, one leans forward over the knees towards the fire, to hold the fish over the coals and watch it.
        lean = Mathf.MoveTowards(lean, sitting && Cooking != null && meal < 0 ? 1 : 0, dt / 0.8f);
        if (lean > 0)
        {
            var inward = transform.InverseTransformDirection(Vector3.ProjectOnPlane(fire.transform.position - transform.position, Vector3.up).normalized);
            var bent = (inward * 0.42f + Vector3.down * 0.3f) * Mathf.SmoothStep(0, 1, lean);
            eye.localPosition += bent;
            leaned = transform.TransformVector(bent);
        }
        if (sit > 0) return;
        seat = null;
        body.enabled = true;
        walker.Seated = false;
    }

    float crouch;
    bool crouched;
    /// Roasting on one's feet one goes down on a knee before the fire, until one walks: from full height the fish was small and the hand below the view. From 2.3 m the stick still reaches the coals so.
    Vector3 Crouch(float dt, bool may)
    {
        var inward = Vector3.ProjectOnPlane(fire.transform.position - transform.position, Vector3.up);
        crouch = Mathf.MoveTowards(crouch, may && Cooking != null && meal < 0 && inward.magnitude < 2.3f ? 1 : 0, dt / 0.7f);
        if (crouch == 0) return Vector3.zero;
        return (transform.InverseTransformDirection(inward.normalized) * Mathf.Clamp(inward.magnitude - 0.95f, 0, 0.4f) + Vector3.down * 0.62f) * Mathf.SmoothStep(0, 1, crouch);
    }

    static void Discard(GameObject what)
    {
        if (Application.isPlaying) Destroy(what); else DestroyImmediate(what);
    }

    void Say(string text) => Hint.Say(text);
    bool downLeft;
    static readonly int HeldId = Shader.PropertyToID("_Held");
    bool heldShown;
}
