using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

/// The pole by the fire: small fish are tied to it by the tail, a day in wind and smoke dries them, and dried they go into the pouch, to be eaten anywhere without a fire.
/// A second one on the player is the smoker (`smoke`, Gear.Thing.Smoker): up to three tied the same way to the crossbar inside a tipi of green poles, the cloth round it, over embers
/// and green alder: gold-brown in an evening (Smoke), and dark if forgotten, never lost.
public class Drying : Chore
{
    public bool smoke;
    public Transform rack;
    /// The cord round the tails.
    public Material cord;
    /// For each of Species.Models the second and third model of the fish without bones, one long (RackBuilder).
    public Mesh[] near, far;
    /// Three pictures for each: skin, fins, relief.
    public Texture2D[] dried;

    [Serializable] public struct Hung { public float kg; public string kind; public double from; public int slot; public bool back, salted, smoked; public float Hours => salted ? DryFish.Salted : DryFish.Hours; }

    /// The pole's middle over the ground and half its thickness (make_fishrack.py), and how far apart the fish hang.
    public const float Bar = 1.36f, Thick = 0.015f, Apart = 0.36f;
    /// The second pole, tied lower between the stakes (Gear.Thing.Rack), for as many again.
    public const float Low = 0.84f; // under the longest fish on the first
    int Slots => smoke ? 3 : Gear.Hangs;
    /// The smoker's fire: when the embers and green alder were laid under it, NaN while none is.
    double lit = double.NaN;
    ParticleSystem fume;
    Light smokerGlow;
    Material coals; // the smoker's
    float leaned = -9;
    static readonly AnimationCurve Leaning = new(new Keyframe(0, 0), new Keyframe(0.35f, 0.5f), new Keyframe(1, 1));
    GameObject built; // the smoker itself, shown once it is made
    const int Round = 18, Loops = 5;
    /// Turns after which the cord goes round the tail, and round the pole; how far under the pole's middle the tail is tied.
    const float Tail = 0.5f, Pole = 3, Below = Thick + 0.008f;
    const float Rises = 1.1f, Wound = Rises + 4.4f, Tied = Wound + 0.5f, Loose = 1.2f, Away = 2.1f;

    class Body
    {
        public Hung hung;
        public Transform all, grip; // turns about where it is tied; where the hand has it
        public readonly Mesh[] shapes = new Mesh[2];
        public readonly (Vector3[] at, Vector3[] normals, Vector2[] uv)[] made = new (Vector3[], Vector3[], Vector2[])[2];
        public Material[] skins, fresh;
        public LineRenderer line;
        public Fish of;
        public Color tint;
        public Texture[] dried;
        public float shown = -1, seed;
        public bool told;
        public float dry;
        public double looked = -9;
        public Vector3 at; // where it is tied, in the rack's space
        public Quaternion lies;
        public Vector2 stem; // half its thickness and half its height there, metres
        public Vector3 tie; // the stem as it is by now: half its thickness, its middle, half its height
        public double done;
    }

    readonly List<Body> bodies = new();
    List<string> eaten = new(); // the kinds of the dried ones in the pouch, the next to be eaten first
    Angler angler;
    Pouch pouch;
    CharacterController feet;
    Body doing;
    bool taking;
    float t = -1, steps;
    Vector3 stride, from;
    Transform fingers;
    HandHold onFish, onCord;

    public override bool Busy => t >= 0;
    public override string Down => "Tab으로";
    public IEnumerable<Hung> Hanging { get { foreach (var b in bodies) if (b != doing || taking) yield return b.hung; } }

    void Awake() => Find();
    void Find()
    {
        (angler, pouch, feet) = (GetComponent<Angler>(), GetComponent<Pouch>(), GetComponent<CharacterController>());
        if (!rack) return; // the smoker, added at run time: its rack comes after
        var box = smoke ? rack.GetComponentInParent<BoxCollider>() : rack.GetComponent<BoxCollider>();
        if (box && feet) Physics.IgnoreCollision(feet, box); // the room under the pole is there for the eye alone
    }
    public override void Begin(Camper owner) { base.Begin(owner); Find(); Gear.Changed += Build; Build(); }
    void OnDestroy() => Gear.Changed -= Build;

    GameObject second;
    void Build()
    {
        if (!this) { Gear.Changed -= Build; return; } // of a world left behind
        if (smoke) { if (built) built.SetActive(Gear.Level(Gear.Thing.Smoker) > 0); return; }
        bool there = Gear.Level(Gear.Thing.Rack) > 0;
        if (there && !second)
        {
            second = new GameObject("Second pole");
            second.transform.SetParent(rack, false);
            var bark = rack.GetComponentInChildren<MeshRenderer>().sharedMaterial;
            var way = new Vector3[17];
            for (int i = 0; i < way.Length; i++) { float x = Mathf.Lerp(-0.76f, 0.74f, i / 16f); way[i] = new Vector3(x, Low + 0.005f * Mathf.Sin(4 * x + 1), 0.004f * Mathf.Sin(6 * x)); }
            var pole = Tube.Along(way, u => Mathf.Lerp(0.0155f, 0.0125f, u) + 0.0008f * Mathf.Sin(40 * u), 10);
            var uv = new Vector2[pole.vertexCount];
            for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(i % 10 / 10f, i / 10 * 0.3f);
            (pole.uv, pole.name) = (uv, "Second pole");
            pole.RecalculateTangents();
            Angler.Part("Pole", pole, bark, second.transform);
            // Lashed to both stakes crosswise.
            foreach (float x in new[] { -0.61f, 0.6f })
            {
                var lash = new Vector3[85];
                for (int i = 0; i < lash.Length; i++) { float a = i * Mathf.PI / 7, u = i / 84f - 0.5f; lash[i] = new Vector3(x + 0.03f * u + 0.021f * Mathf.Cos(a), Low + 0.021f * Mathf.Cos(a) * (i < 42 ? 1 : -1), 0.031f * Mathf.Sin(a)); }
                Angler.Part("Lashing", Tube.Along(lash, _ => 0.0022f, 5), cord, second.transform);
            }
        }
        if (second) second.SetActive(there);
    }

