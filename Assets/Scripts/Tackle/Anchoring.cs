using UnityEngine;

/// The stone anchor of the boat; it lies on the boards before the thwart. With the oars in, E has the left hand lift it over the side and let it go on as much
/// rope as the depth asks, and haul it in again; taking the oars hauls it in first. The right hand keeps the rod. On it the boat swings its bow into the wind and stays over the spot (HullSim.Anchor).
public class Anchoring : Chore
{
    public GameObject stone;
    const float Tie = 0.21f; // the eye of the stone's sling above the bed (Tools/make_tackle.py); only the drawn rope ends there
    public Material rope;

    // In the boat's space: where the stone lies, where it hangs outside the rail, and the hand's way along the rope.
    static readonly Vector3 Aboard = new(-0.2f, -0.06f, 0.45f), Outside = new(-0.9f, 0.2f, 0.35f), Low = new(-0.78f, 0.4f, 0.38f), High = new(-0.5f, 0.72f, 0.3f);
    const float Ring = 0.24f, Takes = 0.6f, Over = 1.35f, Frees = 1.5f, Pull = 0.55f, Hauled = Takes + 3 * Pull, Slung = Hauled + 0.3f, Back = Slung + Over - Takes;

    float t = -1, falls;
    bool up;
    Vector3 lay; // where the stone was on the bed
    System.Action then;
    Transform grip;
    HandHold hold;

    Rower rower;
    Angler angler;
    float said; // seconds it has been offered: after that it would lie under the float for as long as one fishes; the key still does it
    LineRenderer line;
    Transform weight;

    [System.Serializable] struct Held { public bool down; public float rope; public Vector3 at; }
    Boat boat;

    void Awake() => (rower, angler) = (GetComponent<Rower>(), GetComponent<Angler>());

    void Start() => Save.Part("anchor", () => Boat && Boat.Sim.Anchor is { } at ? new Held { down = true, rope = Boat.Sim.Rope, at = at } : new Held(), h =>
    {
        if (!Boat) return;
        h.down &= new Boat.Berth { at = h.at, yaw = h.rope }.Sound; // a file anyone can edit: an anchor nowhere would take the boat and its rower along
        (Boat.Sim.Anchor, Boat.Sim.Rope) = (h.down ? h.at : null, h.rope);
        Show(h.down);
    }, h =>
    {
        if (!h.down || !Boat) return h;
        var at = Land.At(h.at, out bool same);
        if (same) return new Held { down = true, rope = h.rope, at = at };
        at.y = Boat.Sim.Ground(at);
        return at.y > -0.8f ? new Held() : new Held { down = true, rope = Mathf.Max(h.rope, Rope(-at.y)), at = at };
    });

    const int Points = 25; // nine were a chain of straight pieces from the seat
    static Material soaked;
    /// Rope that hangs into the lake: Wet.hlsl darkens what is under the water and a hand's breadth over it.
    public static Material InWater(Material dry)
    {
        if (soaked) return soaked;
        soaked = new Material(dry);
        soaked.SetFloat("_Thickness", 6.3f);
        return soaked;
    }

    /// The picture holds four strands along and two across: a strand lies as far along as the rope is thick. Drawn out over its whole length it was stripes, not a twist.
    public static void Twist(LineRenderer r) => (r.textureMode, r.textureScale, r.generateLightingData) = (LineTextureMode.Tile, new Vector2(1 / (5 * r.widthMultiplier), 0.9f), true);

    /// Rope for half as much again as the depth and a little more.
    static float Rope(float depth) => depth * 1.5f + 2;

    /// There is one boat; it keeps its anchor whether anybody sits in it or not.
    Boat Boat => boat ? boat : boat = FindAnyObjectByType<Boat>();
    public bool Moving => t >= 0;
    bool Calm => !Moving && !(angler && angler.Sim != null && (angler.Sim.Fish == FishState.Landed || angler.Kneeling)) && Boat && rower && rower.Aboard && !rower.Busy && Rower.Under == Boat;

    /// Hauling it in takes three seconds, in which W seems to do nothing: say what it waits for.
    public override string Offer(CampSpot spot) => Moving ? !up ? "" : then?.Target is Rower ? "닻을 걷는 중. 다 올라오면 노를 잡습니다" : "닻을 걷는 중" : !Calm || walker.Pitch > 15 || said > 6 && (!Hint.Told("anchor") ? angler.LineOut : !angler.Engaged) ? "" : Boat.Sim.Anchor == null ? "E  닻 내리기" : "E  닻 올리기";

