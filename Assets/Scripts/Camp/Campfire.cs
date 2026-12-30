using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Shows a FireSim: flame, sparks, smoke, light, charring logs and the glowing bed under them.
public class Campfire : MonoBehaviour
{
    public GameObject[] logShapes;
    public Renderer flame;
    public Renderer[] bed, kindling;
    public GameObject rakedShape;
    public ParticleSystem sparks, smoke;
    public Light glow;
    /// Thrown on the near side of a fish held in the fire (Camper), from the flames and the coals round it.
    public Light cook;
    public Texture3D grain;
    public Texture2D charred;
    public Texture2D crisp; // fried fish skin, from a photograph (Tools/make_crisp_skin.py), for Heat.hlsl

    /// For sound. Crackle gives 0..1 every time the level moves.
    public event Action Ignited, LogLanded, WentOut;
    public event Action<float> Crackle;
    /// Drops boiling off the wood and stones, 0 to 1.
    public float Hiss { get; private set; }

    public readonly FireSim Sim = new();
    /// Height of the stacked wood above the fire's base.
    public float Top { get; private set; } = 0.2f;
    /// Where heat is measured from.
    public Vector3 Coals => transform.position + Vector3.up * 0.1f;

    const int Laid = 4;
    const float Candela = 750;
    static readonly int WoodId = Shader.PropertyToID("_Wood"), BurnId = Shader.PropertyToID("_Burn"), FireId = Shader.PropertyToID("_Fire"), BoxId = Shader.PropertyToID("_Box"), WindId = Shader.PropertyToID("_Wind"),
        TimeId = Shader.PropertyToID("_FireTime"), GrainId = Shader.PropertyToID("_Grain"), CharId = Shader.PropertyToID("_Char"), SunId = Shader.PropertyToID("_SunLight"), WayId = Shader.PropertyToID("_SunWay"), HearthId = Shader.PropertyToID("_Hearth"), HearthTintId = Shader.PropertyToID("_HearthTint"), SmallId = Shader.PropertyToID("_Small");

    class Wood
    {
        public FireSim.Log log;
        public Transform body;
        public Renderer[] looks;
        public int place;
        public float seed, air; // air: seconds until it lands
        public Vector3 from;
        public Quaternion turned;
        // As it lies in the stack: how far it reaches below and above its middle, its upper edge there, how steeply it leans.
        public float low, high, crown, slope;
        public readonly float[] under = new float[8], over = new float[8]; // the same in eighths of its length: split wood is nowhere as thick as at its thickest
        public float flat = 1; // how much of its length is seen from above while it leans
        public Vector3 at, along;
        public Quaternion turn;
    }

    readonly List<Wood> woods = new();
    MaterialPropertyBlock block;
    Material burning;
    readonly Dictionary<Renderer, Vector4> painted = new();
    Light sun;
    readonly Cubemap[] spreads = new Cubemap[13]; // by `spill`: 0 by night to 1 under a light sky
    float spill;
    Vector3 twig, touched, middle; // where the match touched it, and the flames' place when the fire is grown
    Vector2 puff, lasts;
    int placed;
    float clock, crackle, cover, glance;
    double since = double.NaN; // the hour of the save just taken up

    const float SecondsPerHour = Day.Minutes * 60 / 24;

    [Serializable] struct Kept { public FireSim.State fire; public double hours; }

    void Start()
    {
        Begin();
        Save.Part("fire", () => new Kept { fire = Sim.Keep(), hours = Save.Clock() }, k =>
        {
            Sim.Restore(k.fire);
            foreach (var w in woods) Discard(w.body.gameObject);
            woods.Clear();
            painted.Clear();
            placed = 0;
            foreach (var log in Sim.Logs) Show(log, null);
            since = k.hours;
        });
    }

    /// Burns down for the hours that went by since the save. The clock may be restored after the fire, so this waits for the first frame.
    void CatchUp()
    {
        double gone = Math.Min((Save.Clock() - since) * SecondsPerHour, 3600); // after an hour nothing is left
        since = double.NaN;
        for (; gone > 0 && (Sim.Lit || Sim.SlabHeat > 20); gone -= 10) Sim.Tick((float)Math.Min(gone, 10));
    }

    public void Begin()
    {
        block = new MaterialPropertyBlock();
        sun = RenderSettings.sun;
        if (!sun) foreach (var l in FindObjectsByType<Light>()) if (l.type == LightType.Directional && (!sun || l.intensity > sun.intensity)) sun = l;
        twig = kindling[0].transform.localScale;
        if (middle == Vector3.zero) (middle, puff, lasts) = (flame.transform.localPosition, new Vector2(smoke.main.startSize.constantMin, smoke.main.startSize.constantMax), new Vector2(smoke.main.startLifetime.constantMin, smoke.main.startLifetime.constantMax));
        // A wide light: the logs right under it would burn out white under a small one (older scenes have 0.12).
        if (glow && glow.TryGetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>(out var wide)) (wide.shapeRadius, wide.volumetricDimmer) = (Mathf.Max(wide.shapeRadius, 0.25f), 0.15f); // the haze it lit was a ball of light beside and above the flames, as if a second lamp hung there; the air round a real fire is black
        // Little of it straight down, or logs, ash and the ring of stones burn out white, and little straight up at the pot's pole; all of it to the sides, for the tent, faces and trees.
        if (glow) glow.transform.rotation = Quaternion.identity;
        Points(sparks);
        Shader.SetGlobalTexture(GrainId, grain);
        Shader.SetGlobalTexture(CharId, charred);
        if (crisp) Shader.SetGlobalTexture("_Crisp", crisp);
        for (int i = 0; i < Laid; i++) Lay(null);
        Tick(0);
    }

