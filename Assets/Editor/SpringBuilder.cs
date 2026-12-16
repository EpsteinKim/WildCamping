using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;
using static Basins;

/// The hot spring high above the south-east shore: rock with its mineral crust, three waters, what runs between them, stones, snow, and what others have left.
/// Call after StreamBuilder.Add. Sites.Shape has cut the ground roughly before.
public static class SpringBuilder
{
    const string Art = "Assets/Art/Spring/";
    const int Pebble = 3, Snow = 4, Stone = 2, Cliff = 5;

    static bool again;
    static Terrain ground;
    static Transform root;
    static System.Random rng;

    static float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
    static float Y(Vector2 p) => ground.SampleHeight(new Vector3(p.x, 0, p.y)) + ground.transform.position.y;

    public static void Add(GameObject player, Terrain terrain)
    {
        ground = terrain;
        rng = new System.Random(41);
        root = new GameObject("Hot spring").transform;
        Dig();
        Clear();
        Paint();
        var (rock, water, run) = Skins();
        RockModel(rock);
        Waters(water, run);
        Physics.SyncTransforms();
        Stones(rock);
        Physics.SyncTransforms();
        Hung(player);
        Bath(player);

        var spring = root.gameObject.AddComponent<Spring>();
        spring.steam = Asset("steam", "WildCamping/Steam");
        spring.bubble = SoundBuilder.Clip("Spring/bubble"); spring.spill = SoundBuilder.Clip("Spring/spill"); spring.under = SoundBuilder.Clip("Spring/under");
        AssetDatabase.SaveAssets();
        Debug.Log($"SPRING ADDED at {Centre}, {Main.Level} m");
    }

    // ---------------------------------------------------------------- the ground

    const string Before = "Logs/spring/ground_before.bytes";

    static void Dig()
    {
        var data = ground.terrainData;
        float cell = data.size.x / (data.heightmapResolution - 1), half = Landscape.Size / 2;
        int x0 = Mathf.RoundToInt((Centre.x - Reach + half) / cell), z0 = Mathf.RoundToInt((Centre.y - Reach + half) / cell), n = Mathf.CeilToInt(2 * Reach / cell) + 1;
        var h = data.GetHeights(x0, z0, n, n);
        // Dug a second time into the same ground it would sink: Again takes the ground of the last whole build.
        if (again) Buffer.BlockCopy(System.IO.File.ReadAllBytes(Before), 0, h, 0, n * n * 4);
        else
        {
            var raw = new byte[n * n * 4];
            Buffer.BlockCopy(h, 0, raw, 0, raw.Length);
            System.IO.Directory.CreateDirectory("Logs/spring");
            System.IO.File.WriteAllBytes(Before, raw);
        }
        Shape(h, new Vector2(x0 * cell - half, z0 * cell - half), cell);
        data.SetHeights(x0, z0, h);
    }

    /// The ground as it would be without the model over it.
    static float Natural(Vector2 p) => Y(p) + Under((p - Centre).magnitude);

    /// Height of what one sees and stands on.
    static float Seen(Vector2 p)
    {
        float away = (p - Centre).magnitude, natural = Natural(p);
        if (away > Rock) return natural;
        float y = Mathf.Lerp(Basins.Ground(p, natural), natural, Ease(7.5f, 10.5f, away)), off = Out(p);
        // Broken surface, smoother where mineral lies on it and in the water.
        y += ((Noise(p.x / 0.55f, p.y / 0.55f) - 0.5f) * 0.2f + (Noise(p.x / 0.21f, p.y / 0.21f) - 0.5f) * 0.07f) * Mathf.Lerp(0.25f, 1, Ease(0.4f, 2, off)) * Ease(0, 0.5f, Mathf.Abs(off) + 0.15f);
        return y - 0.25f * Ease(11.4f, Rock, away);
    }

