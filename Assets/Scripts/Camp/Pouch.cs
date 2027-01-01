using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// What was found, carried in a linen cloth. Tab opens it in the hand and everything lies there to be seen; the wheel picks one out.
public class Pouch : Chore
{
    public const int Most = 20; // with both strips sewn on (Gear.Room)

    public Transform cloth, wide; // as it was, and with the strip
    /// What is held up while the strap is greased and the strip sewn on (Making).
    public Transform strap, folded;
    /// How each Food lies on the cloth.
    public GameObject[] shapes;

    /// For sound.
    public event Action<bool> Opened;
    public event Action<Food> Ate;

    static readonly string[] Names = { "그물버섯", "빌베리 한 줌", "산마늘 잎", "마른 잔가지", "생선살", "날도래 애벌레", "지렁이", "메뚜기", "생선 조각", "새 깃털", "사슴 털", "말린 생선", "훈제 생선" };

    readonly List<Food> things = new();
    readonly List<Transform> lying = new();
    readonly List<(Quaternion turn, Vector3 size, float grows)> rest = new(); // how each lies, and how much larger than life it is held out while picked: a fly or a feather is small
    Grip held;
    bool open;
    /// Open, the wheel chooses in it and nothing else.
    public bool Open => open;
    float closing;
    int chosen;
    HandHold onCloth;
    Baiting baiting;
    Tying tying;
    Whittling whittling;
    Making making;
    Nibbling nibbling;
    Angler angler;
    /// The flies tied at camp lie on the cloth too, after the rest; they stay in the pouch when one is tied on.
    public int Flies => angler ? angler.Tied.Count : 0;
    int All => things.Count + Flies;
    bool OnFly => chosen >= things.Count;
    Dressing FlyAt(int i) => new(angler.Tied[i].x, angler.Tied[i].y);
    bool Tyes(Food food) => food is Food.Feather or Food.Hair;
    /// By the fire, what the thing picked out goes into (Gear).
    Gear.Step? Makes => making && tying && tying.Here && !OnFly && All > 0 ? Gear.With(things[chosen], Count, Angler.Catches) : null;
    bool CanTie => tying && tying.Here && Has(Food.Feather) && Has(Food.Hair);

    /// All that a lure of one's own takes (Whittling): the wood, a tail, and an old lure for its hooks.
    bool WoodAndTail => whittling && angler.carvedModels && Has(Food.Twigs) && (Has(Food.Feather) || Has(Food.Hair));
    public bool CanWhittle => WoodAndTail && Carving.Enough(angler.Spares);
    /// Near the fire the twigs are for the knife, but one that is out or dying gets them when it is looked at.
    bool Whittles(CampSpot spot) => CanWhittle && tying && tying.Here && !(Is(spot, CampSpot.Kind.Fire) && camper.fire.Sim.Flame < 0.3f);

