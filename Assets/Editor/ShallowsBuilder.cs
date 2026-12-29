using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Places in the lake where a fish would hold: shelves with a lip, reeds, lilies and weed, sunken wood and hollow rocks.
/// Call after BoatBuilder.Add, which makes the island, and before MapBuilder.Add.
public static class ShallowsBuilder
{
    const string Art = "Assets/Art/Shallows/", Places = "Assets/Art/Places/", World = "Assets/World/";
    const int Litter = 1, Pebble = 3, Rocks = 5; // paint, and the first of the terrain's thirteen stones

    [System.Flags] enum Grows { None = 0, Reeds = 1, Sedge = 2, Lilies = 4, Pondweed = 8, Weed = 16 }

    /// A stretch of shore. `shelf`: metres of water over a ledge that is built there, 0 leaves the bed alone; `lip`: how far from the middle the ledge ends.
    class Bed { public Vector2 at; public float reach, shelf, lip; public Grows grows; }

    static readonly Bed[] Beds =
    {
        // The cove south of the camp, in sight of the first cast: reeds and lilies on a wide ledge with a dark lip.
        new() { at = new(1000, -10), lip = 30, shelf = 0.75f },
        new() { at = new(1020, -12), reach = 27, grows = Grows.Reeds | Grows.Sedge | Grows.Lilies | Grows.Weed },
        // On the way to the bay, a ledge with weed in clear water.
        new() { at = new(1040, 215), lip = 21, reach = 19, shelf = 0.6f, grows = Grows.Pondweed | Grows.Weed | Grows.Sedge },
        // Among the drowned firs: the quiet north shore, and weed on the floor between the trunks.
        new() { at = Land.Small ? new(1038, 192) : new(957, 382), reach = Land.Small ? 14 : 25, grows = Grows.Reeds | Grows.Lilies | Grows.Pondweed },
        new() { at = Land.Small ? new(1024, 166) : new(1026, 350), reach = 14, grows = Grows.Sedge | Grows.Pondweed },
        new() { at = Land.Small ? new(984, 160) : new(985, 350), reach = 34, grows = Grows.Weed },
        // South along the shore.
        new() { at = new(938, -76), reach = 17, grows = Grows.Reeds | Grows.Sedge },
        // Bays that only a walk or the boat leads to.
        new() { at = new(758, -210), reach = 42, grows = Grows.Reeds | Grows.Sedge | Grows.Lilies | Grows.Pondweed | Grows.Weed },
        new() { at = new(-105, 110), reach = 42, grows = Grows.Reeds | Grows.Lilies | Grows.Weed },
        new() { at = new(58, -122), reach = 40, grows = Grows.Reeds | Grows.Sedge | Grows.Pondweed },
    };
    /// Sunken trees: about where the butt lies on the shore, degrees off the straight way into the lake, and size.
    static readonly (Vector2 at, float skew, float size)[] Trunks =
    {
        (Land.Small ? new(925, -64) : new(985, -42), 25, 1.1f), (new(1046, 172), -20, 1), (new(944, 390), 15, 0.9f), (new(1028, 322), -30, 1.1f), (new(893, -74), 10, 1.2f), (new(782, -212), 20, 1), (new(-115, 85), 0, 1.2f),
    };
    /// Hollow rocks: about where, on the shore. The bed is dug out before them.
    static readonly Vector2[] Hollows = { new(995, 103), new(900, 368), new(851, -171) };

    static Terrain ground;
    static System.Random rng;
    static Vector2 camp, landing, isle;
    static readonly List<Shallows.Stand> stands = new();
    static readonly List<Shallows.Haunt> haunts = new();

