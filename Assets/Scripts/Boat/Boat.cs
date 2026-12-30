using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using Random = UnityEngine.Random;

/// The rowing boat in the world: floats on the lake's real surface, lies on the shore, strikes stones, moves its oars and stirs the water.
/// Who sits in it is the Rower's business.
[DefaultExecutionOrder(30)] // before Rower, Angler and Hands, which all sit in it
public class Boat : MonoBehaviour
{
    public Terrain ground;
    public WaterSurface water;
    public Transform player;
    public GameObject[] wraps;        // the leather wound on their handles (Gear)
    public Transform[] oars;          // left, right; they turn in the rowlock at their origin
    public Collider hull;
    public WaterDecal wake;
    /// Where it lies when the journey begins, and where it is found on the island by one who woke there without it.
    public Pose home, isle;

    [Serializable] public struct Berth
    {
        public Vector3 at; public float yaw; public bool crewed;
        public readonly bool Sound => float.IsFinite(at.x + at.y + at.z + yaw) && Mathf.Max(Mathf.Abs(at.x), Mathf.Abs(at.z)) < Landscape.Size / 2;
    }

    Berth Home => new() { at = home.position, yaw = home.rotation.eulerAngles.y };

    public HullSim Sim { get; private set; } = new();
    /// The hands hold on to these: at the grip of each oar, not rolling with the blade.
    public Transform[] Grips { get; private set; }
    /// 0: the oars lie in the rowlocks, 1: inboard along the sides.
    [NonSerialized] public float Stowed = 1;
    /// Somebody sits in it.
    [NonSerialized] public bool Crewed;

    /// Hands pull it free, whatever it is wedged between.
    [NonSerialized] public bool ThroughStones;

    /// For sound: where, and how hard from 0 to 1.
    public event Action<Vector3, float> Dipped, Lifted, Dripped, Knocked, Worked, Struck;

    static readonly int Darkens = Shader.PropertyToID("_DetailAlbedoScale"), Shines = Shader.PropertyToID("_DetailSmoothnessScale");
    const float Grip = 0.555f, Along = 120;
    readonly Vector3[] blades = new Vector3[2], before = new Vector3[2];
    readonly float[] wet = new float[2];
    Material wood;  // both oars'
    float soaked;   // the water on their blades: 1 fresh from the lake, gone after three minutes in the air
    readonly Collider[] near = new Collider[12];
    readonly WaterSearchParameters[] search = new WaterSearchParameters[7];
    readonly WaterSearchResult[] found = new WaterSearchResult[7];
    Wildlife life;
    float struck, bow;

