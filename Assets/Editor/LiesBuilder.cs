using System.Linq;
using UnityEditor;
using UnityEngine;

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
        var crown = Fallen(root, butt, -20, haunts);
        Fallen(root, Along(-12), 15, haunts);
        // The old trout keeps the dark water just past the crown.
        var lie = crown + Fall(crown) * 1.5f;
        for (int i = 0; i < 25 && Y(lie) > -1.5f; i++) lie += Fall(lie) * 0.3f; // deep enough to be dark
        var old = new GameObject("Old trout", typeof(OldTrout)).transform;
        old.SetParent(root, false);
        old.position = new Vector3(lie.x, 0, lie.y);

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
        Debug.Log($"LIES ADDED fir at {butt}, old trout at {lie} in {-Y(lie):0.0} m, boulders at {heap}, weed at {bed}, shore {shore}, landing {landing}");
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

    /// Returns where its crown lies.
    static Vector2 Fallen(Transform root, Vector2 butt, float skew, System.Collections.Generic.List<Shallows.Haunt> haunts)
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
        return top;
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
            // The root plate does not lie well (a dark fin seen end on): the trunk is broken off above it, with a splintered end.
            const float cut = 0.45f;
            var kept = new System.Collections.Generic.List<int>();
            for (int i = 0; i < tris.Length; i += 3)
                if (Mathf.Min(points[tris[i]].y, Mathf.Min(points[tris[i + 1]].y, points[tris[i + 2]].y)) > cut) kept.AddRange(new[] { tris[i], tris[i + 1], tris[i + 2] });
            var ring = Enumerable.Range(0, points.Count).Where(i => points[i].y > cut && points[i].y < cut + 0.12f).ToArray();
            if (ring.Length > 8)
            {
                var mid = ring.Aggregate(Vector3.zero, (m, i) => m + points[i]) / ring.Length;
                const int n = 14;
                int centre = points.Count;
                points.Add(new Vector3(mid.x, cut + 0.05f, mid.z)); normals.Add(Vector3.down); uvs.Add(uvs[ring[0]]); tangents.Add(new Vector4(1, 0, 0, 1));
                for (int k = 0; k < n; k++)
                {
                    float a0 = k * Mathf.PI * 2 / n;
                    // The bark at this side, a little in, and a splinter up or down.
                    int edge = ring.OrderBy(i => Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(points[i].z - mid.z, points[i].x - mid.x) * Mathf.Rad2Deg, a0 * Mathf.Rad2Deg))).First();
                    var p = Vector3.Lerp(new Vector3(mid.x, 0, mid.z), new Vector3(points[edge].x, 0, points[edge].z), 0.97f);
                    p.y = cut + 0.02f + (k % 2 == 0 ? 0.09f : -0.01f) * (float)dice.NextDouble() * 1.5f;
                    points.Add(p); normals.Add(Vector3.down); uvs.Add(uvs[edge]); tangents.Add(new Vector4(1, 0, 0, 1));
                }
                for (int k = 0; k < n; k++) kept.AddRange(new[] { centre, centre + 1 + k, centre + 1 + (k + 1) % n, centre, centre + 1 + (k + 1) % n, centre + 1 + k }); // both windings: no need to know which way the model turns
            }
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