    static float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
    static float Y(Vector2 p) => ground.SampleHeight(new Vector3(p.x, 0, p.y)) + ground.transform.position.y;
    static float Soft(float from, float to, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, x));
    static float Cloud(Vector2 p, float size, float seed) => Mathf.PerlinNoise(p.x / size + 500 + seed, p.y / size + 700 - seed);
    static Vector2 Flat(Vector3 p) => new(p.x, p.z);

    public static void Add(GameObject player, Terrain terrain)
    {
        ground = terrain;
        rng = new System.Random(41);
        stands.Clear(); haunts.Clear();
        var boat = Object.FindAnyObjectByType<Boat>();
        (camp, landing, isle) = (Flat(player.transform.position), Flat(boat.home.position), Flat(boat.isle.position));

        Shape();
        Paint();
        var root = new GameObject("Shallows").transform;
        // The drowned firs that stand in the bay hold fish as the fallen ones do.
        foreach (var fir in Object.FindObjectsByType<LODGroup>().Where(g => g.name.StartsWith("dead_fir"))) haunts.Add(new Shallows.Haunt { kind = Shallows.Holds.Timber, from = Flat(fir.transform.position), to = Flat(fir.transform.position), reach = 1.5f });
        foreach (var t in Trunks) { var at = Edge(t.at); var way = Fall(at); Sink(root, at, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg + t.skew, t.size); }
        foreach (var at in Hollows) Hollow(root, Edge(at));
        foreach (var bed in Beds.Where(b => b.reach > 0)) Sow(bed);

        var s = root.gameObject.AddComponent<Shallows>();
        s.player = player.transform;
        s.plants = Plants();
        (s.stands, s.haunts) = (stands.ToArray(), haunts.ToArray());
        s.rustles = SoundBuilder.Takes("Water/reed");
        Calm(stands);
        AssetDatabase.SaveAssets();
        Debug.Log($"SHALLOWS ADDED {stands.Count} stands ({string.Join(" ", s.plants.Select((p, k) => p.kind + ":" + stands.Count(t => t.plant == k)))}), {haunts.Count} haunts, way to the island {(Clear(landing, isle) ? "open" : "BLOCKED")}");
    }

    /// Models and materials of all that grows; TreeCheck puts them on a saved world as well.
    public static Shallows.Plant[] Plants()
    {
        var reeds = Look("shallows_reeds", null);
        var pads = Look("shallows_pads", "_WATER_PAD");
        var weeds = Look("shallows_weed", "_WATER_WEED");
        return new[]
        {
            Plant("reed_0", Shallows.Kind.Reed, reeds, Look("shallows_reed_0", null, "reed_0_card.png"), 13, 42, 700), Plant("reed_1", Shallows.Kind.Reed, reeds, Look("shallows_reed_1", null, "reed_1_card.png"), 13, 42, 700),
            Plant("sedge_0", Shallows.Kind.Sedge, reeds, reeds, 8, 24, 150), Plant("sedge_1", Shallows.Kind.Sedge, reeds, reeds, 8, 24, 150),
            Plant("lily_0", Shallows.Kind.Lily, pads, pads, 9, 30, 260), Plant("lily_1", Shallows.Kind.Lily, pads, pads, 9, 30, 260),
            Plant("pondweed_0", Shallows.Kind.Pondweed, pads, pads, 7, 22, 140),
            Plant("weed_0", Shallows.Kind.Weed, weeds, weeds, 7, 18, 55), Plant("weed_1", Shallows.Kind.Weed, weeds, weeds, 7, 18, 55),
        };
    }

    /// Downhill, which is out into the lake.
    static Vector2 Fall(Vector2 p)
    {
        const float d = 3;
        return new Vector2(Y(p - Vector2.right * d) - Y(p + Vector2.right * d), Y(p - Vector2.up * d) - Y(p + Vector2.up * d)).normalized;
    }

    /// The waterline nearest to a place, down or up the slope.
    static Vector2 Edge(Vector2 p)
    {
        for (int i = 0; i < 400 && Mathf.Abs(Y(p)) > 0.05f; i++) p += Fall(p) * (Y(p) > 0 ? 0.15f : -0.15f);
        return p;
    }

    /// Water that has to stay open: before the camp, about both landings, and the way between them.
    static bool Open(Vector2 p, float margin = 0)
    {
        float Way(Vector2 a, Vector2 b) { float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude); return (p - Vector2.Lerp(a, b, t)).magnitude; }
        if (BoulderBuilder.Heaps.Any(h => (p - h).magnitude < 8 + margin)) return true; // the mandarins' rocks
        return (p - camp).magnitude < 26 + margin || (p - landing).magnitude < 16 + margin || (p - isle).magnitude < 18 + margin || Way(landing, isle) < 9 + margin;
    }

    static bool Clear(Vector2 a, Vector2 b)
    {
        for (float t = 0.04f; t < 0.96f; t += 0.002f)
        {
            var p = Vector2.Lerp(a, b, t);
            if (stands.Any(s => (Flat(s.at) - p).sqrMagnitude < 16) || Y(p) > -0.25f) return false;
        }
        return true;
    }

    // ---------------------------------------------------------------- the bed of the lake

    static void Shape()
    {
        var data = ground.terrainData;
        int n = data.heightmapResolution;
        float cell = data.size.x / (n - 1), half = Landscape.Size / 2;
        foreach (var b in Beds.Where(b => b.shelf > 0))
        {
            float reach = b.lip + 14;
            int x0 = Mathf.RoundToInt((b.at.x - reach + half) / cell), z0 = Mathf.RoundToInt((b.at.y - reach + half) / cell), w = Mathf.RoundToInt(2 * reach / cell);
            var h = data.GetHeights(x0, z0, w, w);
            for (int j = 0; j < w; j++)
                for (int i = 0; i < w; i++)
                {
                    var p = new Vector2((x0 + i) * cell - half, (z0 + j) * cell - half);
                    float y = h[j, i] * Landscape.Height + Landscape.Bottom;
                    // Shallow enough for its pale stones to show against the dark beyond. A lake's ledge is neither level nor straight: hollows, and a lip that comes and goes.
                    float shelf = -b.shelf + (Cloud(p, 9, 3) - 0.5f) * 0.7f, off = (p - b.at).magnitude + (Cloud(p, 11, 9) - 0.5f) * 11;
                    if (y >= shelf || BoulderBuilder.Heaps.Any(o => (p - o).magnitude < 7)) continue;
                    h[j, i] = (Mathf.Lerp(shelf, y, Soft(b.lip - 2, b.lip + 4, off)) - Landscape.Bottom) / Landscape.Height;
                }
            data.SetHeights(x0, z0, h);
            Lip(b);
        }
        foreach (var near in Hollows)
        {
            Vector2 at = Edge(near), fall = Fall(at), side = new(fall.y, -fall.x);
            const float reach = 36;
            int x0 = Mathf.RoundToInt((at.x - reach + half) / cell), z0 = Mathf.RoundToInt((at.y - reach + half) / cell), w = Mathf.RoundToInt(2 * reach / cell);
            var h = data.GetHeights(x0, z0, w, w);
            for (int j = 0; j < w; j++)
                for (int i = 0; i < w; i++)
                {
                    var p = new Vector2((x0 + i) * cell - half, (z0 + j) * cell - half);
                    float y = h[j, i] * Landscape.Height + Landscape.Bottom, along = Vector2.Dot(p - at, fall), aside = Mathf.Abs(Vector2.Dot(p - at, side)) + (Cloud(p, 6, 13) - 0.5f) * 5;
                    float deep = Mathf.Max(-(along - 0.4f) * 0.85f, -7) + (Cloud(p, 4, 17) - 0.5f) * 0.8f;
                    if (along < 0.4f || deep > y) continue;
                    h[j, i] = (Mathf.Lerp(y, deep, Soft(15, 6, aside) * Soft(34, 22, along)) - Landscape.Bottom) / Landscape.Height;
                }
            data.SetHeights(x0, z0, h);
        }
    }

    /// Notes where the ledge breaks off, so that the question knows the drop.
    static void Lip(Bed b)
    {
        Vector2? last = null;
        for (int a = 0; a <= 360; a += 12)
        {
            var way = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
            float d = b.lip - 8;
            while (d < b.lip + 10 && Y(b.at + way * d) > -b.shelf - 1.2f) d += 0.5f;
            var p = b.at + way * d;
            bool falls = d < b.lip + 10 && Y(p) < -b.shelf - 0.9f && Y(b.at + way * (d - 5)) < -0.3f && Y(b.at + way * (d + 4)) < Y(p) - 1;
            if (falls && last is Vector2 from) haunts.Add(new Shallows.Haunt { kind = Shallows.Holds.Edge, from = from, to = p, reach = 1.5f });
            last = falls ? p : null;
        }
    }

    /// Mud and dead leaves where plants stand, clean pebbles on the open part of a ledge.
    static void Paint()
    {
        var data = ground.terrainData;
        int res = data.alphamapResolution, layers = data.alphamapLayers;
        float cell = Landscape.Size / res, half = Landscape.Size / 2;
        foreach (var b in Beds.Where(b => b.reach > 0))
        {
            float reach = b.reach + 8;
            int x0 = (int)((b.at.x - reach + half) / cell), z0 = (int)((b.at.y - reach + half) / cell), w = (int)(2 * reach / cell);
            var paint = data.GetAlphamaps(x0, z0, w, w);
            for (int j = 0; j < w; j++)
                for (int i = 0; i < w; i++)
                {
                    var p = new Vector2((x0 + i + 0.5f) * cell - half, (z0 + j + 0.5f) * cell - half);
                    float y = Y(p);
                    if (y > 0.25f) continue;
                    float mud = Soft(b.reach + 6, b.reach - 4, (p - b.at).magnitude) * Soft(0.25f, 0, y) * Soft(0.3f, 0.5f, Cloud(p, 7, 21) + 0.12f);
                    for (int l = 0; l < layers; l++) paint[j, i, l] *= 1 - mud;
                    paint[j, i, Litter] += mud;
                }
            data.SetAlphamaps(x0, z0, paint);
        }
    }

    // ---------------------------------------------------------------- what grows

    static void Sow(Bed b)
    {
        const float step = 0.62f;
        bool Has(Grows g) => (b.grows & g) != 0;
        for (float z = -b.reach; z <= b.reach; z += step)
            for (float x = -b.reach; x <= b.reach; x += step)
            {
                var p = b.at + new Vector2(x + R(-0.3f, 0.3f), z + R(-0.3f, 0.3f));
                float off = (p - b.at).magnitude / b.reach, roll = R(0, 1), y = Y(p);
                if (off > 1 || y > 0.75f || y < -3.2f || Open(p)) continue;
                // Thins out to its ends, with lanes that a line fits through.
                float rim = Soft(1, 0.65f, off), lane = Soft(0.43f, 0.6f, Cloud(p, 9, 31)), thick = rim * lane * Mathf.Lerp(0.25f, 1, Soft(0.35f, 0.65f, Cloud(p, 3, 12)));
                float patch = Cloud(p, 6, 55), other = Cloud(p, 7, 77);
                if (Has(Grows.Reeds) && y < 0.12f && y > -0.75f - 0.35f * patch && roll < thick * 0.72f) { Put(0 + rng.Next(2), p, y, R(0.85f, 1.15f), R(0.72f, 1.02f) * Mathf.Lerp(0.8f, 1, Soft(0.15f, -0.4f, y))); continue; }
                if (Has(Grows.Sedge) && y > -0.22f && y < 0.6f && roll < thick * 0.5f) { Put(2 + rng.Next(2), p, y, R(0.7f, 1.2f), R(0.7f, 1.15f)); continue; }
                if (Has(Grows.Lilies) && y < -0.55f && y > -1.75f && roll < rim * Soft(0.5f, 0.62f, patch) * 0.42f) { Put(4 + rng.Next(2), p, 0, R(0.8f, 1.15f), 1); continue; }
                if (Has(Grows.Pondweed) && y < -0.7f && y > -2.1f && roll < rim * Soft(0.52f, 0.66f, other) * 0.36f) { Put(6, p, 0, R(0.8f, 1.2f), 1); if (y < -1) Put(7 + rng.Next(2), p, y, 1.1f, Mathf.Min(1.5f, -y - 0.15f)); continue; }
                if (Has(Grows.Weed) && y < -0.65f && roll < rim * Soft(0.42f, 0.6f, Cloud(p, 5, 99)) * 0.5f) Put(7 + rng.Next(2), p, y, R(0.9f, 1.5f), Mathf.Min(R(0.5f, 1.3f), -y - 0.3f));
            }
    }

    static void Put(int plant, Vector2 p, float y, float wide, float high) =>
        stands.Add(new Shallows.Stand { plant = plant, at = new Vector3(p.x, y, p.y), yaw = R(0, 360), wide = wide, high = high });

    static Shallows.Plant Plant(string name, Shallows.Kind kind, Material near, Material far, params float[] until)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(Art + name + ".fbx");
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.importAnimation = false;
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        var lods = new Mesh[3];
        foreach (var f in AssetDatabase.LoadAssetAtPath<GameObject>(Art + name + ".fbx").GetComponentsInChildren<MeshFilter>()) lods[f.name[^1] - '0'] = f.sharedMesh;
        return new Shallows.Plant { kind = kind, lods = lods, near = near, far = far, until = until };
    }

    static Material Look(string name, string moves, string picture = "shallows_d.png")
    {
        bool card = picture != "shallows_d.png";
        var m = Forest.Surface(name, picture, card ? null : "shallows_n.jpg", true, Art, "WildCamping/Shallows");
        foreach (var k in new[] { "_WATER_PAD", "_WATER_WEED" }) if (k == moves) m.EnableKeyword(k); else m.DisableKeyword(k);
        m.SetFloat("_Smoothness", moves == "_WATER_PAD" ? 0.3f : 0.25f);
        m.SetColor("_BaseColor", moves == "_WATER_WEED" ? new Color(0.8f, 0.83f, 0.5f) : name.StartsWith("shallows_reed") ? new Color(0.76f, 0.82f, 0.84f) : new Color(0.82f, 0.82f, 0.74f)); // in photographs of reeds 0.87 as much red as green and 0.70 as much blue
        m.SetFloat("_Thickness", 0.7f); // under the open sky, as grass (SkyShare.hlsl): as needles they got a wood's light
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------------------------------------------------------------- wood and stone

    static GameObject Model(string file, Transform root, string material, params float[] until)
    {
        var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Places + file + ".fbx"), root);
        go.name = file;
        if (go.TryGetComponent<LODGroup>(out var auto)) Object.DestroyImmediate(auto);
        var parts = go.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.Contains("_LOD")).OrderBy(r => r.name).ToArray();
        var skin = AssetDatabase.LoadAssetAtPath<Material>(World + material + ".mat");
        foreach (var r in parts) r.sharedMaterials = r.sharedMaterials.Select(_ => skin).ToArray();
        LiesBuilder.Shaded(go, parts, until);
        return go;
    }

    /// A dead fir that fell into the lake: its butt by the shore, its crown down the slope into the dark.
    static void Sink(Transform root, Vector2 at, float yaw, float size)
    {
        const float tall = 9;
        var way = new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
        var end = at + way * tall * size;
        var from = new Vector3(at.x, Y(at) + 0.12f, at.y);
        var to = new Vector3(end.x, Mathf.Max(Y(end) + 0.7f, -5), end.y);
        var tree = Model("dead_fir_" + rng.Next(3), root, "deadwood", 0.5f, 0.2f, 0.004f);
        tree.transform.SetPositionAndRotation(from, Quaternion.FromToRotation(Vector3.up, to - from) * Quaternion.Euler(0, R(0, 360), 0));
        tree.transform.localScale = new Vector3(1.9f, size, 1.9f);
        var trunk = tree.AddComponent<CapsuleCollider>();
        (trunk.radius, trunk.height, trunk.center) = (0.14f, 9, Vector3.up * 4.5f);
        haunts.Add(new Shallows.Haunt { kind = Shallows.Holds.Timber, from = at, to = end, reach = 1.5f });
        LiesBuilder.Soaked(tree, $"shallows_fallen_{haunts.Count}"); // wet and dark under the water, grey above
    }

    /// A great block that leans out over deep water on two others, with a dark room under it. The smaller ones are the terrain's own stones, so whoever asks those finds them too.
    static void Hollow(Transform root, Vector2 at)
    {
        var fall = Fall(at);
        var side = new Vector2(fall.y, -fall.x);
        Stone(root, at + fall * 1.9f, -0.3f, 2.8f, fall, 14).name = "rock leaning out"; // StoneBed leaves it up there
        Foot(Stone(root, at - side * 2.3f + fall * 1.1f, -0.75f, 2.2f, fall, 5));
        Foot(Stone(root, at + side * 2.4f + fall * 1.5f, -0.7f, 1.9f, fall, 8));
        // The room under it opens on the lake only: without a block at the back one saw light through under it from the shore.
        // As broad as the block itself, or that stood on it like a mushroom on its stalk.
        Foot(Stone(root, at - fall * 0.4f, -0.05f, 2.5f, fall, 5));
        var data = ground.terrainData;
        var trees = data.treeInstances.ToList();
        for (int i = 0; i < 9; i++)
        {
            var p = at + fall * R(1.5f, 7.5f) + side * R(-5.5f, 5.5f);
            float big = R(0.55f, 1.3f);
            trees.Add(new TreeInstance { position = new Vector3(p.x / Landscape.Size + 0.5f, 0, p.y / Landscape.Size + 0.5f), prototypeIndex = Rocks + rng.Next(13), rotation = R(0, 6.28f), widthScale = big, heightScale = big * R(0.8f, 1.1f), color = Color.white, lightmapColor = Color.white });
        }
        data.SetTreeInstances(trees.ToArray(), true);
        haunts.Add(new Shallows.Haunt { kind = Shallows.Holds.Stones, from = at - side * 3 + fall * 3, to = at + side * 3 + fall * 3, reach = 3 });
    }

    /// Draws a stone out down to the bed, its top as it was: the bed is dug out before these, and they hung metres over it.
    static void Foot(GameObject stone)
    {
        stone.name = "rock under it";
        var box = stone.GetComponentInChildren<MeshRenderer>().bounds;
        float bed = Enumerable.Range(0, 9).Min(i => Y(Flat(box.center) + 0.3f * new Vector2(box.size.x * (i % 3 - 1), box.size.z * (i / 3 - 1)))), longer = (box.max.y - bed + 1) / box.size.y; // its box is wider than the stone
        if (longer <= 1) return;
        var t = stone.transform;
        t.localScale = new Vector3(t.localScale.x, t.localScale.y * longer, t.localScale.z);
        t.position += Vector3.down * ((box.max.y - t.position.y) * (longer - 1));
    }

    static GameObject Stone(Transform root, Vector2 p, float y, float size, Vector2 fall, float lean)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(World + "rock_" + rng.Next(6) + "_look.prefab"), root);
        go.transform.SetPositionAndRotation(new Vector3(p.x, y - 0.1f * size, p.y), Quaternion.AngleAxis(lean, new Vector3(fall.y, 0, -fall.x)) * Quaternion.Euler(0, R(0, 360), 0));
        go.transform.localScale = new Vector3(size, size * R(0.75f, 0.95f), size);
        return go;
    }

    // ---------------------------------------------------------------- still water

    /// Plants take the waves out of the water. The lake reads how much from a picture of itself, so beds show as smooth patches from afar and leaves lie still on them.
    /// LiesBuilder calls it again with its own stands added.
    public static void Calm(List<Shallows.Stand> stands)
    {
        if (stands.Count == 0) return;
        const int n = 512; // HDRP reads it back every frame, so no larger
        var box = new Bounds(stands[0].at, Vector3.zero);
        foreach (var s in stands) box.Encapsulate(s.at);
        var middle = Flat(box.center);
        float size = Mathf.Max(box.size.x, box.size.z) + 120, pixel = size / n; // the rim stays white, and the rest of the lake takes its colour from there
        var still = new float[n, n];
        foreach (var s in stands)
        {
            float i = (s.at.x - middle.x + size / 2) / pixel - 0.5f, j = (s.at.z - middle.y + size / 2) / pixel - 0.5f, reach = 6 / pixel + 1;
            for (int b = Mathf.CeilToInt(j - reach); b <= j + reach; b++)
                for (int a = Mathf.CeilToInt(i - reach); a <= i + reach; a++)
                    still[b, a] = Mathf.Max(still[b, a], Soft(reach, reach * 0.4f, new Vector2(a - i, b - j).magnitude));
        }
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(World + "shallows_calm.asset");
        if (!t) AssetDatabase.CreateAsset(t = new Texture2D(n, n, TextureFormat.RGBA32, false, true), World + "shallows_calm.asset");
        t.wrapMode = TextureWrapMode.Clamp;
        var c = new Color[n * n];
        for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) c[j * n + i] = Color.Lerp(Color.white, new Color(0.12f, 0.1f, 0.35f, 1), still[j, i]);
        t.SetPixels(c); t.Apply(false);
        EditorUtility.SetDirty(t);
        var lake = GameObject.Find("Lake").GetComponent<WaterSurface>();
        (lake.waterMask, lake.waterMaskExtent, lake.waterMaskOffset) = (t, Vector2.one * size, middle);
        EditorUtility.SetDirty(lake);
    }
}