    void Update()
    {
        if (!double.IsNaN(since)) CatchUp();
        Tick(Mathf.Min(Time.deltaTime, 0.1f));
    }

    Transform eye;
    float open;

    /// The share of the fire's light on things that is shown to an eye away from it. There Day opens the eye for the dark, and the camp burnt white round flames darker than its ground;
    /// a real eye with a fire in view closes to it and still sees the dark elsewhere, which one exposure for the whole picture cannot do. 1 within 3 m or by a lantern, a twentieth from 12 m.
    float Dazzle(float dt)
    {
        if (!eye && Camera.main) eye = Camera.main.transform;
        float wanted = eye ? Mathf.InverseLerp(Mathf.Log(3), Mathf.Log(12), Mathf.Log(Mathf.Max(1, (eye.position - transform.position).magnitude))) : 0;
        if (eye && Lamplight.Lit is { } lamp && (lamp.flame.transform.position - eye.position).sqrMagnitude < 9) wanted = 0;
        open = Application.isPlaying ? Mathf.MoveTowards(open, wanted, dt / 1.5f) : wanted; // as fast as Day opens it
        return Mathf.Pow(0.05f, open);
    }

    /// Of its light so much goes out level by night, and all of it only to the ground from two metres off. With all of it a grey card as dark as bark, 1.25 m off at the light's height, was drawn as pale wood, and the wall of logs, the boulder and the seat burnt with it.
    /// The ground keeps its light: with less of that too the eye opened (Day) and burnt the ring and the ash instead.
    const float Most = 0.3f;
    Vector4 goes = new(0.19f, 0.45f, 1, Most); // the slopes (sines) down and up from which its share falls, times as much straight down, the most that goes out level
    static readonly int ShareId = Shader.PropertyToID("_HearthShare");

    /// Lux at `at` as hands, props and pages were fitted to it: all of it every way, but for what the cut takes. Smoke, steam and what the flames lick take the flames themselves (_Hearth), and so does the eye that looks into them (Day).
    public float Lux(Vector3 at)
    {
        if (!glow.enabled) return 0;
        var to = at - glow.transform.position;
        return glow.intensity / Mathf.Max(0.1f, to.sqrMagnitude) * FireLight.Left(to.normalized.y, goes);
    }

    /// Candela the fire gives just now, flicker and all.
    public float Lit { get; private set; }

    /// `at`: where in the world a match touches it. There the first small flame stands, and from there it grows over the wood.
    public bool Light(Vector3? at = null)
    {
        if (!Sim.Light()) return false;
        touched = at is { } p ? transform.InverseTransformPoint(p) : Vector3.up * 0.1f;
        touched += Vector3.ProjectOnPlane(touched, Vector3.up).normalized * 0.05f; // at the ends of the twigs, before those of the logs, or the logs hide it
        Ignited?.Invoke();
        return true;
    }

    /// Whether a log lies between an eye and a place in the hearth.
    public bool Hides(Vector3 eye, Vector3 at)
    {
        var sight = at - eye;
        foreach (var w in woods)
            for (int k = -3; k <= 3; k++)
            {
                var p = w.body.position + w.body.forward * (0.065f * k);
                if ((p - eye - sight * Mathf.Clamp01(Vector3.Dot(p - eye, sight) / sight.sqrMagnitude)).sqrMagnitude < 0.085f * 0.085f) return true;
            }
        return false;
    }

    /// Takes over a log from the hand; it swings over and settles on the stack. False when the fire is full.
    public bool Feed(Transform held) => Lay(held);

    bool Lay(Transform held)
    {
        if (!Sim.Add()) return false;
        Show(Sim.Logs[^1], held);
        return true;
    }

    void Show(FireSim.Log log, Transform held)
    {
        var body = held ? held : Instantiate(logShapes[placed % logShapes.Length]).transform;
        body.SetParent(transform, true);
        // In the fire only looks count: the fire has its own collider.
        foreach (var c in body.GetComponentsInChildren<Collider>()) c.enabled = false;
        var wood = new Wood { log = log, body = body, looks = body.GetComponentsInChildren<Renderer>(), seed = placed * 1.37f % 5 + 0.3f, air = held ? 0.55f : 0, from = body.localPosition, turned = body.localRotation };
        Measure(wood);
        woods.Add(wood);
        placed++;
        Find(wood);
        if (held) return;
        Stack();
        (wood.body.localPosition, wood.body.localRotation) = (wood.at + pushed, wood.turn);
    }

    const float Bed = 0.03f; // the ashes the lowest logs lie in

    static float Left(Wood w) => Mathf.Lerp(1, 0.4f, w.log.Burnt);
    static float Roll(Wood w) => 40 + 50 * Mathf.Sin(w.seed * 11);

