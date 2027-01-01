using System;
using UnityEngine;

/// A woven willow trap (통발), made at the fire (Gear.Thing.Trap): carried to the brook in both arms with F, laid with E in slow water at the deep bend or
/// the last pool with its mouth downstream, a scrap of fish in it if the pouch has one; lifted with E after a night (five hours at least) it comes up
/// streaming with a few minnows, or none. They go into the bag as fish to roast or for the pot. How many is settled by its own dice from the trap's seed
/// and the hour it was laid, so loading again does not change it; nothing of where, when or how hard fish bite is touched.
public class Trap : Chore
{
    public const string Minnow = "피라미";

    TrapDice.State s;
    enum Act { None, Lay, Lift, Rise }
    Act act;
    float t;
    Transform look;
    Transform[] minnows;
    Transform peg, stones;
    LineRenderer cord;
    Material dryWood, wetWood;
    HandHold rim, tail, cordLeft, cordRight, underMouth, underTail; // the last two with the tail to the left
    Transform[] onCord;
    Vector3[] fell;
    int caught;
    bool sprayed;
    Rings rings;
    // Seconds. Laying: a step in and down to it, lowered as deep as the arms go, let go to sink the rest, back to the bank.
    // Lifting (a film of one drawn in: its cord slack on the bank, then taut from the hand into the water, the trap at the surface only at the edge): down, one stroke of either hand after the other, up out of the water, a look at it, tipped, then up again.
    const float In = 0.9f, Lowered = 1.4f, Sunk = 1.85f, Back = 2.6f, Kneels = 0.8f, Stroke = 0.6f, Raise = 0.9f, Seen = 0.5f, Tips = 0.7f, Slides = 0.45f, Lies = 1.4f, Rises = 0.8f, Gathers = 1.25f;
    const float Long = 0.7f, Axis = 0.118f; // of the trap (make_trap.py): to its tie, and its middle over the ground
    Vector3 way, edge, crouch, kneel, tailFrom, tailTo;
    const float Steepest = 58; // degrees down: past that, with the arms stretched out, one sees where the sleeves end
    int strokes;
    bool tailLeft, damp;
    float small = 0.45f, sheen = -1;
    Transform palm;
    HandHold gather;
    Vector3 heap;
    bool gathering;
    float Hauled => Kneels + strokes * Stroke;
    /// Why the last look at the water would not do, for the checks.
    public string Why { get; private set; }
    public TrapDice.State State => s;
    string Words = ""; // what the player reads when the water looked at will not do
    HandHold[] onIt;
    Pose from;
    Grip grip;
    Pouch pouch;
    Angler angler;

    /// For sound: laid in the water, and lifted out of it.
    public event Action Laid, Lifted;

