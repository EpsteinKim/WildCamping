using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

/// Gives both terrains their look: the Ground shader with masks, snow, scree and alpine rock in the paint, and a backdrop that meets the map's edge.
/// Call right after Forest.Plant, before builders that paint the ground themselves.
public static class GroundBuilder
{
    const string Art = "Assets/Art/Ground/", World = "Assets/World/";
    const float Far = 16384;
    /// Degrees. On steeper ground loose stones and fallen wood would roll away.
    public const float StonesUpTo = 35;
    const float PondShore = 34; // all of its waterline lies within

    public static void Add(GameObject player, Terrain ground)
    {
        var data = ground.terrainData;
        foreach (var layer in data.terrainLayers) Mask(layer);
        Retouch(data, false);
        var noise = Clouds(); // once: making it again deletes the one the first ground holds
        Dress(ground, "Ground", false, noise);
        MeadowBuilder.Add(ground);

        var backdrop = GameObject.Find("Distant mountains").GetComponent<Terrain>();
        var wide = backdrop.terrainData;
        wide.heightmapResolution = 2049;
        wide.alphamapResolution = 2048;
        wide.size = new Vector3(Far, Landscape.Height, Far); // the resolution changes it
        wide.SetHeights(0, 0, Backdrop(data));
        Retouch(wide, true);
        Dress(backdrop, "Distant mountains", true, noise);
        backdrop.heightmapPixelError = 3;
        AssetDatabase.SaveAssets();
        Debug.Log("GROUND DRESSED");
    }

    /// Call after every builder that changes heights. Doubles the height grid: rounds the waterline and the high rock, and the ground between by a few centimetres.
    public static void Refine(Terrain ground)
    {
        var data = ground.terrainData;
        int n = data.heightmapResolution, m = (n - 1) * 2 + 1;
        float cell = data.size.x / (m - 1);
        var h = data.GetHeights(0, 0, n, n);
        var fine = new float[m, m];
        // Through the samples in one direction, half way: a curve or a straight line.
        static float Curve(float a, float b, float c, float d) => (9 * (b + c) - a - d) / 16;
        Parallel.For(0, m, j =>
        {
            for (int i = 0; i < m; i++)
            {
                int x = i / 2, z = j / 2;
                float At(int dx, int dz) => h[Mathf.Clamp(z + dz, 0, n - 1), Mathf.Clamp(x + dx, 0, n - 1)];
                bool ox = i % 2 == 1, oz = j % 2 == 1;
                float Row(int dz) => ox ? Curve(At(-1, dz), At(0, dz), At(1, dz), At(2, dz)) : At(0, dz);
                float straight = ox && oz ? (At(0, 0) + At(1, 0) + At(0, 1) + At(1, 1)) / 4 : ox ? (At(0, 0) + At(1, 0)) / 2 : oz ? (At(0, 0) + At(0, 1)) / 2 : At(0, 0);
                float round = oz ? Curve(Row(-1), Row(0), Row(1), Row(2)) : Row(0);
                float y = straight * Landscape.Height + Landscape.Bottom, px = i * cell, pz = j * cell;
                float pond = new Vector2(px - Landscape.Size / 2 - Sites.Pond.x, pz - Landscape.Size / 2 - Sites.Pond.y).magnitude;
                float shore = 1 - Mathf.SmoothStep(0, 1, (Mathf.Abs(pond < PondShore ? y - Sites.PondLevel : y) - 1) / 1.5f), high = Mathf.SmoothStep(0, 1, (y - 480) / 80);
                y = Mathf.Lerp(straight, round, Mathf.Max(shore, high)) * Landscape.Height + Landscape.Bottom;
                // Elsewhere things already stand on the ground, so it is rounded by no more than their feet hide.
                y += (1 - Mathf.Max(shore, high)) * Mathf.Clamp((round - straight) * Landscape.Height, -0.04f, 0.04f);
                // Small coves and bars along the waterline.
                y += shore * ((Mathf.PerlinNoise(px / 6.3f + 40, pz / 6.3f + 40) - 0.5f) * 0.22f + (Mathf.PerlinNoise(px / 2.3f + 90, pz / 2.3f + 90) - 0.5f) * 0.08f);
                fine[j, i] = (y - Landscape.Bottom) / Landscape.Height;
            }
        });
        var size = data.size;
        data.heightmapResolution = m;
        data.size = size; // the resolution changes it
        data.SetHeights(0, 0, fine);
        // Only now is the ground as steep as it will be.
        data.SetTreeInstances(System.Array.FindAll(data.treeInstances, t => t.prototypeIndex < 3 || data.GetSteepness(t.position.x, t.position.z) <= StonesUpTo), true);
        AssetDatabase.SaveAssets();
        Debug.Log("GROUND REFINED");
    }

