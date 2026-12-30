using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// Rain around the player: what roofs and trees hold off, the falling drops, and the numbers every wet surface reads.
/// Drops are drawn without renderers, so the GPU drawer's list never changes because of them.
[DefaultExecutionOrder(-40)] // after Day
public class Rain : MonoBehaviour
{
    public Terrain ground;
    public Material drops, veil;
    public Renderer puddles;
    public Material puddle;

    /// 0 in the open to 1 fully dry, where the player is. Trees hold off a part.
    public static float Shelter { get; private set; }
    /// What the player stands under, for sound.
    public enum Roof { None, Cloth, Wood }
    public static Roof Above { get; private set; }

    // A map of the ground around the player that wraps around as he walks: x height of whatever the rain hits first, y how much the branches hold off, z what it hits.
    const int Side = 96, PerFrame = 600;
    const float Cell = 0.3f;
    public const float Soil = 0, Stone = 1, Sheet = 2, Water = 3;

    static readonly int MapId = Shader.PropertyToID("_RainMap"), BoatId = Shader.PropertyToID("_RainBoat"), RainId = Shader.PropertyToID("_Rain"), WetId = Shader.PropertyToID("_Wetness"), MoveId = Shader.PropertyToID("_RainMove"), FallId = Shader.PropertyToID("_RainFall"),
        EyeId = Shader.PropertyToID("_RainEye"), SpellId = Shader.PropertyToID("_Spell"), HeightsId = Shader.PropertyToID("_GroundHeights"), PlaceId = Shader.PropertyToID("_GroundPlace"), PaintId = Shader.PropertyToID("_GroundPaint"), EavesId = Shader.PropertyToID("_Eaves"), ColourId = Shader.PropertyToID("_BaseColor");

    Texture2D map;
    Vector4[] cells;
    Vector2Int[] holds; // which place in the world each cell has now
    readonly Vector4[] eaves = new Vector4[64];
    readonly List<int> near = new();
    Thicket woods;
    Transform eye;
    Vector3 moved;
    float time, look, shelter, pooled = -1;
    int next, left;
    static Boat boat;
    MaterialPropertyBlock[] kinds;

    /// Hours by which weather reaches a place after it reached the camp: it travels a kilometre in an hour of the day.
    public static float Late(Vector3 at)
    {
        float a = Wind.Heading * Mathf.Deg2Rad;
        return (at.x * Mathf.Cos(a) + at.z * Mathf.Sin(a) - 1090) / 1000;
    }

    /// 1 under a roof or a rock, 0 under the sky.
    public static float Cover(Vector3 at) => Hits(at, 12, out var hit) && hit.point.y > at.y + 0.2f && hit.collider is not TerrainCollider ? 1 : 0;

    /// What a drop falling onto a place meets first. The player does not count.
    /// Nor does the boat: it moves away from what the map holds, and its collider is a lid over its rails, on which splashes hung in the air.
    static bool Hits(Vector3 at, float above, out RaycastHit hit)
    {
        var from = at + Vector3.up * above;
        for (int i = 0; i < 3 && Physics.Raycast(from, Vector3.down, out hit, above + 60, ~0, QueryTriggerInteraction.Ignore); i++)
        {
            bool player = hit.collider is CharacterController;
            if (!player && !(boat && hit.collider == boat.hull)) return true;
            from = hit.point + Vector3.down * (player ? 1.9f : 0.01f);
        }
        hit = default;
        return false;
    }

    /// Tells the shaders how the ground lies and what it is of (Land.hlsl, Among.hlsl). Day calls it too: pictures taken without playing need it.
    public void Tell()
    {
        Shader.SetGlobalTexture(HeightsId, ground.terrainData.heightmapTexture);
        Shader.SetGlobalTexture(PaintId, ground.terrainData.alphamapTextures[0]);
        var at = ground.transform.position;
        Shader.SetGlobalVector(PlaceId, new Vector4(at.x, at.z, ground.terrainData.size.x, at.y));
    }