    /// How far a split log reaches below and above its middle, lying as it will in the fire.
    static void Measure(Wood w)
    {
        var turn = Quaternion.Euler(0, 0, Roll(w));
        (w.low, w.high) = (float.MaxValue, float.MinValue);
        var shape = w.body.GetComponentsInChildren<MeshFilter>()[^1];
        System.Array.Fill(w.under, float.MaxValue);
        System.Array.Fill(w.over, float.MinValue);
        var points = System.Array.ConvertAll(shape.sharedMesh.vertices, v => turn * w.body.InverseTransformPoint(shape.transform.TransformPoint(v)));
        var corners = shape.sharedMesh.triangles;
        // Along the edges, for the coarse mesh has hardly a point between its ends.
        for (int i = 0; i < corners.Length; i++)
            for (int step = 0; step < 6; step++)
            {
                var p = Vector3.Lerp(points[corners[i]], points[corners[i % 3 == 2 ? i - 2 : i + 1]], step / 6f);
                int k = Eighth(p.z);
                (w.low, w.high) = (Mathf.Min(w.low, p.y), Mathf.Max(w.high, p.y));
                (w.under[k], w.over[k]) = (Mathf.Min(w.under[k], p.y), Mathf.Max(w.over[k], p.y));
            }
    }

    static int Eighth(float z) => Mathf.Clamp((int)((z / 0.4f + 0.5f) * 8), 0, 7);
    /// Which eighth of a log lies `along` metres from its middle, seen from above.
    static int Eighth(Wood w, float along) => Eighth((w.place % 2 == 0 ? -along : along) / w.flat / Mathf.Lerp(1, 0.7f, w.log.Burnt));

    /// The free place where a log comes to lie lowest. Counted on and on, new ones went on top after the first had burnt away: a tower of 90 cm by the end of an evening.
    void Find(Wood w)
    {
        float least = float.MaxValue;
        int best = 0;
        for (w.place = 0; w.place < FireSim.Most; w.place++)
        {
            if (woods.Exists(o => o != w && o.place == w.place)) continue;
            Lie(woods.Count - 1);
            if (High(w) < least - 0.01f) (least, best) = (High(w), w.place);
        }
        w.place = best;
    }

    /// As high as a leaning log comes under a pot, 24 cm wide.
    static float High(Wood w) => w.crown + Mathf.Abs(w.slope) * 0.12f;

    /// Logs lie crosswise in pairs; from the second pair on one goes straight over and the other slantwise across it, so that it leans.
    void Stack()
    {
        for (int i = 0; i < woods.Count; i++) Lie(i);
        float reach = Free;
        if (cleared > 0) foreach (var w in woods) reach = Mathf.Max(reach, Vector3.Dot(w.at, cookSide) + Half(w) * Mathf.Abs(Vector3.Dot(w.along, cookSide)) + Wide(w) * 0.5f);
        var full = cookSide * Mathf.Max(Free - reach, -0.25f);
        // No end into the stones of the ring: a leaning log's foot stands far out already, and pushed back it went 10 cm into them.
        for (int turn = 0; cleared > 0 && turn < 8; turn++)
            foreach (var w in woods)
                for (int end = -1; end <= 1; end += 2)
                {
                    var tip = Vector3.ProjectOnPlane(w.at + w.along * (end * (Half(w) + 0.02f)), Vector3.up) + full;
                    full -= tip.normalized * Mathf.Max(0, tip.magnitude - Ring);
                }
        pushed = full * Mathf.SmoothStep(0, 1, cleared);
    }

    // While something roasts the wood lies on the far side, across the cook's view, as one pushes it there to roast over the coals (Rake).
    Vector3 cookSide; // the way to the cook from the middle
    float cleared; // 0 to 1
    Vector3 pushed, shift; // how far the stack is to go, and how far the flames went with it
    const float Ring = 0.4f; // where the middle of a log's end may come at most; the stones begin at 0.42 to 0.47 (CampBuilder)
    const float Free = 0.05f; // from the middle, no wood lies further to the cook's side
    static readonly float[] Across = { 0, 0, 32, -32, 0, 12 }; // degrees by which the logs of each place cross there: enough to bear each other, too little to reach over the coals

