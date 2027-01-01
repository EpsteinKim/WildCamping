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
        public Vector3 at; public float yaw; public bool crewed, rod;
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
    /// The save had the rod in the cradle: laid back there by the one who takes the seat (Rower).
    [NonSerialized] public bool RodLies;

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
        FoamLane.Keep(transform);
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
        foreach (var w in wraps) w.SetActive(Gear.Level(Gear.Thing.Oar) > 0);
        Dress();
    }

    // ---- what is made for it at the fire

    /// In the boat's own space: where the rod lies in its fork over the starboard bow, its butt down on the boards, and the crotch of the pole over the other bow that the lantern hangs in.
    static readonly Vector3 Lies = new(0.335f, 0.49f, 1.5f), Top = new(-0.52f, 1.12f, 1.72f);
    public static readonly Vector3 CradleSize = new(1, 0.52f, 1), PoleSize = new(1.15f, 1.65f, 1.15f); // of the forked twig that both are
    Transform cradle, pole, shade;
    readonly List<(Material own, Color bare)> planks = new();
    bool Long => Gear.Level(Gear.Thing.Oar) > 1;
    float Reach => Long ? 1.08f : 1;
    /// Null while there is none.
    public Transform Cradle => cradle && cradle.gameObject.activeSelf ? cradle : null;
    public Transform Pole => pole && pole.gameObject.activeSelf ? pole : null;
    /// How the lantern hangs there, upright however the boat rolls: `high` is its handle's height over its foot.
    public Pose? Hook(float high) => pole && pole.gameObject.activeSelf ? new Pose(pole.position + Vector3.down * (high - 0.012f), Quaternion.LookRotation(Vector3.Cross(Vector3.ProjectOnPlane(pole.forward, Vector3.up).normalized, Vector3.up))) : null;

    void Dress()
    {
        bool tarred = Gear.Level(Gear.Thing.Hull) > 0;
        if (tarred && planks.Count == 0)
        {
            var own = new Dictionary<Material, Material>();
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
                r.sharedMaterials = Array.ConvertAll(r.sharedMaterials, m =>
                {
                    if (!m || m.name is not ("boat_plank" or "boat_wood" or "boat_floor")) return m;
                    if (!own.TryGetValue(m, out var tar)) { own[m] = tar = new Material(m); planks.Add((tar, m.GetColor("_BaseColor"))); }
                    return tar;
                });
        }
        // resin and oil: brown, nearly black in the grain; redder and lighter it was a varnished toy in the sun; tar over it: nearly black
        foreach (var (own, bare) in planks) own.SetColor("_BaseColor", !tarred ? bare : bare * (Gear.Level(Gear.Thing.Hull) > 1 ? new Color(0.15f, 0.137f, 0.127f) : new Color(0.26f, 0.235f, 0.215f)));
        for (int i = 0; i < 2; i++)
        {
            oars[i].localScale = new Vector3(1, 1, Reach);
            if (!Long || oars[i].Find("Leather")) continue;
            // The same leather once more, where the oar lies in its lock.
            var leather = Instantiate(wraps[i], oars[i]).transform;
            leather.name = "Leather";
            var box = leather.GetComponentInChildren<MeshFilter>(true);
            var middle = oars[i].InverseTransformPoint(box.transform.TransformPoint(box.sharedMesh.bounds.center));
            leather.localPosition += Vector3.back * middle.z;
            leather.localScale = Vector3.Scale(leather.localScale, new Vector3(1.12f, 1.12f, 1));
        }
        for (int i = 0; i < 2; i++) if (oars[i].Find("Leather") is { } worn) worn.gameObject.SetActive(Long);
        Stick(ref cradle, Gear.Thing.Cradle, "Rod cradle", Lies, new Vector3(0.24f, 0.05f, 1.44f), new Vector3(0.39f, 0, 0.92f), CradleSize, 0.418f);
        Stick(ref pole, Gear.Thing.Bowlamp, "Lantern pole", Top, new Vector3(-0.2f, -0.03f, 1.22f), new Vector3(-0.84f, 0, -0.54f), PoleSize, 0.415f);
        if (pole && Gear.Shade > 1 && !shade && player.TryGetComponent<Angler>(out var angler))
        {
            // A shallow brass dish on the pole behind the flame, its hollow to the bow.
            var brass = Brass(angler);
            shade = Angler.Small("Brass shade", Dish(0.065f, 0.026f), brass, pole).transform;
            // Its middle at the height of the flame, the way the pole hangs the lantern (Hook); a bent wire holds it to the pole, a rolled rim keeps it stiff.
            var up = transform.up;
            shade.SetPositionAndRotation(pole.position - up * 0.2f - transform.forward * 0.085f, transform.rotation);
            var stem = pole.position - pole.up * (0.2f / Vector3.Dot(pole.up, up));
            Angler.Small("Wire", Tube.Along(new[] { Vector3.zero, new Vector3(0, 0, -0.012f), shade.InverseTransformPoint(stem) }, _ => 0.0022f, 6), brass, shade);
            var rim = new Vector3[33];
            for (int i = 0; i < rim.Length; i++) rim[i] = new Vector3(Mathf.Cos(i * Mathf.PI / 16) * 0.065f, Mathf.Sin(i * Mathf.PI / 16) * 0.065f, 0.026f);
            Angler.Small("Rim", Tube.Along(rim, _ => 0.0018f, 6), brass, shade);
        }
        if (shade) shade.gameObject.SetActive(Gear.Shade > 1);
    }

    public static Material Brass(Angler angler)
    {
        var brass = angler.Stained(new Color(0.5f, 0.34f, 0.15f), 0.5f);
        brass.SetFloat("_Metallic", 1);
        return brass;
    }

    /// Hollow towards +z, `wide` its half width and `deep` its hollow; seen from both sides.
    public static Mesh Dish(float wide, float deep)
    {
        const int rings = 6, round = 28;
        var (at, sides) = (new List<Vector3>(), new List<int>());
        for (int side = 0; side < 2; side++)
            for (int i = 0; i <= rings; i++)
                for (int k = 0; k < round; k++)
                {
                    float r = i / (float)rings, a = k * 2 * Mathf.PI / round;
                    at.Add(new Vector3(Mathf.Cos(a) * r * wide, Mathf.Sin(a) * r * wide, deep * r * r - side * 0.0012f));
                    if (i == rings) continue;
                    int n = (side * (rings + 1) + i) * round, p = n + k, q = n + (k + 1) % round;
                    sides.AddRange(side == 0 ? new[] { p, p + round, q, q, p + round, q + round } : new[] { p, q, p + round, q, q + round, p + round });
                }
        var mesh = new Mesh { name = "Dish", vertices = at.ToArray(), triangles = sides.ToArray() };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    /// The forked stick of the rod rests, its foot on the boards and corded to the rail at `rail`. `through`: the way what lies in the crotch points.
    void Stick(ref Transform stick, Gear.Thing thing, string name, Vector3 crotch, Vector3 foot, Vector3 through, Vector3 size, float rail)
    {
        bool has = Gear.Level(thing) > 0;
        if (has && !stick && player && player.TryGetComponent<Rests>(out var rests))
        {
            stick = new GameObject(name).transform;
            stick.SetParent(transform, false);
            var up = (crotch - foot).normalized;
            stick.SetLocalPositionAndRotation(crotch, Quaternion.LookRotation(Vector3.ProjectOnPlane(through, up), up));
            var wood = Instantiate(rests.fork, stick).transform;
            wood.localScale = Vector3.Scale(wood.localScale, size);
            var cord = Array.Find(GetComponentsInChildren<MeshRenderer>(true), r => Array.Exists(r.sharedMaterials, m => m && m.name.EndsWith("cord")));
            var lash = new GameObject("Cord");
            lash.transform.SetParent(stick, false);
            lash.transform.localPosition = Vector3.down * ((crotch.y - rail) / up.y);
            lash.AddComponent<MeshFilter>().sharedMesh = Lash(0.016f * size.x, 0.05f);
            var drawn = lash.AddComponent<MeshRenderer>();
            (drawn.sharedMaterial, drawn.shadowCastingMode) = (Array.Find(cord.sharedMaterials, m => m && m.name.EndsWith("cord")), UnityEngine.Rendering.ShadowCastingMode.Off);
        }
        if (stick) stick.gameObject.SetActive(has);
    }

    /// Six turns of cord round a stick and the rail beside it, `wide` the stick's half and `beside` as far out as the rail's far edge.
    static Mesh Lash(float wide, float beside)
    {
        const int along = 72, round = 5;
        const float thick = 0.0032f;
        var (at, uv, sides) = (new Vector3[(along + 1) * (round + 1)], new Vector2[(along + 1) * (round + 1)], new List<int>());
        Vector3 On(float t) => new((beside - wide) / 2 + Mathf.Cos(t * 12 * Mathf.PI) * (beside + wide) / 2, (t - 0.5f) * 0.04f + 0.003f * Mathf.Sin(t * 41), Mathf.Sin(t * 12 * Mathf.PI) * (wide + thick));
        for (int i = 0; i <= along; i++)
        {
            float t = (float)i / along;
            var way = (On(t + 0.002f) - On(t - 0.002f)).normalized;
            var turn = Quaternion.LookRotation(way, Vector3.up);
            for (int k = 0; k <= round; k++)
            {
                float a = k * 2 * Mathf.PI / round;
                int n = i * (round + 1) + k;
                (at[n], uv[n]) = (On(t) + turn * new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * thick, new Vector2((float)k / round, t * 40));
                if (i == along || k == round) continue;
                foreach (int c in new[] { 0, 1, round + 1, 1, round + 2, round + 1 }) sides.Add(n + c);
            }
        }
        var mesh = new Mesh { name = "Lashing", vertices = at, uv = uv, uv2 = uv };
        mesh.SetTriangles(sides, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        return mesh;
    }

    void Start()
    {
        Gear.Changed += Bind;
        Bind();
        life = FindAnyObjectByType<Wildlife>();
        Save.Part("boat", () => new Berth { at = Sim.At, yaw = Sim.Yaw, crewed = Crewed, rod = Crewed && player.TryGetComponent<Angler>(out var angler) && angler.LiesInBoat } is { Sound: true } here ? here : Home, b =>
        {
            if (!b.Sound) b = Home; // a file anyone can edit
            (Crewed, RodLies) = (b.crewed, b.crewed && b.rod);
            Lay(new Pose(b.at, Quaternion.Euler(0, b.yaw, 0)));
        }, b =>
        {
            if (!b.Sound) return b;
            var (at, yaw) = (Land.At(b.at, out bool same), b.yaw);
            return same || Sim.Ground(at) < -0.8f ? new Berth { at = at, yaw = yaw, crewed = b.crewed, rod = b.rod } : Home; // it would lie on dry land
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
            float hit = Mathf.Min(1.5f, Sim.Strike(way, deep)); // harder than that it never rocks the boat, however fast it came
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
            float blade = HullSim.Blade * Reach;
            var over = pin + out_ * blade;
            float surface = Stowed < 1 ? WaterAt(5 + i, over) : 0, floor = Sim.Ground(over);
            float high = Mathf.Max(surface + Mathf.Lerp(0.26f, -0.11f, oar.Dip), floor + 0.1f);
            float fall = Mathf.Asin(Mathf.Clamp((pin.y - high) / blade, -0.12f, 0.42f));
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
            Grips[i].SetPositionAndRotation(at - grip * Vector3.forward * Grip * Reach, grip * Quaternion.Euler(0, 0, side * 14 * oar.Feather * (1 - Stowed)));
            blades[i] = at + turn * Vector3.forward * HullSim.Blade * Reach;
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
            if (beat == HullSim.Beat.Catch) { Drop(at, 1, 0.8f * hard); Spray(at, Sim.Speed > 1.5f ? 4 : hard > 0.7f ? 2 : 1, 0.7f); Dipped?.Invoke(at, hard); }
            if (beat == HullSim.Beat.Drive) Worked?.Invoke(oars[i].position, hard);
            if (beat == HullSim.Beat.Return && wet[i] > 0) Worked?.Invoke(oars[i].position, 0.45f * hard);
            if (beat == HullSim.Beat.Lift) { Drop(at, 1.5f, 1.1f * hard); Spray(at, Sim.Speed > 1.5f ? 5 : 1, 0.75f); if (life && Sim.Speed > 1.5f) life.Get<Rings>()?.Lace(at + Vector3.up * 0.05f, Random.Range(0.55f, 0.75f) * hard, 3, Vector3.zero, true); Lifted?.Invoke(at, hard); wet[i] = 1; }
        }
    }

    void Drop(Vector3 at, float reach, float force) { if (life) life.Get<Rings>()?.Drop(at, reach, force); }
    void Spray(Vector3 at, int drops, float heft) { if (life) life.Get<Rings>()?.Spray(at, drops, heft); } // from 4 on it leaves white water: the puddles of the strokes, a trail astern

    float torn; int side = 1;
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

        // White water where the stem cuts and where the stern lets the water go: the faster the more, none at a walking pace. Outside the widest rib, or the hull runs over it and it lies on the floor.
        float fast = Sim.Aground > 0 ? 0 : Mathf.Clamp01((Sim.Speed - 1.8f) / 2.5f);
        if (life && fast > 0 && (torn += dt * Mathf.Lerp(3, 8, fast)) > 1 && life.Get<Rings>() is { } white)
        {
            torn = 0; side = -side;
            Vector3 On(float x, float z) { var p = Sim.At + Quaternion.Euler(0, Sim.Yaw, 0) * new Vector3(x, 0, z); p.y = water.transform.position.y + 0.05f; return p; } // over the crests of its own wake, which swallowed it
            var out_ = Quaternion.Euler(0, Sim.Yaw, 0) * new Vector3(side, 0, 0.5f).normalized;
            white.Cut(On(side * 0.75f, 1.15f), out_, 2.2f * fast, 1.6f);
            float big = 0.5f + 0.5f * fast;
            white.Lace(On(side * 0.8f, 1.1f), Random.Range(0.3f, 0.55f) * big, Random.Range(1.8f, 2.8f), out_ * (Sim.Speed * 0.24f), true); // thrown aside: left behind, it draws the arms of the V
            white.Lace(On(side * Random.Range(0.05f, 0.45f), -2.1f), Random.Range(0.4f, 0.8f) * big, Random.Range(3f, 4.5f), Sim.Velocity * 0.08f, true);
        }

        // Bow wave and wake stand still in the boat's own space, so one picture that comes and goes with the speed is enough.
        float way = Mathf.Abs(Sim.Speed), want = Sim.Aground > 0 ? 0 : 0.18f * Mathf.Clamp01((way - 0.4f) / 3.5f);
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