    public override bool Busy => act != Act.None || s.where == 1;
    public override string Down => s.where == 1 && act == Act.None ? "E로" : null;
    public bool Set => s.where == 2;
    public bool Ready => Set && Save.Clock() - s.laid >= TrapDice.Soaked;

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        (pouch, angler) = (GetComponent<Pouch>(), GetComponent<Angler>());
        Gear.Changed += Made;
        if (Gear.Level(Gear.Thing.Trap) == 0) Weaving.Ready();
    }
    void OnDestroy() => Gear.Changed -= Made;

    void Start() => Save.Part("trap", () => s, k =>
    {
        s = k;
        if (s.seed == 0) s.seed = 1 + (int)(Save.Clock() * 7919) % 99991;
        if (!float.IsFinite(s.at.x + s.at.y + s.at.z + s.yaw) || !camper.Within(s.at) || s.where is < 0 or > 2) s.where = 0;
        if (s.where == 1) s.where = 0; // saved in the arms, it waits by the fire
        if (act != Act.None) { Eyes(default, 0); walker.Seated = false; act = Act.None; }
        Show();
    }, _ => default);

    void Made() { if (!this) { Gear.Changed -= Made; return; } if (Gear.Level(Gear.Thing.Trap) > 0) { if (s.seed == 0) s.seed = 1 + (int)(Save.Clock() * 7919) % 99991; Show(); } }

    // --- the thing itself

    /// Its dry wood, for what is woven of it too (Weaving).
    public Material Willow
    {
        get
        {
            if (dryWood) return dryWood;
            var wood = camper.stickShape ? camper.stickShape.GetComponentInChildren<Renderer>(true).sharedMaterial : null; // the willow of the peeled stick's picture
            if (wood)
            {
                // The stick is plain Lit and took the sky's raised light at dusk and dawn whole: the trap stood pale in the mist. Wet.hlsl's old wood (5) takes it back as the poles and the boat do.
                dryWood = new Material(wood) { name = "trap willow" };
                if (Shader.Find("WildCamping/Wet") is { } wetShader) { dryWood.shader = wetShader; dryWood.SetFloat("_Thickness", 5); }
                wetWood = new Material(dryWood) { name = "trap willow, wet" };
                wetWood.SetColor("_BaseColor", new Color(0.5f, 0.46f, 0.42f, 1)); // soaked willow: darker and a little browner
                wetWood.SetFloat("_SmoothnessRemapMin", 0.45f); wetWood.SetFloat("_SmoothnessRemapMax", 0.75f);
            }
            return dryWood;
        }
    }

    void Show()
    {
        if (Gear.Level(Gear.Thing.Trap) <= 0) { if (look) look.gameObject.SetActive(false); return; }
        if (!look)
        {
            var shape = Resources.Load<GameObject>("trap");
            look = (shape ? Instantiate(shape) : GameObject.CreatePrimitive(PrimitiveType.Cylinder)).transform;
            look.name = "Willow trap";
            _ = Willow;
            foreach (var r in look.GetComponentsInChildren<Renderer>()) { if (dryWood) r.sharedMaterial = dryWood; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            foreach (var c in look.GetComponentsInChildren<Collider>()) c.enabled = false;
            var lods = look.GetComponent<LODGroup>(); // the import makes one of the _LOD names
            var parts = look.GetComponentsInChildren<Renderer>();
            Renderer Part(string n) => Array.Find(parts, r => r.name.Contains(n));
            if (!lods && Part("LOD0") && Part("LOD1") && Part("LOD2")) (lods = look.gameObject.AddComponent<LODGroup>()).
                SetLODs(new[] { new LOD(0.12f, new[] { Part("LOD0") }), new LOD(0.04f, new[] { Part("LOD1") }), new LOD(0.008f, new[] { Part("LOD2") }) });
            // In the arms it lies across the body on both palms, the fingers away from it.
            HandHold Under(float z, Vector3 away) => new(look, new Vector3(0, 0.008f, z), away, true);
            onIt = new[] { Under(0.14f, Vector3.left), Under(0.46f, Vector3.left) };
            (underTail, underMouth) = (Under(0.46f, Vector3.right), Under(0.14f, Vector3.right));
            // Tipped: the left fist round the rim where it is nearest, its fingers in the mouth; the right palm under the body before the tail.
            rim = new HandHold(look, new Vector3(0.118f, Axis, 0.006f), Vector3.up, new Vector3(0.3f, 0, -1), 0.009f);
            tail = onIt[1];
            onCord = new[] { new GameObject("Left hand on the trap's cord").transform, new GameObject("Right hand on the trap's cord").transform };
            cordLeft = new HandHold(onCord[0], Vector3.zero, Vector3.back, Vector3.left, 0.004f); // thumb up the cord, towards the body
            cordRight = new HandHold(onCord[1], Vector3.zero, Vector3.back, Vector3.right, 0.004f);
            palm = new GameObject("Right hand on the minnows").transform;
            gather = HandHold.Gather(palm);
            foreach (var h in new[] { onIt[0], onIt[1], underTail, underMouth, rim, cordLeft, cordRight, gather }) h.Tucked = true;
            fell = new Vector3[5];
            minnows = new Transform[5];
            var fish = camper.roasts is { Length: > 0 } ? Camper.RoastFor(camper.roasts, Minnow) : default;
            if (fish.shape) { var size = fish.shape.bounds.size; small = 0.09f / Mathf.Max(size.x, size.y, size.z); } // as long as a finger, whatever the picture of it is
            for (int i = 0; i < minnows.Length; i++)
            {
                var m = minnows[i] = new GameObject("Minnow in the trap", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                m.SetParent(look, false);
                if (fish.shape) { m.GetComponent<MeshFilter>().sharedMesh = fish.shape; m.GetComponent<MeshRenderer>().sharedMaterial = fish.skin; }
                m.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (fish.shape) Camper.Paint(new MaterialPropertyBlock(), m.GetComponent<MeshRenderer>(), new CookingSim(0.03f), fish.shape.bounds, fish.spine, default, null); // raw and wet: without it they were roasted
                Home(m, i);
                m.localScale = Vector3.one * small;
                m.gameObject.SetActive(false);
            }
        }
        if (!cord)
        {
            // Two stones inside hold it on the bed; a cord from the tail to a peg on the bank, which one takes hold of to lift it, and finds it by.
            stones = new GameObject("Stones in the trap").transform;
            stones.SetParent(look, false);
            var stone = Array.Find(camper.fire.GetComponentsInChildren<MeshFilter>(true), f => f.name.ToLower().Contains("stone"));
            for (int i = 0; i < 2 && stone; i++)
            {
                var st = Instantiate(stone.gameObject, stones).transform;
                foreach (var c in st.GetComponentsInChildren<Collider>()) Destroy(c);
                st.localPosition = new Vector3(0.02f * (i * 2 - 1), 0.03f, 0.32f + 0.12f * i);
                st.localRotation = Quaternion.Euler(10, 70 * i, 0);
                st.localScale = Vector3.one * 0.32f / Mathf.Max(0.05f, stone.sharedMesh ? stone.sharedMesh.bounds.size.magnitude : 1);
            }
            cord = new GameObject("Cord to the bank").AddComponent<LineRenderer>();
            (cord.positionCount, cord.widthMultiplier, cord.numCapVertices, cord.shadowCastingMode) = (Points, 0.009f, 0, UnityEngine.Rendering.ShadowCastingMode.Off);
            cord.sharedMaterial = TryGetComponent<Anchoring>(out var anchor) && anchor.rope ? Anchoring.InWater(anchor.rope) : dryWood; // pale hemp, seen at dusk
            Anchoring.Twist(cord);
            var fork = GetComponent<Rests>() ? GetComponent<Rests>().fork : null;
            peg = fork ? Instantiate(fork).transform : new GameObject("Peg").transform;
            peg.name = "Peg of the trap's cord";
            peg.localScale *= 0.55f;
            foreach (var c in peg.GetComponentsInChildren<Collider>()) c.enabled = false;
            if (fork && GetComponent<Rests>().grey) foreach (var r in peg.GetComponentsInChildren<Renderer>()) r.sharedMaterials = Array.ConvertAll(r.sharedMaterials, _ => GetComponent<Rests>().grey); // old wood, not fresh from the knife
        }
        look.gameObject.SetActive(true);
        if (s.where == 0)
        {
            // Beside the fire, on the ground where the making was done, mouth to the water.
            var f = camper.fire.transform.position + new Vector3(0.9f, 0, -0.6f);
            look.SetPositionAndRotation(Ground(f), Quaternion.Euler(0, 200, 0));
        }
        else if (s.where == 2) look.SetPositionAndRotation(s.at, Quaternion.Euler(0, s.yaw, 0));
        bool laid = s.where == 2;
        cord.gameObject.SetActive(laid); peg.gameObject.SetActive(laid);
        if (laid)
        {
            Stake();
            Cord(0);
        }
        Wet(laid || damp && s.where == 1);
        Sheen();
    }

    /// The stick's origin is its crotch: a hand's height over the ground.
    void Stake() => peg.SetPositionAndRotation(s.bank + Vector3.up * 0.2f, Quaternion.Euler(6, 40, -8));
    const int Points = 40;
    Vector3 Tie => look.TransformPoint(0, Axis, Long);
    /// The cord from the tail to the peg: slack along bed and bank, or as far as it is `drawn` taut to the hands and slack from there.
    void Cord(float drawn)
    {
        Vector3 from = Tie, to = s.bank + Vector3.up * 0.17f, hand = drawn > 0 ? Near : to;
        var aside = Vector3.Cross(Vector3.up, Flat(to - from)).normalized;
        for (int i = 0; i < Points; i++)
        {
            Vector3 Along(Vector3 a, float k)
            {
                var at = Vector3.Lerp(a, to, k) + aside * (0.07f * Mathf.Sin(k * 9) * Mathf.Sin(Mathf.PI * k));
                float low = Bottom(at) + (Deep(at) > 0 ? 0.02f : 0.08f); // on top of the pebbles, not among them
                at.y = k > 0.93f ? Mathf.Lerp(low, to.y, (k - 0.93f) / 0.07f) : Mathf.Lerp(Mathf.Max(a.y, low), low, Ease(0, 0.2f, k));
                return at;
            }
            var lies = Along(from, i / (Points - 1f));
            const int taut = 6;
            cord.SetPosition(i, drawn <= 0 ? lies : Vector3.Lerp(lies, i <= taut ? Vector3.Lerp(from, hand, i / (float)taut) : Along(hand, (i - taut) / (Points - 1f - taut)), drawn));
        }
    }
    /// Where the drawing hand ends: low before the body, a little to the right.
    Vector3 Near => eye.position + Quaternion.LookRotation(way) * new Vector3(0.07f, -0.62f, 0.22f);

    /// The bed or the ground, whichever lies higher.
    float Bottom(Vector3 p) => Brook.Bed(new Vector2(p.x, p.z), out float y) ? Mathf.Max(y, Ground(p).y) : Ground(p).y;
    /// Metres of water there, 0 on dry ground.
    float Deep(Vector3 p) { p.y = Bottom(p); float level = Brook.Level(p + Vector3.up * 0.05f); return float.IsNaN(level) ? 0 : Mathf.Max(0, level - p.y); }
    /// The first dry ground from the trap towards the player.
    Vector3 Shore(Vector3 trap)
    {
        for (float d = 0; d < 4; d += 0.05f) if (Deep(trap - way * d) < 0.02f) { trap -= way * d; break; } else if (d > 3.9f) trap -= way;
        trap.y = Bottom(trap);
        return trap;
    }
    /// The eyes so far on their way from where one stands to `at`; the feet stay.
    void Eyes(Vector3 at, float k) => eye.position = Vector3.Lerp(transform.TransformPoint(Vector3.up * Camper.Standing), at, k);
    void Gaze(Vector3 at, float dt) => walker.Toward(at - eye.position, (1 - Mathf.Exp(-6 * dt)) * Settings.HeadMovement);
    void Splash(Vector3 at, int drops) => (rings ??= FindAnyObjectByType<Wildlife>()?.Get<Rings>())?.Spray(at, drops, 0.5f);

    // On the bottom of the body past the funnel's throat.
    static void Home(Transform m, int i) => m.SetLocalPositionAndRotation(new Vector3(0.03f * Mathf.Sin(i * 2.3f), 0.025f + 0.01f * i, 0.3f + 0.04f * i), Quaternion.Euler(0, 180 + 25 * Mathf.Sin(i * 1.7f), 90));

    // Wet willow is darker and smoother; dry by the fire it is the stick's own colour. Swapped only when it changes.
    void Wet(bool soaked)
    {
        var want = soaked ? wetWood : dryWood;
        if (!want) return;
        foreach (var r in look.GetComponentsInChildren<Renderer>(true))
            if (r.sharedMaterial != want && (r.sharedMaterial == dryWood || r.sharedMaterial == wetWood)) r.sharedMaterial = want;
    }

    /// Wet willow shines in the air only: under water there is no sky for it to mirror, and with its gloss the trap lay there white as frost.
    void Sheen()
    {
        if (!wetWood) return;
        var middle = look.TransformPoint(0, Axis, Long / 2);
        float level = Brook.Level(middle), dry = float.IsNaN(level) ? 1 : 1 - Mathf.InverseLerp(0, 0.12f, level - middle.y);
        if (Mathf.Abs(dry - sheen) < 0.02f) return;
        sheen = dry;
        wetWood.SetFloat("_SmoothnessRemapMin", 0.45f * dry); wetWood.SetFloat("_SmoothnessRemapMax", 0.75f * dry);
    }

    Vector3 Ground(Vector3 p) => new(p.x, camper.ground.SampleHeight(p) + camper.ground.transform.position.y, p.z);
    static Vector3 Flat(Vector3 v) => new(v.x, 0, v.z);

    /// Where it may lie: in the brook's water near the middle of the deep bend or of the last pool, not on the sand of the noon fish's lie, nor in the fall.
    bool Water(out Vector3 at, out float yaw)
    {
        (at, yaw) = (default, 0);
        // Down the look to the bed itself: what a ray hits is the water's skin, short of the place one sees.
        var p = eye.position;
        for (float d = 0.5f; d < 5 && p.y > Bottom(p); d += 0.05f) p = eye.position + eye.forward * d;
        var near = Vector2.zero; float best = 1e9f; Vector2 along = Vector2.up;
        foreach (int i in new[] { Brook.Bend, Brook.Last })
        {
            if (Brook.Down == null || i >= Brook.Down.Length) continue;
            var k = Brook.Down[i];
            float d = (new Vector2(p.x, p.z) - k.at).sqrMagnitude;
            if (d < best) (best, near, along) = (d, k.at, k.along);
        }
        (Why, Words) = ("", "");
        if (best > 6 * 6) { Why = $"{Mathf.Sqrt(best):0.0} m from the bend or the last pool"; Words = ""; return false; }
        if ((new Vector2(p.x, p.z) - new Vector2(1013.94f, -49.29f)).sqrMagnitude < 3 * 3) { Why = "the noon fish's sand"; Words = "여기는 한낮 고기가 머무는 모래다. 옆으로 비켜 굽이의 느린 물을 보세요"; return false; } // the noon fish's sand (StreamBuilder.Lie)
        float bed = Bottom(p), level = Brook.Level(new Vector3(p.x, bed + 0.05f, p.z)); // NaN for a point above the water
        if (float.IsNaN(level)) { Why = "no water there"; Words = "물이 아니다. 개울 굽이나 마지막 웅덩이의 물속 바닥을 보고 E로 담그세요"; return false; }
        if (level - bed is < 0.3f or > 1.0f) { Why = $"{level - bed:0.00} m of water"; Words = level - bed < 0.3f ? "여기는 너무 얕다. 물가에서 두세 걸음 앞, 물빛이 짙어지는 곳을 보고 E로 담그세요" : "여기는 너무 깊다. 기슭 쪽으로 조금 가까이, 바닥 돌이 보이는 곳을 보고 E로 담그세요"; return false; } // laid on the bed in some half a metre of water, not where it would stand dry or out of reach
        if (Flat(p - transform.position).sqrMagnitude > 3.2f * 3.2f) { Why = $"{Flat(p - transform.position).magnitude:0.0} m off"; Words = "너무 멀다. 물가로 더 다가가 바닥 돌이 보이는 곳을 보고 E로 담그세요"; return false; }
        at = new Vector3(p.x, bed, p.z);
        yaw = Mathf.Atan2(-along.x, -along.y) * Mathf.Rad2Deg; // its mouth downstream: the small fish come up into it from below
        return true;
    }

    /// For the checks: laid there at that hour, and lifted now.
    public void Place(Vector3 at, float yaw, double laid, bool lured, int seed, Vector3 bank) { s = new TrapDice.State { where = 2, at = at, yaw = yaw, laid = laid, lured = lured, seed = seed, bank = bank }; Show(); }
    public void LiftNow() => Lift();
    /// F by the fire: into the arms.
    public void TakeUp()
    {
        (s.where, grip, damp) = (1, null, false);
        // Its tail to the side that will lie upstream from this bank: so it is laid as it is carried.
        if (Brook.Down is { } nodes && Brook.Bend < nodes.Length)
        {
            var k = nodes[Brook.Bend];
            tailLeft = Leftward(new Vector3(-k.along.x, 0, -k.along.y), new Vector3(k.at.x, 0, k.at.y) - transform.position);
        }
        Show();
    }
    /// Just woven (Making): up in both arms before the eyes for a moment, then it lies by the fire and is shown there. False once it does.
    public bool Present(float dt, float since)
    {
        if (!look || s.where != 0) return false;
        if (since > Woven + 0.4f) { InHand(false); grip = null; Show(); Glow.Show(look, Glow.Warm, 12); return false; }
        if (since <= dt) { grip = null; InHand(true); }
        Arms();
        (grip ??= new Grip(look, eye, 0.001f)).Hold(dt, Weaving.Before + Vector3.down * (0.5f * Mathf.SmoothStep(0, 1, (since - Woven) / 0.4f)), Weaving.Across, 0.5f); // where the last withy was laid
        return true;
    }
    /// In the light of what is held (Bounce), as it was while it was woven, or by night it went black at the last withy. Not the minnows: they have a paint of their own.
    void InHand(bool held)
    {
        foreach (var r in look.GetComponentsInChildren<MeshRenderer>(true)) if (r.name.Contains("LOD")) if (held) Bounce.On(r); else Bounce.Off(r);
    }
    public const float Woven = 2.2f; // s
    /// While its like is still in the hands (Weaving).
    public void Aside(bool held) { if (look && s.where == 0) look.gameObject.SetActive(!held && Gear.Level(Gear.Thing.Trap) > 0); }
    public Vector3 At => look ? look.position : camper.fire.transform.position;

    void Lift()
    {
        (act, t, grip, sprayed, gathering) = (Act.Lift, 0, null, false, false);
        caught = TrapDice.Caught(s.seed, s.laid, Save.Clock(), s.lured);
        way = Flat(s.at - transform.position).normalized;
        edge = Shore(s.at);
        crouch = Low(edge - way * 0.3f);
        kneel = Low(edge - way * 0.85f); // back from the water, so that the fish fall on dry stones
        tailFrom = s.at + Quaternion.Euler(0, s.yaw, 0) * new Vector3(0, 0, Long);
        tailTo = edge + way * 0.22f;
        strokes = Mathf.Max(2, Mathf.RoundToInt(Flat(tailFrom - tailTo).magnitude / 0.3f));
        walker.Seated = true; // the feet stay
    }
    Vector3 Low(Vector3 over) { over.y = Bottom(over) + 0.95f; return over; }

    // --- the hands

    bool Free => camper.HandsFree && !camper.Seated && !(angler && (angler.Thrown || angler.Engaged));
    bool Looked(float within) => look && look.gameObject.activeSelf && Flat(look.position - eye.position).sqrMagnitude < within * within && Vector3.Angle(eye.forward, look.position - eye.position) < 30;

    public string Aside(CampSpot looked) => !Free || act != Act.None ? "" : s.where == 0 && Looked(2.2f) ? "   F  통발 들기" : "";

    public override string Offer(CampSpot looked)
    {
        if (act != Act.None) return "";
        if (s.where == 1) return Water(out _, out _) ? (pouch && pouch.Count(Food.Scrap) > 0 ? "E  통발 담그기(생선 조각을 미끼로)" : "E  통발 담그기") : Words != "" ? Words : "개울 굽이나 마지막 웅덩이의 느린 물을 보고 E로 담그세요";
        if (s.where == 2 && Free && Looked(3.5f)) return Ready ? "E  통발 걷기" : "통발이 물에 잠겨 있다. 하룻밤 지나 걷으면 고기가 들어 있다";
        return "";
    }

    public override void Use(CampSpot looked)
    {
        if (act != Act.None) return;
        if (s.where == 1 && Water(out var at, out var yaw))
        {
            s.lured = pouch && pouch.Spend(Food.Scrap);
            way = Flat(at - transform.position).normalized;
            edge = Shore(at);
            (s.at, s.laid, s.bank, act, t, sprayed, damp) = (at, Save.Clock(), edge - way * 0.35f, Act.Lay, 0, false, true);
            s.bank.y = Bottom(s.bank);
            // Across the view as it lies in the arms, and as far along the stream as the hands can turn it without letting go. Turned end for end, the wrists would have to turn too.
            float across = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg + (tailLeft ? -90 : 90), off = Mathf.DeltaAngle(across, yaw);
            yaw = across + Mathf.Clamp(Mathf.Abs(off) > 90 ? Mathf.DeltaAngle(across, yaw + 180) : off, -20, 20);
            s.yaw = yaw;
            var over = at + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0, 0.3f) - way * 0.42f;
            over.y = Mathf.Max(Bottom(over) + 0.95f, at.y + Deep(at) + 0.45f);
            (crouch, from) = (over, new Pose(look.position, look.rotation));
            walker.Seated = true;
            return;
        }
        if (s.where == 2 && Ready && Free && Looked(3.5f)) Lift();
    }

    public override void Tick(float dt, Press press)
    {
        t += dt;
        if (act == Act.None)
        {
            if (Aside(press.spot) != "" && !(pouch && pouch.Open) && Controls.Pressed(UnityEngine.InputSystem.Key.F)) TakeUp();
            if (s.where == 1) Carry(dt);
            return;
        }
        if (walker.Pitch > Steepest) walker.Pitch = Mathf.MoveTowards(walker.Pitch, Steepest, 120 * dt);
        Sheen();
        if (act == Act.Lay) Lay(dt); else if (act == Act.Lift) Haul(dt); else { Carry(dt); Up(); }
    }

    /// The left hand's and the right one's place under it as it lies in the arms.
    void Arms(float rolled = 0)
    {
        onIt[1].Closed = 1;
        var (left, right) = tailLeft ? (underTail, underMouth) : (onIt[0], onIt[1]);
        left.Rolled = right.Rolled = rolled;
        (camper.Held[0], camper.Held[1]) = (left, right);
    }

    void Lay(float dt)
    {
        // One step in and down over the place; set down with both hands, as deep as they go; the stones in it take it down the rest.
        Eyes(crouch, Ease(0, In, t) * (1 - Ease(Sunk, Back, t)));
        var turn = Quaternion.Euler(0, s.yaw, 0);
        var middle = turn * new Vector3(0, 0, 0.3f);
        var past = s.at + middle + way * 0.55f; // looking straight down one saw where the sleeves end
        past.y = Mathf.Max(past.y, crouch.y - 1.1f);
        if (t < Sunk) Gaze(past, dt);
        var held = eye.position + Quaternion.LookRotation(way) * new Vector3(0, -0.55f, 0.42f) - middle; // no farther than the arms are long, or the shoulders come into the view after them
        var deep = s.at; deep.y = Mathf.Max(s.at.y, crouch.y - 0.62f);
        // It turns about its middle.
        float k = Ease(0, In, t);
        var turned = Quaternion.Slerp(from.rotation, turn, k);
        var half = new Vector3(0, 0, 0.3f);
        var inAir = Vector3.Lerp(from.position + from.rotation * half, held + middle, k) - turned * half;
        var at = Vector3.Lerp(Vector3.Lerp(inAir, deep, Ease(In - 0.1f, Lowered, t)), s.at, Mathf.Pow(Mathf.InverseLerp(Lowered, Sunk, t), 1.5f));
        look.SetPositionAndRotation(at, turned);
        if (!sprayed && at.y < s.at.y + Deep(s.at)) { sprayed = true; Wet(true); Splash(at + middle, 3); }
        // Before it is down the hands begin to turn on edge, palms towards each other; Hands turns them on as they slip out.
        if (t < Lowered) Arms(45 * Mathf.Pow(Mathf.InverseLerp(Lowered - 0.24f, Lowered, t), 2));
        if (t > In) { cord.gameObject.SetActive(true); peg.gameObject.SetActive(true); Stake(); Cord(0); }
        if (t < Back) return;
        onIt[0].Rolled = onIt[1].Rolled = 0; // the lifting takes them up again
        walker.Seated = false;
        (s.where, act) = (2, Act.None);
        Show();
        Laid?.Invoke();
        if (Hint.First("trap laid")) Hint.Say("통발을 담갔다. 하룻밤 지나 아침에 걷으면 작은 고기가 들어 있을 것이다");
    }

    void Haul(float dt)
    {
        Wet(true);
        var ahead = Quaternion.LookRotation(way);
        float up = t - Hauled;
        if (up < 0)
        {
            Eyes(crouch, Ease(0, Kneels, t));
            if (t < Kneels) Gaze(edge + way * 0.45f, dt);
            // It comes as far as the drawing hand goes, sliding over the bed, and turns its tail to the cord.
            float stroke = Mathf.Max(0, t - Kneels) / Stroke, f = Mathf.SmoothStep(0, 1, stroke % 1), k = ((int)stroke + f) / strokes;
            var tailAt = Vector3.Lerp(tailFrom, tailTo, k);
            var toward = Vector3.Slerp(Quaternion.Euler(0, s.yaw, 0) * Vector3.forward, -way, Ease(0, 0.6f, k));
            var mouth = tailAt - toward * Long;
            (tailAt.y, mouth.y) = (Bottom(tailAt), Bottom(mouth));
            look.SetPositionAndRotation(mouth, Quaternion.LookRotation(tailAt - mouth));
            float taut = Ease(Kneels * 0.6f, Kneels, t), reach = Flat(tailFrom - tailTo).magnitude / strokes;
            Cord(taut);
            var line = Tie - Near;
            int drawing = 1 - (int)stroke % 2; // the right hand first
            for (int i = 0; i < 2; i++)
            {
                bool draws = i == drawing;
                float d = Mathf.Min(reach * (draws ? 1 - f : f), line.magnitude - 0.06f), off = draws || t < Kneels ? 0 : Mathf.Sin(Mathf.PI * (stroke % 1));
                var side = ahead * new Vector3(i * 2 - 1, 0, 0);
                onCord[i].SetPositionAndRotation(Near + line.normalized * d + side * (0.07f * off), Quaternion.LookRotation(line));
                var hold = i == 0 ? cordLeft : cordRight;
                hold.Elbow = ahead * new Vector3((i * 2 - 1) * 0.45f, -0.6f, -0.7f);
                (hold.Closed, hold.Empty) = (Mathf.Min(Mathf.InverseLerp(0.1f, Kneels, t), 1 - 0.25f * off), true);
            }
            (camper.Held[0], camper.Held[1]) = (cordLeft, cordRight);
            return;
        }
        // Taken up at the edge, streaming, and across the body, mouth to the left; then the tail goes down over the stones and what is in it slides out of the loosed end.
        if (!sprayed) { sprayed = true; Splash(Tie, 5); }
        int most = Mathf.Min(caught, minnows.Length);
        float tip = up - Raise - Seen, tipped = Ease(0, Tips, tip), picks = tip - (Tips * 0.7f + most * Slides + (most == 0 ? 0.9f : Lies));
        if (picks >= 0) { Gather(ahead, most, picks, dt); return; }
        Eyes(Vector3.Lerp(crouch, kneel, Ease(0, Raise, up)), 1);
        var spot = Low(kneel + way * 0.5f) + ahead * new Vector3(0.05f, 0, 0);
        if (up < Raise) Gaze(look.TransformPoint(0, Axis, 0.35f), dt); // with the trap as it comes up
        else if (up < Raise + Seen + Tips) Gaze(spot + Vector3.down * 0.6f, dt);
        (grip ??= new Grip(look, eye, Raise)).Hold(dt, Vector3.Lerp(new Vector3(-0.35f, -0.46f, 0.5f), new Vector3(-0.36f, -0.42f, 0.5f), tipped), Quaternion.Euler(0, 0, -47 * tipped) * Quaternion.Euler(0, 90, 0), 1);
        // Both hands keep the cord, low before the body, till the trap has come round to them; then the left goes to the rim and the right under the body.
        // As it tips the right hand opens under the tail and draws back: its sleeve lay over the very stones on which the fish fall.
        bool byCord = up < 0.6f;
        Cord(1 - Ease(0.6f, 0.85f, up));
        if (byCord)
        {
            var line = Tie - Near;
            int last = 1 - (strokes - 1) % 2; // the hand that drew last is the near one
            float reach = Flat(tailFrom - tailTo).magnitude / strokes;
            for (int i = 0; i < 2; i++) onCord[i].SetPositionAndRotation(Near + line.normalized * (i == last ? 0 : Mathf.Min(Mathf.Lerp(reach, 0.12f, Ease(0, 0.4f, up)), line.magnitude - 0.06f)), Quaternion.LookRotation(line));
        }
        tail.Closed = 1 - Mathf.InverseLerp(-0.1f, 0.45f, tip);
        (camper.Held[0], camper.Held[1]) = byCord ? (cordLeft, cordRight) : (rim, tip < 0.45f ? tail : null);
        for (int i = 0; i < minnows.Length; i++)
        {
            var m = minnows[i];
            float out_ = tip - Tips * 0.7f - i * Slides;
            m.gameObject.SetActive(i < most);
            if (i >= most || out_ < 0) continue;
            const float inside = 0.3f;
            if (out_ < inside)
            {
                Home(m, i);
                m.localPosition = Vector3.Lerp(m.localPosition, new Vector3(0, 0.1f, Long + 0.04f), out_ * out_ / (inside * inside));
                continue;
            }
            if (m.parent == look) { fell[i] = look.TransformPoint(0, 0.1f, Long + 0.04f); m.SetParent(null, true); }
            out_ -= inside;
            // Straight down, then in a few leaps towards the player, away from the right arm, each to a place of its own; there it lies on its side and quivers.
            var lies = fell[i] + ahead * new Vector3(0.055f * (i % 3 - 1) - 0.13f, 0, 0.045f * (i % 2) - 0.045f * (i / 3) - 0.07f); // one hand covers them
            var foot = fell[i];
            (lies.y, foot.y) = (Bottom(lies) + 0.02f, Bottom(foot) + 0.02f);
            float drop = Mathf.Sqrt(2 * Mathf.Max(0.02f, fell[i].y - foot.y) / 9.8f), k = Mathf.Min(1, out_ / drop), after = Mathf.Max(0, out_ - drop), leap = Mathf.Min(1, after / 0.7f), still = 1 - leap;
            var at = Vector3.Lerp(Vector3.Lerp(fell[i], foot, k * k), lies, leap * (2 - leap));
            float quiver = Mathf.Sin(after * 26) * (0.6f * still + (Mathf.Sin(after * 5 + i * 2) > 0.6f ? 0.25f : 0));
            at.y += 0.05f * still * Mathf.Abs(Mathf.Sin(leap * Mathf.PI * 3)) + 0.012f * Mathf.Abs(quiver);
            Mark(m);
            m.SetPositionAndRotation(at, Quaternion.Euler(12 * quiver, ahead.eulerAngles.y + 130 + 25 * Mathf.Sin(i * 2.1f) + 150 * still * still * (i % 2 * 2 - 1) + 16 * quiver, 90));
        }
    }

    /// Silver on wet stones: nobody found them within two seconds.
    static void Mark(Transform minnow) => Glow.Show(minnow.GetComponent<MeshRenderer>(), Glow.Warm, 0.2f);

    /// The tail left on the stones and the rim in the left hand, the right one takes the fish up in one reach and brings them to the bag at the hip.
    void Gather(Quaternion ahead, int n, float p, float dt)
    {
        float seconds = n > 0 ? Gathers : 0;
        if (!gathering)
        {
            gathering = true;
            heap = Vector3.zero;
            for (int i = 0; i < n; i++) heap += (fell[i] = minnows[i].position) / n;
        }
        if (p < seconds)
        {
            Eyes(kneel + Vector3.down * (0.36f * Ease(0, 0.5f, p) * (1 - Ease(0.8f, Gathers, p))), 1);
            if (p < 0.7f) Gaze(heap + way * 0.1f, dt);
            float lifts = Ease(0.8f, Gathers, p);
            palm.SetPositionAndRotation(Vector3.Lerp(heap + Vector3.up * 0.025f, eye.position + ahead * new Vector3(0.3f, -0.6f, -0.01f), lifts), ahead * Quaternion.Euler(40 + 20 * lifts, -40 + 25 * lifts, 0));
            (gather.Closed, gather.Empty) = (p < 0.5f ? 1.5f * p : Mathf.Lerp(0.75f, 1, (p - 0.5f) / 0.25f), true);
            for (int i = 0; i < n; i++)
            {
                var m = minnows[i];
                float k = Ease(0.52f, 0.78f, p);
                if (p < 0.5f) Mark(m);
                var inHand = palm.TransformPoint(0.021f * (i % 3) + 0.01f * (i / 3), -0.017f * (i / 3), 0.008f * (i % 3 - 1)); // side by side under the fingers, along them
                m.SetPositionAndRotation(Vector3.Lerp(fell[i], inHand, k), Quaternion.Slerp(m.rotation, palm.rotation * Quaternion.Euler(0, 180 + 5 * (i % 3 - 1), 90), k));
            }
            (camper.Held[0], camper.Held[1]) = (rim, gather);
            Cord(0);
            return;
        }
        foreach (var m in minnows) { m.SetParent(look, false); m.localScale = Vector3.one * small; m.gameObject.SetActive(false); }
        for (int i = 0; i < caught; i++) camper.GiveFish(0.02f + 0.01f * ((s.seed + i) % 3), Minnow);
        Hint.Say(caught == 0 ? "통발이 비었다. 다음에는 생선 조각을 넣어 보자" : caught == 1 ? "통발에 피라미 한 마리가 들었다. 모닥불에서 구울 수 있다" : $"통발에 피라미 {caught}마리가 들었다. 모닥불에서 굽거나 냄비에 넣을 수 있다");
        if (Save.Open) Diary.Saw("trap " + caught, Save.Clock());
        rim.Empty = true;
        (s.where, s.lured, act, t, grip, tailLeft, gathering) = (1, false, Act.Rise, 0, null, false, false);
        Show();
        Carry(dt); // no frame without a hold: the hands leapt to the next
    }

    /// Up again, the trap in both arms.
    void Up()
    {
        Eyes(kneel, 1 - Ease(0, Rises, t));
        if (t < Rises) return;
        walker.Seated = false;
        act = Act.None;
        Lifted?.Invoke();
    }

    /// Whether what points along `tail` points to the left of one who looks along `view`.
    static bool Leftward(Vector3 tail, Vector3 view) => Vector3.Dot(tail, Vector3.Cross(Vector3.up, view)) < 0;

    void Carry(float dt)
    {
        Arms();
        if (act == Act.Rise && t < 0.55f) camper.Held[0] = rim; // till the right hand has it again
        (grip ??= new Grip(look, eye, 0.6f)).Hold(dt, new Vector3(tailLeft ? 0.3f : -0.3f, -0.52f, 0.42f), Quaternion.Euler(0, tailLeft ? -90 : 90, 0), 0.7f);
    }
}