    void Lie(int index)
    {
        var w = woods[index];
        int level = w.place / 2;
        float side = w.place % 2 == 0 ? -1 : 1, slant = level > 0 && side > 0 ? (level % 2 == 0 ? -38 : 38) : 0;
        float yaw = level % 2 * 90 + 25 + Mathf.Sin((w.place / 2 * 2 + 1) * 7) * 8;
        if (cleared > 0)
        {
            float share = Mathf.SmoothStep(0, 1, cleared);
            yaw += (Mathf.Repeat(Mathf.Atan2(cookSide.x, cookSide.z) * Mathf.Rad2Deg - yaw, 180) - 90) * share; // the short way round to lying across the cook's view
            slant = Mathf.Lerp(slant, Across[Mathf.Min(w.place, Across.Length - 1)], share);
        }
        var pair = Quaternion.Euler(0, yaw, 0);
        var at = pair * new Vector3(side * ((level == 0 ? 0.095f : side < 0 ? 0.06f : 0.035f) + 0.015f * Mathf.Sin(w.seed * 3)), 0, 0.02f * Mathf.Sin(w.seed * 5));
        w.along = pair * Quaternion.Euler(0, slant + Mathf.Sin(w.seed * 7) * 6, 0) * Vector3.forward;
        float height = Bed;
        w.flat = 1;
        // Too steep on what bears it, it is pulled back until only its upper part rests there and its foot stands in the ash, as one leans wood on a fire. Laid with its middle on the higher of the two it hung in the air over a single log.
        for (int turn = 0; turn < 5; turn++)
        {
            float high = 0;
            (height, w.slope) = (Bed, 0);
            // What bears it: the two places, one on each side of its middle, that hold the middle highest. Its ends may also come down to the ashes.
            for (int i = -1; i < index; i++)
            {
                for (int j = -1; j < index; j++)
                    if (Under(i, -1, w, at, out float near, out float over) && Under(j, 1, w, at, out float far, out float under))
                    {
                        float slope = i == j && i >= 0 ? 0 : (under - over) / Mathf.Max(far - near, 0.001f), middle = Mathf.Max(over - slope * near, under - slope * far);
                        // Balanced on one log alone only if nothing else is near enough to lean on.
                        if (middle > height + 0.001f || middle > height - 0.001f && Unsteady(slope) < Unsteady(w.slope)) (height, w.slope, high) = (Mathf.Max(middle, height), slope, over > under ? near : far);
                    }
                // One that runs along beside it, too near for both to lie on the ground.
                if (i >= 0 && Beside(w, woods[i]) && Vector3.Cross(w.along, at - woods[i].at) is var off && Mathf.Abs(off.y) < (Wide(w) + Wide(woods[i])) * 0.4f && woods[i].crown > height) (height, w.slope) = (woods[i].crown, 0);
            }
            float flat = 1 / Mathf.Sqrt(1 + Mathf.Min(w.slope * w.slope, Steep * Steep));
            if (Mathf.Abs(w.slope) > Steep) at = Vector3.ClampMagnitude(at + w.along * (high - Mathf.Sign(w.slope) * 0.13f * flat), 0.2f);
            else if (level > 0 && turn < 2 && Mathf.Abs(w.slope) < 0.3f) at = Vector3.ClampMagnitude(at + w.along * (0.1f * side), 0.2f); // a log level on top of others seems to float: it tips until one end stands in the ash
            else if (Mathf.Abs(flat - w.flat) < 0.02f) break;
            w.flat = flat;
        }
        w.slope = Mathf.Clamp(w.slope, -Steep, Steep);
        w.crown = height + Wide(w);
        w.at = at + Vector3.up * (height - w.low * Left(w) / w.flat);
        w.turn = Quaternion.LookRotation(w.along + Vector3.up * w.slope) * Quaternion.Euler(0, side > 0 ? 0 : 180, Roll(w));
    }

    const float Steep = 1.1f;
    static float Unsteady(float slope) => slope == 0 ? Steep : Mathf.Abs(slope);
    static bool Beside(Wood a, Wood b) => Mathf.Abs(a.along.x * b.along.z - a.along.z * b.along.x) < 0.2f;
    static float Wide(Wood w) => (w.high - w.low) * Left(w) / w.flat;
    static float Half(Wood w) => 0.19f * Mathf.Lerp(1, 0.7f, w.log.Burnt) * w.flat;

    /// Where along a log, on the side `way` of its middle, it crosses log i below it, and how high that one is there; i -1 is the ash under its end.
    bool Under(int i, int way, Wood w, Vector3 at, out float along, out float height)
    {
        (along, height) = (way * Half(w), Bed - Spare(w, way * Half(w)) - 0.035f * Mathf.InverseLerp(0.1f, 0.9f, w.log.Burnt)); // Heat.hlsl draws a burnt end thinner: it goes that much deeper into the ash
        if (i < 0) return true;
        var b = woods[i];
        if (Beside(w, b)) return false;
        float turned = w.along.x * b.along.z - w.along.z * b.along.x;
        var to = b.at - at;
        along = (to.x * b.along.z - to.z * b.along.x) / turned;
        float on = (to.x * w.along.z - to.z * w.along.x) / turned;
        height = b.crown + b.slope * on - (b.high - b.over[Eighth(b, on)]) * Left(b) / b.flat - Spare(w, along);
        return along * way >= -0.001f && Mathf.Abs(along) < Half(w) && Mathf.Abs(on) < Half(b);
    }

    /// How much higher than its lowest point the under side of a log is there.
    static float Spare(Wood w, float along) => (w.under[Eighth(w, along)] - w.low) * Left(w) / w.flat;

    const int Cells = 24;
    readonly ushort[] cells = new ushort[Cells * Cells * 2];
    Texture2D map;
    float mapped;

    /// Where wood burns, seen from above, for the flames to rise from (Flame.shader, _Wood).
    void Map()
    {
        mapped = clock;
        if (!map) burning.SetTexture(WoodId, map = new Texture2D(Cells, Cells, TextureFormat.RG32, false, true) { wrapMode = TextureWrapMode.Clamp });
        var foot = flame.transform.position - Vector3.up * (flame.transform.lossyScale.y * 0.5f);
        for (int i = 0; i < Cells * Cells; i++)
        {
            float x = ((i % Cells + 0.5f) / Cells - 0.5f) * 0.6f, z = ((i / Cells + 0.5f) / Cells - 0.5f) * 0.6f;
            // The bed burns a little by itself, and well while there are twigs in it.
            float all = Mathf.Max(Sim.Kindling, 0.35f) * Mathf.Exp(-(x * x + z * z) / 0.0064f), none = 1 - all, heights = 0;
            foreach (var w in woods)
            {
                if (w.air > 0 || w.log.Caught <= 0) continue;
                Vector3 at = w.body.position - foot, way = w.body.forward;
                float half = 0.19f * w.body.localScale.z, along = Mathf.Clamp(((x - at.x) * way.x + (z - at.z) * way.z) / Mathf.Max(way.x * way.x + way.z * way.z, 0.01f), -half, half);
                float dx = x - at.x - along * way.x, dz = z - at.z - along * way.z;
                float s = w.log.Caught * Mathf.Clamp01((1 - w.log.Burnt) * 5) * (1 - 0.4f * Mathf.SmoothStep(0, 1, Mathf.Abs(along) / half * 2.5f - 1.5f)) * Mathf.Exp(-(dx * dx + dz * dz) / 0.0025f);
                (all, none, heights) = (all + s, none * (1 - s), heights + s * Mathf.Max(at.y + along * way.y, 0));
            }
            cells[i * 2] = (ushort)(65535 * (1 - none));
            cells[i * 2 + 1] = (ushort)(65535 * Mathf.Clamp01(heights / (all + 1e-4f) * 2));
        }
        map.SetPixelData(cells, 0);
        map.Apply(false);
    }

