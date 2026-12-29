using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using Random = UnityEngine.Random;

public enum WildSound { SongbirdCall, SongbirdWings, CrowCall, CrowWings, RaptorCall, LoonCall, LoonWings, Splash, FishRise, FishScatter, Hoof, DeerAlarm, HareRun, MothTap, FishBolt, FishDimple, SwallowCall }

/// Keeps a few animals alive around the player and tells them what they can see, hear and smell.
public class Wildlife : MonoBehaviour
{
    /// The hour of the day, 0 to 24. The day clock replaces this with its own function.
    public static Func<float> Hour = () => 18.6f;
    /// Everything an animal does that can be heard: what, where, and how loud from 0 to 1.
    public static event Action<WildSound, Vector3, float> Heard;
    public static void Say(WildSound what, Vector3 where, float loud = 1)
    {
        // Birds sit the rain out in silence.
        if (Raining && what is (WildSound.SongbirdCall or WildSound.CrowCall or WildSound.RaptorCall or WildSound.LoonCall)) return;
        Heard?.Invoke(what, where, loud);
    }
    public static bool Raining => Weather.Now.Rain > 0.12f;

    public Terrain ground;
    public WaterSurface water;
    public Rig crow, loon, songbird, raptor, hare, stag, hind, minnow, smelt, damselfly, moth;
    public Material ring, midge, blot;
    public Light[] lamps;
    public Transform cliff;
    [Serializable] public class Perches { public Vector3[] at; }
    /// For each kind of tree or rock on the terrain, places on it where a small bird can sit.
    public Perches[] perches;
    /// The tops of the cairns, where a bird sits in the open and flies on to the next as one comes.
    public Vector3[] posts = {};

    [NonSerialized] public Transform walker;
    [NonSerialized] public Camera eye;
    /// How fast the walker moves over the ground, m/s.
    [NonSerialized] public float pace;
    /// Seconds the animals have lived; they never read the engine's own clock.
    public float Now { get; private set; }
    public Vector3 Feet => walker.position;
    public Vector3 Breeze { get; private set; }
    public Thicket Woods { get; private set; }

    readonly List<Creature> all = new();
    readonly Plane[] view = new Plane[6];
    public Plane[] View => view;
    Vector3 last;
    Angler angler;
    public Angler Angler => angler;
    FishingSim sim;
    Light sun;

    void Start() => Begin();
    void Update() => Tick(Mathf.Min(Time.deltaTime, 0.05f));

    public void Begin()
    {
        eye = Camera.main;
        walker = eye.transform.root;
        angler = walker.GetComponent<Angler>();
        foreach (var l in FindObjectsByType<Light>()) if (l.type == LightType.Directional && (!sun || l.intensity > sun.intensity)) sun = l;
        if (FindAnyObjectByType<Day>() is { sun: { } own }) sun = own; // begun by night the brightest is the moon, and it was taken for the sun from then on
        last = Feet;
        Woods = new Thicket(ground);
        all.AddRange(new Creature[] { new Rings(), new Risers(), new BrookRises(), new Herd(), new Hare(), new Songbirds(), new Loons(), new Flock(), new Raptor(), new Shoal(), new Smelt(), new Signs(), new Holding(), new Midges(), new Damselfly(), new Moths(), new Swallows() });
        foreach (var c in all) c.Join(this);
    }

    public T Get<T>() where T : Creature => (T)all.Find(c => c is T);

    public void Tick(float dt)
    {
        if (dt <= 0) return;
        Now += dt;
        var step = Feet - last; step.y = 0;
        last = Feet;
        pace = Mathf.Lerp(pace, Mathf.Min(step.magnitude / dt, 12), 1 - Mathf.Exp(-6 * dt));
        float a = Wind.Heading * Mathf.Deg2Rad;
        Breeze = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Wind.Speed;
        GeometryUtility.CalculateFrustumPlanes(eye, view);
        if (angler && angler.Sim != sim)
        {
            sim = angler.Sim;
            var cast = sim;
            cast.Happened += e => { if (e == FishingEvent.Splash) Disturb(cast.FloatPosition, 5); };
        }
        foreach (var c in all) c.Tick(dt);
    }