    /// Nothing grows on the warm stone, and the lake stays in sight from the water.
    static void Clear()
    {
        var data = ground.terrainData;
        float half = Landscape.Size / 2;
        data.SetTreeInstances(Array.FindAll(data.treeInstances, t =>
        {
            var p = new Vector2(t.position.x * Landscape.Size - half, t.position.z * Landscape.Size - half) - Centre;
            float away = p.magnitude;
            if (away < Rock + 1) return false;
            if (t.prototypeIndex > 2 || away > 260 || Vector2.Dot(p / away, Down) < 0.75f) return true;
            return t.position.y * data.size.y + ground.transform.position.y + 17 * t.heightScale < Main.Level - away * 0.12f;
        }), true);
    }

    static void Paint()
    {
        const float reach = 52;
        var data = ground.terrainData;
        int res = data.alphamapResolution, layers = data.alphamapLayers;
        float cell = Landscape.Size / res, half = Landscape.Size / 2;
        int x0 = (int)((Centre.x - reach + half) / cell), z0 = (int)((Centre.y - reach + half) / cell), n = (int)(2 * reach / cell);
        var paint = data.GetAlphamaps(x0, z0, n, n);
        for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                var p = new Vector2((x0 + x + 0.5f) * cell - half, (z0 + z + 0.5f) * cell - half);
                float away = (p - Centre).magnitude, patch = Noise(p.x / 7, p.y / 7) * 0.65f + Noise(p.x / 2.3f, p.y / 2.3f) * 0.35f, steep = data.GetSteepness((p.x + half) / Landscape.Size, (p.y + half) / Landscape.Size);
                void Put(int layer, float amount)
                {
                    if (amount <= paint[z, x, layer]) return;
                    float keep = (1 - amount) / Mathf.Max(1e-4f, 1 - paint[z, x, layer]);
                    for (int l = 0; l < layers; l++) paint[z, x, l] = l == layer ? amount : paint[z, x, l] * keep;
                }
                float there = Ease(reach, 20, away);
                // Bare rock and scree on the shoulder, old snow in its hollows but not near the warm ground.
                Put(patch > 0.5f ? Stone : Cliff, Ease(reach * 0.8f, 14, away));
                Put(Pebble, 0.8f * there * Ease(0.5f, 0.64f, Noise(p.x / 5 + 40, p.y / 5)) * Ease(38, 28, steep));
                Put(Snow, there * Drifts(p) * Ease(48, 36, steep));
            }
        data.SetAlphamaps(x0, z0, paint);
    }

    /// 0 to 1: where snow has been left lying.
    static float Drifts(Vector2 p) => Ease(0.5f, 0.58f, Noise(p.x / 6 + 11, p.y / 6) * 0.75f + Noise(p.x / 2.1f, p.y / 2.1f + 9) * 0.25f) * Ease(3.5f, 7, Out(p)) * Ease(2, 6, Runs(p, out _, out _));

    // ---------------------------------------------------------------- how it looks

    static Material Asset(string name, string shader) => CampBuilder.Asset("spring_" + name, shader);

    static (Material rock, Material water, Material run) Skins()
    {
        StreamBuilder.finish.Clear();
        Material Water(string name, bool whole)
        {
            var m = StreamBuilder.Make(name, "WildCamping/Spring");
            m.SetFloat("_SurfaceType", 1);
            m.SetFloat("_BlendMode", 0);
            m.SetFloat("_EnableBlendModePreserveSpecularLighting", 0);
            m.SetFloat("_ReceivesSSRTransparent", whole ? 1 : 0);
            // A film that thins out to nothing must not hide the water it runs into.
            m.SetFloat("_TransparentDepthPrepassEnable", whole ? 1 : 0);
            m.SetFloat("_TransparentSortPriority", whole ? 0 : 1);
            m.SetFloat("_Smoothness", 0.95f);
            return m;
        }
        Material water = Water("warm", true), run = Water("warm_run", false);
        var rock = StreamBuilder.Make("warm_rock", "WildCamping/SpringRock");
        foreach (var f in StreamBuilder.finish) f();
        StreamBuilder.finish.Clear();
        foreach (var m in new[] { water, run }) m.SetTexture("_StreamNoise", StreamBuilder.Ripples());
        foreach (var map in new[] { "_GroundNoise", "_GroundShape" }) rock.SetTexture(map, ground.materialTemplate.GetTexture(map));
        foreach (var layer in new[] { "Rock", "Cliff" })
            foreach (var map in new[] { "D", "N", "M" }) rock.SetTexture($"_{layer}{map}", StreamBuilder.Picture($"Assets/Art/Ground/{layer.ToLower()}_{map.ToLower()}.jpg"));
        return (rock, water, run);
    }

    static Material Plain(string name, Color colour, float smoothness, string picture = null, float tile = 0)
    {
        var m = Asset(name, "HDRP/Lit");
        m.SetColor("_BaseColor", colour);
        m.SetFloat("_Smoothness", smoothness);
        if (picture != null)
        {
            m.SetTexture("_BaseColorMap", name is "deadwood" or "crust" ? null : StreamBuilder.Picture(picture + "_d.jpg")); // bleached: only the grain is left
            var importer = (TextureImporter)AssetImporter.GetAtPath(picture + "_n.jpg");
            if (importer.textureType != TextureImporterType.NormalMap) { importer.textureType = TextureImporterType.NormalMap; importer.SaveAndReimport(); }
            m.SetTexture("_NormalMap", StreamBuilder.Picture(picture + "_n.jpg"));
        }
        if (tile > 0) { m.SetFloat("_UVBase", 5); m.SetFloat("_TexWorldScale", 1 / tile); m.SetFloat("_ObjectSpaceUVMapping", 1); }
        HDMaterial.ValidateMaterial(m);
        return m;
    }

    // ---------------------------------------------------------------- rock and water

    static void RockModel(Material skin)
    {
        var part = new GameObject("Rock").transform;
        part.SetParent(root, false);
        StreamBuilder.Shape Sheet(int n)
        {
            var s = new StreamBuilder.Shape();
            var high = new float[n + 2, n + 2];
            float step = 2 * Rock / (n - 1);
            Vector2 At(int x, int z) => Centre + new Vector2(x * step - Rock, z * step - Rock);
            for (int z = 0; z < n + 2; z++) for (int x = 0; x < n + 2; x++) high[z, x] = Seen(At(x - 1, z - 1));
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    var p = At(x, z);
                    float y = high[z + 1, x + 1], off = Out(p), run = Runs(p, out int which, out float t), apron = Apron(p), patch = Noise(p.x / 1.9f + 5, p.y / 1.9f), small = Noise(p.x / 0.5f, p.y / 0.5f + 70);
                    s.points.Add(new Vector3(p.x, y, p.y));
                    float bend = (high[z, x + 1] + high[z + 2, x + 1] + high[z + 1, x] + high[z + 1, x + 2]) / 4 - y;
                    float ends = which == 2 ? Ease(1, 0.55f, t) : 1;
                    float wet = Mathf.Max(Ease(0.32f, 0.05f, off + (small - 0.5f) * 0.25f), Ease(2.1f, 0.9f, run + (small - 0.5f)) * ends, 0.75f * apron * Ease(0.5f, 0.66f, Noise(p.x / 0.8f + 33, p.y / 0.8f)));
                    float crust = Mathf.Max(Ease(1.5f, 0.3f, off + (patch - 0.5f) * 1.2f), apron * 0.95f, Ease(4, 1.4f, run) * ends * 0.9f);
                    float rust = Mathf.Max(Ease(3.4f, 1.5f, run) * Ease(0.3f, 1, run) * ends * 0.9f, Ease(0.75f, 0.12f, off) * (0.35f + 0.6f * patch), apron * Ease(0.4f, 0.7f, patch) * 0.8f);
                    if (off < 0) (crust, rust) = (Mathf.Lerp(1, 0.8f, small), Ease(-0.9f, 0, off) * 0.55f * patch + 0.12f);
                    s.colours.Add(new Color(0, Mathf.Clamp01(0.6f - bend * 5 / Mathf.Max(step / 0.13f, 1)), wet, crust));
                    s.uvs.Add(new Vector2(rust, Drifts(p) * (1 - crust)));
                }
            s.Weave(0, n, n);
            return s;
        }
        Renderer Look(string name, int n)
        {
            var mesh = Sheet(n).Save(name);
            if (mesh.normals.Average(v => v.y) < 0) { mesh.triangles = mesh.triangles.Reverse().ToArray(); mesh.RecalculateNormals(); }
            return StreamBuilder.Put(part, "rock " + name, mesh, skin, false);
        }
        var near = Look("warm_rock", 200);
        near.gameObject.AddComponent<MeshCollider>().sharedMesh = near.GetComponent<MeshFilter>().sharedMesh;
        StreamBuilder.Levels(part, (0.3f, new[] { near }), (0.008f, new[] { Look("warm_rock_far", 60) }));
    }

    static void Waters(Material skin, Material film)
    {
        var part = new GameObject("Water").transform;
        part.SetParent(root, false);
        var looks = new List<Renderer>();
        foreach (var (k, name) in new[] { (Main, "main"), (Source, "source"), (Last, "last") })
        {
            var s = new StreamBuilder.Shape();
            // Up to the edge, and over it as a film on the stone where the rim is as low as the water.
            float[] share = { 0, 0.14f, 0.28f, 0.42f, 0.56f, 0.7f, 0.82f, 0.92f, 1, 1, 1 }, over = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0.07f, 0.15f };
            int rings = share.Length;
            const int around = 72;
            // Where the one above falls in, it is stirred.
            var inlet = name == "main" ? Along(0, 0.97f, out _) : name == "last" ? Along(1, 0.97f, out _) : k.At;
            for (int r = 0; r < rings; r++)
                for (int a = 0; a <= around; a++)
                {
                    var p = Edge(k, a * Mathf.PI * 2 / around, over[r], share[r]);
                    float y = over[r] > 0 ? Mathf.Min(k.Level, Seen(p) + 0.02f) : k.Level;
                    if (Seen(p) > k.Level + 0.01f) y = k.Level;
                    s.points.Add(new Vector3(p.x, y, p.y));
                    s.normals.Add(Vector3.up);
                    var way = p - inlet;
                    float far = way.magnitude;
                    way = far < 0.05f ? Down : way / far;
                    s.tangents.Add(new Vector4(way.x, 0, way.y, 1));
                    s.uvs.Add(p);
                    bool still = name == "source";
                    s.colours.Add(new Color((still ? 0.12f : 0.1f + 0.5f * Ease(1.4f, 0.2f, far)) / 5, still ? 0 : 0.5f * Ease(0.55f, 0.1f, far), 1, r == rings - 1 ? 0 : r == rings - 2 ? 0.5f : 1));
                }
            s.Weave(0, rings, around + 1, true);
            looks.Add(StreamBuilder.Put(part, "water " + name, Up(s.Save("warm_" + name)), skin, false));
        }
        for (int i = 0; i < 3; i++)
        {
            var s = new StreamBuilder.Shape();
            const int across = 9;
            var (from, to, _) = Run(i);
            float long_ = (to - from).magnitude, gone = 0;
            int rows = Mathf.CeilToInt(long_ / 0.07f);
            var line = Enumerable.Range(0, rows + 1).Select(j => { var p = Along(i, j / (float)rows, out float half); return (p, half); }).ToArray();
            float Film(Vector2 p)
            {
                float y = Seen(p);
                foreach (var k in All) if (Out(k, p) < 0.03f && y < k.Level) y = Mathf.Max(y, k.Level - 0.022f);
                return y + 0.028f;
            }
            for (int j = 0; j <= rows; j++)
            {
                var (p, half) = line[j];
                var (a, b) = (line[Mathf.Max(0, j - 1)].p, line[Mathf.Min(rows, j + 1)].p);
                float step = (b - a).magnitude, drop = (Film(a) - Film(b)) / step, t = j / (float)rows;
                var way = (b - a) / step;
                if (j > 0) gone += new Vector2((p - line[j - 1].p).magnitude, Film(line[j - 1].p) - Film(p)).magnitude;
                var along = new Vector3(way.x, -drop, way.y).normalized;
                for (int c = 0; c < across; c++)
                {
                    float q = c / (across - 1f) * 2 - 1, off = q * half;
                    var at = p + new Vector2(way.y, -way.x) * off;
                    s.points.Add(new Vector3(at.x, Film(at) - 0.03f * q * q, at.y));
                    s.tangents.Add(new Vector4(along.x, along.y, along.z, 1));
                    s.uvs.Add(new Vector2(off, gone));
                    float white = Mathf.Clamp01(drop * 0.3f - 0.1f) * (0.45f + 0.8f * Noise(off * 5 + 3, gone * 1.7f)) * (i == 2 ? 0.75f : 1);
                    // It begins and ends at the edges of the waters it joins; drawn over them it would take their colour away.
                    float ends = Ease(-0.03f, 0.1f, Out(i == 0 ? Source : i == 1 ? Main : Last, at)) * (i == 2 ? Ease(1, 0.6f, t) : Ease(-0.12f, 0.03f, Out(i == 0 ? Main : Last, at))) * Ease(1, 0.72f, Mathf.Abs(q) + (Noise(gone * 3, q * 2) - 0.5f) * 0.3f);
                    s.colours.Add(new Color(Mathf.Min(0.5f + drop * 1.6f, 3) / 5, white, 0, ends));
                }
            }
            s.Weave(0, rows + 1, across);
            looks.Add(StreamBuilder.Put(part, "water run " + i, Up(s.Save("warm_run_" + i)), film, false));
        }
        StreamBuilder.Levels(part, (0.035f, looks.ToArray()));
    }

    static Mesh Up(Mesh mesh)
    {
        var t = mesh.triangles;
        var v = mesh.vertices;
        float up = 0;
        for (int i = 0; i < t.Length; i += 3) up += Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]).y;
        if (up > 0) return mesh;
        bool flat = mesh.normals.All(n => n.y > 0.999f);
        mesh.triangles = t.Reverse().ToArray();
        if (!flat) mesh.RecalculateNormals();
        return mesh;
    }

    // ---------------------------------------------------------------- what lies about

    static Vector3 On(Vector2 p) => Physics.Raycast(new Vector3(p.x, Main.Level + 14, p.y), Vector3.down, out var hit, 40, ~(1 << Bather.Water)) ? hit.point : new Vector3(p.x, Seen(p), p.y);

    static readonly List<(int kind, Matrix4x4 at)> laid = new();

    /// A stone sunk into the ground and leaning with it.
    static void Boulder(Vector2 p, float size, float sunk)
    {
        Vector3 up = new(Seen(p - Vector2.right * 0.4f) - Seen(p + Vector2.right * 0.4f), 0.8f, Seen(p - Vector2.up * 0.4f) - Seen(p + Vector2.up * 0.4f));
        var turn = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, up), 0.85f) * Quaternion.Euler(R(-9, 9), R(0, 360), R(-9, 9));
        // By its lowest ground, so that no side of it hangs in the air.
        float low = Seen(p);
        for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; low = Mathf.Min(low, Seen(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * size * 0.4f) + size * 0.12f); }
        int kind = rng.Next(13);
        var at = Matrix4x4.TRS(new Vector3(p.x, low - size * sunk, p.y), turn, new Vector3(size, size * R(0.75f, 1), size * R(0.9f, 1.15f)));
        laid.Add((kind, at));
    }

    static (Mesh mesh, Matrix4x4 turn)[][] shapes;

    /// All stones near the basins as one mesh in the rock's own skin, so that they are pieces of the same mountain.
    static void Stones(Material skin)
    {
        laid.Clear();
        shapes = Enumerable.Range(0, 13).Select(i =>
        {
            var parts = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Cover/rock_{i}.fbx").GetComponentsInChildren<MeshFilter>();
            return new[] { '1', '2' }.Select(l => parts.First(f => f.name[^1] == l)).Select(f => (f.sharedMesh, Matrix4x4.TRS(Vector3.zero, f.transform.rotation, f.transform.lossyScale))).ToArray();
        }).ToArray();
        var middles = new Vector3[13];
        Vector3 Box(int i)
        {
            var points = shapes[i][0].mesh.vertices.Select(v => shapes[i][0].turn.MultiplyPoint3x4(v)).ToArray();
            var box = new Bounds(points[0], Vector3.zero);
            foreach (var v in points) box.Encapsulate(v);
            middles[i] = box.center;
            return box.size;
        }
        var put = new List<(Vector2 at, float size)> { (Step, 0.9f), (Basins.Boots, 0.5f), (Butt, 0.5f), ((Butt + Tip) / 2, 1.2f), (Tip, 0.6f) };
        bool Free(Vector2 p, float size, float water)
        {
            var off = p - Centre;
            float down = Vector2.Dot(off, Down), across = Vector2.Dot(off, Across);
            if (Out(p) < water || Runs(p, out _, out _) < 1.3f + size) return false;
            // Open towards the lake, and a way in from the west.
            if (down > 0.5f && Mathf.Abs(across) < 2.5f + down * 0.9f && size > 0.35f) return false;
            if (across < -3 && Mathf.Abs(down + 1.5f) < 1.6f) return false;
            return put.All(o => (o.at - p).magnitude > (o.size + size) * 0.5f);
        }
        void Scatter(int count, float near, float far, float small, float large, float water, float sunk)
        {
            for (int i = 0, done = 0; i < count * 30 && done < count; i++)
            {
                float a = R(0, Mathf.PI * 2), away = R(near, far), size = Mathf.Lerp(small, large, Mathf.Pow(R(0, 1), 2));
                var p = Centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * away;
                if (!Free(p, size, water + size * 0.5f)) continue;
                put.Add((p, size));
                Boulder(p, size, sunk);
                done++;
            }
        }
        // Blocks that came down from the wall above stand behind it and hold the warmth.
        foreach (var (across, down, size) in new[] { (5.6f, -4.4f, 2.2f), (5.0f, -0.9f, 1.5f), (4.4f, -7.4f, 2.4f), (-0.9f, -6.2f, 1.7f), (0.9f, -7.5f, 1.3f), (-3.4f, -5.4f, 1.1f), (4.9f, 1.2f, 0.9f), (6.4f, 0.6f, 1.2f) })
        {
            var p = Place(across, down);
            put.Add((p, size));
            Boulder(p, size, 0.28f);
        }
        // What carries the branch over the spill.
        var (left, right, height) = Posts();
        // Flat stones that someone has piled up on either side.
        var slabs = Enumerable.Range(0, 13).OrderBy(i => { var b = Box(i); return b.y / Mathf.Max(b.x, b.z); }).Take(4).ToArray();
        foreach (var p in new[] { left, right })
        {
            float y = Seen(p) - 0.08f;
            for (int i = 0; y < height - 0.04f && i < 9; i++)
            {
                int slab = slabs[rng.Next(4)];
                var bulk = Box(slab);
                float wide = Mathf.Lerp(0.62f, 0.27f, i / 5f) * R(0.9f, 1.1f) / Mathf.Max(bulk.x, bulk.z), tall = Mathf.Min(height - y + 0.02f, Mathf.Lerp(0.2f, 0.11f, i / 5f) * R(0.75f, 1.15f)) / bulk.y;
                laid.Add((slab, Matrix4x4.TRS(new Vector3(p.x + R(-0.035f, 0.035f), y + tall * bulk.y * 0.5f, p.y + R(-0.035f, 0.035f)), Quaternion.Euler(R(-5, 5), R(0, 360), R(-5, 5)), new Vector3(wide, tall, wide)) * Matrix4x4.Translate(-middles[slab])));
                y += tall * bulk.y * 0.84f;
            }
            put.Add((p, 0.3f));
        }
        Scatter(12, 3, 10, 0.3f, 0.9f, 0.15f, 0.26f);
        Scatter(46, 2.5f, 11.5f, 0.07f, 0.26f, 0.03f, 0.16f);
        Scatter(26, 11, 22, 0.3f, 1.6f, 2, 0.3f);

        var part = new GameObject("Stones").transform;
        part.SetParent(root, false);
        var looks = new Renderer[2];
        for (int level = 0; level < 2; level++)
        {
            var s = new StreamBuilder.Shape();
            foreach (var (kind, at) in laid)
            {
                var (mesh, turn) = shapes[kind][!slabs.Contains(kind) && at.lossyScale.x < 0.3f ? 1 : level];
                var m = at * turn;
                int first = s.points.Count;
                var (points, normals, t) = (mesh.vertices, mesh.normals, mesh.triangles);
                float tone = Noise(first * 0.37f, 3) * 0.3f;
                for (int v = 0; v < points.Length; v++)
                {
                    var p = m.MultiplyPoint3x4(points[v]);
                    var normal = m.inverse.transpose.MultiplyVector(normals[v]).normalized;
                    var flat = new Vector2(p.x, p.z);
                    float off = Out(flat), over = p.y - Seen(flat), damp = Ease(0.7f, 0.1f, off) * Ease(0.3f, 0.05f, over);
                    s.points.Add(p);
                    s.normals.Add(normal);
                    s.colours.Add(new Color(0, 0.42f + tone + 0.14f * normal.y, damp, 0.75f * Ease(1, 0.1f, off) * Ease(0.4f, 0.02f, over) + 0.3f * Apron(flat) * Ease(0.25f, 0, over)));
                    s.uvs.Add(new Vector2(0.6f * damp, Drifts(flat) * Ease(0.5f, 0.1f, over)));
                }
                bool mirrored = m.determinant < 0;
                for (int f = 0; f < t.Length; f += 3) { s.faces.Add(first + t[f]); s.faces.Add(first + t[f + (mirrored ? 2 : 1)]); s.faces.Add(first + t[f + (mirrored ? 1 : 2)]); }
            }
            looks[level] = StreamBuilder.Put(part, "rock stones", s.Save("warm_stones_" + level), skin, true);
        }
        looks[0].gameObject.AddComponent<MeshCollider>().sharedMesh = looks[0].GetComponent<MeshFilter>().sharedMesh;
        StreamBuilder.Levels(part, (0.3f, new[] { looks[0] }), (0.02f, new[] { looks[1] }));
        Debug.Log($"SPRING stones {laid.Count}, {looks[0].GetComponent<MeshFilter>().sharedMesh.vertexCount} points");
    }

    static (Vector2 left, Vector2 right, float height) Posts()
    {
        var middle = Along(0, 0.5f, out _);
        var (from, to, _) = Run(0);
        var side = new Vector2(to.y - from.y, from.x - to.x).normalized * 0.92f;
        return (middle - side, middle + side, Seen(middle) + 0.6f);
    }

    static Transform Model(string name, Transform parent, params Material[] skins)
    {
        string path = Art + name + ".fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        (importer.materialImportMode, importer.importAnimation) = (ModelImporterMaterialImportMode.ImportStandard, false);
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent);
        go.name = name;
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            r.sharedMaterials = r.sharedMaterials.Select(m => skins.First(k => k.name.EndsWith(m.name.Split('.', ' ')[0], StringComparison.OrdinalIgnoreCase))).ToArray();
        return go.transform;
    }

    static void Hung(GameObject player)
    {
        Material crust = Plain("crust", new Color(0.6f, 0.54f, 0.44f), 0.25f, "Assets/Art/Ground/rock", 0.35f), thread = Plain("string", new Color(0.34f, 0.3f, 0.23f), 0.1f), wood = Plain("deadwood", new Color(0.4f, 0.37f, 0.32f), 0.2f, "Assets/Art/Camp/branch"),
            red = Plain("red", new Color(0.75f, 0.06f, 0.02f), 0.75f), white = Plain("white", new Color(0.85f, 0.84f, 0.8f), 0.75f);
        var (from, to, _) = Run(0);
        var along = (to - from).normalized;
        var (a, b, _) = Posts();
        Vector3 left = On(a) + Vector3.up * 0.02f, right = On(b) + Vector3.up * 0.02f;
        var branch = Model("branch", root, wood);
        branch.SetPositionAndRotation((left + right) / 2, Quaternion.FromToRotation(Vector3.right, (right - left).normalized));
        Physics.SyncTransforms();
        var line = branch.GetComponentInChildren<MeshFilter>();
        Vector3 Under(float x)
        {
            // Just over the wood, where the loop of the string goes round it.
            var near = line.sharedMesh.vertices.Select(v => line.transform.TransformPoint(v)).Where(v => Mathf.Abs(Vector3.Dot(v - branch.position, branch.right) - x) < 0.05f).ToArray();
            return new Vector3(near.Average(v => v.x), near.Average(v => v.y) - 0.018f, near.Average(v => v.z));
        }
        var keep = player.AddComponent<Keepsake>();
        Transform Hang(string name, float x, float yaw, params Material[] skins)
        {
            var t = Model(name, root, skins);
            t.SetPositionAndRotation(Under(x), Quaternion.Euler(0, yaw + Mathf.Atan2(along.x, along.y) * Mathf.Rad2Deg, 0));
            return t;
        }
        keep.spoon = Hang("hung_spoon", -0.2f, 15, crust, thread);
        keep.old = Hang("hung_float_stone", 0.04f, 80, crust, thread);
        keep.old.name = "hung_float_old";
        keep.mine = Hang("hung_float", 0.27f, 30, red, white, thread);
        keep.mineStone = Hang("hung_float_stone", 0.27f, 30, crust, thread);
        keep.knocks = SoundBuilder.Takes("Camp/pick");
        var box = new GameObject("What hangs there").AddComponent<BoxCollider>();
        box.transform.SetParent(root, false);
        box.transform.SetPositionAndRotation(Under(0.04f) + Vector3.down * 0.2f, branch.rotation);
        box.size = new Vector3(0.75f, 0.55f, 0.16f);
        box.gameObject.AddComponent<CampSpot>().kind = CampSpot.Kind.Hung;
    }

    static void Bath(GameObject player)
    {
        Material leather = Plain("boots", Color.white, 1, Art + "boots"), cloth = Plain("trousers", new Color(0.1f, 0.12f, 0.15f), 0.35f, "Assets/Art/Hands/cloth"), skin = Plain("skin", new Color(0.56f, 0.36f, 0.26f), 0.55f);
        leather.SetTexture("_MaskMap", Linear(Art + "boots_m.png"));
        HDMaterial.ValidateMaterial(leather);
        var bather = player.AddComponent<Bather>();
        bather.boots = Model("boots", root, leather);
        bather.boots.SetPositionAndRotation(On(Basins.Boots), Quaternion.Euler(0, Facing + 70, 0));
        bather.legs = Model("legs", root, cloth, skin);
        foreach (var r in bather.legs.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // The rod lies on whatever is highest under it.
        var (butt, tip) = (Butt, Tip);
        Vector3 low = On(butt), high = On(tip);
        float raise = 0;
        for (int i = 0; i <= 26; i++) raise = Mathf.Max(raise, On(Vector2.Lerp(butt, tip, i / 26f)).y - Mathf.Lerp(low.y, high.y, i / 26f));
        bather.rest = new Pose(low + Vector3.up * (raise + 0.012f), Quaternion.LookRotation(high - low));
        bather.plops = SoundBuilder.Takes("Fishing/plop"); bather.drips = SoundBuilder.Takes("Fishing/nibble"); bather.knocks = SoundBuilder.Takes("Camp/log"); bather.cloths = SoundBuilder.Takes("Camp/sit");

        // Its surface can be looked at, and feet go through it.
        var surface = new GameObject("Warm water") { layer = Bather.Water };
        surface.transform.SetParent(root, false);
        surface.AddComponent<MeshCollider>().sharedMesh = root.GetComponentsInChildren<MeshFilter>().First(f => f.name == "water main").sharedMesh;
        surface.AddComponent<CampSpot>().kind = CampSpot.Kind.Bath;
        player.GetComponent<CharacterController>().excludeLayers |= 1 << Bather.Water;
    }

    static Texture2D Linear(string path)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.sRGBTexture = false;
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        return StreamBuilder.Picture(path);
    }

    // ---------------------------------------------------------------- trying it out

    /// The world with the spring in it, as WorldBuilder.Build makes it once it calls Add itself, and a player for Tools/check_spring.sh.
    public static void Try()
    {
        WorldBuilder.Build();
        Again();
    }

    /// Only the spring anew, in the saved scene.
    public static void Again()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var player = GameObject.Find("Player");
        if (GameObject.Find("Hot spring") is { } old) { Object.DestroyImmediate(old); again = true; }
        foreach (var chore in new Component[] { player.GetComponent<Bather>(), player.GetComponent<Keepsake>() }) if (chore) Object.DestroyImmediate(chore);
        Add(player, GameObject.Find("Ground").GetComponent<Terrain>());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Builder.Mac();
    }
}
