using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

/// Grass and ferns around the camera only. The ground paint decides what grows; each cell always regrows the same.
public class GroundCover : MonoBehaviour
{
    [System.Serializable] public class Surfaces { public int lod; public Material[] list; }
    [System.Serializable] public class Plant { public Mesh[] lods; public List<Surfaces> surfaces = new(); }

    public Terrain ground;
    public Plant[] plants;
    /// Half metres of the map, x and z, that feet have worn bare: nothing grows there. PlacesBuilder lays the paths.
    public Vector2Int[] trodden = { };
    HashSet<Vector2Int> bare;
    /// Metres of grass around the camera.
    public static float Reach = 55;
    /// Where in `plants` the three flowers begin, and after them the stones; MeadowBuilder adds them.
    public const int Flowers = 5, Stones = 8;
    /// Then what lies under firs, from FloorBuilder: the litter against a trunk's foot, three heaps of needles, two fallen branches, a seedling, a low shrub, three ferns (small, middling, large), the thin grass of the wood, three cushions of moss.
    public const int Floor = 10;
    /// Metres above the lake where ferns begin: below, waves soak the shore (Ground.hlsl).
    public const float Dry = 0.6f;
    /// Metres from the trunk to where needles fall, for each of the three firs, and the trunk's radius at the ground.
    public static readonly float[] Boughs = { 7.5f, 7, 4.5f };
    static readonly float[] Trunk = { 0.28f, 0.36f, 0.12f };
    /// Where in the terrain's trees its thirteen rocks begin (Forest).
    const int Rocks = 5;
    Texture2D clouds;
    /// How far inside a carpet of moss a place lies, below 0 beside it: as Ground.hlsl paints it, but for the ragged edge.
    float Moss(Vector3 p)
    {
        if (!clouds) return -1;
        var q = new Vector2(p.x, p.z) + (20 - Mathf.Abs(p.y - 20)) * new Vector2(0.6f, -0.8f);
        Color At(float x, float y) => clouds.GetPixelBilinear(x, y);
        Color near = At(q.x / 210, q.y / 210), wide = At(q.x / 2300, q.y / 2300), tuft = At(q.x / 9.7f, q.y / 9.7f), drift = At(q.y / 2.9f, q.x / 2.9f);
        return near.b * 0.35f + wide.g * 0.15f - 0.275f + (tuft.r * 0.6f + tuft.b * 0.4f - 0.5f) * 0.9f + (drift.b - 0.5f) * 0.3f;
    }
    /// Told by a colour nothing draws, see Forest.Shape: a fir alone in the meadow has turf up to its boughs.
    public const byte Lone = 2;
    /// Metres from the trunk where the last needles lie.
    public static float Needles(in TreeInstance t) => Boughs[t.prototypeIndex] * t.widthScale * (t.lightmapColor.a == Lone ? 0.65f : 1);
    public static float Shade(float away, float reach) => Mathf.SmoothStep(0, 1, (1 - away / reach) * 2);

    const float Cell = 8, Spacing = 1.15f;
    static readonly float[] LodEnds = { 10, 20 };
    /// Metres from the eye beyond which cushions of moss are gone: there the painted carpet does it alone. Wind.hlsl lets them sink before that.
    const float Cushions = 22;
    /// Which model of a plant is drawn so far off, 3 for none. Stones to the ankle, cushions and grass change sooner than ferns and shrubs, whose next model is a much simpler one.
    public static int Level(int plant, float away)
    {
        if (plant >= Floor + 12 && away > Cushions) return 3;
        float sooner = plant is >= Stones and < Floor ? 0.45f : plant >= Floor + 12 ? 0.6f : plant is <= 2 or Floor + 4 or Floor + 5 or Floor + 11 ? 0.7f : 1;
        return away < LodEnds[0] * sooner ? 0 : away < LodEnds[1] * sooner ? 1 : 2;
    }
    static readonly int WalkerId = Shader.PropertyToID("_Walker"), LightWayId = Shader.PropertyToID("_LightWay");

    class Patch { public Matrix4x4[][] at; public Bounds bounds; }

    readonly Dictionary<Vector2Int, Patch> cells = new();
    readonly Dictionary<Vector2Int, List<TreeInstance>> firs = new();
    /// Boulders in the turf: x, height, z of the middle and in w how far they reach.
    readonly Dictionary<Vector2Int, List<Vector4>> rocks = new();
    /// Fallen trunks and stumps, the two kinds before the rocks: x, z and how wide a stump is, 0 for a trunk.
    readonly Dictionary<Vector2Int, List<Vector3>> fallen = new();
    readonly List<Vector2Int> old = new();
    /// Cells around the camera, nearest first: what is behind near blades is then dropped before it is shaded.
    readonly List<Vector2Int> rings = new();
    int ringed;
    readonly Plane[] frustum = new Plane[6];
    Matrix4x4[][] batch;
    int[] count;
    Camera eye;
    Transform walker;
    Day day;

