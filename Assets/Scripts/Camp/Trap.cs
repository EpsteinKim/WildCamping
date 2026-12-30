using System;
using UnityEngine;

/// A woven willow trap (통발), made at the fire (Gear.Thing.Trap): carried to the brook in both arms with F, laid with E in slow water at the deep bend or
/// the last pool with its mouth downstream, a scrap of fish in it if the pouch has one; lifted with E after a night (five hours at least) it comes up
/// streaming with a few minnows, or none. They go into the bag as fish to roast or for the pot. How many is settled by its own dice from the trap's seed
/// and the hour it was laid, so loading again does not change it; nothing of where, when or how hard fish bite is touched.
public class Trap : Chore
{
    const float Hold = 1.0f; // s to lift or lay it
    public const string Minnow = "피라미";

    TrapDice.State s;
    enum Act { None, Lay, Lift }
    Act act;
    float t;
    Transform look;
    Transform[] minnows;
    Transform peg, stones;
    LineRenderer cord;
    Material dryWood, wetWood;
    HandHold rim, tail, cordLeft, cordRight;
    Transform[] onCord;
    Vector3[] fell;
    int caught;
    bool sprayed;
    Rings rings;
    const float Draw = 1.2f, Up = 0.8f; // s: drawn in by the cord hand over hand, then taken up by rim and tail
    /// Why the last look at the water would not do, for the checks.
    public string Why { get; private set; }
    public TrapDice.State State => s;
    string Words = ""; // what the player reads when the water looked at will not do
    HandHold[] onIt;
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
    }
    void OnDestroy() => Gear.Changed -= Made;

    void Start() => Save.Part("trap", () => s, k =>
    {
        s = k;
        if (s.seed == 0) s.seed = 1 + (int)(Save.Clock() * 7919) % 99991;
        if (!float.IsFinite(s.at.x + s.at.y + s.at.z + s.yaw) || !camper.Within(s.at) || s.where is < 0 or > 2) s.where = 0;
        if (s.where == 1) s.where = 0; // saved in the arms, it waits by the fire
        Show();
    }, _ => default);

    void Made() { if (!this) { Gear.Changed -= Made; return; } if (Gear.Level(Gear.Thing.Trap) > 0) { if (s.seed == 0) s.seed = 1 + (int)(Save.Clock() * 7919) % 99991; Show(); } }

    // --- the thing itself

    void Show()
    {
        if (Gear.Level(Gear.Thing.Trap) <= 0) { if (look) look.gameObject.SetActive(false); return; }
        if (!look)
        {
            var shape = Resources.Load<GameObject>("trap");
            look = (shape ? Instantiate(shape) : GameObject.CreatePrimitive(PrimitiveType.Cylinder)).transform;
            look.name = "Willow trap";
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
            foreach (var r in look.GetComponentsInChildren<Renderer>()) { if (dryWood) r.sharedMaterial = dryWood; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            foreach (var c in look.GetComponentsInChildren<Collider>()) c.enabled = false;
            var lods = look.GetComponent<LODGroup>(); // the import makes one of the _LOD names
            var parts = look.GetComponentsInChildren<Renderer>();
            Renderer Part(string n) => Array.Find(parts, r => r.name.Contains(n));
            if (!lods && Part("LOD0") && Part("LOD1") && Part("LOD2")) (lods = look.gameObject.AddComponent<LODGroup>()).
                SetLODs(new[] { new LOD(0.12f, new[] { Part("LOD0") }), new LOD(0.04f, new[] { Part("LOD1") }), new LOD(0.008f, new[] { Part("LOD2") }) });
            HandHold Side(Vector3 out_) => new(look, out_ * 0.11f + new Vector3(0, 0.11f, 0.3f), Vector3.up, out_, 0.05f) { Closed = 0.6f };
            onIt = new[] { Side(Vector3.left), Side(Vector3.right) };
            // Lifted: the left hand round the plaited rim at its top, the right palm up under the tail, over its tie.
            rim = new HandHold(look, new Vector3(0, 0.235f, 0.03f), Vector3.right, Vector3.up, 0.009f) { Closed = 1 };
            tail = new HandHold(look, new Vector3(0, 0.085f, 0.6f), Vector3.right, true) { Closed = 0.4f };
            onCord = new[] { new GameObject("Left hand on the trap's cord").transform, new GameObject("Right hand on the trap's cord").transform };
            cordLeft = new HandHold(onCord[0], Vector3.zero, Vector3.forward, Vector3.up, 0.003f);
            cordRight = new HandHold(onCord[1], Vector3.zero, Vector3.forward, Vector3.up, 0.003f);
            fell = new Vector3[5];
            minnows = new Transform[5];
            var small = camper.roasts is { Length: > 0 } ? Camper.RoastFor(camper.roasts, Minnow) : default;
            for (int i = 0; i < minnows.Length; i++)
            {
                var m = new GameObject("Minnow in the trap", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                m.SetParent(look, false);
                if (small.shape) { m.GetComponent<MeshFilter>().sharedMesh = small.shape; m.GetComponent<MeshRenderer>().sharedMaterial = small.skin; }
                m.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Home(m, i);
                m.localScale = Vector3.one * 0.45f;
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
            (cord.positionCount, cord.widthMultiplier, cord.numCapVertices, cord.shadowCastingMode) = (2, 0.005f, 0, UnityEngine.Rendering.ShadowCastingMode.Off);
            cord.sharedMaterial = look.GetComponentInChildren<Renderer>().sharedMaterial;
            var fork = GetComponent<Rests>() ? GetComponent<Rests>().fork : null;
            peg = fork ? Instantiate(fork).transform : new GameObject("Peg").transform;
            peg.name = "Peg of the trap's cord";
            peg.localScale *= 0.55f;
            foreach (var c in peg.GetComponentsInChildren<Collider>()) c.enabled = false;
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
            peg.SetPositionAndRotation(s.bank, Quaternion.identity);
            cord.SetPosition(0, look.TransformPoint(0, 0.04f, 0.7f));
            cord.SetPosition(1, s.bank + Vector3.up * 0.12f);
        }
        Wet(laid);
    }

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

    Vector3 Ground(Vector3 p) => new(p.x, camper.ground.SampleHeight(p) + camper.ground.transform.position.y, p.z);
    static Vector3 Flat(Vector3 v) => new(v.x, 0, v.z);

    /// Where it may lie: in the brook's water near the middle of the deep bend or of the last pool, not on the sand of the noon fish's lie, nor in the fall.
    bool Water(out Vector3 at, out float yaw)
    {
        (at, yaw) = (default, 0);
        if (!Physics.Raycast(eye.position, eye.forward, out var hit, 5, ~0, QueryTriggerInteraction.Ignore) && !camper.ground) return false;
        var p = hit.collider ? hit.point : eye.position + eye.forward * 3;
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
        // The ray may stop on the water's skin: the bed below it first, then the water just over the bed (Level is NaN for a point above the water).
        float bed = Brook.Bed(new Vector2(p.x, p.z), out float y) ? y : Ground(p).y;
        float level = Brook.Level(new Vector3(p.x, bed + 0.05f, p.z));
        if (float.IsNaN(level)) { Why = "no water there"; Words = "물이 아니다. 개울 굽이나 마지막 웅덩이의 물속 바닥을 보고 E로 담그세요"; return false; }
        if (level - bed is < 0.3f or > 1.0f) { Why = $"{level - bed:0.00} m of water"; Words = level - bed < 0.3f ? "여기는 너무 얕다. 물가에서 두세 걸음 앞, 물빛이 짙어지는 곳을 보고 E로 담그세요" : "여기는 너무 깊다. 기슭 쪽으로 조금 가까이, 바닥 돌이 보이는 곳을 보고 E로 담그세요"; return false; } // laid on the bed in some half a metre of water, not where it would stand dry or out of reach
        at = new Vector3(p.x, bed, p.z);
        yaw = Mathf.Atan2(-along.x, -along.y) * Mathf.Rad2Deg; // its mouth downstream: the small fish come up into it from below
        return true;
    }

    /// For the checks: laid there at that hour, and lifted now.
    public void Place(Vector3 at, float yaw, double laid, bool lured, int seed, Vector3 bank) { s = new TrapDice.State { where = 2, at = at, yaw = yaw, laid = laid, lured = lured, seed = seed, bank = bank }; Show(); }
    public void LiftNow() => Lift();
    /// F by the fire: into the arms.
    public void TakeUp() { s.where = 1; grip = null; Show(); }
    void Lift() { (act, t, grip, sprayed) = (Act.Lift, 0, null, false); caught = TrapDice.Caught(s.seed, s.laid, Save.Clock(), s.lured); }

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
            s.lured = pouch && pouch.Count(Food.Scrap) > 0 && pouch.Take(Food.Scrap);
            (s.at, s.yaw, s.laid, s.bank, act, t) = (at, yaw, Save.Clock(), Ground(transform.position + transform.forward * 0.6f), Act.Lay, 0);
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
        (camper.Held[0], camper.Held[1]) = (onIt[0], onIt[1]);
        if (act == Act.Lay)
        {
            float k = Mathf.SmoothStep(0, 1, t / Hold);
            look.SetPositionAndRotation(Vector3.Lerp(look.position, s.at, k), Quaternion.Slerp(look.rotation, Quaternion.Euler(0, s.yaw, 0), k));
            if (t < Hold) return;
            (s.where, act) = (2, Act.None);
            Show();
            Laid?.Invoke();
            if (Hint.First("trap laid")) Hint.Say("통발을 담갔다. 하룻밤 지나 아침에 걷으면 작은 고기가 들어 있을 것이다");
            return;
        }
        // Lifted. Drawn in by its cord hand over hand, tail first, up out of the water streaming; taken up by rim and tail; at the bank its tail is loosed and it is tipped, tail down, and what is in it slides out onto the stones.
        int n = caught;
        Wet(true);
        float yaw = eye.eulerAngles.y;
        var ahead = Quaternion.Euler(0, yaw, 0);
        var body = eye.position + ahead * new Vector3(0, -0.55f, 0.35f);
        if (t < Draw)
        {
            float k = Mathf.SmoothStep(0, 1, t / Draw);
            var end = body + ahead * new Vector3(0.05f, -0.15f, 0.45f); // where the tail comes to the hands
            var tailAt = Vector3.Lerp(s.at + Quaternion.Euler(0, s.yaw, 0) * new Vector3(0, 0.12f, 0.68f), end, k * 0.35f + 0.65f * k * k);
            var hang = Quaternion.Slerp(Quaternion.Euler(0, s.yaw, 0), Quaternion.LookRotation((body - tailAt).normalized + Vector3.up * 0.9f), k);
            look.SetPositionAndRotation(tailAt - hang * new Vector3(0, 0.12f, 0.68f), hang);
            float level = Brook.Level(tailAt);
            if (!sprayed && !float.IsNaN(level) && tailAt.y > level)
            {
                sprayed = true;
                (rings ??= FindAnyObjectByType<Wildlife>()?.Get<Rings>())?.Spray(tailAt, 4, 0.5f); // it breaks the surface streaming
            }
            cord.gameObject.SetActive(true);
            cord.SetPosition(0, tailAt); cord.SetPosition(1, body + ahead * new Vector3(0.1f, -0.2f, -0.1f)); // the drawn cord hangs in a loop by the knees
            var way = (tailAt - body).normalized;
            // Two strokes of each hand: the one reaching out takes the cord, the other draws it to the chest.
            float stroke = t / Draw * 4, f = stroke % 1;
            int pulling = (int)stroke % 2;
            for (int i = 0; i < 2; i++)
            {
                float d = i == pulling ? Mathf.Lerp(0.6f, 0.15f, f) : Mathf.Lerp(0.15f, 0.6f, f);
                onCord[i].SetPositionAndRotation(body + ahead * new Vector3(i == 0 ? -0.06f : 0.06f, 0, 0) + way * d, Quaternion.LookRotation(way));
            }
            (camper.Held[0], camper.Held[1]) = (cordLeft, cordRight);
            if (peg) peg.gameObject.SetActive(true);
            return;
        }
        cord.gameObject.SetActive(false);
        if (peg) peg.gameObject.SetActive(false);
        (camper.Held[0], camper.Held[1]) = (rim, tail);
        float tip = t - Draw - Up, tipping = Mathf.Clamp(1.5f + 0.25f * n, 1.5f, 2.5f);
        // Across the body, mouth to the left, tail to the right; then the tail goes down.
        var held = Quaternion.Euler(0, 0, -55 * Mathf.SmoothStep(0, 1, tip / 0.6f)) * Quaternion.Euler(0, 90, 0);
        (grip ??= new Grip(look, eye, Up)).Hold(dt, new Vector3(-0.32f, -0.36f, 0.55f), held, 0.8f);
        if (minnows != null)
            for (int i = 0; i < minnows.Length; i++)
            {
                var m = minnows[i];
                if (!m) continue;
                float out_ = tip - 0.6f - i * (tipping - 0.6f) / Mathf.Max(1, n);
                if (i >= n || out_ < 0) { m.gameObject.SetActive(i < n); if (m.parent != look) { m.SetParent(look, false); m.localScale = Vector3.one * 0.45f; Home(m, i); } continue; }
                if (m.parent == look) { fell[i] = look.TransformPoint(0, 0.1f, 0.72f); m.SetParent(null, true); }
                // Slid out of the loosed tail, it falls onto the stones and lies there flapping a moment.
                var ground = Brook.Bed(new Vector2(fell[i].x, fell[i].z), out float by) ? Mathf.Max(by, Ground(fell[i]).y) : Ground(fell[i]).y;
                var at = fell[i] + ahead * new Vector3(0.04f * i, 0, 0.03f * i) + Vector3.down * (4.9f * out_ * out_);
                at.y = Mathf.Max(at.y, ground + 0.012f);
                m.SetPositionAndRotation(at, Quaternion.Euler(0, yaw + 40 * i, 90 + 25 * Mathf.Sin(out_ * 20) * Mathf.Exp(-out_ * 3)));
            }
        if (tip < tipping + 0.4f) return;
        for (int i = 0; i < n; i++) camper.GiveFish(0.02f + 0.01f * ((s.seed + i) % 3), Minnow);
        if (minnows != null) foreach (var m in minnows) if (m) { m.SetParent(look, false); m.localScale = Vector3.one * 0.45f; Home(m, Array.IndexOf(minnows, m)); m.gameObject.SetActive(false); } // picked up into the bag
        Hint.Say(n == 0 ? "통발이 비었다. 다음에는 생선 조각을 넣어 보자" : n == 1 ? "통발에 피라미 한 마리가 들었다. 모닥불에서 구울 수 있다" : $"통발에 피라미 {n}마리가 들었다. 모닥불에서 굽거나 냄비에 넣을 수 있다");
        if (Save.Open) Diary.Saw("trap " + n, Save.Clock());
        (s.where, s.lured, act, grip) = (1, false, Act.None, null);
        Lifted?.Invoke();
    }

    void Carry(float dt)
    {
        (camper.Held[0], camper.Held[1]) = (onIt[0], onIt[1]);
        (grip ??= new Grip(look, eye, 0.6f)).Hold(dt, new Vector3(0, -0.45f, 0.45f), Quaternion.Euler(0, 90, 0), 0.7f);
    }
}
