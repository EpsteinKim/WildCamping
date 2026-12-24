using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

/// What a fish finds at a place in the lake, each from 0 (nothing) to 1 (thick, or right beside it).
public struct Cover
{
    public float weeds;  // reeds, lilies, pondweed: 붕어
    public float timber; // sunken wood: 잉어, 메기
    public float stones; // large rocks with a hollow under them: 쏘가리
    public float edge;   // the lip of a shelf, where shallow water falls away
    public readonly float Any => Mathf.Max(Mathf.Max(weeds, timber), Mathf.Max(stones, edge));
}

/// Reeds, lilies and weed in the lake, drawn in batches like GroundCover, and the question how much cover there is at a place.
[DefaultExecutionOrder(40)] // after Boat has moved
public class Shallows : MonoBehaviour
{
    public enum Kind { Reed, Sedge, Lily, Pondweed, Weed }
    /// `until`: metres at which each level gives way to the next, and the last to nothing.
    [Serializable] public class Plant { public Kind kind; public Mesh[] lods; public Material near, far; public float[] until; }
    [Serializable] public struct Stand { public int plant; public Vector3 at; public float yaw, wide, high; }
    public enum Holds { Timber, Stones, Edge }
    /// A thing or a stretch that holds fish, as a line with a reach to both sides.
    [Serializable] public struct Haunt { public Holds kind; public Vector2 from, to; public float reach; }

    public Plant[] plants;
    public Stand[] stands;
    public Haunt[] haunts;
    public Transform player;
    public AudioClip[] rustles;

    const float Cell = 16, Shade = 38;
    static readonly int HullId = Shader.PropertyToID("_ShallowsHull"), FloatId = Shader.PropertyToID("_ShallowsFloat");
    static Shallows here;

    class Patch { public Matrix4x4[][] at; public Bounds bounds; public readonly List<int> stands = new(); }

    readonly Dictionary<Vector2Int, Patch> cells = new();
    readonly Plane[] frustum = new Plane[6];
    readonly Matrix4x4[] batch = new Matrix4x4[1023];
    readonly List<Patch>[] seen = { new(), new(), new() };
    Camera eye;
    Boat boat;
    Angler angler;
    Wildlife life;
    Vector3 stepped, rowed, lastFloat;
    float stir, look;

    void OnEnable() => Sow();
    void OnDisable() { if (here == this) here = null; }

    /// Sorts the stands into cells. Edit-mode pictures call it too.
    public void Sow()
    {
        here = this;
        cells.Clear();
        for (int i = 0; i < stands.Length; i++)
        {
            var key = Key(stands[i].at.x, stands[i].at.z);
            if (!cells.TryGetValue(key, out var patch)) cells[key] = patch = new Patch();
            patch.stands.Add(i);
        }
        foreach (var patch in cells.Values)
        {
            patch.bounds = new Bounds(stands[patch.stands[0]].at, Vector3.zero);
            patch.at = new Matrix4x4[plants.Length][];
            for (int k = 0; k < plants.Length; k++)
                patch.at[k] = patch.stands.FindAll(i => stands[i].plant == k).ConvertAll(i =>
                {
                    var s = stands[i];
                    patch.bounds.Encapsulate(new Bounds(s.at + Vector3.up * s.high, new Vector3(2.4f, 3.4f * s.high, 2.4f)));
                    // A bed of reeds leans and turns its leaves one way, off the wind that mostly blows; 237: that side of the model (LEE in Tools/make_shallows.py).
                    float yaw = plants[k].kind == Kind.Reed ? 237 - Wind.Heading + (s.yaw - 180) * 0.28f : s.yaw;
                    return Matrix4x4.TRS(s.at, Quaternion.Euler(0, yaw, 0), new Vector3(s.wide, s.high, s.wide));
                }).ToArray();
        }
    }

    static Vector2Int Key(float x, float z) => new(Mathf.FloorToInt(x / Cell), Mathf.FloorToInt(z / Cell));

    void Start()
    {
        boat = FindAnyObjectByType<Boat>();
        angler = player.GetComponent<Angler>();
        life = FindAnyObjectByType<Wildlife>();
        stepped = player.position;
    }