    public override void Use(CampSpot spot)
    {
        if (!Calm) return;
        if (!Haul(() => Hint.Say("닻을 올렸다"))) Reach(false, null);
    }

    /// Hauls the stone in, and then does what was wanted; false if it is not down.
    public bool Haul(System.Action then)
    {
        if (Moving) return true;
        if (!Boat || Boat.Sim.Anchor == null) return false;
        lay = Boat.Sim.Anchor.Value;
        Reach(true, then);
        return true;
    }

    void Reach(bool up, System.Action then)
    {
        (t, falls, this.up, this.then) = (0, 0, up, then);
        if (grip) return;
        grip = new GameObject("On the anchor").transform;
        grip.SetParent(Boat.transform, false);
        hold = new HandHold(grip, Vector3.zero, Vector3.right, new Vector3(0, 1, 0.1f), 0.012f);
    }

    static float Ease(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
    /// The stone's way over the rail.
    static Vector3 Way(float k) => Vector3.Lerp(Aboard, Outside, k) + Vector3.up * (0.36f * Mathf.Sin(Mathf.PI * k));

    void Handle(float dt)
    {
        float before = t, end = up ? Back : Frees;
        t += dt;
        var hull = Boat.transform;
        walker.Toward(hull.TransformPoint(-0.5f, 0.3f, 0.5f) - eye.position, (1 - Mathf.Exp(-5 * dt)) * (1 - Ease(1, 1.4f, t)));
        float k = up ? 1 - Ease(Slung, Back, t) : Ease(Takes, Over, t), open = 0;
        (grip.localPosition, grip.localRotation) = (Way(k) + Vector3.up * Ring, Quaternion.identity);
        hold.Elbow = up && t < Hauled ? null : Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(-0.7f, -0.3f, -0.6f); // below the hand, as with any weight that hangs; raised it stood before the view
        if (up && t < Slung)
        {
            var along = Quaternion.FromToRotation(Vector3.right, High - Low);
            float p = Mathf.Max(0, t - Takes) / Pull, last = Ease(Hauled, Slung, t), done = Mathf.Min(3, (int)p + Mathf.SmoothStep(0, 1, p % 1 / 0.7f));
            open = p < 3 ? Mathf.Sin(Mathf.PI * Mathf.InverseLerp(0.7f, 1, p % 1)) : Mathf.Sin(Mathf.PI * last);
            var at = p < 3 ? Vector3.Lerp(Low, High, Mathf.SmoothStep(0, 1, p % 1 / 0.7f) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.7f, 1, p % 1)))) : Low;
            weight.SetPositionAndRotation(Vector3.Lerp(lay, hull.TransformPoint(Outside + Vector3.down * (0.3f * (1 - last))), done / 3), hull.rotation);
            (grip.localPosition, grip.localRotation) = (Vector3.Lerp(at, grip.localPosition, last), Quaternion.Slerp(along, Quaternion.identity, last));
            if (before < Takes && t >= Takes) { BoatSounds.Anchor(false, hull.TransformPoint(Low), Boat.Sim.Rope); Boat.Sim.Anchor = null; }
        }
        else if (t < end) weight.SetPositionAndRotation(hull.TransformPoint(Way(k)), hull.rotation);
        hold.Closed = Mathf.Min(Mathf.InverseLerp(0, Takes, t), 1 - 0.3f * open) * (1 - 0.4f * Mathf.InverseLerp(end - 0.08f, end, t));
        // The body leans after the hand.
        if (rower) rower.Leaning = Vector3.Lerp(new Vector3(0, -0.12f, 0.22f), new Vector3(-0.24f, -0.06f, 0.1f), up && t < Slung ? 1 : k) * (Ease(0, Takes, t) * (1 - Ease(end, end + 0.5f, t)));
        if (t < end) { camper.Held[0] = hold; return; }
        if (!up && Boat.Sim.Anchor == null)
        {
            falls += 9.8f * dt;
            weight.position += Vector3.down * (falls * dt);
            if (weight.position.y <= 0) { var at = weight.position; Drop(at); weight.position = at; }
        }
        if (before < end && up) Show(false);
        if (t < end + 0.5f) return;
        t = -1;
        then?.Invoke();
    }

    /// Lets the stone down under the bow, or where it went in.
    public void Drop(Vector3? at = null)
    {
        var sim = Boat.Sim;
        var bow = at ?? sim.Bow;
        bow.y = sim.Bow.y;
        float bed = Boat.ground.SampleHeight(bow) + Boat.ground.transform.position.y, depth = Mathf.Max(0.3f, bow.y - bed);
        (sim.Anchor, sim.Rope) = (new Vector3(bow.x, bed, bow.z), Rope(depth));
        Show(true);
        FindAnyObjectByType<Wildlife>()?.Get<Rings>()?.Drop(new Vector3(bow.x, 0, bow.z), 1.2f, 0.7f);
        BoatSounds.Anchor(true, bow, depth);
        if (Hint.First("anchor")) Hint.Explain("닻을 내렸다. 이제 배가 바람에 떠내려가지 않습니다   W  닻 걷고 노 젓기"); else Hint.Say("닻을 내렸다");
    }

    public void Lift(string said)
    {
        if (!Boat || Boat.Sim.Anchor == null) return;
        Boat.Sim.Anchor = null;
        Show(false);
        BoatSounds.Anchor(false, Boat.Sim.Bow, Boat.Sim.Rope);
        Hint.Say(said);
    }

    void Show(bool down)
    {
        if (!Boat) return;
        if (!line)
        {
            line = new GameObject("Anchor rope").AddComponent<LineRenderer>();
            (line.positionCount, line.widthMultiplier, line.sharedMaterial, line.shadowCastingMode) = (Points, 0.018f, InWater(rope), UnityEngine.Rendering.ShadowCastingMode.Off);
            Twist(line);
            if (stone) weight = Instantiate(stone).transform;
        }
        line.gameObject.SetActive(down);
        if (!weight) return;
        if (down) weight.position = Boat.Sim.Anchor.Value; else weight.SetPositionAndRotation(Boat.transform.TransformPoint(Aboard), Boat.transform.rotation);
    }

    public override void Tick(float dt, Press press)
    {
        var boat = Boat;
        if (!boat) return;
        if (!line) Show(boat.Sim.Anchor != null);
        said = Calm && walker.Pitch <= 15 ? said + dt : 0;
        if (Moving) Handle(dt);
        if (boat.Sim.Anchor == null && !Moving) { Show(false); return; }
        line.gameObject.SetActive(true);
        if (boat.Sim.Anchor is { } bed && weight) weight.position = Vector3.MoveTowards(weight.position, bed, 1.5f * dt); // as fast as BoatSounds has it knock
        var at = weight ? weight.position : boat.Sim.Anchor ?? boat.Sim.Bow;
        // Rowing off takes it up, as anyone would before the first stroke.
        if (!Moving && boat.Sim.Now != HullSim.Beat.Rest) { Lift("닻을 올리고 노를 잡았다"); return; } // stepping ashore leaves it down
        // The rope from the bow to the stone, sagging by as much as it is not drawn out.
        var bow = boat.Sim.Bow + boat.Sim.Turn * Vector3.up * 0.4f; // tied at the stem head, over the gunwale
        float slack = Moving ? 0.16f : Mathf.Max(0, boat.Sim.Rope - Vector3.Distance(bow, at));
        if (up && t >= Takes && t < Hauled)
        {
            var rail = boat.transform.TransformPoint(-0.73f, 0.35f, 0.37f); // over it and down to the stone
            for (int i = 0; i < Points; i++) line.SetPosition(i, i < 13 ? Vector3.Lerp(bow, grip.position, i / 12f) + Vector3.down * (0.64f * (i / 12f) * (1 - i / 12f)) : Vector3.Lerp(rail, at + Vector3.up * Tie, (i - 13) / (Points - 14f)));
            return;
        }
        for (int i = 0; i < Points; i++)
        {
            float s = i / (Points - 1f);
            line.SetPosition(i, Vector3.Lerp(bow, at + Vector3.up * Tie, s) + Vector3.down * (slack * 0.5f * 4 * s * (1 - s)));
        }
    }
}