    static void Mask(TerrainLayer layer)
    {
        string name = layer.name;
        foreach (var end in new[] { "_d.jpg", "_n.jpg", "_m.jpg" })
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Art + name + end);
            importer.anisoLevel = 6;
            if (end == "_m.jpg") importer.sRGBTexture = false;
            if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        }
        layer.maskMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + name + "_m.jpg");
        EditorUtility.SetDirty(layer);
    }

    /// The cliff that lies on far rock (Tools/make_crag.py) and the stones fallen from it (Tools/make_scree.py): four measures each, no colour.
    static Texture2D Measures(string name)
    {
        string path = Art + name + ".png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        (importer.sRGBTexture, importer.anisoLevel, importer.maxTextureSize, importer.textureCompression) = (false, 6, 2048, TextureImporterCompression.CompressedHQ);
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void Dress(Terrain terrain, string name, bool canopy, Texture2D noise)
    {
        var m = terrain.materialTemplate;
        m.shader = Shader.Find("WildCamping/Ground");
        m.EnableKeyword("_MASKMAP");
        m.SetTexture("_GroundNoise", noise);
        m.SetTexture("_GroundShape", Openness(terrain.terrainData, name));
        m.SetTexture("_GroundCrag", Measures("crag"));
        m.SetTexture("_GroundScree", Measures("scree"));
        m.SetFloat("_Canopy", canopy ? 1 : 0);
        m.SetVector("_Pond", new Vector4(Sites.Pond.x, Sites.Pond.y, canopy ? 0 : PondShore, Sites.PondLevel));
        EditorUtility.SetDirty(m);
        // The far, flattened copy of the ground is what made distant mountains look like clay.
        terrain.basemapDistance = 20000;
    }

    /// Mountains around the map. Near its edge they bend to the height the map really has there; inside they lie out of sight below it.
    static float[,] Backdrop(TerrainData map)
    {
        const int n = 2049, mid = 1024, edge = 256;
        const float cell = Far / (n - 1);
        var h = WorldBuilder.Worn(n, Far, 900_000, 11, 60);
        var real = map.GetHeights(0, 0, map.heightmapResolution, map.heightmapResolution);
        int per = (map.heightmapResolution - 1) / (2 * edge);
        float Real(int i, int j) => real[(j + edge) * per, (i + edge) * per];
        var raw = (float[,])h.Clone();
        for (int j = -mid; j <= mid; j++)
            for (int i = -mid; i <= mid; i++)
            {
                int ci = Mathf.Clamp(i, -edge, edge), cj = Mathf.Clamp(j, -edge, edge), inside = edge - Mathf.Max(Mathf.Abs(i), Mathf.Abs(j));
                if (inside > 0) { h[j + mid, i + mid] = Mathf.Max(0, Real(i, j) - (inside == 1 ? 6 : 150) / Landscape.Height); continue; }
                float off = new Vector2(i - ci, j - cj).magnitude * cell;
                h[j + mid, i + mid] += (Real(ci, cj) - raw[cj + mid, ci + mid]) * Mathf.SmoothStep(1, 0, off / 420);
            }
        return h;
    }

    /// Repaints what lies high: snow by height, slope, wind and hollows, broken rock under walls, bare rock above the woods.
    static void Retouch(TerrainData data, bool everything)
    {
        int n = data.heightmapResolution, res = data.alphamapResolution;
        float size = data.size.x, cell = size / (n - 1);
        var h = data.GetHeights(0, 0, n, n);
        var smooth = Landscape.Blur(h, Mathf.RoundToInt(40 / cell));
        var paint = data.GetAlphamaps(0, 0, res, res);
        var fallen = everything ? null : Fallen(h, cell);
        float[,] about = null; // how much of the 24 m round each sample is covered
        if (fallen != null)
        {
            about = new float[n, n];
            for (int k = 0; k < n * n; k++) about[k / n, k % n] = Mathf.Min(1, fallen[k]);
            about = Landscape.Blur(about, Mathf.RoundToInt(12 / cell));
        }
        var strewn = new float[res, res];
        float wind = Wind.Heading * Mathf.Deg2Rad;
        float windX = Mathf.Cos(wind), windZ = Mathf.Sin(wind);
        float Up(int x, int z) => h[Mathf.Clamp(z, 0, n - 1), Mathf.Clamp(x, 0, n - 1)] * Landscape.Height + Landscape.Bottom;
        Vector2 Rise(int x, int z) => new Vector2(Up(x + 1, z) - Up(x - 1, z), Up(x, z + 1) - Up(x, z - 1)) / (2 * cell);
        float Soft(float from, float to, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, x));

        Parallel.For(0, res, j =>
        {
            for (int i = 0; i < res; i++)
            {
                int x = Mathf.RoundToInt(i * (n - 1f) / (res - 1)), z = Mathf.RoundToInt(j * (n - 1f) / (res - 1));
                float y = Up(x, z), wx = x * cell - size / 2 + Landscape.Size / 2, wz = z * cell - size / 2 + Landscape.Size / 2;
                var rise = Rise(x, z);
                float slope = rise.magnitude, patch = Mathf.PerlinNoise(wx / 60 + 900, wz / 60 + 900) * 0.6f + Mathf.PerlinNoise(wx / 13 + 300, wz / 13 + 300) * 0.4f;
                var down = slope > 0.01f ? -rise / slope : Vector2.zero;

                // Fallen stone lies below walls, thinning out with the distance.
                float scree = 0, chute = 0;
                if (slope > 0.25f && slope < 1.05f)
                {
                    float ux = x, uz = z, wall = 90;
                    for (float way = 0; way < 90; way += Mathf.Max(cell, 6))
                    {
                        var r = Rise((int)ux, (int)uz);
                        float m = r.magnitude;
                        if (m < 0.1f) break;
                        if (m > 0.85f) wall = Mathf.Min(wall, way);
                        ux += r.x / m * Mathf.Max(1, 6 / cell); uz += r.y / m * Mathf.Max(1, 6 / cell);
                        if (Up((int)ux, (int)uz) - y > 14) scree = Mathf.Max(scree, Soft(1.15f, 1.6f, m) * (1 - way / 110));
                    }
                    scree *= Soft(0.25f, 0.45f, slope) * Soft(1.05f, 0.85f, slope) * Mathf.Clamp01(0.5f + patch);
                    // A fan hangs together with the wall it came from: between the two the stones lie in tongues, where they went down. Only paint, or the paths would run elsewhere.
                    if (about != null && wall < 80)
                        for (float way = 8; way <= 64; way += 8)
                        {
                            int dx = Mathf.Clamp(x + Mathf.RoundToInt(down.x * way / cell), 0, n - 1), dz = Mathf.Clamp(z + Mathf.RoundToInt(down.y * way / cell), 0, n - 1);
                            chute = Mathf.Max(chute, about[dz, dx] - way / 130);
                        }
                }

                // The fans do not end in a line: tongues of stone run down into the turf and turf comes up between them, as the same runs give them their shades.
                if (about != null && Mathf.Max(about[z, x], chute) > 0.02f)
                {
                    float run = 0;
                    for (int k = -4; k < 4; k++) run += Mathf.PerlinNoise((wx + down.x * k * 6) / 8 + 500, (wz + down.y * k * 6) / 8 + 500) - 0.5f;
                    run *= 0.5f;
                    scree = Mathf.Max(scree, Soft(0.08f, 0.92f, about[z, x] + run * 1.5f)); // over some twenty metres; Ground.hlsl makes groups and then single stones of the shares
                    chute = Soft(0.15f, 0.85f, chute + run * 1.4f);
                    runs[z * n + x] = Mathf.Clamp01(runs[z * n + x] + run);
                }

                // Wind strips the side it meets and drops the snow behind ridges and in hollows; the sun eats the south side.
                float hollow = smooth[z, x] * Landscape.Height + Landscape.Bottom - y;
                float line = 590 + (patch - 0.5f) * 130 - Mathf.Clamp(hollow * 5, -110, 130) + down.y * -100 - (down.x * windX + down.y * windZ) * 45;
                // It slides off steep rock, but fills the gullies between the ribs.
                float snow = Soft(line - 70, line + 130, y) * (1 - 0.85f * Soft(0.95f, 1.75f, slope - Mathf.Clamp(hollow * 0.02f, 0, 0.5f)));

                strewn[j, i] = scree;
                scree = Mathf.Max(scree, chute);
                float mine = everything ? 1 : Mathf.Max(Soft(260, 330, y), scree);
                if (mine <= 0) continue;
                float left = 1;
                float Take(float amount) { float t = left * Mathf.Clamp01(amount); left -= t; return t; }
                float white = Take(snow), shore = Take((0.9f + patch * 1.3f - y) / 0.6f), stones = Take(scree);
                float rock = Take(Mathf.Max((slope - 0.62f - patch * 0.25f) / 0.2f, Soft(430, 640, y + (patch - 0.5f) * 160)));
                float strata = Soft(0.35f, 0.65f, Mathf.PerlinNoise(wx / 210 + 70, wz / 210 + 70) * 0.6f + Mathf.PerlinNoise(wx / 37, y / 23 + wz / 90) * 0.4f);
                float woods;
                if (everything)
                {
                    // Where Forest would have planted.
                    float wood = Mathf.PerlinNoise(wx / 190 + 40, wz / 190 + 40) * 0.7f + Mathf.PerlinNoise(wx / 45 + 90, wz / 45 + 90) * 0.3f;
                    woods = Take((wood - 0.42f) / 0.1f * Mathf.Clamp01((430 + wood * 120 - y) / 100) * Soft(0.75f, 0.6f, slope));
                }
                else woods = Take((patch - 0.5f) / 0.15f);
                void Put(int layer, float amount) => paint[j, i, layer] = Mathf.Lerp(paint[j, i, layer], amount, mine);
                Put(4, white); Put(3, shore + stones); Put(2, rock * (1 - strata)); Put(5, rock * strata); Put(1, woods); Put(0, left);
            }
        });
        data.SetAlphamaps(0, 0, paint);
        // Stones fill the hollows they come to lie in: left open, they stood in the fans as round black holes.
        if (fallen != null)
        {
            var level = Landscape.Blur(h, Mathf.RoundToInt(8 / cell));
            Parallel.For(0, n, z =>
            {
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector2(x * cell - size / 2, z * cell - size / 2);
                    float off = Mathf.Min((p - Sites.Foot).magnitude, (p - Sites.Pond).magnitude, (p - Basins.Centre).magnitude + 10); // the climb begins on the ground as it was, and pond and spring keep their shores
                    h[z, x] += Mathf.Max(0, level[z, x] - h[z, x]) * Soft(16, 8, (p - new Vector2(1495, -311)).magnitude); // a nook in the rock that looked like a hole from the way to the spring
                    h[z, x] += Mathf.Clamp(level[z, x] - h[z, x], 0, 3 / Landscape.Height) * Soft(0.2f, 0.7f, strewn[z * (res - 1) / (n - 1), x * (res - 1) / (n - 1)]) * Soft(40, 70, off);
                }
            });
            // Ribs and runnels down the fans, a metre or two high and some thirty metres apart: what comes down follows the last. Smooth, they lay in the light like a painted sheet, and from the meadow no stone on them throws a shadow one can see.
            float Even(int x, int z) => level[Mathf.Clamp(z, 0, n - 1), Mathf.Clamp(x, 0, n - 1)] * Landscape.Height;
            Parallel.For(1, n - 1, z =>
            {
                for (int x = 1; x < n - 1; x++)
                {
                    float up = Up(x, z), share = Soft(0.15f, 0.6f, about[z, x]) * Soft(720, 640, up);
                    if (share <= 0) continue;
                    var p = new Vector2(x * cell - size / 2, z * cell - size / 2);
                    float off = Mathf.Min((p - Sites.Foot).magnitude, (p - Sites.Pond).magnitude, (p - Basins.Centre).magnitude + 10);
                    var fall = new Vector2(Even(x - 1, z) - Even(x + 1, z), Even(x, z - 1) - Even(x, z + 1)) / (2 * cell);
                    share *= Soft(40, 70, off) * Soft(0.2f, 0.4f, fall.magnitude);
                    if (share <= 0) continue;
                    fall.Normalize();
                    float rib = 0;
                    for (int k = -5; k <= 5; k++) rib += Mathf.PerlinNoise((p.x + fall.x * k * 9) / 21 + 700, (p.y + fall.y * k * 9) / 21 + 700) - 0.5f;
                    h[z, x] += Mathf.Clamp(rib * 1.5f, -1.8f, 1.8f) * share / Landscape.Height;
                }
            });
            data.SetHeights(0, 0, h);
        }
        // No tree takes root where stones still come down.
        if (fallen == null) return;
        var stands = new List<TreeInstance>(System.Array.FindAll(data.treeInstances, t => t.prototypeIndex > 2 || fallen[Mathf.RoundToInt(t.position.z * (n - 1)) * n + Mathf.RoundToInt(t.position.x * (n - 1))] < 0.7f));
        // The largest blocks roll furthest: they lie thick along the foot of the fans, a few beyond it in the turf, single ones on them. Without them the stones were a layer painted on the slope.
        // Only where one comes near: within 380 m of the lines from the camp to where the ways lead.
        var goals = Land.Small ? new[] { Sites.Bay, Brook.Foot } : new[] { Sites.Bay, Sites.Pass, Sites.Pond, Sites.Hut, new Vector2(1495, -311), new Vector2(1137, -417) };
        bool Seen(Vector2 p) { var camp = new Vector2(1036, 52); return System.Array.Exists(goals, g => { var way = g - camp; return (camp + way * Mathf.Clamp01(Vector2.Dot(p - camp, way) / way.sqrMagnitude) - p).sqrMagnitude < 380 * 380; }); }
        var dice = new System.Random(43);
        float Any(float a, float b) => a + (b - a) * (float)dice.NextDouble();
        var found = new List<(bool foot, float die, TreeInstance stone)>();
        // Those that nobody sees from the ways are left out: what they cost lies along the edges of the fans instead.
        var eyes = new List<Vector3>();
        foreach (var g in goals) for (float t = 0; t <= 1; t += 60 / (g - new Vector2(1036, 52)).magnitude) { var e = Vector2.Lerp(new Vector2(1036, 52), g, t); eyes.Add(new Vector3(e.x, Up(Mathf.RoundToInt((e.x + size / 2) / cell), Mathf.RoundToInt((e.y + size / 2) / cell)) + 1.7f, e.y)); }
        bool Shown(Vector3 top) => eyes.Exists(e =>
        {
            float far = (top - e).magnitude;
            if (far > 380) return false;
            for (float m = 12; m < far - 6; m += 8) { var at = Vector3.Lerp(e, top, m / far); if (Up(Mathf.RoundToInt((at.x + size / 2) / cell), Mathf.RoundToInt((at.z + size / 2) / cell)) > at.y) return false; }
            return true;
        });
        for (float wz = -size / 2 + 40; wz < size / 2 - 40; wz += 4)
            for (float wx = -size / 2 + 40; wx < size / 2 - 40; wx += 4)
            {
                int x = Mathf.RoundToInt((wx + size / 2) / cell), z = Mathf.RoundToInt((wz + size / 2) / cell);
                var rise = Rise(x, z);
                float slope = rise.magnitude;
                if (slope is < 0.06f or > 0.7f || Up(x, z) is < 20 or > 700 || !Seen(new Vector2(wx, wz))) continue;
                float Stones(float up) { var at = rise / slope * (up / cell); return strewn[Mathf.RoundToInt((z + at.y) / (n - 1) * (res - 1)), Mathf.RoundToInt((x + at.x) / (n - 1) * (res - 1))]; }
                float here = Stones(0), above = Stones(12);
                bool foot = above > 0.4f && Stones(-9) < 0.45f;
                bool edge = !foot && here is > 0.2f and < 0.7f;
                if (Any(0, 1) > (foot ? 0.85f : edge ? 0.45f : here > 0.6f ? 0.1f : above > 0.05f && here < 0.3f && Stones(25) > 0.4f ? 0.08f : 0)) continue;
                float big = edge ? 0.18f + Mathf.Pow(Any(0, 1), 2) * 0.35f : foot ? 0.3f + Mathf.Pow(Any(0, 1), 2) * 1.1f : 0.2f + Mathf.Pow(Any(0, 1), 2.5f) * 0.7f; // the models are three metres long
                if (!Shown(new Vector3(wx, Up(x, z) + big, wz))) continue;
                found.Add((foot, Any(0, 1), new TreeInstance { position = new Vector3((x + Any(-2, 2)) / (n - 1), 0, (z + Any(-2, 2)) / (n - 1)), prototypeIndex = 5 + dice.Next(13), rotation = Any(0, 6.28f), widthScale = big, heightScale = big * Any(0.8f, 1.1f), color = Color.white, lightmapColor = new Color32(255, 255, 255, Trees.Block) }));
            }
        const int Most = 3322; // as many as before
        found.Sort((a, b) => a.foot != b.foot ? b.foot.CompareTo(a.foot) : a.die.CompareTo(b.die));
        int all = found.Count, blocks = Mathf.Min(Most, all);
        for (int i = 0; i < blocks; i++) stands.Add(found[i].stone);
        data.SetTreeInstances(stands.ToArray(), true);
        Debug.Log($"GROUND {blocks} of {all} blocks along the feet of the fans");
    }

    /// How deep the stones lie, in metres, that have come down from steep rock. Each takes the steepest way over those before it and stays where nothing drops as steeply as they can lie:
    /// so they come together in the gullies and spread in fans at their mouths.
    static float[] Fallen(float[,] h, float cell)
    {
        // What came down in one go from one place is of one stone, lighter or darker than the last: it lies in tongues that run down the fans.
        const int Goes = 14;
        const float Lies = 0.5f, Falls = 1.25f, Thick = 0.5f; // the rise on which they stay, the rise from which they fall, and what one adds to its cell
        int n = h.GetLength(0), stones = 0, deep = 0;
        var y = new float[n * n];
        for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) y[j * n + i] = h[j, i] * Landscape.Height + Landscape.Bottom;
        var (lies, bare) = (new float[n * n], (float[])y.Clone());
        runs = new float[n * n]; System.Array.Fill(runs, 0.5f);
        uint dice = 1;
        float Any() { dice ^= dice << 13; dice ^= dice >> 17; dice ^= dice << 5; return (dice & 0xffffff) / 16777216f; }
        var ways = new[] { -n - 1, -n, -n + 1, -1, 1, n - 1, n, n + 1 };
        for (int k = 0; k < n * n; k++)
        {
            int at = (2 + (int)(Any() * (n - 4))) * n + 2 + (int)(Any() * (n - 4));
            float gx = (bare[at + 1] - bare[at - 1]) / (2 * cell), gz = (bare[at + n] - bare[at - n]) / (2 * cell);
            if (gx * gx + gz * gz < Falls * Falls || bare[at] < 20) continue;
            stones++;
            float tone = Mathf.PerlinNoise(at % n * cell / 45 + k / (n * n / Goes) * 31.7f, at / n * cell / 45 + 0.5f);
            tone = Mathf.Clamp01(0.5f + (tone - 0.5f) * 2.6f);
            for (int step = 0; step < 900; step++)
            {
                float most = Lies; int next = 0;
                foreach (int way in ways)
                {
                    float drop = (y[at] - y[at + way]) / (way is 1 or -1 || way == n || way == -n ? cell : cell * 1.414f) * (0.85f + 0.3f * Any());
                    if (drop > most) (most, next) = (drop, way);
                }
                if (next == 0) { lies[at] += Thick; y[at] += Thick; break; }
                at += next; runs[at] += (tone - runs[at]) * 0.4f;
                if (at % n < 2 || at % n > n - 3 || at / n < 2 || at / n > n - 3) break;
            }
        }
        foreach (float d in lies) if (d > 0.5f) deep++;
        float covered = deep * cell * cell / 10000;
        Debug.Log($"GROUND fallen stones {stones}, {covered:0} ha");
        if (covered is < 20 or > 250) Debug.LogError("GROUND the fans have run away or are gone");
        return lies;
    }

    static float[] runs; // from Fallen, one for each height sample

    static Texture2D Openness(TerrainData data, string name)
    {
        const int n = 2048;
        int from = data.heightmapResolution;
        float cell = data.size.x / (from - 1);
        var h = data.GetHeights(0, 0, from, from);
        var bytes = new byte[2 * n * n];
        float[] reach = { 12, 40, 140 }, weight = { 0.5f, 0.9f, 1.1f };
        var shade = new float[n * n];
        for (int k = 0; k < reach.Length; k++)
        {
            int radius = Mathf.Max(1, Mathf.RoundToInt(reach[k] / cell));
            var mean = Landscape.Blur(h, radius);
            float scale = weight[k] * Landscape.Height / (radius * cell);
            Parallel.For(0, n, z => { for (int x = 0; x < n; x++) shade[z * n + x] += Mathf.Max(0, mean[z, x] - h[z, x]) * scale; });
        }
        for (int i = 0; i < shade.Length; i++) (bytes[2 * i], bytes[2 * i + 1]) = ((byte)(255 * Mathf.Clamp01(1 - shade[i])), runs == null ? (byte)128 : (byte)(255 * runs[i / n * from + i % n]));
        runs = null; // the mountains far off have none
        return Save(name + " shape", n, TextureFormat.RG16, TextureWrapMode.Clamp, t => t.SetPixelData(bytes, 0));
    }

    /// Four unrelated cloudy patterns that repeat.
    static Texture2D Clouds()
    {
        // Made anew it left every material that already held it without: all loose stones had lost their lichen, moss and weathering. To change the patterns, move the file away.
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(World + "Ground noise.asset") is { } kept) return kept;
        const int n = 512;
        var pixels = new Color32[n * n];
        static float Hash(int x, int y, int seed)
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177;
            h = (h ^ (h >> 16)) * 2246822519;
            return (h ^ (h >> 15)) / (float)uint.MaxValue;
        }
        Parallel.For(0, n, y =>
        {
            for (int x = 0; x < n; x++)
            {
                byte One(int seed)
                {
                    float sum = 0, amp = 0.5f;
                    for (int wrap = 4; wrap <= 128; wrap *= 2, amp *= 0.55f)
                    {
                        float u = (float)x * wrap / n, v = (float)y * wrap / n;
                        int i = (int)u, j = (int)v;
                        u = Mathf.SmoothStep(0, 1, u - i); v = Mathf.SmoothStep(0, 1, v - j);
                        float At(int a, int b) => Hash((i + a) % wrap, (j + b) % wrap, seed * 64 + wrap) - 0.5f;
                        sum += amp * Mathf.Lerp(Mathf.Lerp(At(0, 0), At(1, 0), u), Mathf.Lerp(At(0, 1), At(1, 1), u), v);
                    }
                    return (byte)(255 * Mathf.Clamp01(0.5f + sum * 1.5f));
                }
                pixels[y * n + x] = new Color32(One(1), One(2), One(3), One(4));
            }
        });
        return Save("Ground noise", n, TextureFormat.RGBA32, TextureWrapMode.Repeat, t => t.SetPixels32(pixels));
    }

    static Texture2D Save(string name, int n, TextureFormat format, TextureWrapMode wrap, System.Action<Texture2D> fill)
    {
        var made = new Texture2D(n, n, format, true, true) { wrapMode = wrap, filterMode = FilterMode.Trilinear };
        fill(made);
        made.Apply();
        AssetDatabase.CreateAsset(made, World + name + ".asset");
        return made;
    }
}