    void LateUpdate()
    {
        if (!eye && !(eye = Camera.main)) return;
        Touch();
        Draw(eye);
        Rustle();
        if ((look -= Time.deltaTime) < 0) { look = 2; Enliven(); }
    }

    // ---------------------------------------------------------------- what moves them

    void Touch()
    {
        var ahead = boat ? Quaternion.Euler(0, boat.Sim.Yaw, 0) * Vector3.forward : Vector3.forward;
        Shader.SetGlobalVector(HullId, boat ? new Vector4(boat.Sim.At.x, boat.Sim.At.z, ahead.x, ahead.z) : new Vector4(1e6f, 1e6f, 0, 1));
        // A float at rest is leant on by nothing; pulled through, or with a fish under it, the leaves around it give way.
        var f = angler && angler.Sim != null ? angler.Sim.FloatPosition : Vector3.down * 999;
        float pace = Time.deltaTime > 0 ? (f - lastFloat).magnitude / Time.deltaTime : 0;
        lastFloat = f;
        stir = Mathf.Max(Mathf.MoveTowards(stir, 0, Time.deltaTime * 0.8f), Mathf.Clamp01(pace * 1.5f));
        if (f.y > 0.5f) stir = 0;
        Shader.SetGlobalVector(FloatId, new Vector4(f.x, f.y, f.z, 0.25f + 0.75f * stir));
    }

    void Rustle()
    {
        if (rustles == null || rustles.Length == 0) return;
        Through(player.position, ref stepped, 0.45f, 0.55f);
        if (boat && boat.Crewed) Through(boat.Sim.At, ref rowed, 1.6f, 0.5f);
    }

    /// A rustle for every stretch moved between stems.
    void Through(Vector3 at, ref Vector3 last, float reach, float stretch)
    {
        if ((at - last).sqrMagnitude < stretch * stretch) return;
        last = at;
        if (at.y < 1.5f && Stems(at, reach)) Voices.Play(rustles, at + Vector3.up * 0.8f, 0.4f, 2, 0.9f, 0.15f);
    }

    bool Stems(Vector3 p, float reach) => Near(p, reach + 0.4f, s => plants[s.plant].kind <= Kind.Sedge) > 0;

    // ---------------------------------------------------------------- drawing

    /// Everything before this camera for one frame.
    public void Draw(Camera from)
    {
        var p = from.transform.position;
        GeometryUtility.CalculateFrustumPlanes(from, frustum);
        for (int k = 0; k < plants.Length; k++)
        {
            foreach (var list in seen) list.Clear();
            var plant = plants[k];
            foreach (var patch in cells.Values)
            {
                if (patch.at[k].Length == 0) continue;
                float away = Mathf.Sqrt(patch.bounds.SqrDistance(p));
                int level = away < plant.until[0] ? 0 : away < plant.until[1] ? 1 : 2;
                if (away > plant.until[2] || !GeometryUtility.TestPlanesAABB(frustum, patch.bounds)) continue;
                seen[level].Add(patch);
            }
            for (int level = 0; level < 3; level++) Batch(plant, k, level, seen[level], ShadowCastingMode.Off);
            // Only reeds near by shade the water, and only as crossed cards.
            if (plant.kind != Kind.Reed) continue;
            seen[0].AddRange(seen[1]);
            seen[0].RemoveAll(c => c.bounds.SqrDistance(p) > Shade * Shade);
            Batch(plant, k, 2, seen[0], ShadowCastingMode.ShadowsOnly);
        }
    }

    void Batch(Plant plant, int k, int level, List<Patch> patches, ShadowCastingMode shadows)
    {
        if (patches.Count == 0) return;
        var bounds = patches[0].bounds;
        foreach (var c in patches) bounds.Encapsulate(c.bounds);
        var how = new RenderParams(level == 2 ? plant.far : plant.near) { worldBounds = bounds, shadowCastingMode = shadows, receiveShadows = true };
        int n = 0;
        foreach (var c in patches)
            for (int from = 0; from < c.at[k].Length;)
            {
                int take = Mathf.Min(batch.Length - n, c.at[k].Length - from);
                Array.Copy(c.at[k], from, batch, n, take);
                n += take; from += take;
                if (n == batch.Length) { Graphics.RenderMeshInstanced(how, plant.lods[level], 0, batch, n); n = 0; }
            }
        if (n > 0) Graphics.RenderMeshInstanced(how, plant.lods[level], 0, batch, n);
    }