    void Start()
    {
        // The fire first, so that the fish come back with the colour it has given them; again after them in case the order is another.
        if (smoke) Save.Part("smoker fire", () => double.IsNaN(lit) ? -1.0 : lit, v => { lit = v < 0 ? double.NaN : v; if (bodies.Count > 0) Restore(new List<Hung>(Hanging)); });
        Save.Part(smoke ? "smoking fish" : "drying fish", () => new List<Hung>(Hanging), Restore);
        Save.Part(smoke ? "smoked kinds" : "dried kinds", () => eaten, list => eaten = list ?? new());
    }

    /// For the bench and the checks: the smoker's fire laid at that hour, and the fish shaped and coloured by it.
    public void LayFire(double at) { lit = at; Restore(new List<Hung>(Hanging)); }

    public void Restore(List<Hung> list)
    {
        End();
        foreach (var b in bodies) Drop(b);
        bodies.Clear();
        if (list != null) foreach (var h in list) if (h.slot is >= 0 and < 6 && // the gear may be read after them
                h.kg > 0 && !bodies.Exists(b => b.hung.slot == h.slot)) bodies.Add(Make(h));
    }

    /// Of which kind the next one to be eaten is, "" when nobody knows.
    public string Kind => eaten.Count > 0 ? eaten[0] : "";

    /// Of which kinds those in the pouch are.
    public IReadOnlyList<string> Kinds => eaten;
    /// One of a kind is given away.
    public void Give(string kind) => eaten.Remove(kind);

    /// The word on the one that is eaten now.
    public string Eat()
    {
        string kind = eaten.Count > 0 ? eaten[0] : "";
        if (eaten.Count > 0) eaten.RemoveAt(0);
        return smoke ? Flavour.Smoked(kind) : Flavour.Dried(kind);
    }

    int Free { get { for (int s = 0; s < Slots; s++) { int i = s / 3 * 3 + (s % 3 == 0 ? 1 : s % 3 == 1 ? 0 : 2); if (!bodies.Exists(b => b.hung.slot == i)) return i; } return -1; } } // the middle first
    Body Ready { get { foreach (var b in bodies) if (Save.Clock() >= b.done) return b; return null; } }

    public override string Offer(CampSpot spot)
    {
        if (Busy) return taking ? "" : t < Wound ? "꼬리를 끈으로 묶는 중" : "";
        if (!Is(spot, Spot) || camper.Seated) return "";
        if (smoke) return Smoking();
        if (Ready != null) return pouch.Full ? "말린 생선이 다 됐습니다. 주머니가 가득 차 걷을 수 없습니다" : "E  다 마른 생선 걷기";
        bool fish = camper.RawFish(DryFish.Most) != null;
        string hang = fish && Free >= 0 ? bodies.Count == 0 ? "E  물고기 걸어 말리기" : "   E  한 마리 더 걸기" : "";
        if (bodies.Count > 0) return (Wildlife.Raining ? "비가 그쳐야 마릅니다" : When(Next)) + hang;
        return hang != "" ? hang : camper.FishInBag > 0 ? "큰 물고기는 하루에 마르지 않습니다. 작은 물고기를 챙겨 오면 말릴 수 있습니다" : "작은 물고기를 챙겨 오면 여기에 걸어 말릴 수 있습니다";
    }

    CampSpot.Kind Spot => smoke ? CampSpot.Kind.Smoke : CampSpot.Kind.Dry;

    /// When it will be done, and how far it is: the dried by the weather, the smoked by its fire.
    double DoneOf(in Hung h) => h.smoked ? Smoke.From(h.from, lit) + Smoke.Hours : DryFish.Done(h.from, h.Hours);
    float AtOf(in Hung h, double now) => h.smoked ? 0.45f * Smoke.At(Smoke.From(h.from, lit), now) + 0.55f * Smoke.Past(Smoke.From(h.from, lit), now) : DryFish.At(h.from, now, h.Hours); // smoked fish shrink less: half way of the drying at done, the rest only if forgotten
    Color TintOf(in Hung h) { if (!h.smoked) return Color.white; double f = Smoke.From(h.from, lit), now = Save.Clock(); return Smoke.Tint(Smoke.At(f, now), Smoke.Past(f, now)); }

    /// The other one of the two on this player: the pole (false) or the smoker (true).
    public static Drying Of(GameObject player, bool smoked) => Array.Find(player.GetComponents<Drying>(), d => d.smoke == smoked);

    string Smoking()
    {
        double now = Save.Clock();
        if (Ready is { } done)
        {
            double f = Smoke.From(done.hung.from, lit);
            return pouch.Full ? "훈제 생선이 다 됐습니다. 주머니가 가득 차 걷을 수 없습니다" : "E  훈제 생선 걷기   " + Smoke.Words(1, Smoke.Past(f, now), true);
        }
        bool fish = camper.RawFish(DryFish.Most) != null, unlit = double.IsNaN(lit);
        if (fish && Free >= 0) return bodies.Count == 0 ? "E  물고기 걸어 훈제하기" : "E  한 마리 더 걸기" + (unlit ? "   E 길게  불씨와 생오리나무 깔기" : "");
        if (bodies.Count > 0 && unlit) return "E  불씨와 생오리나무 깔고 천 여미기";
        if (bodies.Count > 0) { var h = bodies[0].hung; double f = Smoke.From(h.from, lit); return Smoke.Words(Smoke.At(f, now), Smoke.Past(f, now), true); }
        return camper.FishInBag > 0 ? "큰 물고기는 훈연대에 들지 않습니다. 작은 물고기를 챙겨 오면 저녁나절에 훈제할 수 있습니다" : "작은 물고기를 챙겨 오면 여기에 걸어 저녁나절에 훈제할 수 있습니다";
    }

