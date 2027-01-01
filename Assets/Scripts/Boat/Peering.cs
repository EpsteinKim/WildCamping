using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// The box with a glass bottom (창경, Gear.Thing.Window), held over the side of the boat: with the face in it one sees the real bed, what grows and lies there and the fish that stand over it.
/// A bed looked at for a moment is written down (Beds) and stands in the notebook's drawing of the place (WaterPage). It only looks: nothing bites sooner or otherwise for it.
public class Peering : Chore
{
    enum Act { None, Stow, Down, Look, Up }

    const float Long = 2.9f, Back = 2.2f, Shuts = 0.8f, Opens = 0.9f; // s to take it up and put the face in, and to sit up again; shares of that at which the eyes shut and are under
    // m. As those of the east coast are: plain boards, wide at the water and narrow at the face, longer than wide. The heights in museums go from 15 to 48 cm.
    public const float Wide = 0.4f, High = 0.36f, Narrow = 0.66f; // Narrow: of the width, at the rim
    const float Loop = 0.05f; // how far the cord of a loop stands off the board: room for fingers
    const float Deep = 0.33f, Board = 0.019f;
    const float Under = 0.3f, Out = 0.97f; // m: of the eyes below the lake's level, and from the middle of the boat
    static readonly Vector3 Aboard = new(0.2f, -0.05f, 0.62f), Lap = new(0.16f, 0.4f, 0.4f), Bends = new(0.1f, -0.06f, 0.3f); // where it stands on the boards, on its way over the rail, and how far the eyes go down to it with the body; the boat's space
    const float Steady = 2.2f; // s the eyes rest on a bed before it is written down

    Rower rower;
    Angler angler;
    Boat boat;
    Transform box, ends;
    int built;
    GameObject pane;
    HandHold[] holds;
    Lids lids;
    Act act;
    float a, side = 1, rests, blind, said;
    Vector3 rested;
    Wildlife life;

    /// The eyes are under the water: no mark of the world above is drawn.
    public static bool Below { get; private set; }

    public override bool Busy => act != Act.None;
    public override string Down => "E로";