    void Awake()
    {
        Sim.Ground = p => ground.SampleHeight(p) + ground.transform.position.y;
        Sim.Began += On;
        Grips = new[] { new GameObject("Left grip").transform, new GameObject("Right grip").transform };
        foreach (var g in Grips) g.SetParent(transform, false);
        foreach (var o in oars)
            foreach (var r in o.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = wood = wood ? wood : new Material(r.sharedMaterial);
        Sim.Put(home.position, home.rotation.eulerAngles.y);
        Sim.Held = true;
        Show();
    }

    void OnDestroy() => Gear.Changed -= Bind;
    void Bind()
    {
        if (!this) { Gear.Changed -= Bind; return; } // of a world left behind
        foreach (var w in wraps) Strap(w);
    }

    /// The strap on an oar, darker once it has been greased a second time.
    static void Strap(GameObject wrap)
    {
        int level = Gear.Level(Gear.Thing.Oar);
        wrap.SetActive(level > 0);
        if (level < 2) return;
        var dark = new MaterialPropertyBlock();
        dark.SetColor("_BaseColor", new Color(0.5f, 0.42f, 0.36f));
        foreach (var r in wrap.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(dark);
    }

    void Start()
    {
        Gear.Changed += Bind;
        Bind();
        life = FindAnyObjectByType<Wildlife>();
        Save.Part("boat", () => new Berth { at = Sim.At, yaw = Sim.Yaw, crewed = Crewed } is { Sound: true } here ? here : Home, b =>
        {
            if (!b.Sound) b = Home; // a file anyone can edit
            Crewed = b.crewed;
            Lay(new Pose(b.at, Quaternion.Euler(0, b.yaw, 0)));
        }, b =>
        {
            if (!b.Sound) return b;
            var (at, yaw) = (Land.At(b.at, out bool same), b.yaw);
            return same || Sim.Ground(at) < -0.8f ? new Berth { at = at, yaw = yaw, crewed = b.crewed } : Home; // it would lie on dry land
        });
    }

    /// Puts it somewhere at rest.
    public void Lay(Pose at)
    {
        for (int i = 0; i < 5; i++) Sim.Water[i] = water.transform.position.y;
        Sim.Crew = Crewed;
        Sim.Put(at.position, at.rotation.eulerAngles.y);
        Sim.Held = !Crewed;
        Stowed = 1;
        Show();
    }

    void LateUpdate()
    {
        // Far from it nobody sees it move; by itself it goes nowhere.
        if (!Crewed && (player.position - transform.position).sqrMagnitude > Along * Along) { wake.gameObject.SetActive(false); return; }
        Tick(Mathf.Min(Time.deltaTime, 0.1f));
    }

    public void Tick(float dt)
    {
        if (dt <= 0) return;
        var level = Quaternion.Euler(0, Sim.Yaw, 0);
        // Drawn up and left, it lies on the stones; the ripples do not lift it.
        bool lies = Sim.Held && Sim.Aground > 0.03f;
        for (int i = 0; i < 5; i++) Sim.Water[i] = lies ? water.transform.position.y : WaterAt(i, Sim.At + level * new Vector3(HullSim.Points[i].x, 0, HullSim.Points[i].z));
        float a = Wind.Heading * Mathf.Deg2Rad, gust = Wind.Force * (0.5f + Wind.Gust(Sim.At));
        Sim.Wind = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * gust;
        Sim.Crew = Crewed;
        Sim.Tick(dt);
        if (!Sim.Held) Stones();
        Show();
        Stir(dt);
    }

    /// The lake's surface at a place as the game draws it, without our own rings.
    float WaterAt(int which, Vector3 p)
    {
        ref var s = ref search[which];
        Vector3 last = found[which].candidateLocationWS;
        s.startPositionWS = (last - p).sqrMagnitude < 4 ? last : p;
        s.targetPositionWS = p;
        s.error = 0.01f;
        s.maxIterations = 6;
        return WaterLevel.Read(water, s, ref found[which]);
    }

    /// Against the hull, or leaning out over it lower than the rower's head: the eyes went into such a stone and saw through it.
    public bool Strikes(Collider c, Vector3 at, Quaternion turn, out Vector3 way, out float deep) =>
        Physics.ComputePenetration(hull, at, turn, c, c.transform.position, c.transform.rotation, out way, out deep) && deep >= 0.001f
        || Physics.ComputePenetration(hull, at + Vector3.up * 0.7f, turn, c, c.transform.position, c.transform.rotation, out way, out deep) && deep >= 0.001f;

    void Stones()
    {
        struck -= Time.deltaTime;
        if (ThroughStones) return;
        var turn = Sim.Turn;
        var at = Sim.At;
        int n = Physics.OverlapBoxNonAlloc(at + Vector3.up * 0.47f, new Vector3(0.72f, 0.65f, 2), near, turn, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var c = near[i];
            if (c == hull || c is TerrainCollider or CharacterController || c.transform.IsChildOf(transform)) continue;
            if (!Strikes(c, at, turn, out var way, out float deep)) continue;
            way.y = 0;
            // A stone right under the keel: off it to the side.
            if (way.sqrMagnitude < 0.05f) way = Vector3.ProjectOnPlane(at - c.bounds.center, Vector3.up);
            if (way.sqrMagnitude < 1e-4f) way = turn * Vector3.right;
            way.Normalize();
            float hit = Mathf.Min(1.5f, -Vector3.Dot(Sim.Velocity, way)); // harder than that it never knocks, however fast it came
            Sim.Shove(way * Mathf.Min(deep, 0.05f), 0.25f);
            at = Sim.At;
            if (hit < 0.12f || struck > 0) continue;
            struck = 0.5f;
            Sim.Kick(hit * 9 * Mathf.Sign(Vector3.Dot(way, turn * Vector3.left)), -hit * 5);
            Struck?.Invoke(hull.ClosestPoint(c.bounds.center), Mathf.Clamp01(hit / 1.2f));
        }
    }

    void Show()
    {
        transform.SetPositionAndRotation(Sim.At, Sim.Turn);
        for (int i = 0; i < 2; i++)
        {
            int side = i == 0 ? -1 : 1;
            var oar = Sim.Oars[i];
            var pin = transform.TransformPoint(side * HullSim.LockX, 0.42f, HullSim.LockZ);
            var level = Quaternion.Euler(0, Sim.Yaw, 0);
            var out_ = level * new Vector3(side * Mathf.Cos(oar.Sweep), 0, Mathf.Sin(oar.Sweep));
            // The rower feels for the water: the blade is as deep under the surface there as the stroke wants it, however the boat rocks.
            var over = pin + out_ * HullSim.Blade;
            float surface = Stowed < 1 ? WaterAt(5 + i, over) : 0, floor = Sim.Ground(over);
            float high = Mathf.Max(surface + Mathf.Lerp(0.26f, -0.11f, oar.Dip), floor + 0.1f);
            float fall = Mathf.Asin(Mathf.Clamp((pin.y - high) / HullSim.Blade, -0.12f, 0.42f));
            var turn = Quaternion.LookRotation(out_ * Mathf.Cos(fall) + Vector3.down * Mathf.Sin(fall));
            var grip = turn;
            // The blade lies back flat on its way through the air; the wrist takes part of it.
            turn *= Quaternion.Euler(0, 0, side * 78 * oar.Feather);
            var at = pin;
            if (Stowed > 0)
            {
                // Swung aft along the side, lifted over the rail and laid on the thwarts.
                float swing = Mathf.SmoothStep(0, 1, Stowed / 0.6f), lay = Mathf.SmoothStep(0, 1, (Stowed - 0.4f) / 0.6f);
                var aft = transform.rotation * Quaternion.LookRotation(new Vector3(side * 0.02f, 0.02f, -1));
                turn = Quaternion.Slerp(turn, aft * Quaternion.Euler(0, 0, 86), swing);
                grip = Quaternion.Slerp(grip, aft, swing);
                at = Vector3.Lerp(pin, transform.TransformPoint(side * 0.4f, 0.225f, 0.22f), lay) + transform.up * (0.16f * Mathf.Sin(lay * Mathf.PI) + 0.1f * Mathf.Sin(swing * Mathf.PI));
            }
            oars[i].SetPositionAndRotation(at, turn);
            Grips[i].SetPositionAndRotation(at - grip * Vector3.forward * Grip, grip * Quaternion.Euler(0, 0, side * 14 * oar.Feather * (1 - Stowed)));
            blades[i] = at + turn * Vector3.forward * HullSim.Blade;
        }
    }

    // ---- what it does to the water

    void On(HullSim.Beat beat)
    {
        for (int i = 0; i < 2; i++)
        {
            var o = Sim.Oars[i];
            if (o.Command == 0 || Stowed > 0) continue;
            float hard = 0.4f + 0.6f * Mathf.Abs(o.Command);
            var at = new Vector3(blades[i].x, water.transform.position.y, blades[i].z);
            if (beat == HullSim.Beat.Catch) { Drop(at, 1, 0.8f * hard); Spray(at, hard > 0.7f ? 2 : 1); Dipped?.Invoke(at, hard); }
            if (beat == HullSim.Beat.Drive) Worked?.Invoke(oars[i].position, hard);
            if (beat == HullSim.Beat.Return && wet[i] > 0) Worked?.Invoke(oars[i].position, 0.45f * hard);
            if (beat == HullSim.Beat.Lift) { Drop(at, 1.5f, 1.1f * hard); Lifted?.Invoke(at, hard); wet[i] = 1; }
        }
    }

    void Drop(Vector3 at, float reach, float force) { if (life) life.Get<Rings>()?.Drop(at, reach, force); }
    void Spray(Vector3 at, int drops) { if (life) life.Get<Rings>()?.Spray(at, drops); }

    void Stir(float dt)
    {
        float soak = Mathf.Max(0, soaked - dt / 180);
        for (int i = 0; i < 2; i++)
        {
            var going = (blades[i] - before[i]) / Mathf.Max(dt, 1e-4f);
            before[i] = blades[i];
            if (Sim.Oars[i].Dip > 0.1f) soak = 1;
            if (Sim.Oars[i].Dip > 0.1f) { if (Sim.Now != HullSim.Beat.Lift) wet[i] = 0; continue; }
            if (wet[i] <= 0) continue;
            wet[i] -= dt / 2.2f;
            // Water runs off the lower edge of the blade: it pours at first, and within a second only single drops are left. They go on the way the blade went.
            float pour = wet[i] * wet[i] * wet[i], often = Mathf.Lerp(2, 220, pour);
            for (float n = often * dt; n > Random.value; n--)
            {
                var from = blades[i] + oars[i].forward * Random.Range(-0.2f, 0.22f) + Vector3.down * 0.02f;
                if (life) life.Get<Rings>()?.Drip(from, going, 0.5f + 0.3f * pour);
                if (Random.value * often > 4) continue; // of the pouring only some leave a ring
                var at = new Vector3(from.x, water.transform.position.y, from.z);
                Drop(at, 0.3f, 0.25f);
                Dripped?.Invoke(at, 0.4f + 0.6f * wet[i]);
            }
        }

        if (Mathf.Ceil(soak * 40) != Mathf.Ceil(soaked * 40)) { wood.SetFloat(Darkens, soak); wood.SetFloat(Shines, soak); }
        soaked = soak;

        // Bow wave and wake stand still in the boat's own space, so one picture that comes and goes with the speed is enough.
        float way = Mathf.Abs(Sim.Speed), want = Sim.Aground > 0 ? 0 : 0.11f * Mathf.Clamp01((way - 0.25f) / 1.3f);
        bow = Mathf.Lerp(bow, want, 1 - Mathf.Exp(-1.2f * dt));
        bool seen = bow > 0.0015f;
        if (wake.gameObject.activeSelf != seen) wake.gameObject.SetActive(seen);
        if (!seen) return;
        wake.amplitude = bow;
        var astern = Quaternion.Euler(0, Sim.Yaw + (Sim.Speed < 0 ? 180 : 0), 0);
        var middle = Sim.At + astern * new Vector3(0, 0, 2.3f - wake.regionSize.y / 2);
        wake.transform.SetPositionAndRotation(new Vector3(middle.x, water.transform.position.y, middle.z), astern);
    }

    /// Metres from the middle to the rail in a level direction of the boat's own space.
    public static float Rail(Vector3 way) => 1 / new Vector2(way.x / 0.7f, way.z / 1.98f).magnitude * Mathf.Max(0.001f, new Vector2(way.x, way.z).magnitude);

    /// Whether a place on the water lies under the hull.
    public bool Covers(Vector3 p)
    {
        var to = Quaternion.Euler(0, -Sim.Yaw, 0) * new Vector3(p.x - Sim.At.x, 0, p.z - Sim.At.z);
        return to.magnitude < Rail(to.sqrMagnitude < 1e-4f ? Vector3.forward : to) + 0.12f;
    }

    const float RailTop = 0.4f, Keel = -0.3f;

    /// A point of a line that would lie in the wood or the well of the boat: over the rail if it is above the water, under the keel if not.
    public Vector3 Round(Vector3 p)
    {
        float y = p.y - Sim.At.y;
        if (y is > RailTop or < Keel || !Covers(p)) return p;
        p.y = Sim.At.y + (y > -0.04f ? RailTop : Keel);
        return p;
    }

    /// A foot on the boards, the oars laid on the thwarts.
    public void Bump(float hard) => Knocked?.Invoke(transform.position, hard);
}