    // ---------------------------------------------------------------- what lives there

    /// Minnows, a damselfly and now and then a rise come to the plants rather than to open shore.
    void Enliven()
    {
        if (!life || !life.eye) return;
        Shoal shoal = life.Get<Shoal>();
        Damselfly fly = life.Get<Damselfly>();
        var at = Vector3.zero;
        int found = 0;
        Near(player.position, 20, s =>
        {
            if ((s.at - player.position).sqrMagnitude > 36 && Random.value < 1f / ++found) at = s.at;
            return true;
        });
        if (found == 0) return;
        bool hidden = !life.InView(at, 1.5f);
        float floor = life.GroundAt(at);
        if (hidden && shoal != null && shoal.fish.Count == 0 && floor < -0.3f && floor > -1 && Wildlife.During(5, 20.5f) > 0.5f) shoal.Settle(new Vector3(at.x, floor, at.z));
        else if (hidden && fly != null && !fly.fly && !Wildlife.Raining && Wildlife.During(8.5f, 18.4f) > 0.5f) fly.Settle(new Vector3(at.x, floor, at.z));
        else if (floor < -0.5f && Random.value < 0.12f * Mathf.Max(Wildlife.During(4.5f, 8), Wildlife.During(17.5f, 20.5f))) life.Get<Rings>()?.Rise(at, life.Depth(at));
    }

    // ---------------------------------------------------------------- the question

    /// How much cover there is at a point on the lake. Without a world loaded, none.
    public static Cover At(Vector3 p)
    {
        var c = new Cover();
        if (!here) return c;
        c.weeds = Mathf.Clamp01(here.Near(p, 2.5f, _ => true) / 4f);
        foreach (var h in here.haunts)
        {
            float near = Nearness(new Vector2(p.x, p.z), h.from, h.to, h.reach);
            if (h.kind == Holds.Timber) c.timber = Mathf.Max(c.timber, near);
            else if (h.kind == Holds.Stones) c.stones = Mathf.Max(c.stones, near);
            else c.edge = Mathf.Max(c.edge, near);
        }
        return c;
    }

    /// Whether lily pads shade the water there.
    public static bool Shaded(Vector3 p) => here && here.Near(p, 1.3f, s => here.plants[s.plant].kind == Kind.Lily) > 0;

    /// Whether one can look from one place to another without reeds or sedge between.
    public static bool Open(Vector3 from, Vector3 to)
    {
        if (!here) return true;
        float far = Vector3.Distance(from, to);
        for (float d = 0.5f; d < far; d += 0.6f) if (here.Near(Vector3.Lerp(from, to, d / far), 0.9f, s => here.plants[s.plant].kind <= Kind.Sedge) > 0) return false;
        return true;
    }

    /// 1 within `reach` metres of the line between two points, 0 from four metres further out.
    public static float Nearness(Vector2 p, Vector2 from, Vector2 to, float reach)
    {
        float along = Mathf.Clamp01(Vector2.Dot(p - from, to - from) / Mathf.Max((to - from).sqrMagnitude, 1e-4f));
        return Mathf.Clamp01(1 - ((p - Vector2.Lerp(from, to, along)).magnitude - reach) / 4);
    }

    /// How many stands that satisfy `good` are within `reach` metres.
    int Near(Vector3 p, float reach, Predicate<Stand> good)
    {
        int n = 0;
        Vector2Int low = Key(p.x - reach, p.z - reach), high = Key(p.x + reach, p.z + reach);
        for (int z = low.y; z <= high.y; z++)
            for (int x = low.x; x <= high.x; x++)
                if (cells.TryGetValue(new Vector2Int(x, z), out var patch))
                    foreach (int i in patch.stands)
                    {
                        float dx = stands[i].at.x - p.x, dz = stands[i].at.z - p.z;
                        if (dx * dx + dz * dz < reach * reach && good(stands[i])) n++;
                    }
        return n;
    }
}
