using UnityEngine;

/// The stone anchor in the bow of the boat. With the oars in, E lets it down on as much rope as the depth asks, and takes it up again;
/// taking the oars takes it up too. On it the boat swings its bow into the wind and stays over the spot (HullSim.Anchor).
public class Anchoring : Chore
{
    public GameObject stone;
    const float Tie = 0.21f; // the eye of the stone's sling above the bed (Tools/make_tackle.py); only the drawn rope ends there
    public Material rope;

    Rower rower;
    LineRenderer line;
    Transform weight;

    [System.Serializable] struct Held { public bool down; public float rope; public Vector3 at; }
    Boat boat;

    void Awake() => rower = GetComponent<Rower>();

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

    /// Rope for half as much again as the depth and a little more.
    static float Rope(float depth) => depth * 1.5f + 2;

    /// There is one boat; it keeps its anchor whether anybody sits in it or not.
    Boat Boat => boat ? boat : boat = FindAnyObjectByType<Boat>();
    bool Calm => Boat && rower && rower.Aboard && !rower.Busy && Rower.Under == Boat;

    public override string Offer(CampSpot spot) => !Calm || walker.Pitch > 15 ? "" : Boat.Sim.Anchor == null ? "E  닻 내리기" : "E  닻 올리기";

    public override void Use(CampSpot spot)
    {
        if (!Calm) return;
        if (Boat.Sim.Anchor == null) Drop(); else Lift("닻을 올렸다");
    }

    /// Lets the stone down under the bow.
    public void Drop()
    {
        var sim = Boat.Sim;
        var bow = sim.Bow;
        float bed = Boat.ground.SampleHeight(bow) + Boat.ground.transform.position.y, depth = Mathf.Max(0.3f, bow.y - bed);
        (sim.Anchor, sim.Rope) = (new Vector3(bow.x, bed, bow.z), Rope(depth));
        Show(true);
        FindAnyObjectByType<Wildlife>()?.Get<Rings>()?.Drop(new Vector3(bow.x, 0, bow.z), 1.2f, 0.7f);
        BoatSounds.Anchor(true, bow, depth);
        if (Hint.First("anchor")) Hint.Explain("닻을 내렸다. 배가 뱃머리를 바람 쪽으로 돌리고 이 자리에 머뭅니다"); else Hint.Say("닻을 내렸다");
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
            (line.positionCount, line.widthMultiplier, line.sharedMaterial, line.shadowCastingMode) = (9, 0.018f, rope, UnityEngine.Rendering.ShadowCastingMode.Off);
            if (stone) weight = Instantiate(stone).transform;
        }
        line.gameObject.SetActive(down);
        if (weight) weight.gameObject.SetActive(down);
        if (down && weight) weight.position = Boat.Sim.Anchor.Value;
    }

    public override void Tick(float dt, Press press)
    {
        var boat = Boat;
        if (!boat || boat.Sim.Anchor is not { } at) { if (line && line.gameObject.activeSelf) Show(false); return; }
        // Rowing off takes it up, as anyone would before the first stroke.
        if (boat.Sim.Now != HullSim.Beat.Rest) { Lift("닻을 올리고 노를 잡았다"); return; } // stepping ashore leaves it down
        // The rope from the bow to the stone, sagging by as much as it is not drawn out.
        var bow = boat.Sim.Bow + boat.Sim.Turn * Vector3.up * 0.4f; // tied at the stem head, over the gunwale
        float slack = Mathf.Max(0, boat.Sim.Rope - Vector3.Distance(bow, at));
        for (int i = 0; i < 9; i++)
        {
            float t = i / 8f;
            line.SetPosition(i, Vector3.Lerp(bow, at + Vector3.up * Tie, t) + Vector3.down * (slack * 0.5f * 4 * t * (1 - t)));
        }
    }
}
