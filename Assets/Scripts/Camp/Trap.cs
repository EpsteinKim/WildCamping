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
    MaterialPropertyBlock wet;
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
            var wood = camper.stickShape ? camper.stickShape.GetComponentInChildren<Renderer>(true).sharedMaterial : null; // the willow of the peeled stick: no material of its own
            foreach (var r in look.GetComponentsInChildren<Renderer>()) { if (wood) r.sharedMaterial = wood; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            foreach (var c in look.GetComponentsInChildren<Collider>()) c.enabled = false;
            var lods = look.GetComponent<LODGroup>(); // the import makes one of the _LOD names
            var parts = look.GetComponentsInChildren<Renderer>();
            Renderer Part(string n) => Array.Find(parts, r => r.name.Contains(n));
            if (!lods && Part("LOD0") && Part("LOD1") && Part("LOD2")) (lods = look.gameObject.AddComponent<LODGroup>()).
                SetLODs(new[] { new LOD(0.12f, new[] { Part("LOD0") }), new LOD(0.04f, new[] { Part("LOD1") }), new LOD(0.008f, new[] { Part("LOD2") }) });
            HandHold Side(Vector3 out_) => new(look, out_ * 0.11f + new Vector3(0, 0.11f, 0.3f), Vector3.up, out_, 0.05f) { Closed = 0.6f };
            onIt = new[] { Side(Vector3.left), Side(Vector3.right) };
            minnows = new Transform[5];
            var small = camper.roasts is { Length: > 0 } ? Camper.RoastFor(camper.roasts, Minnow) : default;
            for (int i = 0; i < minnows.Length; i++)
            {
                var m = new GameObject("Minnow in the trap", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                m.SetParent(look, false);
                if (small.shape) { m.GetComponent<MeshFilter>().sharedMesh = small.shape; m.GetComponent<MeshRenderer>().sharedMaterial = small.skin; }
                m.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                m.localPosition = new Vector3(0.03f * Mathf.Sin(i * 2.3f), 0.025f + 0.01f * i, 0.26f + 0.035f * i); // gathered on the bottom just past the funnel's throat, where one sees them through it
                m.localRotation = Quaternion.Euler(0, 180 + 25 * Mathf.Sin(i * 1.7f), 90);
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
        Wet(laid ? 0.55f : 1);
    }

    // Wet willow is darker; dry by the fire it is the stick's own colour.
    void Wet(float shade)
    {
        wet ??= new MaterialPropertyBlock();
        foreach (var r in look.GetComponentsInChildren<Renderer>())
        {
            if (r is LineRenderer || r.transform.IsChildOf(stones) || Array.Exists(minnows, m => m && r.transform == m)) continue;
            r.GetPropertyBlock(wet); wet.SetColor("_BaseColor", new Color(shade, shade * 0.96f, shade * 0.92f, 1)); r.SetPropertyBlock(wet);
        }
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
        if (best > 6 * 6) return false;
        if ((new Vector2(p.x, p.z) - new Vector2(1013.94f, -49.29f)).sqrMagnitude < 3 * 3) return false; // the noon fish's sand (StreamBuilder.Lie)
        float level = Brook.Level(p + Vector3.up * 0.5f);
        if (float.IsNaN(level)) return false;
        float bed = Ground(p).y;
        if (level - bed is < 0.3f or > 1.0f) return false; // laid on the bed in some half a metre of water, not where it would stand dry or out of reach
        at = new Vector3(p.x, bed, p.z);
        yaw = Mathf.Atan2(-along.x, -along.y) * Mathf.Rad2Deg; // its mouth downstream: the small fish come up into it from below
        return true;
    }

    /// For the checks: laid there at that hour, and lifted now.
    public void Place(Vector3 at, float yaw, double laid, bool lured, int seed, Vector3 bank) { s = new TrapDice.State { where = 2, at = at, yaw = yaw, laid = laid, lured = lured, seed = seed, bank = bank }; Show(); }
    public void LiftNow() => (act, t, grip) = (Act.Lift, 0, null);

    // --- the hands

    bool Free => camper.HandsFree && !camper.Seated && !(angler && (angler.Thrown || angler.Engaged));
    bool Looked(float within) => look && look.gameObject.activeSelf && Flat(look.position - eye.position).sqrMagnitude < within * within && Vector3.Angle(eye.forward, look.position - eye.position) < 30;

    public string Aside(CampSpot looked) => !Free || act != Act.None ? "" : s.where == 0 && Looked(2.2f) ? "   F  통발 들기" : "";

    public override string Offer(CampSpot looked)
    {
        if (act != Act.None) return "";
        if (s.where == 1) return Water(out _, out _) ? (pouch && pouch.Count(Food.Scrap) > 0 ? "E  통발 담그기(생선 조각을 미끼로)" : "E  통발 담그기") : "개울 굽이나 마지막 웅덩이의 느린 물을 보고 E로 담그세요";
        if (s.where == 2 && Free && Looked(2.5f)) return Ready ? "E  통발 걷기" : "통발이 물에 잠겨 있다. 하룻밤 지나 걷으면 고기가 들어 있다";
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
        if (s.where == 2 && Ready && Free && Looked(2.5f)) (act, t) = (Act.Lift, 0);
    }

    public override void Tick(float dt, Press press)
    {
        t += dt;
        if (act == Act.None)
        {
            if (Aside(press.spot) != "" && !(pouch && pouch.Open) && Controls.Pressed(UnityEngine.InputSystem.Key.F)) { s.where = 1; grip = null; Show(); }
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
        // Lifted: up out of the water, streaming, held before the eyes a moment so one sees in.
        int n = TrapDice.Caught(s.seed, s.laid, Save.Clock(), s.lured);
        if (minnows != null) for (int i = 0; i < minnows.Length; i++) if (minnows[i]) minnows[i].gameObject.SetActive(i < n);
        Wet(0.55f);
        if (cord) cord.gameObject.SetActive(false);
        if (t < 0.7f)
        {
            // Drawn in by the cord, tail first, up out of the water streaming.
            float k = Mathf.SmoothStep(0, 1, t / 0.7f);
            look.position = Vector3.Lerp(s.at, s.bank + Vector3.up * 0.35f, k);
            return;
        }
        if (peg) peg.gameObject.SetActive(false);
        // Held up before the eyes, its mouth to them: one looks in.
        (grip ??= new Grip(look, eye, 0.5f)).Hold(dt, new Vector3(0.02f, -0.1f, 0.36f), Quaternion.Euler(12, 0, 0), 0.4f); // tail tipped down a little: the eye looks through the throat onto the fish on the bottom
        if (t < Hold + 1.6f) return;
        for (int i = 0; i < n; i++) camper.GiveFish(0.02f + 0.01f * ((s.seed + i) % 3), Minnow);
        if (minnows != null) foreach (var m in minnows) if (m) m.gameObject.SetActive(false);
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
