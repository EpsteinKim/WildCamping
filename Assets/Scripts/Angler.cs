using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Rod in hand. Hold left to load a cast and let go to throw; left again strikes; right reels. A landed fish: left keeps it, right lets it go, at the water.
[DefaultExecutionOrder(50)]
public partial class Angler : MonoBehaviour
{
    public Material rodSkin, corkSkin, lineSkin, redSkin, whiteSkin;
    public Material flySkin; // the one picture of all flies, cut out by its alpha (TackleBuilder.Fly)
    public Material lureSkin, lipSkin; // the painted skin of both lures and the clear lip (TackleBuilder.Lure)
    public Material cordSkin; // the landing net, its holes cut out by a picture (TackleBuilder.Cord)
    public Fish[] fishes; // one for each of Species.Models
    public GameObject handle;
    public RodModel[] rods; // float, lure, fly (RodBuilder); without them the blank is drawn as a tube, as in the tests
    public GameObject tackle; // spoon, minnow, fly, float and fly reel from Tools/make_tackle.py; without it they are made of primitives, as in the tests
    public Terrain ground;
    public WaterSurface water, pond;

    /// Set by the automatic play test, which then works Hold and Reel itself.
    [System.NonSerialized] public bool bot, Hold, Reel;
    /// The hands do something else while the rod lies on its rest (Camper): the buttons and F are not the rod's.
    [System.NonSerialized] public bool Elsewhere;
    /// For play tests: no other kind bites, where and when this one does.
    [System.NonSerialized] public string only;
    public FishingSim Sim { get; private set; }
    public string Note { get; private set; } = "왼쪽 버튼을 눌렀다 놓으면 던집니다";
    public float CaughtKg { get; private set; }
    /// Of the fish that is at the bait, on the hook or in the hand.
    public float Kilograms => kg;
    /// The ledger's tip: how hard it knocks just now (0 to 1, a fish mouthing the bait) and how hard it is drawn round (0 to 1). Every frame while ledgering.
    public event System.Action<float, float> Bell;
    /// The kind of the fish on the line or in the hands.
    public string Kind => kind;
    /// A landed fish is in the hands, to be kept or let go.
    public bool Holding => Sim != null && Sim.Fish == FishState.Landed;
    /// The model of the fish on the line, which tells its kind to the sounds.
    public string Model => Who.model;
    /// How hard a big fish in the arms kicks just now, 0 to 1.
    public float Kick => fish ? fish.Kick : 0;
    /// Every fish of this journey, oldest first.
    public static List<Catch> Catches { get; private set; } = new();