    /// Something hit the water.
    public void Disturb(Vector3 where, float reach) { foreach (var c in all) c.Startle(where, reach); }

    public bool InView(Vector3 at, float radius) => GeometryUtility.TestPlanesAABB(view, new Bounds(at, Vector3.one * radius * 2));
    public float GroundAt(Vector3 p) => ground.SampleHeight(p) + ground.transform.position.y;
    public Vector3 OnGround(Vector3 p) => new(p.x, GroundAt(p), p.z);
    public bool Inside(Vector3 p, float margin = 60) => Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) < Landscape.Size / 2 - margin;
    /// Rise over run of the ground between two points a few metres apart.
    public float Slope(Vector3 p) { float h = GroundAt(p); return Mathf.Max(Mathf.Abs(GroundAt(p + Vector3.right * 3) - h), Mathf.Abs(GroundAt(p + Vector3.forward * 3) - h)) / 3; }

    /// Height of the still water at a place, and how deep it is there; negative on land.
    public static float Still(Vector3 p) => Tarn.Holds(p) ? Tarn.Level : OnPond(p, 1.1f) ? Sites.PondLevel : 0;
    /// The same for somebody who stands on the shore.
    public static float Around(Vector3 p) => Mathf.Abs(p.y - Tarn.Level) < 25 && Tarn.Out(new Vector2(p.x, p.z)) < 45 ? Tarn.Level : OnPond(p, 2.5f) ? Sites.PondLevel : 0;
    static bool OnPond(Vector3 p, float wide) => !Land.Small && Mathf.Abs(p.y - Sites.PondLevel) < 15 && new Vector2((p.x - Sites.Pond.x) / Sites.PondLong, (p.z - Sites.Pond.y) / Sites.PondWide).sqrMagnitude < wide * wide;
    public float Depth(Vector3 p) => Still(p) - GroundAt(p);
    public static Waters Kind(Vector3 p) => Tarn.Holds(p) ? Waters.Tarn : OnPond(p, 1.1f) ? Waters.Pond : (new Vector2(p.x, p.z) - Sites.Bay).magnitude < 75 ? Waters.Lake | Waters.Bay : Waters.Lake;

    WaterSearchParameters search;
    WaterSearchResult found;
    public float WaterAt(Vector3 p)
    {
        search.startPositionWS = p; search.targetPositionWS = p; search.error = 0.02f; search.maxIterations = 4;
        return WaterLevel.Read(Tarn.Water && Tarn.Holds(p) ? Tarn.Water : angler && angler.pond && angler.pond.enabled && OnPond(p, 1.1f) ? angler.pond : water, search, ref found);
    }

    /// 1 between the two hours, fading over `soft` hours outside them. Works across midnight.
    public static float During(float from, float to, float soft = 0.5f)
    {
        float h = Hour(), mid = (from + (to < from ? to + 24 : to)) / 2, half = ((to < from ? to + 24 : to) - from) / 2;
        return Mathf.Clamp01(1 + (half - Mathf.Abs(Mathf.DeltaAngle(h * 15, mid * 15) / 15)) / soft);
    }

    /// Lights by the water that are not lamps of the camp: a glowing float, a lamp on the boat. Whoever makes one adds it here.
    public static readonly List<Light> Glows = new();

    /// 0 to 1: how much lamplight falls on a place, from the lanterns and whatever glows. Only the lamp's near reach counts: beyond it the night is dark again.
    public float LampLit(Vector3 p)
    {
        float sum = 0;
        void Add(Light l)
        {
            if (!l || !l.isActiveAndEnabled || l.intensity <= 0) return;
            // Full in the near half of its range, gone at its end.
            sum += Mathf.Clamp01((1 - Vector3.Distance(l.transform.position, p) / Mathf.Max(1, l.range)) * 1.6f);
        }
        if (lamps != null) foreach (var l in lamps) Add(l);
        foreach (var l in Glows) Add(l);
        return Mathf.Clamp01(sum);
    }

    /// The water beside the lantern set down by it at night (Lamplight.At), within `near` metres of the walker; null otherwise.
    public Vector3? LampOnWater(float near)
    {
        if (Lamplight.At is not Vector3 at || new Vector2(at.x - Feet.x, at.z - Feet.z).magnitude > near) return null;
        // The lit water Lamplight found out along the lantern's light, deep enough for fish (Lies.LampWater), so they gather where the bites come.
        var p = Lamplight.Water;
        p.y = Still(p);
        return p;
    }

    /// Towards the sun, or zero when it is down.
    public Vector3 Sunward => sun && sun.isActiveAndEnabled && sun.transform.forward.y < -0.02f ? -sun.transform.forward : Vector3.zero;

    public Rig Make(Rig kind, float size = 1)
    {
        var r = Instantiate(kind, transform);
        r.transform.localScale = Vector3.one * size;
        r.Begin();
        return r;
    }

    public static void Discard(GameObject what) { if (Application.isPlaying) Destroy(what); else DestroyImmediate(what); }

    /// A place around the player that he is not looking at, or null.
    public Vector3? Hidden(float near, float far, Func<Vector3, bool> good, int tries = 12)
    {
        for (int i = 0; i < tries; i++)
        {
            var p = Feet + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * Random.Range(near, far);
            if (!Inside(p)) continue;
            p.y = GroundAt(p);
            if (!InView(p + Vector3.up, 2) && good(p)) return p;
        }
        return null;
    }
}