    void Start()
    {
        if (batch != null) return; // Under asked before
        eye = Camera.main;
        clouds = ground.materialTemplate.GetTexture("_GroundNoise") as Texture2D;
        if (clouds && !clouds.isReadable) clouds = null;
        walker = eye.transform.root;
        day = FindAnyObjectByType<Day>();
        batch = new Matrix4x4[plants.Length * 3][];
        count = new int[batch.Length];
        for (int i = 0; i < batch.Length; i++) batch[i] = new Matrix4x4[1023];
        var data = ground.terrainData;
        var origin = ground.transform.position;
        var girth = data.treePrototypes.Select((p, i) => i is >= Rocks and < Rocks + 13 && p.prefab ? p.prefab.GetComponentInChildren<MeshFilter>() : null)
            .Select(f => f ? Vector3.Scale(f.sharedMesh.bounds.size, f.transform.lossyScale) : default).Select(b => (b.x + b.z) / 4).ToArray();
        foreach (var t in data.treeInstances)
        {
            var key = new Vector2Int(Mathf.FloorToInt((origin.x + t.position.x * data.size.x) / Cell), Mathf.FloorToInt((origin.z + t.position.z * data.size.z) / Cell));
            if (girth[t.prototypeIndex] > 0)
            {
                if (!rocks.TryGetValue(key, out var some)) rocks[key] = some = new();
                some.Add(new(origin.x + t.position.x * data.size.x, 0, origin.z + t.position.z * data.size.z, girth[t.prototypeIndex] * t.widthScale));
            }
            if (t.prototypeIndex is >= 3 and < Rocks)
            {
                if (!fallen.TryGetValue(key, out var lying)) fallen[key] = lying = new();
                lying.Add(new(origin.x + t.position.x * data.size.x, origin.z + t.position.z * data.size.z, t.prototypeIndex == Rocks - 1 ? t.widthScale : 0));
            }
            if (t.prototypeIndex >= 3) continue;
            if (!firs.TryGetValue(key, out var list)) firs[key] = list = new();
            list.Add(t);
        }
    }

    void LateUpdate()
    {
        var p = eye.transform.position;
        var feet = walker.position;
        Shader.SetGlobalVector(WalkerId, new Vector4(feet.x, feet.y, feet.z, Reach));
        if (day) Shader.SetGlobalVector(LightWayId, -(day.sun.isActiveAndEnabled ? day.sun : day.moon).transform.forward); // Wind.hlsl
        GeometryUtility.CalculateFrustumPlanes(eye, frustum);
        var here = new Vector2Int(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.z / Cell));
        int far = Mathf.CeilToInt(Reach / Cell), grown = 0;
        if (ringed != far)
        {
            ringed = far;
            rings.Clear();
            for (int z = -far; z <= far; z++) for (int x = -far; x <= far; x++) rings.Add(new Vector2Int(x, z));
            rings.Sort((a, b) => a.sqrMagnitude - b.sqrMagnitude);
        }
        foreach (var ring in rings)
        {
            var key = here + ring;
            var mid = new Vector2((key.x + 0.5f) * Cell, (key.y + 0.5f) * Cell);
            float away = Mathf.Max(0, Vector2.Distance(mid, new Vector2(p.x, p.z)) - Cell * 0.5f);
            if (away > Reach) continue;
            if (!cells.TryGetValue(key, out var patch))
            {
                // Spread new growth over frames, except right at the feet.
                if (grown > 6 && away > 20) continue;
                patch = Regrow(key);
                grown++;
            }
            if (patch == null || !GeometryUtility.TestPlanesAABB(frustum, patch.bounds)) continue;
            // Near plants have thousands of faces each, so there every single one is chosen by its own distance and left out beside the picture.
            bool close = away < LodEnds[1];
            // Far off they sink into the ground (Wind.hlsl), and one after another is left out; the lists are shuffled, so that they thin out evenly.
            float share = 1 - 0.8f * Mathf.InverseLerp(0.65f * Reach, Reach, away);
            for (int k = 0; k < plants.Length; k++) if (close) Pick(k, patch.at[k], p); else if (Level(k, away) < 3) Queue(k, 2, patch.at[k], Mathf.CeilToInt(share * patch.at[k].Length));
        }
        for (int i = 0; i < batch.Length; i++) Draw(i);