    /// Embers from the fire and green alder over them, the cloth drawn to: from now it smokes.
    void Light()
    {
        lit = Save.Clock();
        foreach (var b in bodies) b.done = DoneOf(b.hung);
        Hint.Say("불씨 위에 생오리나무를 얹고 천을 여몄다. 연기가 오른다. 너댓 시간이면 금빛을 지나 갈색으로 익는다");
    }

    double Next { get { double least = double.MaxValue; foreach (var b in bodies) least = Math.Min(least, b.done); return least; } }

    static string When(double done)
    {
        double now = Save.Clock();
        int days = (int)(done / 24) - (int)(now / 24);
        return done - now < 1 ? "거의 다 말랐습니다" : done - now is > 20 and < 26 ? "내일 이맘때면 다 마릅니다" : $"{(days > 1 ? "모레" : days > 0 ? "내일" : "오늘")} {Diary.PartOf(done)}이면 다 마릅니다";
    }

    /// The smoker with fish on it and no fire yet: E is held for the fire, let go for the next fish. -1 when not waiting.
    float holding = -1;
    CampSpot pressedOn;
    const float Long = 0.5f;

    public override void Use(CampSpot spot)
    {
        if (Busy || camper.Seated || !Is(spot, Spot)) return;
        if (smoke && holding < 0 && Ready == null && bodies.Count > 0 && double.IsNaN(lit)) { (holding, pressedOn) = (0, spot); return; }
        holding = -1;
        if (Ready is { } done)
        {
            if (pouch.Full) return;
            (doing, taking) = (done, true);
        }
        else if (Free is >= 0 and var slot && camper.RawFish(DryFish.Most) is { } fish)
        {
            // It leaves the bag only when it is tied: given up before, nothing has happened.
            doing = Make(new Hung { kg = fish.kg, kind = fish.kind, from = Save.Clock(), slot = slot, back = rack.InverseTransformPoint(transform.position).z < 0, smoked = smoke });
            doing.line.positionCount = 0;
            bodies.Add(doing);
            taking = false;
        }
        else if (smoke && bodies.Count > 0 && double.IsNaN(lit)) { Light(); return; }
        else return;
        float side = rack.InverseTransformPoint(transform.position).z < 0 ? -1 : 1;
        stride = rack.TransformPoint(doing.at.x + 0.1f * side, 0, 0.64f * side) - transform.position;
        stride.y = 0;
        (t, steps) = (0, 0.5f + 0.5f * stride.magnitude);
        if (!fingers) { fingers = new GameObject("End of the cord").transform; onCord = HandHold.Pinch(fingers, Vector3.zero, HandHold.Ahead(-1), HandHold.ThumbSide(-1)); }
        // A fist round it below the cord, the thumb up, the back of the hand to the eye.
        onFish = new HandHold(doing.grip, Vector3.zero, Vector3.back, doing.grip.InverseTransformDirection(rack.forward * side), Mathf.Clamp((doing.stem.x + doing.stem.y) / 2 * 1.3f, 0.012f, 0.03f)) { Closed = taking ? 0 : 1 };
        from = eye.TransformPoint(0.16f, -0.75f, 0.3f);
        if (!taking) doing.all.position = from;
    }

    public override void Tick(float dt, Press press)
    {
        Air();
        if (holding >= 0)
        {
            bool fish = camper.RawFish(DryFish.Most) != null && Free >= 0;
            if (Controls.Held(UnityEngine.InputSystem.Key.E) && fish) { holding += dt; if (holding >= Long) { holding = -1; Light(); } }
            else if (fish) { holding = 0.01f; Use(pressedOn); } // let go soon: the next fish (Use clears the wait); 0.01 only to pass the first test
            else { holding = -1; Light(); } // nothing left to hang: a press is enough
        }
        if (t < 0) return;
        float before = t;
        t += dt;
        if (press.pouch || !doing.all) { End(); return; }
        if (before < steps) feet.Move(stride * (Mathf.Min(dt, steps - before) / steps));
        var knot = rack.TransformPoint(doing.at);
        // Both elbows out to their sides, else the sleeves lie across the work.
        var (right, away) = (eye.right, Vector3.Cross(eye.right, Vector3.up));
        (onFish.Elbow, onCord.Elbow) = (right * 0.6f - away * 0.5f + Vector3.down * 0.6f, -right * 0.7f - away * 0.5f + Vector3.down * 0.5f);
        walker.Toward(knot + Vector3.up * 0.06f - eye.position, 1 - Mathf.Exp(-4 * dt));
        if (taking) Take(knot); else Hang(knot);
    }