    /// For the hands.
    public Transform Rod => rod;
    public Vector3 Tip => tip;
    public bool Casting => load > 0 || follow > 0;
    const float FollowThrough = 0.55f;
    /// Seconds from the throw for which both arms stay stretched out after the lure (TSUUmWgg2oA, 42.8 to 43.7 s); one who winds at once has them back sooner.
    public float Reaches => Reel ? 0.45f : 1.25f;
    /// Seconds since the rod was whipped forward, while it follows through.
    public float Followed => FollowThrough - follow;
    /// The cast is loaded: the index finger holds the line against the rod until it is let go.
    public bool Loading => load > 0 || throwIn > 0; // the finger holds the line until it is let go at the release point
    public float Lifted => lift;
    /// What the left hand turns, with the reel's axle as its parent.
    public Transform Knob => Made ? Made.knob : Way == Tackle.Fly ? flyKnob : knob;
    /// 0 to 1: the fly reel's handle spins round backwards with the line that a fish takes, and the hand is off it.
    public float LetRun { get; private set; }
    public Vector3 Mouth => fish.transform.position;
    /// Down at the water, letting a fish go: the left hand lies under the middle of it and opens from 0 to 1.
    public bool Kneeling => letting >= 0;
    public Vector3 Cradle { get; private set; }
    /// Where the fish that is let go is now: from the hand on its way out.
    public Vector3 Going => fish.transform.position;
    public float Opened { get; private set; }
    /// Nobody asked for anything since the fish was free: the eye goes with it, and the empty hands stay in the water about a second before they go for the rod.
    public bool Lingers => Kneeling && watching && letting < Swims + (Big ? 2 : 1.6f);
    /// Too heavy to hang from the fingers: it lies across both arms, the right hand round the stem of the tail, and the rod leans in the crook of that arm.
    public const float Heavy = 1.5f;
    public bool Big => kg >= Heavy && (Kneeling || Keeping || Sim.Fish == FishState.Landed);
    /// Held in both hands: a trout of a pound as well as the heavy ones. A smaller fish lies in the left hand alone, an eel hangs from the fist.
    public bool InArms => Big || kg >= 0.5f && !Eel && (Kneeling || Keeping || Sim.Fish == FishState.Landed);
    /// Where the left hand lies under it, in its own lengths from the snout: on a short head the thumb would cover the gills. In one hand the head is free past forefinger and thumb.
    float Belly => InArms ? Who.model == "carp" ? -0.4f : -0.42f - Mathf.Lerp(0.03f, 0.055f, Mathf.InverseLerp(0.3f, 0.45f, fish.Length)) / fish.Length : -Mathf.Clamp(0.13f / fish.Length, 0.5f, 0.62f);
    /// Where one hand holds a small fish in the air, in its lengths from the snout.
    public float InHandAt => Mathf.Max(Who.model == "crucian" ? 0.29f : 0.36f, 0.082f / fish.Length); // the thumb ahead of a crucian's long dorsal fin, not through it; on a short fish the forefinger behind the snout
    /// So small that it lies on its side on the open palm: fingers round it would hide it.
    public bool Palmed => !InArms && fish.Length < 0.17f;
    /// How much a fish in both hands weighs on them, 0 to 1.
    public float Load => InArms ? Mathf.InverseLerp(0.2f, 3, kg) : 0;
    /// 0: the right hand has the rod, 1: the tail of a fish held in both.
    public float Carried { get; private set; }
    public Pose Stem { get; private set; }
    /// Let go in running water with its head to the right, upstream: the hands have changed, the left one holds the tail and the right one the belly.
    public bool Changed => changed && Kneeling;
    bool changed;
    /// The hand that takes the hook out, 0 to 1 and back: the right one from the rod for a small fish, for a big one the left before it goes under the belly.
    public float Unhooking => !Kneeling || letting > Hookless + Back ? 0 : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Hookless - (InArms ? 1.6f : Near ? 2.55f : 2.05f), Hookless - (InArms ? Changed ? 0.3f : 1.15f : Near ? 1.5f : 0.75f), letting)) * Mathf.SmoothStep(1, 0, Mathf.InverseLerp(Hookless + 0.1f, Hookless + Back, letting));
    float Back => InArms ? 1.7f : 2.1f; // with the rod it comes back slower: in 1.7 s the reel shot up into the view
    /// How far the hook has been drawn from the mouth, 0 to 1, and which way the fish looks.
    public float Drawing => Kneeling ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Hookless - 0.1f, Hookless + 0.12f, letting)) : 0;
    /// The fingers at the hook, 0 to 1, before it comes: they turn it to and fro.
    public float Loosing => Kneeling ? Mathf.InverseLerp(Hookless - 0.72f, Hookless - 0.06f, letting) : 0;
    /// A small fish is freed of its hook close before the eyes and only then goes down to the water: there, at the end of two stretched arms, nobody saw what the fingers did.
    public bool Near => Kneeling && !InArms && !Eel;
    /// The head is bent closer over it meanwhile (Camper.Bend).
    public bool Fine => Near && letting > 0.4f && letting < Hookless + 0.15f;
    /// 0 to 1: on its way down.
    public float Lowers => Kneeling ? Mathf.InverseLerp(Near ? Hookless + 0.2f : 0.15f, Near ? Hookless + 1.15f : Down, letting) : 0;
    /// The fingers feel for the shank of the hook and take it (1), turn it, the fish kicks and they slip, take it again and turn it out.
    public float Pinches => sticks ? 1 : Near ? ToHook(-1.32f, -1.12f) - 0.6f * ToHook(-0.78f, -0.6f) + 0.6f * ToHook(-0.52f, -0.4f) : 1;
    /// The disgorger pushed on against the bend of the hook, 0 to 1, before it is turned and drawn.
    public float Pushed => sticks ? ToHook(-0.9f, -0.35f) * (1 - ToHook(-0.15f, 0.05f)) : 0;
    /// The first turn is slow and the hook holds; the second gathers, and is short and hard.
    public float Loosened => Near ? 0.7f * (ToHook(-1.1f, -0.75f) - ToHook(-0.8f, -0.62f)) - 0.2f * (ToHook(-0.42f, -0.26f) - ToHook(-0.2f, -0.14f)) + 0.85f * ToHook(-0.2f, -0.02f) : 0;
    /// The hand that holds the fish: it closes hard as that kicks, its thumb slips and finds its place again.
    public float Clenched => Near ? ToHook(-0.76f, -0.64f) - 0.75f * ToHook(-0.4f, 0) + 0.35f * (ToHook(-0.2f, -0.05f) - ToHook(0.05f, 0.4f)) : 0;
    public float Slipped => Near ? ToHook(-0.72f, -0.6f) - 0.8f * ToHook(-0.46f, -0.1f) : 0;
    /// Which way the shank of a small fish's hook stands out of its mouth, and the forearm that comes to it, from the lower right: level, it lay across half the picture at the height of the head. The hand rolls about the forearm.
    public Vector3 Shank => Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(0.62f, 0.35f, -0.7f);
    public Vector3 Forearm => Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(0.7f, -0.52f, -0.49f);
    public Quaternion Wrung => Quaternion.AngleAxis(45 * Loosened, Forearm);
    /// As it comes free the hand goes on by what it pulled, metres.
    float Gives => Near && letting > Hookless - 0.05f ? 0.045f * (letting - Hookless + 0.05f) / 0.14f * Mathf.Exp(1 - (letting - Hookless + 0.05f) / 0.14f) : 0;
    float Kicks => Near ? kicks * Mathf.Sin(Mathf.PI * Mathf.InverseLerp(Hookless - 0.8f, Hookless - 0.4f, letting)) : 0;
    float ToHook(float from, float to) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Hookless + from, Hookless + to, letting)); // seconds from when it comes
    float kicks, gazed, slewed; // how hard this one does; how far the eyes have gone down to the water; degrees it has turned over in the hand
    Vector3 takenOff; // from its place in the hand as it was let go
    /// The eye of the hook, where the fingers take it.
    public Vector3 HookAt { get; private set; }
    public Transform Caught => fish.transform;
    /// The way the hook leaves the mouth: to the side of the hand that draws it, and a little up.
    public Vector3 Out => Eel ? (fish.transform.right * 0.85f + fish.transform.forward * 0.5f).normalized : (Vector3.ProjectOnPlane(eye.right * (InArms && !Changed ? -1 : 1) + Vector3.up * 0.5f, fish.transform.forward).normalized * 0.85f + fish.transform.forward * 0.5f).normalized;
    /// Which way its head lies in the hands, or will as soon as it is down.
    public Vector3 Heading => Kneeling ? going : fish.transform.forward;
    /// A fish that is kept goes down to the bag in the hands: seconds left of that.
    public bool Keeping => keeping > 0;
    float keeping, risen;
    Vector3 keptOff; // from its place in the hands, when it was kept
    float Hookless => Near ? 2.75f : Down + (InArms ? 1.3f : 0.8f); // the belly hand of a big one first lays it in the water, then goes along it to the mouth
    const float KeepSeconds = 0.8f;
    /// The caught fish at the belly and at the root of its tail, metres: half its width, its lowest and its highest point from the line it is measured on.
    public Vector3 BellySize => fish.belly * fish.Length;
    public Vector3 TailSize => fish.StemSize;

    /// For sound: a cast left the rod, with 0..1 of full power.
    public event System.Action<float> Threw;
    /// Line speed of the turning reel in m/s.
    public const float Winding = 0.95f;
    /// The float rod with nothing on or coming, the handle held: wound in to cast again, four turns a second as an angler does (user, 2026-12-29:
    /// it took too long, 26 s from 25 m; now some 10). The first moment stays slow, to draw the bait a little, and so does the last metre.
    public static float Home(float held, float line) => Gear.Winds(held, line);
    bool proved;
    float homing, reelPace = Winding; // seconds wound in so, and the speed now

    const float FullLoad = 1.6f; // the full load (FishingSim.Pace): at 1.1 the curve climbed 6 m a tenth from 0.8 s on
    /// The button held this long, the throw is full. Held, the load grew as the time did, and where the ring went by the curve of the throw:
    /// 8.6 to 8.8 m over a quarter of a second and then 11.5 m in the last tenth, over 100 m/s, past 20 m nobody could aim (notebook, the
    /// willow hoop; TackleCheck.RodCastCurve). Now the time held gives the distance evenly, some 11 m/s for the float and 13 for the spoon,
    /// and the load is the one that throws so far. The click (under 0.05 s) is as it was, and so is the full throw.
    const float FullPress = 2.5f, Click = 0.05f;
    float pressedFor; // seconds the button has been held for this throw
    // Where the rig comes down for each load of FishingSim's curve (its Loads), float and spoon, from a level eye, thrown on this mapping (RodCastCurve, 2027-01-02):
    // the time to a load sets how far the rod is drawn back when it is let go, so the table and the ring's were found together, the float's
    // over four rounds (9 to 11 m it came down anywhere in 9 to 11 while the time to its load moved).
    static readonly float[] FloatReach = { 4.1f, 4.1f, 5.4f, 7.9f, 9.45f, 10f, 10f, 11.4f, 13.1f, 16.8f, 18.9f, 25.2f, 30.9f }, LureReach = { 3.7f, 3.7f, 5.1f, 7f, 9.2f, 10f, 10.6f, 12.2f, 13.9f, 17.2f, 19.4f, 27.9f, 36.8f };
    float LoadAfter(float held)
    {
        if (held <= Click) return held;
        var reach = Way == Tackle.Lure ? LureReach : FloatReach;
        float want = Mathf.Lerp(reach[1], reach[^1], (held - Click) / (FullPress - Click));
        return Mathf.Max(Click, FishingSim.LoadFor(reach, want));
    }
    const float Down = 1.4f, Up = 1.3f; // seconds to kneel and to stand up
    public const string Old = Species.Old, Catfish = Species.Catfish;
    static readonly Vector3 HangAt = new(-0.1f, 0.13f, 0.6f);
    /// An eel is not held up by the line but in the fist, behind the head: lower and nearer.
    public bool Eel => kind == Species.Eel && !Big;
    Vector3 Hung => Eel ? new(-0.12f, -0.1f, 0.6f) : HangAt;
    /// Where the fist closes, with the head ahead, and how thick the eel is there.
    public Pose Neck => fish.Neck;
    public float NeckThick => fish.NeckThick;
    const int Rings = 30, Sides = 8;

    Transform eye, rod, bobber, crank, rotor, spool, knob;
    Fish fish;
    Fish[] shoal;
    string kind, taken, takenAt; Lie takenLie; // the kind, and where it was hooked: a fish from a brook is landed on the bank
    string scared;      // why a fish fled that nobody struck at, while Sim.Strike reports it
    Vector3 hookedAt;
    /// What is known of the kind that is at the bait or on the hook.
    public Species Who => Species.Of(kind) ?? Species.All[0];
    Vector3 stood;
    string fell; // what a fall lost, not said yet
    Mesh blank;
    readonly Vector3[] verts = new Vector3[Rings * Sides];
    LineRenderer line;
    WaterSearchParameters search;
    WaterSearchResult found;
    WaterSurface last;
    float running;
    bool cameDown; // the rig thrown has come down on something other than water
    Vector3 lipAt; // where the line ends on the fish this frame: the hook, in the corner of its mouth
    /// The rig thrown has come down: on the water, or on anything else.
    bool CameDown => splashed || cameDown;
    bool turnedHooked; // hooked at the last Turn
    bool held, deep, thrown, splashed, mayRelease;
    float idle, lift, follow, winding, lastLength, clock, load, swing, swingSpeed, wait, over, kg, waterAt;
    Vector3 bend, bendSpeed, tip, lastTip, drawnTo;

    Walker walker;
    Wildlife life;
    Camera lens;
    Camera Lens => lens ? lens : lens = eye.GetComponent<Camera>();
    readonly Glimpse sight = new();
    bool wound, unhooked, wet;
    float retake, landedPull;
    float letting = -1, sunk, facing, pitching, speed, reviving, tired, shows;
    float air; // seconds the landed fish has been out of the water
    float dripIn;
    bool tookShown; // the mouth has been seen to open on this take
    Vector3 bank, going, headed, snout, nape, upright;
    Vector2 home;

    void Awake() => home = new Vector2(transform.position.x, transform.position.z); // the scene starts at the first camp

    bool started;
    /// A journey taken up with the hands empty (asleep, in the tent, the rod put away) leaves this off from the first frame, and Unity runs
    /// Start only once it is on: what is asked of it before that (a rod taken from the rest, Q) has to set it up first (Ready).
    void Start()
    {
        if (started) return;
        started = true;
        eye = GetComponentInChildren<Camera>().transform;
        walker = GetComponent<Walker>();
        feet = GetComponent<Footsteps>();
        life = FindAnyObjectByType<Wildlife>();
        rod = new GameObject("Rod").transform;
        rod.SetParent(eye, false);
        blank = new Mesh { name = "Rod blank" };
        blank.MarkDynamic();
        var tris = new int[(Rings - 1) * Sides * 6];
        for (int r = 0, n = 0; r < Rings - 1; r++)
            for (int s = 0; s < Sides; s++)
            {
                int a = r * Sides + s, b = r * Sides + (s + 1) % Sides;
                tris[n++] = a; tris[n++] = a + Sides; tris[n++] = b; tris[n++] = b; tris[n++] = a + Sides; tris[n++] = b + Sides;
            }
        blank.vertices = verts;
        blank.triangles = tris;
        blank.bounds = new Bounds(Vector3.zero, Vector3.one * 8); // wherever any of the rods bends
        blankLook = Part("Blank", blank, rodSkin, rod).GetComponent<MeshRenderer>();
        foreach (var t in Instantiate(handle, rod).GetComponentsInChildren<Transform>())
        {
            if (t.name == "crank") crank = t;
            if (t.name == "rotor") rotor = t;
            if (t.name == "spool") spool = t;
            if (t.name == "knob") knob = t;
        }

        bobber = new GameObject("Float").transform;
        // Fluorescent: against the low sun plain red paint was a black speck. Without exposure in it, it shines as much by day as at dusk.
        var bright = new Material(redSkin);
        bright.SetColor("_BaseColor", new Color(1, 0.16f, 0.02f));
        bright.SetColor("_EmissiveColor", new Color(1, 0.16f, 0.02f) * 0.45f);
        bright.SetFloat("_EmissiveExposureWeight", 0);
        // Luminous paint on the tip, as night anglers have it.
        var paint = new Material(whiteSkin);
        paint.SetColor("_EmissiveColor", new Color(0.7f, 1, 0.2f) * 0.4f);
        paint.SetFloat("_EmissiveExposureWeight", 0);
        (tipGlow, bodyGlow) = (paint, bright);
        // The ledger's lead, where the float would be.
        sinker = new GameObject("Sinker").transform;
        var lead = new Material(whiteSkin);
        lead.SetColor("_BaseColor", new Color(0.22f, 0.23f, 0.25f));
        if (tackle)
        {
            var swivel = new Material(rodSkin);
            (swivel.color, swivel.name) = (new Color(0.5f, 0.5f, 0.52f), "swivel");
            swivel.SetFloat("_Metallic", 1);
            Piece("sinker", sinker, new() { ["lead"] = lead, ["steel"] = swivel });
        }
        else Shape(PrimitiveType.Sphere, lead, sinker, new Vector3(0, 0.012f, 0), new Vector3(0.018f, 0.026f, 0.018f), 0);
        sinker.gameObject.SetActive(false);
        if (tackle)
        {
            var black = new Material(whiteSkin);
            black.SetColor("_BaseColor", new Color(0.03f, 0.03f, 0.03f));
            Piece("float", bobber, new() { ["white"] = whiteSkin, ["bright"] = bright, ["tip"] = paint, ["band"] = black, ["stem"] = black, ["steel"] = black });
        }
        else
        {
            Shape(PrimitiveType.Sphere, whiteSkin, bobber, new Vector3(0, -0.012f, 0), new Vector3(0.05f, 0.075f, 0.05f), 0);
            Shape(PrimitiveType.Sphere, bright, bobber, new Vector3(0, 0.012f, 0), new Vector3(0.049f, 0.06f, 0.049f), 0);
            Shape(PrimitiveType.Cylinder, bright, bobber, new Vector3(0, 0.065f, 0), new Vector3(0.011f, 0.035f, 0.011f), 0);
            Shape(PrimitiveType.Cylinder, paint, bobber, new Vector3(0, 0.111f, 0), new Vector3(0.012f, 0.011f, 0.012f), 0);
        }

        Bounce.On(rod);
        Bounce.On(bobber);
        shoal = System.Array.ConvertAll(fishes, f => Instantiate(f));
        foreach (var f in shoal) { Bounce.On(f); f.gameObject.SetActive(false); }
        fish = shoal[0];
        line = new GameObject("Line").AddComponent<LineRenderer>();
        // A copy of its own, whose light Glow sets without exposure in it, as the float's paint.
        lineSkin = new Material(lineSkin);
        lineSkin.SetFloat("_EmissiveExposureWeight", 0);
        // A pixel wide, it crosses pixels from frame to frame, and blended with the frames before it fell into dashes (as the fly line did).
        lineSkin.SetFloat("_ExcludeFromTUAndAA", 1);
        HDMaterial.ValidateMaterial(lineSkin);
        line.sharedMaterial = lineSkin;
        // The line on the rod: off the spool, over the bail's roller and through every ring to the tip (RodModel.Thread).
        inner = new GameObject("Line on the rod").AddComponent<LineRenderer>();
        (inner.sharedMaterial, inner.shadowCastingMode, inner.motionVectorGenerationMode, inner.numCornerVertices) = (lineSkin, ShadowCastingMode.Off, MotionVectorGenerationMode.ForceNoMotion, 2);
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion; // its mesh is new every frame and knows no earlier place: blurred by that, it became a band
        line.numCapVertices = 0;
        // The fly line's leader, two metres and more of clear nylon from the line's end to the fly: drawn as the mono line is, a glint, not as
        // the end of the yellow line (Widen hands it the last pieces).
        leaderLine = new GameObject("Leader").AddComponent<LineRenderer>();
        // Clear nylon has no light of its own and mostly the water's colour: drawn in the mono line's grey glow it read as a white thread at 9:00.
        // Seen through, a third of it its own, and smooth, so that it glints only where it lies across the light.
        var leaderSkin = new Material(lineSkin);
        leaderSkin.SetColor("_EmissiveColor", Color.black);
        leaderSkin.SetColor("_BaseColor", new Color(0.7f, 0.72f, 0.7f, 0.3f));
        leaderSkin.SetFloat("_Smoothness", 0.92f);
        (leaderLine.sharedMaterial, leaderLine.shadowCastingMode, leaderLine.motionVectorGenerationMode, leaderLine.numCornerVertices, leaderLine.enabled) = (leaderSkin, ShadowCastingMode.Off, MotionVectorGenerationMode.ForceNoMotion, 1, false);
        // The float's slack line where it lies in the water, from where it comes down to the float's foot and on to the hook: wet nylon a few
        // centimetres under, hardly seen. Drawn on in the line's own glow it lay on the water from 7.5 m to the float at 12 as a white thread,
        // and seen from the eye the line in the air and that one made a sharp V under the float (float-lean-line-v, 19:54).
        sunkLine = new GameObject("Sunk").AddComponent<LineRenderer>();
        var sunkSkin = new Material(lineSkin);
        sunkSkin.SetColor("_EmissiveColor", Color.black);
        sunkSkin.SetColor("_BaseColor", new Color(0.32f, 0.36f, 0.36f, 0.35f));
        sunkSkin.SetFloat("_Smoothness", 0.6f);
        (sunkLine.sharedMaterial, sunkLine.shadowCastingMode, sunkLine.motionVectorGenerationMode, sunkLine.numCornerVertices, sunkLine.enabled) = (sunkSkin, ShadowCastingMode.Off, MotionVectorGenerationMode.ForceNoMotion, 1, false);
        MakeTackle();
        lastTip = tip = PoseRod(0);
        NewRig();
        Save.Part("catches", () => Catch.Saved(Catches, Holding && !Kneeling).ToList(), list => Catches = Catch.Loaded(list ?? new(), Pressure.All).ConvertAll(c => { c.where = c.where switch { "폭포 아래" => "폭포 밑", "잠긴 나무 만" => "잠긴 나무", _ => c.where }; return c; }), copy: true); // older names, as the map now has them; after "pressure" (MakeTackle), which Loaded reads
    }

    // Disabled while the hands hold something else: the rod goes out of sight.
    void OnEnable() => Stow(true);
    bool quits;
    void OnApplicationQuit() => quits = true;
    void OnDisable() { if (!quits && gameObject.scene.isLoaded) Stow(false); } // not while the game is quit: the rods may be gone before (the scene may still count as loaded then)

    void Stow(bool inHand)
    {
        if (!rod || !fish || !line) return;
        if (Kneeling) Stand();
        if (!inHand) fish.gameObject.SetActive(false);
        Carried = keeping = fitted = 0;
        fitting = -1;
        (netDown, netted, netBlend) = (false, false, 0); // or a net just lifted would stay hanging where it was, and its fish come back from there
        if (net) net.gameObject.SetActive(false);
        foreach (var part in new[] { rod, bobber, line.transform, inner ? inner.transform : null }) if (part) part.gameObject.SetActive(inHand);
        Dress();
        risen = inHand && !thrown && Sim?.Fish == FishState.None ? 0 : 1; // with line in the water the tip must not move
        held = true; load = -1; // the button that is down now belongs to the other thing
    }

    internal static Transform Part(string name, Mesh mesh, Material skin, Transform parent)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = skin;
        return go.transform;
    }

    /// One piece of the tackle model, its paints given by the names of its material slots.
    internal Transform Piece(string name, Transform parent, Dictionary<string, Material> looks)
    {
        var t = Instantiate(tackle.transform.Find(name).gameObject, parent, false).transform;
        var r = t.GetComponent<MeshRenderer>();
        r.sharedMaterials = System.Array.ConvertAll(r.sharedMaterials, m => looks[m.name]);
        return t;
    }

    static Transform Shape(PrimitiveType type, Material skin, Transform parent, Vector3 at, Vector3 size, float pitch)
    {
        var go = GameObject.CreatePrimitive(type);
        Destroy(go.GetComponent<Collider>());
        go.GetComponent<MeshRenderer>().sharedMaterial = skin;
        go.transform.SetParent(parent, false);
        go.transform.SetLocalPositionAndRotation(at, Quaternion.Euler(pitch, 0, 0));
        go.transform.localScale = size;
        return go.transform;
    }

    void NewRig()
    {
        Sim = new FishingSim(tip, waterAt, Random.Range(1, int.MaxValue), Way == Tackle.Lure, Wooden, Way == Tackle.Float && Ledger);
        Sim.Happened += On;
        Settle();
        taken = takenAt = null;
        wait = 0; over = 0; deep = thrown = splashed = cameDown = false;
    }

    void Say(string text) => Hint.Say(Note = text);

    /// `text` explains and is shown once in the life of a save; later it is only `later`, or nothing.
    void Teach(string key, string text, string later = null)
    {
        if (Hint.First(key)) Hint.Explain(text); else if (later != null) Hint.Say(later);
        Note = text;
    }

    /// Nothing bites in the brook here: by the same table, because of the hour or because the water is too thin for any fish.
    public static string Quiet(Spot spot)
    {
        var noon = spot;
        noon.hour = 12;
        return Species.Bites(noon) ? "물이 조용하다. 날이 밝으면 나오겠지" : "물살이 얕다. 물빛이 짙고 물이 느린 웅덩이를 찾아 던지세요";
    }

    /// Set by the guide: the task is at the brook and one stands at the lake. Then nothing says to throw farther here.
    public bool Brookward { get; set; }
    string Shallow => Brookward ? ShallowFly : "너무 얕습니다. 오른쪽 버튼을 누르고 줄을 끝까지 감은 뒤, 왼쪽 버튼을 더 오래 눌렀다 놓아 멀리 던지세요";

    void On(FishingEvent e)
    {
        Notebook.Fished(e, kg, Sim.LineLength, kind, takenAt, Way == Tackle.Fly ? Nymph ? "nymph" : "fly" : Way == Tackle.Lure ? "lure" : Sim.Ledger ? "ledger" : "float", Way == Tackle.Float && Bait != None ? Pouch.Name(Bait) : "");
        // The fight is over, landed or lost: what it said about reeling no longer applies, whatever is done with the fish now.
        if (e is FishingEvent.Landed or FishingEvent.ThrewHook or FishingEvent.LineBroke or FishingEvent.Snagged or FishingEvent.Spooked or FishingEvent.SpatHook) Hint.Drop("물고기가 걸렸다!", "hooked");
        switch (e)
        {
            case FishingEvent.Splash:
                var f = Sim.FloatPosition;
                splashed = true;
                landing = 1.5f;
                Plop(f);
                if (Sim.Lure) { LureDown(); break; }
                var spot = Here(waterAt - GroundAt(f));
                deep = Species.Bites(spot);
                // Where a shoal stands the next one is not long in coming.
                wait = Catches.Count > 0 && Species.Of(Catches[^1].kind) is { shoals: true } && Catches[^1].where == Where() && Save.Clock() - Catches[^1].hours < 1 ? Random.Range(1f, 4f) : Random.Range(5f, 16f);
                if (deep) { if (Sim.Ledger) Teach("ledger", "봉돌이 바닥에 닿았다. 낚싯대 끝이 톡톡 떨 때는 기다리고, 쑥 끌려가면 왼쪽 버튼으로 챕니다"); else Teach("float", "찌가 톡톡 흔들릴 때는 기다리고, 쑥 잠기거나 떠올라 옆으로 누우면 왼쪽 버튼으로 챕니다(낚싯대를 휙 당기기)"); TeachSpate(); TeachPressure(f); }
                else if (spot.waters == Waters.Stream) Say(Quiet(spot));
                else if (spot.waters == 0) Say("따뜻한 물이라 물고기가 없다. 줄을 감아 들이고 호수나 개울에 던지세요");
                else { Say(Shallow); wait = 60; }
                break;
            case FishingEvent.Hooked:
                if (Way == Tackle.Float && Lamplight.Edge(Sim.FloatPosition) > 0.5f) Hint.Once("lie-Lamp", "등불 빛의 가장자리에서 물었다. 빛에 모인 작은 것을 큰 물고기가 노립니다");
                (taken, takenAt, hookedAt, takenLie) = (Where(), Reach(), Sim.FishPosition, Read(Sim.FloatPosition).Best.lie); Hint.Past(); /* the bell's "strike now" as well: it stood on under the fight */ Teach(Hint.Told("hooked") ? "hooked 2" : "hooked", "물고기가 걸렸다! 오른쪽 버튼을 누르고 감으세요. 달아나 줄이 풀려 나가면 손을 떼세요", Who.nature.hugs ? "묵직하다. 바닥으로 파고든다" : "물고기가 걸렸다!"); break;
            case FishingEvent.Landed:
                Brought();
                CaughtKg = kg;
                air = 0;
                string by = Way == Tackle.Fly ? (Nymph ? "nymph" : Pattern < 3 ? "fly:" + Pattern : System.FormattableString.Invariant($"tied:{Dressed.shade:0.##}:{Dressed.size:0.##}") + TiedBy(Pattern - 3)) : Way == Tackle.Lure ? Carved >= 0 ? Carving.By(Carved) : "lure" : Sim.Ledger ? (Bait != None ? "ledger:" + (int)Bait : "ledger") : Bait != None ? "bait:" + (int)Bait : "float"; // before the bait is taken off
                PutOn(None);
                string again = Returns.Met(kind, takenAt, kg, Catches, Save.Clock());
                Catches.Add(new Catch { kind = kind, kg = kg, hours = Save.Clock(), where = taken ?? Where(), reach = takenAt, released = Who.spared, by = by, x = hookedAt.x, z = hookedAt.z, lie = (int)takenLie });
                LookCarved(); // it leaves the marks of its teeth
                if (kind == Species.Eel) Hint.Once("eel slips", "뱀장어는 미끈거려 손에서 자꾸 빠져나가려 한다");
                Pressure.Add(hookedAt, Save.Clock(), true); // where it was hooked, not where it was brought in; half now, the other half if it is kept
                over = 1e9f;
                mayRelease = Hint.First("release"); // told with the first fish, while it hangs there
                Say(kind == Old ? $"{Old}, {Weight(kg)}. 옆구리에 오래된 흉터가 있다" : $"{kind} {Weight(kg)}" + (Who.spared ? ". 지켜야 하는 물고기다" : "") + again);
                if (ashore) Hint.Later(1.4f); // till then it comes up from the feet right behind the words (WalkCheck.Landed)
                break;
            case FishingEvent.Spooked: Say(scared ?? Missed(true)); wait = Random.Range(8f, 20f); break;
            case FishingEvent.SpatHook: Say(Missed(false)); PutOn(None); wait = Random.Range(6f, 16f); break;
            case FishingEvent.Snagged: Teach("snagged", "쏘가리가 바위틈에 박혔다. 다음에는 걸자마자 오른쪽 버튼으로 세게 감으세요", "바위틈에 박혔다"); wait = Random.Range(8f, 20f); if (Way == Tackle.Fly) over = 1.2f; break;
            case FishingEvent.ThrewHook: Teach("threw", "줄이 늘어져 바늘이 빠졌다. 물고기가 다가오면 오른쪽 버튼으로 얼른 감으세요", "바늘이 빠졌다"); wait = Random.Range(8f, 20f); if (Way == Tackle.Fly) over = 1.2f; break;
            case FishingEvent.LineBroke: Parted(); PutOn(None); over = 2.5f; if (Way == Tackle.Lure) LoseLure(); break;
            // Not in the second the float moves, when the eyes must be on it: after the strike or the miss, when the hands are free (Hint.Hold).
            case FishingEvent.Take when Who.nature.lifts && !Sim.Ledger: Hint.Once("lift", "찌가 솟아 누운 것이 붕어의 입질이었다"); break; // the float hint speaks of sinking
            case FishingEvent.Take when Who.nature == Nature.Digger && Way == Tackle.Float && !Sim.Ledger: Hint.Once("slide", "찌가 천천히 미끄러져 간 것이 메기의 입질이었다. 그때 왼쪽 버튼으로 챕니다"); break;
            case FishingEvent.Leapt: Burst(0.7f, 5, 0.6f * global::Rings.Heft(kg, Sim.FishVelocity.y)); break;
            case FishingEvent.FellBack: Burst(1 + fish.Length * 2, 9, global::Rings.Heft(kg, Sim.FishVelocity.y)); break;
        }
    }

    public static string Weight(float kg) => kg < 0.3f ? $"{kg * 1000:0}g" : $"{kg:0.0}kg";

    /// The place of a catch, by the map's names; the lie of an old fish keeps its own, finer name, as the notebook's line about it has it.
    string Where()
    {
        if (OldTrout.Near(Sim.FloatPosition) is { } spot) return spot;
        if (last == pond && pond) return "거울 못";
        if (last && last == Tarn.Water) return "산정 호수";
        if (Brook.InPool(Sim.FloatPosition)) return "폭포 밑";
        if (InStream) return "개울";
        var p = new Vector2(transform.position.x, transform.position.z);
        if (Island.On(transform.position)) return "섬";
        if (Rower.Under && Landscape.ShoreDistance(p.x, p.y) < -60) return "호수 한가운데";
        return (p - Sites.Bay).magnitude < 90 ? "잠긴 나무" : (p - home).magnitude < 150 ? "동쪽 물가" : "먼 물가";
    }

    static bool AtMouth(Vector3 f) => (new Vector2(f.x, f.z) - Grounds.Where(Feeding.Ground.Mouth)).magnitude < 30;

    /// Of Beats.All the one the line lies at, or null (the pond, the tarn, the spring).
    public string Reach()
    {
        var f = Sim.FloatPosition;
        if (last && (last == pond || last == Tarn.Water)) return null;
        if (Brook.InPool(f)) return Beats.Pool;
        if (InStream) return Slow(f) ? Beats.Bend : Beats.Run;
        var at = new Vector2(f.x, f.z);
        return (at - Island.Centre).magnitude < Island.Reach + 25 ? Beats.Isle : AtMouth(f) ? Beats.Mouth : (at - Sites.Bay).magnitude < 90 ? Beats.Wood : Rower.Under && waterAt - GroundAt(f) > 5 ? Beats.Drop : Beats.Shore;
    }
    /// The brook takes its time there on a day of ordinary water.
    public static bool Slow(Vector3 p) => Brook.Drift(p).magnitude < 0.42f * Stream.Flow;

    // At the hot spring the terrain lies under the model of the rock, which is what float, line and hook have to rest on.
    /// The ground as one sees it: the stones in and along a brook lie up to 0.3 m over the ground under them.
    public float SeenBed(Vector3 p) => Brook.Bed(new Vector2(p.x, p.z), out float y) ? Mathf.Max(GroundAt(p), y + 0.08f) : GroundAt(p);
    /// Where the rig truly lets go against where Lands reckons it, along the throw, for each load: a short throw leaves the tip at once and
    /// further out, a long one is let go while the rod is still behind (Launch at 0.25 s or 60 degrees up). Measured by TackleCheck.RodCastCurve:
    /// without it the ring and the splash lay up to 1.7 m apart (float, 0.9 s). Measured again with the hands of 10f6eb14 (the rod 30 to 45 ms
    /// after the hand): the old table then said up to 1.1 m too far (float, 1.35 s). Again with the rod 25 cm out to the right (arms, 2027-01-02): the
    /// rig came down 0.15 to 0.36 m further than said (float), -0.24 to +0.16 (lure), each added; aside -0.43 to +0.14 m, left as it is.
    static readonly float[] FloatLets = { 0.97f, 0.97f, 0.68f, 0.14f, -0.79f, -0.85f, -1.17f, -1.96f, -2.48f, -2.58f, -2.63f, -1.98f, -2.12f }, LureLets = { 0.39f, 0.39f, 0.26f, 0.35f, 0.4f, 0.29f, 0.29f, 0.01f, -0.4f, -0.89f, -0.77f, -0.2f, 0.16f };
    bool CanThrow => !thrown && Sim.LineLength < 1.2f && Sim.Fish == FishState.None && over == 0 && !Kneeling && Way != Tackle.Fly && !Changing && !(Bare && Way == Tackle.Lure);
    /// The throw for a load: up a third over where the eye looks (its tilt within -30 and 20 degrees), the spinning rod's lighter line a little faster.
    Vector3 ThrowSpeed(float load)
    {
        var aim = Quaternion.AngleAxis(Mathf.Clamp(eye.eulerAngles.x > 180 ? eye.eulerAngles.x - 360 : eye.eulerAngles.x, -30, 20), eye.right)
            * Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized;
        // The float rod's tip lets go 2 m further out and a metre higher: for the same short throws it is given less, or a click went 5.3 m.
        return (aim + Vector3.up * 0.65f).normalized * (FishingSim.Pace(load, Way == Tackle.Lure) * Gear.Throw(load));
    }
    /// Where the float or the lure would come down, on the water or the ground, if the button were let go now; null when nothing is being
    /// loaded (for the fly see FlyLands). From the release point, the rig under the tip, the rod some 50 degrees up over
    /// the aim, with the throw's speed and its drag in flight as FishingSim has it; within a metre or so of where it lands (TackleCheck.RodCastCurve).
    /// Asked every frame: no allocation.
    public Vector3? Lands
    {
        get
        {
            if (Way == Tackle.Fly) return FlyLands();
            if (Sim == null || !rod || !(load > 0) || !CanThrow) return null;
            var v = ThrowSpeed(load);
            // The rig where it lets go: under the tip, some 50 degrees up ahead of the hand, on the line it hangs from. Reckoned at the tip 62
            // degrees up, the short throws went 1.3 m further than said, and at 45 the long ones 2 m shorter (Logs/tackle-edit/03-rods-castcurve).
            var p = rod.position + (new Vector3(v.x, 0, v.z).normalized * 0.64f + Vector3.up * 0.77f) * RodLength + Vector3.down * 0.6f;
            const float h = 1 / 120f;
            for (int i = 0; i < 1200; i++)
            {
                v.y -= 9.81f * h;
                v /= 1 + FishingSim.FlightDrag * v.magnitude * h;
                p += v * h;
                float under = Mathf.Max(GroundAt(p), WaterLevel.Still(p));
                if (p.y <= under) { p.y = under; return p + new Vector3(v.x, 0, v.z).normalized * FishingSim.Keyed(Way == Tackle.Lure ? LureLets : FloatLets, load); }
            }
            return p;
        }
    }

    float GroundAt(Vector3 p) => ground.SampleHeight(p) + ground.transform.position.y is var y && (new Vector2(p.x, p.z) - Basins.Centre).sqrMagnitude < Basins.Rock * Basins.Rock ? Basins.Seen(new Vector2(p.x, p.z), y) : y;

    void LateUpdate()
    {
        if (Time.timeScale == 0) load = Mathf.Min(load, 0); // a cast being loaded is given up, not thrown on the way back
        else if (Time.deltaTime > 0) Tick(Mathf.Min(Time.deltaTime, 0.1f)); // the frame that ends a pause still has 0, and speeds would become NaN for good
    }

    public void Tick(float dt)
    {
        if (Sim != null && Sim.Fish == FishState.Landed && !Kneeling) air += dt;
        if (Sim != null && (Fighting || Sim.Fish == FishState.Nibbling || Sim.Fish == FishState.Landed && lift < 1 || Kneeling)) Hint.Hold(); // the hands are full: nothing new to read now
        if (!bot)
        {
            Hold = Controls.LeftHeld && Cursor.lockState == CursorLockMode.Locked;
            Reel = Controls.RightHeld && Cursor.lockState == CursorLockMode.Locked;
        }
        if (Elsewhere) Hold = Reel = false;
        risen = Mathf.Min(1, risen + dt / 0.4f);
        bool pressed = Hold && !held, released = !Hold && held, letGo = Reel && !wound;
        (held, wound) = (Hold || Elsewhere, Reel || Elsewhere); // what is still down when they come back was not meant for it
        if (Far)
        {
            if (pressed || letGo) Hint.Say("낚싯대는 내려놓은 자리에 있습니다. 곁으로 가서 F로 드세요");
            pressed = letGo = Hold = false;
        }
        if (laid && !letGo) Reel = false; // nor does a button held since then take it up
        if (Fetching) Reel = false; // the hand has left the handle for the net; held on, the button winds again once the hoop is in the water
        if (Kneeling) pressed = released = false;
        if (Answers &= Rung) pressed |= !Elsewhere;
        Laying(dt, pressed);
        // The eye stooped or risen before the rod is posed, bent and the sim given its tip: after them (as it was), taking the rod up from its rest
        // moved the eye and with it the drawn rod 30 to 50 cm from the tip the sim and the line had, every frame (walk/488 rising-before-after).
        Stooping(dt);
        if (Sim.Fish == FishState.Landed && !Kneeling)
        {
            bool near = lift > 0.7f && !(aboard && lift < 1) && Bank(out bank);
            bool spared = Who.spared;
            if (lift > 0.5f) Hint.Offer(spared ? near ? "오른쪽 버튼  놓아주기" : "물에 발을 담그고 서면 놓아줄 수 있습니다" : near ? "왼쪽 버튼  챙기기        오른쪽 버튼  놓아주기" : mayRelease ? "왼쪽 버튼  챙기기.  물에 발을 담그고 서면 오른쪽 버튼으로 놓아줄 수도 있습니다" : "왼쪽 버튼  챙기기");
            if (near && (letGo || spared && pressed)) Kneel();
            if (spared) pressed = false;
            // Kept before the hands have it, it waits for them: taken at once it came by itself, out of the net through the mesh.
            if (toKeep |= pressed) pressed = lift >= (aboard ? 1 : Clear); // from over the side the body comes back first
        }

        if (thrown && Reel && Sim.LineLength < 1.2f && CameDown && Sim.Fish == FishState.None) thrown = splashed = deep = cameDown = false;
        bool ready = CanThrow;
        // Told to one who stands at the water with the rod and does not know what to do with it.
        idle = ready && load <= 0 && (transform.position - stood).magnitude < 0.2f * dt && GroundAt(transform.position + transform.forward * 4) < Still(transform.position + transform.forward * 4) - 0.02f ? idle + dt : 0;
        // "The longer, the further" not at a brook, where a lure went over the water and up the far bank right after it.
        if (idle > 3 && Way != Tackle.Fly && Hint.Clear) Hint.Once(Way == Tackle.Lure ? "cast lure" : "cast", float.IsNaN(Brook.Level(transform.position + transform.forward * 4)) ? "왼쪽 버튼: 누르고 있다 놓으면 던집니다. 오래 누를수록 멀리" : "왼쪽 버튼: 짧게 눌렀다 놓으면 웅덩이 안에 던집니다"); // the fly rod has its own
        pressed |= TapStrikes; // a twitch begun just before the take and still held is the strike, as with a real rod
        if (pressed && Sim.Fish == FishState.Landed) { keptOff = Eel ? fish.Neck.position - eye.TransformPoint(Hung) : fish.transform.position - Armful().at; if (TryGetComponent<Camper>(out var camper)) camper.GiveFish(kg, kind); Showed(); Pressure.Add(hookedAt, Save.Clock(), true); Cut(); keeping = KeepSeconds; if (Catches.Count > 1) Hint.Once("notebook", Notebook.Told); NewRig(); ready = false; held = true; load = -1; }
        else if (pressed && !ready && over == 0 && !Changing && (Way == Tackle.Float || Struck())) { bool twitch = Way == Tackle.Lure && Sim.Fish == FishState.None; Sim.Strike(); if (twitch && Sim.Fish == FishState.None) (flick, flickFor, flickOver, tappedAt) = (-420, 0.08f, 0.08f, clock); else struckAt = clock; } // a twitch of the lure rod only a short flick of the tip, some 12 degrees
        if (load <= 0) pressedFor = 0;
        if (ready && Hold && load >= 0) { pressedFor = Mathf.Min(pressedFor + dt, FullPress); load = LoadAfter(pressedFor); }
        if (over > 0 && over < 1e8f && (over -= dt) <= 0) { over = 0; NewRig(); }

        // The throw's push given in the arm's own small steps below: added for the whole frame at its start, a 77 ms frame threw the rod
        // forward early and the rig hung 17 cm further out when let go than at 16 ms (TackleCheck.RodCastSteps).
        // The arm: draws the rod back while loading, whips it forward on release, and settles.
        // Drawn back past upright within 0.8 s, the float rod drifting on to 110 or 120 degrees, the spinning rod only just past it (reference-rods.md);
        // at -70 over the whole load it stood straight up when let go.
        // Drawn back the further the longer it is loaded, quick at first and slower towards the full throw, so that the arm tells how much is in it.
        // A strike begins softly, is up in some 0.3 s, and with a fish on the arm stays up there for a good second while it pulls (TSUUmWgg2oA at 47.9 to 49.2 s):
        // flicked, the hand sprang up in 0.1 s and sank back at once.
        bool lifts = Way != Tackle.Fly && load <= 0 && clock - struckAt < (Sim.Fish == FishState.Hooked ? 1.2f : 0.4f);
        strikes = Mathf.MoveTowards(strikes, lifts ? 1 : 0, dt / (lifts ? 0.28f : load > 0 ? 0.3f : 0.9f));
        // The fish jerks at it meanwhile, never evenly: the arm gives at once and recovers slowly. Held still it was one and the same picture for half a second.
        bool jerks = lifts && strikes > 0.9f && Sim.Fish == FishState.Hooked && Mathf.Sin((clock - struckAt) * 11 + 2 * Mathf.PerlinNoise(clock * 0.9f, 17)) > 0.3f;
        jerked = Mathf.MoveTowards(jerked, jerks ? 1 : 0, dt / (jerks ? 0.14f : 0.4f));
        yields = Mathf.SmoothStep(0, 1, jerked) * (0.5f + Mathf.PerlinNoise(clock * 0.8f, 23));
        // Let go at the start of the frame, before the arm is moved through it: checked after, the forward sweep began a frame late, 77 ms
        // at 13 frames a second, while the rig swung on under the tip (TackleCheck.RodCastSteps).
        bool letGoNow = released && load > 0 && ready;
        if (letGoNow)
        {
            float power = load > 0.12f ? load / FullLoad : 0;
            // Let go not at the start of the forward stroke but at the release point, when the blank has loaded under the rig and begins to
            // unload (see below for when). Let go at once, the lure flew while the rod
            // still bent under it (Logs/tackle-edit/01-rods-throw).
            (throwIn, throwAt, throwPower) = (Way == Tackle.Fly ? 0 : 0.25f, ThrowSpeed(load), power);
            if (throwIn <= 0) Launch();
            // A soft sweep forward, under half a second (reference-rods.md), given over 0.2 s: thrown at once, the butt went from rest to 450 degrees a
            // second in a frame and the blank bent over by 80 and hung so after the stop.
            // The spinning rod's flick is short and hard: it loads the stiffer blank deeper and it snaps back straight sooner.
            (flick, flickFor, flickOver) = (Way == Tackle.Float ? 520 : 900) * Mathf.Max(power, 0.2f) is var push ? (push, Way == Tackle.Lure ? 0.07f : 0.2f, Way == Tackle.Lure ? 0.07f : 0.2f) : default;
            if (power > 0) castArm.Throw();
        }
        float rest = load > 0 && !letGoNow ? (Way == Tackle.Lure ? -76 : -92) * Mathf.Sin(Mathf.Min(1, load / FullLoad) * Mathf.PI / 2)
            : Mathf.Lerp(Sim.Fish == FishState.Hooked ? -6 : -34 * sunk, (Way == Tackle.Lure ? -17 : -2) + 6 * Mathf.InverseLerp(0.35f, 1.2f, clock - struckAt) + 7 * yields, Mathf.SmoothStep(0, 1, strikes));
        // The float rod, 3.6 m, struck 31 degrees up stood out of the top of the view with all its bend for the 1.2 s after (TackleCheck.RodStrikeView:
        // the tip in 24 to 55 % of the frames): as filmed (TSUUmWgg2oA 47.7 s) the strike takes the hand up and across, the rod lies across the
        // picture, hardly higher than it was. The spinning rod, 2.1 m, stays in view at 25.
        // After the throw the rod stops some 45 degrees up, pointing after the lure, and sinks to the waiting pose as the line runs out
        // (reference-rods.md). It went on down to near level at once.
        bool reaching = load <= 0 && (throwIn > 0 || thrown) && Way != Tackle.Fly && Sim.Fish == FishState.None && sunk <= 0 && Followed < Reaches;
        reached = Mathf.MoveTowards(reached, reaching ? 1 : 0, dt / (reaching ? 0.32f : 0.7f));
        followRest = load <= 0 && (follow > 0 || reached > 0) && Way != Tackle.Fly && Sim.Fish == FishState.None ? (-13 + 7 * Mathf.InverseLerp(0.35f, 1.25f, Followed)) * (Followed < 0.35f ? 1 : Mathf.SmoothStep(0, 1, reached)) : 0;
        if (followRest < 0) rest = followRest;
        // The spinning rod's forward stroke is a snap, over in 0.2 to 0.3 s: a stiffer arm for it while the throw goes on; the float rod's a sweep.
        float stiff = strikes > 0 ? 900 : Way == Tackle.Lure && follow > 0 ? 420 : 160, damp = 2 * Mathf.Sqrt(stiff) * (25 / (2 * Mathf.Sqrt(160)));
        crossedAt = -1;
        for (float left = dt; left > 0; left -= 0.004f)
        {
            float h = Mathf.Min(left, 0.004f);
            if (flickFor > 0) { float part = Mathf.Min(h, flickFor); swingSpeed += flick * part / flickOver; flickFor -= part; }
            swingSpeed += ((rest - swing) * stiff - swingSpeed * damp) * h; // critically damped: swung past and back, the butt turned against the blank still unloading after a throw and the tip hung low
            swing += swingSpeed * h;
            if (crossedAt < 0 && swing > -28) crossedAt = dt - left + h; // when in this frame the butt came up to the release point
        }
        // The hand leads and the rod comes 30 to 45 ms after it, its tip last. Begun in the same frame, the rod seemed to move the arm.
        trails = Way == Tackle.Fly ? 0 : (trails + swing - swung) * Mathf.Exp(-dt / 0.06f);
        swung = swing;

        // At the release point: the butt come forward to some 60 degrees up, 11 o'clock, or the time it takes at the latest. Let go by the clock
        // alone, a long draw had the rod still far behind the head and a 0.8 s float cast landed 22 m out instead of 26.
        // When within the frame, not at its end: let go once a frame, a cast at 77 ms frames flew from 0.11 s later in the sweep, the rig swung
        // twice as far out under the tip, and it came down 0.5 m off the one at 16 ms, either way (TackleCheck.RodCastSteps). The sim is
        // ticked up to that moment, given the throw, and ticked on (Tick, below).
        if (throwIn > 0 && (throwIn - dt <= 0 || swing > -28)) { launchIn = Mathf.Clamp01(Mathf.Min(throwIn, crossedAt >= 0 ? crossedAt : dt) / dt); throwIn = 0; }
        else if (throwIn > 0) throwIn -= dt;
        if (released) { if (load > 0 && ready) follow = FollowThrough; load = 0; }
        follow -= dt;
        clock += dt;
        castArm.Step(dt);
        walking = Mathf.MoveTowards(walking, feet && !Flying ? Mathf.Min(feet.Pace / 2.4f, 1.8f) : 0, dt / 0.35f);
        if (feet && feet.Pace > 0.3f) stride = feet.Stride; // standing still, it dies away from where it was

        if (Flying) (swing, swingSpeed) = (FlyTick(dt), 0);
        fightHold = Mathf.MoveTowards(fightHold, Sim.Fish == FishState.Hooked && netLift < 0.5f ? 1 : 0, dt / 0.7f);
        fought = fightHold > 0 ? fought + dt : 0;
        // The side the rod leans to: away from the fish when it is off to a side, as side strain, so that the line stays in view; with the fish
        // ahead from side to side, some five seconds a side (reference-rods.md), from where the strike took it.
        var fishAt = eye.InverseTransformPoint(Sim.HookPosition);
        // The strike goes up on the side where the fight will hold it (below): led across to the left first, the rod swept over and stood up again on the right within half a second.
        if (Sim.Fish != FishState.Hooked && strikes <= 0) strikeSide = fishAt.z > 0.5f && fishAt.x > 0.2126f * fishAt.z ? -1 : 1; // 12 degrees
        float ahead = strikeSide * Mathf.Sin((fought + 1) * Mathf.PI / 5), offTo = 0.25f * Mathf.Abs(fishAt.z);
        float leanTo = fishAt.x < -offTo ? 1 : fishAt.x > offTo ? -1 : ahead / Mathf.Sqrt(ahead * ahead + 0.08f) * Mathf.Sqrt(1.08f);
        // The float rod comes to its best pose, upright on the far side of the fish, as the fight goes on with the fish ahead as well: on the side
        // away from where the fish last went, out of a dead zone of 8 degrees so that it never swings to and fro over a fish in the middle.
        float azNow = fishAt.z > 0.5f ? Mathf.Atan2(fishAt.x, fishAt.z) * Mathf.Rad2Deg : 0;
        // Where the fish is going across, not only where it is: leaning over only once it was beyond the middle, the rod still leaned the old way
        // while the fish came across in front, its bend seen end on as a hairpin for 1.5 s (swap2-rl-eye). A fish that only stands there keeps the
        // dead zone.
        crossing = Mathf.Lerp(crossing, dt > 0 ? (fishAt.x - fishWasX) / dt : 0, 1 - Mathf.Exp(-3 * dt));
        fishWasX = fishAt.x;
        float azSoon = fishAt.z > 0.5f ? Mathf.Atan2(fishAt.x + crossing * 1.2f, fishAt.z) * Mathf.Rad2Deg : 0;
        // The float rod, held in the right hand to the right of the eye, shows its bend only where the line draws the tip across the view: a fish
        // ahead or a little right is fought with the rod upright on the right, the bend opening to the left (fish ahead: seen 113 deg against 140 with
        // the rod over on the left, RodFloatAwaySweep). Only beyond 12 degrees right, and back under 4, does it go over to the left side.
        // All three rods (the lure and fly rod read as a stick too with the fish 6 to 9 degrees right, 166 and 155 deg, arms' sides-1230).
        // Over to the left beyond 12 degrees right, back under 4, and at least 2 s on a side unless the fish goes beyond 30: one wandering about
        // the limit sent it to and fro. Later, at 20 and 10, the upright rod read as a stick with the fish 13 to 16 degrees right (seen 159 to 171
        // deg, 04-rods-poseab); what went wrong at 12 was the hands, 16 of their 40 cm over, now tied to the rod (sideRight).
        // The line nearly all in, the angler holds the rod still over the water and waits for the fish to tire: going on after every swing of it from side to side, the rod whipped a small one through the air for 4 s.
        brief = Sim.Fish == FishState.Hooked && Sim.LineLength < (brief ? 2.5f : 1.5f);
        flyNear = Mathf.MoveTowards(flyNear, brief && Way == Tackle.Fly ? 1 : 0, dt / 1.5f);
        if (brief) lastSide = -1; // on the right: over on the left it read as a stick with the fish hidden behind it
        else if (Sim.Fish == FishState.Hooked && FloatAheadRight)
        {
            float want = PoseB || azNow > 12 ? 1 : azNow < 4 ? -1 : lastSide;
            if (want != lastSide && (clock - sidedAt > 2 || Mathf.Abs(azNow) > 30)) (lastSide, sidedAt) = (want, clock);
        }
        else if (Sim.Fish != FishState.Hooked) (lastSide, sidedAt) = (-strikeSide, -99); else if (LeadCrossing && Mathf.Abs(crossing) > 0.6f && Mathf.Abs(azSoon) > 8) lastSide = Mathf.Sign(azSoon); else if (Mathf.Abs(azNow) > 8) lastSide = Mathf.Sign(azNow);
        // Into that pose straight after the strike, in 0.8 s: held over to the left for the first 2 to 3 s first, the rod read as a stick there.
        bool settles = Sim.Fish == FishState.Hooked && (FloatAheadRight || Way == Tackle.Float && fought > 1.2f);
        float settling = fought < 2 ? 0.8f : 1.2f; // later a change of side a little slower, as the fish comes over
        if (settles) leanTo = -lastSide;
        leanSide = Mathf.MoveTowards(leanSide, Sim.Fish == FishState.Hooked ? leanTo : strikeSide, dt / (settles ? settling * 0.5f : 0.8f)); // from -1 to 1 in 0.8 s after the strike, 1.2 s later on
        // The float and spinning rods are carried over to their side till the butt is some 55 degrees off the way to the fish, less under a light
        // pull, which does not bend the tip back into the view; never further over than the view holds.
        // A fish off to a side gets the whole 55 degrees: with less the rod stood upright in the middle of the view and the bend toward the
        // line, off to the side, was small (right-float-eye, right-lure-eye).
        float fishAz = settles && (brief || Mathf.Abs(azNow) < 27) ? lastSide * 27 : azNow; // ahead, it stands as for a fish 27 degrees off, the side it chose
        if (!brief) pulled = Mathf.MoveTowards(pulled, Sim.Fish == FishState.Hooked ? Mathf.Clamp01((Sim.Tension - 1.5f) / 3.5f) : 0, dt / 0.6f);
        // The float rod with the fish to a side stands nearly upright on the far side of the fish, its arch over the sky opening towards it,
        // the best bow from the eye (over-float-eye-b, fish to the left, rod upright on the right). With the fish to the right the same pose
        // mirrored: the hand over to the left, so that the rod turned 28 degrees left stands upright there as it does on the right. Led across to the left instead, the rod lay along the view.
        // The hands go over to the left as far as the rod has gone over (leanSide), not by the fish's bearing: the whole 40 cm whenever it lies
        // over on the left, none while it stands upright on the right.
        sideRight = FloatAheadRight ? Mathf.SmoothStep(0, 1, Mathf.Clamp01(-leanSide)) : Mathf.MoveTowards(sideRight, Mathf.Clamp01(fishAz / 30), dt / (settles ? settling : 0.8f));
        sideOn = Mathf.MoveTowards(sideOn, Way == Tackle.Float ? Mathf.Clamp01(Mathf.Abs(fishAz) / 30) : 0, dt / (settles ? settling : 0.8f));
        acrossTo = Mathf.MoveTowards(acrossTo, !float.IsNaN(YawTest) ? YawTest : Mathf.Lerp(Mathf.Clamp(fishAz + leanSide * (Way == Tackle.Float ? FloatAway : 55) * Mathf.Lerp(Way == Tackle.Float ? FloatAcross : FightAcross, 1, Mathf.Abs(fishAz) / 30) * Mathf.Lerp(0.65f, 1, brief ? 0 : Mathf.Clamp01(Sim.Tension / 5)), Way == Tackle.Float ? -FloatLeft : -55, Way == Tackle.Float ? 34 : 40), 0, 0) + (Way == Tackle.Fly ? 0 : RightTurn * Mathf.Clamp01(leanSide)), (brief ? 25 : 90) * dt);
        // A fish close in under the rod: the angler lowers it to the side, so that butt and line never close to less than some 60 degrees, as
        // one does to save the rod. Held high over a fish at the feet, the fly rod folded into a hairpin (bend2-fly-eye).
        float opens = 180;
        if (Sim.Fish == FishState.Hooked && Sim.Line.Length > 1)
        {
            // As the blank lies, from its bent tip: from where a straight rod's tip would be it still read 95 while the line ran back at 50.
            var bent = Beam().Points;
            opens = Vector3.Angle(bent[1] - bent[RodBeam.Nodes - 1], Sim.Line[1] - bent[RodBeam.Nodes - 1]);
        }
        // The float rod, 3.6 m, half as far and slower: lowered 50 degrees and turned 40 in 0.3 s it went down out of the picture with only the
        // cork across it, and jerked over its tip flipped back in a kink (RodBendFloatNear).
        var nearBy = Sim.HookPosition - eye.position; nearBy.y = 0;
        closing = Mathf.MoveTowards(closing, nearBy.sqrMagnitude < 36 ? Mathf.Max(brief ? closing : 0, Mathf.Clamp01((85 - opens) / 25)) : 0, dt / NearTime); // only for a fish within 6 m: further out the fly rod held up against a run closes to 60 as it should
        retake = Mathf.MoveTowards(retake, 0, dt / 1.3f);
        Sim.Calm = Kneeling ? 1 : retake;
        hanging = Mathf.MoveTowards(hanging, Sim.Fish == FishState.Landed && lift > 0 && !InHand && !netted && !ashore && !fromNet ? 1 : 0, dt / (InHand ? 1.1f : 0.35f)); // the fish in the hand, the rod sinks at ease: in a third of a second it fell
        // The fly lying on the water, the rod comes down to a little under level, the tip half a metre over the water and a little to the right,
        // pointing after the fly: held up at 13 degrees the line from the tip still hung down to the water like a pole in front of the eye
        // (Logs/tackle-edit/01-rods-flywater). Up again at once as a cast begins.
        bool resting = Way == Tackle.Fly && Flying && cast != null && !cast.Casting && cast.Wet;
        // Up with the lift; struck, up over 0.3 s as a strike lifts the rod (over 0.15 s it stood from the water to upright between two
        // pictures 0.1 s apart, Logs/tackle-edit/02-rods-flytake).
        aimed = Mathf.MoveTowards(aimed, Way == Tackle.Fly && cast != null && (cast.Casting || Lifting > 0) ? 1 : 0, dt / 0.25f);
        lowered = Mathf.MoveTowards(lowered, resting && Lifting <= 0 ? 1 : 0, dt / (resting && Lifting <= 0 ? 0.8f : Lifting > 0 ? clock - struckAt > 1 ? 0.5f : 0.4f : 0.3f));
        // Down for a run over 0.6 s, up again over 1.5 s: turned at once, the hand threw the blank about and the tip, left behind, curled away
        // from the taut line for a moment (an S, 0.1 m against an 8 N pull, TackleCheck.RodRun).
        // Fully down from 0.3 m/s of line going out: a 2 kg trout's rush is no faster, and at half down a run could not be told from holding.
        // Kept through all that comes before the hook is set: a fish following, nosing, taking (Chase, Sim.Fish Taking). Let go only by the strike
        // or a fish on, or the rod would rise by itself and give the take away before the player struck.
        bool working = Way == Tackle.Lure && splashed && !Sim.Stuck && load <= 0 && Sim.Fish is not (FishState.Hooked or FishState.Landed) && struckAt < clock - 0.05f;
        bool struck = Sim.Fish == FishState.Hooked || struckAt >= clock - 0.05f; // the strike lifts it out of the low pose quickly
        HeldYaw(dt);
        retrieving = Mathf.MoveTowards(retrieving, working ? 1 : 0, dt / (working ? 0.6f : struck ? 0.25f : 0.6f));
        bool busy = Reel && (splashed || resting) && Sim.Fish != FishState.Landed;
        handsUp = Mathf.MoveTowards(handsUp, busy ? 1 : 0, dt / (busy ? 0.5f : 0.9f));
        // While the spoon sinks on an open bail the rod points at it, tip low, the eye on the line: held off across the body as for winding,
        // the slack fell from the tip and ran back out to the spoon across the blank in a V (Logs/tackle-edit/04-rods-rest).
        sinking = Mathf.MoveTowards(sinking, working && Sim.Spooling ? 1 : 0, dt / 0.4f);
        lowered2 = Mathf.MoveTowards(lowered2, strikes > 0.5f || brief ? 0 : Mathf.Clamp01(running / 0.3f), dt / (running > 0.15f ? 0.6f : 1.5f));
        // Pumping the spinning rod against a fish that holds: off the handle the rod comes up slowly, 1.5 s to the top, as far as the pull asks;
        // winding it goes down again, never faster than the reel takes the line in that its tip gives (or the line falls slack). None in a run,
        // none within 6 m, where the rod is lowered to the side (closing).
        float pumpTo = Way == Tackle.Lure && Sim.Fish == FishState.Hooked && running < 0.08f && lowered2 < 0.05f && nearBy.sqrMagnitude >= 36 ? PumpUp * pulled : 0;
        float takesIn = Mathf.Rad2Deg * winding * 0.7f / Mathf.Max(1, Vector3.Distance(rod.position, tip)); // degrees a second the tip may come down
        pump = pumpTo <= 0 ? Mathf.MoveTowards(pump, 0, dt * Mathf.Max(takesIn, PumpUp / (running > 0.15f ? 0.6f : 1))) // a run or close in: down with the rest of the pose
            : winding > 0.1f ? Mathf.MoveTowards(pump, 0, dt * takesIn) : Mathf.MoveTowards(pump, pumpTo, dt * PumpUp / 1.5f);
        // The hand is drawn a little towards a pull; not in a fly cast, where the bent blank would move the very hand that bends it (and it whipped the line off),
        // and not with nothing pulling: drawn back for a cast, it moved the hand by the blank's own lag. Softly: switched at 1 N it threw the hand
        // 6 cm about between two frames, twenty times a second while a small fish hung at that pull (Logs/hands/375).
        drawnTo = Vector3.Lerp(drawnTo, Flying ? Vector3.zero : Vector3.ClampMagnitude(eye.InverseTransformVector(bend) * 0.06f, 0.06f) * Mathf.InverseLerp(0.5f, 2.5f, Sim.Tension), 1 - Mathf.Exp(-9 * dt));
        var straight = PoseRod(swing);
        // The blank is a beam the hand carries by the grip and the line pulls through the guides (RodBeam): it loads on a swing, bends deep with a fish, springs back.
        var beam = Beam();
        bool flown = beamFlown; // carried through the fly cast already, step by step with the line (FlyTick)
        beamFlown = false;
        if (!flown) beam.Hold(rod.position, rod.rotation);
        // Through the first tenth of the forward throw it is still at the tip, loading the blank, before the line runs out after it.
        bool atTip = Sim.Fish == FishState.None && Way != Tackle.Fly && (!thrown || follow > FollowThrough - 0.1f && !splashed);
        beam.Carried = atTip ? Way == Tackle.Lure ? (Wooden ? 0.008f : 0.014f) : Ledger ? 0.03f : 0.015f : 0;
        var toward = Flying ? cast.Points[cast.Count - 1] - tip : Sim.Line.Length > 1 ? Sim.Line[1] - Sim.Line[0] : Vector3.zero;
        float newtons = Flying ? cast.Tension : Sim.Line.Length > 1 ? Mathf.Min(Sim.Tension, 25) : 0;
        // A fish that holds and bores shakes its head against the line: slow, heavy nods through the tip, about one a second, none two alike.
        // In a run it swims and pulls evenly, the drag gives, and the tip only stays down. Drawn on the rod, the fight's pull is the sim's.
        holding = Mathf.MoveTowards(holding, Sim.Fish == FishState.Hooked && running < 0.08f && Sim.Tension > 2 ? 1 : 0, dt / 0.6f);
        Nod = holding * Mathf.Clamp(Mathf.PerlinNoise(clock * 1.1f, 7.3f) * 2 - 1 + 0.5f * Mathf.Sin(clock * 6.3f) * Mathf.PerlinNoise(clock * 0.4f, 3.1f), -1, 1);
        if (holding > 0 && !Flying) newtons *= 1 + 0.22f * Nod;
        // A spoon or minnow drawn through the water beats against the line, and the tip trembles with each beat: the angler's sign that it works.
        if (Way == Tackle.Lure && Sim.Fish == FishState.None && splashed && !Sim.Stuck) newtons *= 1 + 0.4f * Mathf.Clamp01(moving * 2) * Mathf.Sin(wobble * (Wooden ? 1.4f : 1));
        // On the ledger a fish mouthing the bait is seen as sharp knocks at the tip, before it takes and pulls it round.
        float knock = (Sim.Ledger || Laid && Way == Tackle.Float) && Sim.Fish == FishState.Nibbling ? Mathf.Pow(Mathf.Max(0, Mathf.Sin(clock * 11)), 6) : 0;
        if (Sim.Ledger) newtons += 3 * knock;
        if (Sim.Ledger && Sim.Fish == FishState.Taking && Sim.Line.Length > 1) newtons += 7; // and drawn round as it moves off
        // A soft take is a fish mouthing the lure or fly without turning away: small sharp taps down the line, two or three a second, for as long as it holds it.
        if (SoftTake && Sim.Line.Length > 1) newtons += 3.5f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(clock * 16)), 8);
        // A lure taken hard: the tip pulled down at once and held so till the strike, with a knock or two in the first half second as the fish
        // turns on it. The one jolt of the take alone had the rod straight again 0.35 s after "덜컥!" (notebook, 2026-12-25).
        if (Way == Tackle.Lure && TakenHard && Sim.Line.Length > 1) newtons += 3 + 5 * Mathf.Pow(Mathf.Max(0, Mathf.Sin((clock - tookAt) * 11)), 6) * Mathf.Clamp01(1 - (clock - tookAt) / 0.6f);
        if (Way == Tackle.Float) Bell?.Invoke(knock, !Sim.Ledger && !Laid ? 0 : Sim.Fish == FishState.Taking ? 1 : Sim.Fish == FishState.Hooked ? Mathf.Clamp01(Sim.Tension / 10) : 0); // for the bell on the tip; the float's rod wears it only while it lies on its rest
        if (Sim.Fish != FishState.Landed) landedPull = Mathf.Min(newtons, 25);
        // The fly line's pull is smoothed by the line itself; the other line stretches, and the beam follows that within the frame (RodBeam.Line).
        if (flown) { }
        // Only a line held at its far end (a fish, the float or lead lying out) is a spring the tip pulls against within the frame: a rig hanging
        // from the tip or flying moves with it, and held as fixed its stiffness (130 N per metre on half a metre of line) drew the blank over
        // by 45 degrees as the rod was drawn back for a cast.
        // A rig hanging at the tip before the cast goes with the tip, as mass on it (RodBeam.Carried): its weight and its pull as the rod is swung
        // come from that, not from the stiff half metre of line, which jerked to 4 N and drew the blank over by 45 degrees.
        else if (Sim.Fish == FishState.None && beam.Carried > 0) beam.Line(0, toward);
        // Landed: the load is on the tip only while the fish hangs on the line, swung in; as the hand closes on it the angler gives slack and
        // the blank goes straight within half a second (it stayed bent as in a fight, the fish in the hand: Logs/tackle-edit/01-rods-lineheld).
        // Swung in, it is the fish's own weight that hangs on the tip, down to its mouth: pulled by the sim's line towards where the fish was in
        // the water, the tip curled over into a hook and pointed straight down beside it (Logs/tackle-edit/25-rods-fights/lip-float-wing).
        // It kicks as it hangs, and the tip nods with every kick: a jerk of a half again its weight, two or three a second, none alike.
        // The line holds only what of the weight goes along it (cos of its angle from plumb): drawn up to the tip's height and lying over at the
        // hand it took the whole 12 N of a 1.2 kg trout sideways and curled the tip back on itself, last piece 150 deg off the butt (RodLiftTip).
        // And never more than the drag: past it the spool gives line, as a real reel does under a fish heavier than its 8 N (with 27 N the tip went into a U).
        else if (Sim.Fish == FishState.Landed)
        {
            var way = hanging > 0 && (lipAt - tip).sqrMagnitude > 1e-4f ? Vector3.Slerp(toward.normalized, (lipAt - tip).normalized, hanging) : toward;
            // Landed and not hanging on the line (drawn to the feet through the water, in the net): the angler gives line within 0.6 s and the
            // rod no longer holds the fish's whole pull against the drag straight down, its last fifth hooked over beside a straight blank (met.jpg,
            // a 3.6 kg carp). Swung in on the line it does hold it (hanging).
            float gives = LandGives ? Mathf.Lerp(1 - 0.85f * Mathf.SmoothStep(0, 1, air / 0.6f), 1, Mathf.SmoothStep(0, 1, hanging)) : 1;
            float holds = gives * Mathf.Min(Sim.Drag, Mathf.Lerp(newtons, kg * 9.81f * (1 + 0.5f * Mathf.Pow(Mathf.PerlinNoise(clock * 2.6f, 4.7f), 3) * 2.5f), hanging)) * (1 - Slackened)
                * Mathf.Lerp(1, way.sqrMagnitude > 1e-8f ? Mathf.Clamp01(-way.normalized.y) : 1, hanging);
            // Swung up level with the tip in a fifth of a second, the load went at once and the tip sprang back over (RodLiftTip, 0.2 to 0.3 s):
            // the hand follows with the rod, and the blank is unloaded over a quarter second.
            // Not hanging on the line, it goes as fast as the line goes slack: at 30 N/s the pull left after the landing drew the tip down for 0.2 s,
            // the bend from 65 to 78 degrees in the 0.1 s after a 3.6 kg carp was landed (WalkCheck.Landed, 2026-12-30).
            landedPull = Mathf.MoveTowards(landedPull, holds, dt * (holds < landedPull ? Mathf.Lerp(120, 30, Mathf.SmoothStep(0, 1, hanging)) : 400));
            // What is left of it as it dies away pulls down, not along a line now lying over level to a mouth swung up beside the tip: so it curled
            // the tip over into a hook (RodLiftTip 0.2 to 0.3 s).
            float plumb = way.sqrMagnitude > 1e-8f ? Mathf.Clamp01(-way.normalized.y) : 1;
            beam.Line(landedPull, Vector3.Slerp(Vector3.down, way.sqrMagnitude > 1e-8f ? way.normalized : Vector3.down, plumb));
        }
        // The float's rod in its rest nods with its bell. Straight down, which only slackens the line: along the slack line it whipped the tip up and the bait out of the water.
        else if (Laid && Way == Tackle.Float && !Sim.Ledger && (Sim.Fish is FishState.Nibbling or FishState.Taking)) beam.Line(RodBeam.Nod(Sim.Fish == FishState.Taking, clock), Vector3.down);
        else if (Sim.Fish == FishState.None && !splashed) beam.Line(Mathf.Min(newtons, 0.6f), toward); // flying out: the line runs from the reel
        else if (Flying || Sim.Line.Length < 2 || Sim.Tension <= 0 && newtons <= 0) beam.Line(newtons, toward);
        else if (Way == Tackle.Lure && TakenHard) beam.Line(newtons, Vector3.Slerp(toward.normalized, takeWay, 0.7f)); // the fish turned away with it (Took)
        else beam.Line(newtons, Sim.Line[1], FishingSim.LineStiffness / Mathf.Max(1, Sim.LineLength));
        // Knocks given by the rest of the code (a bump, a take, the blade beating) as a speed at the tip.
        beam.Kick(bendSpeed);
        bendSpeed = Vector3.zero;
        if (Sim.Stuck) lastTip = straight; // walked or rowed round: the line runs out after it
        // Moved far at once, by waking at camp: line and float come along. The body too, not the tip alone: spun round within one slow frame it goes three metres, and a hooked fish was gone without a word.
        if ((lastTip - straight).sqrMagnitude > 9 && (transform.position - stood).sqrMagnitude > 9) { fell ??= Fighting ? "넘어지며 물고기를 놓쳤다" : Holding && !Kneeling ? "넘어지며 들고 있던 물고기를 놓쳤다" : null; lastTip = tip = straight; NewRig(); beam.Reset(rod.position, rod.rotation); }
        // Said once the picture is back: the dark lies over the words too.
        if (fell != null && !(TryGetComponent<Falls>(out var falls) && falls.Darkness > 0.3f)) { Hint.Drop("물고기가 걸렸다!", "hooked"); Say(fell); fell = null; }
        lastTip = straight;
        bool together = brief && !flown;
        if (!flown && !together) beam.Tick(dt);
        if (!together) { bend = beam.Tip - straight; tip = BuildRod(); }

        waterAt = WaterAt(Sim.FloatPosition);
        // Until it is thrown the float hangs at the tip; walking must not drag line off the reel.
        // Whatever the rig first came down on, water, a stone, the bank, a rock under a cliff: from then on it is wound in and can be thrown again.
        // Asked only while it lay on the ground, a lure drawn off a stone at the brook hung in the air on 2.6 m of line, beyond winding and throwing
        // (notebook, WalkCheck.FirstFly; the float the same).
        if (thrown && !splashed && Mathf.Max(GroundAt(Sim.FloatPosition), Sim.Floor) > Sim.FloatPosition.y - 0.1f) cameDown = true; // Floor: a brook's bed lies over the ground
        bool winds = (thrown || over != 0) && Reel && (CameDown || Sim.Fish != FishState.None);
        homing = winds && Way == Tackle.Float && Sim.Fish == FishState.None && !Sim.Stuck ? homing + dt : 0;
        if (homing == 0) proved = false; // one of the two is spoken of each time it is wound in
        else if (homing == dt) Gear.Far(Sim.LineLength);
        else if (!proved && homing > 3 && Sim.LineLength < 2) proved = Gear.Used(Gear.Thing.Reel) || Gear.Used(Gear.Thing.Grip);
        reelPace = homing > 0 ? Home(homing, Sim.LineLength) : Winding;
        float reel = !thrown && over == 0 ? 4 : winds ? reelPace : 0;
        Sim.Bottom = waterAt - GroundAt(Sim.FishPosition);
        // A stream takes the float along as it does someone wading to the hip, and lets it lie where it gets shallow.
        Sim.Current = Brook.Drift(new Vector3(Sim.FloatPosition.x, waterAt, Sim.FloatPosition.z)) * Mathf.Clamp01((waterAt - GroundAt(Sim.FloatPosition) - 0.35f) / 0.3f);
        Suit(dt);
        Hull(dt);
        Netting(dt);
        if (together) { Together(beam, dt, reel); bend = beam.Tip - straight; tip = BuildRod(); Bump(dt); }
        else if (Flying) Sim.Carry(cast.Fly, tip, waterAt);
        else
        {
            // The rig let go at the moment in the frame the butt reached the release point, the sim ticked up to it and on from it.
            if (launchIn >= 0)
            {
                Sim.Tick(dt * launchIn, Vector3.Lerp(simTip, tip, launchIn), waterAt, reel);
                LaunchNote = $"at {launchIn:0.00} of a {dt * 1000:0} ms frame, rig from tip {Sim.FloatPosition - Vector3.Lerp(simTip, tip, launchIn)}"; // probes only (RodCastSteps)
                Launch();
                Sim.Tick(dt * (1 - launchIn), tip, waterAt, thrown ? 0 : reel); // thrown, the line is no longer held short (reel 4)
                launchIn = -1;
            }
            else Sim.Tick(dt, tip, waterAt, reel);
            Bump(dt);
        }
        simTip = tip;
        Overshoots();
        Turn(winds && !Leads, dt);
        // Char hear steps on the rock, and so do the trout of a brook: these waters have to be fished standing still.
        if (Sim.Fish is FishState.None or FishState.Approaching)
        {
            bool wary = last == pond && pond || InStream, coming = Sim.Fish == FishState.Approaching;
            float pace = (transform.position - stood).magnitude / dt, shy = coming ? Who.shy : wary ? 1 : 0;
            // With the ledger rod on its rest the angler may go up the bank about camp: steps there are not heard at the bait, those at the water's edge still are.
            bool stepped = shy > 0 && pace > 1.2f / shy && !(Laid && Sim.Ledger && Flat(transform.position - layButt).magnitude > 3);
            if (stepped || shy == 1 && splashed && last != pond && Shaded(Sim.FloatPosition))
            {
                if (wary) wait = Mathf.Max(wait, 9);
                // Nothing was pressed: say what frightened it, not that the strike came too soon.
                scared = stepped ? "발소리에 놀라 달아났다" : "그림자가 물에 드리워 달아났다";
                if (coming) Sim.Strike();
                if (wary && splashed) Hint.Once("wary", "발소리와 그림자에 놀라 달아납니다. 천천히 다가가 가만히 서서 기다리세요");
                scared = null;
            }
        }
        stood = transform.position;
        if (Kneeling) LetGo(dt);
        Swap(dt);
        ChooseRig(); // the float rod's own: float or lead (TackleTick is for the other rods)
        if (Way != Tackle.Float) TackleTick(dt, pressed);
        // Nothing can ever come there, and the word at the splash is long gone: said again to one who waits, and to one who presses to throw again.
        else if (!deep && splashed && Sim.Fish == FishState.None && over == 0 && !Reel && ((wait -= dt) < 0 || pressed) && Kinds() is not (0 or Waters.Stream)) { Say(Shallow); wait = 120; }
        else if (deep && Sim.Fish == FishState.None && over == 0 && (wait -= dt * Hunger(Sim.FloatPosition) * (Bait == None ? 1 : 1.7f * Washed) * (1 + 1.2f * Lamplight.Edge(Sim.FloatPosition)) * (1 + 0.8f * Grounds.In(Sim.FloatPosition)) * (Sim.Ledger ? Ledgering : 1) * Chum.Factor(Sim.FloatPosition, Save.Clock())) < 0) Send(); // the edge of a lantern's light at night, today's feeding ground: how soon, never how a fish bites
        Show(dt);
        Follow(dt);
        Watch(dt);
        if (keeping > 0) Keep(dt);
        Fit(dt);
        Widen();
    }

    /// The float's slack line, as an angler leaves it once the float has settled: the slack wound in by a turn or two, so that it hangs from the
    /// tip in a gentle bow, a little more downwind, and comes down to the water a metre before the float; from there to the float's foot and on
    /// to the hook it is drawn sunk a few centimetres, dim (sunkLine). Left as the sim lays it, it fell near plumb from the tip, met the water
    /// 4.5 m short and just stopped, and from the eye it did not belong to the float. Only how it is drawn: the sim's slack, pull and strike are
    /// its own. Not on a laid rod, nor with a fish on (takenUp goes back to the sim's line in 0.15 s).
    void Sink()
    {
        bool slack = SlackDrawn;
        int count = line.positionCount, into = -1;
        if (slack) for (int i = 1; i < count - 2; i++) if (line.GetPosition(i).y < waterAt + 0.03f) { into = i; break; }
        if (into <= 0 && takenUp <= 0) { if (sunkLine.enabled) sunkLine.enabled = false; return; }
        if (into <= 0) into = count - 2;
        // The float's foot, where the line is tied: its stem goes 7.5 cm under the waterline, scaled with it (Show).
        var foot = bobber.position - bobber.up * (0.075f * bobber.localScale.y);
        var tipAt = line.GetPosition(0);
        var away = Vector3.ProjectOnPlane(foot - tipAt, Vector3.up);
        float span = away.magnitude;
        // Where it comes down: a metre before the float, half a metre on a short line, a metre and a half on a long one.
        float before = Mathf.Clamp(span * 0.08f, 0.5f, 1.5f);
        var entry = foot - away / Mathf.Max(span, 1e-4f) * before; entry.y = waterAt;
        var simEntry = line.GetPosition(into); simEntry.y = waterAt;
        entry = Vector3.Lerp(simEntry, entry, takenUp);
        // A little more bow downwind: across the line only, as the wind lays it.
        var wind = Shader.GetGlobalVector(WindId);
        var downwind = Vector3.ProjectOnPlane(new Vector3(wind.x, 0, wind.y), away.normalized) * Mathf.Clamp01(wind.z / 8) * 0.04f * span;
        const int Bow = 24;
        if (bowPoints.Length < Bow + 1) bowPoints = new Vector3[Bow + 1];
        for (int k = 0; k <= Bow; k++)
        {
            float u = k / (float)Bow, h = tipAt.y - waterAt;
            // From the tip to the water below the chord, steeper at the tip and coming in at a slant, as a line with a little slack hangs.
            var bow = Vector3.Lerp(tipAt, entry, u); bow.y = waterAt + h * (1 - u) * (1 - 0.55f * u);
            bow += downwind * Mathf.Sin(Mathf.PI * u);
            var was = line.GetPosition(Mathf.Min(into, Mathf.RoundToInt(u * into)));
            bowPoints[k] = k == Bow ? entry : Vector3.Lerp(was, bow, takenUp);
        }
        // Under water from there: the sim's points after the entry, or the short way to the float once taken up.
        int last = count - 2; // the float; the hook after it
        const int Under = 6;
        sunkLine.positionCount = Under + 2;
        for (int k = 0; k <= Under; k++)
        {
            float u = k / (float)Under;
            var simP = line.GetPosition(Mathf.Min(last, into + Mathf.RoundToInt(u * (last - into))));
            var p = Vector3.Lerp(Vector3.Lerp(simP, Vector3.Lerp(entry, foot, u), takenUp), Vector3.Lerp(entry, foot, u), u * u);
            p.y = Mathf.Min(p.y, waterAt) - 0.025f * Mathf.Sin(Mathf.PI * u) * (1 - u * u) - Mathf.Max(0, waterAt - foot.y) * u * u * u;
            sunkLine.SetPosition(k, k == 0 ? entry + Vector3.down * 0.004f : k == Under ? foot : p);
        }
        sunkLine.SetPosition(Under + 1, line.GetPosition(count - 1));
        line.positionCount = Bow + 1;
        for (int k = 0; k <= Bow; k++) line.SetPosition(k, bowPoints[k]);
        if (!sunkLine.enabled) sunkLine.enabled = true;
        sunkLine.widthMultiplier = Mathf.Max(0.00025f, Vector3.Distance(eye.position, entry) * Pixel(Lens) * MonoPixels);
    }
    Vector3[] bowPoints = new Vector3[32];
    static readonly int WindId = Shader.PropertyToID("_Wind");
    /// 0 to 1: the float's slack taken up by the hand as it settles, for the drawing only (Sink).
    float takenUp;
    bool SlackDrawn => Way == Tackle.Float && !Sim.Ledger && splashed && layBlend < 0.5f && !Sim.LineBroken && bobber.gameObject.activeSelf
        && Sim.Fish is FishState.None or FishState.Approaching or FishState.Nibbling or FishState.Taking && line.positionCount > 4;

    /// The line's width at each place from that place's distance to the eye, keyed by the share of the line's length up to it: from the tip
    /// to a fish in the hand the line passes by the eye, and widths for its two ends only made a 15 px band of it there (crucian, minnow).
    /// Mono a pixel and a quarter and no less than 0.25 mm; the fly line two pixels and the leader one and a half, as ShowFly had them.
    void Widen()
    {
        bool leads = Way == Tackle.Fly && line && line.enabled && line.gameObject.activeInHierarchy && line.positionCount > 48;
        if (leaderLine && leaderLine.enabled != leads) leaderLine.enabled = leads;
        if (leads)
        {
            // The last pieces, the leader's (FlyLine.LeaderPieces, drawn four points a piece), go over to the leader; the line ends round there.
            int count = line.positionCount, from = count - 1 - FlyLine.LeaderPieces * 4;
            leaderLine.positionCount = count - from;
            for (int i = from; i < count; i++) leaderLine.SetPosition(i - from, line.GetPosition(i));
            line.positionCount = from + 1;
            leaderLine.widthMultiplier = Mathf.Max(0.0003f, Vector3.Distance(eye.position, line.GetPosition(from)) * Pixel(Lens) * 0.6f); // seen on dark water in short pieces, as real nylon
        }
        Sink();
        line.numCapVertices = leads ? 3 : 0; // cut off square where it ended, it looked like no line
        if (!line || !line.gameObject.activeInHierarchy || line.positionCount < 2) return;
        int n = line.positionCount;
        if (linePoints.Length < n) linePoints = new Vector3[Mathf.NextPowerOfTwo(n)];
        line.GetPositions(linePoints);
        bool fly = Way == Tackle.Fly;
        float pixel = Pixel(Lens), all = 0;
        for (int i = 1; i < n; i++) all += Vector3.Distance(linePoints[i - 1], linePoints[i]);
        bool thins = !fly && sunkLine && sunkLine.enabled;
        int keys = Mathf.Min(n, thins ? 30 : 24), k = 0; // room is left for the two ends besides
        // Where the float stands in the view: its middle and how far round it the line is not drawn (some half its drawn height, fading over as much again by half).
        var middle = bobber.position + bobber.up * (0.1f * bobber.localScale.y);
        float clear = Mathf.Atan2(0.12f * bobber.localScale.y, Mathf.Max(1, Vector3.Distance(eye.position, middle))) * Mathf.Rad2Deg;
        float along = 0, last = -1;
        for (int i = 0; i < n; i++)
        {
            if (i > 0) along += Vector3.Distance(linePoints[i - 1], linePoints[i]);
            if (i != n - 1 && i != 0 && i % Mathf.CeilToInt(n / (float)keys) != 0) continue; // at most so many keys, the ends always
            float t = all > 1e-5f ? along / all : i / (n - 1f);
            if (t <= last + 1e-5f) continue;
            float away = Vector3.Distance(eye.position, linePoints[i]);
            // On the water as in the air: the floating line tells where the fly is and whether it drags.
            // A WF5 line is a millimetre thick: so near by, and further off never under a pixel and a half of the screen, the leader a pixel, so that
            // it stays seen and does not fall into dashes on the 67 % picture. At three pixels at the least it was a yellow rope with knots before
            // the eye (Logs/tackle-edit/05-rods-brooktake).
            float width = fly ? Mathf.Max(0.0018f, away * FlyWide(pixel)) / Mathf.Max(0.2f, line.widthMultiplier) : Mathf.Max(0.00025f, away * pixel * MonoPixels); // the fly line half again as wide for its soft edges
            // A weight-forward line thins over its last 2.5 m to the leader (the front taper): drawn even to its end it was a rope.
            if (fly && leaderLine && leaderLine.enabled) width *= Mathf.Lerp(1, 0.6f, Mathf.InverseLerp(all - 2.5f, all, along));
            // The float's line, taken up, thins out over its last two metres to the water: at 12 m real nylon is not seen there, and drawn on at
            // a pixel and a half it ran down over the standing float and hid its tip just where the first touch is read. The eye completes it.
            // And none of it where it would cross the float in the view, near as it is to the eye.
            if (thins) width *= Mathf.Lerp(1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(all, all - 2, along)) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(clear, 1.5f * clear, Vector3.Angle(linePoints[i] - eye.position, middle - eye.position))), takenUp);
            lineKeys[k++] = new Keyframe(t, width, 0, 0);
            last = t;
        }
        if (lineCurveKeys.Length != k) lineCurveKeys = new Keyframe[k];
        System.Array.Copy(lineKeys, lineCurveKeys, k);
        lineCurve.keys = lineCurveKeys;
        line.widthCurve = lineCurve;
        line.widthMultiplier = fly ? line.widthMultiplier : 1;
    }
    /// The fly line's least width at a metre: two pixels and a quarter, and on a large picture a 340th of its height, as it is seen on film (jhRT61Ulz78, 97 to 103 s).
    float FlyWide(float pixel) => Mathf.Max(2.25f * pixel, 2 * Mathf.Tan(Lens.fieldOfView * 0.5f * Mathf.Deg2Rad) / 340);
    public static float MonoPixels = 1.6f, MonoDay = 0.12f; // the mono line at least so many pixels wide; its own light by day (was 1.25 and 0.25: hardly seen from tip to water in any cell, rods-round)
    LineRenderer leaderLine, sunkLine;
    Vector3[] linePoints = new Vector3[64];
    readonly Keyframe[] lineKeys = new Keyframe[32];
    Keyframe[] lineCurveKeys = new Keyframe[0];
    readonly AnimationCurve lineCurve = new();

    /// The kept fish is lowered out of sight at the angler's side. Only seen: the rig is already new.
    void Keep(float dt)
    {
        keeping -= dt;
        bool seen = keeping > 0 && !Following && Sim.Fish == FishState.None;
        fish.gameObject.SetActive(seen);
        if (!seen) { keeping = 0; return; }
        float t = 1 - keeping / KeepSeconds;
        t *= t * (1.6f - 0.6f * t); // slowly off, and quick when it is out of the way
        // Kept before it was in the hands, it comes on the way and over the net's rim: in one frame it would leap.
        float come = Mathf.SmoothStep(0, 1, (KeepSeconds - keeping) / 0.6f);
        var off = keptOff * (1 - come) + Vector3.up * (Mathf.Min(0.4f, keptOff.magnitude) * Mathf.Sin(come * Mathf.PI));
        if (Eel) { fish.Hang(eye.TransformPoint(Hung + new Vector3(-0.16f, -0.62f, -0.26f) * t) + off, eye.position, dt, Who.nature.wriggle * 0.5f, true); return; }
        var (at, lie) = Armful();
        // Down to the left hip in the left hand; the right one lets go of the tail at once, so that it sinks, and is back on the rod before the fish is out of sight.
        fish.Carry(at + off + Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(-0.25f, -0.6f, -0.1f) * t, lie * Quaternion.Euler(InArms ? -35 * t : 0, 0, 0), dt);
        (Cradle, Stem) = (fish.transform.TransformPoint(0, 0, Belly), fish.Stem);
    }

    /// How the hand holds the fish: as it lies, or, while it still turns on the line, as it will once it has rolled into the grip (ToHands).
    public Quaternion FishGrip => Near ? fish.transform.rotation * Quaternion.Euler(0, 0, -slewed) : lift >= 1 || Kneeling || Keeping ? fish.transform.rotation : Swung(fish.transform.forward, Armful().lie);
    /// A fish on its way from the line to `lie`, its head just now towards `way`.
    static Quaternion Swung(Vector3 way, Quaternion lie) => Quaternion.FromToRotation(lie * Vector3.forward, way) * lie;
    bool OneHand => !Eel && !InArms && !Palmed;
    /// Let go in the hold it was carried in: one hand's, as long as the fish heads away from the angler or to the right; round to another way the wrist does not go.
    public bool StaysHeld => OneHand && Kneeling && fits;
    bool fits;
    /// 1: on the way down that hand has opened under its belly and the fish lies upright across it, its whole back to the eyes and the arm beneath it. 0: still in the hold it was carried in.
    public float Borne => StaysHeld ? Mathf.SmoothStep(0, 1, Lowers) : 0;
    /// Free of the hook, the hand turns to the left and the fish with it, in degrees: from ahead to across the view, or the arm hides it.
    public float Turned => -60 * Across;
    float Across => StaysHeld ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Hookless + 1.1f, Hookless + 2.4f, letting)) : 0;
    /// Where a fish lies in the hands: level before the body, its back to the sky and a flank to the eyes; a kick makes the arms give.
    /// Across both arms its tail is to the right hand, a little lower and nearer, or the forearm hid the tail fin; in the left hand alone it lies nearer, across the fingers, its head up and away to the right and its flank to the eyes, as in photographs:
    /// so steep that the forearm comes level from the left with a straight wrist, the back turned far enough to the eyes that the thumb on it is seen.
    /// A very small one lies aslant over the open fingers, the head towards the forefinger, its back turned a little to the eyes.
    /// So high and far that snout, tail and hand are in the picture for one who looks straight ahead, with the narrowest view of the settings (50 degrees) too.
    (Vector3 at, Quaternion lie) Armful(float close = 0)
    {
        var level = Quaternion.Euler(0, eye.eulerAngles.y, 0);
        var off = (InArms ? new Vector3(0.01f, -0.17f, 0.42f + 0.18f * fish.Length) : Palmed ? new(-0.1f, -0.13f, 0.4f + 0.18f * fish.Length) : new(-0.05f, -0.055f, 0.41f + 0.1f * fish.Length)) + Vector3.up * (0.005f * Mathf.Sin(clock * 1.5f) - 0.014f * fish.Kick);
        off += (Palmed ? new Vector3(0.06f, 0.06f, -0.1f) : new(0.015f, -0.03f, -0.12f)) * close; // to take the hook out: the mouth some 35 cm from the eye, a little under the middle of the view
        var middle = eye.position + Vector3.Lerp(level * off, eye.rotation * off, 0.5f + 0.5f * close);
        var lie = level * (InArms ? Quaternion.LookRotation(new(-1, 0.12f - 0.12f * Load, 0.3f), new(0, 1, 0.2f)) : Palmed ? Quaternion.LookRotation(new(0.7f, 0.42f, 0.56f), new(-0.7f, 0.67f, 0.36f)) : Quaternion.LookRotation(new(0.69f, 0.64f, 0.32f), new(-0.53f, 0.76f, -0.38f)));
        return (middle + lie * Vector3.forward * (fish.Length * (InArms || Palmed ? 0.48f : InHandAt)), lie);
    }

    /// The handle goes round as fast as line comes in, slower under strain, but in a fight never stands still while it is being turned: the drag slips behind it. One turn takes in 70 cm and turns the rotor five times;
    /// on the fly reel, which has no gears, 42. A running fish pulls the spool round backwards.
    void Turn(bool turned, float dt)
    {
        float paid = Sim.LineLength - lastLength, quick = 1 - Mathf.Exp(-9 * dt);
        lastLength = Sim.LineLength;
        bool fighting = Sim.Fish == FishState.Hooked;
        // Hooked, the line is set to the way to the fish at once (FishingSim.Hook): not line paid out. Counted, it read as a run of 30 m/s
        // that lowered the rod to the fish for a second, straight on a taut line (Logs/tackle-edit/04-rods-flytake).
        if (fighting && !turnedHooked) paid = 0;
        turnedHooked = fighting;
        winding = Mathf.Lerp(winding, turned ? Gear.Turns(Mathf.Clamp(-paid / dt, fighting ? Winding * 0.45f : 0, reelPace)) : 0, quick);
        running = Mathf.Lerp(running, fighting ? Mathf.Max(0, paid / dt) : 0, quick);
        LetRun = Mathf.MoveTowards(LetRun, !turned && running > 0.15f ? 1 : 0, dt / 0.2f); // off the handle as the drag gives, on any reel
        if (Way == Tackle.Fly)
        {
            spooled = Mathf.MoveTowards(spooled, Flying ? 0 : 1, dt / 0.4f);
            if (fighting) (Made ? Made.spool : flySpool).Rotate(rod.right, (winding * 0.7f * dt - (turned ? 0 : Mathf.Max(0, paid))) / 0.42f * 360, Space.World);
            return;
        }
        // Rotate, not RotateAround: that writes the position too, and its rounding error far from the origin carried the parts off the rod.
        if (winding > 0.001f)
        {
            // Pushed down quicker than it comes up, and no two turns the same (TSUUmWgg2oA at 45 s); on the whole it keeps up with the line.
            cranked = Vector3.ProjectOnPlane(rod.InverseTransformVector(Knob.position - (Made ? Made.crank : crank).position), Vector3.right).normalized;
            float turn = winding * 360 * dt * (1 + 0.18f * cranked.z + 0.5f * (Mathf.PerlinNoise(clock * 0.9f, 31) - 0.5f));
            (Made ? Made.crank : crank).Rotate(rod.right, turn, Space.World);
            Knob.Rotate(rod.right, -turn, Space.World); // it runs free on its pin and stays still between the fingers
            (Made ? Made.rotor : rotor).Rotate(rod.forward, winding * 5 * 360 * dt, Space.World);
        }
        if (paid > 0 && fighting) (Made ? Made.spool : spool).Rotate(rod.forward, -paid / 0.11f * 360, Space.World);
    }

    void Send()
    {
        var f = Sim.FloatPosition;
        for (int i = 0; i < 12; i++)
        {
            var from = f + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * 6;
            float depth = waterAt - GroundAt(f);
            if (depth > 1.6f) from.y = waterAt - 1.2f;
            else { from = Vector3.Lerp(f, from, 0.4f); from.y = waterAt - depth * 0.6f; }
            if (GroundAt(from) > from.y - Mathf.Min(0.3f, depth * 0.15f)) continue;
            var who = Choose(depth, out float strength);
            if (who == null) break;
            if (Sim.SendFish(from, kg, strength, who.nature)) return;
        }
        wait = 3;
    }

    /// Who comes depends on the water, the depth and the hour; see Species. Sets kind, weight and model; null when nobody does.
    Species Choose(float depth, out float strength)
    {
        // A single fish let go comes again another dawn.
        Species who;
        float weight;
        int tries = 0;
        do who = Species.Choose(Here(depth), () => Random.value, s => Catches.Exists(c => c.kind == s.name && (!c.released || Save.Clock() - c.hours < 12)), out weight, out strength);
        while (only != null && who?.name != only && tries++ < 400);
        if (only != null && who?.name != only) who = null;
        if (who != null) Be(who, weight);
        return who;
    }

    /// The fish at the bait is one that could be seen before (Holding), which draws it in its own body until the take.
    public bool Shown { get; set; }

    void Be(Species who, float weight)
    {
        Shown = false;
        (kind, fish, kg) = (who.name, shoal[System.Array.IndexOf(Species.Models, who.model)], weight);
        fish.Dye(who.tint);
    }

    /// A fish that can be seen in the water takes the bait: from now on it is the one of this rig, as if Send had brought it. Returns the body it will wear, or null when nothing can bite now.
    public Fish Meet(Species who, float weight, float strength, Vector3 from)
    {
        if (Way != Tackle.Float || !deep || over != 0 || only != null && only != who.name || !Sim.SendFish(from, weight, strength, who.nature)) return null;
        Be(who, weight);
        return fish;
    }

    Spot Here(float depth) => new() { waters = Kinds(), depth = depth + Brook.Dip(Sim.FloatPosition), hour = (float)(Save.Clock() % 24), clock = Save.Clock(), ledger = Sim != null && Sim.Ledger, spate = (Kinds() & (Waters.Stream | Waters.Fall)) != 0 ? Spate.At(Save.Clock()) : 0, rain = Weather.Now.Rain, offer = Offered, weeds = Shallows.At(Sim.FloatPosition).weeds, timber = Shallows.At(Sim.FloatPosition).timber };

    Waters Kinds()
    {
        if (last == pond && pond) return Waters.Pond;
        if (last && last == Tarn.Water) return Waters.Tarn;
        var f = Sim.FloatPosition;
        if (!float.IsNaN(Basins.Level(f))) return 0; // the hot spring
        if (Brook.InPool(f)) return Waters.Fall;
        if (InStream) return Waters.Stream;
        var here = new Vector2(transform.position.x, transform.position.z);
        var all = Waters.Lake;
        if (AtMouth(f)) all |= Waters.Mouth;
        if ((here - Sites.Bay).magnitude < 90) all |= Waters.Bay;
        if ((new Vector2(f.x, f.z) - Island.Centre).magnitude < Island.Reach + 25) all |= Waters.Island;
        if (Rower.Under && Landscape.ShoreDistance(here.x, here.y) < -60) all |= Waters.Middle;
        if (life)
        {
            life.Woods.Near(f, 7, stones);
            if (stones.Exists(i => life.Woods.IsRock(i) && life.Woods[i].widthScale > 0.7f)) all |= Waters.Rocks;
        }
        return all;
    }

    readonly List<int> stones = new();
    bool InStream => float.IsNaN(Basins.Level(Sim.FloatPosition)) && (splashed || Flying) && !last && !Brook.InPool(Sim.FloatPosition) && Brook.Level(Sim.FloatPosition) > 0.3f;

    /// Whether the angler's shadow lies on the water there.
    public bool Shaded(Vector3 p)
    {
        var sun = life ? life.Sunward : Vector3.zero;
        if (sun == Vector3.zero || Weather.Now.Cloud > 0.5f) return false;
        var along = -new Vector2(sun.x, sun.z) / Mathf.Max(sun.y, 0.12f);
        var from = new Vector2(transform.position.x, transform.position.z) + along * Mathf.Max(0, transform.position.y - p.y);
        along *= 1.8f;
        var to = new Vector2(p.x, p.z) - from;
        return (to - along * Mathf.Clamp01(Vector2.Dot(to, along) / along.sqrMagnitude)).magnitude < 0.8f;
    }

    /// Sets the float for shallow water, and tells a fish in a narrow brook where there is water left.
    void Suit(float dt)
    {
        var f = Sim.FloatPosition;
        if (Sim.Ledger) (Sim.Hang, Sim.Floor) = (0.05f, SeenBed(f) + 0.02f); // the bait lies by the lead on the bed one sees
        else if (splashed && Sim.Fish == FishState.None) Sim.Hang = Mathf.MoveTowards(Sim.Hang, Mathf.Clamp(waterAt - GroundAt(f) - 0.15f, 0.2f, FishingSim.Leader), dt * 0.4f);
        Sim.Open = Vector3.zero;
        if (Sim.Fish != FishState.Hooked || !InStream || Sim.Bottom > 0.4f) return;
        float least = float.MaxValue;
        for (int a = 0; a < 8; a++)
        {
            var way = Quaternion.Euler(0, a * 45, 0) * Vector3.forward;
            float ground = GroundAt(Sim.FishPosition + way * 1.2f);
            if (ground < least) (least, Sim.Open) = (ground, way);
        }
    }

    /// Height of the water at rest.
    // The brook's own water where it runs, so a fish can be let go back into its pool; the hot spring is no place for one.
    float Still(Vector3 p) => Brook.InPool(p) ? Brook.Floor : float.IsNaN(Basins.Level(p)) && Brook.Level(p) is var run && !float.IsNaN(run) ? run : Surface(p).transform.position.y;

    WaterSurface Surface(Vector3 p) => Tarn.Water && Tarn.Holds(p) ? Tarn.Water : pond && pond.enabled && Vector3.Distance(p, pond.transform.position) < 45 ? pond : water;

    float WaterAt(Vector3 p)
    {
        if (Brook.InPool(p)) { last = null; return Brook.Floor; }
        if (Brook.Level(p) is > 0.3f and var stream) { last = null; return stream; }
        var here = Surface(p);
        search.startPositionWS = here == last ? found.candidateLocationWS : p;
        last = here;
        search.targetPositionWS = p;
        search.error = 0.01f;
        search.maxIterations = 8;
        return WaterLevel.Read(here, search, ref found);
    }

    readonly CastArm castArm = new();
    Footsteps feet;
    Vector3 cranked; // from the crank's axis to its knob, seen from the rod
    float walking, stride; // 0 standing, 1 at a walk, more at a run: the arm gives with every step (Footsteps.Stride)

    /// How the body gives with the other arm and with the fish that hangs on the line, metres in the view.
    public Vector3 Swayed { get; set; }

    /// For the trunk (Hands): how far the arm is drawn back for a cast, 0 the moment it is let go; and the walk.
    public float DrawnBack => load > 0 ? Way == Tackle.Fly ? 0.5f : Mathf.Clamp01(-swing / 70) : 0;
    public float Walking => walking;
    public float Strode => stride;
    Hands arms;

    /// Puts the grip in the hand and returns where an unbent tip would be.
    Vector3 PoseRod(float angle)
    {
        // Back over the shoulder for the cast, out after the throw, and towards a pull; never quite still.
        // Measured from where the rod is meant to stop after the throw: held up at 45 degrees it still raised the arm as for a back cast, the hand
        // at the top of the view and the elbow over it (Logs/tackle-edit/04-rods-throw).
        // Begun with the stroke, not at once: let go, both hands leapt 9 cm back in one frame (Logs/hands/374).
        float through = Mathf.SmoothStep(0, 1, Followed / 0.2f);
        // Struck, the arm has a way of its own: by the cast's the hand went out to the right, alone, the forearm at the edge of the view.
        float struck = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.15f, 1, strikes)); // the wrist turns first
        float back = Mathf.Clamp01(-(angle - followRest * through) / 70) * (1 - Mathf.Clamp01(3 * strikes)), out_ = Mathf.Clamp(angle / 40, -0.1f, 1);
        var at = new Vector3(0.18f, -0.27f, 0.4f) + (Way == Tackle.Fly || sunk > 0 ? new Vector3(0.02f, 0.02f, -0.02f) * back : castArm.At(back)) + new Vector3(-0.02f, 0.03f, 0.1f) * out_;
        // After the throw both arms stay stretched out after the lure at the height of the chest, the elbow low, and sink a little; they came down in 0.15 s.
        at = Vector3.Lerp(at, new Vector3(0.15f, -0.21f + 0.15f * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.1f, 0.6f, Followed))) - 0.03f * Mathf.InverseLerp(0.3f, 1.25f, Followed), 0.5f), Mathf.SmoothStep(0, 1, reached));
        if (Way != Tackle.Fly) at = castArm.Heavy(at);
        // The hand low, to the other side of the lean, and the rod carried well over to its side: the butt some 55 degrees off the line to the fish,
        // so that the last third turns back across the picture to it, the arc of the films. Led across at 38 degrees with the hand high and
        // over to the side of the lean, the rod bent away along the view and read as a stick with a hook at its end (strike3-float-eye).
        float flung = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.35f, 1.2f, clock - struckAt)); // up before the eyes, then down to where it holds (xbeaWxipvXg 46.2 to 48.6 s)
        // Carried past it by their own weight, both arms then give to the fish and come up again, less each time. Without a fish they only go past. Drawn only (Overshoots).
        float past = clock - struckAt - 0.28f; settles = struck * (Way == Tackle.Fly ? 0 : past < 0 ? 1 : Mathf.Exp(-3.2f * past) * Mathf.Cos(past * 11) * (past < 0.14f || Sim?.Fish == FishState.Hooked ? 1 : 0));
        at = Vector3.Lerp(at, new Vector3(Way == Tackle.Fly ? Mathf.Lerp(0.06f, 0.2f, (leanSide + 1) / 2) : Mathf.Lerp(0.09f, 0.2f, (leanSide + 1) / 2), (Way == Tackle.Fly ? -0.14f - 0.03f * Mathf.InverseLerp(0.35f, 1.2f, clock - struckAt) : -0.23f + 0.23f * flung) - 0.03f * yields, 0.34f - (Way == Tackle.Fly ? 0 : 0.06f * flung) + 0.025f * yields), struck); // drawn down by the fish
        // The fly caster's hand goes 30 to 40 cm with the stroke, up beside the ear and back, and forward again (reference-rods.md).
        // Elbow out and the hand beside and behind the eye: a caster looking ahead does not see hand or reel on the back cast.
        // Back to about 1 o'clock, the hand by the ear and ahead of it: the butt and reel stay at the right edge of the view all through the back
        // cast. At (0.15, 0.2, -0.3) the hand went out of the picture for half a second and the player saw a fist and a thread.
        if (Way == Tackle.Fly && cast != null) at += new Vector3(-0.04f, 0.2f, -0.08f) * cast.Reach;
        // Waiting on the back cast the hand drifts up and back a few centimetres as the loop unrolls, never twice the same; it stood dead still.
        // Resting, the hand stays up and comes forward, the cork in the lower right third as filmed: only the rod points down. Lowered 14 cm
        // the hand dragged the sleeve up over it like a knee; Hands lays the forearm level from the right for it instead (FlyRest).
        at += new Vector3(0.08f, -0.05f, 0.1f) * Mathf.SmoothStep(0, 1, lowered); // forward, out to the right and low, the hand at 0.66 to 0.75 of the picture as filmed and the forearm in from the corner; only the rod points down
        // The forward stroke starts from where the drift ended and takes it back over 0.3 s: dropped in one frame, the hand jumped 5 cm forward
        // as the stroke began and threw a wave into the line.
        if (Way == Tackle.Fly && cast != null)
        {
            if (cast.Back) backDrift = new Vector3(0, 0.6f, -0.6f) * ((0.035f + 0.025f * Mathf.PerlinNoise(clock * 0.7f, 11)) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.35f, 1.2f, cast.Since)));
            else if (!cast.Casting) backDrift = Vector3.zero;
            at += cast.Back ? backDrift : backDrift * (1 - Mathf.SmoothStep(0, 1, cast.Since / 0.3f));
        }

        float Drift(float seed) => Mathf.PerlinNoise(clock * 0.45f, seed) - 0.5f;
        float strain = Mathf.Clamp01(Sim == null ? 0 : Sim.Tension / 20), shake = (Mathf.PerlinNoise(clock * 13, 7) - 0.5f) * strain;
        at += new Vector3(0.05f, 0.09f, -0.02f) * sunk; // out of the water while the other hand is in it
        at += new Vector3(0.12f, -0.75f, -0.2f) * Away + new Vector3(0.04f, -0.42f, -0.08f) * (1 - Mathf.SmoothStep(0, 1, risen));
        // With a fish on the rod goes up and out to the side, as anglers hold it to let the blank work: the line then leaves it at an angle and
        // its bend is seen across the view, not end on along the line.
        // It goes over from the right to the left and back, some five seconds a side, and lies low and level while the fish runs (reference-rods.md).
        // Not as high as a real angler holds them (45 to 60 degrees), lower and more to the side (side strain): the player only sees the bend he does
        // not feel, and held so high the tip stood above the top of the view for seconds. Its tip in view from the strike to the net, at the field
        // of view 50/65/85 (TackleCheck.RodFightShares), before: float 81/89/100 %, lure 7/47/100, fly 63/91/100.
        // It stays at a side most of the time and crosses over in a second or two: going through the middle evenly it stood upright in the line of
        // sight for seconds, its bend seen end on, and the rod read as straight from the eye on a taut line (Logs/tackle-edit/01-rods-fights).
        // It begins on the side the strike took it to (strikeSide). The spinning rod, short, lies further across to the left, 50 degrees (to the right, where the hand is already, 30), less when lowered for a run (its tip left the view): pointed after the
        // fish its bend was seen end on from 1 s on and it read as a straight stick again (bend2-lure-eye).
        float up = Mathf.SmoothStep(0, 1, fightHold), side = leanSide * up * (1 - struck), low = Mathf.SmoothStep(0, 1, lowered2) * up;
        if (Way == Tackle.Lure) at += new Vector3(FightOut, FightLow, FightFwd) * up;
        if (Way == Tackle.Float) at += (new Vector3(FloatOut, FloatLow, FloatFwd) + new Vector3(FloatOver, 0, 0) * sideRight) * up;
        // The spinning and fly rods too go over to the left with a fish to the right, or the bend toward it lies along the line of sight from
        // the eye to the left of the rod and reads as a straight stick (lure: seen 178 deg on the screen, RodEyeBends).
        else at += new Vector3(Way == Tackle.Lure ? LureOver : FlyOver, 0, 0) * sideRight * up;
        if (PoseB) at += new Vector3(0, -0.06f, 0.12f) * up; // probes only: the film's pose, low and forward
        // Upright on the right with the fish ahead, the hand a little further out to the right: the eye then looks at the bend's plane from
        // beside it rather than along it (TSUUmWgg2oA: the blank lies well off the line of sight, out at the right).
        // Less on a screen squarer than 16:9 at the narrowest view: there the hand would touch the right edge as it changes sides (at 16:9 and 50 degrees its edge is at 0.93 of the width).
        if (Way != Tackle.Fly) at += new Vector3(RightOut * Mathf.InverseLerp(0.6f, 0.82f, Mathf.Tan(Settings.Now.fieldOfView * 0.5f * Mathf.Deg2Rad) * (Application.isPlaying ? Lens.aspect : 16 / 9f)), 0, 0) * Mathf.SmoothStep(0, 1, Mathf.Clamp01(leanSide)) * up;
        // Going over, both hands dip and reach out a little: straight across, the winding hand passed 38 cm before the eye, now 44 (runs 619, 620). Only further out does nothing, Hands.Within draws it in again.
        if (Way != Tackle.Fly) at += new Vector3(0, -0.1f, 0.05f) * ((1 - leanSide * leanSide) * up);
        at += new Vector3((Way == Tackle.Fly ? 0.06f : -0.04f) * side, (Way == Tackle.Fly ? 0.08f : Way == Tackle.Lure ? -0.03f : 0) * up - 0.05f * low, Way == Tackle.Fly ? 0.1f * up : Way == Tackle.Lure ? -0.03f * up : -0.1f * up); // drawn in to the body, or the arms stand out stiff before the eyes; the fly reel at the very butt would sink out of view
        // Working a lure the rod is held near level, the tip under the eye and off across the body some 25 degrees (reference-rods.md,
        // TSUUmWgg2oA): the line then leaves it in a slant the eye follows to the lure, where held up in front it hung like a wire straight down
        // over the lure; and the reel and the winding hand come into view at the lower middle.
        float aside = Mathf.SmoothStep(0, 1, retrieving), across = aside * (1 - Mathf.SmoothStep(0, 1, sinking));
        at += new Vector3(-0.03f, 0.055f, 0.03f) * aside; // both hands before the chest as filmed (xbeaWxipvXg), not at the belt, where the winding hand hung from a bent wrist; the reel leans over to the winding hand a little (12 degrees below): at 38 the pin of its knob pointed steeply down and the hand hung from the wrist
        // Winding or stripping, both hands come up to where the eye has them: the crank's lower half went out under the edge of the view, and the arm seemed to end
        // (HandsReview.RodsFilm, LOW). With a fish on the spinning rods are up already.
        at += Vector3.up * (Mathf.SmoothStep(0, 1, handsUp) * (Way == Tackle.Fly ? Mathf.Lerp(0.09f, 0.06f, up) : (Way == Tackle.Float ? 0.08f : 0.065f) * (1 - up)));
        at += new Vector3(0, -0.02f, 0.04f) * Slackened; // the fish in the hand: the rod given forward and down a little, slack to the mouth
        // The take jerks the rod in the hand, 1.5 cm towards the fish at once, and it is held there a little till the strike.
        if (Way == Tackle.Lure && TakenHard) { float since = clock - tookAt; at += eye.InverseTransformDirection(takeWay) * (0.015f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(since / 0.1f) * 0.5f) * Mathf.Lerp(1, 0.3f, Mathf.Clamp01((since - 0.1f) / 0.2f))); }
        // Walking, the arm is drawn in and gives with the steps: lowest a moment after the foot comes down, over to the side of the foot that carries, the tip after the hand.
        at += new Vector3(0.009f * Mathf.Sin((stride - 0.1f) * Mathf.PI), -0.02f - 0.010f * Mathf.Cos((stride - 0.12f) * 2 * Mathf.PI), -0.025f) * walking;
        // The hand that holds gives to the one that turns: pushed forward with the knob at the top, down with it in front. Winding or with a fish on it
        // wanders besides; it stood like a statue beside a working hand, by which a judge knew the game (Logs/hands/376). The tip is hardly moved, or the lure would jerk.
        float turns = Mathf.Clamp01(winding / 1.36f), stirs = Mathf.Max(turns, up, 0.7f * reached);
        float Stray(float seed) => (Mathf.PerlinNoise(clock * 1.2f, seed) - 0.5f) * 0.028f * stirs;
        bool fights = Sim?.Fish == FishState.Hooked; // the line hangs on this very tip: with a fish on it the hand adds no pull of its own, that is the sim's
        float heavy = fights || Sim == null ? 0 : Mathf.InverseLerp(0.3f, 6, Sim.Tension); // little with an empty line
        float gives = turns * (0.004f + 0.009f * Mathf.PerlinNoise(clock * 0.8f, 44)) * (1 + 1.2f * heavy); // more at one turn than at the next
        float nods = fights ? 0 : turns * Mathf.Lerp(0.25f, 1.3f, heavy) * cranked.z; // the tip, once a turn
        at += new Vector3(Stray(41), Stray(42) - gives * cranked.z, 0.6f * Stray(43) + gives * cranked.y);
        rod.SetLocalPositionAndRotation(at + drawnTo + new Vector3(Drift(1) * 0.006f, Drift(2) * 0.008f + shake * (0.006f + 0.02f * struck), 0), (Way == Tackle.Fly ? FlyLine.Lean(angle) : Quaternion.identity) * Quaternion.Euler(-32 + 19 * aside + 10 * Slackened + angle - trails + nods + 0.9f * walking * Mathf.Cos((stride - 0.3f) * 2 * Mathf.PI) - (Way == Tackle.Float ? 2 + FloatUp * pulled - 8 * sideOn : Way == Tackle.Lure ? 2 + FightUp * pulled + pump : 10) * up + (PoseB ? 15 : 0) * up + (Way == Tackle.Fly ? FlyRunLower : RunLower) * low + 4 * Mathf.SmoothStep(0, 1, flyNear) + NearPitch * closing - LiftAngle + Drift(3) * 1.6f + shake * (1.5f + 5 * struck), -5 + (Way == Tackle.Fly ? 26 * side + 38 * leanSide * struck - 36 * Mathf.SmoothStep(0, 1, flyNear) : acrossTo * Mathf.Max(up, struck)) * (1 - (Way == Tackle.Float ? 0.6f : 0.45f) * low) + NearSide * leanSide * closing - 11 * across + (Way == Tackle.Fly ? 0 : 16 * back * back) + Drift(4) * 1.6f + 0.8f * turns * cranked.y, -12 * side + (Way == Tackle.Fly ? 15 * leanSide * struck : ReelRoll * Mathf.Max(struck, up * (1 - closing))) - 12 * across + 1.5f * turns * cranked.z));
        // A turn of the view faster than a person swings 3.7 m of rod: the rod comes after, its tip no faster than about 7 m/s from turning, and
        // catches up softly. About the hand, which goes with the body; aim and cast stay the view's.
        // At rest with the line on the water the fly rod points after the fly, a little under level, its tip some 90 cm over the water with the line hanging from it, as
        // filmed. Down to 20 cm no wrist could follow: the elbow came up level with the hand and the sleeve lay across the corner of the view. Pitched in the eye's own frame it stayed at the eye's height, and the line fell from
        // it like a pole to the feet (Logs/tackle-edit/05-rods-flywater).
        if (Way == Tackle.Fly && cast != null && lowered > 0)
        {
            var hand = rod.position;
            var toFly = cast.Fly - hand; toFly.y = 0;
            // Never more than some 30 degrees down: from a high bank the tip stays higher over the water, and the rod is seen.
            float drop = Mathf.Clamp(waterAt + 0.9f - hand.y, -0.5f * RodLength, 0);
            if (toFly.sqrMagnitude > 0.25f)
            {
                // Across the body a little, as in the footage (jhRT61Ulz78 at 101 s): the rod is seen from the hand to the tip low on the left.
                var aim = Quaternion.Euler(0, -8, 0) * toFly.normalized * Mathf.Sqrt(RodLength * RodLength - drop * drop) + Vector3.up * drop;
                rod.rotation = Quaternion.Slerp(rod.rotation, Quaternion.LookRotation(aim, Vector3.up), Mathf.SmoothStep(0, 1, lowered));
            }
        }
        if (Mathf.Abs(Trailing) > 0.01f) rod.RotateAround(rod.position, Vector3.up, Trailing);
        // Casting a fly the rod is swung in one plane, leaned 15 degrees out (FlyLine.Lean), and that plane is turned about the hand to where the
        // eye aims: the whole cast goes there, back and forward, and the loop stays in the plane. Turning the loop's front leg towards the aim
        // instead drew it out of the plane, across leg and tip.
        if (Way == Tackle.Fly && cast != null && aimed > 0 && cast.Aim.sqrMagnitude > 0.5f)
        {
            var plane = Vector3.Cross(rod.right, Vector3.up); plane.y = 0;
            if (plane.sqrMagnitude > 0.01f) rod.RotateAround(rod.position, Vector3.up, Vector3.SignedAngle(plane, cast.Aim, Vector3.up) * Mathf.SmoothStep(0, 1, aimed));
        }
        // The eye goes down to the fish at the feet, the rod stays up: with the view it pointed into the stones. Its butt comes down and in with the body, or the arm stood out stiff to it.
        if (ashore && Sim != null && Sim.Fish == FishState.Landed)
        {
            rod.RotateAround(eye.position, eye.right, 0.75f * eyeLifted);
            rod.position += Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(0, -0.08f, -0.1f) * Mathf.SmoothStep(0, 1, eyeLifted / -40);
        }
        // A fish held in both arms and let go kneeling: the rod under the arm as well, for the whole of it. Left out (InArms), it stayed where
        // the fight had it, with no hand on it, before the body with its butt behind the shoulder (lure-release-large, 0.5 kg).
        // Stood up again, the right hand takes the rod back from under the arm in 1.3 s (retake): at once it leapt out in one frame, in 0.7 s the lure hanging from the tip was flung out level for half a second.
        float tucked = Mathf.Max(Mathf.SmoothStep(0, 1, Mathf.Max(Carried / 0.5f, retake)), InArms ? Kneeling ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.15f, 0.8f, letting)) : 0 : Mathf.SmoothStep(0, 1, Unhooking / 0.5f));
        if (tucked > 0)
        {
            var level = Quaternion.Euler(0, eye.eulerAngles.y, 0);
            float t = tucked;
            rod.SetPositionAndRotation(Vector3.Lerp(rod.position, eye.position + level * new Vector3(0.22f, -0.46f, -0.12f), t), Quaternion.Slerp(rod.rotation, level * Quaternion.Euler(-10, 22, 0), t)); // under the arm and out ahead at the lower right: steeper, a stick stood in the picture that came from nowhere
        }
        // Kneeling, butt and reel stay out of the lake: the rod is drawn over the water, so that what dips in is cut off at its line.
        if (sunk > 0) rod.position += sunk * (Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(0.1f, 0, 0.16f) * (1 - tucked) // the hand further off, or raised so it filled the view
            + Vector3.up * Mathf.Max(0, bank.y + 0.04f - Mathf.Min((rod.position - rod.forward * 0.33f).y, (rod.position - rod.up * 0.12f).y)));
        if (netBlend <= 0) netLift = 0;
        if (netBlend > 0) // the net in the water: the rod held high and a little across, to bring the fish in over the hoop, wherever the eye looks
        {
            var level = Quaternion.Euler(0, eye.eulerAngles.y, 0);
            // Sunk, the net waits and the fish is played on as before; the rod goes up to lead its head over the hoop only as it comes within 4 m,
            // right over it from 1.5 m. Lifted as soon as the net went in, the tip stood above the view for seconds on end (Logs/tackle-edit/07-rods-fights).
            float near = Sim.Fish == FishState.Hooked && !netted ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(4, 1.5f, Flat(Sim.FishPosition - lastHoop).magnitude)) : 1;
            float t = netLift = Mathf.SmoothStep(0, 1, netBlend) * near;
            // The hand up before the shoulder, in the picture with a piece of the blank (at 0.32 down, 0.32 ahead it lay below it and the rod came out of nothing).
            var butt = eye.position + level * Vector3.Lerp(new(0.2f, -0.16f, 0.38f), new(NetHandOut, NetHandLow, 0.26f), Mathf.SmoothStep(0, 1, netLead));
            var reach = Flat(lastHoop - butt);
            var over = reach + Vector3.up * Mathf.Sqrt(Mathf.Max(0.25f, RodLength * RodLength - reach.sqrMagnitude)); // the tip right over the hoop: the fish comes in under it
            var high = over.sqrMagnitude > 0.01f ? Quaternion.LookRotation(over, level * Vector3.up) : level * Quaternion.Euler(-58, -8, 0);
            rod.SetPositionAndRotation(Vector3.Lerp(rod.position, butt, t), Quaternion.Slerp(rod.rotation, high, t));
        }
        // Swung in on the line to the hand: the rod up and its tip right over the mouth, so that the fish hangs straight under it and the float
        // or the lead lies on that line (ToMouth). Held as for a fight, the tip stood 2 m off to the right and the line ran level from a float
        // under it to a fish hanging straight down (Logs/hands/270/in-masu in agent-a07abb83ffbe677b3).
        if (hanging > 0)
        {
            var level = Quaternion.Euler(0, eye.eulerAngles.y, 0);
            // Half way up at once as it comes out, the rest as it is lifted: with the fight's pose gone as the fish landed and this one only coming
            // with the lift, the rod sank to 21 degrees in between and its tip came down to the rising mouth (RodLiftTip, 0.45 s).
            float t = Mathf.SmoothStep(0, 1, hanging) * (0.8f + 0.2f * Mathf.SmoothStep(0, 1, Mathf.Min(1, lift / Taken)));
            var butt = eye.position + level * new Vector3(0.2f, -0.16f, 0.38f);
            // The tip a little beyond the mouth, the rod some 70 degrees up: right over it the rod stood upright, the weight down its length,
            // and it stayed straight as a stick under a 400 g trout (Logs/tackle-edit/27-rods-fights/lip-float-wing).
            var reach = Flat(lipAt + level * Vector3.forward * 0.6f - butt);
            var over = reach + Vector3.up * Mathf.Sqrt(Mathf.Max(0.25f, RodLength * RodLength - reach.sqrMagnitude));
            // A heavy fish is swung in on a rod held lower, 55 degrees for 1.2 kg and over, the bend in the tip over the fish: stood up at 75 under
            // it, the whole rod turned over into a J (RodLiftTip). A light one still on the rod some 70 up.
            float steepest = Mathf.Lerp(70, 55, Mathf.InverseLerp(0.3f, 1.2f, kg)) * Mathf.Deg2Rad;
            var ahead = reach.sqrMagnitude > 0.01f ? reach.normalized : level * Vector3.forward;
            // and never under 40 degrees: with the mouth still 3.5 m out, "the tip over it" laid the rod down to 16 degrees and the tip came down
            // to meet the fish lifted to it (RodLiftTip): it is the rod that lifts it.
            float lowest = 50 * Mathf.Deg2Rad, rises = Mathf.Atan2(over.y, reach.magnitude);
            if (rises > steepest) over = ahead * Mathf.Cos(steepest) + Vector3.up * Mathf.Sin(steepest);
            else if (rises < lowest) over = ahead * Mathf.Cos(lowest) + Vector3.up * Mathf.Sin(lowest);
            rod.SetPositionAndRotation(Vector3.Lerp(rod.position, butt, t), Quaternion.Slerp(rod.rotation, Quaternion.LookRotation(over, level * Vector3.up), t));
        }
        if (!arms) arms = GetComponent<Hands>();
        if (arms) rod.position = Vector3.Lerp(rod.position, arms.Within(rod.position, rod.rotation), 1 - tucked);
        // Nobody holds a rod dead still: the breath lifts the shoulder, the arm sways, and what the other arm does comes through the body (Hands.Fish).
        float breath = Mathf.Sin(clock * 1.4f + 5 * Mathf.PerlinNoise(clock * 0.11f, 3));
        rod.SetPositionAndRotation(rod.position + eye.rotation * (Swayed + new Vector3(Drift(5) * 0.005f, breath * 0.0009f + Drift(6) * 0.003f, 0)),
            Quaternion.AngleAxis(Swayed.x * 70, eye.up) * Quaternion.AngleAxis(-breath * 0.12f - Swayed.y * 70, eye.right) * rod.rotation);
        if (layBlend > 0) // laid down on the bank and the rest, wherever the angler goes
        {
            float t = Mathf.SmoothStep(0, 1, layBlend * 2); // all the way down with the hand still on it (Laid), and up again only once the hand is back
            rod.SetPositionAndRotation(Vector3.Lerp(rod.position, layButt, t), Quaternion.Slerp(rod.rotation, layTurn, t));
        }
        if (Exchanging) PutAway();
        return rod.TransformPoint(0, 0, RodLength);
    }

    RodBeam beam;
    bool beamFlown;
    float flick, flickFor, flickOver; // the forward throw's push, still to give, over how long
    float throwIn, throwPower; // seconds to the release point, and the cast's strength
    Vector3 throwAt;           // the cast's speed, worked out as the button was let go
    float launchIn = -1, crossedAt; // share of this frame at which the rig is let go, -1 for none; seconds into the frame the butt reached the release point
    Vector3 simTip;            // the tip the sim was last given
    public static string LaunchNote; // probes only: how the last rig was let go

    void Launch()
    {
        throwIn = 0;
        thrown = Sim.Cast(throwAt);
        if (thrown) { Threw?.Invoke(throwPower); Hint.Done("cast"); } // a cast made needs no telling how
    }
    float fightHold; // 0 to 1: the rod up and out to the side for a fight
    float netLift;   // 0 to 1: the rod lifted to lead the fish over the sunk net
    float hanging;   // 0 to 1: a landed fish swung in on the line, the rod up over it
    float lowered;   // 0 to 1: the fly rod lowered while the line lies on the water
    float aimed;     // 0 to 1: the fly rod's swing turned to the aim while it casts
    Vector3 backDrift; // where the hand had drifted to on the back cast, carried into the forward stroke
    /// 0 to 1: the fly rod resting, pointed down at the fly (Hands lays the forearm level from the right for it).
    public float FlyRest => Way == Tackle.Fly ? Mathf.SmoothStep(0, 1, lowered) : 0;
    float strikes;   // 0 to 1: the arm up with a strike
    float jerked, yields; // by how much a jerk of the fish has drawn it down again: on its way, and as it is seen
    /// 0 to 1: the arm up with a strike, the forearm along the butt (Hands).
    public float StruckUp => Mathf.SmoothStep(0, 1, strikes);
    float fought;    // seconds of this fight
    float lowered2;  // 0 to 1: the rod down and level while a fish runs
    float retrieving; // 0 to 1: the lure rod low and to the side while a lure is worked
    float handsUp;    // 0 to 1: both hands up in the view while the left one winds or strips
    float sinking;    // 0 to 1: the lure rod pointed at the sinking spoon, not across the body
    float trails, swung; // degrees the rod is behind the arm, and the arm's angle a frame ago
    float reached;    // 0 to 1: the arms stretched out after the throw
    float followRest; // degrees: where the rod is to stop after the throw, for the arm
    /// How far the rod is behind the view in a quick turn, degrees.
    public float Trailing => Mathf.DeltaAngle(eye.eulerAngles.y, heldYaw);
    float heldYaw = float.NaN, heldYawSpeed, heldFight; // where the rod points round, degrees, and how fast it turns after the view

    /// The rod's heading after the view's: critically damped (settled in some 0.3 s), never turning faster than the tip's 7 m/s allows nor
    /// more than 75 degrees behind (at 50 a quick quarter turn dragged it round at 15 m/s). A slow turn it follows with no lag one would see. Not in a fly cast, whose loop is laid by the rod.
    void HeldYaw(float dt)
    {
        // The fish in the free hand, the rod goes off to the right: sinking at ease in front it came down through hand and fish, the float on the knuckles (m0101, 1.9 to 2.4 s).
        offHand = Mathf.MoveTowards(offHand, Sim != null && Sim.Fish == FishState.Landed && (InHand || lift > Taken * 0.8f) && !ashore && !netted ? 1 : 0, dt / 0.5f);
        float want = eye.eulerAngles.y + 30 * Mathf.SmoothStep(0, 1, offHand);
        if (float.IsNaN(heldYaw) || Flying || dt <= 0) { (heldYaw, heldYawSpeed) = (want, 0); return; }
        // With a fish on, the rod is the player's hold on it: where the view turns, the pull, the hint which way to lean and the rod seen must
        // agree at once. Then it lags only a little, three times as quick and at most 20 degrees.
        // Closed over 0.2 s as a fish is hooked: at once, a strike made while the rod still trailed jumped it round in one frame.
        heldFight = Mathf.MoveTowards(heldFight, Sim != null && Sim.Fish == FishState.Hooked ? 1 : 0, dt / 0.2f);
        float w = Mathf.Lerp(16, 30, heldFight), quick = Mathf.Lerp(1, 3, heldFight), furthest = Mathf.Lerp(75, 20, heldFight); // 1/s, -, degrees
        float behind = Mathf.DeltaAngle(heldYaw, want), most = quick * 7 / Mathf.Max(1, RodLength) * Mathf.Rad2Deg;
        // Gathered no quicker than 250 degrees a second each second: the tip's 16 m/s^2 then swings a hanging float out, not up over the tip
        // (at once, a quick quarter turn whipped it round at 15 m/s).
        float spring = Mathf.Clamp((behind * w * w - 2 * w * heldYawSpeed) * dt, -250 * quick * dt, 250 * quick * dt);
        heldYawSpeed = Mathf.Clamp(heldYawSpeed + spring, -most, most);
        heldYaw += heldYawSpeed * dt;
        behind = Mathf.DeltaAngle(heldYaw, want);
        if (Mathf.Abs(behind) > furthest) heldYaw = want - Mathf.Sign(behind) * furthest;
    }
    float struckAt = -9; // clock of the last strike (not a twitch): the low pose gives way to it
    float strikeSide = 1; // the strike goes up on the right (1), or on the left (-1) with the fish more than 12 degrees off to the right
    float leanSide = 1; // -1 left to 1 right: where the rod leans after the strike and in the fight
    float closing; // 0 to 1: how far the rod is lowered to the side for a fish close under it
    /// The float and spinning rods' fight pose beyond the strike's: degrees more up, the share of the 55 degrees across, the hand out and down (m).
    /// With the fish ahead the bend lay in a plane through the eye and the rod read as a straight stick (22 and 10 % bowed in the picture,
    /// TackleCheck.RodBowSweep); the butt 25 degrees higher, less across and the hand out to the right and lower: 43 and 24 %, the float rod's
    /// tip off the left rim (x 0.06, was -0.02).
    public static bool LeadCrossing = true; // probes compare without it
    float crossing, fishWasX; // the fish's way across the view, m/s, smoothed, and where it was last frame
    float flyNear; // 0 to 1, smoothed: brief with the fly rod, its tip let down and in before the angler; held as in the fight it was over the top of the view, the fish behind the blank
    bool brief; // a fish on and the line wound in to 1.5 m, until 2.5 m are out again
    float lastSide = 1; // -1 left, 1 right: where the fish last went out of the middle
    float sideRight, sideOn, sidedAt = -99; // 0 to 1, smoothed: the float rod's fish off to the right, and off to either side
    float pulled; // 0 to 1, smoothed: the pull of the fish, from 1.5 to 5 N; the butt goes up with it, a light fish left the tip above the view
    public static float PumpUp = 10; // degrees the spinning rod comes up and down again in pumping, at full pull (1.5 to 5 N); at 18 the tip stood out of the top of the view (pump-eye)
    float pump;
    public static float FightUp = 15, FightAcross = 0.6f, FightOut = 0.04f, FightLow = 0.12f, FightFwd = 0.15f;
    /// The same for the float rod, its own: 3.6 m long, the spinning rod's pose folded it on the screen (hands-float-eye).
    /// How far the float and spinning rods go down while the fish runs: an angler holds the rod up and lets the drag work; at 30 the float
    /// rod lay low and straight with the reel and the left hand out of the picture (hands' pull-float.jpg).
    public static float RunLower = 12; // run12-float-eye: up, bent, reel in the picture (20 much the same, a little straighter)
    public static float ReelRoll = -15; // (-15: as at -30, which brought the winding hand nearer the eye. -30: the reel left of the hand as in xbeaWxipvXg; at 0 and +30 it hid behind grip and hand) degrees the float and spinning rods are turned about their own axis in strike and fight, so that the reel shows beside the hand and the forearm comes from the lower right: turned with leanSide in the strike, the arm was left standing straight down under the hand
    /// All three rods (the fly rod as well: lowered 50 it sank to the bottom of the picture, whole-fly-05-eye) over a fish within 6 m: degrees down (minus: up), turned aside, seconds to get there. The spinning rod
    /// lowered 50 and turned 40 lay flat across the bottom of the picture (whole-lure-05-eye).
    public static float NearPitch = -10, NearSide = 8, NearTime = 0.8f; // up and back, as filmed at the net (efl1nLhFZ-0, 51 to 55 s: the rod from 30 degrees to nearly upright, the fish slides in); lowered 26 it lay flat across the water at the left rim (near2-float-eye)
    public static float FlyRunLower = 12; // a running fish: the fly rod held up, the drag working (was 30, flat and short to the eye: hands, fly-fight-eye-after)
    public static float NetHandOut = 0.34f, NetHandLow = -0.24f; // the rod hand leading a fish over the net (0.44, -0.34 took the rod out of the view and gained nothing, 19-net and 20-net)
    public static float LureOver = -0.4f, FlyOver = -0.3f; // to the left with the fish to the right, metres (fly at 30 cm: seen 120 deg against 160, RodOverSweep)
    public static float RightOut = 0.08f, RightTurn = 0; // the float and spinning rods upright on the right: hand further out (m), butt further round (deg); 8 cm out: seen 102 to 113 deg against 115 to 128 (rods-round); turned 8 more lost 0.4 to 1 N of a static pull
    public static bool PoseB; // probes only: the hand low and forward, the blank across to the left, as in TSUUmWgg2oA
    public static bool LandGives = true; // probes: false for the landing before 2026-12-30
    public static bool FloatAheadRight = true; // probes only: false for the side rule before 2026-12-29
    public static float YawTest = float.NaN; // probes only: where the rod is turned in the fight, degrees
    public static float FloatAway = 55, FloatLeft = 44; // the float rod's butt off the way to the fish, degrees, and how far left it may go
    public static float FloatUp = 15, FloatAcross = 0.2f, FloatOut = 0.06f, FloatLow = 0.04f, FloatFwd = 0.2f, FloatOver = -0.4f; // FloatOver: to the left with the fish to the right (40 cm: the bend to the right then seen 118 deg on the screen, at 14 cm 165, a stick). Higher, nearer and 26 cm over, the knob's side of the turned rod faced the eye, and the winding hand came to 29 cm from it and hid reel and float (FightsFloat); // hand and reel back in the frame (grip at y 0.19, was -0.39), RodBowSweep
    float acrossTo = -38; // degrees in the view the float or spinning rod is turned to its side after the strike and in the fight
    Tackle beamFor;
    float beamLength;

    /// Rod and line in turn, 1/120 s each, with a fish on a short line. A whole frame each, the pull was a frame behind the tip: on half a metre of
    /// line a small fish swings on it three or four times a second, and at 30 or 17 frames a second it was flung up over the rod (HandsReview.Flung).
    void Together(RodBeam beam, float dt, float reel)
    {
        int parts = Mathf.Max(1, Mathf.CeilToInt(dt * 120 - 0.01f));
        for (int i = 0; i < parts; i++)
        {
            beam.Line(Mathf.Min(Sim.Tension, 25) * (1 + 0.22f * holding * Nod), Sim.HookPosition, Sim.Tension > 0 ? FishingSim.LineStiffness / Mathf.Max(1, Sim.LineLength) : 0);
            beam.Tick(dt, (float)i / parts, (i + 1f) / parts);
            Sim.Tick(dt / parts, beam.Tip, waterAt, reel);
        }
    }

    /// The beam of the rod in the hand, made anew when the rod changes.
    RodBeam Beam()
    {
        if (beam != null && beamFor == Way && beamLength == RodLength) return beam;
        var taper = Way == Tackle.Fly ? RodBeam.Taper.Fly(RodLength) : Way == Tackle.Lure ? RodBeam.Taper.Lure(RodLength) : RodBeam.Taper.Float(RodLength);
        if (Made) taper.free = Made.free;
        var rings = Way == Tackle.Fly ? FlyRings : SpinRings;
        beam = new RodBeam(taper, Made ? Made.rings.Take(Made.rings.Length - 1).Select(r => r.z).ToArray() : rings.Where(g => g.t < 1).Select(g => g.t * RodLength).ToArray());
        (beamFor, beamLength) = (Way, RodLength);
        beam.Reset(rod.position, rod.rotation);
        return beam;
    }

    /// The blank drawn along the beam: rings round its centre line, turned with it without twisting; the guides on it.
    float settles;    // how far the arms are past their place after a strike: 1 is 9 cm
    Vector3 overshot; // and by how much that moves the drawn tip
    /// The hands' way past their place: the chest is not to follow it, or it took the rod along in the next frame (Hands.Within).
    public Vector3 Overshot => eye.up * (0.09f * settles);

    /// After bend and sim, on the drawn rod alone: posed with it, the rod's tip took it to the line and a strike pulled otherwise than before (HandsReview.SamePull).
    void Overshoots()
    {
        overshot = default;
        if (Mathf.Abs(settles) < 1e-4f) return;
        var at = rod.InverseTransformPoint(tip);
        rod.position += Overshot;
        rod.RotateAround(rod.position, Vector3.Cross(eye.up, rod.forward).normalized, 0.09f / RodLength * Mathf.Rad2Deg * settles);
        overshot = rod.TransformPoint(at) - tip;
    }

    Vector3 BuildRod()
    {
        var beam = Beam();
        Vector3 grip = rod.position;
        Quaternion holds = rod.rotation;
        if (Made) return Made.Lay(z => beam.Local(z, grip, holds), eye.GetComponent<Camera>()); // its bones laid along the beam
        Vector3 Centre(float t) => beam.Local(t * RodLength, grip, holds);
        Vector3 Ahead(float t) { var d = Centre(Mathf.Min(1, t + 0.01f)) - Centre(Mathf.Max(0, t - 0.01f)); return d.sqrMagnitude > 1e-10f ? d.normalized : Vector3.forward; }
        // Near the breaking load the blank shivers, as the reel's warning sounds.
        float strain = Sim != null && Sim.BreakingLoad > 0 ? Mathf.InverseLerp(0.75f, 1, Sim.Tension / Sim.BreakingLoad) : 0;
        var pulled = rod.InverseTransformDirection(bend);
        pulled.z = 0;
        var shiver = (pulled.sqrMagnitude > 1e-6f ? new Vector3(-pulled.normalized.y, pulled.normalized.x, 0) : Vector3.right) * (0.014f * strain * Mathf.Sin(clock * 70));
        Vector3 x = Vector3.right, y = Vector3.up, was = Vector3.forward;
        for (int r = 0; r < Rings; r++)
        {
            float t = r / (Rings - 1f), radius = Thick(t);
            var c = Centre(t) + shiver * Mathf.Sin(Mathf.PI * t);
            var along = Ahead(t);
            var turn = Quaternion.FromToRotation(was, along);
            (x, y, was) = (turn * x, turn * y, along);
            for (int k = 0; k < Sides; k++)
            {
                float a = k * Mathf.PI * 2 / Sides;
                verts[r * Sides + k] = c + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * radius;
            }
        }
        // The guides and their wraps go where the blank is drawn, under it.
        if (guides != null)
            foreach (var g in guides)
            {
                if (!g.look.gameObject.activeInHierarchy) continue;
                var c = Centre(g.t);
                var turn = Quaternion.LookRotation(Ahead(g.t), Vector3.up);
                float radius = Thick(g.t);
                g.look.SetLocalPositionAndRotation(c + turn * new Vector3(0, -radius, 0), turn);
                for (int i = 0; i < g.wraps.Length; i++)
                {
                    g.wraps[i].SetLocalPositionAndRotation(c + turn * new Vector3(0, 0, (i * 2 - 1) * 0.0108f * g.size), turn);
                    g.wraps[i].localScale = new Vector3(radius + 0.0004f, radius + 0.0004f, 0.0075f * g.size);
                }
            }
        var end = Centre(1);
        // Quietly: a renderer that hears of a new shape makes the engine sort every tree again, every frame.
        const MeshUpdateFlags quiet = MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontRecalculateBounds;
        blank.SetVertices(verts, 0, verts.Length, quiet);
        blank.RecalculateNormals(quiet);
        return rod.TransformPoint(end);
    }

    Material tipGlow, bodyGlow;
    float lineLit = -1, lineSmooth; Color lineBase; // the mono line's light as last set, and its own colour and smoothness

    /// By night the fluorescent paint has no light to give back and the luminous tip is what is seen; by day the other way round.
    void Glow()
    {
        float day = Mathf.InverseLerp(4.3f, 6.5f, Day.Hour) * Mathf.InverseLerp(20.8f, 18.8f, Day.Hour);
        tipGlow.SetColor("_EmissiveColor", new Color(0.7f, 1, 0.2f) * Mathf.Lerp(3.5f, 0.4f, day));
        bodyGlow.SetColor("_EmissiveColor", new Color(1, 0.16f, 0.02f) * Mathf.Lerp(0.08f, 0.45f, day));
        // Clear mono in the air gives back the sky's light along its length: a pale thread, not the dark hair it was against the sky.
        // The pale wing of the dry fly is what is seen of it far out: it gives back the sky's light, as white hackle does.
        // By a full moon both give back three times as much, as the water round them does: orange on its haze, the yarn was lost beside the moon's road.
        float moon = 1 + 2 * Day.Moonlit;
        if (wingLook) { wingLook.SetColor("_EmissiveColor", new Color(0.9f, 0.9f, 0.88f) * Mathf.Lerp(0.02f * moon, 0.35f, day)); }
        // The yarn gives back what sky there is, a little more at dusk than the water does, so it is found there too.
        if (postLook) postLook.SetColor("_EmissiveColor", PostColour * Mathf.Lerp(0.04f * moon, 0.2f, day));
        if (hairLook) hairLook.SetColor("_EmissiveColor", HairColour * Mathf.Lerp(0.12f * moon, 0.3f, day)); // as the wing: the sky's light, which white hair gives back
        // With the sun, as the fly line: high, the sky's light along it; low, at 19:30, hardly any, or it stood out as a white glowing wire before
        // the pale pebbles (4986457a, 19:30).
        float sunUp = life && life.Sunward != Vector3.zero ? Mathf.Clamp01(life.Sunward.y / 0.4f) : 0;
        // A little of its own at dusk and by night, so that a thin grey thread can be followed from the tip to the water when looked for.
        // By day less than the sky behind it gives: at 0.25 the pale thread was lost against the sky over the tip (rods-round, judge 2026-12-30).
        if (lineSkin) lineSkin.SetColor("_EmissiveColor", new Color(0.8f, 0.83f, 0.8f) * Mathf.Lerp(0.035f, MonoDay, day * sunUp * sunUp * Weather.Now.Sun));
        // And dimmer and duller itself as the light goes: clear and smooth, it gave back the bright west sky over dark water and stones. Only its
        // colour: the material is see-through and its alpha is the line's own (scaled with it, it was gone by 19:30 and all night).
        if (lineSkin && Mathf.Abs(sunUp - lineLit) > 0.01f)
        {
            if (lineLit < 0) (lineBase, lineSmooth) = (lineSkin.GetColor("_BaseColor"), lineSkin.GetFloat("_Smoothness"));
            lineLit = sunUp;
            var dim = lineBase * Mathf.Lerp(0.6f, 1, Mathf.Sqrt(sunUp));
            dim.a = lineBase.a;
            lineSkin.SetColor("_BaseColor", dim);
            lineSkin.SetFloat("_Smoothness", Mathf.Lerp(0.45f, lineSmooth, sunUp));
        }
    }

    void Show(float dt)
    {
        Glow();
        var f = Sim.FloatPosition;
        f.y = Mathf.Max(f.y, GroundAt(f) + 0.03f);
        bool grasps = InArms && (Kneeling ? letting < Swims + (Big ? 0.5f : 0) || Lingers : Keeping ? load <= 0 && keeping > KeepSeconds - 0.08f : lift >= Taken && (TailFirst || InHand)); // a cast at once finds the hand on the rod
        Carried = Mathf.MoveTowards(Carried, grasps ? 1 : 0, dt / (Keeping ? 0.35f : Kneeling && !grasps ? 1.6f : grasps && !(TailFirst && !InHand) ? Kneeling ? 0.5f : 0.9f : 0.7f));
        if (Flying) { ShowFly(dt); OnTheRod(Pixel(Lens), dt); return; }
        bobber.gameObject.SetActive(!Sim.LineBroken && Way == Tackle.Float && !Sim.Ledger);
        sinker.gameObject.SetActive(!Sim.LineBroken && Way == Tackle.Float && Sim.Ledger);
        if (Sim.Ledger) sinker.SetPositionAndRotation(Sim.FloatPosition, Quaternion.FromToRotation(Vector3.up, (Sim.Line[^2] - Sim.Line[^1]).normalized));
        Rest();
        // Upright when floating, hanging along the line otherwise.
        var along = (Sim.Line[^1] - Sim.Line[^2]).normalized;
        bool floating = Mathf.Abs(f.y - waterAt) < 0.3f;
        // From three and a half metres on it stays as large in the eye as there, and so do its dips, or a bite far out could not be seen.
        float far = Mathf.Max(1, Vector3.Distance(eye.position, f) / 3.5f);
        bobber.localScale = FloatShape * far;
        // Not the plunge of the landing: the rig going under 30 cm and coming up was drawn 2.6 m deep at 30 m, and the float was gone for the second
        // a beginner looks for where it fell (Logs/tackle-edit/05-rods-flight). Drawn as deep as it is, its top stays out, as a real one bobs up.
        landing = Mathf.Max(0, landing - dt);
        bool settled = SlackDrawn && landing <= 0;
        takenUp = Mathf.MoveTowards(takenUp, settled ? 1 : 0, dt / (settled ? 1.5f : 0.15f)); // wound in over a second and a half, as a hand turns the handle
        if (floating && (f.y < waterAt || Sim.Raised > 0) && (landing <= 0 || Sim.Fish != FishState.None)) f.y = waterAt + (f.y - waterAt) * far;
        // A crucian lifts the shot: the float rises, tips and lies flat on the water, as a lift bite does (Lincolnshire Life, Angling Times). It
        // lies across the view, to a side the place picks: leaned along the line, toward the angler, it stood near upright from the eye at 14 m
        // and the hint's "옆으로 누우면" was not seen. Only how it is drawn; Sim.Raised is the sim's.
        float lies = floating ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.3f, 1, Sim.Raised)) : 0;
        if (Sim.Raised <= 0) lieWay = Quaternion.AngleAxis((Mathf.Repeat(f.x * 3.7f + f.z * 5.3f, 1) - 0.5f) * 40, Vector3.up) * Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(f - eye.position, Vector3.up).normalized) * (Mathf.Repeat(f.x * 7.31f + f.z * 3.17f, 1) > 0.5f ? 1 : -1);
        var upright = floating ? Vector3.up - along * (0.25f + 1.1f * Sim.Raised * (1 - lies)) : -along;
        var lying = Vector3.up * Mathf.Cos(85 * Mathf.Deg2Rad) + lieWay * Mathf.Sin(85 * Mathf.Deg2Rad);
        if (lies > 0)
        {
            // Flat, it rides the ripples half under, its axis at the top of the wave there, the belly end a little lower and the orange stem up out of
            // it (82 degrees, not 85), tipped as the wave under it slopes. Laid on the still level the waves came over it and it stood stiff.
            float stem = 0.12f * bobber.localScale.y, here = Wave(f), ahead = Wave(f + lieWay * stem), behind = Wave(f - lieWay * stem * 0.6f);
            // The axis at the top of the wave; the belly end, 8 degrees down, goes half in by itself. With the axis 4 cm under, the water was drawn
            // over the orange stem and it turned pale pink by day (07-rods-floatlift).
            f.y = Mathf.Lerp(f.y, here, lies);
            float slope = Mathf.Atan2(ahead - behind, stem * 1.6f) * Mathf.Rad2Deg;
            lying = Quaternion.AngleAxis(-(82 - 85) - slope, Vector3.Cross(lieWay, Vector3.up)) * lying;
        }
        bobber.SetPositionAndRotation(f, Quaternion.Slerp(bobber.rotation, Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(upright.normalized, lying, lies)), 12 * dt));

        int n = Sim.Line.Length;
        line.positionCount = n + 1;
        // How far the hooked fish is drawn above where the sim has it (the seen stones of a brook); the line's last metre and a half and the hook go with it.
        raised = Sim.Fish is FishState.Hooked or FishState.Taking or FishState.Approaching or FishState.Nibbling ? Raised(Sim.FishPosition) : 0;
        float deep = waterAt - Sim.FishPosition.y;
        // A small one has nothing to hold the depth with: over the last three metres it comes to the top on its side, skips and splashes, as on any film
        // of a little crucian on a float rod. With the stamina rule alone an 82 g crucian drawn in over ten seconds on 7 m of line never got there
        // (Tools: Logs/drawn/Run.cs, the game's FishingSim: 0.0 to 0.1 s at the top in six seeds; now 7.6 to 8.7 s from 2.5 m off). Only drawn: the sim is not touched.
        float flatOff = Flat(Sim.FishPosition - transform.position).magnitude;
        bool spent = Sim.Stamina <= 0.2f || Little > 0 && flatOff < 3 * Little;
        beaten = Mathf.MoveTowards(beaten, Sim.Fish == FishState.Hooked && spent && deep < Mathf.Lerp(1.2f, 1.8f, Little) && flatOff < 10 ? 1 : 0, dt / Mathf.Lerp(1.5f, 0.8f, Little));
        if (AtTop > 0 && Sim.Fish == FishState.Hooked) raised = Mathf.Lerp(raised, WaterAt(Sim.FishPosition) + 0.03f * fish.Length - Sim.FishPosition.y, Mathf.SmoothStep(0, 1, AtTop)); // down as well: the line lifts a small one off the water, and it hung 5 cm over it. Rather more than half of it out: 3 to 4 cm of a fish of a kilo, and the thin root of its tail
        // On a fish that is drawn the line ends in the corner of its mouth on the side it comes from (Fish.Lip), not at the snout or under the
        // chin. Moved with dt while it is on the line; landed, ToMouth moves it (once a frame).
        bool onFish = fish.gameObject.activeSelf && Sim.Fish is FishState.Hooked or FishState.Landed;
        lipAt = onFish ? fish.Lip(tip, Sim.Fish == FishState.Hooked ? dt : 0) : Sim.HookPosition + Vector3.up * raised;
        // The way from where the sim's line ends to the mouth, given out over the line's last metre and a half. The lure's line ends at the
        // lure, which the sim keeps some 0.7 m from the fish: moved at its end alone, the line broke there in a corner of 120 degrees just before
        // the mouth (Logs/tackle-edit/16-rods-fights/lip-lure-surface). The float's line ends at the float, which stays where it is: only the hook
        // below it goes to the mouth (the last piece, to lipAt). Moved by the way from the hook to the mouth, the line's end left the float.
        var from = Sim.Lure && n > 0 ? Sim.Line[n - 1] : Sim.HookPosition;
        var toMouth = onFish ? Sim.Lure ? lipAt - from : Vector3.zero : Vector3.up * raised;
        for (int i = 0; i < n; i++)
        {
            var p = Sim.Line[i];
            p += toMouth * Mathf.Clamp01(1 - Vector3.Distance(p, from) / 1.5f);
            // Laid in its rest the line is wound tight, the tip bowed a little: one shallow curve from the tip to the float, not the sim's slack
            // chain with corners (walk/484 h8-laid). Only how it is drawn; the bites and their signs are the sim's.
            // And while a fish has it and draws the bell hard (Taking): tight and straight from the tip ring to the water, not sprung up over the
            // tip in a corner and on in waves (walk/480 s8-rings).
            if (layBlend > 0 && Sim.Fish is FishState.None or FishState.Approaching or FishState.Nibbling or FishState.Taking && n > 1)
            {
                float u = i / (float)(n - 1), span = Vector3.Distance(Sim.Line[0], Sim.Line[n - 1]);
                var taut = Vector3.Lerp(Sim.Line[0], Sim.Line[n - 1], u) + Vector3.down * ((Sim.Fish == FishState.Taking ? 0.002f : 0.015f) * span * 4 * u * (1 - u));
                p = Vector3.Lerp(p, taut, Mathf.SmoothStep(0, 1, layBlend));
            }
            // Swung in on it, the line holds the fish's weight and runs straight from the tip to the mouth: the sim's, to where the fish was in
            // the water, hung in a slack curl beside a tip bent hard (lifttip-eye from 0.6 s).
            if (hanging > 0 && Sim.Fish == FishState.Landed && n > 0) p = Vector3.Lerp(p, Vector3.Lerp(Sim.Line[0], lipAt, i / (float)n), Mathf.SmoothStep(0, 1, hanging) * Mathf.Clamp01(landedPull / 2));
            p.y = Mathf.Max(p.y, GroundAt(p) + 0.005f);
            if (i > 0 && Rower.Under) p = Rower.Under.Round(p);
            line.SetPosition(i, p + overshot * (1 - (float)i / n)); // from the tip that is seen
        }
        line.SetPosition(n, Sim.LineBroken || Sim.Lure && Bare ? Sim.Line[^1] : Sim.Lure && Sim.Fish is not (FishState.Hooked or FishState.Landed) ? Sim.FloatPosition : lipAt);
        Drown(n);
        // Not on the taut line of a laid rod: its straight chord passes the still level in a few points, and laid on the waves read under them
        // they made a corner of 12 to 70 degrees that came and went every 0.3 s (TackleCheck.RodLaidBell).
        if ((splashed || Sim.Lure) && layBlend < 0.5f) Afloat(n);
        // On a drawn fish the float rod's hook and its bait sit where the line ends, in the corner of the mouth, not on the nose where the sim has it.
        var hookAt = onFish ? lipAt : Sim.HookPosition;
        if (rigHook)
        {
            // The hook hangs from the line by its eye, its bend seen side on; the bait is threaded on the bend. On a fish it lies along the line's last piece.
            var shank = hookAt - (onFish && n > 0 ? line.GetPosition(n - 1) : Sim.FloatPosition);
            shank = shank.sqrMagnitude > 1e-6f ? shank.normalized : Vector3.down;
            var across = Vector3.Cross(shank, (hookAt - eye.position).normalized);
            rigHook.SetPositionAndRotation(hookAt, Quaternion.LookRotation(-shank, across.sqrMagnitude > 1e-6f ? across : Vector3.forward));
            // On a fish the size of its mouth, as in the hand (ToMouth): on a smelt under 100 g it was drawn as large as its eye (fish-art).
            rigHook.localScale = Vector3.one * (onFish ? Mathf.Clamp(fish.Length / 0.25f, 0.5f, 1) : 1);
            rigHook.gameObject.SetActive(bobber.gameObject.activeSelf);
        }
        if (onHook) onHook.SetPositionAndRotation(hookAt, rigHook ? rigHook.rotation : Quaternion.LookRotation(Vector3.up));
        // Real line is thinner than a pixel; widen it with distance so it stays a hair on screen. In the sun a mono line in the air shows as a pale
        // curve from the tip to the float: a pixel and a quarter at least, or a beginner lost it in the eye's pictures (Logs/tackle-edit/*-rods-flight).
        // Its widths are set when the line has its last shape for the frame (Widen, from Tick).
        float pixel = Pixel(Lens);
        OnTheRod(pixel, dt);

        if (Way != Tackle.Float) ShowLure(dt);
        if (swimsOff == fish && (Following || Keeping)) { swimsOff.Stop(); swimsOff = null; } // the body is wanted for something else
        if (swimsOff && !swimsOff.Away(dt)) swimsOff = null;
        if (Kneeling) { ToMouth(dt, n, 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Hookless + 0.1f, Hookless + 0.45f, letting))); return; }
        // An unseen fish sent to the bait is drawn from the take: where float fish bite (a metre and more, ten metres off) one coming to the bait
        // cannot be seen (Logs/holding/1222-1323-nosing); a fish that could be seen before is drawn by Holding all the way (Shown).
        bool landed = Sim.Fish == FishState.Landed, alive = landed || Sim.Fish is FishState.Hooked or FishState.Taking;
        if (alive && (!fish.gameObject.activeSelf || swimsOff == fish)) { swimsOff = null; fish.Weigh(kg); (lift, InHand) = (0, false); } // the one swimming off is wanted again
        if (swimsOff != fish) fish.gameObject.SetActive(alive || Following || Keeping);
        if (!alive) { Unshade(); return; }
        if (!landed)
        {
            if (Sim.Fish == FishState.Taking && !tookShown) fish.Take();
            tookShown = Sim.Fish == FishState.Taking;
            if (Sim.Fish == FishState.Hooked) (fish.Tired, fish.Viewer) = (Mathf.Lerp(1 - Sim.Stamina, 1, AtTop), eye.position);
            fish.Led = Sim.Fish == FishState.Hooked ? AtTop : 0;
            fish.Swim(Sim.FishPosition + Vector3.up * raised, Sim.Fish == FishState.Hooked ? (0.35f + 0.65f * Sim.Stamina) * Who.nature.wriggle : 0, dt);
            // A back a hand's breadth under the surface shows through any glare: the veil lifts as it comes up.
            if (life)
            {
                float under = waterAt - Sim.FishPosition.y - raised, murk = InStream ? Spate.At(Save.Clock()) : 0, lamped = Lamped(fish.transform.position);
                float hidden = sight.Hidden(life, Sim.FishPosition, waterAt, 0, dt, fish.Flash) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.05f, 0.6f, under));
                float top = AtTop * Mathf.Lerp(0.45f, 0, lamped); // on its side at the top the wet flank throws the sky back, or it lies there in the colours of the stones; at 0.7 in the sun it burnt out to a white cut-out. A lamp by night is no sky: the raised eye made a pale pink lump of it
                // Under the water, as it turns, its scales throw the sky back for a moment: what an angler sees first of a fish in clear water. A short glint,
                // not a lamp: by day, little under cloud, none by night but by a lamp; less through the water above it, none through murk or where it is hidden.
                float light = Mathf.Max(Mathf.Clamp01(life.Sunward.y * 4) * Mathf.Lerp(0.25f, 1, Weather.Now.Sun), 0.5f * lamped);
                float flank = Flashes ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.3f, 0.75f, fish.Flash)) * FlankGleam * light * (1 - hidden) * Mathf.Exp(-Mathf.Max(0, under) / 1.2f) * (1 - murk) : 0;
                // A hooked one is looked for: as anglers find fish, a dark moving back over the paler stones, not stones' colour. Its veil (a fish lost in the
                // water's colours, Wary.Sight) is kept for the wild ones; this one is veiled a third as much and its back drawn darker, while under the water
                // and not turning its flank to the light or lying at the top. (A 0.4 kg crucian 3.5 m off at noon was as good as invisible: Logs/hands/17.)
                float rawHidden = hidden, rawTop = top;
                if (Sim.Fish == FishState.Hooked && Looked)
                {
                    hidden *= 0.15f;
                    float down = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.02f, 0.15f, under)) * (1 - AtTop);
                    top = Mathf.Lerp(top, -DarkBack * (1 - murk), down); // at the top it keeps the sky on its wet flank
                }
                Veiled = (hidden, murk, Sim.Bottom, top, flank, rawHidden, rawTop);
                fish.Veil(hidden, murk, Sim.Bottom, flank > 0.02f ? flank : top);
            }
            if (life && Sim.Fish == FishState.Hooked) { Cut(dt); Shade(); }
            else Unshade();
            return;
        }
        Unshade();
        fish.Led = 0;
        fish.Veil(0, 0, 9, gleam);
        // Water runs off a fish just out of the lake, fast at first, then a drop now and then; after half a minute it is only damp.
        if (life && air < 30 && (dripIn -= dt) < 0)
        {
            dripIn = Random.Range(0.5f, 1.5f) * (0.05f + air * 0.035f);
            var box = fish.Looks.bounds;
            life.Get<Rings>().Drip(new Vector3(box.center.x + Random.Range(-0.5f, 0.5f) * box.extents.x, box.min.y + 0.01f, box.center.z + Random.Range(-0.5f, 0.5f) * box.extents.z));
        }
        ToHands(dt, n);
        if (Sim.Ledger) sinker.position = bobber.position; // the lead on the line to the hanging fish, where ToMouth puts the float
        // Out of the water the float hangs on the line by its own weight, along it, the line in at its foot and out at its top: turned as it
        // floats, the line left its sides in the air (ToMouth lays the line and puts the float at its middle).
        if (!Sim.Ledger && n >= 2 && lift > 0)
        {
            var up = line.GetPosition(n / 2 - 1) - line.GetPosition(n / 2 + 1);
            if (up.sqrMagnitude > 1e-6f) bobber.rotation = Quaternion.Slerp(bobber.rotation, Quaternion.FromToRotation(Vector3.up, up), Mathf.SmoothStep(0, 1, Mathf.Min(1, lift / Taken)));
        }
    }

    /// Line and float from the tip to the fish in the hand, `t` of the way from where the water left them.
    void ToMouth(float dt, int n, float t)
    {
        // From the corner of the mouth, not across the chin from the snout; or the hook in the fingers. Before the eyes it is the near corner, and the shank stands out of it for them to take.
        var Mouth = HookAt = fish.Lip(Near ? eye.position : tip, dt) + Out * (0.07f * Drawing + Gives) + (Near ? Wrung * Shank * (swallowed ? 0.02f * Drawing - 0.008f : 0.012f) : Vector3.zero); // swallowed: only the line comes out of the mouth
        if (Near && rigHook)
        {
            var turned = Wrung * Quaternion.LookRotation(Shank, Vector3.Cross(Shank, Mouth - eye.position));
            rigHook.SetPositionAndRotation(Vector3.Lerp(rigHook.position, Mouth, t), Quaternion.Slerp(rigHook.rotation, turned, t));
            if (onHook) onHook.SetPositionAndRotation(rigHook.position, rigHook.rotation);
        }
        else if (rigHook)
        {
            // The bend sits inside the mouth and only the shank comes out between the lips: at the corner it lay on a smelt's cheek like a second eyelid. For so small a mouth it is a smaller hook.
            float size = Mathf.Clamp(fish.Length / 0.25f, 0.4f, 1);
            var shank = (fish.transform.forward + (tip - Mouth).normalized * 0.5f).normalized;
            Mouth = Vector3.Lerp(Mouth, fish.transform.position, 0.4f) + shank * (0.010f * size); // its eye, where the line is tied; the bend is 12 mm behind it
            rigHook.localScale = Vector3.one * Mathf.Lerp(1, size, t);
            rigHook.SetPositionAndRotation(Vector3.Lerp(rigHook.position, Mouth, t), Quaternion.Slerp(rigHook.rotation, Quaternion.LookRotation(shank, fish.transform.right), t));
            if (onHook) onHook.SetPositionAndRotation(rigHook.position, rigHook.rotation);
        }
        // Given slack, it hangs between tip and mouth in a soft bow, a float down at its lowest.
        // Some 25 cm more line than tip to mouth: a parabola of that much more length sags sqrt(3 d s / 8) at its middle.
        float bow = Mathf.Sqrt(3 * Vector3.Distance(tip, Mouth) * 0.25f / 8) * Slackened;
        for (int i = 1; i <= n; i++) { float u = i / (float)n; line.SetPosition(i, Vector3.Lerp(line.GetPosition(i), Vector3.Lerp(tip, Mouth, u) + Vector3.down * (bow * 4 * u * (1 - u)), t)); }
        bobber.position = Vector3.Lerp(bobber.position, Vector3.Lerp(tip, Mouth, 0.5f) + Vector3.down * bow, t);
    }

    /// 0 to 1: how far the angler has given slack to a fish that lies in the hand.
    /// The same 0.55 s as the fish goes from the line into the hands (taken, in Land); an eel hangs on the line to the end.
    float Slackened => Sim != null && Sim.Fish == FishState.Landed && !Eel ? Mathf.Max(Mathf.SmoothStep(0, 1, Carried), Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.5f, 1, lift))) : 0;

    // --- letting go

    const float Aft = 0.26f; // m towards the stern from straight over the side: the oarlock is ahead there, and the arm on that side went through its horns

    /// Water that a kneeling angler can reach ahead, deep enough for this fish to lie in.
    bool Bank(out Vector3 at)
    {
        at = default;
        if (walker.Seated && !Rower.Under) return false;
        float level = Still(transform.position + transform.forward);
        if (transform.position.y - level > 0.45f) return false;
        // From a boat straight over its side, the one looked to: askew, one arm would go through the planks. And far enough out for both shoulders to clear the rail.
        var ways = new[] { transform.forward };
        if (Rower.Under)
        {
            var side = Flat(Rower.Under.transform.right).normalized;
            if (Vector3.Dot(side, transform.forward) < 0) side = -side;
            ways = new[] { side, -side };
        }
        // Where the fish has water over its back, or else where it is deepest within reach.
        float most = 0.09f + fish.Length * 0.17f, enough = 0.19f + fish.Length * 0.23f;
        bool found = false;
        foreach (var way in ways)
            for (float far = Rower.Under ? 1.25f : 0.6f; far < 1.75f; far += 0.1f)
            {
                var there = transform.position + way * far;
                if (Rower.Under) there -= Flat(Rower.Under.transform.forward).normalized * Aft;
                float deep = level - SeenBed(there);
                if (deep < most || Rower.Under && Rower.Under.Covers(there)) continue;
                (found, most, at) = (true, deep, new Vector3(there.x, level, there.z));
                if (deep >= enough) return true;
            }
        return found;
    }

    /// What the fish has shown, once: also what came to nothing before because other words stood there.
    static void Showed()
    {
        foreach (var o in Openings.All) if (!Hint.Told("open " + o.key) && Openings.Open(o.key, Catches)) { Hint.Once("open " + o.key, o.told); break; } // one a fish: the first by night showed two
    }

    void Kneel()
    {
        var c = Catches[^1];
        c.released = true;
        Memory.Add(hookedAt, Save.Clock(), 1); // the fish in sight there remember it
        Catches[^1] = c;
        Showed();
        (letting, sunk, Opened, unhooked, wet, watching) = (0, 0, 0, false, false, true);
        lainFrom = fish.transform.rotation;
        // Every second out of the water it has to be given back in the water before it can go.
        tired = Revival.Tired(air + Down + Looks(c), Big);
        reviving = Revival.Holding(tired, !float.IsNaN(Brook.Level(bank)));
        c.weak = Revival.Weak(tired);
        Catches[^1] = c;
        // At once: words that wait (Hint.Once) do so till the hands are free, and the fish is gone by then. The other ones have their turn with the next fish.
        if (swallowed && !sticks && !Hint.Told("swallowed")) Teach("swallowed", "바늘이 깊이 걸려 손끝이 잘 닿지 않습니다. 이런 물고기를 또 만나면 바늘빼기를 깎을 수 있습니다");
        else if (tired > 0.3f) Teach("revive", "오래 물 밖에 있던 물고기는 물속에서 한동안 받쳐 주어야 기운을 차린다", null);
        walker.Seated = true;
        upright = eye.localPosition;
        snout = Mouth;
        (gazed, slewed, kicks, takenOff) = (0, 0, Random.Range(0.7f, 1.2f), Mouth - Armful().at);
        nape = Eel ? fish.Neck.position - Mouth : Vector3.zero;
        var ahead = Vector3.ProjectOnPlane(bank - transform.position, Vector3.up);
        // The fish lies across the view with its head towards open water; a big one as it lay in the arms, the tail to the right hand.
        // An eel's head is ahead, so that its body comes back on the other side than the arm that holds it. A small fish's too, or the hand at the hook would hide all of it.
        going = Quaternion.Euler(0, Eel ? -14 : InArms ? -96 : OneHand ? 20 : -30, 0) * ahead.normalized;
        // In running water it is held facing upstream, so the current goes through its gills.
        var flow = Vector3.ProjectOnPlane(Brook.Drift(bank), Vector3.up);
        if (flow.magnitude > 0.05f) going = -flow.normalized;
        headed = going;
        changed = InArms && Vector3.Cross(ahead, going).y > 0;
        fits = Vector3.SignedAngle(ahead, going, Vector3.up) is > -35 and < 110;
        var from = Knees();
        facing = Mathf.DeltaAngle(transform.eulerAngles.y, Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg);
        pitching = Mathf.DeltaAngle(walker.Pitch + eyeLifted, Mathf.Atan2(transform.position.y + from.y - bank.y + 0.1f, ahead.magnitude - from.z) * Mathf.Rad2Deg - 6); // eyeLifted: a look down at the landed fish or the rod being laid down is still taken back (Follow), and a big one let go at once was cut off by the lower edge
    }

    /// Where the eye is when kneeling, leaning over the water, from the feet. From a boat the shoulder has to come out over the rail.
    Vector3 Knees()
    {
        float far = Vector3.Distance(bank, new Vector3(transform.position.x, bank.y, transform.position.z));
        if (Rower.Under) return new(0, 0.76f, far - 0.35f);
        return new(0, Mathf.Max(0.45f, bank.y + 0.38f - transform.position.y), Mathf.Clamp(far - 0.36f, 0.2f, 1.3f));
    }

    /// When it leaves the hands, counted from the beginning of kneeling. A big fish is held until it wants to go.
    float Swims => (Near ? Hookless + (StaysHeld ? 3.2f : 2.4f) : Down + (Catches[^1].kind is Old or Species.Taimen ? 8 : Big ? 5 : InArms ? 3.6f : 2.6f)) + reviving;

    /// Down to the water, a rest in the hand, away with a flick, and up again. The old char takes its time.
    void LetGo(float dt)
    {
        bool old = Catches[^1].kind is Old or Species.Taimen, taimen = old && Catches[^1].kind != Old;
        // It lies a moment in the open hand and only plays its tail before it pushes off: on film a trout of a pound glides no more than its own length in the first 0.7 s. A minnow is gone at once.
        float wakes = Big ? 0.9f : Mathf.Lerp(0.12f, 0.75f, Mathf.InverseLerp(0.1f, 0.35f, fish.Length));
        float free = Swims, gone = free + (old ? 5.5f : Big ? 3 : 1.7f + wakes) + (Catches[^1].weak ? 2 : 0);
        letting += Fumbling(dt);
        if (Unhooking < 0.1f) PutStickAway();
        float before = sunk;
        sunk = letting < gone ? Mathf.SmoothStep(0, 1, letting / Down) : 1 - Mathf.SmoothStep(0, 1, (letting - gone) / Up);
        eye.localPosition = Vector3.Lerp(upright, Knees(), sunk);
        float stooped = Near && letting < gone ? Mathf.SmoothStep(0, 1, Lowers) : sunk, stoops = stooped - gazed; // the eyes stay on a small fish until it goes down
        gazed = stooped;
        // Only the change is added, so the mouse stays free throughout.
        if (letting < gone)
        {
            transform.Rotate(0, facing * (sunk - before), 0);
            float Looks(float at) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(free + wakes, gone, at));
            walker.Pitch += pitching * (stoops - 0.35f * (Looks(letting) - Looks(letting - dt))); // the eyes go some way after the fish, or it leaves the view upwards in a second
        }
        else walker.Pitch += pitching * 0.45f * (sunk - before);

        if (letting > Hookless && !unhooked)
        {
            unhooked = true;
            Did?.Invoke(TackleSound.Unhook, fish.transform.position);
            var outOfMouth = lipAt;
            NewRig();
            // The lure, fly or hook leaves the mouth where it was and falls from there on the line: the new rig hung under the tip as it last
            // was, and for a quarter second the line stood out level from the tip towards that old place (lure-release-large).
            Sim.Carry(outOfMouth, tip, waterAt);
            if (old) { Say(taimen ? "두 손으로도 다 받치지 못한다. 아가미가 천천히 열렸다 닫힌다" : "많이 늙은 물고기다. 손바닥 위에서 천천히 숨을 쉰다"); if (Music.Now) Music.Now.Ask(Mood.Dawn); }
        }
        if (letting < free && Across > 0) going = Quaternion.Euler(0, Turned, 0) * headed;
        // As high as its back stays well under water: 5 cm lower, the place where the arms go into the water lay under the edge of the picture.
        var rest = bank + Vector3.down * (0.08f + fish.Length * 0.13f) + going * (fish.Length * (Eel ? 0.3f : 0.42f));
        rest.y = Mathf.Max(rest.y, SeenBed(rest - going * (fish.Length * 0.4f)) + 0.06f + fish.Length * 0.1f); // room for the hand under it
        fish.Rounded = InArms && letting < free ? 1.3f * Mathf.Sin(1.2f * letting) * sunk : 0;
        if (StaysHeld)
        {
            // It lies bent round the hand and slowly straight again; still until its tail works just before it goes.
            float eager = Mathf.InverseLerp(free - 0.8f, free, letting);
            (fish.Current, fish.Rounded) = letting < free ? (going * (-fish.Length * 1.5f * eager), (2 + 2.2f * Mathf.Cos(1.4f * (letting - Hookless - 1.8f))) * Across) : default;
        }
        if (letting < free)
        {
            float t = Mathf.SmoothStep(0, 1, Lowers), close = Mathf.SmoothStep(0, 1, letting / 0.9f);
            var (shown, lie) = Armful(close);
            // The kick turns it over in the hand by some degrees, and the fingers bring it nearly back; the pull turns hand and fish together.
            slewed = Mathf.Lerp(slewed, 30 * kicks * (ToHook(-0.78f, -0.62f) - 0.7f * ToHook(-0.5f, 0)) * (1 - t), 1 - Mathf.Exp(-5 * dt)); // as slowly as Carry turns it
            lie = Quaternion.AngleAxis(16 * Loosened, Shank) * lie * Quaternion.Euler(0, 0, slewed);
            // It goes round with the body, which in a boat turns a quarter: straight across to the rail it ran ahead of the eye and out of the view.
            Vector3 Round(Vector3 from, float turn) => transform.position + Quaternion.Euler(0, facing * turn, 0) * (from - transform.position);
            var at = (Near ? Vector3.Lerp(shown + takenOff * (1 - close), rest, t) : Vector3.Lerp(Round(snout, t), Round(rest, t - 1), t)) + new Vector3(0, Mathf.Sin(letting * 1.7f) * 0.004f * t + (Rower.Under ? 0.42f * Mathf.Sin(Mathf.Pow(t, 1.6f) * Mathf.PI) : 0)); // over the rail, and down only once the arms are past the oarlock
            // The hand that holds it yields to the one at the hook: a little while that works, and after it as the hook comes free.
            float works = Unhooking * (1 - Drawing);
            float Tug(float seed) => (Mathf.PerlinNoise(letting * 2.4f, seed) - 0.5f) * works;
            at += new Vector3(Tug(51), 0.7f * Tug(52), Tug(53)) * 0.03f;
            // Both share the load: the fish comes along with each pull at the hook (Hands.Unhook), the last one longest, and springs back as it lets go. It lay in a parked hand under one that hovered.
            float freed = letting - Hookless, last = Near ? Loosened : Mathf.SmoothStep(0, 1, 1 + freed / 0.2f), pulled = Near ? 0 : Unhooking * (0.6f + 0.4f * Loosing) * Mathf.Abs(Mathf.Sin(2 * Mathf.PI * Mathf.Pow(Loosing, 1.25f)));
            at += Out * (0.035f * pulled + 0.04f * (freed < 0 ? last : Mathf.Exp(-6 * freed) * Mathf.Cos(9 * freed)));
            at += fish.transform.rotation * new Vector3(0.018f * Mathf.Sin(letting * 26), -0.03f, -0.02f) * Kicks;
            // Reviving in still water: moved gently forwards and back so water runs over the gills.
            if (float.IsNaN(Brook.Level(bank))) at += going * (Mathf.Sin(letting * 1.6f) * (reviving > 0 ? 0.035f : 0.01f) * t);
            if (t < 0.12f && Eel) fish.Hang(at + nape, eye.position, dt, Who.nature.wriggle, true);
            else if (!wet && !Eel) fish.Carry(at, Quaternion.Slerp(Near ? lie : lainFrom, Quaternion.LookRotation(going), t), dt, 14 * Kicks * Mathf.Sin(18 * (letting - Hookless + 0.8f))); // turned over with the hand, not in it
            else fish.Rest(at, going, dt);
            if (StaysHeld) Opened = 0.35f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(free - 0.35f, free, letting)); // the hand loosens before it goes
            if (!wet && at.y < bank.y + 0.02f) { wet = true; Ripple(0.9f, 0.4f, 0); }
            speed = 0;
            Cradle = fish.transform.TransformPoint(0, 0, Belly);
            Stem = fish.Stem;
        }
        else if (letting < gone)
        {
            float since = letting - free;
            // How hard it kicks off is how much it has left: a fresh fish flicks spray, a spent one only stirs the water (FishWater.LetGo hears the same).
            float vigour = Catches[^1].weak ? 0.25f : 1 - 0.55f * tired;
            if (!old && since >= wakes && since - dt < wakes) Ripple(1.5f * Mathf.Lerp(0.6f, 1, vigour), 0.6f * vigour, (int)(3 * vigour));
            // One push and it is off; the old one only leans out of the hand and sinks away.
            // Spent, it leans over and wobbles before it finds its way down.
            bool weak = Catches[^1].weak;
            float quick = weak ? 0.35f * Mathf.SmoothStep(0, 1, (since - 0.6f) / 2) : old ? 0.42f * Mathf.SmoothStep(0, 1, (since - 1.2f) / 2.5f) : Big ? 1.5f * Mathf.SmoothStep(0, 1, (since - 0.3f) / 1.4f) : Mathf.Lerp(0.35f, 0.5f, since / wakes) + 0.38f * vigour * Mathf.SmoothStep(0, 1, (since - wakes) / 0.5f);
            speed = Mathf.Lerp(speed, quick, 1 - Mathf.Exp(-12 * dt));
            var way = Vector3.Slerp(going, Quaternion.Euler(0, -led, 0) * transform.forward, (old ? 1 : 0.35f) * Mathf.SmoothStep(0, 1, since / (old ? 3.5f : wakes + 1.1f))); // out, but aslant: straight away from the eye it is a hand wide and gone under the glare
            var at = fish.transform.position + way * (speed * dt);
            float floor = SeenBed(at) + fish.Length * 0.16f, level = bank.y - fish.Length * 0.15f - 0.05f;
            at.y = Mathf.MoveTowards(at.y, Mathf.Min(level, Mathf.Lerp(floor, level, old || weak ? 0.35f : 0.65f)), speed * 0.35f * dt); // a fresh one in the middle of the water: nearer the bed its shadow, which the eye follows, lay hidden under it
            // With each of two pushes it leans over and its flank flashes at the angler: over stones its dark back is lost at once.
            if (since - dt <= 0) shows = Mathf.Sign(Vector3.Dot(eye.position - fish.transform.position, fish.transform.right));
            float flashes = weak || old ? 0 : Mathf.Pow(Mathf.Sin(2 * Mathf.PI * Mathf.InverseLerp(wakes - 0.1f, wakes + 1.7f, since)), 2);
            fish.Leans = weak ? 35 * Mathf.Sin(since * 4) * Mathf.Clamp01(1 - since / 3) : 55 * shows * flashes;
            // The flank turned up catches the sky. Between, it parts from the stones: a dark back over them in the sun, where they are pale, a little lighter under cloud, where they are dark. In the sun the light alone does it for a flank as long as a hand and for a mandarin's gold: at their own paint they were white paper. A small one is seen by that flash alone.
            float sunlit = Weather.Now.Sun * (1 - Mathf.InverseLerp(1.6f, 3, Day.Raise));
            gleam = Mathf.Lerp(Mathf.Lerp(0.15f, -0.25f, sunlit), Mathf.Lerp(0.35f, kg >= 0.4f || Catches[^1].kind == "쏘가리" ? -0.4f : kg < 0.1f ? -0.1f : 0.1f, sunlit), flashes) * Mathf.SmoothStep(0, 1, since / 0.4f);
            fish.Veil(0, 0, 9, gleam); // here: while kneeling, Show returns before it paints the fish, and none of this was ever seen
            if (speed < 0.03f) fish.Rest(at, way, dt); else fish.Swim(at, old || weak || since < wakes ? 0 : 0.35f * vigour * Mathf.Clamp01(1 - (since - wakes) / 0.6f), dt);
            Opened = Mathf.Max(Opened, Mathf.SmoothStep(0, 1, since / (old || Big ? 1.2f : Mathf.Max(0.6f, wakes + 0.1f)))); // the hand stays until the tail has passed
        }
        else if (fish.gameObject.activeSelf && swimsOff != fish)
        {
            // It swims on and fades rather than vanish where it is (Fish.Away, ticked below whatever the angler does next).
            fish.Leave(fish.transform.forward, speed, old || Big ? 4 : 2.5f);
            swimsOff = fish;
            Say(taimen ? "자치는 소리 없이 깊은 곳으로 내려갔다" : old ? "늙은 곤들매기는 천천히 깊은 곳으로 돌아갔다" : "놓아주었다");
        }
        if (letting >= gone + Up) Stand();
    }

    void Stand()
    {
        eye.localPosition = upright;
        walker.Seated = Rower.Under;
        if (swimsOff != fish) fish.gameObject.SetActive(false);
        Hint.Once("notebook", Notebook.Told);
        if (InArms) retake = 1; // kneeling, the rod lay under the arm (PoseRod)
        (letting, sunk, Opened, gleam) = (-1, 0, 0, 0);
        PutStickAway();
        if (!unhooked) { var outOfMouth = lipAt; NewRig(); Sim.Carry(outOfMouth, tip, waterAt); } // from the mouth, as when unhooked kneeling
    }

    /// Where the line goes into the water: it tears off spray as the fish drags it through. A fish running just under the surface pushes up a bulge and a wake.
    void Cut(float dt)
    {
        var rings = life.Get<global::Rings>();
        var l = Sim.Line;
        int i = 1;
        while (i < l.Length && l[i].y > waterAt) i++;
        Cutting = 0;
        if (i < l.Length && l[i - 1].y > waterAt)
        {
            var at = Vector3.Lerp(l[i - 1], l[i], (l[i - 1].y - waterAt) / Mathf.Max(l[i - 1].y - l[i].y, 1e-4f));
            var moved = at - cutWas; moved.y = 0;
            cutWas = at;
            // A jump of the crossing from one point of the line to the next is not a movement.
            if (moved.magnitude < 0.3f) Cutting = moved.magnitude / dt;
            // From a slow run on: the line slicing sideways is what tells a run from the bank, more than the fish's own speed (at 0.6 a 2 kg trout's rush showed nothing).
            if (Cutting > 0.3f && Sim.Tension > Mathf.Lerp(1, 0.3f, Little) && (cutIn -= dt) < 0) // a small one's line pulls a newton at most, and still cuts the water
            {
                cutIn = Random.Range(0.04f, 0.09f);
                rings.Cut(at, moved.normalized, Mathf.Min(Cutting, 4), 1);
            }
        }
        var swim = Leads ? (Sim.FishPosition - ledAt) / dt : Sim.FishVelocity; swim.y = 0; // led, it is drawn along and does not swim
        ledAt = Sim.FishPosition;
        float under = waterAt - Sim.FishPosition.y - raised, fast = swim.magnitude;
        // At the top a trout shakes its head against the hook, and the water flies off it.
        if (under is > -0.05f and < 0.15f && fish.Shaking > 0.45f && (shakeIn -= dt) < 0)
        {
            shakeIn = 0.22f;
            rings.Spray(new Vector3(Sim.FishPosition.x, waterAt, Sim.FishPosition.z), 2, global::Rings.Heft(kg, 0.8f) * 0.6f);
        }
        // What the surface shows of a hooked fish, where the sky's mirror helps instead of hiding it (from the bank a fish 6 m off is seen by these alone):
        // a little larger than life, and larger further off, where rings of their true size are finer than a pixel. Only the existing rings and V, no new draw.
        float farther = Signs ? Mathf.Clamp01((Flat(Sim.FishPosition - eye.position).magnitude - 3) / 7) : 0;
        // A turn near the top stirs it. As filmed (CF79Frposak 142 to 150 s): not many small rings but one at each turn, 2 to 3 m across, for 3 to 4 s;
        // before 2027-01-01 every half second one of 0.5 m and force 0.3, some 3 cm high among the lake's own ripples, and none was seen in the build.
        bool turning = fish.Flash > (Signs ? 0.5f : 0.55f);
        if (Signs)
        {
            if (under is > 0.02f and < 0.6f && turning && !wasTurning && (swirlIn -= dt) < 0)
            {
                swirlIn = 1.2f;
                var over = new Vector3(Sim.FishPosition.x, waterAt, Sim.FishPosition.z);
                rings.Drop(over, Mathf.Lerp(1.5f, 1.0f, under / 0.6f) * (1 + 0.3f * farther), Mathf.Lerp(1, 0.6f, under / 0.6f));
                // Turning hard just under the top it throws water: white is what is found in dull light and by the lantern.
                if (under < 0.15f && fish.Flash > 0.8f && (splashIn -= 1) < 0) { splashIn = 2; Splash(rings, over); }
            }
            else if (swirlIn > 0) swirlIn -= dt;
        }
        else if (under is > 0.02f and < 0.8f && turning && (swirlIn -= dt) < 0)
        {
            swirlIn = Random.Range(0.5f, 1.1f);
            rings.Drop(new Vector3(Sim.FishPosition.x, waterAt, Sim.FishPosition.z), 0.35f + fish.Length, Mathf.Lerp(0.6f, 0.25f, under / 0.7f));
        }
        wasTurning = turning;
        // The float drawn under and bobbing back: one ring each time, a metre across.
        var drawn = Sim.FloatPosition;
        bool dipped = drawn.y < waterAt - 0.03f;
        if (Signs && Way == Tackle.Float && dipped != floatDipped && (floatIn -= dt) < 0)
        {
            floatIn = 0.8f;
            rings.Drop(new Vector3(drawn.x, waterAt, drawn.z), 1.0f * (1 + 0.3f * farther), 0.7f);
        }
        else if (floatIn > 0) floatIn -= dt;
        floatDipped = dipped;
        // Running shallow it pushes up a bulge and a V behind it, as a wild one passing does (Signs).
        if (Signs && under < 0.35f && fast > 0.3f)
        {
            rings.Wake(new Vector3(Sim.FishPosition.x, waterAt, Sim.FishPosition.z), swim / fast, (0.5f + fish.Length) * (1 + 0.5f * farther), 0.025f * Mathf.Clamp01(fast) * (1 - Mathf.Max(0, under) / 0.35f), 1);
            waking = true;
        }
        else if (waking) { rings.Wake(default, Vector3.forward, 1, 0, 1); waking = false; }
        bool top = AtTop > 0.9f;
        if (top && (slapIn -= dt) < 0)
        {
            slapIn = Random.Range(Mathf.Lerp(1, 0.35f, Little), Mathf.Lerp(2, 0.8f, Little)); // a small one skips and splashes all the way in
            fish.Slap();
            var tail = fish.Stem.position; tail.y = waterAt;
            rings.Drop(tail, 0.5f + fish.Length, 1);
            rings.Spray(tail, 3, 1.5f * global::Rings.Heft(kg, 1.2f)); // drops without the blots of foam a leap leaves
            for (int k = 0; k < 3; k++) rings.Cut(tail, -fish.transform.forward, 1, 1.4f);
        }
        if (under is > -0.08f and < 0.25f && fast > (top ? 0.12f : 0.6f) && (wakeIn -= dt) < 0)
        {
            // Nearer the surface, the more it breaks it.
            float near = Mathf.Clamp01(1 - under / 0.25f);
            wakeIn = Random.Range(0.05f, 0.1f);
            var back = new Vector3(Sim.FishPosition.x, waterAt, Sim.FishPosition.z);
            rings.Cut(back, swim / fast, Mathf.Min(fast, 4), top ? 0.7f : (1 + 2 * Mathf.Sqrt(kg)) * near);
            if ((bulgeIn -= 1) < 0 && (last == water || last && last == Tarn.Water)) { bulgeIn = top ? 9 : 5; rings.Drop(back, top ? 0.7f : 0.5f + fish.Length, (top ? 1 : 0.35f) * near); } // one after another along its way they make the V behind a led fish; closer together each flattens the next (Rings.Shape)
        }
    }

    static readonly int ShadeId = Shader.PropertyToID("_FishShade"), ShadeWayId = Shader.PropertyToID("_FishShadeWay");
    bool shading;
    /// Its shadow on the bed in sun, drawn by what is seen through the water (LightNet.hlsl FishShade): a soft ellipse a little larger than the fish, along it,
    /// where the sun's ray through its middle meets the bed, bent by the water. Less with depth, murk and cloud; none by night or at the top.
    void Shade()
    {
        var sun = life ? life.Sunward : Vector3.zero;
        float under = waterAt - fish.transform.position.y;
        float strength = ShadeStrength * Mathf.Clamp01(sun.y * 3) * Mathf.Lerp(0.15f, 1, Weather.Now.Sun) * Mathf.Exp(-Mathf.Max(0, under) / 1.5f) * (1 - AtTop) * (InStream ? 1 - Spate.At(Save.Clock()) : 1);
        if (strength <= 0.01f || under < 0.02f) { Unshade(); return; }
        var at = fish.transform.position;
        float bed = GroundAt(at) + 0.02f, drop = Mathf.Max(0, at.y - bed);
        var flat = new Vector2(sun.x, sun.z);
        float sinA = flat.magnitude, sinW = sinA / 1.33f, tanW = sinW / Mathf.Sqrt(Mathf.Max(1e-4f, 1 - sinW * sinW)); // the ray bent as it enters the water
        var lies = new Vector2(at.x, at.z) - (sinA > 1e-4f ? flat / sinA : Vector2.zero) * (drop * tanW);
        var way = new Vector2(fish.transform.forward.x, fish.transform.forward.z);
        way = way.sqrMagnitude > 1e-4f ? way.normalized : Vector2.up;
        Shader.SetGlobalVector(ShadeId, new Vector4(lies.x, lies.y, 0.9f * fish.Length + 0.04f, strength));
        Shader.SetGlobalVector(ShadeWayId, new Vector4(way.x, way.y, 0.35f * fish.Length + 0.03f, 0));
        shading = true;
    }
    /// The white a shallow fish turning hard throws: every third such turn (Cut), and for the checks at once.
    /// `scale` times the width for the checks. The whole 0.5 m for a crucian of 20 cm up to 1.1 m for a trout of 50 cm, as its length.
    void Splash(global::Rings rings, Vector3 over, float scale = 1)
    {
        float wide = Mathf.Lerp(0.5f, 1.1f, Mathf.InverseLerp(0.2f, 0.5f, fish ? fish.Length : 0.2f)) * scale;
        rings.Sheet(over, wide, wide * 0.4f, 6, 10); rings.Drop(over, 1.3f + wide, 0.8f); // as filmed (CF79Frposak 144 s): one churned body round the fish, low torn sheets over it for a third of a second
    }
    public void SplashNow() { if (life) Splash(life.Get<global::Rings>(), new Vector3(Sim.FishPosition.x, waterAt, Sim.FishPosition.z)); }
    public void SplashNow(Vector3 at, float scale = 1) { if (life) Splash(life.Get<global::Rings>(), at, scale); }

    void Unshade()
    {
        if (waking && life) { life.Get<global::Rings>().Wake(default, Vector3.forward, 1, 0, 1); waking = false; }
        if (!shading) return; Shader.SetGlobalVector(ShadeId, Vector4.zero); shading = false;
    }
    /// How dark the shadow is at most (a clear noon, just under the surface).
    public static float ShadeStrength = 0.7f; // with 0.6 and the fish's own size it was found in a crop, not in the whole view (Logs/hands/20)

    float raised, beaten, slapIn, gleam;
    /// 0 to 1: how far the light there is a standing lantern's or the fire's, not the sky's.
    float Lamped(Vector3 at)
    {
        float lux = Lamplight.Lit is { } lamp ? lamp.Lux(at) : 0;
        if (TryGetComponent<Camper>(out var camper) && camper.fire && camper.fire.glow.enabled) lux += camper.fire.glow.intensity / Mathf.Max(0.1f, (camper.fire.glow.transform.position - at).sqrMagnitude);
        return Mathf.Clamp01(lux / 2) * Mathf.InverseLerp(2.2f, 4.5f, Day.Raise);
    }
    /// 0 to 1: a beaten fish near the angler lies on its side at the top, net or no net, as on any film of one. Only drawn there, as Topped.
    public float AtTop => Mathf.Max(Topped, beaten);
    /// For the checks: the flank's glint under water on (the game) or off (a picture of before).
    public static bool Flashes = true;
    /// How bright the flank's glint under water is at its most, over its paint (Fish.Veil's gleam): chosen by the picture (HandsCheck.Flank).
    /// How much darker than its paint a hooked fish's back is drawn under the water; and whether a hooked one is drawn so (off for a picture of before).
    public static float DarkBack = 0.85f;
    public static bool Looked = true;
    /// The signs a hooked fish leaves on the surface as of 2027-01-01 (the float's rings, the V, rings further off drawn larger); false: as before, for the checks.
    public static bool Signs = true;
    public static float FlankGleam = 0.7f; // at 0.5 the turn of a 0.4 kg crucian 6 m off at noon did not read at all; at 0.7 it is a paler speck for a tenth of a second (Logs/hands/17)
    /// What the drawn fish was last veiled with: how hidden, the murk, the bottom, the gleam at the top and the flank's glint.
    public (float hidden, float murk, float bottom, float top, float flank, float rawHidden, float rawTop) Veiled { get; private set; }
    /// 1 for a fish of 100 g and less, 0 from 300 g: how much it is a small one, for how it is drawn.
    float Little => Mathf.Clamp01((0.3f - kg) / 0.2f);
    Fish swimsOff; // let go, swimming off by itself

    /// The line under the water is not drawn: a thread thinner than a pixel is smoothed over frames above it, but below it is seen only through the
    /// water's refraction, which reads the frame unsmoothed, so it fell into a dash that jumped from frame to frame. Line in the water is all but
    /// unseen anyway. Every point past where it goes in is put on the last piece above it, so the count stays (ToMouth and the landing use them).
    void Drown(int n)
    {
        if (!splashed && !Sim.Lure) return; // in the air during the cast
        int under = 1;
        while (under <= n && line.GetPosition(under).y > waterAt - 0.03f) under++;
        if (under > n) return;
        // The last point still at the top (the float, or where the line goes in) keeps its place; it and all below are laid along the second half
        // of the piece before it, evenly: points on top of one another make the line's joins throw a long thin spike, the thread under the float.
        int last = under - 1;
        if (last < 1) return;
        var (a, b) = (line.GetPosition(last - 1), line.GetPosition(last));
        if (b.y > waterAt) b = Vector3.Lerp(b, line.GetPosition(under), (b.y - waterAt) / Mathf.Max(b.y - line.GetPosition(under).y, 1e-4f));
        for (int k = last; k <= n; k++) line.SetPosition(k, Vector3.Lerp(Vector3.Lerp(a, b, 0.5f), b, (k - last + 1f) / (n - last + 1)));
    }

    /// Slack line lying on the water rides the ripples: drawn at the still level, every crest covered a piece of it, and from the bank it fell into
    /// dashes that came and went under the float; drawn a fixed height over it, it would stand clear of the troughs in a wind.
    void Afloat(int n, int reads = 5)
    {
        // Which points lie on the water (the sim keeps them at the still level, give or take the float's sag).
        int first = -1, end = -1;
        for (int k = 1; k <= n; k++)
        {
            float y = line.GetPosition(k).y;
            if (y > waterAt + 0.05f || y < waterAt - 0.05f) { if (first >= 0) break; continue; }
            if (first < 0) first = k;
            end = k;
        }
        if (first < 0 || !last) return;
        // The water's own height under every fourth of them or fewer, and between those in a straight line: on the crest and in the trough alike.
        int step = Mathf.Max(4, (end - first) / reads); // reads + 1 a frame at most
        float Height(Vector3 p)
        {
            floatSearch.startPositionWS = floatSearch.targetPositionWS = p;
            (floatSearch.error, floatSearch.maxIterations) = (0.002f, 8); // finer than the clearance, or it could lie a little under
            return WaterLevel.Read(last, floatSearch, ref floatFound);
        }
        // 1.5 cm over the water read, and straight between two reads.
        const float Clear = 0.015f;
        int a = first;
        float ha = Height(line.GetPosition(a));
        while (a < end)
        {
            int b = Mathf.Min(end, a + step);
            float hb = Height(line.GetPosition(b));
            // A piece already in the air (the fly line's bow down from the tip) stays there: put on the wave it made a step where the bow met the water.
            for (int k = a; k <= b; k++) { var p = line.GetPosition(k); float on = Mathf.Lerp(ha, hb, (k - a) / (float)(b - a)) + Clear; p.y = p.y > waterAt + 0.02f ? Mathf.Max(p.y, on) : on; line.SetPosition(k, p); }
            (a, ha) = (b, hb);
        }
    }
    /// The water's own height at a place, the waves with it (as Afloat reads them); the still level where there is no surface to read.
    float Wave(Vector3 p)
    {
        if (!last) return waterAt;
        floatSearch.startPositionWS = floatSearch.targetPositionWS = p;
        (floatSearch.error, floatSearch.maxIterations) = (0.002f, 8);
        return WaterLevel.Read(last, floatSearch, ref floatFound);
    }
    WaterSearchParameters floatSearch;
    WaterSearchResult floatFound;
    /// In a brook or the pool under the fall the stones one sees lie up to 0.3 m over the ground the sim keeps a fish off: how far to lift it so that it
    /// is drawn over them (as Holding.Floor). Only ever up: a leap stays a leap.
    // The lake's shore too: the sim's bottom lies under the stones that are drawn, and near the angler an 0.4 kg crucian 0.42 m down lay inside a bed at
    // 0.3, in no picture from the bank or from a metre over it (HandsCheck.Flank, 2027-01-01). Drawn on the stones, never in them; the sim keeps its own depth.
    float Raised(Vector3 at)
    {
        float bed = Brook.Bed(new Vector2(at.x, at.z), out float stones) ? stones : ground ? GroundAt(at) : float.NegativeInfinity;
        float clear = Brook.Bed(new Vector2(at.x, at.z), out _) ? 0.08f : 0.16f; // the shore's pebbles stand up to a hand over the ground they lie on: at 8 cm the crucian was in them
        return bed < waterAt - 0.1f ? Mathf.Max(0, Mathf.Min(bed + clear, waterAt - 0.03f) - at.y) : Mathf.Max(0, waterAt - 0.03f - at.y);
    }

    /// Where the line goes into the water during a fight; with Cutting, for the sound of it slicing through.
    public Vector3 CutAt => cutWas;

    /// How fast the line's way into the water moves, m/s; for the checks.
    public float Cutting { get; private set; }
    Vector3 cutWas;
    float cutIn, wakeIn, bulgeIn, shakeIn, swirlIn, floatIn, splashIn, skimIn, offHand;
    bool floatDipped, waking, wasTurning;

    /// Where a fish goes through the surface.
    void Burst(float reach, int drops, float heft)
    {
        var at = Sim.FishPosition;
        at.y = waterAt;
        if (!life) return;
        life.Get<Rings>().Drop(at, reach, 1); // on a brook too: Rings gives it to the running water
        life.Get<Rings>().Spray(at, drops, heft);
    }

    /// The eye goes after the float or lure in flight, as anyone's does: a long cast throws it over the top of the view for most of a second
    /// (Logs/tackle-edit/*-rods-flight). Lifted at most 18 degrees and let down again after the splash; only the change is added, so the mouse
    /// and the stick stay free throughout.
    void Follow(float dt)
    {
        float want = 0;
        bool stoops = ashore && Sim.Fish == FishState.Landed; // to one drawn to the feet: nearly straight down, and quickly
        if (walker && !(Sim.Fish == FishState.Landed && lift > 0)) ownLook = walker.Pitch + eyeLifted;
        if (thrown && !splashed && Sim.Fish == FishState.None && Way != Tackle.Fly && walker)
        {
            var to = eye.InverseTransformPoint(Sim.FloatPosition);
            if (to.z > 1) want = Mathf.Clamp(eyeLifted + Mathf.Atan2(to.y, to.z) * Mathf.Rad2Deg - Lens.fieldOfView * 0.5f * 0.65f, 0, 18 * Settings.HeadMovement); // the settings' head movement: off for one who gets sick of it
        }
        else if (net && (netDown || netted && lift <= 0.2f)) // down to the net as it goes in, as the fish comes over it and as it is lifted; between, and with the player's own look down, no further
        {
            var to = eye.InverseTransformPoint(lastHoop);
            if (Fetching || netted || Flat(Sim.FishPosition - lastHoop).magnitude < 3)
                want = Mathf.Clamp(eyeLifted + Mathf.Atan2(to.y, to.z) * Mathf.Rad2Deg + Lens.fieldOfView * 0.5f * 0.3f, -36 * Settings.HeadMovement, 0);
            want = Mathf.Min(want, eyeLifted);
        }
        else if (Sim.Fish == FishState.Landed && lift < 1 && (stoops || lift > 0.2f)) // and down to the fish that is taken out of the net or the water
        {
            var to = eye.InverseTransformPoint(Stem.position + (stoops ? 0.5f * toFeet : Vector3.zero)); // ahead of one that is drawn in: so the look gets there in time without haste
            want = Mathf.Clamp(eyeLifted + Mathf.Atan2(to.y, to.z) * Mathf.Rad2Deg + Lens.fieldOfView * 0.5f * (stoops ? 0.3f : 0.6f) + (walker ? ownLook - walker.Pitch - eyeLifted : 0), (stoops ? -60 : netted ? -32 : -22) * Settings.HeadMovement, 0); // counted from where they looked as it came: what the mouse adds since is theirs
        }
        else if (laid && layBlend < 0.55f) // and to the hand that lays the rod down
        {
            var to = eye.InverseTransformPoint(layButt);
            want = Mathf.Clamp(eyeLifted + Mathf.Atan2(to.y, to.z) * Mathf.Rad2Deg + Lens.fieldOfView * 0.5f * 0.5f, -35 * Settings.HeadMovement, 0);
        }
        // It gathers way and comes to rest, as a head does, and lags a little behind what flies: at 45 degrees a second from one frame to the next the whole picture jerked with every throw.
        float next = Mathf.SmoothDamp(eyeLifted, want, ref eyeTurns, 0.28f, stoops ? 50 : Mathf.Abs(want) > Mathf.Abs(eyeLifted) ? netDown || netted ? 28 : 33 : 16, dt);
        if (walker)
        {
            float was = walker.Pitch;
            walker.Pitch -= next - eyeLifted;
            next = eyeLifted + was - walker.Pitch; // stopped at the neck's limit: only what was given is taken back
        }
        eyeLifted = next;
    }

    bool watching;
    float led, ledTurns; // degrees the eye has turned after the fish that swims off, and how fast

    /// The eye goes along sideways with a fish let go, by at most 15 degrees, and comes back as the angler gets up. A look, a step or a button ends it; the release lasts as long either way.
    void Watch(float dt)
    {
        if (!Kneeling && led == 0) return;
        bool looks = Settings.Look().sqrMagnitude > 0.0025f, goes = Kneeling && letting >= Swims;
        if (goes && (looks || Hold || Reel || Controls.Axis(Key.W, Key.S) != 0 || Controls.Axis(Key.D, Key.A) != 0)) watching = false;
        if (looks) led = ledTurns = 0; // where they look now is theirs, nothing is turned back
        float most = goes && watching && sunk >= 1 ? 15 * Settings.HeadMovement : 0;
        var to = Quaternion.Euler(0, led, 0) * eye.InverseTransformPoint(fish.transform.position);
        float want = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -most, most), next = Mathf.SmoothDamp(led, want, ref ledTurns, 0.35f, 16, dt);
        if (want == 0 && Mathf.Abs(next) < 0.02f) next = 0;
        transform.Rotate(0, next - led, 0);
        led = next;
    }
    /// A pixel's width a metre off, for widths that must stay a pixel or so on screen. Outside play with no picture set, the camera's height is
    /// the batch window's, a few hundred: tools that stepped the angler so and then drew at 1440 got a line six times too wide, a white stick by
    /// night (NightCheck.Cast, then Shot). Then the 1440 the game is judged at.
    public static float Pixel(Camera c) => 2 * Mathf.Tan(c.fieldOfView * 0.5f * Mathf.Deg2Rad) / (c.targetTexture || Application.isPlaying ? Mathf.Max(1, c.pixelHeight) : 1440);

    LineRenderer inner;
    Vector3[] ringPath = new Vector3[0];
    AnimationCurve innerWidths = new();

    /// The line inside the rod, from the spool (the fly rod: its first ring, where the loose line comes in) through every ring to where the line
    /// outside begins: as wide in pixels as the line outside, a little slack between the rings with nothing on it and straight under a pull.
    /// It is what draws the bend for the eye (the blank before dark water is a hair): drawn for the first third only, the line seemed to hang in the air.
    void OnTheRod(float pixel, float dt)
    {
        Bail(dt);
        bool fly = Way == Tackle.Fly;
        // The fly rod in its place on the rest or on the back, the hand not on it yet: its line is not drawn. From the hand and the eye's space it
        // hung in the air as a yellow thread before there was a rod in the hand (hands, Logs/hands/164: 53, 54, 74).
        bool away = fly && Exchanging && Settled > 0.1f;
        if (line.enabled == away) line.enabled = !away;
        if (loose && loose.enabled == away) loose.enabled = !away;
        if (away) { inner.enabled = false; return; }
        bool shown = Made && line.gameObject.activeInHierarchy && !Sim.LineBroken && !(Sim.Lure && Bare) && (!fly || loose && loose.gameObject.activeInHierarchy);
        inner.enabled = shown;
        if (!shown) return;
        var look = fly ? FlyLineLook : lineSkin;
        if (inner.sharedMaterial != look) inner.sharedMaterial = look;
        if (fly && line.sharedMaterial != look) line.sharedMaterial = loose.sharedMaterial = look; // the line outside and the loose line the same, in one frame
        // The loose line to the hand and reel as wide as the rest where it is furthest, at the first ring: at its 1.3 mm it was some two pixels
        // there and fell into dashes as the line outside did.
        // Reckoned at the forefinger, the middle of this short line: at the first ring, twice as far as the reel, it came out as thick as a pencil beside the reel.
        if (fly) loose.widthMultiplier = Mathf.Max(0.0015f, Vector3.Distance(eye.position, Forefinger()) * FlyWide(pixel)); // half again for the soft edges (AnglerTackle, the edge)
        const int Between = 3; // points in each stretch between two rings, for the slack
        int rings = Made.guides.Length + 2, most = (rings - 1) * Between + 1;
        if (threadPath.Length != rings) (threadPath, ringPath, widthKeys, innerWidths) = (new Vector3[rings], new Vector3[most], new Keyframe[0], new AnimationCurve());
        Made.Thread(threadPath);
        threadPath[rings - 1] = Made.guides[^1].position; // the drawn tip ring, where the line outside begins: taken from the line, it was the frame before's and 4 to 16 cm off while the rod was taken up
        if (!fly && bailShown > 0.5f)
        {
            // The bail open, the line comes off the spool's lip in loose coils, round and round as it runs out, and straight to the first ring.
            var spool = Made.spool.position;
            var radial = Vector3.ProjectOnPlane(threadPath[0] - spool, rod.forward);
            coil += dt * (Flying || thrown && !splashed ? 40 : Sim.Spooling ? 12 : 0);
            threadPath[0] = threadPath[1] = spool + Vector3.Project(threadPath[0] - spool, rod.forward) + rod.forward * 0.009f + Quaternion.AngleAxis(coil * Mathf.Rad2Deg, rod.forward) * radial * 1.05f;
            // Drawn back for the cast, the forefinger holds it: from the spool up to the crooked finger's tip at the grip, and on to the first ring.
            // Let go at the throw (Hands straightens the finger on the same frame, load back to 0).
            if (Loading && Fingertip() is { } tip) threadPath[1] = tip;
        }
        int first = fly ? 2 : 0, n = 0;
        float pull = Flying ? cast.Tension : Sim.Tension, slack = 1 - Mathf.Clamp01(pull / 0.6f);
        for (int s = first; s < rings - 1; s++)
        {
            var (a, b) = (threadPath[s], threadPath[s + 1]);
            // From ring to ring only, and not the fly line: drawn sagging, it hung beside the blank in a zigzag (Logs/tackle-edit/03-rods-brookfly).
            // Not on the rod laid in its rest, wound tight: there the sag went down into the blank, which lay over the rings, and the line came out
            // of it between them as a dashed white line (walk/484 h8-laid).
            float sag = s >= 2 && !fly ? slack * (1 - Mathf.SmoothStep(0, 1, layBlend)) * Mathf.Min(0.015f, 0.03f * Vector3.Distance(a, b)) : 0;
            for (int j = 0; j < Between; j++) { float t = j / (float)Between; ringPath[n++] = Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4 * t * (1 - t)); }
        }
        ringPath[n++] = threadPath[rings - 1];
        LayInner(n, pixel, fly ? 3 : 1.25f, fly ? 0.0015f : 0.00025f); // the fly line at two pixels along the blank: at one and a half it fell into dashes
    }

    /// The line inside the rod drawn through its `n` points, `px` pixels wide at the least (as the line outside, Widen), never under `least` metres.
    void LayInner(int n, float pixel, float px, float least)
    {
        inner.positionCount = n;
        inner.SetPositions(ringPath);
        if (widthKeys.Length != n) widthKeys = new Keyframe[n];
        // The curve runs over the line's length: a key at each point's share of it, flat, so no stretch between rings falls under a pixel.
        float all = 0;
        for (int i = 1; i < n; i++) all += Vector3.Distance(ringPath[i - 1], ringPath[i]);
        float along = 0;
        for (int i = 0; i < n; i++)
        {
            if (i > 0) along += Vector3.Distance(ringPath[i - 1], ringPath[i]);
            widthKeys[i] = new Keyframe(Mathf.Min(1, all > 1e-5f ? along / all : i / (n - 1f)) + i * 1e-5f, Mathf.Max(least, Vector3.Distance(eye.position, ringPath[i]) * pixel * px), 0, 0);
        }
        innerWidths.keys = widthKeys;
        inner.widthCurve = innerWidths;
    }
    Vector3[] threadPath = new Vector3[0];
    Keyframe[] widthKeys = new Keyframe[0];
    float coil;

    /// The spinning reel's bail: opened for the cast, as the finger takes the line, open while the rig flies and a spoon sinks, snapped shut
    /// with its click at the first turn of the handle.
    void Bail(float dt)
    {
        if (!Made || !Made.bail || Way == Tackle.Fly) { bailShown = 0; return; }
        if (bailOf != Made) (bailOf, bailRest) = (Made, Made.bail.localRotation);
        bool open = Sim.Fish == FishState.None && !Sim.LineBroken && (load > 0 || throwIn > 0 || thrown && !splashed || Sim.Spooling);
        if (!open && bailWas) Did?.Invoke(TackleSound.Bail, Made.bail.position);
        bailWas = open;
        bailShown = Mathf.MoveTowards(bailShown, open ? 1 : 0, dt / (open ? 0.15f : 0.05f)); // opened by the finger, shut by the spring
        // Over the spool's front to the other side, where it stops standing clear beside the spool: shut, the wire leans 50 degrees to the crank's
        // side of straight ahead of its pivots; open, some 65 to the other (make_rods.py). At -150 it swung back into the rotor.
        Made.bail.localRotation = bailRest * Quaternion.Euler(0, 115 * Mathf.SmoothStep(0, 1, bailShown), 0);
    }
    RodModel bailOf;
    Quaternion bailRest;
    bool bailWas;
    float bailShown;

    float holding; // 0 to 1, how much the hooked fish holds and nods rather than runs
    /// -1 to 1: the holding fish's head against the line just now, nothing while it runs. The one curve the rod's tip, the pad and the creak follow.
    public float Nod { get; private set; }
    /// Metres a second of line the fish takes off the reel, the drag giving.
    public float Giving => Sim != null && Sim.Fish == FishState.Hooked ? running : 0;
    float landing; // seconds the float is still coming up from its landing
    Vector3 lieWay = Vector3.right; // the way a lifted float lies over, across the view
    float ownLook; // the pitch without what Follow adds, as the fish was landed
    float eyeLifted, eyeTurns; // degrees the eye is lifted after the flying float, and how fast

    /// A float or a lure landing: a spurt of drops and a ring, a little larger than a 15 g rig makes, so that the spot is found 30 m off.
    void Plop(Vector3 at)
    {
        if (!life || GroundAt(at) > waterAt - 0.05f) return;
        at.y = waterAt;
        // Far off the white of it is drawn larger, as the float is, or at 25 m the spurt was two pixels.
        float heft = (Way == Tackle.Lure && Wooden ? 0.45f : Sim.Ledger ? 0.75f : 0.6f) * Mathf.Clamp(Vector3.Distance(eye.position, at) / 10, 1, 2.2f);
        life.Get<Rings>().Drop(at, 1.2f, heft * 0.8f);
        life.Get<Rings>().Spray(at, 5, heft);
    }

    void Ripple(float reach, float force, int drops)
    {
        Wildlife.Say(force < 1 ? WildSound.FishRise : WildSound.Splash, bank, force * 0.7f);
        if (!life || last != water && (!last || last != Tarn.Water)) return; // rings are drawn on the lake and the tarn only
        life.Get<Rings>().Drop(bank, reach, force);
        if (drops > 0) life.Get<Rings>().Spray(bank, drops);
    }
}