        old.Clear();
        foreach (var key in cells.Keys) if (Mathf.Max(Mathf.Abs(key.x - here.x), Mathf.Abs(key.y - here.y)) > far + 2) old.Add(key);
        foreach (var key in old) cells.Remove(key);
    }

    // --- something large and flat laid on it

    /// How thick a tuft still is under a cloth, of its width.
    const float Lies = 0.08f;
    (Vector2 at, Vector2 right, Vector2 half, Vector2 way)? pressed;
    static bool Soft(int plant) => plant < Stones || plant is >= Floor + 6 and <= Floor + 11;

    /// What grows under a rectangle, `right` its own x: the places, and in w how high it is there once pressed down along `way`.
    public void Under(Vector3 at, Vector3 right, Vector2 half, Vector3 way, List<Vector4> found)
    {
        found.Clear();
        Start();
        Each((new(at.x, at.z), new Vector2(right.x, right.z).normalized, half, default), true, (int plant, ref Matrix4x4 m) =>
        {
            float tall = plants[plant].lods[0].bounds.max.y * ((Vector3)m.GetColumn(1)).magnitude;
            var root = new Vector4(m.m03, m.m13, m.m23, tall);
            if (!Soft(plant)) { found.Add(root); return; }
            root.w = 0.02f + Lies * plants[plant].lods[0].bounds.extents.x * ((Vector3)m.GetColumn(2)).magnitude; // blade on blade
            for (float along = 0; along <= tall; along += 0.2f) found.Add(root + (Vector4)(way * along));
        });
    }

    /// The grass there lies down along `way` and stays so after the cloth is gone, until it grows anew behind one's back. Done once, nothing per frame.
    public void Press(Vector3 at, Vector3 right, Vector2 half, Vector3 way)
    {
        Start();
        pressed = (new(at.x, at.z), new Vector2(right.x, right.z).normalized, half, new Vector2(way.x, way.z).normalized);
        Each(pressed.Value, false, Flatten);
    }

    /// What grows there from now on stands again.
    public void Free() => pressed = null;

    void Flatten(int plant, ref Matrix4x4 m)
    {
        if (!Soft(plant)) return;
        var data = ground.terrainData;
        var origin = ground.transform.position;
        var up = data.GetInterpolatedNormal((m.m03 - origin.x) / data.size.x, (m.m23 - origin.z) / data.size.z);
        // Turned over and flat as a pressed flower: only slanted, its skirt, wider than it is high, still stood up where it leaned on a boulder.
        var way = Vector3.ProjectOnPlane(new Vector3(pressed.Value.way.x, 0, pressed.Value.way.y), up).normalized;
        float wide = ((Vector3)m.GetColumn(2)).magnitude, tall = ((Vector3)m.GetColumn(1)).magnitude;
        m.SetColumn(0, up * (wide * Lies));
        m.SetColumn(1, way * tall);
        m.SetColumn(2, Vector3.Cross(up, way) * wide);
    }

    delegate void Change(int plant, ref Matrix4x4 at);
    void Each((Vector2 at, Vector2 right, Vector2 half, Vector2 way) area, bool grow, Change change)
    {
        float far = area.half.magnitude + 1; // the widest fern
        for (int z = Mathf.FloorToInt((area.at.y - far) / Cell); z <= Mathf.FloorToInt((area.at.y + far) / Cell); z++)
            for (int x = Mathf.FloorToInt((area.at.x - far) / Cell); x <= Mathf.FloorToInt((area.at.x + far) / Cell); x++)
            {
                var key = new Vector2Int(x, z);
                if (!cells.TryGetValue(key, out var patch) && grow) patch = Regrow(key);
                if (patch != null) Each(patch, area, change);
            }
    }
    void Each(Patch patch, (Vector2 at, Vector2 right, Vector2 half, Vector2 way) area, Change change)
    {
        for (int k = 0; k < patch.at.Length; k++)
        {
            float spreads = plants[k].lods[0].bounds.extents.x;
            for (int i = 0; i < patch.at[k].Length; i++)
            {
                var off = new Vector2(patch.at[k][i].m03, patch.at[k][i].m23) - area.at;
                float spread = spreads * ((Vector3)patch.at[k][i].GetColumn(2)).magnitude; // rooted beside it, it still hangs over the rim
                if (Mathf.Abs(Vector2.Dot(off, area.right)) < area.half.x + spread && Mathf.Abs(area.right.x * off.y - area.right.y * off.x) < area.half.y + spread) change(k, ref patch.at[k][i]);
            }
        }
    }

    Patch Regrow(Vector2Int key)
    {
        var patch = cells[key] = Grow(key);
        if (patch != null && pressed is { } area) Each(patch, area, Flatten);
        return patch;
    }

    void Pick(int plant, Matrix4x4[] at, Vector3 from)
    {
        const float around = 1.8f; // metres from the root that a plant with its sway never leaves
        for (int i = 0; i < at.Length; i++)
        {
            var root = new Vector3(at[i].m03, at[i].m13, at[i].m23);
            bool seen = true;
            for (int f = 0; f < 4 && seen; f++) seen = frustum[f].GetDistanceToPoint(root) > -around;
            if (!seen) continue;
            int level = Level(plant, (root - from).magnitude), slot = plant * 3 + level;
            if (level == 3) continue;
            if (count[slot] == 1023) Draw(slot);
            batch[slot][count[slot]++] = at[i];
        }
    }

    void Queue(int plant, int lod, Matrix4x4[] at, int many)
    {
        int slot = plant * 3 + lod;
        if (count[slot] + many > 1023) Draw(slot);
        System.Array.Copy(at, 0, batch[slot], count[slot], many);
        count[slot] += many;
    }

    void Draw(int slot)
    {
        if (count[slot] == 0) return;
        var plant = plants[slot / 3];
        var mesh = plant.lods[slot % 3];
        var surfaces = plant.surfaces[slot % 3].list;
        for (int i = 0; i < surfaces.Length; i++)
            Graphics.RenderMeshInstanced(new RenderParams(surfaces[i])
            {
                worldBounds = new Bounds(eye.transform.position, Vector3.one * Reach * 2.5f),
                shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true,
            }, mesh, i, batch[slot], count[slot]);
        count[slot] = 0;
    }

    Patch Grow(Vector2Int key)
    {
        var data = ground.terrainData;
        var origin = ground.transform.position;
        bare ??= new(trodden);
        var rng = new System.Random(key.x * 73856093 ^ key.y * 19349663);
        var wild = new System.Random(key.x * 19349663 ^ key.y * 83492791);
        var thin = new System.Random(key.x * 83492791 ^ key.y * 73856093);
        float R() => (float)rng.NextDouble();
        var lists = new List<Matrix4x4>[plants.Length];
        for (int i = 0; i < lists.Length; i++) lists[i] = new();
        float low = float.MaxValue, top = float.MinValue;
        int across = Mathf.RoundToInt(Cell / Spacing), res = data.alphamapResolution;
        float u0 = (key.x * Cell - origin.x) / data.size.x, v0 = (key.y * Cell - origin.z) / data.size.z, span = Cell / data.size.x;
        if (u0 < 0 || v0 < 0 || u0 + span >= 1 || v0 + span >= 1) return null;
        int px = (int)(u0 * res), pz = (int)(v0 * res), wide = Mathf.Min(Mathf.CeilToInt(span * res) + 1, res - Mathf.Max(px, pz));
        var paint = data.GetAlphamaps(px, pz, wide, wide); // layers: grass, forest, rock, pebble, snow, cliff
        var over = new List<Vector3>(); // x, z and reach of the firs whose needles fall here
        for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
                if (firs.TryGetValue(key + new Vector2Int(i, j), out var near))
                    foreach (var t in near) over.Add(new(origin.x + t.position.x * data.size.x, origin.z + t.position.z * data.size.z, Needles(t)));
        var blocks = new List<Vector4>();
        for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) if (rocks.TryGetValue(key + new Vector2Int(i, j), out var near)) blocks.AddRange(near);
        var wrecks = new List<Vector3>();
        for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) if (fallen.TryGetValue(key + new Vector2Int(i, j), out var near)) wrecks.AddRange(near);
        bool Rim(Vector2Int at) => !bare.Contains(at + Vector2Int.right) || !bare.Contains(at + Vector2Int.left) || !bare.Contains(at + Vector2Int.up) || !bare.Contains(at + Vector2Int.down);
        float Dark(float x, float z, float wider)
        {
            float most = 0;
            foreach (var f in over) most = Mathf.Max(most, Shade(new Vector2(x - f.x, z - f.y).magnitude, f.z * wider));
            return most;
        }
        void Lay(int kind, float u, float v, float turn, Vector3 size, Vector2 lean = default)
        {
            var up = data.GetInterpolatedNormal(u, v);
            float y = data.GetInterpolatedHeight(u, v) + origin.y;
            if (kind >= plants.Length || up.y < (kind < Flowers ? 0.68f : 0.8f) || y < 0.2f) return; // turf holds on 45 degrees: bare from 37 on, the slopes by the hut were a green sheet
            if (up.y < 0.8f) up = (up + Vector3.up).normalized; // there it grows up, not out
            up = (up + new Vector3(lean.x, 0, lean.y)).normalized;
            if (kind is Floor + 4 or Floor + 5 && Physics.CheckSphere(new Vector3(origin.x + u * data.size.x, y + 0.55f, origin.z + v * data.size.z), 0.4f)) return; // a branch that came out through a boulder was a black crack in it
            low = Mathf.Min(low, y); top = Mathf.Max(top, y);
            // Up to 2 % wider than deep tells the shader (Wind.hlsl) that it stands on a carpet of moss and not on needles, so that its foot takes that colour.
            if (kind is 2 or Floor + 11 or >= Floor + 12) size.x *= 1 + 0.02f * Mathf.Clamp01(Moss(new(origin.x + u * data.size.x, y, origin.z + v * data.size.z)) / 0.05f + 0.3f);
            lists[kind].Add(Matrix4x4.TRS(new Vector3(origin.x + u * data.size.x, y, origin.z + v * data.size.z), Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, turn, 0), size));
        }
        bool Worn(float x, float z, int by = 2) // a cushion or a branch is a stride wide: none within a metre of a path, or it hangs over it
        {
            var foot = Vector2Int.FloorToInt(new Vector2(x, z) * 2);
            for (int n = 0; n < 9; n++) if (bare.Contains(foot + new Vector2Int(n % 3 - 1, n / 3 - 1) * by)) return true;
            return false;
        }
        // Three to nine ferns of all ages, the large ones in the middle.
        void Ferns(float x, float z)
        {
            int many = 3 + wild.Next(7);
            float first = 360 * (float)wild.NextDouble();
            for (int n = 0; n < many; n++)
            {
                float turn = first + n * 137.5f, far = 0.62f * Mathf.Sqrt(n) * (0.8f + 0.4f * (float)wild.NextDouble()), age = 1 - n / (many - 0.5f) + 0.3f * ((float)wild.NextDouble() - 0.5f);
                var at = new Vector2(x, z) + far * new Vector2(Mathf.Cos(turn * Mathf.Deg2Rad), Mathf.Sin(turn * Mathf.Deg2Rad));
                float u = (at.x - origin.x) / data.size.x, v = (at.y - origin.z) / data.size.z;
                if (Worn(at.x, at.y) || data.GetInterpolatedHeight(u, v) + origin.y < Dry) continue;
                Lay(age > 0.55f ? (n % 2 == 0 ? Floor + 10 : 3 + wild.Next(2)) : age > 0.25f ? Floor + 9 : Floor + 8, u, v, 360 * (float)wild.NextDouble(), Vector3.one * (0.75f + 0.45f * (float)wild.NextDouble()));
            }
        }
        for (int j = 0; j < across; j++)
            for (int i = 0; i < across; i++)
            {
                float s = (i + R()) / across, t = (j + R()) / across, u = u0 + s * span, v = v0 + t * span;
                int a = Mathf.Min((int)(s * (wide - 1)), wide - 1), b = Mathf.Min((int)(t * (wide - 1)), wide - 1);
                float grass = paint[b, a, 0], forest = Mathf.Max(0, paint[b, a, 1] - 2 * paint[b, a, 3]), roll = R(), pick = R(), turn = R() * 360, size = 0.75f + R() * 0.6f;
                // Grass stands in tussocks with short turf between; each sort of flower keeps to its own places, and a few stones lie half in the ground.
                float wx = origin.x + u * data.size.x + 5000, wz = origin.z + v * data.size.z + 5000;
                float tussock = Mathf.Clamp01((Mathf.PerlinNoise(wx / 11, wz / 11) * 0.55f + Mathf.PerlinNoise(wx / 2.9f, wz / 2.9f) * 0.45f - 0.3f) * 2.4f);
                // Within a metre or so of a path nothing broad: it would hang over it.
                var half = Vector2Int.FloorToInt(new Vector2(wx - 5000, wz - 5000) * 2);
                bool open = !Worn(wx - 5000, wz - 5000);
                // The meadow is closed. Beside paths and out over gravel it breaks up into single tufts, the last ones a few metres from the turf.
                float turf = 0;
                for (int n = 0; n < 9; n++) turf = Mathf.Max(turf, paint[Mathf.Clamp(b + n / 3 - 1, 0, wide - 1), Mathf.Clamp(a + n % 3 - 1, 0, wide - 1), 0]);
                float loose = Mathf.Max(open ? grass : grass * 2, 0.2f * turf), high = 1;
                // Three heights stand in drifts beside one another: short turf, grass to the shin, and grass gone to seed to the knee. The last also where nobody mows or treads: along the wood's edge and round boulders.
                float dark = Dark(wx - 5000, wz - 5000, 1), edge = 0.7f * Dark(wx - 5000, wz - 5000, 1.35f) * (1 - dark), unmown = edge;
                foreach (var r in blocks) unmown = Mathf.Max(unmown, 1 - Mathf.Max(0, new Vector2(wx - 5000 - r.x, wz - 5000 - r.z).magnitude - r.w) / 1.3f);
                float tall = Mathf.Clamp01(0.5f * Mathf.InverseLerp(0.3f, 0.45f, tussock) + 0.5f * Mathf.InverseLerp(0.62f, 0.78f, tussock) + unmown);
                int kind = grass > 0.7f && open ? (tall > 0.35f + 0.4f * roll ? 1 : 0) : roll < loose + forest * 0.3f ? 2 : -1;
                if (kind is 0 or 1) (size, high) = (0.8f + 0.3f * size, Mathf.Lerp(1.3f, 2.7f, tall));
                float rare = R();
                if (grass > 0.45f && plants.Length > Stones)
                {
                    int sort = (int)(pick * 2.999f);
                    if (rare < 0.8f * Mathf.Clamp01((Mathf.PerlinNoise(wx / 17 + sort * 37, wz / 17) - 0.58f) * 5)) 
                    {
                        if (!bare.Contains(half)) Lay(Flowers + sort, u, v, turn, Vector3.one * (0.8f + 0.4f * roll));
                        high *= 0.6f; // where flowers show the grass is short
                    }
                    else if (rare > 0.975f && !bare.Contains(half)) Lay(Stones + (pick < 0.5f ? 0 : 1), u, v, turn, Vector3.one * (0.16f + 0.34f * roll * roll));
                }
                // Little grows on needles. A generator of its own, so that the meadow stays as it was.
                if (dark > 0.05f)
                {
                    // Young firs stand together where the wood lets light in, and nearly none between. Ferns: below.
                    float light = Mathf.Clamp01((Mathf.PerlinNoise(wx / 5.1f + 50, wz / 5.1f) - 0.56f) * 7);
                    if (kind >= 0 && wild.NextDouble() < 0.75f * dark)
                    {
                        // Where the paint is still turf it does not end with the last tall tuft: low, thin ones run on between the needles.
                        if (grass > 0.5f && open && plants.Length > Floor + 11 && roll < 0.7f) Lay(Floor + 11, u, v, turn, new Vector3(1, 0.8f, 1) * (0.4f + 0.5f * pick));
                        kind = -1;
                    }
                    float what = (float)wild.NextDouble(), which = (float)wild.NextDouble(), big = (float)wild.NextDouble();
                    float moss = Moss(new(wx - 5000, data.GetInterpolatedHeight(u, v) + origin.y, wz - 5000));
                    // The painted carpets of moss get a body: cushions inside them and more of them along their ends, small ones beside a path.
                    float sort = Mathf.Repeat(which * 91.7f, 1), swell = Mathf.Repeat(big * 57.3f, 1);
                    if (paint[b, a, 0] >= paint[b, a, 1] && paint[b, a, 1] > 0.3f) moss = Mathf.Max(moss, 0.1f); // there it comes up through the short turf
                    if (plants.Length > Floor + 14 && moss > -0.03f && paint[b, a, 1] > 0.3f && Mathf.Repeat(what * 73.1f, 1) < (moss < 0.08f ? 0.6f : 0.3f) && !Worn(wx - 5000, wz - 5000, 1))
                        Lay(Floor + (open ? 12 + (int)(sort * 2.999f) : 14), u, v, turn, new Vector3(1, 0.8f + 0.5f * pick, 1) * (open ? 0.7f + 0.8f * swell * swell : 0.5f + 0.3f * swell));
                    // Dead boughs lie where the wind threw them down together, and round fallen trunks and stumps: strewn evenly they were neither seen nor right.
                    float heap = Mathf.Clamp01((Mathf.PerlinNoise(wx / 6.7f + 170, wz / 6.7f) - 0.5f) * 6) * dark;
                    foreach (var w in wrecks) heap = Mathf.Max(heap, Mathf.Clamp01(1.6f - (new Vector2(wx - 5000, wz - 5000) - (Vector2)w).magnitude / 2.2f));
                    heap *= 0.85f;
                    bool clear = open && paint[b, a, 0] + paint[b, a, 1] >= 0.6f;
                    if (!clear)
                    {
                        // Feet push the needles to both sides of a path.
                        for (int n = 0; n < 4; n++)
                        {
                            float W() => (float)wild.NextDouble();
                            float x = wx - 5000 + (W() - 0.5f) * Spacing, z = wz - 5000 + (W() - 0.5f) * Spacing;
                            var foot = Vector2Int.FloorToInt(new Vector2(x, z) * 2);
                            bool beside = bare.Contains(foot + Vector2Int.right) || bare.Contains(foot + Vector2Int.left) || bare.Contains(foot + Vector2Int.up) || bare.Contains(foot + Vector2Int.down);
                            if (beside && paint[b, a, 3] < 0.3f && !bare.Contains(foot) && W() < Mathf.Max(2 * dark - 0.5f, 0.7f * paint[b, a, 1])) Lay(Floor + 2, (x - origin.x) / data.size.x, (z - origin.z) / data.size.z, 360 * W(), new Vector3(1, 1.3f, 1) * (0.7f + 0.6f * W()));
                        }
                    }
                    else if (what > 1 - heap) Lay(Floor + 4 + (int)(which * 1.999f), u, v, turn, Vector3.one * (0.6f + 0.7f * big));
                    else if (moss < -0.03f && what < 0.95f * dark && paint[b, a, 1] > paint[b, a, 0]) Lay(Floor + 1 + (int)(which * 2.999f), u, v, turn, Vector3.one * (1 + 1.2f * big));
                    else if (what > 1 - heap - 0.2f * light) Lay(Floor + 6, u, v, turn, Vector3.one * (0.35f + 0.9f * big));
                    // Bilberry and thin grass cover a third of the floor in patches that grow lower and thinner to their ends, most where the boughs end and light comes in.
                    float thick = clear && paint[b, a, 1] > paint[b, a, 0] ? Mathf.Clamp01((0.7f * Mathf.PerlinNoise(wx / 5.3f + 90, wz / 5.3f) + 0.3f * Mathf.PerlinNoise(wx / 1.9f, wz / 1.9f + 90) + 1.1f * dark * (1 - dark) + 0.2f * edge - 0.64f) * 9) : 0;
                    if (thick > 0.25f) // never one alone: a single sprig on bare needles read as some seedling
                        for (int n = 0; n < 2 + 7 * thick; n++)
                        {
                            float W() => (float)wild.NextDouble();
                            Lay(W() < 0.94f ? Floor + 7 : Floor + 11, u + (W() - 0.5f) * 0.85f / data.size.x, v + (W() - 0.5f) * 0.85f / data.size.z, 360 * W(), Vector3.one * (0.5f + 0.55f * thick + 0.6f * W() * W()));
                        }
                }
                // On a path nothing grows; feet have pushed stones to its rim, and a few are trodden in.
                if (kind == 2)
                {
                    // Trodden low beside the path, and there it breaks the path's edge.
                    for (int n = open ? 1 + (int)(5 * grass) : 14; n > 0; n--)
                    {
                        float x = wx - 5000 + ((float)thin.NextDouble() - 0.5f) * Spacing, z = wz - 5000 + ((float)thin.NextDouble() - 0.5f) * Spacing, big = (float)thin.NextDouble();
                        var foot = Vector2Int.FloorToInt(new Vector2(x, z) * 2);
                        if (bare.Contains(foot) && (big > 0.4f || forest > 0.5f || !Rim(foot))) continue; // in a wood the bare earth itself is the way
                        // Those at the very rim hang over the path, and there most of them stand: what grows behind them is hidden from who walks on it.
                        var way = Vector2.zero;
                        if (!open) for (int k = 0; k < 9; k++) if (bare.Contains(foot + new Vector2Int(k % 3 - 1, k / 3 - 1))) way += new Vector2(k % 3 - 1, k / 3 - 1);
                        if (!open && way == Vector2.zero && Mathf.Repeat(big * 7.7f, 1) < 0.7f) continue;
                        Lay(dark > 0.05f || forest > 0.5f ? Floor + 11 : 2, (x - origin.x) / data.size.x, (z - origin.z) / data.size.z, big * 999, new Vector3(1, open ? 1 + 1.1f * tall : bare.Contains(foot) ? 0.7f : 1.1f, 1) * (0.6f + 0.6f * big), bare.Contains(foot) ? default : way.normalized * (0.3f + 0.4f * big));
                    }
                    if (!bare.Contains(half)) continue;
                }
                if (bare.Contains(half))
                {
                    kind = plants.Length > Stones && rare < (Rim(half) ? 0.3f : 0.08f) ? Stones + (pick < 0.5f ? 0 : 1) : -1;
                    size = 0.06f + 0.16f * roll * roll;
                }
                var up = data.GetInterpolatedNormal(u, v);
                if (kind == 1 && pick < 3 * edge && plants.Length > Floor + 11) (kind, high) = (Floor + 11, Mathf.Min(high, 1.5f)); // a pale patch of the meadow in a gap of the wood shone at dusk
                if (kind < 0 || up.y < 0.8f) continue;
                float y = data.GetInterpolatedHeight(u, v) + origin.y;
                if (y < -0.02f) continue;
                low = Mathf.Min(low, y); top = Mathf.Max(top, y);
                lists[kind].Add(Matrix4x4.TRS(new Vector3(origin.x + u * data.size.x, y, origin.z + v * data.size.z),
                    Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, turn, 0), new Vector3(size, size * high * (0.8f + pick * 0.5f), size)));
            }
        if (firs.TryGetValue(key, out var stand))
            foreach (var t in stand)
            {
                float round = Trunk[t.prototypeIndex] * t.widthScale;
                Lay(Floor, t.position.x, t.position.z, t.rotation * Mathf.Rad2Deg, new Vector3(round, Mathf.Lerp(round, 0.6f, 0.4f), round) * 2);
                // Ferns keep to the foot of nearly every second tall trunk.
                float side = 6.283f * (float)wild.NextDouble();
                if (t.prototypeIndex < 2 && wild.NextDouble() < 0.45f) Ferns(origin.x + t.position.x * data.size.x + 1.2f * Mathf.Cos(side), origin.z + t.position.z * data.size.z + 1.2f * Mathf.Sin(side));
            }
        // Needles washed down the slope lie gathered against a stump on its upper side, and a few beside it.
        if (fallen.TryGetValue(key, out var felled))
            foreach (var w in felled)
                for (int n = 0; n < 2 && w.z > 0; n++)
                {
                    var down = data.GetInterpolatedNormal((w.x - origin.x) / data.size.x, (w.y - origin.z) / data.size.z);
                    float lot = Mathf.Repeat(w.x * 7.3f + w.y * 3.1f, 1), way = Mathf.Atan2(-down.z, -down.x) + (n == 0 ? 0 : 1.3f + 2.2f * lot);
                    Lay(Floor + 1 + n, (w.x + 0.42f * w.z * Mathf.Cos(way) - origin.x) / data.size.x, (w.y + 0.42f * w.z * Mathf.Sin(way) - origin.z) / data.size.z, 360 * lot, new Vector3(1, 1.6f, 1) * (n == 0 ? 1.1f : 0.8f) * w.z);
                }
        // No mouth and no foot comes close to a boulder: there the grass stands high and leans on it.
        if (rocks.TryGetValue(key, out var own))
            foreach (var r in own)
                for (int n = 0; n < 6 + 14 * r.w; n++)
                {
                    float way = 6.283f * (float)thin.NextDouble(), far = r.w * (0.7f + 0.5f * (float)thin.NextDouble()), big = (float)thin.NextDouble(), x = r.x + far * Mathf.Cos(way), z = r.z + far * Mathf.Sin(way), u = (x - origin.x) / data.size.x, v = (z - origin.z) / data.size.z;
                    if (paint[Mathf.Clamp((int)((v - v0) / span * (wide - 1)), 0, wide - 1), Mathf.Clamp((int)((u - u0) / span * (wide - 1)), 0, wide - 1), 0] < 0.4f || Worn(x, z) || Dark(x, z, 1) > 0.4f) continue;
                    Lay(2, u, v, 360 * big, new Vector3(1, 1.5f + 0.8f * big, 1) * (0.7f + 0.5f * (float)thin.NextDouble()));
                }
        // And to hollows, where it stays damp.
        float mx = (key.x + (float)wild.NextDouble()) * Cell, mz = (key.y + (float)wild.NextDouble()) * Cell, mu = (mx - origin.x) / data.size.x, mv = (mz - origin.z) / data.size.z, du = 3 / data.size.x, dv = 3 / data.size.z;
        float sunk = (data.GetInterpolatedHeight(mu - du, mv) + data.GetInterpolatedHeight(mu + du, mv) + data.GetInterpolatedHeight(mu, mv - dv) + data.GetInterpolatedHeight(mu, mv + dv)) / 4 - data.GetInterpolatedHeight(mu, mv);
        if (sunk > 0.12f && Dark(mx, mz, 1) > 0.3f) Ferns(mx, mz);
        if (low > top) return null;
        var bounds = new Bounds();
        bounds.SetMinMax(new Vector3(key.x * Cell - 3, low - 1, key.y * Cell - 3), new Vector3((key.x + 1) * Cell + 3, top + 1.5f, (key.y + 1) * Cell + 3));
        foreach (var l in lists) for (int n = l.Count - 1; n > 0; n--) { int m = thin.Next(n + 1); (l[n], l[m]) = (l[m], l[n]); }
        return new Patch { at = System.Array.ConvertAll(lists, l => l.ToArray()), bounds = bounds };
    }
}