    public override bool Busy => open || closing > 0 || handing.Busy;
    public override string Down => open ? "Tab으로" : null;
    public bool Full => things.Count >= Gear.Room;
    public int Free => Gear.Room - things.Count;
    /// Said where something cannot be taken along; asked anew only for another thing.
    public string Stuffed => Crafts.Full(things);
    public bool Has(Food food) => Count(food) > 0;
    public int Count(Food food) => Stuff.Have(food) + (Stuff.Is(food) ? 0 : things.FindAll(f => f == food).Count);
    public static string Name(Food food) => Stuff.Name(food) ?? Names[(int)food];

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        baiting = GetComponent<Baiting>();
        tying = GetComponent<Tying>();
        angler = GetComponent<Angler>();
        cloth.gameObject.SetActive(false);
        wide.gameObject.SetActive(false);
        Lie();
    }

    readonly List<GameObject> loops = new();
    GameObject band;
    /// A strip of leather along the far side with loops on it, a hook in each: three, then five.
    void Loops()
    {
        int many = Gear.Level(Gear.Thing.Loops) * 2 + 1;
        if (many == 1) { if (band) band.SetActive(false); return; }
        if (!band)
        {
            band = new GameObject("Loops on the cloth");
            Material leather = angler.Stained(new Color(0.3f, 0.19f, 0.11f), 0.35f), steel = angler.Stained(new Color(0.55f, 0.55f, 0.57f), 0.75f);
            steel.SetFloat("_Metallic", 1);
            Angler.Small("Strip", Tube.Along(new[] { new Vector3(-0.066f, 0, 0), new Vector3(-0.03f, 0.001f, 0.003f), new Vector3(0.03f, 0.001f, 0.003f), new Vector3(0.066f, 0, 0) }, _ => 0.008f, 10, 0.16f), leather, band.transform);
            foreach (float x in new[] { 0, -0.026f, 0.026f, -0.052f, 0.052f })
            {
                var loop = new GameObject("Loop");
                loop.transform.SetParent(band.transform, false);
                loop.transform.localPosition = new Vector3(x, 0.001f, 0.002f);
                var arc = new Vector3[11];
                for (int i = 0; i < arc.Length; i++) { float a = i * Mathf.PI / 10; arc[i] = new Vector3(0.0065f * Mathf.Cos(a), 0.007f * Mathf.Sin(a), 0); }
                Angler.Small("Leather", Tube.Along(arc, _ => 0.0016f, 6), leather, loop.transform);
                Angler.Small("Hook", Tube.Hook(0.02f), steel, loop.transform).transform.SetLocalPositionAndRotation(new Vector3(0, 0.003f, 0.01f), Quaternion.Euler(0, 0, 80));
                loops.Add(loop);
            }
        }
        band.transform.SetParent(cloth, false);
        band.transform.localPosition = new Vector3(0, 0.004f, 0.066f);
        band.SetActive(true);
        for (int i = 0; i < loops.Count; i++) loops[i].SetActive(i < many);
    }

    bool sewn; // cloth and wide have changed places
    void Lie() => onCloth = new HandHold(cloth, new Vector3(-0.095f, -0.034f, -0.01f), new Vector3(0.82f, 0, 0.57f), true); // under the left edge, so that one sees who holds it

    /// The smoked fish in the pouch is the dried one's shape, gold-brown: a world built before the smoker has none of its own, and the pouch drops what it has no shape for.
    void Smoked()
    {
        int dried = (int)Food.Dried, smoked = (int)Food.Smoked;
        if (shapes == null || shapes.Length <= dried || !shapes[dried] || shapes.Length > smoked && shapes[smoked]) return;
        Array.Resize(ref shapes, Math.Max(shapes.Length, smoked + 1));
        var hidden = new GameObject("Pattern of the smoked fish"); hidden.SetActive(false); // what is copied from it is not hidden
        var copy = Instantiate(shapes[dried], hidden.transform);
        copy.name = "smoked fish";
        foreach (var r in copy.GetComponentsInChildren<Renderer>(true))
            r.sharedMaterials = Array.ConvertAll(r.sharedMaterials, m => { if (!m) return m; var c = new Material(m); if (c.HasProperty("_BaseColor")) c.SetColor("_BaseColor", c.GetColor("_BaseColor") * Smoke.Tint(1, 0.1f) * 1.25f); return c; });
        shapes[smoked] = copy;
    }

    void Awake() { Smoked(); if (!TryGetComponent(out making)) making = gameObject.AddComponent<Making>(); if (!TryGetComponent(out whittling)) whittling = gameObject.AddComponent<Whittling>(); if (!TryGetComponent(out nibbling)) nibbling = gameObject.AddComponent<Nibbling>(); }

    void Start()
    {
        Save.Part("float book", () => new List<FloatBook.Band>(FloatBook.All), FloatBook.Restore); // before the gear too
        Save.Part("deeds", () => Deeds.Wound.ToList(), Deeds.Restore); // before the gear, which has the rods drawn
        Save.Part("gear", Gear.Kept, Gear.Restore);
        Save.Part("stuff", () => Stuff.Kept((making ? making.Holds : new Food[0]).Concat(whittling ? whittling.Holds : new Food[0])), Stuff.Restore);
        Chum.Register();
        Save.Part("pouch", () => things.Concat(tying ? tying.Holds : new Food[0]).Concat(making ? making.Holds : new Food[0]).Concat(whittling ? whittling.Holds : new Food[0]).Concat(baiting ? baiting.Holds : new Food[0]).Select(f => (int)f).ToList(), list =>
        {
            things.Clear();
            foreach (int f in list) if (f >= 0 && f < shapes.Length && shapes[f] && things.Count < Most) things.Add((Food)f);
        });
    }

    public void Put(Food food) { if (Stuff.Is(food)) Stuff.Put(food); else if (!Full) things.Add(food); else if (Stuff.Takes(food)) Stuff.Put(food); }

    /// Takes one of these out. False when there is none.
    public bool Spend(Food food)
    {
        if (Stuff.Is(food)) return Stuff.Spend(food);
        int i = things.LastIndexOf(food);
        if (i < 0) return Stuff.Takes(food) && Stuff.Spend(food);
        things.RemoveAt(i);
        if (i < chosen) chosen--; // the one picked out moved up by one
        if (open) Lay();
        return true;
    }

    /// All of the kind goes in at once, and is counted at the bench as if it were in the pouch.
    bool Boxes(CampSpot spot) => Is(spot, CampSpot.Kind.Bench) && Stuff.Takes(things[chosen]);
    bool CanBoil(CampSpot spot) => Is(spot, CampSpot.Kind.Pot) && things[chosen] < Food.Twigs;
    bool CanFry(CampSpot spot) => camper.stone && !Is(spot, CampSpot.Kind.Pot) && camper.stone.Takes(things[chosen]);
    bool CanBurn(CampSpot spot) => Is(spot, CampSpot.Kind.Fire) && things[chosen] == Food.Twigs && !Whittles(spot);

    public override string Offer(CampSpot spot) => open && !handing.Busy && Makes is { } s ? Offers(spot).Replace("   Tab  접기", $"   F  {s.does}   Tab  접기") : Offers(spot);

    string Offers(CampSpot spot)
    {
        if (!open) return "";
        if (handing.Busy) return handing.Away ? "넣는 중" : "";
        if (All == 0) return "주머니가 비어 있습니다. 숲과 물가에서 E로 주운 것이 담깁니다   Tab  접기";
        if (OnFly) return angler.TiedName(chosen - things.Count) + "   E  플라이 낚싯대에 달기" + (All > 1 ? "   휠  고르기" : "") + "   Tab  접기";
        string name = Name(things[chosen]);
        if (CanBoil(spot)) return camper.kettle.pot.Sim.water < 0.1f ? "냄비에 물이 없습니다. 냄비를 들고 호숫가에서 E로 뜨세요" : $"{name}   E  냄비에 넣기";
        if (CanFry(spot)) return $"{name}   E  돌판에 올리기";
        if (CanBurn(spot)) return $"{name}   E  장작 밑에 넣기";
        if (things[chosen] == Food.Twigs && Whittles(spot)) return name + "   E  루어 깎기 (여벌 루어 하나를 헐어 바늘을 씁니다)" + (All > 1 ? "   휠  고르기" : "") + "   Tab  접기";
        if (things[chosen] == Food.Twigs && WoodAndTail && tying && tying.Here) return name + "   루어를 깎으려면 여벌 루어가 둘 있어야 합니다. 낚싯대 받침에서 루어를 새로 달면 채워집니다   Tab  접기";
        if (Boxes(spot)) return name + "   E  상자에 넣어 두기" + (things.Count > 1 ? "   휠  고르기" : "") + "   Tab  접기";
        if (Tyes(things[chosen])) return name + (CanTie ? "   E  플라이 매기" : "   모닥불 곁에서 깃털과 사슴 털로 플라이를 맵니다") + (things.Count > 1 ? "   휠  고르기" : "") + "   Tab  접기";
        if (Baiting.Is(things[chosen])) return name + (baiting.Ready ? "   E  바늘에 꿰기" : baiting.Why is { } why ? "   " + why : "") + (ChumAt() != null ? "   F  한 줌 던지기" : "") + (things.Count > 1 ? "   휠  고르기" : "") + "   Tab  접기";
        return name + (things[chosen] is Food.Berries or Food.Dried or Food.Smoked ? "   E  먹기" : "") + (things.Count > 1 ? "   휠  고르기" : "") + "   Tab  접기";
    }

    public override void Use(CampSpot spot)
    {
        if (!open || All == 0 || !held.There || handing.Busy || tossing >= 0) return;
        if (OnFly)
        {
            angler.Tie(3 + chosen - things.Count);
            Hint.Say(angler.FlyName + "를 플라이 낚싯대에 달았다");
            return;
        }
        var food = things[chosen];
        if (Boxes(spot))
        {
            Stuff.Put(food, things.RemoveAll(f => f == food));
            Hint.Say(Name(food) + "을 상자에 넣어 두었습니다. 만들 때 상자에서 꺼내 씁니다");
            Lay();
            return;
        }
        if (Tyes(food))
        {
            if (!CanTie) return;
            Spend(Food.Feather);
            Spend(Food.Hair);
            Lay();
            Fold();
            tying.Begin();
            return;
        }
        if (food == Food.Twigs && Whittles(spot))
        {
            var tail = Has(Food.Feather) ? Food.Feather : Food.Hair;
            things.Remove(Food.Twigs);
            Spend(tail);
            Lay();
            Fold();
            whittling.Begin(tail);
            return;
        }
        if (Baiting.Is(food))
        {
            if (!baiting.Ready) return;
            things.RemoveAt(chosen);
            Lay();
            Fold();
            baiting.Begin(food);
            return;
        }
        if (CanFry(spot))
        {
            if (!camper.stone.Drop(food)) return;
            things.RemoveAt(chosen);
            Lay();
            return;
        }
        var pot = camper.kettle.pot;
        if (CanBoil(spot))
        {
            if (pot.Sim.water < 0.1f) return;
            if (pot.Sim.pieces.Count >= StewSim.Most) { Hint.Say("냄비가 가득 찼습니다"); return; }
            Hand(food, pot.transform.position + Vector3.up * 0.1f, () => camper.kettle.Drop(food));
        }
        else if (CanBurn(spot)) Hand(food, camper.fire.transform.position + Vector3.up * 0.1f, camper.fire.Sim.Lay);
        else if (food == Food.Berries) Hand(food, null, () => { Hint.Say("새콤하고 떫다. 손끝이 보랏빛으로 물들었다"); Ate?.Invoke(food); });
        else if (food is Food.Dried or Food.Smoked) { Fold(); nibbling.Take(food); }
    }

    readonly Handing handing = new();
    /// Only once it is there it has left the pouch.
    void Hand(Food food, Vector3? to, Action then) => handing.Begin(eye, shapes[(int)food], 0.85f, lying[chosen], to, () => { Spend(food); then(); });

    public override void Tick(float dt, Press press)
    {
        if (press.pouch && closing <= 0 && (open || camper.HandsFree))
        {
            if (open) Fold();
            else Unfold();
        }
        if (Busy) camper.Held[0] = onCloth;
        if (closing > 0)
        {
            held.Hold(dt, new Vector3(-0.35f, -0.75f, 0.2f), Quaternion.identity, 1);
            if ((closing -= dt) <= 0) cloth.gameObject.SetActive(false);
        }
        Toss(dt);
        if (!open) handing.Cancel();
        handing.Tick(dt, camper, eye);
        Fly(dt);
        Drift(dt);
        if (!open) return;
        if (tossing < 0 && !handing.Busy && Controls.Pressed(UnityEngine.InputSystem.Key.F) && Makes is { } make)
        {
            Make(make);
            return;
        }
        // A bait thrown by the handful (밑밥) where one looks on the water: F, a face button on a pad (it lays a rod down only with the cloth shut).
        // A second F while the hand is out is let go by.
        if (tossing < 0 && !handing.Busy && !OnFly && All > 0 && Baiting.Is(things[chosen]) && Controls.Pressed(UnityEngine.InputSystem.Key.F) && ChumAt() is { } to)
            (tossing, tossed, tossTo, tossFrom, pinchFrom, tossOf) = (0, things[chosen], to, eye.position, lying[chosen].position, lying[chosen]);
        // Tilted a little towards the eyes, so that nothing hides behind the first row.
        bool aside = handing.Busy && handing.Away; // or the cloth hides the pot
        held.Hold(dt, aside ? new Vector3(-0.2f, -0.33f, 0.4f) : new Vector3(0, -0.165f, 0.44f), Quaternion.Euler(-28, 0, 0), 0.6f);
        if (All > 1 && Mathf.Abs(press.push) > 0.5f) chosen = (chosen + (press.push > 0 ? 1 : All - 1)) % All;
        Shine();
        for (int i = 0; i < lying.Count; i++)
        {
            var (turn, size, grows) = rest[i];
            bool small = i == chosen && grows > 1;
            if (i == chosen && !OnFly) Glow.Show(lying[i], Glow.Bright, 0.3f); // not round a fly: the line followed every hackle and hid it
            // What is small comes out over the near edge, towards the eyes, clear of all the rest and its side turned to them.
            var at = small ? Out : Place(i) + (i == chosen ? new Vector3(0, 0.032f, -0.006f) : Vector3.zero);
            if ((lying[i].localPosition - at).sqrMagnitude < 1e-9f) continue;
            float k = 1 - Mathf.Exp(-12 * dt);
            lying[i].SetLocalPositionAndRotation(Vector3.Lerp(lying[i].localPosition, at, k), Quaternion.Slerp(lying[i].localRotation, small ? Shown : turn, k));
            lying[i].localScale = Vector3.Lerp(lying[i].localScale, small ? size * grows : size, k);
        }
    }

    Rings rings;
    float dimple;

    /// Where a handful would land: on the water where one looks, 4 to 14 m out, water at least 0.3 m deep there; null when that is no water, or F is another's.
    /// The reach is from the height above the water ahead, which at the tarn or the brook is not the lake's 0.
    Vector3? ChumAt()
    {
        var level = Flat(eye.forward);
        // Not on the rock (F there holds a piton) nor with a fish on (F there is the net).
        if (level.sqrMagnitude < 1e-4f || !walker.enabled || angler && angler.Engaged) return null;
        float down = Mathf.Max(0.05f, -eye.forward.y), top = float.NaN;
        foreach (float ahead in new[] { 8f, 5f, 12f, 4f, 14f })
            if (!float.IsNaN(top = Deep(eye.position + level.normalized * ahead))) break;
        if (float.IsNaN(top)) return null;
        var at = eye.position + level.normalized * Mathf.Clamp((eye.position.y - top) / down * level.magnitude, 4, 14);
        float water = Deep(at);
        if (float.IsNaN(water)) return null;
        at.y = water;
        return at;
    }

    /// The top of water at least 0.3 m deep here, NaN for none.
    float Deep(Vector3 p)
    {
        float water = Water(p);
        return float.IsNaN(water) || camper.ground.SampleHeight(p) + camper.ground.transform.position.y > water - 0.3f ? float.NaN : water;
    }

    static Vector3 Flat(Vector3 v) => new(v.x, 0, v.z);
    static float Water(Vector3 p) => Brook.Level(p) is var b && !float.IsNaN(b) ? b : Wildlife.Kind(p) != 0 ? Wildlife.Still(p) : float.NaN;

    // The throw: the free hand pinches a little from the cloth, draws back and flicks it out; the bits fly and draw rings where they come down.
    const float Pinched = 0.15f, Drawn = 0.3f, Leaves = 0.38f, Tossed = 0.55f;
    float tossing = -1;
    Food tossed;
    Vector3 tossTo, tossFrom, pinchFrom;
    Transform pinch, tossOf, carried;
    HandHold onPinch;
    readonly List<(Transform bit, Vector3 speed, float level, float part)> flying = new();

    void Toss(float dt)
    {
        if (tossing < 0) return;
        // Folded, fallen or carried off before it left the fingers: nothing has left the pouch.
        if (tossing < Leaves && (!open || (eye.position - tossFrom).sqrMagnitude > 1)) { tossing = -1; Carry(false); if (open) Lay(); return; }
        if (!pinch)
        {
            pinch = new GameObject("Pinch of bait").transform;
            onPinch = HandHold.Pinch(pinch, Vector3.zero, HandHold.Ahead(1), HandHold.ThumbSide(1));
        }
        float before = tossing;
        tossing += dt;
        static float Ease(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
        Vector3 back = eye.TransformPoint(0.12f, -0.16f, 0.3f), out_ = eye.TransformPoint(0.13f, -0.08f, 0.58f);
        float flick = Ease(Drawn, Leaves + 0.04f, tossing);
        pinch.SetPositionAndRotation(Vector3.Lerp(Vector3.Lerp(pinchFrom, back, Ease(Pinched, Drawn, tossing)), out_, flick), eye.rotation * Quaternion.Euler(50 * flick, 0, 0)); // the fingers go out flat after the bits, not up
        onPinch.Closed = Ease(0, Pinched, tossing) * (1 - Ease(Leaves, Tossed, tossing));
        camper.Held[1] = onPinch;
        // Taken off the cloth into the fingers, till it leaves them.
        if (before < Pinched && tossing >= Pinched) Carry(true);
        if (before < Leaves && tossing >= Leaves) { Carry(false); if (Spend(tossed)) Let(pinch.position); }
        if (tossing >= Tossed) tossing = -1;
    }

    void Carry(bool on)
    {
        if (carried) { Pot.Discard(carried.gameObject); carried = null; }
        if (tossOf) tossOf.gameObject.SetActive(!on);
        if (!on) return;
        carried = Instantiate(shapes[(int)tossed], pinch).transform;
        carried.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0, 40, 0));
        carried.localScale = Vector3.one * 0.85f;
        Bounce.On(carried);
    }

    /// Out of the fingers: two to five bits on their way to where one looked, a little apart.
    void Let(Vector3 from)
    {
        int n = UnityEngine.Random.Range(2, 6);
        for (int i = 0; i < n; i++)
        {
            var to = tossTo + Quaternion.Euler(0, UnityEngine.Random.Range(0, 360f), 0) * Vector3.forward * UnityEngine.Random.Range(0.3f, 1.3f);
            float time = 0.45f + 0.04f * Flat(to - from).magnitude; // a flat, quick arc
            var bit = Instantiate(shapes[(int)tossed]).transform;
            bit.localScale = Vector3.one * 0.5f;
            bit.SetPositionAndRotation(from, UnityEngine.Random.rotation);
            flying.Add((bit, (to - from) / time - 0.5f * time * Physics.gravity, tossTo.y, 1f / n)); // the bits share one handful
        }
    }

    public void Fly(float dt)
    {
        for (int i = flying.Count - 1; i >= 0; i--)
        {
            var (bit, speed, level, part) = flying[i];
            speed += Physics.gravity * dt;
            bit.position += speed * dt;
            flying[i] = (bit, speed, level, part);
            if (bit.position.y > level) continue;
            var at = new Vector3(bit.position.x, level, bit.position.z);
            Pot.Discard(bit.gameObject);
            flying.RemoveAt(i);
            Landed(at, part);
        }
    }

    void Landed(Vector3 at, float part)
    {
        Chum.Throw(at, Save.Clock(), part);
        rings ??= FindAnyObjectByType<Wildlife>()?.Get<Rings>();
        rings?.Drop(at, 0.5f, 0.6f);
        rings?.Spray(at, 1, 0.2f);
        Wildlife.Say(WildSound.FishDimple, at, 0.4f);
    }

    /// The clouds go with the wind or the stream; where one is strong the small fish dimple at the top over it.
    void Drift(float dt)
    {
        if (Chum.Count == 0) return;
        if (!Hint.Told("chum")) Hint.Once("chum", "뿌린 미끼가 물고기를 부른다. 조금씩 자주 뿌리세요. 너무 많으면 배가 불러 오지 않는다"); // again while it lies there, when the words found no moment to be read
        double clock = Save.Clock();
        var wind = Shader.GetGlobalVector("_Wind");
        Chum.Drift(dt, clock, p =>
        {
            var at = new Vector3(p.x, 0, p.y);
            if (!float.IsNaN(Brook.Level(at))) { var d = Brook.Drift(new Vector3(p.x, Brook.Level(at), p.y)); return new Vector2(d.x, d.z); }
            var w = new Vector2(wind.x, wind.y);
            return w.sqrMagnitude > 1e-6f ? w.normalized * (0.01f * wind.z) : Vector2.zero; // the cloud under the top goes slower than the top (some 3 % of the wind): 1 %
        });
        // The small fish of the shore come to the strongest cloud near the walker and mill about over it (Shoal.Gather, looks only).
        bool found = Chum.Strongest(eye.position, 40, clock, out var cloudAt, out float strongest) && strongest > 0.3f;
        if (found) Shoal.Gather(cloudAt, Mathf.InverseLerp(0.3f, 1.5f, strongest));
        if ((dimple -= dt) > 0) return;
        rings ??= FindAnyObjectByType<Wildlife>()?.Get<Rings>();
        shoal ??= FindAnyObjectByType<Wildlife>()?.Get<Shoal>();
        // Where the small fish have really come to the cloud the surface says so, as it does in nature, for from the bank nobody sees them under
        // the mirror of the sky: rings that keep coming in one patch a metre or two wide, about one every half second to a second, more while the bait
        // lasts, fewer as it goes; one in ten breaks the top with a small splash. Seen and heard only.
        float come = shoal != null && found ? shoal.Here(cloudAt, 2) : 0;
        if (come > 0.2f)
        {
            float busy = come * Mathf.Clamp01(Chum.Cloud(cloudAt, clock) * 1.5f);
            dimple = UnityEngine.Random.Range(0.5f, 1f) / Mathf.Max(busy, 0.3f); // one every half second to a second while the bait lasts
            var at = cloudAt + Quaternion.Euler(0, UnityEngine.Random.value * 360, 0) * Vector3.forward * (Mathf.Sqrt(UnityEngine.Random.value) * 0.8f);
            float top = Water(at);
            if (rings == null || float.IsNaN(top)) return;
            at.y = top;
            bool breaks = UnityEngine.Random.value < 0.1f;
            rings.Drop(at, breaks ? 0.9f : UnityEngine.Random.Range(0.45f, 0.8f), breaks ? 1 : 0.45f); // rings start small and spread; smaller than the water's 3 cm texels allow they never show
            if (breaks) rings.Spray(at, 2, 0.2f);
            Wildlife.Say(breaks ? WildSound.FishRise : WildSound.FishDimple, at, breaks ? 0.3f : 0.25f);
            return;
        }
        dimple = UnityEngine.Random.Range(0.6f, 1.6f);
        var near = eye.position + Flat(eye.forward).normalized * UnityEngine.Random.Range(3f, 15f);
        float cloud = Chum.Cloud(near, clock);
        if (rings == null || UnityEngine.Random.value > cloud) return;
        var spot = near + new Vector3(UnityEngine.Random.Range(-2f, 2f), 0, UnityEngine.Random.Range(-2f, 2f));
        float water = Water(spot);
        if (float.IsNaN(water)) return;
        spot.y = water;
        rings.Drop(spot, 0.4f, 0.35f);
        Wildlife.Say(WildSound.FishDimple, spot, 0.35f);
    }

    Shoal shoal;

    void Make(Gear.Step step)
    {
        foreach (var f in step.needs) Spend(f);
        Fold();
        making.Begin(step);
    }

    /// The same begun at the bench, the pouch shut.
    public void Craft(Recipes.Recipe r)
    {
        if (r.way == Recipes.Way.Print)
        {
            if (FishPrint.Next(Angler.Catches, Recipes.Prints) is not { } fish) return;
            foreach (var f in r.needs) Spend(f); // back in the box if it is broken off
            if (!making.Print(fish, r.needs)) GetComponent<PrintLine>().Make(Recipes.Prints);
            return;
        }
        if (r.way == Recipes.Way.Cloth)
        {
            if (DayCloth.Next(Angler.Catches) is not { } fish) return;
            foreach (var f in r.needs) Spend(f);
            if (!making.Print(fish, r.needs, true)) GetComponent<PrintLine>().Strip(fish);
            return;
        }
        if (r.way == Recipes.Way.Band)
        {
            if (FloatBook.Fresh(Angler.Catches, Save.Clock()) is not { } band) return;
            foreach (var f in r.needs) Spend(f);
            making.Paint(band, r.needs);
            return;
        }
        foreach (var f in r.needs) Spend(f);
        if (r.way is Recipes.Way.Gear or Recipes.Way.Stuff) making.Begin(r.step);
        else if (r.way == Recipes.Way.Fly) tying.Begin();
        else if (r.way == Recipes.Way.Marks) whittling.Mark(r.needs[0]);
        else whittling.Begin(r.needs[^1]);
    }

    /// In the cloth itself, without what lies in the box.
    public int Carried(Food food) => things.FindAll(f => f == food).Count;
    /// Opened with this picked out (Belongings).
    public void Show(Food food) => Show(things.IndexOf(food));
    public void ShowFly(int i) => Show(things.Count + i);
    void Show(int at)
    {
        if (at < 0 || at >= All || open || closing > 0 || !camper.HandsFree) return;
        chosen = at;
        Unfold();
    }

    void Unfold()
    {
        open = true;
        Opened?.Invoke(true);
        if (sewn != Gear.Level(Gear.Thing.Cloth) > 0) { sewn = !sewn; (cloth, wide) = (wide, cloth); Lie(); }
        Loops();
        Gear.Used(Gear.Thing.Cloth);
        cloth.gameObject.SetActive(true);
        cloth.position = eye.position + Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(-0.35f, -0.75f, 0.25f);
        held = new Grip(cloth, eye, 0.6f);
        Lay();
    }

    void Fold()
    {
        open = false;
        closing = 0.4f;
        held.Again();
        Opened?.Invoke(false);
        Hint.Once("belongings", "I  가진 것 모두 보기");
    }

    /// Laid out from the middle; a full cloth piles up a little.
    Vector3 Place(int i)
    {
        float a = i * 2.4f + 0.6f, r = 0.036f * Mathf.Sqrt(i + 0.35f * Mathf.Min(1, All - 1));
        return new Vector3(Mathf.Cos(a) * r, (i < things.Count && things[i] == Food.Mushroom ? 0.024f : 0.003f) + 0.0022f * i, Mathf.Sin(a) * r);
    }

    void Lay()
    {
        foreach (var t in lying) Pot.Discard(t.gameObject);
        lying.Clear();
        rest.Clear();
        chosen = Mathf.Clamp(chosen, 0, Mathf.Max(0, All - 1));
        for (int i = 0; i < things.Count; i++)
        {
            var t = Instantiate(shapes[(int)things[i]], cloth).transform;
            float turn = i * 137 + 20;
            // Mushrooms lie on their side.
            t.localRotation = things[i] == Food.Mushroom ? Quaternion.Euler(0, turn, 0) * Quaternion.Euler(84, 0, 0) : Quaternion.Euler(0, turn, 0);
            t.localScale = Vector3.one * (things[i] == Food.Mushroom ? 0.72f : 0.85f);
            t.localPosition = Place(i);
            Lies(t);
        }
        for (int i = 0; i < Flies; i++)
        {
            var t = angler.FlyCopy(FlyAt(i), cloth, angler.TiedTint(i));
            t.localScale *= 1.6f; // the cloth is seen from arm's length
            t.SetLocalPositionAndRotation(Place(things.Count + i), Quaternion.Euler(0, i * 137 + 20, 0));
            Lies(t);
        }
    }

    /// After sunset a little warm light falls on the small thing that is held out and on the linen round it, or its colour is not seen.
    void Shine()
    {
        float dark = All > 0 && rest[chosen].grows > 1 ? Mathf.InverseLerp(0.12f, 0, Day.ToSun(Day.Clock).y) : 0;
        if (!lamp && dark > 0)
        {
            lamp = new GameObject("Light on the picked one").AddComponent<Light>();
            lamp.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>().affectsVolumetric = false;
            lamp.transform.SetParent(cloth, false);
            lamp.transform.localPosition = Out + new Vector3(0, 0.16f, -0.03f);
            (lamp.type, lamp.range, lamp.color, lamp.shadows, lamp.lightUnit) = (LightType.Point, 0.4f, new Color(1, 0.84f, 0.66f), LightShadows.None, UnityEngine.Rendering.LightUnit.Candela);
        }
        if (!lamp) return;
        lamp.intensity = Lamp * dark;
        lamp.enabled = dark > 0;
    }
    Light lamp;
    const float Lamp = 0.03f; // cd
    static readonly Vector3 Out = new(0, 0.1f, -0.165f); // over the near edge
    static readonly Quaternion Shown = Quaternion.Euler(-35, 0, 0) * Quaternion.Euler(0, 65, 0);
    const float Seen = 0.11f; // m: as long as what is picked out should at least look
    void Lies(Transform t)
    {
        lying.Add(t);
        float longest = 0;
        foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) longest = Mathf.Max(longest, Vector3.Scale(r.localBounds.size, r.transform.lossyScale).magnitude);
        rest.Add((t.localRotation, t.localScale, Mathf.Clamp(Seen / Mathf.Max(0.01f, longest), 1, 4)));
    }
}
