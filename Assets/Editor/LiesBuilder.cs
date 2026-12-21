using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

/// Things to read in the water before the two camps: a fallen fir, boulders and a weed bed off the lake camp, firs leaning over its shore,
/// and on the tarn a trickle running in. Each lies to one side, so the water straight out from the camp stays open for the float.
/// TackleBuilder.Add calls it after ShallowsBuilder has made the Shallows; a second call does nothing.
public static class LiesBuilder
{
    static Terrain ground;
    static System.Random rng;

    static float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
    static float Y(Vector2 p) => ground.SampleHeight(new Vector3(p.x, 0, p.y)) + ground.transform.position.y;

    static Vector2 Fall(Vector2 p)
    {
        const float d = 3;
        return new Vector2(Y(p - Vector2.right * d) - Y(p + Vector2.right * d), Y(p - Vector2.up * d) - Y(p + Vector2.up * d)).normalized;
    }

    /// The waterline nearest to a place at `level`, down or up the slope.
    static Vector2 Edge(Vector2 p, float level)
    {
        for (int i = 0; i < 400 && Mathf.Abs(Y(p) - level) > 0.05f; i++) p += Fall(p) * (Y(p) > level ? 0.15f : -0.15f);
        return p;
    }

    public static void Add(GameObject player, Terrain terrain)
    {
        if (GameObject.Find("Lies")) return;
        (ground, rng) = (terrain, new System.Random(23));
        var root = new GameObject("Lies").transform;
        var shallows = Object.FindAnyObjectByType<Shallows>();
        var stands = shallows.stands.ToList();
        var haunts = shallows.haunts.ToList();

        // The lake: from the camp straight down to the water, then along the shore either way.
        var camp = new Vector2(player.transform.position.x, player.transform.position.z);
        var shore = camp;
        while (Y(shore) > -0.16f) shore.x -= 0.2f;
        var fall = Fall(shore);
        var side = new Vector2(fall.y, -fall.x);
        var landing = Object.FindAnyObjectByType<Boat>().home.position;
        // Along the shore from the camp, further on while the boat's landing or the mandarins' rocks are too near.
        Vector2 Along(float d)
        {
            for (int i = 0; i < 30; i++, d += Mathf.Sign(d) * 2)
            {
                var p = Edge(shore + side * d, 0);
                if ((p - new Vector2(landing.x, landing.z)).magnitude > 18 && BoulderBuilder.Heaps.All(h => (p - h).magnitude > 10)) return p;
            }
            return Edge(shore + side * d, 0);
        }

        // Firs fallen from the bank, either side of the camp, their crowns down the slope.
        var butt = Along(14);
        foreach (var (at, skew) in new[] { (butt, -20f), (Along(-12), 15f) }) Fallen(root, at, skew, haunts);

        // Boulders to the north, their backs out of the water.
        var heap = Along(25);
        heap += Fall(heap) * 6;
        foreach (var (off, size) in new[] { (Vector2.zero, 0.8f), (side * 1.6f + fall * 1.2f, 0.6f), (-side * 1.3f + fall * 2.2f, 0.5f) })
        {
            var p = heap + off;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/World/rock_{rng.Next(6)}_look.prefab"), root);
            go.transform.SetPositionAndRotation(new Vector3(p.x, Y(p) + 0.25f * size, p.y), Quaternion.Euler(R(-8, 8), R(0, 360), R(-8, 8)));
            go.transform.localScale = new Vector3(size, size * R(0.75f, 0.95f), size);
        }
        haunts.Add(new Shallows.Haunt { kind = Shallows.Holds.Stones, from = heap - side * 1.3f, to = heap + side * 1.6f, reach = 1.5f });

        // A weed bed to the south: weed on the floor, lilies and pondweed over the deeper part.
        var bed = Along(-22);
        bed += Fall(bed) * 7;
        for (float x = -7; x <= 7; x += 0.62f)
            for (float z = -7; z <= 7; z += 0.62f)
            {
                var p = bed + new Vector2(x + R(-0.3f, 0.3f), z + R(-0.3f, 0.3f));
                float off = (p - bed).magnitude / 7, y = Y(p), roll = R(0, 1), thick = Mathf.SmoothStep(1, 0, (off - 0.55f) / 0.45f);
                if (off > 1 || y > -0.5f || y < -2.6f || roll > thick * 0.55f) continue;
                int plant = y > -1.6f && R(0, 1) < 0.45f ? 4 + rng.Next(2) : y < -1.1f && R(0, 1) < 0.3f ? 6 : 7 + rng.Next(2);
                stands.Add(new Shallows.Stand { plant = plant, at = new Vector3(p.x, plant is 4 or 5 or 6 ? 0 : y, p.y), yaw = R(0, 360), wide = R(0.85f, 1.3f), high = plant >= 7 ? Mathf.Min(R(0.5f, 1.3f), -y - 0.3f) : 1 });
            }

        // Firs that lean over the water just north of the open lane: shade by day.
        var data = ground.terrainData;
        var trees = data.treeInstances.ToList();
        foreach (float along in new[] { 6.5f, 9f, 11f })
        {
            var p = Along(along);
            p -= Fall(p) * R(0.6f, 1.4f);
            var at = new Vector3(p.x / Landscape.Size + 0.5f, 0, p.y / Landscape.Size + 0.5f);
            trees.RemoveAll(t => new Vector2(t.position.x - at.x, t.position.z - at.z).magnitude * Landscape.Size < 1); // planted by an earlier call: the terrain is an asset
            float big = R(0.9f, 1.15f);
            trees.Add(new TreeInstance { position = at, prototypeIndex = rng.Next(3), rotation = R(0, 6.28f), widthScale = big, heightScale = big, color = Color.white, lightmapColor = Color.white });
        }
        data.SetTreeInstances(trees.ToArray(), true);

        (shallows.stands, shallows.haunts) = (stands.ToArray(), haunts.ToArray());
        shallows.Sow();
        ShallowsBuilder.Calm(stands); // so that the new pads lie on still water too
        EditorUtility.SetDirty(shallows);

        Tarn(root);
        Debug.Log($"LIES ADDED fir at {butt}, boulders at {heap}, weed at {bed}, shore {shore}, landing {landing}");
    }