    void OnDestroy() { if (map) Destroy(map); }

    public void Tick(float dt)
    {
        clock += dt;
        bool was = Sim.Lit;
        if (Weather.Now.Rain > 0 && (glance -= dt) < 0) { glance = 2; cover = Rain.Cover(transform.position + Vector3.up * 0.8f); }
        Sim.Rain = Weather.Now.Rain * (1 - cover);
        Sim.Tick(dt);
        if (was && !Sim.Lit) WentOut?.Invoke();
        float flames = Sim.Flame, coals = Sim.Coals;

        Clear(dt);
        Top = 0.12f;
        Stack();
        for (int i = woods.Count - 1; i >= 0; i--)
        {
            var w = woods[i];
            if (w.log.Burnt >= 1) { if (w.looks.Length > 0) painted.Remove(w.looks[0]); Discard(w.body.gameObject); woods.RemoveAt(i); continue; }
            var (at, turn) = (w.at + pushed, w.turn);
            if (w.air > 0)
            {
                w.air = Mathf.Max(0, w.air - dt);
                float t = Mathf.SmoothStep(0, 1, 1 - w.air / 0.55f);
                w.body.localPosition = Vector3.Lerp(w.from, at, t) + Vector3.up * (0.9f * t * (1 - t));
                w.body.localRotation = Quaternion.Slerp(w.turned, turn, t);
                if (w.air == 0) { Bounce.Off(w.body); LogLanded?.Invoke(); if (flames + coals > 0.1f) sparks.Emit(14); }
            }
            else
            {
                float settle = 1 - Mathf.Exp(-3 * dt);
                w.body.localPosition = Vector3.Lerp(w.body.localPosition, at, settle);
                w.body.localRotation = Quaternion.Slerp(w.body.localRotation, turn, settle);
            }
            float left = Left(w) * Mathf.Clamp01((1 - w.log.Burnt) * 20);
            w.body.localScale = new Vector3(left, left, Mathf.Lerp(1, 0.7f, w.log.Burnt));
            Top = Mathf.Max(Top, High(w));
            if (w.air <= 0) Paint(w.looks, Mathf.Max(w.log.Caught * 0.4f, w.log.Burnt * 0.6f + w.log.Caught * 0.4f), Sim.Lit ? w.log.Caught * Mathf.Clamp01(0.25f + flames * 0.5f + coals * 0.5f) : 0, w.seed); // until it has landed the hands guide it, and it keeps their light (Bounce): given back at once it turned blue between them
        }
        Paint(bed, 1, Mathf.Clamp01(coals * 1.1f + flames * 0.2f), 0, 1);
        Paint(kindling, 1 - Sim.Kindling, Sim.Lit ? Sim.Kindling : 0, 2, -1);
        foreach (var k in kindling) k.transform.localScale = twig * Mathf.Clamp01(Sim.Kindling * 5);

        var wind = Shader.GetGlobalVector(WindId);
        float gust = Mathf.PerlinNoise(clock * 0.35f, 3.3f) * 0.7f + Mathf.PerlinNoise(clock * 1.1f, 8.1f) * 0.3f;
        // Trees and the ground slow the air down here.
        var breeze = new Vector3(wind.x, 0, wind.y) * (wind.z * (0.12f + 0.4f * gust));

        Shader.SetGlobalFloat(TimeId, clock);
        // Its own material and not a property block: a renderer that changes every frame makes the engine sort every tree again.
        if (!burning) flame.sharedMaterial = burning = new Material(flame.sharedMaterial);
        burning.SetVector(FireId, new Vector4(flames, coals, breeze.x * 0.24f, breeze.z * 0.24f));
        burning.SetVector(BoxId, flame.transform.lossyScale);
        if (flames > 0 && (!map || clock - mapped > (cleared is > 0 and < 1 ? 0.05f : 0.4f) || clock < mapped)) Map();
        // From a flame as long as a finger to the whole fire.
        float grown = Mathf.Clamp01(Sim.Age / 6);
        Shader.SetGlobalFloat(SmallId, Mathf.Lerp(0.25f, 1, grown)); // the smoke reads it too
        flame.transform.localPosition = Vector3.Lerp(middle + touched - Vector3.up * 0.08f, middle, grown) + shift; // its foot stands 6 cm up
        bool burns = flames + coals > 0.02f;
        if (flame.enabled != burns) flame.enabled = burns;

        float flicker = 0.72f + 0.38f * Mathf.PerlinNoise(clock * 5.3f, 0.5f) + 0.18f * (Mathf.PerlinNoise(clock * 13, 4.5f) - 0.5f);
        float candela = Candela * (flames * flicker * Mathf.Lerp(0.02f, 1, grown * grown * grown) + coals * 0.12f); // twigs alight give ten candela or so
        glow.enabled = candela > 2;
        glow.intensity = candela * Dazzle(dt);
        bool grilling = clock < grillUntil;
        // Little of it goes down by night (FireLight.Share), or logs, ash and ring burn white. Under the evening's sky, for which the eye is set some thirteen times darker, that tenth was lost and they lay blue grey beside high flames:
        // there forty times as much goes down, and out level the same. While something roasts too, or the hearth goes blue grey as one begins to cook; the raw fish over it keeps its spots and one small wet gleam.
        float evening = Mathf.InverseLerp(8, 3.5f, Day.Raise);
        spill = Application.isPlaying ? Mathf.MoveTowards(spill, evening, dt / 2) : evening;
        int step = Mathf.RoundToInt(12 * spill);
        float more = Mathf.Pow(4, step / 12f);
        goes = new(0.19f * more, 0.45f, more, Mathf.Lerp(Most, 1, step / 12f));
        Shader.SetGlobalVector(ShareId, goes);
        glow.cookie = spreads[step] ? spreads[step] : spreads[step] = Lantern.Spread(own: rise => FireLight.Share(rise, goes));
        // Embers and flame; while grilling by night the coals give the light. Real ones have 1500 to 2000 K, but an eye by the fire takes about half of that for white: at 2200 K all stones were one orange.
        float flaming = Mathf.Lerp(2200, 2900, flames);
        glow.colorTemperature = Mathf.MoveTowards(glow.colorTemperature, Mathf.Lerp(grilling ? 1850 : flaming, flaming, spill), 1500 * dt);
        Lit = candela;
        // Under a hung pot the flames' light stays under its bottom, or it would light the water inside from within (Pot sets _HungPot).
        var pot = Shader.GetGlobalVector(HungPotId);
        // In the flames, but under the bottom of a pot hung over them (its mouth would be lit from within), never lower than just over the coals;
        // back up smoothly when the pot is taken away.
        float wanted = grilling ? Top + 0.3f + 0.04f * flicker : Top + 0.35f + 0.1f * flicker;
        if (pot.w > 0) wanted = Mathf.Min(wanted, transform.InverseTransformPoint(pot).y - 0.06f - 0.13f); // further than its shadows begin (0.12, CampBuilder): 8 cm under the pot it shone through the bottom, a bright spot on the wall inside
        lightHeight = Mathf.MoveTowards(lightHeight < 0 ? wanted : lightHeight, Mathf.Max(wanted, 0.12f), dt * 0.6f);
        glow.transform.localPosition = shift + new Vector3(breeze.x * 0.06f + 0.07f * (Mathf.PerlinNoise(clock * 3.1f, 20) - 0.5f), lightHeight, breeze.z * 0.06f + 0.07f * (Mathf.PerlinNoise(clock * 3.7f, 30) - 0.5f));
        if (grown < 1) glow.transform.localPosition = Vector3.Lerp(touched + Vector3.up * 0.35f, glow.transform.localPosition, grown); // nearer, it burnt the logs beside it white

        var drift = new Vector3(breeze.x, 0, breeze.z);
        Blow(smoke, drift, 1);
        Blow(sparks, drift, 0.7f);
        var rate = smoke.emission;
        // A fresh log and a dying flame smoke the most.
        float raw = 0;
        foreach (var w in woods) if (w.log.Caught is > 0.02f and < 0.9f) raw += 0.5f;
        float steam = Sim.Lit ? Sim.Rain * Mathf.Clamp01(flames + coals) : 0;
        Hiss = steam;
        rate.rateOverTime = Sim.Lit ? 20 + 20 * (1 - grown) + 10 * Mathf.Min(1, raw) + 8 * Mathf.Clamp01(coals - flames) + 12 * steam : 0;
        var look = smoke.main;
        look.startColor = new Color(0.62f, 0.62f, 0.63f, 0.12f + 0.2f * Mathf.Min(1, raw) + 0.1f * Mathf.Clamp01(1 - flames * 2) + 0.16f * steam + 0.45f * (1 - grown));
        smoke.transform.localPosition = Vector3.Lerp(touched + Vector3.up * 0.06f, new Vector3(breeze.x * 0.15f, 0.35f + 0.4f * flames, breeze.z * 0.15f) + shift, grown);
        // A thread at first, white from the twigs on and soon torn.
        look.startLifetime = new ParticleSystem.MinMaxCurve(lasts.x * Mathf.Lerp(0.3f, 1, grown), lasts.y * Mathf.Lerp(0.3f, 1, grown));
        look.startSize = new ParticleSystem.MinMaxCurve(puff.x * Mathf.Lerp(0.12f, 1, grown), puff.y * Mathf.Lerp(0.12f, 1, grown));
        var mouth = smoke.shape;
        mouth.radius = Mathf.Lerp(0.006f, 0.1f, grown);
        var fly = sparks.emission;
        fly.rateOverTime = flames * 9 * gust * gust * 2.5f;

        LightSmoke(glow.intensity);
        if (cook)
        {
            bool showing = clock < showUntil && candela > 2;
            if (cook.enabled != showing) cook.enabled = showing;
            cook.intensity = candela * (showMirror ? 0.2f : showWarm); // against flames the eye is set for, or the food stays a dark shape before them
            cook.transform.position = showAt;
            var kind = showCone ? LightType.Spot : LightType.Point;
            if (cook.type != kind) (cook.type, cook.spotAngle, cook.innerSpotAngle) = (kind, 60, 25);
            if (showCone) cook.transform.rotation = Quaternion.LookRotation(showWay);
            // Over water it lights without mirroring (no specular), and a little whiter than the fire, so that by night clear, cloudy and golden
            // broth and raw and pale steaks are told apart; the flame stays the brightest thing.
            if (showing && (showMirror != shownMirror || showKelvin != cook.colorTemperature) && cook.TryGetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>(out var data))
            {
                shownMirror = showMirror;
                data.shapeRadius = showMirror ? 0.05f : 0.15f;
                data.affectSpecular = !showMirror;
                cook.colorTemperature = showKelvin;
            }
        }

        float level = Mathf.Clamp01(flames * 0.75f + coals * 0.15f + raw * 0.2f);
        if (Mathf.Abs(level - crackle) > 0.01f || level == 0 && crackle > 0) Crackle?.Invoke(crackle = level);
    }

