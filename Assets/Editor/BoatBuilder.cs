using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// The rowing boat on the camp's shore and the island in the lake.
/// Call after WallBuilder.Add: the island is cut into the refined ground, and its bed joins the Bivouacs.
public static class BoatBuilder
{
    const string Art = "Assets/Art/Boat/", Places = "Assets/Art/Places/", World = "Assets/World/";
    const int Grass = 0, Litter = 1, Rock = 2, Pebble = 3, Cliff = 5;

    static readonly Vector2 Landing = new Vector2(0.94f, 0.34f).normalized; // towards the camp, in the lee of the wind
    static Vector2 Ring => Island.Centre + new Vector2(4.5f, 3.5f);

    static Terrain ground;
    static System.Random rng;
    static float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
    static float Y(float x, float z) => ground.SampleHeight(new Vector3(x, 0, z)) + ground.transform.position.y;
    static Vector3 On(Vector2 p, float up = 0) => new(p.x, Y(p.x, p.y) + up, p.y);
    static float Soft(float from, float to, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, x));

    public static void Add(GameObject player, Terrain terrain)
    {
        ground = terrain;
        rng = new System.Random(23);
        Shape();
        var root = new GameObject("Island").transform;
        Paint();
        Dress(root);
        var note = Camp(root, player);
        Launch(player);
        Debug.Log($"BOAT ADDED island {On(Island.Centre).y:0.0} m high, ring {On(Ring)}, note {note}");
    }

    // ---------------------------------------------------------------- the island

    /// Height of the island at metres from its middle; far below the water it runs down to the bed.
    static float Height(float dx, float dz)
    {
        float wx = dx + (Mathf.PerlinNoise(dx / 9 + 50, dz / 9 + 50) - 0.5f) * 9, wz = dz + (Mathf.PerlinNoise(dx / 9 + 80, dz / 9 + 20) - 0.5f) * 9;
        float far = new Vector2(wx / 25, wz / 18).magnitude, out_ = (far - 1) * 20;
        float crag = Mathf.PerlinNoise(dx / 5 + 9, dz / 5 + 3) * 0.7f + Mathf.PerlinNoise(dx / 2.1f + 4, dz / 2.1f + 8) * 0.3f;
        // A back of rock, highest to the west where the wind comes from, broken off to the water.
        float west = Soft(6, -14, dx * 0.9f + dz * 0.4f);
        float stone = out_ < 0 ? (1 - far * far) * Mathf.Lerp(2.6f, 6.6f, west) + (crag - 0.45f) * Mathf.Lerp(0.8f, 3.4f, west) * Mathf.Clamp01(-out_ / 3) + 0.25f : 0.25f - out_ * 0.75f - Mathf.Max(0, out_ - 5) * 0.5f + (crag - 0.5f) * 0.9f;
        // The landing: pebbles that slope gently into the lake.
        var p = new Vector2(dx, dz);
        float along = Vector2.Dot(p, Landing), aside = Mathf.Abs(p.x * Landing.y - p.y * Landing.x);
        float beach = (22.5f - along) * 0.115f - Mathf.Max(0, along - 34) * 0.7f;
        float bay = Soft(9.5f, 4.5f, aside) * Soft(8, 13, along) * Soft(60, 44, along);
        float y = Mathf.Lerp(stone, beach, bay);
        // Level ground about the ring.
        float camp = (p - (Ring - Island.Centre)).magnitude;
        return Mathf.Lerp(1.75f, y, Soft(3.2f, 8.5f, camp));
    }

    static void Shape()
    {
        var data = ground.terrainData;
        int n = data.heightmapResolution;
        float cell = data.size.x / (n - 1), half = Landscape.Size / 2;
        const float reach = 110;
        int x0 = Mathf.RoundToInt((Island.Centre.x - reach + half) / cell), z0 = Mathf.RoundToInt((Island.Centre.y - reach + half) / cell), w = Mathf.RoundToInt(2 * reach / cell);
        var h = data.GetHeights(x0, z0, w, w);
        for (int j = 0; j < w; j++)
            for (int i = 0; i < w; i++)
            {
                float dx = (x0 + i) * cell - half - Island.Centre.x, dz = (z0 + j) * cell - half - Island.Centre.y;
                h[j, i] = Mathf.Max(h[j, i], (Height(dx, dz) - Landscape.Bottom) / Landscape.Height);
            }
        data.SetHeights(x0, z0, h);
    }

    static void Paint()
    {
        var data = ground.terrainData;
        int res = data.alphamapResolution, layers = data.alphamapLayers;
        float cell = Landscape.Size / res, half = Landscape.Size / 2;
        const float reach = 34;
        int x0 = (int)((Island.Centre.x - reach + half) / cell), z0 = (int)((Island.Centre.y - reach + half) / cell), w = (int)(2 * reach / cell);
        var paint = data.GetAlphamaps(x0, z0, w, w);
        for (int j = 0; j < w; j++)
            for (int i = 0; i < w; i++)
            {
                var p = new Vector2((x0 + i + 0.5f) * cell - half, (z0 + j + 0.5f) * cell - half);
                float y = Y(p.x, p.y);
                if (y < -1.5f) continue;
                float steep = data.GetSteepness((p.x + half) / Landscape.Size, (p.y + half) / Landscape.Size), patch = Mathf.PerlinNoise(p.x / 4 + 11, p.y / 4 + 31);
                var off = p - Island.Centre;
                bool bay = Vector2.Dot(off, Landing) > 9 && Mathf.Abs(off.x * Landing.y - off.y * Landing.x) < 8;
                float left = 1;
                float Take(float amount) { float t = left * Mathf.Clamp01(amount); left -= t; return t; }
                for (int l = 0; l < layers; l++) paint[j, i, l] = 0;
                paint[j, i, Pebble] = Take(bay ? (1.5f + patch * 0.5f - y) / 0.4f : (0.1f - y) / 0.3f) + Take(1.3f - (p - Ring).magnitude / 2.6f);
                float stone = Take(Mathf.Max((steep - 15 - patch * 12) / 8, (y - 4.2f - patch) / 0.8f, bay ? 0 : (1.1f + patch - y) / 0.5f));
                paint[j, i, Rock] = stone * 0.6f; paint[j, i, Cliff] = stone * 0.4f;
                paint[j, i, Litter] = Take((patch - 0.35f) / 0.2f);
                paint[j, i, Grass] = left;
            }
        data.SetAlphamaps(x0, z0, paint);
    }

    static GameObject Stone(Transform root, string name, Vector2 at, float size, float sink)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(World + name + "_look.prefab"), root);
        var data = ground.terrainData;
        var up = data.GetInterpolatedNormal((at.x - ground.transform.position.x) / data.size.x, (at.y - ground.transform.position.z) / data.size.z);
        go.transform.SetPositionAndRotation(On(at, -sink * size), Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, up), 0.6f) * Quaternion.Euler(0, R(0, 360), 0));
        go.transform.localScale = Vector3.one * size;
        return go;
    }

    static bool Bay(Vector2 off, float wide) => Vector2.Dot(off, Landing) > 7 && Mathf.Abs(off.x * Landing.y - off.y * Landing.x) < wide;

    static void Dress(Transform root)
    {
        // Blocks around the foot of the rock, the largest to the wind.
        for (int i = 0; i < 70; i++)
        {
            float a = i / 70f * Mathf.PI * 2 + R(-0.05f, 0.05f);
            var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            float d = 8;
            while (d < 40 && Y(Island.Centre.x + way.x * d, Island.Centre.y + way.y * d) > R(-0.5f, 0.5f)) d += 0.5f;
            var off = way * (d + R(-1.5f, 0.8f));
            float size = Mathf.Lerp(0.5f, 1.5f, Mathf.Pow(R(0, 1), 2)) * (off.x < 0 ? 1.5f : 1);
            if (!Bay(off, 8.5f)) Stone(root, "rock_" + rng.Next(13), Island.Centre + off, size, 0.12f);
        }
        for (int i = 0; i < 34; i++)
        {
            var off = new Vector2(R(-20, 17), R(-14, 14));
            if (Bay(off, 7) || (Island.Centre + off - Ring).magnitude < 4.5f || Y(Island.Centre.x + off.x, Island.Centre.y + off.y) < 0.6f) continue;
            Stone(root, "rock_" + rng.Next(13), Island.Centre + off, 0.25f + Mathf.Pow(R(0, 1), 3) * 1.1f, 0.15f);
        }

        // Pines that have grown with the wind all their lives. None stands between the ring and the north wall.
        foreach (var (x, z, size, yaw) in new[] { (-6.5f, -5f, 1.05f, 12f), (-1f, -9.5f, 0.8f, -14f), (-12.5f, 3f, 0.72f, 4f), (5.5f, -8f, 0.92f, 20f), (-13.5f, -4.5f, 0.5f, -22f) })
        {
            var tree = Model(Places + "bent_tree.fbx", root, n => World + (n == "twig" ? "bent_twig.mat" : "bent_bark.mat"));
            tree.transform.SetPositionAndRotation(On(Island.Centre + new Vector2(x, z), -0.25f), Quaternion.Euler(0, 180 - Wind.Heading + yaw, 0));
            tree.transform.localScale = new Vector3(size, size * R(0.85f, 1.05f), size * (yaw < 0 ? -1 : 1)); // every other one mirrored
            Lods(tree, 0.45f, 0.18f, 0.004f);
            var trunk = tree.AddComponent<CapsuleCollider>();
            (trunk.radius, trunk.height, trunk.center) = (0.3f, 4, Vector3.up * 1.8f);
        }
    }

    static Vector3 Camp(Transform root, GameObject player)
    {
        var ring = Model(Places + "firering.fbx", root, n => World + n + ".mat");
        ring.name = "Island ring";
        ring.transform.SetPositionAndRotation(On(Ring, 0.01f), PlacesBuilder.Lie(ground, Ring) * Quaternion.Euler(0, 140, 0));
        Lods(ring, 0.3f, 0.1f, 0.02f);

        // A trunk to sit on, the ring before it and the north wall beyond.
        var north = (new Vector2(0, 1640) + Land.North - Ring).normalized;
        var at = Ring - north * 1.55f;
        var log = Stone(root, "dead_tree_trunk", at, 0.8f, 0);
        var box = log.GetComponentInChildren<MeshFilter>().sharedMesh.bounds;
        float turn = Mathf.Atan2(north.x, north.y) * Mathf.Rad2Deg;
        log.transform.rotation = Quaternion.Euler(0, box.size.x > box.size.z ? turn : turn + 90, 0);
        log.transform.position += log.transform.position - log.transform.TransformPoint(new Vector3(box.center.x, 0, box.center.z));
        Physics.SyncTransforms();
        float top = On(at).y + 0.35f;
        if (log.GetComponent<Collider>().Raycast(new Ray(On(at, 3), Vector3.down), out var hit, 4)) top = hit.point.y;
        var seat = log.AddComponent<CampSpot>();
        seat.kind = CampSpot.Kind.Seat;
        seat.top = log.transform.InverseTransformPoint(new Vector3(at.x, top, at.y));
        var view = new GameObject("View to the wall").transform;
        view.SetParent(root);
        view.position = On(Ring + north * 7, 0.9f);
        seat.facing = view;

        // A bag under the pines, its foot to the east.
        var bag = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(World + "camp_bag.prefab"), root);
        var bed = Ring + new Vector2(-3.1f, -1.2f);
        bag.transform.SetPositionAndRotation(On(bed, 0.015f), Quaternion.Euler(0, 75, 0));
        CampBuilder.Lay(bag.transform);
        bag.AddComponent<CampSpot>().kind = CampSpot.Kind.Bed;
        var beds = Object.FindAnyObjectByType<Bivouacs>();
        beds.bags = beds.bags.Append(bag.transform).ToArray();

        // The tin on a flat stone, and the sheet that lives in it.
        var stand = Ring + new Vector2(2.1f, 0.4f);
        var stone = Stone(root, "rock_9", stand, 0.55f, 0);
        Physics.SyncTransforms();
        Vector3 Top(Vector2 p) => stone.GetComponent<Collider>().Raycast(new Ray(On(p, 3), Vector3.down), out var on, 5) ? on.point : On(p);
        var skin = Forest.Surface("island_note", "island_note_d.jpg", null, false, Art, "HDRP/Lit");
        skin.SetFloat("_Smoothness", 0.12f);
        skin.SetFloat("_DoubleSidedEnable", 1);
        skin.SetTexture("_EmissiveColorMap", skin.GetTexture("_BaseColorMap"));
        skin.SetFloat("_EmissiveExposureWeight", 0);
        HDMaterial.ValidateMaterial(skin);
        skin.EnableKeyword("_EMISSIVE_COLOR_MAP");
        var page = Model(Places + "page.fbx", root, _ => World + "island_note.mat");
        page.name = "Island note";
        var paper = Vector3.up * 0.01f;
        for (int i = 0; i < 25; i++) paper.y = Mathf.Max(paper.y, Top(stand + new Vector2(i % 5 - 2, i / 5 - 2) * 0.045f).y + 0.008f);
        page.transform.SetPositionAndRotation(new Vector3(stand.x, paper.y, stand.y), Quaternion.Euler(0, 200, 0));
        var tin = Model(Places + "can.fbx", root, _ => World + "can_rusted.mat");
        var beside = stand + new Vector2(0.05f, 0.16f);
        tin.transform.SetPositionAndRotation(Top(beside), Quaternion.Euler(0, 40, 0));
        var note = player.AddComponent<IslandNote>();
        note.sheet = page.GetComponentInChildren<Renderer>();

        var island = root.gameObject.AddComponent<Island>();
        (island.player, island.ring) = (player.transform, ring.transform);
        return page.transform.position;
    }

    // ---------------------------------------------------------------- the boat

    static void Launch(GameObject player)
    {
        // In sight from where the game begins, half on the pebbles with the bow to the lake.
        var camp = player.transform.position;
        var edge = Edge(new Vector2(camp.x + 4, camp.z - 6.5f), Vector2.left);
        var isle = Edge(Island.Centre + Landing * 12, Landing);
        Clear(edge.at, 5);

        var go = new GameObject("Boat");
        var boat = go.AddComponent<Boat>();
        (boat.ground, boat.player, boat.water) = (ground, player.transform, GameObject.Find("Lake").GetComponent<WaterSurface>());
        boat.home = Lie(edge.at, edge.out_);
        boat.isle = Lie(isle.at, -isle.out_);
        go.transform.SetPositionAndRotation(boat.home.position, boat.home.rotation);

        var Look = Skins();
        var body = Model(Art + "boat.fbx", go.transform, Look);
        MeshFilter Part(string end) => body.GetComponentsInChildren<MeshFilter>().First(f => f.name.EndsWith(end));
        var solid = Part("_COL");
        var hull = solid.gameObject.AddComponent<MeshCollider>();
        (hull.sharedMesh, hull.convex) = (solid.sharedMesh, true);
        Object.DestroyImmediate(solid.GetComponent<MeshRenderer>());
        boat.hull = hull;
        // No lake inside: where this lid is seen, the water is not drawn.
        var lid = Part("_LID").GetComponent<MeshRenderer>();
        lid.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipelineResources/Material/MaterialWaterExclusion.mat");
        lid.shadowCastingMode = ShadowCastingMode.Off;
        Lods(body, 0.25f, 0.06f, 0.003f);
        go.AddComponent<CampSpot>().kind = CampSpot.Kind.Boat;

        (boat.oars, boat.wraps) = (new Transform[2], new GameObject[2]);
        for (int i = 0; i < 2; i++)
        {
            var oar = Model(Art + "oar.fbx", go.transform, Look);
            oar.name = i == 0 ? "Left oar" : "Right oar";
            Lods(oar, 0.12f, 0.004f);
            boat.oars[i] = oar.transform;
            boat.wraps[i] = Wrap(oar.transform);
        }

        var wake = new GameObject("Wake").AddComponent<WaterDecal>();
        wake.transform.SetParent(go.transform, false);
        (wake.material, wake.resolution, wake.regionSize, wake.amplitude) = (Wake(), new Vector2Int(256, 512), new Vector2(10, 20), 0);
        wake.gameObject.SetActive(false);
        boat.wake = wake;

        player.AddComponent<Rower>().boat = boat;
        go.SetActive(false); // the events are hooked up on waking, so the references have to be there first
        var sounds = go.AddComponent<BoatSounds>();
        sounds.boat = boat;
        sounds.along = SoundBuilder.Clip("Boat/hull");
        (sounds.dips, sounds.lifts, sounds.drips, sounds.locks, sounds.knocks) = (SoundBuilder.Takes("Boat/dip"), SoundBuilder.Takes("Boat/lift"), SoundBuilder.Takes("Boat/drip"), SoundBuilder.Takes("Boat/lock"), SoundBuilder.Takes("Boat/knock"));
        sounds.gravel = SoundBuilder.Takes("Steps/pebble");
        (sounds.plunges, sounds.ropeOut, sounds.bottoms, sounds.ropeIn) = (SoundBuilder.Takes("Boat/plunge"), SoundBuilder.Takes("Boat/rope_out"), SoundBuilder.Takes("Boat/anchor_bottom"), SoundBuilder.Takes("Boat/rope_in"));
        sounds.slaps = SoundBuilder.Takes("Water/slap");
        go.SetActive(true);
        var bounce = Object.FindAnyObjectByType<Bounce>();
        bounce.props = bounce.props.Concat(go.GetComponentsInChildren<MeshRenderer>().Where(r => r != lid)).ToArray();
        EditorUtility.SetDirty(bounce);
    }

    /// The waterline from a place on land in a direction, and the way out into the lake there.
    static (Vector2 at, Vector2 out_) Edge(Vector2 from, Vector2 way)
    {
        while (Y(from.x, from.y) > 0) from += way * 0.1f;
        const float d = 2;
        var fall = new Vector2(Y(from.x - d, from.y) - Y(from.x + d, from.y), Y(from.x, from.y - d) - Y(from.x, from.y + d)).normalized;
        return (from, fall);
    }

    /// Drawn up at a waterline so far that it stays: the stern on land when `bow` looks out, else the bow.
    static Pose Lie(Vector2 edge, Vector2 bow)
    {
        const float d = 2;
        var fall = new Vector2(Y(edge.x - d, edge.y) - Y(edge.x + d, edge.y), Y(edge.x, edge.y - d) - Y(edge.x, edge.y + d)).normalized;
        var middle = edge + fall * 2.5f; // its keel just touches at one end; at 1.1 m only the stem was in the water, and the boat seemed to hang over the pebbles
        return new Pose(new Vector3(middle.x, 0, middle.y), Quaternion.LookRotation(new Vector3(bow.x, 0, bow.y)));
    }

    /// Takes the forest's stones out of the way of the boat.
    static void Clear(Vector2 at, float reach)
    {
        var data = ground.terrainData;
        data.SetTreeInstances(data.treeInstances.Where(t =>
        {
            var p = Vector3.Scale(t.position, data.size) + ground.transform.position;
            return (new Vector2(p.x, p.z) - at).sqrMagnitude > reach * reach;
        }).ToArray(), true);
    }

    /// Makes the boat's materials and tells which one a part of the model wears.
    internal static System.Func<string, string> Skins()
    {
        // One wood in all: what differs is the sun, the oil and the hands it had.
        var plank = Skin("boat_plank", Color.white);
        var wood = Skin("boat_wood", new Color(0.8f, 0.82f, 0.82f)); // ribs, rail and knees
        var thwarts = Skin("boat_thwarts", Color.white);
        var floor = Skin("boat_floor", new Color(0.8f, 0.84f, 0.86f));
        // The oar has a picture of its own (Tools/make_oar.py), and its second layer is the water on it: none on a dry one (Boat.soaked).
        var oar = Skin("boat_oar", Color.white, look: "oar", worn: "oar_wet.png");
        var grip = AssetDatabase.LoadAssetAtPath<Material>(oar);
        foreach (var how in new[] { "Albedo", "Smoothness", "Normal" }) grip.SetFloat($"_Detail{how}Scale", 0);
        AssetDatabase.LoadAssetAtPath<Material>(thwarts).SetFloat("_NormalScale", 0.45f); // planed, and polished by sitting
        var iron = Skin("boat_iron", new Color(0.15f, 0.12f, 0.1f), false); // old iron, brown and dull
        var cord = CampBuilder.Skin("cord", "cord", Color.white, 1);
        cord.shader = Shader.Find("WildCamping/Wet"); // as in Skin below
        cord.SetFloat("_Thickness", 6);
        return n => n switch { "boat_plank" => plank, "boat_wood" => wood, "oar" => oar, "boat_iron" => iron, "planks_warm" => thwarts, "planks_grey" => floor, "rope" => World + "camp_cord.mat", _ => World + n + ".mat" };
    }

    static string Skin(string name, Color tint, bool grain = true, string look = "boat_plank", string worn = "boat_worn.png")
    {
        var m = Forest.Surface(name, look + "_d.jpg", look + "_n.jpg", false, Art, "HDRP/Lit");
        m.SetTexture("_MaskMap", Flat(look + "_m.png"));
        m.SetColor("_BaseColor", tint);
        m.SetFloat("_Smoothness", 1);
        if (!grain) { m.SetTexture("_BaseColorMap", null); m.SetTexture("_NormalMap", null); }
        // Wet, dirt and wear lie over the whole boat on its second layout.
        m.SetTexture("_DetailMap", Flat(worn));
        m.SetFloat("_LinkDetailsWithBase", 0);
        bool second = worn == "boat_worn.png"; // the boat's lies on its second layout
        m.SetFloat("_UVDetail", second ? 1 : 0);
        m.SetVector("_UVDetailsMappingMask", second ? new Vector4(0, 1, 0, 0) : new Vector4(1, 0, 0, 0));
        HDMaterial.ValidateMaterial(m);
        m.shader = Shader.Find("WildCamping/Wet"); // the boat is made after RainBuilder has given it to all others: it lay dry in the rain
        m.SetFloat("_Thickness", second ? 4 : 5); // its boards and its oars, for Wet.hlsl. Its iron with the boards: left out, every wet rivet wore a film that mirrored the sky, a white dot even under water
        return World + name + ".mat";
    }

    /// A picture that holds numbers, not colours.
    static Texture2D Flat(string file)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(Art + file);
        if (importer.sRGBTexture) { importer.sRGBTexture = false; importer.SaveAndReimport(); }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(Art + file);
    }

    /// The waves that stand behind a hull under way, by Kelvin's sum: the bow presses waves in every direction, those stay that are as fast as the boat, and the stern draws the opposite ones.
    /// (Drawn by hand they were a row of equal loops beside the gunwale.)
    internal static Material Wake()
    {
        const int w = 256, h = 512;
        const float wide = 10, length = 20, bow = 2.3f - 1.9f; // metres; where the stem is, from the front edge
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(World + "boat_wake.asset");
        if (!t) AssetDatabase.CreateAsset(t = new Texture2D(w, h, TextureFormat.RHalf, false, true) { wrapMode = TextureWrapMode.Clamp }, World + "boat_wake.asset");
        const float pace = 2.4f, press = 0.22f, // well under the cruise: at that the arms lie so close to the hull that the rail hides them from the thwart
             stern = 3.9f; // metres a second; how wide the bow presses; metres from the stem
        float X(int i) => Mathf.Abs((i + 0.5f) / w - 0.5f) * wide;
        float S(int j) => (1 - (j + 0.5f) / h) * length - bow;
        var z = new float[w / 2 * h];
        float[] back = new float[h], out_ = new float[w / 2];
        const int ways = 700; // fewer, and far astern the sum repeats itself
        for (int n = 0; n < ways; n++)
        {
            float turn = (n + 0.5f) / ways * 1.46f, cos = Mathf.Cos(turn), k = 9.81f / (pace * pace * cos * cos), much = Mathf.Exp(-k * k * press * press / 2) / (cos * cos * cos);
            if (much < 1e-4f) continue;
            for (int j = 0; j < h; j++)
            {
                float s = S(j);
                back[j] = much * Mathf.Exp(-Mathf.Max(0, s) / 9) * (Mathf.Cos(k * cos * s) * Mathf.Clamp01((s + 0.3f) / 0.5f) - 0.7f * Mathf.Cos(k * cos * (s - stern)) * Mathf.Clamp01((s - stern + 0.2f) / 0.5f));
            }
            for (int i = 0; i < w / 2; i++) out_[i] = Mathf.Cos(k * Mathf.Sin(turn) * X(i));
            for (int j = 0; j < h; j++) for (int i = 0; i < w / 2; i++) z[j * w / 2 + i] += back[j] * out_[i];
        }
        // 1 is the highest crest that the hull does not cover.
        float most = 0;
        for (int j = 0; j < h; j++) for (int i = 0; i < w / 2; i++) if (X(i) > 0.75f || S(j) > stern + 0.3f) most = Mathf.Max(most, Mathf.Abs(z[j * w / 2 + i]));
        var p = new Color[w * h];
        for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
                p[j * w + i].r = z[j * w / 2 + Mathf.Min(i, w - 1 - i)] / most * Mathf.Clamp01((wide / 2 - X(i)) / 0.8f) * Mathf.Clamp01((length - bow - S(j)) / 3);
        t.SetPixels(p); t.Apply(false);
        EditorUtility.SetDirty(t);
        // The same kind of picture as the rings', so the same material with another one in it.
        var ring = AssetDatabase.LoadAssetAtPath<Material>(World + "wild_ring.mat");
        var m = AssetDatabase.LoadAssetAtPath<Material>(World + "boat_wake.mat");
        if (!m) AssetDatabase.CreateAsset(m = new Material(ring), World + "boat_wake.mat");
        m.SetTexture("_Deformation_Texture", t);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// The leather the traveller winds on an oar's handle (Tools/make_mended.py), off until it is made. It is drawn with the oar's own material.
    internal static GameObject Wrap(Transform oar)
    {
        var wrap = Model(Art + "oar_wrap.fbx", oar, Skins());
        Lods(wrap, 0.1f, 0.012f);
        foreach (var r in wrap.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.Off; // the oar's shadow is as wide
        wrap.SetActive(false);
        return wrap;
    }

    /// The strap in a roll, held up while it is greased.
    internal static Transform Strap(Transform parent) { var strap = Model(Art + "strap.fbx", parent, Skins()).transform; strap.gameObject.SetActive(false); return strap; }

    internal static GameObject Model(string file, Transform root, System.Func<string, string> look)
    {
        var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(file), root);
        go.name = System.IO.Path.GetFileNameWithoutExtension(file);
        go.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        if (go.TryGetComponent<LODGroup>(out var auto)) Object.DestroyImmediate(auto);
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>().Where(r => !r.name.EndsWith("_COL") && !r.name.EndsWith("_LID")))
            r.sharedMaterials = r.sharedMaterials.Select(m => m ? AssetDatabase.LoadAssetAtPath<Material>(look(m.name.Split('.')[0].Replace(" (Instance)", ""))) ?? throw new System.Exception("no material " + m.name) : null).ToArray();
        return go;
    }

    internal static void Lods(GameObject go, params float[] until)
    {
        var parts = go.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.Contains("_LOD")).OrderBy(r => r.name).ToArray();
        var group = go.AddComponent<LODGroup>();
        group.SetLODs(parts.Select((r, i) => new LOD(until[i], new Renderer[] { r })).ToArray());
        group.fadeMode = LODFadeMode.CrossFade;
        group.RecalculateBounds();
    }

    // ---------------------------------------------------------------- trying it out

    /// Builds the world anew each time: the island would be cut twice into ground that already has it.
    public static void Try()
    {
        WorldBuilder.Build();
        Add(GameObject.Find("Player"), GameObject.Find("Ground").GetComponent<Terrain>());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), "Assets/Scenes/BoatTry.unity", false);
        AssetDatabase.SaveAssets();
        Debug.Log("BOAT TRIED");
    }

    /// Still pictures of the scene Try has made, to Logs/boat.
    public static void Shoot()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/BoatTry.unity");
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        var cam = Camera.main;
        System.IO.Directory.CreateDirectory("Logs/boat");
        var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        void Shot(string name, Vector3 from, Vector3 to, float lens = 65)
        {
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            cam.fieldOfView = lens;
            Object.FindAnyObjectByType<Trees>().Spawn();
            for (int i = 0; i < 24; i++) cam.Render();
            RenderTexture.active = rt;
            image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            System.IO.File.WriteAllBytes("Logs/boat/" + name + ".png", image.EncodeToPNG());
        }
        var camp = GameObject.Find("Player").transform.position + Vector3.up * 1.65f;
        Vector3 boat = GameObject.Find("Boat").transform.position, isle = new(Island.Centre.x, 0, Island.Centre.y), ring = On(Ring);
        Shot("still-1-start", camp, camp + new Vector3(-10, -0.8f, 0));
        Shot("still-2-boat", boat + new Vector3(3.2f, 2, 2.6f), boat);
        Shot("still-3-island", isle + new Vector3(62, 6, 26), isle + Vector3.up * 2);
        Shot("still-4-ring", ring + new Vector3(1.2f, 2, -4.5f), ring + new Vector3(0, 0.6f, 2));
        Shot("still-5-above", isle + new Vector3(25, 48, -45), isle);
        Debug.Log("BOAT SHOT");
    }

    public static void BuildPlay()
    {
        PlayerSettings.runInBackground = true;
        var result = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/BoatTry.unity" }, "Builds/Boat.app", BuildTarget.StandaloneOSX, BuildOptions.None).summary;
        Debug.Log(result.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? "BOAT PLAYER BUILT" : "PLAYER FAILED");
    }
}
