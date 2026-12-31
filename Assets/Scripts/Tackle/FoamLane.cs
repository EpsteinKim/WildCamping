using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

/// The line of foam, pollen and drowned insects that the wind lays along the shore it blows onto, a couple of metres out.
/// Fish cruise along it for what it holds: Lies reads it as a lie in proportion to the wind. Drawn by its own strip of mesh.
public class FoamLane : MonoBehaviour
{
    /// The middle of the lane, on the water.
    public Vector3[] line;
    static FoamLane here;
    Material skin;
    float shown = -1, dimmed = 1;

    // Where hands, legs, a hull or a fish are in it, the scum is pushed aside, and closes again slowly behind them.
    // A row's picture slides off its strip, whose edges are clear: no shader of its own, and the rest of the lane stays.
    const float Clear = 1.8f, Whole = 3.2f;
    Angler angler;
    Mesh mesh;
    Vector3[] at;
    Vector2[] uv, slid;
    float[] gone;
    bool parted;

    // Near the angler it lies on the waves. Farther off nobody sees them lift it, and each height is asked of the engine by itself.
    const float Rides = 9, Flatter = 13;
    Vector3[] afloat;
    WaterSearchResult[] found;

    /// The boats that may lie in it: it is drawn on the water's level, over the lake that MaterialWaterExclusion keeps out, and lay on their floors.
    static readonly System.Collections.Generic.List<Transform> hulls = new();
    public static void Keep(Transform hull) { hulls.RemoveAll(h => !h); if (!hulls.Contains(hull)) hulls.Add(hull); }

    void OnEnable()
    {
        here = this;
        skin = GetComponent<Renderer>().material;
        if (mesh) return;
        mesh = GetComponent<MeshFilter>().mesh;
        mesh.MarkDynamic();
        (at, uv, slid, gone) = (mesh.vertices, mesh.uv, mesh.uv, new float[mesh.vertexCount]);
        (afloat, found) = ((Vector3[])at.Clone(), new WaterSearchResult[at.Length]);
        for (int i = 0; i < at.Length; i++) found[i].candidateLocationWS = at[i];
        var box = mesh.bounds; box.Expand(Vector3.up); mesh.bounds = box;
        angler = FindAnyObjectByType<Angler>();
    }
    void OnDisable() { if (here == this) here = null; }

    /// 0 calm, 1 an ordinary afternoon's wind or more.
    public static float Blow => Mathf.Clamp01(Mathf.InverseLerp(1.5f, Wind.Speed, Wind.Force));

    /// How much a place on the water is in the lane, with the wind there is: 1 on it, nothing beyond some 4 m.
    public static float At(Vector3 p)
    {
        if (!here || here.line == null) return 0;
        float best = float.MaxValue;
        var flat = new Vector2(p.x, p.z);
        for (int i = 1; i < here.line.Length; i++)
            best = Mathf.Min(best, (flat - Closest(flat, here.line[i - 1], here.line[i])).sqrMagnitude);
        return Blow * Mathf.SmoothStep(1, 0, Mathf.InverseLerp(1.2f, 4, Mathf.Sqrt(best)));
    }

    static Vector2 Closest(Vector2 p, Vector3 a3, Vector3 b3)
    {
        Vector2 a = new(a3.x, a3.z), b = new(b3.x, b3.z);
        float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / Mathf.Max((b - a).sqrMagnitude, 1e-4f));
        return a + (b - a) * t;
    }

    void Update() => Tick(Time.deltaTime);

    public void Tick(float dt)
    {
        // It thickens as the wind holds and thins when it drops; and it creeps along the shore.
        // By night it takes no more of the raised light of the sky than the pebbles beside it (OpenNight, SkyShare.hlsl): it was the whitest thing on the shore at new moon.
        float want = Blow, dim = Mathf.Sqrt(Mathf.Clamp(2.2f / Day.Raise, 0.24f, 1)); // with the whole share it was as dark as the water it lay on
        if (Mathf.Abs(want - shown) > 0.02f || Mathf.Abs(dim - dimmed) > 0.01f)
        {
            shown = Mathf.MoveTowards(shown < 0 ? want : shown, want, dt * 0.05f);
            dimmed = dim;
            float grey = Mathf.LinearToGammaSpace(dim); // a material's colour is taken for sRGB
            skin.SetColor("_BaseColor", new Color(grey, grey, grey, 0.6f * shown));
        }
        skin.SetTextureOffset("_BaseColorMap", new Vector2(Time.time * 0.004f, 0));
        if (!angler) return;
        Part(dt);
        if (shown > 0.02f) Ride();
    }

    void Ride()
    {
        var water = angler.water;
        if (!water) return;
        var body = angler.transform.position;
        float level = water.transform.position.y;
        bool moved = false;
        for (int i = 0; i < at.Length; i++)
        {
            float share = Mathf.InverseLerp(Flatter, Rides, Flat(at[i] - body)), y = at[i].y;
            if (share == 0 && afloat[i].y == y) continue;
            if (i > 1 && at[i] == at[i - 2]) y = afloat[i - 2].y; // a row begins where the last one ended (LiesBuilder.Rows)
            else if (share > 0) y += share * (WaterLevel.Read(water, new WaterSearchParameters { startPositionWS = found[i].candidateLocationWS, targetPositionWS = at[i], error = 0.01f, maxIterations = 4 }, ref found[i]) - level);
            afloat[i].y = y;
            moved = true;
        }
        if (moved) mesh.SetVertices(afloat, 0, afloat.Length, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
    }

    void Part(float dt)
    {
        var body = angler.transform.position;
        var fish = angler.Sim != null ? angler.Sim.FishPosition : default;
        bool inIt = angler.Kneeling || body.y < 0, // the lake's level; a boat's floor lies 6 cm under it
             led = angler.Sim != null && angler.Sim.Fish == FishState.Hooked && fish.y > -0.6f;
        bool moored = false;
        foreach (var hull in hulls) moored |= hull && hull.gameObject.activeInHierarchy;
        if (!inIt && !led && !parted && !moored) return;
        parted = false;
        bool moved = false;
        for (int i = 0; i < at.Length; i++)
        {
            float near = Mathf.Min(inIt ? Flat(at[i] - body) : Whole, led ? Flat(at[i] - fish) : Whole);
            if (moored) foreach (var hull in hulls) if (hull && hull.gameObject.activeInHierarchy) near = Mathf.Min(near, HullSim.Beside(at[i], hull.position, hull.forward));
            float want = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(Clear, Whole, near));
            gone[i] = want > gone[i] ? Mathf.Min(want, gone[i] + dt * 2) : Mathf.Max(want, gone[i] - dt * 0.06f);
            parted |= gone[i] > 0;
            float y = uv[i].y - gone[i];
            moved |= y != slid[i].y;
            slid[i].y = y;
        }
        if (moved) mesh.SetUVs(0, slid);
    }

    static float Flat(Vector3 v) => Mathf.Sqrt(v.x * v.x + v.z * v.z);
}