    void Hang(Vector3 knot)
    {
        float up = Ease(0, Rises, t);
        doing.all.position = Vector3.Lerp(from, knot, up) + Vector3.up * (0.05f * Mathf.Sin(Mathf.PI * up));
        onFish.Closed = 1 - Ease(Wound + 0.1f, Tied, t);
        camper.Held[1] = onFish;
        // The other hand leads the cord round tail and pole, draws it tight and lets go.
        float round = Mathf.Lerp(0, Loops, Mathf.InverseLerp(Rises, Wound, t)), tight = Ease(Wound - 0.1f, Wound + 0.2f, t);
        doing.line.positionCount = (int)(round * Round) + (t >= Rises ? 1 : 0);
        Lash(doing); // points added are empty until set
        var end = doing.all.TransformPoint(Turn(doing, round, 0.03f + 0.03f * tight));
        fingers.SetPositionAndRotation(Vector3.Lerp(eye.TransformPoint(-0.2f, -0.5f, 0.3f), end, Ease(Rises - 0.5f, Rises, t)), eye.rotation);
        onCord.Closed = Ease(Rises - 0.6f, Rises, t) * (1 - Ease(Wound + 0.2f, Tied, t));
        if (t > Rises - 0.6f) camper.Held[0] = onCord;
        if (t < Tied) return;
        camper.RawFish(DryFish.Most, true);
        doing.hung.from = Save.Clock();
        bool salt = doing.hung.salted = !smoke && Trade.Spend(Ware.Salt);
        doing.done = DoneOf(doing.hung);
        doing = null;
        t = -1;
        if (smoke) { Hint.Say(double.IsNaN(lit) ? "걸었다. 더 걸려면 E, 불씨와 생오리나무를 깔려면 E를 길게 누르세요" : "연기 속에 걸었다. 저녁나절이면 금빛으로 익는다"); return; }
        Hint.Say(salt ? "소금을 문질러 걸었다. 반나절이면 다 마른다. 비가 오면 더 걸린다" : "바람과 연기에 말린다. 내일 이맘때면 다 마른다. 비가 오면 더 걸린다");
    }

    void Take(Vector3 knot)
    {
        onFish.Closed = Ease(0.1f, 0.5f, t);
        camper.Held[1] = onFish;
        float round = Mathf.Lerp(Loops, 0, Mathf.InverseLerp(0.5f, Loose, t));
        doing.line.positionCount = (int)(round * Round);
        fingers.SetPositionAndRotation(doing.all.TransformPoint(Turn(doing, round, 0.03f)), eye.rotation);
        onCord.Closed = Ease(0.1f, 0.5f, t) * (1 - Ease(Loose, Loose + 0.3f, t));
        if (t < Loose + 0.3f) camper.Held[0] = onCord;
        doing.all.position = Vector3.Lerp(knot, eye.TransformPoint(0.12f, -0.75f, 0.3f), Ease(Loose, Away, t));
        if (t < Away) return;
        pouch.Put(smoke ? Food.Smoked : Food.Dried);
        eaten.Add(doing.hung.kind ?? "");
        bodies.Remove(doing);
        Drop(doing);
        if (smoke && Save.Open) Diary.Saw("smoked " + (doing.hung.kind ?? ""), Save.Clock());
        doing = null;
        t = -1;
        if (smoke)
        {
            if (bodies.Count == 0) lit = double.NaN; // the embers are let go out
            Hint.Say("훈제 생선을 주머니에 넣었다. 오래 두어도 상하지 않고, 상인이 말린 것보다 값을 더 쳐 준다");
            return;
        }
        Hint.Say("말린 생선을 주머니에 넣었다. 밤 물가에서 기다리며 뜯어 먹으면 몸이 천천히 식는다");
    }

    void End()
    {
        if (t < 0) return;
        t = -1;
        if (!taking) { bodies.Remove(doing); Drop(doing); }
        else { (doing.all.position, doing.line.positionCount) = (rack.TransformPoint(doing.at), Loops * Round); Lash(doing); }
        doing = null;
    }

    /// Wind, drying, and the word that one is done, for whoever is near.
    void Air()
    {
        if (smoke)
        {
            bool on = !double.IsNaN(lit) && bodies.Count > 0;
            if (fume)
            {
                var rate = fume.emission; rate.enabled = on;
                if (on && Time.time > leaned + 1)
                {
                    leaned = Time.time;
                    var w = Shader.GetGlobalVector("_Wind"); // xy where it blows, z how hard (Wind.cs)
                    var drift = fume.velocityOverLifetime;
                    float blow = 0.12f * Mathf.Min(w.z, 3); // straight up out of the top, leaning only higher (it left at 45 degrees in the build)
                    (drift.x, drift.z) = (new ParticleSystem.MinMaxCurve(w.x * blow, Leaning), new ParticleSystem.MinMaxCurve(w.y * blow, Leaning));
                }
            }
            if (smokerGlow && smokerGlow.enabled != on) smokerGlow.enabled = on;
            if (coals) coals.SetVector("_Burn", new Vector4(1, on ? 0.35f : 0, 0.5f, 1)); // loose coals, choked under green wood: a dull red in the gaps (Heat.hlsl)
        }
        if (bodies.Count == 0 && (smoke || !camper || Hint.Told("drying") || camper.FishInBag == 0)) return;
        float away = (rack.position - eye.position).sqrMagnitude;
        if (away > 30 * 30) return;
        if (!smoke && away < 5 * 5 && Flavour.Tasted.Count > 0 && camper.HandsFree && camper.RawFish(DryFish.Most) != null) Hint.While("drying", "작은 물고기를 말리면 밤 물가에서 먹기 좋습니다. 모닥불 옆 장대를 보고 E로 거세요");
        var wind = Shader.GetGlobalVector("_Wind");
        float blows = Mathf.Clamp01(wind.z / 3), now = Time.time;
        double clock = Save.Clock();
        bool shaped = false;
        foreach (var b in bodies)
        {
            float push = Mathf.PerlinNoise(now * 0.7f, b.seed) - 0.35f, turn = Mathf.PerlinNoise(now * 0.4f, b.seed + 7) - 0.5f;
            b.all.rotation = rack.rotation * Quaternion.Euler((b.hung.back ? -1 : 1) * -9 * blows * Mathf.Max(0, push), 14 * blows * turn, 5 * blows * turn) * b.lies; // away from the pole it lies against, never into it
            if (Math.Abs(clock - b.looked) > 0.2) (b.looked, b.dry) = (clock, AtOf(b.hung, clock));
            float dry = clock >= b.done && !smoke ? 1 : b.dry;
            // Half dry it gets other pictures: that waits until nobody looks.
            if (b.shown <= 0.5f && dry is > 0.5f and < 1 && away < 12 * 12 && Vector3.Dot(eye.forward, (rack.position + Vector3.up - eye.position).normalized) > 0.5f) dry = Mathf.Min(dry, 0.5f);
            if (!shaped && (Mathf.Abs(dry - b.shown) > 0.08f || b.shown < 1 && dry >= 1)) { Shape(b, dry); shaped = true; }
            if ((smoke ? clock >= b.done : dry >= 1) && !b.told && away < 6 * 6 && !Busy) { b.told = true; if (smoke) Hint.Say("훈제 생선이 다 됐다. 훈연대를 보고 E로 걷으세요"); else { Hint.Done("dried"); Hint.Say("말린 생선이 다 됐다. 장대를 보고 E로 걷으세요"); } }
        }
    }