    void Awake()
    {
        boat = FindAnyObjectByType<Boat>();
        eye = Camera.main.transform;
        map = new Texture2D(Side, Side, TextureFormat.RGBAFloat, false, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point, name = "Rain map" };
        cells = new Vector4[Side * Side];
        holds = new Vector2Int[cells.Length];
        System.Array.Fill(holds, new Vector2Int(int.MinValue, 0));
        System.Array.Fill(cells, new Vector4(-1000, 0, 0, 0));
        kinds = new MaterialPropertyBlock[4];
        for (int i = 0; i < kinds.Length; i++) { kinds[i] = new MaterialPropertyBlock(); kinds[i].SetFloat("_Kind", i); }
        Shader.SetGlobalTexture(MapId, map);
        Tell();
        Shader.SetGlobalVector(RainId, Vector4.zero);
        Shader.SetGlobalFloat(WetId, 0);
        puddles.enabled = false;
        Shelter = 0; Above = Roof.None;
    }

    void Update()
    {
        var sky = Weather.Now;
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        var p = eye.position;

        Shader.SetGlobalFloat(WetId, sky.Wet);
        Shader.SetGlobalVector(RainId, new Vector4(sky.Rain, sky.Puddles, sky.Drip, sky.Steam));
        Shader.SetGlobalVector(EyeId, new Vector4(p.x, p.y, p.z, Cell * Side / 2));
        Pool(sky.Puddles);
        Veil(sky);

        bool wet = sky.Rain > 0 || sky.Drip > 0.01f || sky.Wet > 0;
        if (!wet) { Shelter = 0; Above = Roof.None; return; }
        Chart(p);
        if ((look -= dt) < 0) { look = 0.2f; Under(p); }
        Shelter = Mathf.MoveTowards(Shelter, shelter, dt * 1.5f);

        // Real rain falls at 6 to 9 m/s, and the wind carries it along nearly as fast as itself.
        float a = Wind.Heading * Mathf.Deg2Rad, push = Wind.Force * (0.35f + 0.5f * Wind.Gust(p));
        var fall = new Vector3(Mathf.Cos(a) * push, -Mathf.Lerp(4.5f, 8, sky.Rain), Mathf.Sin(a) * push);
        time += dt;
        moved += fall * dt;
        Shader.SetGlobalVector(FallId, new Vector4(fall.x, fall.y, fall.z, shelter == 1 ? 1 : 0));
        Shader.SetGlobalVector(MoveId, new Vector4(moved.x, moved.y, moved.z, time));

        var bounds = new Bounds(p, Vector3.one * 4000); // always in sight: a picture tool that draws once and then goes elsewhere had no rain there
        void Draw(int kind, int count)
        {
            if (count > 0) Graphics.RenderPrimitives(new RenderParams(drops) { worldBounds = bounds, matProps = kinds[kind], shadowCastingMode = ShadowCastingMode.Off }, MeshTopology.Triangles, 6, count);
        }
        Draw(0, Mathf.CeilToInt(20000 * sky.Rain));
        Draw(1, Mathf.CeilToInt(3200 * sky.Rain));
        Draw(2, Mathf.CeilToInt(900 * sky.Drip));
        Draw(3, sky.Rain > 0 || sky.Drip > 0.3f ? Edges() * 3 : 0);
    }

    /// The curtain, the far haze of the rain, the steam over the woods and the rainbow: one layer over the picture, only while there is something to see.
    void Veil(Weather.Sky sky)
    {
        var spell = Weather.Near(Day.Clock);
        float since = (float)(Day.Clock - spell.Start);
        bool near = spell.Comes && spell.Strength > 0 && since > -3 && since < spell.Long + 5;
        Shader.SetGlobalVector(SpellId, near ? new Vector4(since, spell.Long, spell.Strength, sky.Steam) : default); // the lake asks too
        if (!near) return;
        Graphics.RenderPrimitives(new RenderParams(veil) { worldBounds = new Bounds(eye.position, Vector3.one * 4000), shadowCastingMode = ShadowCastingMode.Off }, MeshTopology.Triangles, 3);
    }

    void Pool(float full)
    {
        float step = Mathf.Round(full * 50) / 50;
        if (step == pooled) return;
        pooled = step;
        puddles.enabled = step > 0;
        var mud = puddle.GetColor(ColourId);
        mud.a = Mathf.Min(0.8f, 1.5f * step); // the trodden earth showed through one that was two thirds full like through milk glass; at 0.96 a low sun left it black, for level water takes little of that light
        puddle.SetColor(ColourId, mud);
    }

