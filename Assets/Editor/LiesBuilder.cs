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
        var crown = Fallen(root, butt, -20, haunts);
        Fallen(root, Along(-12), 15, haunts);
        // The old trout keeps the dark water just past the crown.
        // Past the crown, as far from the nearest bank as a long, careful fly cast reaches: 11 to 13 m (the line holds some 14).
        float Bank(Vector2 p)
        {
            for (float r = 0.5f; r < 30; r += 0.25f)
                for (int k = 0; k < 36; k++) { var q = p + new Vector2(Mathf.Sin(k * 10 * Mathf.Deg2Rad), Mathf.Cos(k * 10 * Mathf.Deg2Rad)) * r; if (Y(q) > 0.05f) return r; }
            return 30;
        }
        var lie = crown;
        for (int i = 0; i < 40 && Bank(lie) < 11.5f; i++) lie += Fall(lie) * 0.25f;
        var old = new GameObject("Old trout", typeof(OldTrout)).transform;
        old.SetParent(root, false);
        old.position = new Vector3(lie.x, 0, lie.y);
        // Its brother in the brook: an old masu where the plunge slackens under the ledge of the fall, beside the wall.
        var masu = new GameObject("Old masu", typeof(OldTrout));
        masu.transform.SetParent(root, false);
        var ledge = Brook.Place(-4, Brook.Landing + 2.2f);
        masu.transform.position = new Vector3(ledge.x, Brook.Floor, ledge.y);
        var m = masu.GetComponent<OldTrout>();
        (m.kind, m.kg, m.place) = ("산천어", 0.9f, "폭포 턱 밑");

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

        // Firs that lean over the water just north of the open lane: shade by day. A step or two up from it, where waves leave earth to root in: at one metre they stood stuck into bare shingle.
        var data = ground.terrainData;
        var trees = data.treeInstances.ToList();
        foreach (float along in new[] { 6.5f, 9f, 11f })
        {
            var p = Along(along);
            p -= Fall(p) * R(2, 2.8f);
            Foot(data, p, stands);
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

        Foam(root, shore);
        // The stringer: a stake knocked into the bed a step out from the shore beside the camp, for the evening's kept fish.
        var foot = Along(3.5f);
        for (int i = 0; i < 20 && Y(foot) > -0.45f; i++) foot += Fall(foot) * 0.2f; // knee deep, so the fish hang in water
        var stake = new GameObject("Stringer stake", typeof(MeshFilter), typeof(MeshRenderer));
        stake.transform.SetParent(root, false);
        stake.transform.SetPositionAndRotation(new Vector3(foot.x, Y(foot) - 0.15f, foot.y), Quaternion.Euler(R(-5, 5), R(0, 360), R(-5, 5)));
        stake.GetComponent<MeshFilter>().sharedMesh = Branch(0.65f - Y(foot));
        var wood = stake.GetComponent<MeshRenderer>();
        wood.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/World/spruce_bark.mat");
        wood.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var top = new GameObject("Stringer").transform;
        top.SetParent(root, false);
        top.position = new Vector3(foot.x, 0.5f, foot.y);
        var stringer = top.gameObject.AddComponent<Stringer>();
        (stringer.stake, stringer.cord) = (top, AssetDatabase.LoadAssetAtPath<Material>("Assets/World/rope.mat"));
        if (!Land.Small) Tarn(root);
        StoneBed.Settle(ground); // no builder after this one plants trees or moves the ground
        Debug.Log($"LIES ADDED fir at {butt}, old trout at {lie} in {-Y(lie):0.0} m, {Bank(lie):0.0} m from the bank, boulders at {heap}, weed at {bed}, shore {shore}, landing {landing}, old masu at {ledge}, {Brook.Floor - Y(ledge):0.0} m deep, in the pool {Brook.InPool(new Vector3(ledge.x, Brook.Floor, ledge.y))}");
    }

    /// The foot of a fir on a stony shore: a low hump of what its roots have held and it has dropped, thin turf at the rim, sedge on the side of the water.
    static void Foot(TerrainData data, Vector2 p, System.Collections.Generic.List<Shallows.Stand> stands)
    {
        const float wide = 3.4f, high = 0.18f;
        float half = Landscape.Size / 2;
        // How far inside the hump, 1 at the trunk, its rim uneven.
        float In(float x, float z) => Mathf.SmoothStep(0, 1, 1.25f - (new Vector2(x, z) - p).magnitude / wide * (0.8f + 0.5f * Mathf.PerlinNoise(x / 1.7f + 60, z / 1.7f + 60)));
        float cell = Landscape.Size / (data.heightmapResolution - 1);
        int n = Mathf.CeilToInt(2 * wide / cell) + 2, x0 = Mathf.RoundToInt((p.x + half) / cell) - n / 2, z0 = Mathf.RoundToInt((p.y + half) / cell) - n / 2;
        var h = data.GetHeights(x0, z0, n, n);
        for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) h[j, i] += high * In((x0 + i) * cell - half, (z0 + j) * cell - half) / Landscape.Height;
        data.SetHeights(x0, z0, h);

        cell = Landscape.Size / data.alphamapResolution;
        n = Mathf.CeilToInt(2 * wide / cell) + 2; x0 = Mathf.RoundToInt((p.x + half) / cell) - n / 2; z0 = Mathf.RoundToInt((p.y + half) / cell) - n / 2;
        var paint = data.GetAlphamaps(x0, z0, n, n);
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float deep = In((x0 + i + 0.5f) * cell - half, (z0 + j + 0.5f) * cell - half), needles = Mathf.Clamp01(deep * 2 - 0.6f), turf = Mathf.Clamp01(deep * 3) - needles;
                for (int k = 0; k < data.alphamapLayers; k++) paint[j, i, k] = paint[j, i, k] * (1 - needles - turf) + (k == 1 ? needles : k == 0 ? turf : 0); // 0 turf, 1 needles
            }
        data.SetAlphamaps(x0, z0, paint);

        var own = new System.Random((int)(p.x * 10)); // not rng: what is laid after the firs stays where it was
        float Own(float a, float b) => a + (b - a) * (float)own.NextDouble();
        var down = Fall(p);
        for (int k = 0; k < 14; k++)
        {
            float way = Mathf.Atan2(down.y, down.x) + Own(-1.5f, 1.5f), away = Own(1.2f, 2.3f);
            var q = p + new Vector2(Mathf.Cos(way), Mathf.Sin(way)) * away;
            if (Y(q) > 0.02f) stands.Add(new Shallows.Stand { plant = 2 + own.Next(2), at = new Vector3(q.x, Y(q), q.y), yaw = Own(0, 360), wide = Own(0.6f, 1), high = Own(0.45f, 0.8f) });
        }
    }

    /// A green branch cut for a stake, `tall` metres from the point in the bed: a little bent, thinner at the top, a short fork left on it
    /// a hand below the top for the cord, the top cut off slanting. One mesh, saved with the world.
    static Mesh Branch(float tall)
    {
        var stem = new System.Collections.Generic.List<Vector3>();
        for (int i = 0; i <= 10; i++) { float t = i / 10f; stem.Add(new Vector3(Mathf.Sin(t * 2.2f) * 0.035f, t * tall, Mathf.Sin(t * 1.3f + 0.4f) * 0.02f)); }
        var fork = new[] { stem[8], stem[8] + new Vector3(0.05f, 0.09f, 0.01f), stem[8] + new Vector3(0.085f, 0.13f, 0.015f) };
        var point = new[] { stem[0] + Vector3.down * 0.12f, stem[0] }; // sharpened where it goes into the bed
        var parts = new[]
        {
            new CombineInstance { mesh = Tube.Along(stem, t => Mathf.Lerp(0.022f, 0.016f, t) * (t > 0.97f ? 0.9f : 1), 9), transform = Matrix4x4.identity },
            new CombineInstance { mesh = Tube.Along(fork, t => Mathf.Lerp(0.009f, 0.005f, t), 6), transform = Matrix4x4.identity },
            new CombineInstance { mesh = Tube.Along(point, t => Mathf.Lerp(0.002f, 0.022f, t), 9), transform = Matrix4x4.identity },
        };
        var mesh = new Mesh { name = "Stringer stake" };
        mesh.CombineMeshes(parts, true, true);
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, "Assets/World/lies_stake.asset");
        return mesh;
    }

    internal static void FoamAgain(Terrain land, Vector2 shore) { ground = land; Foam(GameObject.Find("Lies").transform, shore); }

    /// The foam lane along the camp's shore, which the prevailing wind (Wind.Heading) blows onto: shore points 3 m apart some 120 m either way,
    /// kept where the shore faces into the wind, the lane 2 m out on the water as a strip of mesh 1.4 m wide.
    static void Foam(Transform root, Vector2 shore)
    {
        var wind = new Vector2(Mathf.Cos(Wind.Heading * Mathf.Deg2Rad), Mathf.Sin(Wind.Heading * Mathf.Deg2Rad));
        var points = new System.Collections.Generic.List<Vector3>();
        var fall = Fall(shore);
        var side = new Vector2(fall.y, -fall.x);
        for (float d = -120; d <= 120; d += 3)
        {
            var at = Edge(shore + side * d, 0);
            var into = Fall(at);
            if (Vector2.Dot(into, wind) > -0.4f) { if (points.Count > 1) break; points.Clear(); continue; } // only where the wind comes off the water
            var p = at + into * 2;
            if (Y(p) > -0.15f) continue;
            if (points.Count > 0 && Vector2.Distance(new Vector2(points[^1].x, points[^1].z), p) < 1.5f) continue;
            points.Add(new Vector3(p.x, 0.02f, p.y));
        }
        if (points.Count < 4) { Debug.Log("LIES no foam lane: the shore does not face the wind"); return; }
        var verts = new System.Collections.Generic.List<Vector3>();
        var uvs = new System.Collections.Generic.List<Vector2>();
        var tris = new System.Collections.Generic.List<int>();
        var hull = Object.FindAnyObjectByType<Boat>().home.position;
        bool Hull(int i) => Vector3.ProjectOnPlane(Vector3.Lerp(points[i], points[i - 1], 0.5f) - hull, Vector3.up).magnitude < 4.5f; // it would lie on the floor of the boat
        float along = 0;
        for (int i = 0; i < points.Count; i++)
        {
            var dir = (points[Mathf.Min(i + 1, points.Count - 1)] - points[Mathf.Max(i - 1, 0)]).normalized;
            var across = Vector3.Cross(Vector3.up, dir) * 0.7f;
            if (i > 0) along += Vector3.Distance(points[i], points[i - 1]);
            verts.Add(points[i] - across); verts.Add(points[i] + across);
            uvs.Add(new Vector2(along / 12, 0)); uvs.Add(new Vector2(along / 12, 1));
            if (i > 0 && !Hull(i)) { int k = i * 2; tris.AddRange(new[] { k - 2, k, k - 1, k - 1, k, k + 1 }); }
        }
        // And a narrower one where the water ends, out of the lane's step.
        int inner = verts.Count;
        for (int i = 0; i < points.Count; i++)
        {
            var rim = Edge(new Vector2(points[i].x, points[i].z), 0);
            var into = Fall(rim);
            for (int e = 0; e < 2; e++)
            {
                var q = rim + into * (e == 0 ? 0.05f : 0.6f);
                verts.Add(new Vector3(q.x, 0.02f, q.y)); uvs.Add(new Vector2(uvs[i * 2].x + 0.37f, e == 0 ? 0.3f : 0.7f));
            }
            if (i > 0 && !Hull(i)) { int k = inner + i * 2; tris.AddRange(new[] { k - 2, k, k - 1, k - 1, k, k + 1 }); }
        }
        Rows(ref verts, ref uvs, ref tris);
        var mesh = new Mesh { name = "Foam lane" };
        mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, "Assets/World/foam_lane_mesh.asset");
        var go = new GameObject("Foam lane", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(root, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = FoamSkin();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.AddComponent<FoamLane>().line = points.ToArray();
        Debug.Log($"LIES foam lane of {points.Count} points, {along:0} m");
    }

    /// Three rows for each: FoamLane parts the scum by the row, around hands, legs and fish.
    static void Rows(ref System.Collections.Generic.List<Vector3> verts, ref System.Collections.Generic.List<Vector2> uvs, ref System.Collections.Generic.List<int> tris)
    {
        var (v, u, t) = (new System.Collections.Generic.List<Vector3>(), new System.Collections.Generic.List<Vector2>(), new System.Collections.Generic.List<int>());
        for (int q = 0; q < tris.Count; q += 6)
        {
            int k = tris[q];
            for (int s = 0; s <= 3; s++)
                for (int e = 0; e < 2; e++) { v.Add(Vector3.Lerp(verts[k + e], verts[k + 2 + e], s / 3f)); u.Add(Vector2.Lerp(uvs[k + e], uvs[k + 2 + e], s / 3f)); }
            for (int s = 0; s < 3; s++) { int a = v.Count - 8 + s * 2; t.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); }
        }
        (verts, uvs, tris) = (v, u, t);
    }

    /// What a breeze leaves on clear water: threads of small bubbles, broken more often than not, a needle here and there. 12 m of it by the lane's 1.4 m.
    static Material FoamSkin()
    {
        const int w = 2048, h = 256;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "foam lane", wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp };
        var px = new Color[w * h];
        var ripples = StreamBuilder.Ripples();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w, v = y / (float)h, edge = Mathf.Sin(v * Mathf.PI);
                // Threads run where a cloud passes through its middle; a wider cloud breaks them off.
                float cloud = ripples.GetPixelBilinear(u * 3, v * 0.7f + 0.13f).b, wide = ripples.GetPixelBilinear(u * 2, v * 0.3f + 0.4f).b;
                float thread = Mathf.InverseLerp(0.04f, 0, Mathf.Abs(cloud - 0.5f)) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.4f, 0.55f, wide));
                float bubbles = Mathf.InverseLerp(0.4f, 0.75f, ripples.GetPixelBilinear(u * 40, v * 4.7f).a);
                px[y * w + x] = new Color(0.55f, 0.55f, 0.51f, thread * Mathf.Lerp(0.15f, 0.9f, bubbles) * Mathf.Clamp01(edge * 3 - 0.2f)); // the edge rows wholly clear, in the smaller pictures too: FoamLane slides them over a parted place
            }
        var bits = new System.Random(77);
        for (int i = 0; i < 4000; i++)
        {
            int x = bits.Next(w), y = bits.Next(20, h - 20);
            if (px[y * w + x].a < 0.3f) continue; // only what floats in the foam is caught
            if (bits.Next(4) > 0) continue;
            float turn = (float)bits.NextDouble() * Mathf.PI, far = 2 + (float)bits.NextDouble() * 5;
            var brown = Color.Lerp(new Color(0.16f, 0.1f, 0.05f, 1), new Color(0.3f, 0.23f, 0.12f, 1), (float)bits.NextDouble());
            for (float d = -far; d <= far; d += 0.5f) px[Mathf.Clamp(y + Mathf.RoundToInt(Mathf.Sin(turn) * d), 0, h - 1) * w + (x + Mathf.RoundToInt(Mathf.Cos(turn) * d) + w) % w] = brown;
        }
        t.SetPixels(px); t.Apply(true);
        AssetDatabase.CreateAsset(t, "Assets/World/foam_lane.asset");
        string path = "Assets/World/foam_lane.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("HDRP/Lit")), path);
        m.SetTexture("_BaseColorMap", t);
        m.SetColor("_BaseColor", new Color(1, 1, 1, 0.6f)); // FoamLane sets its alpha
        m.SetFloat("_Smoothness", 0.05f); // a glossy strip would show its own edges as a lighter band on the water
        HDMaterial.SetSurfaceType(m, true);
        // Clipped where there is no scum: the strip's clear parts would otherwise lie on the water as a lighter band.
        m.SetFloat("_AlphaCutoffEnable", 1);
        m.SetFloat("_AlphaCutoff", 0.06f);
        HDMaterial.ValidateMaterial(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// Snowmelt into the tarn: it runs from the foot of the old snow down the floor of the gully, over and between stones that lie on it, and stirs the water where it enters.
    static void Tarn(Transform root)
    {
        // The way of the water, from the snow to a metre out into the tarn, every 0.3 m.
        float Out(float up) => global::Tarn.Out(TarnBuilder.Gully(up));
        float wet = 10, top = 10;
        while (Out(wet) > -6 && wet > 0) wet -= 0.1f;
        while (Out(top) < 10 && top < 60) top += 0.1f;
        Physics.SyncTransforms();
        // The gully's floor is the terrain; slabs from TarnBuilder may lie on it. Stones of its own are not there yet.
        float Top(Vector2 q) => Mathf.Max(Y(q), Physics.Raycast(new Vector3(q.x, global::Tarn.Level + 60, q.y), Vector3.down, out var hit, 120, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y : -99);
        // Water over the old snow is all but unseen, and melt runs off beside it: the way keeps to the gravel at the snow's edge, on one side all the way.
        var data = ground.terrainData;
        float Snow(Vector2 q)
        {
            int ax = Mathf.Clamp(Mathf.RoundToInt((q.x + Landscape.Size / 2) / data.size.x * data.alphamapResolution), 0, data.alphamapResolution - 1);
            int az = Mathf.Clamp(Mathf.RoundToInt((q.y + Landscape.Size / 2) / data.size.z * data.alphamapResolution), 0, data.alphamapResolution - 1);
            return data.GetAlphamaps(ax, az, 1, 1)[0, 0, 4];
        }
        Vector2 Across(float u) { var a = (TarnBuilder.Gully(u + 1) - TarnBuilder.Gully(u - 1)).normalized; return new Vector2(a.y, -a.x); }
        float Edge(float u, int side) { for (float o = 0; o < 6; o += 0.25f) if (Snow(TarnBuilder.Gully(u) + Across(u) * (o * side)) < 0.3f) return o; return 6; }
        int bare = Enumerable.Range(0, 20).Sum(i => (int)Mathf.Sign(Edge(Mathf.Lerp(wet, top, i / 19f), -1) - Edge(Mathf.Lerp(wet, top, i / 19f), 1))) >= 0 ? 1 : -1;
        var offs = new System.Collections.Generic.List<float>();
        for (float u = top; u > wet; u -= 0.3f) offs.Add(Edge(u, bare) + 0.45f);
        var line = new System.Collections.Generic.List<Vector2>();
        int n = 0;
        for (float u = top; u > wet; u -= 0.3f, n++)
        {
            float o = 0, w = 0; // smoothed, so the edge of the paint does not show in the water's course
            for (int k = -4; k <= 4; k++) if (n + k >= 0 && n + k < offs.Count) { o += offs[n + k]; w++; }
            line.Add(TarnBuilder.Gully(u) + Across(u) * (bare * o / w) + Across(u) * ((Mathf.PerlinNoise(u * 0.3f, 4) - 0.5f) * 0.5f));
            if (Top(line[^1]) < global::Tarn.Level - 0.06f) break; // the real water's edge, which Tarn.Out only draws roughly
        }
        Runnel(root, line, Top);
        // Stones in it and along it, each sunk a third of its height into the ground under it.
        for (int i = 2; i < line.Count - 4; i += 1 + rng.Next(3))
        {
            var d = (line[i + 1] - line[i - 1]).normalized;
            var aside = new Vector2(d.y, -d.x);
            float size = R(0.22f, 0.55f), off = rng.NextDouble() < 0.35 ? R(-0.15f, 0.15f) : (rng.Next(2) * 2 - 1) * R(0.35f, 0.7f);
            if (Mathf.Abs(off) < 0.2f) size *= 0.6f; // in the water only small ones, or it would be dammed
            var q = line[i] + aside * off;
            float low = Mathf.Min(Top(q + aside * 0.2f), Top(q - aside * 0.2f));
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/World/rock_{6 + rng.Next(7)}_look.prefab"), root);
            go.transform.SetPositionAndRotation(new Vector3(q.x, low - 0.12f * size, q.y), Quaternion.Euler(R(-10, 10), R(0, 360), R(-10, 10)));
            go.transform.localScale = new Vector3(size, size * 0.7f, size);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        // Built a second time on a world already built (TackleCheck.Run adds the tackle again to the saved scene), the paint of the first run
        // ends the course after a point or two: no mouth then, or line[^4] threw and every tackle check stopped (method, 2026-12-24).
        if (line.Count < 4) return;
        var mouth = line[^1] + (line[^1] - line[^4]).normalized * 0.2f;
        var rill = new GameObject("Rill", typeof(Rill)).transform;
        rill.SetParent(root, false);
        rill.GetComponent<Rill>().trickle = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Stream/trickle.wav");
        rill.position = new Vector3(mouth.x, global::Tarn.Level, mouth.y);
        Debug.Log($"LIES tarn rill at {rill.position}, from {line[0]} at {Top(line[0]):0.0} m, {line.Count * 0.3f:0.0} m long");
    }

    /// The water of the trickle: a narrow sheet of the brook's own water along `line` (from the top down), quick and broken where it is steep.
    static void Runnel(Transform root, System.Collections.Generic.List<Vector2> line, System.Func<Vector2, float> top)
    {
        const int across = 7;
        var s = new StreamBuilder.Shape();
        float laid = 0;
        for (int j = 0; j < line.Count; j++)
        {
            var d = (line[Mathf.Min(j + 1, line.Count - 1)] - line[Mathf.Max(j - 1, 0)]).normalized;
            var aside = new Vector2(d.y, -d.x);
            if (j > 0) laid += (line[j] - line[j - 1]).magnitude;
            float share = j / (line.Count - 1f);
            float half = Mathf.Lerp(0.3f, 0.55f, share) * (0.8f + 0.4f * Mathf.PerlinNoise(j * 0.27f, 3));
            float steep = Mathf.Clamp01((top(line[Mathf.Max(j - 1, 0)]) - top(line[Mathf.Min(j + 1, line.Count - 1)])) / 0.6f / 0.6f);
            // It thins out into the stones at its sides and where it enters the tarn, or it reads as a sheet laid on them.
            float ends = Mathf.Clamp01(j / 3f) * Mathf.SmoothStep(0, 1, (line.Count - 1 - j) / 5f);
            float speed = Mathf.Lerp(0.5f, 1.4f, steep) * Mathf.Clamp01((line.Count - 1 - j) / 3f + 0.2f);
            var down = new Vector3(d.x, 0, d.y);
            for (int i = 0; i < across; i++)
            {
                float t = i / (across - 1f) * 2 - 1;
                var q = line[j] + aside * (t * half);
                // Down the middle of the gully floor, the low line between the two sides.
                // Well above the ground: the terrain is drawn coarser further off and would rise through a film.
                float y = Mathf.Max(Mathf.Min(top(q), top(line[j]) + 0.08f) + 0.07f + 0.03f * (1 - t * t), global::Tarn.Level + 0.005f);
                s.points.Add(new Vector3(q.x, y, q.y));
                s.tangents.Add(new Vector4(down.x, -steep * 0.4f, down.z, 1));
                s.uvs.Add(new Vector2(t * half, laid));
                float middle = 1 - t * t * (0.85f + 0.3f * Mathf.PerlinNoise(laid * 1.3f, t + 5)); // ragged, not a ruled edge
                s.colours.Add(new Color(speed / 5, Mathf.Clamp01(steep * 0.8f + 0.3f * Mathf.PerlinNoise(laid * 0.9f, t * 2 + 11) - 0.05f) * Mathf.Clamp01(middle * 1.5f) * ends, 0, ends * Mathf.Clamp01(middle)));
            }
        }
        s.Weave(0, line.Count, across);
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
        // A straight trunk over a rounded bank was buried near the butt: lift it until it lies on the ground along its whole length, half sunk at most.
        const float bed = 0.12f;
        float lift = 0;
        for (float t = 0; t <= 1; t += 0.05f)
        {
            var at = Vector3.Lerp(from, to, t);
            lift = Mathf.Max(lift, Y(new Vector2(at.x, at.z)) + bed * (1 - t * 0.6f) - at.y);
        }
        from.y += lift; to.y += lift * 0.5f;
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
            var (thick, begins) = (src.uv2, src.uv3);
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
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetUVs(0, uvs); mesh.SetUVs(1, thick); mesh.SetUVs(2, begins); mesh.SetTangents(tangents);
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
        plate.transform.localScale = Vector3.one * 0.8f; // about four times the trunk across
        // Beside the tree, not under it: a LODGroup inside another hides the outer one's meshes. Turned only about the trunk, so the tree's scale carries over without shear.
        plate.transform.SetParent(tree.transform.parent, true);
        string ground = "Ground/forest_d.jpg", bumps = "Ground/forest_n.jpg";
        var looks = new[] { Earth("rootplate_soil", ground, bumps, new Color(0.40f, 0.31f, 0.23f), 0.12f), Wood("rootplate_root", new Color(0.55f, 0.47f, 0.38f), 0.28f),
            Earth("rootplate_stone", "Ground/rock_d.jpg", "Ground/rock_n.jpg", new Color(0.62f, 0.60f, 0.56f), 0.25f), Earth("rootplate_litter", ground, bumps, new Color(0.62f, 0.60f, 0.46f), 0.1f) };
        var soaked = looks.Select(m => Soaking(m)).ToArray();
        // Earth that has stood in the sun since the fall dries pale; the highest part of the plate first.
        var dried = Earth("rootplate_soil_dry", ground, bumps, new Color(0.66f, 0.58f, 0.48f), 0.05f);
        float high = plate.transform.position.y + 0.35f;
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
                var top = new System.Collections.Generic.List<int>();
                int which = System.Array.FindIndex(looks, m => f.GetComponent<MeshRenderer>().sharedMaterials[k].name.StartsWith(m.name));
                if (which < 0) which = 0;
                for (int i = 0; i < tris.Length; i += 3)
                {
                    float y = (world[tris[i]] + world[tris[i + 1]] + world[tris[i + 2]]) / 3;
                    (y < 0.12f ? under : which == 0 && y > high ? top : over).AddRange(new[] { tris[i], tris[i + 1], tris[i + 2] });
                }
                if (under.Count > 0) { parts.Add(under.ToArray()); materials.Add(soaked[which]); }
                if (over.Count > 0) { parts.Add(over.ToArray()); materials.Add(looks[which]); }
                if (top.Count > 0) { parts.Add(top.ToArray()); materials.Add(dried); }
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
        m.EnableKeyword("_TWIGS");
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
        }
        Shaded(go, parts, until);
        return go;
    }

    /// Levels for a model whose meshes `parts` go from near to far. Only a copy of the second level casts the shadow, at the two near levels, as the forest's firs do: the near mesh would be drawn again in every shadow map.
    internal static void Shaded(GameObject go, MeshRenderer[] parts, float[] until)
    {
        Renderer shade = null;
        foreach (var r in parts) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (parts.Length > 1)
        {
            var copy = Object.Instantiate(parts[1].gameObject, parts[1].transform.parent);
            copy.name = parts[1].name.Replace("_LOD", "_shadow");
            shade = copy.GetComponent<MeshRenderer>();
            shade.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        }
        else if (parts.Length == 1) parts[0].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        var group = go.AddComponent<LODGroup>();
        group.SetLODs(parts.Select((r, i) => new LOD(until[i], i < 2 && shade ? new Renderer[] { r, shade } : new Renderer[] { r })).ToArray());
        group.fadeMode = LODFadeMode.CrossFade;
        group.RecalculateBounds();
    }
}