    /// A trickle off the scree into the tarn, along the shore from its camp: a runnel of wet stones and the stir where it enters.
    static void Tarn(Transform root)
    {
        var camp = global::Tarn.Way[^1];
        var p = camp;
        for (int i = 0; i < 400 && global::Tarn.Out(p) > 0; i++) p += (global::Tarn.Centre - p).normalized * 0.5f;
        var fall = (global::Tarn.Centre - p).normalized;
        var side = new Vector2(fall.y, -fall.x);
        var mouth = Edge(p + side * 13, global::Tarn.Level);
        var up = -Fall(mouth);
        Physics.SyncTransforms();
        // The tarn's shore is rock laid over the terrain: stand the stones on whatever is uppermost.
        float Top(Vector2 q) => Physics.Raycast(new Vector3(q.x, global::Tarn.Level + 40, q.y), Vector3.down, out var hit, 80, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y : Y(q);
        Runnel(root, mouth, up, Top);
        for (int i = 0; i < 9; i++)
        {
            var q = mouth + up * (i * 0.9f + R(-0.2f, 0.2f)) + new Vector2(up.y, -up.x) * R(-0.45f, 0.45f);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/World/rock_{rng.Next(6)}_look.prefab"), root);
            float size = R(0.5f, 0.9f);
            go.transform.SetPositionAndRotation(new Vector3(q.x, Mathf.Max(Top(q), global::Tarn.Level - 0.1f) + 0.12f * size, q.y), Quaternion.Euler(0, R(0, 360), 0));
            go.transform.localScale = new Vector3(size, size * 0.6f, size);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        var rill = new GameObject("Rill", typeof(Rill)).transform;
        rill.SetParent(root, false);
        rill.GetComponent<Rill>().trickle = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Stream/trickle.wav");
        rill.position = new Vector3(mouth.x, global::Tarn.Level, mouth.y) + (Vector3.right * fall.x + Vector3.forward * fall.y) * 0.6f;
        Debug.Log($"LIES tarn rill at {rill.position}, up the slope {up}, stones from {mouth} ground {Y(mouth):0.00}, top {Top(mouth):0.00}");
    }

    /// The water of the trickle: a narrow sheet of the brook's own water down between the stones and a little way into the tarn, quick and broken where it is steep.
    static void Runnel(Transform root, Vector2 mouth, Vector2 up, System.Func<Vector2, float> top)
    {
        const int across = 4;
        const float step = 0.3f, from = -0.9f, to = 8.6f;
        var aside = new Vector2(up.y, -up.x);
        var s = new StreamBuilder.Shape();
        int rows = 0;
        for (float a = to; a >= from - 1e-3f; a -= step, rows++)
        {
            // It wanders a little, and is wider where it slows near the bottom.
            var mid = mouth + up * a + aside * ((Mathf.PerlinNoise(a * 0.35f, 7) - 0.5f) * 0.6f);
            float half = Mathf.Lerp(0.32f, 0.17f, Mathf.Clamp01(a / to)) * (0.8f + 0.4f * Mathf.PerlinNoise(a * 0.9f, 3));
            float steep = Mathf.Clamp01((top(mid + up * 0.5f) - top(mid - up * 0.5f)) / 0.6f), speed = Mathf.Lerp(0.5f, 1.3f, steep) * (a < 0 ? Mathf.Clamp01(1 + a) : 1);
            float ends = Mathf.Clamp01((to - a) / 0.8f) * Mathf.Clamp01((a - from) / 0.6f);
            for (int i = 0; i < across; i++)
            {
                float t = i / (across - 1f) * 2 - 1;
                var q = mid + aside * (t * half);
                float y = Mathf.Max(top(q) + 0.025f + 0.02f * (1 - t * t), global::Tarn.Level + 0.005f);
                s.points.Add(new Vector3(q.x, y, q.y));
                var down = new Vector3(-up.x, 0, -up.y);
                s.tangents.Add(new Vector4(down.x, -steep * 0.3f, down.z, 1));
                s.uvs.Add(new Vector2(t * half, to - a));
                s.colours.Add(new Color(speed / 5, Mathf.Clamp01(steep * 0.9f + 0.25f * Mathf.PerlinNoise(a * 1.7f, t * 2 + 11) - 0.1f), 0, ends * Mathf.Lerp(0.6f, 1, 1 - t * t)));
            }
        }
        s.Weave(0, rows, across);
        var mesh = s.Save("rill_water");
        if (mesh.normals.Average(n => n.y) < 0) { mesh.triangles = mesh.triangles.Reverse().ToArray(); mesh.RecalculateNormals(); }
        StreamBuilder.Put(root, "Rill water", mesh, AssetDatabase.LoadAssetAtPath<Material>("Assets/World/stream_water.mat"), false);
    }

    static void Fallen(Transform root, Vector2 butt, float skew, System.Collections.Generic.List<Shallows.Haunt> haunts)
    {
        var way = (Quaternion.Euler(0, 0, skew) * (Vector3)Fall(butt)).normalized;
        var top = butt + (Vector2)way * 8.5f;
        int kind = rng.Next(3);
        var fir = Model("dead_fir_" + kind, root, "deadwood", 0.5f, 0.2f, 0.004f);
        var from = new Vector3(butt.x, Y(butt) - 0.05f, butt.y);
        var to = new Vector3(top.x, Mathf.Max(Y(top) + 0.3f, -5), top.y);
        fir.transform.SetPositionAndRotation(from, Quaternion.FromToRotation(Vector3.up, to - from) * Quaternion.Euler(0, R(0, 360), 0));
        fir.transform.localScale = new Vector3(1.9f, (to - from).magnitude / 9, 1.9f);
        var trunk = fir.AddComponent<CapsuleCollider>();
        (trunk.radius, trunk.height, trunk.center) = (0.14f, 9, Vector3.up * 4.5f);
        haunts.Add(new Shallows.Haunt { kind = Shallows.Holds.Timber, from = butt, to = top, reach = 1.5f });
        Soaked(fir, $"lies_fallen_{haunts.Count}");
    }

    /// Broken off above the roots; dark, soaked bark under the water and a hand above it (lake level 0), grey and dry higher up: each mesh cut by height where it now lies.
    public static void Soaked(GameObject tree, string name)
    {
        var wet = Wood("lies_wood_wet", new Color(0.34f, 0.29f, 0.24f), 0.5f);
        var dry = Wood("lies_wood_dry", new Color(0.62f, 0.58f, 0.52f), 0.12f);
        var dice = new System.Random(name.Length * 31 + name[^1]); // ShallowsBuilder calls it too, before Add has its own
        foreach (var f in tree.GetComponentsInChildren<MeshFilter>())
        {
            var src = f.sharedMesh;
            var points = src.vertices.ToList();
            var normals = src.normals.ToList();
            var uvs = src.uv.ToList();
            var tangents = src.tangents.ToList();
            var tris = src.triangles;
            // The model's own root flare lay badly (a dark fin seen end on): cut it off, and RootPlate puts a torn-up plate of roots and earth there instead.
            const float cut = 0.4f;
            var kept = new System.Collections.Generic.List<int>();
            for (int i = 0; i < tris.Length; i += 3)
                if (Mathf.Min(points[tris[i]].y, Mathf.Min(points[tris[i + 1]].y, points[tris[i + 2]].y)) > cut) kept.AddRange(new[] { tris[i], tris[i + 1], tris[i + 2] });
            var world = points.Select(v => f.transform.TransformPoint(v).y).ToArray();
            var under = new System.Collections.Generic.List<int>();
            var over = new System.Collections.Generic.List<int>();
            for (int i = 0; i < kept.Count; i += 3)
                (world[kept[i]] + world[kept[i + 1]] + world[kept[i + 2]] < 3 * 0.12f ? under : over).AddRange(new[] { kept[i], kept[i + 1], kept[i + 2] });
            var mesh = new Mesh { name = name + "_" + f.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetUVs(0, uvs); mesh.SetTangents(tangents);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(under, 0);
            mesh.SetTriangles(over, 1);
            mesh.RecalculateBounds();
            string path = $"Assets/World/{mesh.name}.asset";
            AssetDatabase.CreateAsset(mesh, path);
            f.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            f.GetComponent<MeshRenderer>().sharedMaterials = new[] { wet, dry };
        }
        RootPlate(tree, name, dice);
    }

    /// The torn-up roots at the butt (Tools/make_rootplate.py): soil, roots, stones and forest floor, each darker and shining below the water and a hand above it.
    static void RootPlate(GameObject tree, string name, System.Random dice)
    {
        var plate = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Places/root_plate.fbx"), tree.transform);
        plate.name = "Root plate";
        if (plate.TryGetComponent<LODGroup>(out var auto)) Object.DestroyImmediate(auto);
        plate.transform.SetLocalPositionAndRotation(Vector3.up * 0.03f, Quaternion.Euler(0, (float)dice.NextDouble() * 360, 0));
        plate.transform.localScale = Vector3.one;
        // Beside the tree, not under it: a LODGroup inside another hides the outer one's meshes. Turned only about the trunk, so the tree's scale carries over without shear.
        plate.transform.SetParent(tree.transform.parent, true);
        string ground = "Ground/forest_d.jpg", bumps = "Ground/forest_n.jpg";
        var looks = new[] { Earth("rootplate_soil", ground, bumps, new Color(0.40f, 0.31f, 0.23f), 0.12f), Wood("rootplate_root", new Color(0.36f, 0.28f, 0.21f), 0.15f),
            Earth("rootplate_stone", "Ground/rock_d.jpg", "Ground/rock_n.jpg", new Color(0.62f, 0.60f, 0.56f), 0.25f), Earth("rootplate_litter", ground, bumps, new Color(0.62f, 0.60f, 0.46f), 0.1f) };
        var soaked = looks.Select(m => Soaking(m)).ToArray();
        var levels = new System.Collections.Generic.List<Renderer>[3];
        Renderer shade = null;
        foreach (var f in plate.GetComponentsInChildren<MeshFilter>())
        {
            var src = f.sharedMesh;
            var world = src.vertices.Select(v => f.transform.TransformPoint(v).y).ToArray();
            var mesh = new Mesh { name = $"{name}_{f.name}", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(src.vertices); mesh.SetNormals(src.normals); mesh.SetUVs(0, src.uv); mesh.SetTangents(src.tangents);
            var materials = new System.Collections.Generic.List<Material>();
            var parts = new System.Collections.Generic.List<int[]>();
            for (int k = 0; k < src.subMeshCount; k++)
            {
                var tris = src.GetTriangles(k);
                var under = new System.Collections.Generic.List<int>();
                var over = new System.Collections.Generic.List<int>();
                for (int i = 0; i < tris.Length; i += 3)
                    (world[tris[i]] + world[tris[i + 1]] + world[tris[i + 2]] < 3 * 0.12f ? under : over).AddRange(new[] { tris[i], tris[i + 1], tris[i + 2] });
                int which = System.Array.FindIndex(looks, m => f.GetComponent<MeshRenderer>().sharedMaterials[k].name.StartsWith(m.name));
                if (which < 0) which = 0;
                if (under.Count > 0) { parts.Add(under.ToArray()); materials.Add(soaked[which]); }
                if (over.Count > 0) { parts.Add(over.ToArray()); materials.Add(looks[which]); }
            }
            mesh.subMeshCount = parts.Count;
            for (int k = 0; k < parts.Count; k++) mesh.SetTriangles(parts[k], k);
            mesh.RecalculateBounds();
            string path = $"Assets/World/{mesh.name}.asset";
            AssetDatabase.CreateAsset(mesh, path);
            f.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            var r = f.GetComponent<MeshRenderer>();
            r.sharedMaterials = materials.ToArray();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (f.name.Contains("shadow")) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly; shade = r; }
            else (levels[f.name[^1] - '0'] ??= new()).Add(r);
        }
        if (shade) { levels[0].Add(shade); levels[1].Add(shade); }
        var group = plate.AddComponent<LODGroup>();
        group.SetLODs(new[] { new LOD(0.25f, levels[0].ToArray()), new LOD(0.07f, levels[1].ToArray()), new LOD(0.008f, levels[2].ToArray()) });
        group.fadeMode = LODFadeMode.CrossFade;
        group.RecalculateBounds();
        var body = levels[0][0].GetComponent<MeshFilter>().sharedMesh.bounds;
        var solid = plate.AddComponent<BoxCollider>();
        (solid.center, solid.size) = (body.center, Vector3.Scale(body.size, new Vector3(0.75f, 0.8f, 0.75f)));
    }

    static Material Earth(string name, string colour, string normal, Color tint, float smooth)
    {
        var m = Forest.Surface(name, colour, normal, false, "Assets/Art/", "HDRP/Lit");
        m.SetColor("_BaseColor", tint);
        m.SetFloat("_Smoothness", smooth);
        HDMaterial.ValidateMaterial(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// The same, soaked: darker, and shining.
    static Material Soaking(Material dry)
    {
        string path = $"Assets/World/{dry.name}_wet.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(dry), path);
        else m.CopyPropertiesFromMaterial(dry);
        m.SetColor("_BaseColor", dry.GetColor("_BaseColor") * 0.55f);
        m.SetFloat("_Smoothness", 0.62f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Wood(string name, Color colour, float smooth)
    {
        string path = $"Assets/World/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/World/deadwood.mat")), path);
        m.SetColor("_BaseColor", colour);
        m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Model(string file, Transform root, string material, params float[] until)
    {
        var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Places/" + file + ".fbx"), root);
        go.name = file;
        if (go.TryGetComponent<LODGroup>(out var auto)) Object.DestroyImmediate(auto);
        var parts = go.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.Contains("_LOD")).OrderBy(r => r.name).ToArray();
        var skin = AssetDatabase.LoadAssetAtPath<Material>("Assets/World/" + material + ".mat");
        for (int i = 0; i < parts.Length; i++)
        {
            parts[i].sharedMaterials = parts[i].sharedMaterials.Select(_ => skin).ToArray();
            if (i > 0) parts[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        var group = go.AddComponent<LODGroup>();
        group.SetLODs(parts.Select((r, i) => new LOD(until[i], new Renderer[] { r })).ToArray());
        group.fadeMode = LODFadeMode.CrossFade;
        group.RecalculateBounds();
        return go;
    }
}