    /// Looks up from the player: how dry he is and under what.
    void Under(Vector3 p)
    {
        Above = Roof.None;
        shelter = Branches(p) * 0.7f;
        if (!Hits(p, 12, out var hit) || hit.point.y < p.y + 0.15f || hit.collider is TerrainCollider) return;
        shelter = 1;
        string name = hit.collider.name;
        Above = name.Contains("tarp") ? Roof.Cloth : name.StartsWith("hut") ? Roof.Wood : Roof.None;
    }

    /// How much of the rain the branches over a place hold off, 0 to 1.
    float Branches(Vector3 p)
    {
        woods ??= FindAnyObjectByType<Wildlife>()?.Woods ?? new Thicket(ground);
        woods.Near(p, 3.4f, near);
        float open = 1;
        foreach (int i in near)
        {
            if (!woods.IsTree(i)) continue;
            var at = woods.At(i);
            float away = new Vector2(at.x - p.x, at.z - p.z).magnitude / (2.7f * woods[i].widthScale);
            open *= 1 - 0.85f * Mathf.Clamp01(1.6f * (1 - away));
        }
        return 1 - open;
    }

    /// Fills in the places that came within reach, a few hundred in a frame.
    void Chart(Vector3 p)
    {
        if (boat) Shader.SetGlobalMatrix(BoatId, boat.transform.localToWorldMatrix); // the splashes in it
        int x0 = Mathf.FloorToInt(p.x / Cell) - Side / 2, z0 = Mathf.FloorToInt(p.z / Cell) - Side / 2;
        int made = 0;
        for (int n = 0; n < cells.Length && made < PerFrame; n++)
        {
            next = (next + 1) % cells.Length;
            int i = next % Side, j = next / Side;
            var place = new Vector2Int(x0 + Wrap(i - x0), z0 + Wrap(j - z0));
            if (holds[next] == place) continue;
            holds[next] = place;
            cells[next] = Meet(new Vector3((place.x + 0.5f) * Cell, p.y, (place.y + 0.5f) * Cell));
            made++;
        }
        if (made == 0) return;
        map.SetPixelData(cells, 0);
        map.Apply(false);
        left = -1;
    }

    static int Wrap(int x) => (x % Side + Side) % Side;

    Vector4 Meet(Vector3 at)
    {
        float land = ground.SampleHeight(at) + ground.transform.position.y;
        bool pond = new Vector2(at.x - Sites.Pond.x, at.z - Sites.Pond.y).sqrMagnitude < 40 * 40;
        float level = pond ? Sites.PondLevel : 0;
        at.y = Mathf.Max(land, level);
        if (Hits(at, 12, out var hit) && hit.collider is not TerrainCollider && hit.point.y > at.y)
            return new Vector4(hit.point.y, Branches(at), hit.collider.name.Contains("tarp") || hit.collider.name.StartsWith("hut") ? Sheet : Stone);
        if (land < level) return new Vector4(level, Branches(at), Water);
        // Pebbles at the water and bare rock on slopes throw drops higher than soil does.
        var data = ground.terrainData;
        var q = at - ground.transform.position;
        bool hard = at.y - level < 1.4f || data.GetSteepness(q.x / data.size.x, q.z / data.size.z) > 36;
        return new Vector4(at.y, Branches(at), hard ? Stone : Soil);
    }

    /// Places along roof edges where water gathers and falls.
    int Edges()
    {
        if (left >= 0) return left;
        left = 0;
        for (int i = 0; i < cells.Length && left < eaves.Length; i++)
        {
            if (cells[i].z != Sheet) continue;
            int x = i % Side, z = i / Side;
            foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int other = Wrap(z + dz) * Side + Wrap(x + dx);
                if (holds[other] != holds[i] + new Vector2Int(dx, dz) || cells[other].x > cells[i].x - 0.35f || cells[other].z == Sheet) continue;
                eaves[left++] = new Vector4((holds[i].x + 0.5f + dx * 0.6f) * Cell, cells[i].x - 0.03f, (holds[i].y + 0.5f + dz * 0.6f) * Cell, cells[other].x);
                break;
            }
        }
        Shader.SetGlobalVectorArray(EavesId, eaves);
        return left;
    }
}