public abstract class Creature
{
    protected Wildlife w;
    public void Join(Wildlife world) { w = world; Begin(); }
    protected virtual void Begin() { }
    public abstract void Tick(float dt);
    public virtual void Startle(Vector3 where, float reach) { }

    protected static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
    protected static Vector3 Level(Vector3 v) => new(v.x, 0, v.z);
    protected static float Ease(float rate, float dt) => 1 - Mathf.Exp(-rate * dt);
    protected static float Wave(float seed, float t) => Mathf.PerlinNoise(seed * 17.3f, t) * 2 - 1;
}

/// The terrain's trees and rocks, found by place.
public class Thicket
{
    const int Cell = 16;
    readonly TerrainData land;
    readonly TreeInstance[] trees;
    readonly int[] first, order;
    readonly int across;
    readonly Vector3 origin, size;

    public Thicket(Terrain ground)
    {
        var data = ground.terrainData;
        land = data; trees = data.treeInstances; size = data.size; origin = ground.transform.position;
        across = Mathf.CeilToInt(size.x / Cell);
        first = new int[across * across + 1];
        order = new int[trees.Length];
        foreach (var t in trees) first[Key(t) + 1]++;
        for (int i = 1; i < first.Length; i++) first[i] += first[i - 1];
        var next = (int[])first.Clone();
        for (int i = 0; i < trees.Length; i++) order[next[Key(trees[i])]++] = i;
    }

    int Key(TreeInstance t) => Mathf.Min((int)(t.position.z * size.z / Cell), across - 1) * across + Mathf.Min((int)(t.position.x * size.x / Cell), across - 1);

    public TreeInstance this[int i] => trees[i];
    public Vector3 At(int i) => origin + Vector3.Scale(trees[i].position, size);
    public bool IsTree(int i) => trees[i].prototypeIndex < 3;
    public bool IsRock(int i) => trees[i].prototypeIndex is >= 5 and < 18;
    public Vector3 Spot(int i, Vector3 local)
    {
        var t = trees[i];
        var stand = Trees.Stand(land, origin, t);
        return stand.position + stand.rotation * Vector3.Scale(local, new Vector3(t.widthScale, t.heightScale, t.widthScale));
    }

    public void Near(Vector3 p, float reach, List<int> into)
    {
        into.Clear();
        int x0 = Mathf.Max(0, (int)((p.x - reach - origin.x) / Cell)), x1 = Mathf.Min(across - 1, (int)((p.x + reach - origin.x) / Cell));
        int z0 = Mathf.Max(0, (int)((p.z - reach - origin.z) / Cell)), z1 = Mathf.Min(across - 1, (int)((p.z + reach - origin.z) / Cell));
        for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
                for (int k = first[z * across + x]; k < first[z * across + x + 1]; k++)
                {
                    var at = At(order[k]);
                    if ((at.x - p.x) * (at.x - p.x) + (at.z - p.z) * (at.z - p.z) < reach * reach) into.Add(order[k]);
                }
    }
}