    void Awake() => (rower, angler) = (GetComponent<Rower>(), GetComponent<Angler>());

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        Awake();
        Gear.Changed -= Stand; Gear.Changed += Stand;
        Stand();
        Save.Part("beds", () => Beds.All, Beds.Restore);
    }

    void OnDestroy() { Gear.Changed -= Stand; Below = false; }

    // ---- the box

    /// It stands on the boards of the boat from the evening it is made.
    void Stand()
    {
        if (!this) { Gear.Changed -= Stand; return; } // of a world left behind
        int level = Gear.Level(Gear.Thing.Window);
        if (!boat) boat = rower ? rower.boat : null;
        if (level == built || !boat) return;
        if (box) Pot.Discard(box.gameObject);
        (box, built) = (null, level);
        if (level == 0) return;
        box = Made(level, boat.transform);
        pane = box.Find("Glass").gameObject; pane.SetActive(!Below);
        holds = new[] { Hold(-1), Hold(1) };
        HandHold Hold(int i) => new(box, new Vector3(i * (Wide / 2 + Loop) * Width(High * 0.72f), High * 0.72f - 0.012f, 0), Vector3.forward, new Vector3(i, 0.2f, 0), 0.0075f) { Turns = 150 }; // the fist turns in the loop: from above as it takes the box off the boards, from below and outside as it holds it before the chest
        for (int i = 0; i < 2; i++) { var fist = holds[i].Pose(2 * i - 1); fist.Bend[0, 0] += 10; fist.Bend[0, 1] += 25; fist.Bend[0, 2] += 25; } // the thumb over the fingers: as round a stick it stood up beside the box
        Rest();
    }

    void Rest() { if (box) box.SetLocalPositionAndRotation(Aboard, Quaternion.Euler(0, 12, 0)); }

    /// For the hands that make it (Making): the box as it is after that step, for the time of the work.
    public Transform Look(int level) { if (ends) Pot.Discard(ends.gameObject); ends = Made(level, transform); ends.gameObject.SetActive(false); return ends; }

    /// Four boards, a ledge all round the bottom with the pane on it in a bead of resin, two loops of rope; blacked inside and with leather round the rim after the second step. Its origin is in the middle of the glass.
    Transform Made(int level, Transform parent)
    {
        var all = new GameObject("Glass-bottomed box").transform;
        all.SetParent(parent, false);
        Material plank = null;
        foreach (var r in rower.boat.GetComponentsInChildren<MeshRenderer>(true)) foreach (var m in r.sharedMaterials) if (m && m.name == "boat_plank") plank = m;
        var wood = plank ? new Material(plank) { name = "box wood" } : angler.Stained(Color.white, 0.2f);
        wood.SetColor("_BaseColor", new Color(1, 0.9f, 0.74f)); // fresh split, not weathered
        foreach (var how in new[] { "Albedo", "Smoothness", "Normal" }) wood.SetFloat($"_Detail{how}Scale", 0); // the boat's own wear lies on its second layer, for its own shape
        float x = Wide / 2, z = Deep / 2, b = Board;
        void Part(string name, Mesh mesh, Material skin, bool shade = false) { Taper(mesh); var go = Angler.Small(name, mesh, skin, all); if (shade) go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On; }
        // The long boards run past the short ones, as nailed.
        Part("Boards", Boxes(
            (new(0, High / 2, z - b / 2), new(Wide, High, b)), (new(0, High / 2, -z + b / 2), new(Wide, High, b)),
            (new(x - b / 2, High / 2, 0), new(b, High, Deep - 2 * b)), (new(-x + b / 2, High / 2, 0), new(b, High, Deep - 2 * b)),
            (new(0, 0.006f, z - b - 0.009f), new(Wide - 2 * b, 0.012f, 0.018f)), (new(0, 0.006f, -z + b + 0.009f), new(Wide - 2 * b, 0.012f, 0.018f)),
            (new(x - b - 0.009f, 0.006f, 0), new(0.018f, 0.012f, Deep - 2 * b - 0.036f)), (new(-x + b + 0.009f, 0.006f, 0), new(0.018f, 0.012f, Deep - 2 * b - 0.036f))), wood, true);
        Vector3[] Round(float inX, float inZ, float y) // a little uneven, as a finger lays it
        {
            var at = new List<Vector3>();
            var corners = new Vector3[] { new(inX, y, inZ), new(-inX, y, inZ), new(-inX, y, -inZ), new(inX, y, -inZ) };
            for (int c = 0; c < 4; c++) for (int i = 0; i < 12; i++) at.Add(Vector3.Lerp(corners[c], corners[(c + 1) % 4], i / 12f) + Vector3.up * (0.0012f * Mathf.Sin(c * 5 + i * 1.9f)));
            at.Add(at[0]);
            return at.ToArray();
        }
        Part("Resin", Tube.Along(Round(x - b - 0.003f, z - b - 0.003f, 0.016f), k => 0.0032f + 0.0007f * Mathf.Sin(k * 61), 6), angler.Stained(new Color(0.16f, 0.075f, 0.018f), 0.35f));
        var heads = new List<(Vector3, Vector3)>();
        foreach (int i in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) foreach (float y in new[] { 0.03f, 0.13f, 0.23f, 0.33f }) heads.Add((new(i * (x - b / 2), y, k * (z + 0.0006f)), new(0.006f, 0.006f, 0.0014f)));
        Part("Nails", Boxes(heads.ToArray()), angler.Stained(new Color(0.09f, 0.085f, 0.08f), 0.4f));
        var cord = TryGetComponent<Anchoring>(out var anchor) ? anchor.rope : wood;
        foreach (int i in new[] { -1, 1 })
        {
            var loop = new Vector3[17];
            for (int k = 0; k < loop.Length; k++) { /* the sine of pi is a little under 0: its power was no number, and no loop was drawn */ float w = Mathf.PI * k / 16f; loop[k] = new Vector3(i * (x - 0.004f + (Loop + 0.004f) * Mathf.Pow(Mathf.Max(0, Mathf.Sin(w)), 0.6f)), High * 0.72f - 0.012f * Mathf.Sin(w), 0.062f * Mathf.Cos(w)); }
            Part("Loop", Tube.Along(loop, k => k is < 0.03f or > 0.97f ? 0.011f : 0.0075f, 8), cord);
        }
        Material clear = null;
        if (TryGetComponent<Lantern>(out var lamp) && lamp.lantern) foreach (var r in lamp.lantern.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) if (m && m.name.EndsWith("glass")) clear = m;
        clear = clear ? new Material(clear) { name = "pane" } : angler.Stained(new Color(0.06f, 0.08f, 0.08f), 0.97f);
        clear.SetColor("_BaseColor", new Color(0.03f, 0.05f, 0.045f, 0.14f));
        Part("Glass", Boxes((new(0, 0.0135f, 0), new(Wide - 2 * b - 0.004f, 0.003f, Deep - 2 * b - 0.004f))), clear);
        if (level > 1)
        {
            const float coat = 0.0012f; float inX = x - b, inZ = z - b, y = High / 2 + 0.01f, tall = High - 0.022f;
            Part("Charcoal", Boxes((new(0, y, inZ), new(2 * inX, tall, coat)), (new(0, y, -inZ), new(2 * inX, tall, coat)), (new(inX, y, 0), new(coat, tall, 2 * inZ)), (new(-inX, y, 0), new(coat, tall, 2 * inZ))), angler.Stained(new Color(0.018f, 0.017f, 0.016f), 0.05f));
            var skin = TryGetComponent<Pouch>(out var pouch) && pouch.strap ? pouch.strap.GetComponentInChildren<Renderer>(true).sharedMaterial : wood;
            Part("Leather", Tube.Along(Round(x - b / 2, z - b / 2, High + 0.002f), _ => 0.0135f, 8), skin);
        }
        return all;
    }

    static float Width(float y) => Mathf.Lerp(1, Narrow, y / High);
    static void Taper(Mesh mesh)
    {
        var at = mesh.vertices;
        for (int i = 0; i < at.Length; i++) (at[i].x, at[i].z) = (at[i].x * Width(at[i].y), at[i].z * Width(at[i].y));
        mesh.vertices = at; mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
    }

    /// Boxes in one mesh, each (middle, size); the grain runs along the longest side.
    static Mesh Boxes(params (Vector3 at, Vector3 size)[] some)
    {
        var (at, normal, uv, sides) = (new List<Vector3>(), new List<Vector3>(), new List<Vector2>(), new List<int>());
        for (int n = 0; n < some.Length; n++)
        {
            var (mid, size) = some[n];
            for (int axis = 0; axis < 3; axis++)
                foreach (int s in new[] { -1, 1 })
                {
                    int u = (axis + 1) % 3, v = (axis + 2) % 3, first = at.Count;
                    if (size[v] > size[u]) (u, v) = (v, u);
                    for (int k = 0; k < 4; k++)
                    {
                        var p = Vector3.zero; p[axis] = s * size[axis] / 2; p[u] = (k % 2 - 0.5f) * size[u]; p[v] = (k / 2 - 0.5f) * size[v];
                        var away = Vector3.zero; away[axis] = s;
                        at.Add(mid + p); normal.Add(away); uv.Add(new Vector2((n % 2 == 0 ? 0.5f : 0.695f) + p[v] * 0.6f, p[u] * 0.55f + n * 0.21f)); // inside one plank of the boat's picture (five side by side): its third and its fourth
                    }
                    bool flip = Vector3.Dot(Vector3.Cross(at[first + 2] - at[first], at[first + 1] - at[first]), normal[first]) < 0;
                    foreach (int k in flip ? new[] { 0, 1, 2, 1, 3, 2 } : new[] { 0, 2, 1, 1, 2, 3 }) sides.Add(first + k);
                }
        }
        var mesh = new Mesh { name = "Boards", vertices = at.ToArray(), normals = normal.ToArray(), uv = uv.ToArray() };
        mesh.SetTriangles(sides, 0);
        mesh.RecalculateTangents();
        return mesh;
    }

    // ---- over the side

    /// Looks down at the water beside the boat, the box made and the hands free: then E is the box's and not the oars'.
    public bool Over()
    {
        if (!box || !rower.Aboard || rower.Busy || Rower.Under != boat || walker.HandsFull || walker.Pitch < 18) return false;
        float off = Mathf.DeltaAngle(boat.transform.eulerAngles.y, transform.eulerAngles.y);
        if (Mathf.Abs(off) is < 35 or > 150) return false;
        if (!rower.Loose && !angler.Engaged && walker.Pitch > 35) Hint.Once("box line", "줄을 끝까지 감아 들이면 창경을 물에 댈 수 있습니다");
        return rower.Loose;
    }

    public override string Offer(CampSpot spot) => act == Act.None ? Over() ? "E  창경 대고 물속 보기" : "" : act == Act.Look && said < 8 ? "E  그만 보기" : "";

    public override void Use(CampSpot spot)
    {
        if (act == Act.Look) { act = Act.Up; return; }
        if (act != Act.None) return;
        if (Day.IsNight) { Hint.Say("밤에는 물속이 검어 아무것도 보이지 않습니다. 해가 뜨면 다시 대 보세요"); return; }
        side = Mathf.DeltaAngle(boat.transform.eulerAngles.y, transform.eulerAngles.y) > 0 ? 1 : -1;
        (act, a, rests, blind, said) = (Act.Stow, 0, 0, 0, 0);
    }

    public override void Tick(float dt, Press press)
    {
        if (act == Act.None) return;
        if (!box || Rower.Under != boat) { End(); return; }
        if (act == Act.Stow && (!angler || angler.ToCradle())) act = Act.Down;
        if (act == Act.Down && (a += dt / Long) >= 1) { (a, act) = (1, Act.Look); Hint.Once("peering", "창경 속을 마우스로 둘러보세요. 잠시 바라본 바닥은 공책에 적어 둡니다"); }
        if (act == Act.Look) { said += dt; if (press.leave) act = Act.Up; }
        if (act == Act.Up && (a -= dt / Back) <= 0) { End(); return; }

        Dive(a > Opens);
        Place(dt);
        lids ??= new GameObject("Lids in the box").AddComponent<Lids>();
        lids.Shut = a < Opens ? Ease(Shuts, Opens, a) : 1 - Ease(Opens, 1, a);
        if (act == Act.Look) Study(dt);
    }

    /// Under or over: the lake is drawn from below its surface only while somebody looks through the box.
    void Dive(bool under)
    {
        if (under == Below) return;
        Below = under;
        if (pane) pane.SetActive(!under);
        if (!boat.water) return;
        (boat.water.underWater, boat.water.volumeDepth, boat.water.volumeHeight) = (under, 60, 2);
        // Bare wood throws light onto the glass and veils what lies deeper; blacked, it does not.
        boat.water.absorptionDistanceMultiplier = under ? built > 1 ? 1.7f : 0.8f : 1; // by pictures of 3 to 8 m (WalkCheck.GlassDepths): these make the bed out to just what Beds.Sight says
        if (!under) return;
        boat.Bump(0.25f); // wood on the rail
    }

    void Place(float dt)
    {
        var hull = boat.transform;
        float lifts = Ease(0.2f, 0.5f, a), over = Ease(0.46f, 0.8f, a), leans = Ease(0.57f, Shuts + 0.04f, a), sinks = Ease(0.68f, 0.86f, a); // first out over the rail, then down: on a straight way it went through the wood
        // Down over the side with the eyes, until they look about for themselves.
        var beside = hull.TransformPoint(side * Out, 0, 0.12f);
        beside.y = boat.Sim.At.y;
        if (act != Act.Look) walker.Toward(box.position + Vector3.up * (0.6f * High * (1 - over)) - eye.position, 1 - Mathf.Exp(-9 * dt)); // the eyes go with the box
        else walker.Pitch = Mathf.Clamp(walker.Pitch, 28, 85);
        var face = beside + Vector3.down * Under;
        var high = beside + Vector3.up * (High + 0.12f);
        // The body bends down to it, gives a little as the weight comes onto the arms, and straightens with it.
        float weighs = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(0.19f, 0.34f, a));
        var (from, turn) = (eye.position + hull.TransformVector(Bends) * (Ease(0, 0.19f, a) * (1 - lifts)) + Vector3.down * (0.03f * weighs), eye.rotation);
        eye.position = Below ? face : new Vector3(Mathf.Lerp(from.x, high.x, leans), Mathf.Lerp(from.y, high.y, sinks), Mathf.Lerp(from.z, high.z, leans));
        // It goes most of the way with the head in it, and hangs a little.
        var down = Vector3.Slerp(Vector3.down, turn * Vector3.forward, 0.75f);
        var level = Quaternion.LookRotation(-down, turn * Vector3.up) * Quaternion.Euler(90, 0, 0);
        var there = Below ? eye.position + down * 0.2f : beside + Vector3.down * 0.04f;
        var lap = hull.TransformPoint(new Vector3(side * Lap.x, Lap.y, Lap.z));
        var held = Vector3.Lerp(hull.TransformPoint(Aboard), lap, lifts);
        var at = Vector3.Lerp(held, there, over);
        at.y = Mathf.Lerp(held.y + 0.07f * Ease(0.46f, 0.6f, a) - 0.03f * weighs * lifts, there.y, sinks);
        box.SetPositionAndRotation(at, Quaternion.Slerp(Quaternion.Slerp(hull.rotation * Quaternion.Euler(0, 12, 0), Quaternion.Euler(0, transform.eulerAngles.y, 0), lifts), Below ? level : Quaternion.Euler(0, transform.eulerAngles.y, 0), over));
        // From the wrist, of the right arm: over the box on the boards, then out and down with the box between the forearms, and level over the water.
        var elbow = Vector3.Slerp(Vector3.Slerp(new(0.45f, 0.6f, -0.65f), new(0.6f, -0.6f, -0.5f), lifts), new(0.8f, 0.1f, -0.6f), over);
        var ahead = Quaternion.Euler(0, transform.eulerAngles.y, 0);
        for (int i = 0; i < 2; i++) { holds[i].Closed = Mathf.InverseLerp(0.02f, 0.18f, a); holds[i].Elbow = ahead * Vector3.Scale(elbow, new(2 * i - 1, 1, 1)); camper.Held[i] = holds[i]; }
    }

    void End()
    {
        Dive(false);
        act = Act.None;
        if (lids) lids.Shut = 0;
        Rest();
        if (angler) angler.FromCradle();
    }

    // ---- what is seen

    void Study(float dt)
    {
        float sight = Beds.Sight(built);
        var look = eye.forward;
        float far = 0.5f;
        while (far < sight * 1.6f && eye.position.y + look.y * far > boat.Sim.Ground(eye.position + look * far)) far += 0.1f;
        var at = eye.position + look * far;
        float deep = boat.Sim.At.y - boat.Sim.Ground(at);
        if (deep > sight + 0.3f || far >= sight * 1.6f)
        {
            (rests, rested) = (0, at);
            if ((blind += dt) > 3) { blind = -25; Hint.Say(built > 1 ? "너무 깊어 바닥이 보이지 않는다. 물가 쪽으로 조금 저어 가 보세요" : "깊어서 바닥이 흐리다. 더 얕은 데로 가거나, 창경 안을 검게 칠해 보세요"); }
            return;
        }
        blind = Mathf.Min(blind, 0);
        if ((at - rested).sqrMagnitude > 1.5f * 1.5f) (rests, rested) = (0, at);
        float before = rests;
        rests += dt;
        if (before >= Steady || rests < Steady) { if (rests > Steady + 2) rests = 0; return; } // a fish may come by
        var (kind, many) = Fish(sight);
        string bed = Ground(at);
        bool first = string.IsNullOrEmpty(Beds.At(at.x, at.z)?.bed);
        if (!Beds.Note(at.x, at.z, deep, bed, kind, many, Save.Clock())) return;
        Gear.Used(Gear.Thing.Window);
        string fish = kind == null ? "" : $" {Beds.Fish(kind, many)}가 있다.";
        Hint.Say((first ? $"깊이 {Beds.Deep(deep)}쯤, {bed}.{fish}" : fish.Trim()) + " 공책에 적었다");
    }

    static string Ground(Vector3 p)
    {
        var c = Shallows.At(p);
        return c.timber > 0.95f ? "잠긴 나무" : c.stones > 0.95f ? "큰 바위" : c.weeds > 0.3f ? "물풀" : c.edge > 0.6f ? "바닥이 깊어지는 턱" : "자갈 바닥";
    }

    /// The eye sees that point through the pane, not through a board.
    bool InGlass(Vector3 at)
    {
        Vector3 from = box.InverseTransformPoint(eye.position), to = box.InverseTransformPoint(at);
        if (to.y >= 0 || from.y <= 0) return false;
        var through = Vector3.Lerp(from, to, from.y / (from.y - to.y));
        return Mathf.Abs(through.x) < Wide / 2 - 2 * Board && Mathf.Abs(through.z) < Deep / 2 - 2 * Board;
    }

    /// The fish before the eyes now, of the kind there is most of.
    (string kind, int many) Fish(float sight)
    {
        if (!life) life = FindAnyObjectByType<Wildlife>();
        if (!life || life.Get<Holding>() is not { } holding) return default;
        (string kind, int many) best = default;
        foreach (var g in holding.groups)
        {
            int n = 0;
            foreach (var f in g.fish) if (f.Seen && (f.at - eye.position).magnitude < sight * 1.2f && InGlass(f.at)) n++;
            if (n > best.many) best = (g.who.name, n);
        }
        return best;
    }
}