    // --- the body

    Body Make(Hung h)
    {
        var who = Species.Of(h.kind) ?? Species.All[0];
        int model = Array.IndexOf(Species.Models, who.model);
        var b = new Body { hung = h, of = angler.fishes[model], tint = who.tint, dried = dried[(model * 3)..(model * 3 + 3)], seed = Mathf.Repeat(h.kg * 977.7f, 50) + h.slot * 9 };
        b.done = DoneOf(h);
        float size = b.of.lengthAtKg * Mathf.Pow(h.kg, 1 / 3f), side = h.back ? -1 : 1;
        int thin = DryFish.Stem(b.of.round);
        b.stem = new Vector2(b.of.round[thin * 10 + 5], Deep(b.of, thin) / 2) * size;
        b.at = new Vector3((h.slot % 3 - 1) * (smoke ? 0.13f : Apart), smoke ? 0 : h.slot < 3 ? Bar : Low, side * (Thick + b.stem.x)); // the smoker's rack is its crossbar itself
        b.all = new GameObject("Drying fish").transform;
        b.all.SetParent(rack, false);
        b.all.localPosition = b.at;
        // Head down, a flank to whoever hung it, each a little otherwise.
        float turned = 18 * (Mathf.Repeat(b.seed * 3.7f, 1) - 0.5f);
        b.lies = Quaternion.Euler(0, turned, 6 * (Mathf.Repeat(b.seed * 1.9f, 1) - 0.5f)) * Quaternion.LookRotation(Vector3.down, h.slot % 3 == 1 ? Vector3.left : Vector3.right);
        b.all.localRotation = b.lies;
        var body = new GameObject("Body").transform;
        body.SetParent(b.all, false);
        body.localScale = Vector3.one * size;
        body.localPosition = new Vector3(0, -(b.of.round[thin * 10] + (b.of.round[thin * 10 + 1] - b.of.round[thin * 10 + 9]) / 2), thin / 20f) * size + Vector3.forward * Below;
        b.grip = new GameObject("Grip").transform;
        b.grip.SetParent(b.all, false);
        b.grip.localPosition = new Vector3(0, 0, 0.1f);
        var from = Looks(b.of);
        var group = body.gameObject.AddComponent<LODGroup>();
        var lods = new LOD[2];
        for (int i = 0; i < 2; i++)
        {
            var mesh = b.shapes[i] = Instantiate(i == 0 ? near[model] : far[model]);
            b.made[i] = (mesh.vertices, mesh.normals, mesh.uv);
            var go = new GameObject(i == 0 ? "Near" : "Far", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(body, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var look = go.GetComponent<MeshRenderer>();
            if (i == 0) (b.fresh, b.skins) = (from[1].sharedMaterials, Array.ConvertAll(from[1].sharedMaterials, m => new Material(m)));
            look.sharedMaterials = Array.ConvertAll(from[1 + i].sharedMaterials, m => b.skins[Array.IndexOf(b.fresh, m)]);
            lods[i] = new LOD(i == 0 ? 0.06f : 0.012f, new Renderer[] { look });
        }
        group.SetLODs(lods);
        group.RecalculateBounds();
        // For the eye that looks at it; one walks past it.
        var touch = b.all.gameObject.AddComponent<BoxCollider>();
        (touch.center, touch.size) = (new Vector3(0, 0, size * 0.35f), new Vector3(0.05f, size * 0.25f, size * 0.7f));
        if (feet) Physics.IgnoreCollision(feet, touch);
        Bounce.On(body);
        b.line = new GameObject("Cord").AddComponent<LineRenderer>();
        b.line.transform.SetParent(b.all, false);
        (b.line.useWorldSpace, b.line.widthMultiplier, b.line.sharedMaterial, b.line.shadowCastingMode, b.line.numCapVertices) = (false, 0.003f, cord, ShadowCastingMode.Off, 2);
        b.line.generateLightingData = true; // without normals it was black by the fire
        b.line.positionCount = Loops * Round;
        Shape(b, AtOf(h, Save.Clock()));
        return b;
    }

    /// The fish's own renderers, the nearest first.
    public static SkinnedMeshRenderer[] Looks(Fish fish)
    {
        var all = fish.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        Array.Sort(all, (a, b) => string.CompareOrdinal(a.name, b.name));
        return all;
    }

    static float Deep(Fish f, int cut) => f.round[cut * 10 + 1] + f.round[cut * 10 + 9];

    /// The cord in the fish's own space: a short end hangs before the flank, two turns and a half close round the stem of the tail, then two round the pole beside it. Sized to the flesh as it is by now.
    static Vector3 Turn(Body b, float round, float off)
    {
        float t = (Mathf.Clamp(round, Tail, Pole) - Tail) * 2 * Mathf.PI, front = Mathf.Sign((b.lies * Vector3.right).z * b.at.z);
        var tail = new Vector3(front * Mathf.Cos(t) * (b.tie.x + 0.002f + off), b.tie.y + Mathf.Sin(t) * (b.tie.z + 0.002f + off), Below - 0.0028f * (t / 2 / Mathf.PI - 1.25f));
        if (round < Tail) return tail + new Vector3(front * 0.003f, 0.003f, 0.03f) * (1 - round / Tail);
        if (round <= Pole) return tail;
        float a = (round - Pole) * 2 * Mathf.PI, far = Thick + 0.002f + off;
        var pole = new Vector3(b.stem.y * 1.4f + 0.003f + 0.0035f * (round - Pole), -far * Mathf.Cos(a), -Mathf.Sign(b.at.z) * far * Mathf.Sin(a));
        return Vector3.Lerp(tail, Quaternion.Inverse(b.lies) * (pole - new Vector3(0, 0, b.at.z)), Ease(Pole, Pole + 0.35f, round));
    }

    static readonly Vector3[] path = new Vector3[Loops * Round];
    void Lash(Body b)
    {
        for (int i = 0; i < path.Length; i++) path[i] = Turn(b, i / (float)Round, 0);
        b.line.SetPositions(path);
    }

    void Shape(Body b, float dry)
    {
        b.shown = dry;
        for (int i = 0; i < 2; i++) DryFish.Shape(b.shapes[i], b.made[i].at, b.made[i].normals, b.made[i].uv, b.of.round, dry);
        var tint = b.tint * TintOf(b.hung);
        for (int i = 0; i < b.skins.Length; i++) DryFish.Skin(b.skins[i], b.fresh[i], tint, dry, b.dried);
        var r = b.of.round;
        int k = DryFish.Stem(r);
        var body = b.all.Find("Body");
        Vector3 At(float x, float y) => body.localPosition + body.localScale.x * DryFish.Shrunk(new Vector3(x, r[k * 10] + y, -k / 20f), r, dry);
        float up = At(0, r[k * 10 + 1]).y, down = At(0, -r[k * 10 + 9]).y;
        b.tie = new Vector3(At(r[k * 10 + 5], 0).x, (up + down) / 2, (up - down) / 2);
        Lash(b);
    }

    void Drop(Body b)
    {
        foreach (var m in b.shapes) Pot.Discard(m);
        foreach (var m in b.skins) Pot.Discard(m);
        Pot.Discard(b.line.gameObject);
        Pot.Discard(b.all.gameObject);
    }

    // --- the smoker

    /// Where the smoker may stand round the drying pole, the best first: where nothing stands; not in the way from the fire to the tent, the bench or the block;
    /// 4 m and more from the tent, 1.5 m and more from the bench, the block and the pole; then as far from the tent as can be, and some 4 m from the fire.
    /// (At the pole's end it stood against the tent in the camp of 2026-12-30; the first bed found was the boat's, 400 m off.)
    public static IEnumerable<Vector3> Places(Camper camper, Transform poleRack)
    {
        var fire = camper.fire.transform.position;
        var spots = Array.FindAll(FindObjectsByType<CampSpot>(FindObjectsSortMode.None), c => (c.transform.position - fire).sqrMagnitude < 15 * 15);
        var beds = Array.FindAll(spots, c => c.kind == CampSpot.Kind.Bed);
        var things = Array.FindAll(spots, c => c.kind is CampSpot.Kind.Bench or CampSpot.Kind.Block);
        var ways = Array.FindAll(spots, c => c.kind is CampSpot.Kind.Bed or CampSpot.Kind.Bench or CampSpot.Kind.Block);
        Vector3 On(Vector3 p) { p.y = camper.ground.SampleHeight(p) + camper.ground.transform.position.y; return p; }
        static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
        bool InTheWay(Vector3 p) => Array.Exists(ways, w =>
        {
            Vector2 a = new(fire.x, fire.z), b = new(w.transform.position.x, w.transform.position.z), q = new(p.x, p.z);
            float t = Mathf.Clamp01(Vector2.Dot(q - a, b - a) / Mathf.Max(1e-4f, (b - a).sqrMagnitude));
            return (a + (b - a) * t - q).sqrMagnitude < 1.3f * 1.3f;
        });
        float FromPole(Vector3 p) { var d = poleRack.InverseTransformPoint(p); d.x = Mathf.Max(0, Mathf.Abs(d.x) - 0.87f); d.y = 0; return d.magnitude; } // to the pole itself, 1.74 m long
        var found = new List<(float score, Vector3 at)>();
        foreach (float r in new[] { 2.2f, 2.8f, 3.4f })
            for (int k = 0; k < 16; k++)
            {
                var p = On(poleRack.position + Quaternion.Euler(0, k * 22.5f, 0) * poleRack.right * r);
                if (Physics.CheckBox(p + Vector3.up * 0.9f, new Vector3(0.65f, 0.6f, 0.65f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore) || InTheWay(p) || FromPole(p) < 1.5f) continue;
                float tent = float.MaxValue; foreach (var b in beds) tent = Mathf.Min(tent, Flat(p, b.transform.position));
                if (tent < 4 || Array.Exists(things, t => Flat(p, t.transform.position) < 1.5f)) continue;
                found.Add(((beds.Length > 0 ? Mathf.Min(tent, 9) : 0) - 0.5f * Mathf.Abs(Flat(p, fire) - 4), p));
            }
        found.Sort((a, b) => b.score.CompareTo(a.score));
        foreach (var f in found) yield return f.at;
    }

    /// Stands the smoker there with its opening to the fire.
    public static void Face(Transform root, Vector3 at, Vector3 fire)
    {
        root.position = at;
        Transform front = null; foreach (var c in root.GetComponentsInChildren<Transform>(true)) if (c.name == "front") front = c;
        if (!front) return;
        var was = Vector3.ProjectOnPlane(front.position - root.position, Vector3.up);
        var want = Vector3.ProjectOnPlane(fire - at, Vector3.up);
        if (was.sqrMagnitude > 1e-4f && want.sqrMagnitude > 1e-4f) root.rotation = Quaternion.FromToRotation(was.normalized, want.normalized) * root.rotation;
    }

    /// Sets up the smoker beside the drying pole, its flap to the fire, as a second Drying in smoke mode: the same tying, saving and shapes. Null in a world without the pole or the model.
    public static Drying Smoker(Camper camper)
    {
        var pole = Of(camper.gameObject, false);
        if (Of(camper.gameObject, true) is { } had) return had;
        var shape = Resources.Load<GameObject>("smoker");
        if (!pole || !pole.rack || !shape || !camper.fire || !camper.ground) return null;
        var root = Instantiate(shape).transform;
        root.name = "Smoker";
        Transform Mark(string n) { foreach (var c in root.GetComponentsInChildren<Transform>(true)) if (c.name == n) return c; return null; }
        var fire = camper.fire.transform.position;
        var at = Places(camper, pole.rack).DefaultIfEmpty(pole.rack.position + pole.rack.right * 2.1f).First();
        Face(root, at, fire);
        // The camp's own materials, by the names the model gives its slots (Tools/make_smoker.py): one instance of each in the whole camp.
        var own = new Dictionary<string, Material> { ["pole"] = pole.rack.GetComponentInChildren<MeshRenderer>().sharedMaterial, ["cord"] = pole.cord };
        foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            foreach (var m in r.sharedMaterials)
                if (m && m.name.StartsWith("camp_") && m.name.Split(' ')[0] is var n && !own.ContainsKey(n[5..])) own[n[5..]] = m;
        // The tent's canvas with a picture of its own, tarred by the smoke (Tools/make_smoker_cloth.py): one material for the whole cloth. Its threads stay (the detail map); the tent's seams, which lay across it three times over, do not.
        if (own.TryGetValue("tarp", out var tarp) && Resources.Load<Texture2D>("smoker_cloth") is { } stains)
        {
            var cloth = new Material(tarp) { name = "smoker cloth" };
            cloth.SetTexture("_BaseColorMap", stains);
            cloth.SetTexture("_MaskMap", Resources.Load<Texture2D>("smoker_cloth_m"));
            cloth.SetTextureScale("_BaseColorMap", new Vector2(1 / 2.4f, 1 / 0.75f)); // the model's UVs run so far
            cloth.SetColor("_BaseColor", Color.white);
            cloth.SetFloat("_NormalScale", 0);
            cloth.SetFloat("_Thickness", 0.31f); // only a name for Wet.hlsl: how much light comes through is in its map
            (own["tarp"], own["soot"]) = (cloth, cloth);
        }
        if (own.TryGetValue("ash", out var ash)) own["coal"] = ash; // the model's round plate under the fire is its ash; the coals lie on it (below)
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) if (mats[i] && own.TryGetValue(mats[i].name.Split(' ', '.')[0], out var m)) mats[i] = m;
            r.sharedMaterials = mats;
            r.shadowCastingMode = r.name.Contains("LOD0") ? ShadowCastingMode.On : ShadowCastingMode.Off; // only the near one casts
        }
        // The fire's own stones round the embers, seven of one mesh.
        var stone = Array.Find(camper.fire.GetComponentsInChildren<MeshFilter>(true), f => f.name.ToLower().Contains("stone") && f.sharedMesh);
        var embers = Mark("embers");
        if (stone && embers)
            for (int i = 0; i < 7; i++)
            {
                var st = Instantiate(stone.gameObject, root).transform;
                foreach (var c in st.GetComponentsInChildren<Collider>()) Destroy(c);
                float turn = i * Mathf.PI * 2 / 7 + 0.3f;
                st.position = embers.position + new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn)) * 0.25f + Vector3.down * 0.03f;
                st.rotation = Quaternion.Euler(0, i * 57, 0);
                st.localScale = Vector3.one * (0.13f + 0.02f * Mathf.Sin(i * 2.1f)) / Mathf.Max(0.05f, stone.sharedMesh.bounds.size.magnitude);
                if (st.TryGetComponent<MeshRenderer>(out var sr)) sr.shadowCastingMode = ShadowCastingMode.Off;
            }
        // Coals like those raked out of the camp fire (Tools/make_coals.py).
        Renderer[] looks = null;
        if (camper.fire.rakedShape && embers)
        {
            var bed = Instantiate(camper.fire.rakedShape, root).transform;
            bed.name = "Smoker coals";
            bed.SetPositionAndRotation(embers.position + Vector3.down * 0.02f, Quaternion.Euler(0, 40, 0));
            looks = bed.GetComponentsInChildren<Renderer>();
            var coal = new Material(looks[0].sharedMaterial) { name = "smoker coals" };
            coal.SetColor("_BaseColor", new Color(0.62f, 0.6f, 0.58f)); // the camp fire's glare does not lie on them: as pale as the hearth's they were white crumbs
            foreach (var r in looks) (r.sharedMaterial, r.shadowCastingMode) = (coal, ShadowCastingMode.Off);
        }
        Light glowMade = null;
        // The embers' glow from below, no shadow: what lights the fish at dusk.
        if (camper.fire.GetComponentInChildren<Light>(true) is { } flame && embers)
        {
            var glow = Instantiate(flame.gameObject, embers.position + Vector3.up * 0.06f, Quaternion.identity, root).GetComponent<Light>(); // low among the leaves
            foreach (var c in glow.GetComponents<MonoBehaviour>()) if (c.GetType().Namespace == null) Destroy(c); // none of the fire's own scripts
            (glow.intensity, glow.range, glow.shadows, glow.enabled, glow.useColorTemperature, glow.color) = (flame.intensity * 0.0035f, 1.1f, LightShadows.None, false, false, new Color(1, 0.3f, 0.08f)); // embers under green wood: a low red glow, no flame
            glowMade = glow;
        }
        var box = root.gameObject.AddComponent<BoxCollider>();
        (box.center, box.size) = (new Vector3(0, 0.75f, 0), new Vector3(1.1f, 1.5f, 1.1f));
        root.gameObject.AddComponent<CampSpot>().kind = CampSpot.Kind.Smoke;
        // The crossbar as the rack: x along it, at its height.
        var rack = new GameObject("Smoker crossbar").transform;
        rack.SetParent(root, false);
        var (a, b) = (Mark("bar_a"), Mark("bar_b"));
        if (a && b)
        {
            var along = (b.position - a.position).normalized;
            rack.SetPositionAndRotation((a.position + b.position) / 2, Quaternion.LookRotation(Vector3.Cross(along, Vector3.up), Vector3.up));
        }
        else rack.localPosition = new Vector3(0, 0.95f, 0);
        var smoker = camper.gameObject.AddComponent<Drying>();
        (smoker.smoke, smoker.rack, smoker.cord, smoker.near, smoker.far, smoker.dried, smoker.built, smoker.smokerGlow) = (true, rack, pole.cord, pole.near, pole.far, pole.dried, root.gameObject, glowMade);
        if (looks != null) smoker.coals = looks[0].sharedMaterial;
        smoker.Find();
        // A thin blue-grey smoke seeping from the top edge and a little through the opening, leaning with the wind: the camp fire's system, made steady (Smoke.shader _Steady), 25 or so.
        if (camper.fire.smoke)
        {
            var fume = smoker.fume = Instantiate(camper.fire.smoke, root);
            fume.transform.SetPositionAndRotation((embers ? embers.position : at) + Vector3.up * 1.15f, Quaternion.identity); // over the top edge of the cloth (1.13): at it, half of every puff hung before the cloth and the fish
            var look = fume.GetComponent<ParticleSystemRenderer>();
            var steady = new Material(look.sharedMaterial) { name = "smoker smoke" };
            steady.SetFloat("_Steady", 1);
            (look.sharedMaterial, look.shadowCastingMode, look.receiveShadows) = (steady, ShadowCastingMode.Off, false);
            // As films of green wood smouldering show it by day: a thin bluish haze, seen before dark firs and hardly before the sky, torn and gone within two metres.
            // A third of a metre at the cloth's edge growing to one metre in three seconds, 0.4 m/s up, some 20 alive, born on the ring of the top edge. (Until 12-31: 48 of up to 2.2 m, a white cloud larger than the smoker.)
            var main = fume.main;
            (main.maxParticles, main.startSize, main.startLifetime, main.startSpeed, main.startColor) = (24, 1, new ParticleSystem.MinMaxCurve(2.6f, 3.4f), 0, new ParticleSystem.MinMaxGradient(new Color(0.7f, 0.77f, 0.86f, 1)));
            var rate = fume.emission;
            (rate.rateOverTime, rate.enabled) = (7, false);
            var mouth = fume.shape;
            (mouth.shapeType, mouth.radius, mouth.radiusThickness, mouth.rotation) = (ParticleSystemShapeType.Circle, 0.11f, 0, new Vector3(90, 0, 0)); // within the poles' crossing, where the cloth leaves its top open
            var grow = fume.sizeOverLifetime;
            (grow.enabled, grow.size) = (true, new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 0.35f), new Keyframe(1, 1)))); // large and overlapping: a veil, not puffs
            var push = fume.forceOverLifetime;
            push.enabled = false;
            var up = fume.velocityOverLifetime;
            (up.enabled, up.space, up.y) = (true, ParticleSystemSimulationSpace.World, new ParticleSystem.MinMaxCurve(0.4f, AnimationCurve.Constant(0, 1, 1)));
            (up.x, up.z) = (new ParticleSystem.MinMaxCurve(0, Leaning), new ParticleSystem.MinMaxCurve(0, Leaning)); // all three axes curves: Unity wants one mode for them
            var fade = fume.colorOverLifetime;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(0.3f, 0.05f), new GradientAlphaKey(0, 1) }); // thickest at the opening, each lighter than before: more of them overlap
            (fade.enabled, fade.color) = (true, g);
            var curl = fume.noise;
            curl.strength = 0.08f; // the fire's curl tore it into separate puffs
        }
        root.gameObject.SetActive(Gear.Level(Gear.Thing.Smoker) > 0);
        return smoker;
    }
}