    /// Sparks are points under 2 mm with a short streak only while fast, gone within half a second; as CampBuilder makes them, for older scenes too.
    static void Points(ParticleSystem sparks)
    {
        if (!sparks) return;
        var main = sparks.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.0015f, 0.002f);
        var look = sparks.GetComponent<ParticleSystemRenderer>();
        look.velocityScale = 0.006f;
        look.lengthScale = 1;
    }

    float showUntil, grillUntil;
    static readonly int HungPotId = Shader.PropertyToID("_HungPot");
    float lightHeight = -1;
    public float LightHeight => lightHeight; // for the checks

    /// Something roasts before the fire this frame (Camper): the light is redder and lower then, as from the coals.
    public void Grill() => grillUntil = clock + 0.2f;
    Vector3 showAt, showWay;

    /// Lights what cooks at the fire from the cook's side for a moment (Camper, HotStone, Kettle): by night the flames behind it leave its near side dark.
    /// `above`: from over it in a narrow cone that leans to the flames and passes the ring by. From the cook's side the light stood right over the ring's front stones, and they were the brightest thing in the picture.
    /// `kelvin` and `share` (of the fire's light) for a thing whose colour must read by night, as the hot stone's golden fillets.
    public void Show(Vector3 thing, Vector3 eye, bool mirror = false, float kelvin = 1900, float share = 0.3f, bool above = false)
    {
        showKelvin = mirror ? 2800 : kelvin;
        showWarm = share;
        var toward = (eye - thing).normalized;
        // Over water (the pot) the light stands aside and high, or the surface would mirror it straight into the eye as a white disc.
        showAt = mirror ? thing + Vector3.Cross(Vector3.up, toward).normalized * 0.4f + Vector3.up * 0.35f - toward * 0.1f : above ? thing + Vector3.up * 0.28f + Vector3.ProjectOnPlane(toward, Vector3.up).normalized * 0.2f : thing + toward * 0.45f + Vector3.down * 0.1f;
        showCone = above;
        showWay = thing - showAt;
        showUntil = clock + 0.2f;
        showMirror = mirror;
    }
    bool showMirror, shownMirror, showCone;
    float showKelvin = 1900, showWarm = 0.3f;

    Transform[] raked;
    Renderer[] rakedLooks;
    Vector3 rakedAt;
    bool raking;

    /// A drop of fat fell on the raked coals and flared (CampSounds spits).
    public event Action<Vector3> Dripped;

    /// Coals raked out to the near side to grill over (Camper), shown while something grills there; `fat` 0..1 is how often its drops flare on them.
    /// None (null) takes them back into the fire. The wood is pushed to the far side as they come out (Clear).
    public void Rake(Vector3? at, float fat, float dt)
    {
        raking = at.HasValue;
        if (at is not { } p) return;
        rakedAt = p;
        // A drop of fat on the coals flares up for a moment.
        if (raked != null && Sim.Lit && UnityEngine.Random.value < dt * fat * 3)
        {
            var spot = raked[0].position + Vector3.up * 0.03f + UnityEngine.Random.insideUnitSphere * 0.05f;
            if (sparks.main.simulationSpace == ParticleSystemSimulationSpace.Local) spot = sparks.transform.InverseTransformPoint(spot);
            sparks.Emit(new ParticleSystem.EmitParams { position = spot, velocity = Vector3.up * 0.5f, startSize = 0.0015f, startLifetime = 0.35f, applyShapeToPosition = false }, 2);
            Dripped?.Invoke(raked[0].position); // and it spits
        }
    }

    /// The wood goes aside and the coals come out of the ash in a second and a half, and back when nothing roasts any more.
    void Clear(float dt)
    {
        var to = Vector3.ProjectOnPlane(rakedAt - transform.position, Vector3.up).normalized;
        var here = transform.InverseTransformDirection(to);
        if (raking && cleared == 0) cookSide = here;
        // A cook who walks round the fire: first back, then to the other side.
        cleared = Mathf.MoveTowards(cleared, raking && Vector3.Angle(cookSide, here) < 60 ? 1 : 0, dt / 1.5f);
        shift = Vector3.Lerp(shift, pushed, 1 - Mathf.Exp(-3 * dt));
        bool shown = cleared > 0;
        if (raked == null)
        {
            if (!shown) return;
            // Two flat beds two or three coals deep (Tools/make_coals.py), each red a hand's breadth across, end to end.
            raked = new[] { Instantiate(rakedShape, transform).transform, Instantiate(rakedShape, transform).transform };
            foreach (var bed in raked) bed.name = "raked coals";
            rakedLooks = Array.ConvertAll(raked, bed => bed.GetComponentsInChildren<Renderer>()).SelectMany(l => l).ToArray();
        }
        foreach (var bed in raked) if (bed.gameObject.activeSelf != shown) bed.gameObject.SetActive(shown);
        if (!shown) return;
        // They lie where one who stands there sees the fish against the ground, along it, so that red shows on both sides of it.
        var along = Quaternion.Euler(0, -24, 0) * -to * 0.07f;
        for (int i = 0; i < raked.Length; i++)
        {
            // On the ash of the hearth, which slopes down from its middle and up again to the stones (Tools/camp/kit.py, hearth_floor).
            var p = rakedAt - to * 0.08f + Vector3.Cross(to, Vector3.up) * 0.05f + along * (i == 0 ? -1 : 1);
            var away = new Vector2(p.x - transform.position.x, p.z - transform.position.z);
            float high = 0.034f * (1 - Mathf.Min(1, away.sqrMagnitude * 4)) + 0.012f * Mathf.Exp(-away.sqrMagnitude / (0.15f * 0.15f)) + 0.012f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.3f, 0.42f, away.magnitude)) - 0.004f - 0.05f * (1 - Mathf.SmoothStep(0, 1, cleared));
            raked[i].SetPositionAndRotation(new Vector3(p.x, transform.position.y + high, p.z), Quaternion.FromToRotation(Vector3.up, new Vector3(away.x * 0.27f, 1, away.y * 0.27f)) * Quaternion.Euler(0, 140 * i, 0));
        }
        // As red as what cooks over them is hot (0.45 m over the heap, where Camper begins to roast): over a fresh fire, whose heap is not yet coals, burning ends were raked out, and black they seemed to cook by nothing.
        Paint(rakedLooks, 1, Mathf.Clamp01(Sim.HeatAt(new Vector3(0, 0.45f, 0), Vector3.down) / 110), 0.5f, 1);
    }

    /// A few coals more of the same kind, red while it burns.
    public void Ember(Renderer[] looks) => Paint(looks, 1, Sim.Lit ? 1 : 0, 0.5f, 1);

    void Paint(Renderer[] looks, float burnt, float glowing, float seed, float loose = 0)
    {
        var look = new Vector4(burnt, glowing, seed, loose);
        if (looks.Length == 0 || painted.TryGetValue(looks[0], out var was) && Mathf.Abs(was.x - burnt) < 0.004f && Mathf.Abs(was.y - glowing) < 0.004f) return;
        painted[looks[0]] = look;
        block.Clear();
        block.SetVector(BurnId, look);
        foreach (var r in looks) r.SetPropertyBlock(block);
    }

    static void Blow(ParticleSystem what, Vector3 drift, float share)
    {
        var v = what.velocityOverLifetime;
        // Still air in the hot column, the full breeze once the smoke has risen out of it.
        v.x = new ParticleSystem.MinMaxCurve(drift.x * share * 2, AnimationCurve.EaseInOut(0, 0.25f, 0.5f, 1));
        v.z = new ParticleSystem.MinMaxCurve(drift.z * share * 2, AnimationCurve.EaseInOut(0, 0.25f, 0.5f, 1));
        v.y = new ParticleSystem.MinMaxCurve(0, AnimationCurve.Constant(0, 1, 1));
    }

    void LightSmoke(float candela)
    {
        Shader.SetGlobalVector(HearthId, (Vector4)glow.transform.position + new Vector4(0, 0, 0, candela));
        Shader.SetGlobalVector(HearthTintId, Mathf.CorrelatedColorTemperatureToRGB(glow.colorTemperature)); // smoke and steam take the colour of the same light (Smoke.shader)
        if (sun) TellSun(sun);
    }

    /// For smoke, spray, rock and stones. Day calls it too: in pictures taken without playing no fire is tended.
    public static void TellSun(Light sun)
    {
        // shortcut: a rough air-mass fade stands in for HDRP's atmosphere and nothing shades the smoke; sample the real sun in the shader if that shows.
        var way = -sun.transform.forward;
        float thick = 1 / (Mathf.Max(way.y, 0) + 0.06f), up = Mathf.Clamp01(way.y * 12 + 0.2f);
        var tint = sun.useColorTemperature ? Mathf.CorrelatedColorTemperatureToRGB(sun.colorTemperature) : Color.white;
        float light = sun.isActiveAndEnabled ? sun.intensity * Weather.Now.Shine * up / Mathf.PI : 0;
        Shader.SetGlobalVector(SunId, new Vector4(tint.r * Mathf.Exp(-0.05f * thick), tint.g * Mathf.Exp(-0.11f * thick), tint.b * Mathf.Exp(-0.24f * thick)) * light);
        Shader.SetGlobalVector(WayId, way);
    }

    static void Discard(GameObject what)
    {
        if (Application.isPlaying) Destroy(what); else DestroyImmediate(what);
    }
}
