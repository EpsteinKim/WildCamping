using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Sets up the eastern shore camp around the player's start. Call it after Forest.Plant, because it clears rocks from the spot.
public static class CampBuilder
{
    const string Art = "Assets/Art/Camp/", World = "Assets/World/camp_";

    internal static Terrain land;
    internal static Transform camp;
    internal static Vector3 hearth;
    static readonly Dictionary<string, Material> skins = new();

    public static void Add(GameObject player, Terrain ground)
    {
        land = ground;
        Afresh();
        hearth = OnGround(player.transform.position + new Vector3(3.2f, 0, 3.4f));
        camp = new GameObject("Camp").transform;
        camp.position = hearth;
        Clear();

        var fire = Fire();
        Seat(Prop("stool", 1.5f, -20, -70, 0.01f), new Vector3(0, 0.442f, 0));
        Seat(Prop("seat", 1.75f, -105, 8, -0.15f), new Vector3(0, 0.2f, 0));
        var tent = Prop("tarp", 4.1f, 40, 62, 0, 0);
        Shade(tent);
        Bed(tent, Prop("bag", 0, 0, 0, 0, 0.5f));
        Prop("thermos", 1.75f, 30, 200);
        Prop("pot", 0.98f, 62, 30);
        Lantern(Prop("lantern", 1.3f, 14, 70)); // free of the fire, the crane, the stool and the tent, seen from the seat, the tent and the path to the bank
        var pile = Woodpile();
        Chopping();
        Airer();

        var camper = player.AddComponent<Camper>();
        var angler = player.GetComponent<Angler>();
        camper.fire = fire;
        camper.ground = ground;
        camper.woodpile = pile;
        camper.stickShape = Model("stick");
        camper.roasts = Roasts();
        camper.steam = Particles("Steam", camp, 2.2f, 0.5f, 0.05f, 0.35f, 0.04f);
        Debug.Log("CAMP ADDED " + hearth);
    }

    // --- placing

    internal static Vector3 OnGround(Vector3 p) => new(p.x, land.SampleHeight(p) + land.transform.position.y, p.z);

    /// Upright things lean with the ground by `follow` (0 to 1).
    internal static Quaternion Tilt(Vector3 p, float yaw, float follow)
    {
        var q = land.transform.InverseTransformPoint(p);
        var up = land.terrainData.GetInterpolatedNormal(q.x / land.terrainData.size.x, q.z / land.terrainData.size.z);
        return Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, up), follow) * Quaternion.Euler(0, yaw, 0);
    }

    /// Lets a copy of the tent cast its shadow, see ClothShade.
    internal static ClothShade Shade(Transform tent)
    {
        var lods = tent.GetComponentInChildren<LODGroup>().GetLODs();
        foreach (var r in lods.SelectMany(l => l.renderers)) r.shadowCastingMode = ShadowCastingMode.Off;
        var from = lods[1].renderers[0];
        var shade = new GameObject("Tent shadow", typeof(MeshFilter), typeof(MeshRenderer));
        shade.transform.SetParent(tent);
        shade.transform.SetPositionAndRotation(from.transform.position, from.transform.rotation);
        shade.transform.localScale = from.transform.localScale;
        shade.GetComponent<MeshFilter>().sharedMesh = from.GetComponent<MeshFilter>().sharedMesh;
        var cast = shade.GetComponent<MeshRenderer>();
        cast.sharedMaterials = from.sharedMaterials;
        cast.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        return shade.AddComponent<ClothShade>();
    }

    internal static void Bed(Transform tent, Transform bag)
    {
        // All of it under the cloth, 2.5 m long, the feet a hand's breadth from the open end: nobody leaves a sleeping bag in the rain, and out between the poles one still sees lake and sky.
        var bed = OnGround(tent.position + Quaternion.Euler(0, tent.eulerAngles.y + 180, 0) * Vector3.forward * 0.12f);
        bag.SetPositionAndRotation(bed, Quaternion.Euler(0, tent.eulerAngles.y + 180, 0));
        Lay(bag, tent); // its cloth sags inwards over the bed: taken for ground, it held the bed up in the air
    }

    /// Turns a bed to the ground under all of it and lifts it until nothing comes through its mat.
    internal static void Lay(Transform bag, Transform tent = null)
    {
        Physics.SyncTransforms();
        var on = new List<Vector3>();
        for (int i = -1; i <= 1; i++)
            for (int j = -4; j <= 4; j++)
                foreach (var hit in Physics.RaycastAll(bag.position + bag.rotation * new Vector3(i * 0.4f, 0, j * 0.25f) + Vector3.up * 0.5f, Vector3.down, 1.5f).OrderBy(h => h.distance))
                    if (!hit.collider.transform.IsChildOf(bag) && !(tent && hit.collider.transform.IsChildOf(tent))) { on.Add(Quaternion.Inverse(bag.rotation) * (hit.point - bag.position)); break; }
        if (on.Count < 27) Debug.LogWarning($"ground under only {on.Count} of 27 points of a bed at {bag.position}");
        if (on.Count == 0) return;
        // The best plane through what was found; level when that is too little to tell a slope.
        float across = 0, along = 0;
        var mid = on.Aggregate((p, q) => p + q) / on.Count;
        float xx = on.Sum(p => (p.x - mid.x) * (p.x - mid.x)), zz = on.Sum(p => (p.z - mid.z) * (p.z - mid.z)), xz = on.Sum(p => (p.x - mid.x) * (p.z - mid.z));
        float xy = on.Sum(p => (p.x - mid.x) * p.y), zy = on.Sum(p => (p.z - mid.z) * p.y), whole = xx * zz - xz * xz;
        if (on.Count >= 9 && whole > 0.01f) (across, along) = ((xy * zz - zy * xz) / whole, (zy * xx - xy * xz) / whole);
        float high = on.Max(p => p.y - across * p.x - along * p.z);
        bag.SetPositionAndRotation(bag.position + Vector3.up * (high - 0.02f), bag.rotation * Quaternion.FromToRotation(Vector3.up, new Vector3(-across, 1, -along)));
    }

    /// `away` metres from the fire in direction `bearing` (0 is inland, away from the lake; 90 is north).
    internal static Transform Prop(string name, float away, float bearing, float yaw, float sink = 0, float follow = 1)
    {
        var t = ((GameObject)PrefabUtility.InstantiatePrefab(Model(name))).transform;
        t.SetParent(camp);
        var at = OnGround(hearth + Quaternion.Euler(0, -bearing, 0) * Vector3.right * away);
        t.SetPositionAndRotation(at + Vector3.down * sink, Tilt(at, yaw, follow));
        return t;
    }

    static void Clear()
    {
        var data = land.terrainData;
        Vector3 size = data.size, origin = land.transform.position;
        var middle = hearth + new Vector3(1.6f, 0, 1.2f);
        data.SetTreeInstances(data.treeInstances.Where(t =>
        {
            var at = origin + Vector3.Scale(t.position, size) - middle;
            return new Vector2(at.x, at.z).sqrMagnitude > 8.5f * 8.5f;
        }).ToArray(), true);

        // Trodden ground: pebbles instead of grass, which also keeps plants from growing through the tent.
        int res = data.alphamapResolution, wide = 10;
        float cell = size.x / res;
        int x0 = (int)((middle.x - origin.x) / cell) - wide / 2, z0 = (int)((middle.z - origin.z) / cell) - wide / 2;
        var paint = data.GetAlphamaps(x0, z0, wide, wide);
        for (int z = 0; z < wide; z++)
            for (int x = 0; x < wide; x++)
            {
                var at = new Vector2(origin.x + (x0 + x + 0.5f) * cell - middle.x, origin.z + (z0 + z + 0.5f) * cell - middle.z);
                float bare = Mathf.Clamp01((5.6f - at.magnitude + Mathf.PerlinNoise(x * 0.6f, z * 0.6f) * 1.6f) / 2.4f);
                for (int k = 0; k < data.alphamapLayers; k++) paint[z, x, k] = Mathf.Lerp(paint[z, x, k], k == 3 ? 1 : 0, bare);
            }
        data.SetAlphamaps(x0, z0, paint);
    }

    /// Last of all paint (ShoreBuilder): others lay turf and moss over half the pebbles above, and what was left ended there as if cut, a white island. A trodden camp is brown earth with pebbles pressed into it, thinning out over some metres.
    internal static void Trodden()
    {
        var data = land.terrainData;
        int res = data.alphamapResolution;
        float cell = data.size.x / res;
        var middle = hearth + new Vector3(1.6f, 0, 1.2f) - land.transform.position;
        int wide = Mathf.CeilToInt(20 / cell), x0 = (int)(middle.x / cell) - wide / 2, z0 = (int)(middle.z / cell) - wide / 2;
        var paint = data.GetAlphamaps(x0, z0, wide, wide);
        for (int z = 0; z < wide; z++)
            for (int x = 0; x < wide; x++)
            {
                var at = new Vector2((x0 + x + 0.5f) * cell - middle.x, (z0 + z + 0.5f) * cell - middle.z);
                float bare = Mathf.Clamp01((8 - at.magnitude + (Mathf.PerlinNoise(x * 0.7f + 3, z * 0.7f + 5) - 0.5f) * 4) / 4);
                for (int k = 0; k < data.alphamapLayers; k++) paint[z, x, k] = Mathf.Lerp(paint[z, x, k], k == 3 ? 0.4f : k == 1 ? 0.54f : k == 0 ? 0.06f : 0, bare);
            }
        data.SetAlphamaps(x0, z0, paint);
        Strewn();
    }

    // --- fire

    static Campfire Fire()
    {
        var root = new GameObject("Campfire").transform;
        root.SetParent(camp);
        root.position = hearth;
        root.gameObject.AddComponent<CampSpot>().kind = CampSpot.Kind.Fire;
        // Solid, so that nobody walks into the flames.
        var keep = root.gameObject.AddComponent<CapsuleCollider>();
        keep.radius = 0.36f; keep.height = 0.78f; keep.center = Vector3.up * 0.22f;

        // A ring of shore stones, each turned and sunk a little.
        var rng = new System.Random(12);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        float angle = 0;
        while (angle < 345)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/World/rock_{rng.Next(13)}_look.prefab");
            var stone = ((GameObject)PrefabUtility.InstantiatePrefab(model)).transform;
            stone.SetParent(root);
            var box = stone.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.size;
            float want = R(0.2f, 0.3f), scale = want / Mathf.Max(box.x, box.z);
            stone.localScale = new Vector3(scale, Mathf.Clamp(R(0.15f, 0.2f) / box.y, scale * 0.7f, scale * 1.6f), scale);
            angle += want / 0.53f * Mathf.Rad2Deg * 0.43f;
            var at = OnGround(hearth + Quaternion.Euler(0, angle, 0) * Vector3.forward * R(0.5f, 0.55f));
            stone.SetPositionAndRotation(at, Quaternion.Euler(R(-12, 12), angle + (box.z > box.x ? 90 : 0) + R(-20, 20), R(-12, 12)));
            angle += want / 0.53f * Mathf.Rad2Deg * 0.43f;
        }

        var ash = Prop("ash", 0, 0, 35);
        ash.SetParent(root);
        Object.DestroyImmediate(ash.GetComponent<Collider>());

        var fire = root.gameObject.AddComponent<Campfire>();
        fire.grain = Noise();
        fire.logShapes = new[] { Model("split_0"), Model("split_1"), Model("split_2") };

        Coals(fire);

        var twigs = new List<Renderer>();
        for (int i = 0; i < 6; i++)
        {
            var twig = ((GameObject)PrefabUtility.InstantiatePrefab(Model("branch_" + i % 2))).transform;
            twig.SetParent(root);
            twig.localScale = Vector3.one * 0.36f;
            twig.SetPositionAndRotation(hearth + Quaternion.Euler(0, i * 60, 0) * new Vector3(0.09f, 0.13f, 0), Quaternion.Euler(0, i * 60 + R(-20, 20) + 90, 0) * Quaternion.Euler(R(18, 30), 0, R(0, 360)));
            Object.DestroyImmediate(twig.GetComponent<Collider>());
            twigs.AddRange(twig.GetComponentsInChildren<Renderer>());
        }
        fire.kindling = twigs.ToArray();

        var whole = GameObject.CreatePrimitive(PrimitiveType.Cube);
        whole.name = "Flame";
        Object.DestroyImmediate(whole.GetComponent<Collider>());
        whole.transform.SetParent(root);
        whole.transform.localScale = new Vector3(1.5f, 2.2f, 1.5f);
        whole.transform.position = hearth + Vector3.up * (1.1f + 0.06f);
        fire.flame = whole.GetComponent<MeshRenderer>();
        fire.flame.sharedMaterial = Asset("flame", "WildCamping/Flame");
        fire.flame.shadowCastingMode = ShadowCastingMode.Off;

        fire.smoke = Particles("Smoke", root, 7.5f, 1.15f, 0.2f, 2.9f, 0.1f);
        fire.sparks = Particles("Sparks", root, 0.5f, 1.9f, 0.002f, 0.0012f, 0.14f, true); // points under 2 mm, gone within half a second (Campfire.Points)

        var glow = new GameObject("Firelight");
        glow.transform.SetParent(root, false);
        var more = glow.AddHDLight(LightType.Point);
        more.SetRange(16);
        more.shapeRadius = 0.25f; // wide, so the logs right under it do not burn out white
        more.SetShadowResolutionOverride(true);
        more.SetShadowResolution(128); // coarse, for the edge is five of its points wide whatever shapeRadius says: at 512 a fish threw a shadow like a knife, and a fire is half a metre wide
        more.normalBias = 2; // at 0.75 the edge of light and shade ran in teeth over a hand or a fish beside the fire
        more.shadowNearPlane = 0.12f;
        fire.glow = glow.GetComponent<Light>();
        fire.glow.shadows = LightShadows.Soft;
        fire.glow.useColorTemperature = true;
        fire.glow.lightUnit = LightUnit.Candela;
        fire.glow.enabled = false;
        fire.cook = CookLight(root);
        return fire;
    }

    /// Stones round a hearth in use: black with soot on the side to the fire, brown-grey with dust elsewhere, and no moss. Fresh granite there outshone the flame by night.
    /// Told to the stones' own shader by the colours of their points, as StreamBuilder tells it what lies in the water: red how pale, green 0 (0.06 in the ring: little earth on them), blue how wet, no moss.
    /// The ring becomes one thing of one material (the stones stay for their colliders); beside it the block with the first page and the two stones in the ashes. Last, for StoneBuilder measures the ring.
    internal static void Soot()
    {
        var fire = Object.FindAnyObjectByType<Campfire>().transform;
        var coals = fire.position + Vector3.up * 0.2f;
        if (fire.Find("Ring of stones") is { } old) Object.DestroyImmediate(old.gameObject);

        // Pale lichen grows where the clouds' red is high (Boulder.hlsl). None lives where a fire burns, and by its light the crust on the block shone like a lamp. The ground's own clouds, a quarter as fine, with little red.
        var clouds = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/World/Ground noise.asset");
        var bare = new Texture2D(clouds.width / 4, clouds.height / 4, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
        bare.SetPixels32(clouds.GetPixels32(2).Select(c => new Color32((byte)(c.r * 0.45f), c.g, c.b, c.a)).ToArray());
        bare.Apply();
        AssetDatabase.CreateAsset(bare, World + "hearth_noise.asset");

        Material Dusty(Material from, bool plain = false)
        {
            string path = World + "hearth_" + (plain ? "ring" : from.name) + ".mat";
            var made = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!made) AssetDatabase.CreateAsset(made = new Material(from), path); else made.CopyPropertiesFromMaterial(from);
            Forest.Boulder(made); // it alone reads the colours of the points
            made.SetTexture("_GroundNoise", bare);
            made.SetColor("_BaseColor", new Color(1, 0.9f, 0.77f) * (from.name.Contains("slab") ? 1 : 0.72f)); // the block with the first page outshone the stones next to the fire
            if (!plain) return made;
            // Without the scan's own pictures: they show moss, and its strands in brown made clods with hair of the stones. The shader's grain is enough at this size.
            foreach (var picture in new[] { "_BaseColorMap", "_NormalMap", "_MaskMap" }) made.SetTexture(picture, null);
            made.SetColor("_BaseColor", new Color(0.6f, 0.555f, 0.495f)); // at 0.5 a black ring in the evening's gravel
            return made;
        }
        // The scans' moss made every normal of the coarse looks point another way, and light and soot ran along their thin triangles like combed hair: each takes the mean of what lies within two or three centimetres.
        Vector3[] Even(Mesh mesh)
        {
            var (points, normals, cells) = (mesh.vertices, mesh.normals, new Dictionary<Vector3Int, Vector3>());
            Vector3Int Cell(Vector3 p) => Vector3Int.FloorToInt(p / 0.022f);
            for (int i = 0; i < points.Length; i++) cells[Cell(points[i])] = cells.GetValueOrDefault(Cell(points[i])) + normals[i];
            return points.Select((p, i) =>
            {
                var sum = normals[i];
                for (int k = 0; k < 27; k++) if (cells.TryGetValue(Cell(p) + new Vector3Int(k % 3 - 1, k / 3 % 3 - 1, k / 9 - 1), out var n) && Vector3.Dot(n, normals[i]) > 0) sum += n;
                return sum.normalized;
            }).ToArray();
        }
        // Points and normals as they stand in the world.
        Color[] Sooted(Mesh mesh, Matrix4x4 to, float green = 0)
        {
            var turn = to.inverse.transpose;
            var normals = Even(mesh);
            return mesh.vertices.Select((v, i) =>
            {
                Vector3 p = to.MultiplyPoint3x4(v), way = coals - p;
                float away = new Vector2(way.x, way.z).magnitude, patchy = Mathf.PerlinNoise(p.x * 23 + p.y * 17, p.z * 23 - p.y * 11);
                float licked = Mathf.SmoothStep(0, 1, Vector3.Dot(turn.MultiplyVector(normals[i]).normalized, way.normalized) * 1.3f + 0.2f + (patchy - 0.5f) * 0.7f) * Mathf.InverseLerp(0.85f, 0.45f, away);
                licked *= 1 - Mathf.InverseLerp(0.075f, 0.03f, p.y - fire.position.y + (patchy - 0.5f) * 0.04f) * 0.7f; // ash on its feet
                return new Color(Mathf.Lerp(Mathf.Lerp(0.55f, 1.15f, Mathf.PerlinNoise(p.x * 4 + 9, p.z * 4)) + 0.2f * patchy, 0.22f, licked), green, Mathf.Lerp(0.06f, 0.2f, licked), 0); // a little wet too: it takes the pale lichen away, and soot baked on has some glaze
            }).ToArray();
        }

        // The stones' middle look for near, their last for far: the finest has 8,000 triangles for a stone of 25 cm, and there are fifteen.
        var ring = fire.Cast<Transform>().Where(t => System.Text.RegularExpressions.Regex.IsMatch(t.name, @"^rock_\d+_look")).ToArray();
        // A little smaller about its own middle, each stands by itself with a dark gap beside it; touching, they were one wall.
        Matrix4x4 Apart(Renderer r) => Matrix4x4.Translate(r.transform.position) * Matrix4x4.Scale(new Vector3(0.86f, 1, 0.86f)) * Matrix4x4.Translate(-r.transform.position);
        var whole = new GameObject("Ring of stones").transform;
        whole.SetParent(fire, false);
        var lods = new List<LOD>();
        foreach (var (look, until) in new[] { ("_LOD1", 0.12f), ("_LOD2", 0.01f) })
        {
            var skins = ring.SelectMany(t => t.GetComponentsInChildren<MeshRenderer>(true)).Where(r => r.name.EndsWith(look)).ToArray();
            var mesh = new Mesh();
            mesh.CombineMeshes(skins.Select(r => new CombineInstance { mesh = r.GetComponent<MeshFilter>().sharedMesh, transform = whole.worldToLocalMatrix * Apart(r) * r.localToWorldMatrix }).ToArray(), true, true);
            mesh.normals = Even(mesh);
            mesh.colors = Sooted(mesh, whole.localToWorldMatrix, 0.06f);
            var go = new GameObject("ring" + look, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(whole, false);
            go.GetComponent<MeshFilter>().sharedMesh = Kept(mesh, "hearth_ring" + look);
            go.GetComponent<MeshRenderer>().sharedMaterial = Dusty(skins[0].sharedMaterial, true);
            lods.Add(new LOD(until, new Renderer[] { go.GetComponent<MeshRenderer>() }));
        }
        whole.gameObject.AddComponent<LODGroup>().SetLODs(lods.ToArray());
        foreach (var t in ring)
        {
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true)) r.enabled = false;
            foreach (var g in t.GetComponentsInChildren<LODGroup>()) g.enabled = false;
        }

        int n = 0;
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(r => r.enabled && r.name.StartsWith("rock_") && !r.transform.IsChildOf(fire)))
        {
            bool ashes = r.transform.parent && r.GetComponentsInParent<Transform>().Any(t => t.name == "Stone in the ashes"), block = r.bounds.size.x > 1.5f && r.sharedMaterial.name.Contains("rock_moss") && Vector3.Distance(r.bounds.center, fire.position) < 3.5f;
            if (!ashes && !block || r.sharedMaterial.name.StartsWith("hearth_")) continue;
            var filter = r.GetComponent<MeshFilter>();
            var mesh = Object.Instantiate(filter.sharedMesh);
            mesh.colors = Sooted(mesh, r.localToWorldMatrix, block ? 0 : 0.06f);
            filter.sharedMesh = Kept(mesh, $"hearth_stone_{(block ? "block" : r.bounds.center.x < fire.position.x - 0.33f ? "a" : "b")}{r.name[^5..]}");
            r.sharedMaterial = Dusty(r.sharedMaterial, !block);
            n++;
        }
        // The slab for cooking has been used for years: greasy and dark in the middle, a little soot at the rim.
        foreach (var r in fire.parent.Cast<Transform>().Where(t => t.name == "Flat stone").SelectMany(t => t.GetComponentsInChildren<MeshRenderer>(true)).Where(r => !r.sharedMaterial.name.StartsWith("hearth_")))
        {
            var filter = r.GetComponent<MeshFilter>();
            var mesh = Object.Instantiate(filter.sharedMesh);
            mesh.colors = mesh.vertices.Select(v =>
            {
                float patchy = Mathf.PerlinNoise(v.x * 13 + 40, v.z * 13 + 40) * 0.6f + Mathf.PerlinNoise(v.x * 41 + 9, v.z * 41 + 9) * 0.4f;
                float grease = v.y < -0.01f ? 0 : Mathf.SmoothStep(0, 1, 1.45f - new Vector2(v.x / HotStone.Wide, v.z / HotStone.Deep).magnitude * 2.6f + (patchy - 0.5f) * 1.1f);
                return new Color(Mathf.Lerp(0.62f + 0.2f * patchy, 0.36f, grease), 0.06f, Mathf.Lerp(0.06f, 0.16f, grease), 0);
            }).ToArray();
            filter.sharedMesh = Kept(mesh, "hearth_slab_" + r.name[^2..]);
            r.sharedMaterial = Dusty(r.sharedMaterial);
        }
        Footed(GameObject.Find("camp_tarp").transform, "tent_stones");
        Strewn();
        Debug.Log($"SOOT on {ring.Length} stones of the ring, {lods.Count} looks, and {n} looks of stones beside it");
    }

    /// On a flat picture of pebbles nothing rises, hides a foot or throws a shade: the first thing by which a judge knew the whole camp for a game.
    /// The shore's own cobbles, as large as those in the picture and each clad in one of them, lie against whatever stands there and in drifts between. One mesh without colliders; without shadows from 8 m, gone from 22 m.
    /// (Clad in the rock's picture, as at the shore, they were chalky buns on a print.) x, y and radius of whole pebbles in pebble_d.jpg, of 1024.
    static readonly (int x, int y, int r)[] Pebbles = { (124, 356, 26), (372, 968, 26), (930, 949, 26), (72, 438, 24), (784, 669, 24), (223, 919, 22), (394, 106, 24), (292, 67, 22), (556, 678, 19), (937, 359, 21), (671, 545, 20), (922, 564, 17),
        (532, 389, 21), (242, 374, 20), (956, 787, 20), (676, 792, 24), (774, 106, 20), (871, 475, 23), (743, 890, 22), (183, 875, 20), (729, 686, 21), (504, 87, 18), (308, 344, 16), (995, 308, 17) };

    internal static void Strewn()
    {
        if (GameObject.Find("camp_strewn") is { } before) Object.DestroyImmediate(before);
        var rng = new System.Random(23);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
        var kinds = Enumerable.Range(0, 4).Select(i => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Shore/cobble_{i}.fbx").GetComponentsInChildren<MeshFilter>().OrderBy(f => f.name).ToArray()).ToArray();
        // What stands there, with the points by which it touches the ground.
        string[] open = { "tarp", "stool", "airer", "ring_", "rest", "tent_stones", "crane", "Fish rack" }; // hollow: stones may lie between their feet
        var things = camp.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled && (r.bounds.center - hearth).magnitude < 7 && !r.name.Contains("LOD2") && !r.name.Contains("LOD3")).Select(r =>
        {
            var mesh = r.GetComponent<MeshFilter>().sharedMesh;
            var low = mesh.vertices.Select(r.transform.TransformPoint).Where(v => Mathf.Abs(v.y - OnGround(v).y) < 0.025f).ToArray();
            return (r, low, solid: !r.GetComponentsInParent<Transform>().Any(t => open.Any(t.name.Contains)));
        }).ToArray();
        var laid = new List<CombineInstance>();
        var spots = new List<(Vector3 at, float size)>();
        bool Lay(Vector3 at, float size)
        {
            at = OnGround(at);
            if (new Vector2(at.x - hearth.x, at.z - hearth.z).magnitude < 0.72f || spots.Any(s => (s.at - at).magnitude < (s.size + size) * 0.42f)) return false; // the ash is raked clean
            foreach (var (thing, _, solid) in things)
            {
                if (!solid) continue;
                var box = thing.localBounds; var scale = thing.transform.lossyScale;
                box.Expand(new Vector3(size * 0.5f / Mathf.Abs(scale.x), size * 0.5f / Mathf.Abs(scale.y), size * 0.5f / Mathf.Abs(scale.z)));
                if (box.Contains(thing.transform.InverseTransformPoint(at + Vector3.up * size * 0.3f))) return false;
            }
            var (shape, own, whole) = Cobble(kinds[rng.Next(4)][size > 0.17f ? 0 : 1]);
            float scaled = size / Mathf.Max(whole.size.x, whole.size.z), flat = scaled * R(0.65f, 0.85f); // water has worn them flat
            laid.Add(new CombineInstance { mesh = shape, transform = Matrix4x4.TRS(at - Vector3.up * (whole.min.y + whole.size.y * R(0.42f, 0.64f)) * flat, Quaternion.Euler(R(-9, 9), R(0, 360), R(-9, 9)), new Vector3(scaled, flat, scaled)) * own });
            spots.Add((at, size));
            return true;
        }
        // One clad in a pebble of the picture, and what turns it upright.
        (Mesh shape, Matrix4x4 own, Bounds whole) Cobble(MeshFilter kind)
        {
            var own = Matrix4x4.TRS(Vector3.zero, kind.transform.rotation, kind.transform.lossyScale);
            var shape = Object.Instantiate(kind.sharedMesh);
            var points = shape.vertices.Select(own.MultiplyPoint3x4).ToArray();
            var whole = GeometryUtility.CalculateBounds(points, Matrix4x4.identity);
            var (x, y, r) = Pebbles[rng.Next(Pebbles.Length)];
            shape.uv = points.Select(p => new Vector2(x + (p.x - whole.center.x) / whole.extents.x * r, 1024 - y + (p.z - whole.center.z) / whole.extents.z * r) / 1024).ToArray();
            shape.RecalculateTangents();
            return (shape, own, whole);
        }
        foreach (var (r, low, _) in things)
        {
            if (low.Length == 0) continue;
            float round = Mathf.Clamp(r.bounds.size.x + r.bounds.size.z, 0.2f, 3);
            for (int i = 0, n = Mathf.RoundToInt(round * 9); i < n; i++)
            {
                var foot = low[rng.Next(low.Length)];
                var away = foot - r.bounds.center; away.y = 0;
                float size = R(0.045f, 0.07f + 0.06f * Mathf.Min(round, 1.4f));
                Lay(foot + away.normalized * size * R(0.4f, 0.9f), size);
            }
        }
        // Round the ring, where its ash thins out in specks over the picture.
        for (int i = 0; i < 70; i++) Lay(hearth + Quaternion.Euler(0, R(0, 360), 0) * Vector3.forward * R(0.74f, 0.98f), R(0.05f, 0.13f));
        int feet = spots.Count;
        var middle = hearth + new Vector3(1.6f, 0, 1.2f);
        var (data, origin) = (land.terrainData, land.transform.position);
        for (int i = 0; i < 1400; i++)
        {
            float turn = R(0, 6.283f), far = 5.5f * Mathf.Sqrt(R(0, 1)), roll = R(0, 1);
            var at = middle + new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn)) * far;
            if (Mathf.PerlinNoise(at.x * 0.9f + 7, at.z * 0.9f + 3) < R(0.36f, 0.76f)) continue; // in drifts, bare between
            int x = (int)((at.x - origin.x) / data.size.x * data.alphamapWidth), z = (int)((at.z - origin.z) / data.size.z * data.alphamapHeight);
            if (data.GetAlphamaps(x, z, 1, 1)[0, 0, 3] < 0.25f) continue;
            Lay(at, Mathf.Lerp(0.05f, 0.23f, roll * roll * roll));
        }
        var heap = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        heap.CombineMeshes(laid.ToArray(), true, true);
        heap.colors = laid.SelectMany((c, i) => { float tone = R(0.11f, 0.24f) * Mathf.Lerp(0.6f, 1, Mathf.InverseLerp(0.05f, 0.12f, spots[i].size)); /* what is small lies deeper between the others: after sunset it was the palest */ return Enumerable.Repeat(new Color(tone, 0, 0, 0), c.mesh.vertexCount); }).ToArray(); // red, for WetBed.hlsl: as dark as Ground.hlsl makes the picture
        var group = new GameObject("camp_strewn", typeof(LODGroup)).GetComponent<LODGroup>();
        group.transform.SetParent(camp);
        var mesh = Kept(heap, "strewn");
        foreach (var c in laid) Object.DestroyImmediate(c.mesh);
        var skin = ShoreBuilder.Stone("camp_strewn", Color.white, "Assets/Art/Ground/pebble");
        Renderer Put(string name, ShadowCastingMode shadow)
        {
            var o = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            o.transform.SetParent(group.transform);
            o.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = o.GetComponent<MeshRenderer>();
            (r.sharedMaterial, r.shadowCastingMode) = (skin, shadow);
            return r;
        }
        Renderer near = Put("strewn near", ShadowCastingMode.On), plain = Put("strewn far", ShadowCastingMode.Off);
        // Four more for the corners of the tarpaulin over the wood (CampWeather), each standing on its own middle.
        var camper = Object.FindAnyObjectByType<Camper>();
        camper.cobbled = skin;
        camper.cobbles = kinds.Select((k, i) =>
        {
            var (shape, own, whole) = Cobble(k[1]);
            float scaled = (0.17f + 0.015f * i) / Mathf.Max(whole.size.x, whole.size.z);
            var one = new Mesh();
            one.CombineMeshes(new[] { new CombineInstance { mesh = shape, transform = Matrix4x4.Scale(new Vector3(scaled, scaled * 0.7f, scaled)) * Matrix4x4.Translate(new Vector3(-whole.center.x, -whole.min.y, -whole.center.z)) * own } }, true, true);
            one.colors = Enumerable.Repeat(new Color(0.2f, 0, 0, 0), one.vertexCount).ToArray();
            Object.DestroyImmediate(shape);
            return Kept(one, $"tarp_stone_{i}");
        }).ToArray();
        EditorUtility.SetDirty(camper);
        group.SetLODs(new[] { new LOD(0.5f, new[] { near }), new LOD(0.1f, new[] { plain }) });
        group.RecalculateBounds();
        float At(float metres) => group.size / (2 * metres * Mathf.Tan(32.5f * Mathf.Deg2Rad));
        group.SetLODs(new[] { new LOD(Mathf.Min(0.95f, At(8)), new[] { near }), new LOD(At(22), new[] { plain }) });
        Debug.Log($"STREWN {spots.Count} stones, {feet} of them at feet, {mesh.triangles.Length / 3} triangles");
    }

    /// Poles do not stand by themselves in shingle: whoever sets them up lays stones round their feet. Without them each stood as if cut off on a picture of pebbles.
    internal static void Footed(Transform thing, string name)
    {
        if (GameObject.Find(name) is { } before) Object.DestroyImmediate(before);
        var wood = thing.GetComponentInChildren<LODGroup>().GetLODs()[0].renderers[0];
        var (shape, feet) = (wood.GetComponent<MeshFilter>().sharedMesh, new List<List<Vector3>>());
        var at = shape.vertices.Select(wood.transform.TransformPoint).ToArray();
        var over = at.Select(p => p.y - OnGround(p).y).ToArray();
        for (int k = 0; k < shape.subMeshCount; k++)
        {
            if (!wood.sharedMaterials[k].name.EndsWith("pole")) continue;
            var tri = shape.GetTriangles(k);
            for (int i = 0; i < tri.Length; i++)
            {
                int a = tri[i], b = tri[i % 3 == 2 ? i - 2 : i + 1];
                if (over[a] > 0 == over[b] > 0) continue;
                var p = Vector3.Lerp(at[a], at[b], over[a] / (over[a] - over[b])); // where the wood goes into the ground
                if (feet.FirstOrDefault(f => (f[0] - p).sqrMagnitude < 0.02f) is { } near) near.Add(p); else feet.Add(new List<Vector3> { p });
            }
        }
        var rng = new System.Random(5);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
        var (laid, rough) = (new List<CombineInstance>(), new List<CombineInstance>());
        foreach (var foot in feet)
        {
            var mid = foot.Aggregate((p, q) => p + q) / foot.Count;
            if (foot.Max(p => (p - mid).magnitude) < 0.0165f) continue; // a stake
            for (int i = 0, turn = rng.Next(360); i < 3; i++)
            {
                var look = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/World/rock_{6 + rng.Next(7)}_look.prefab");
                var part = look.GetComponentsInChildren<MeshFilter>(true).First(m => m.name.EndsWith("_LOD2"));
                var box = part.sharedMesh.bounds.size;
                float want = R(0.11f, 0.19f), size = want / Mathf.Max(box.x, box.z);
                var spot = OnGround(mid + Quaternion.Euler(0, turn + i * 120 + R(-25, 25), 0) * Vector3.forward * (want * 0.42f + 0.02f));
                var put = Matrix4x4.TRS(spot, Tilt(spot, R(0, 360), 1), Vector3.one * size) * look.transform.worldToLocalMatrix * part.transform.localToWorldMatrix;
                laid.Add(new CombineInstance { mesh = part.sharedMesh, transform = put });
                rough.Add(new CombineInstance { mesh = Coarse(part.sharedMesh), transform = put });
            }
        }
        var stones = new GameObject(name, typeof(LODGroup)).GetComponent<LODGroup>();
        stones.transform.SetParent(camp);
        Renderer Heap(List<CombineInstance> from, string called)
        {
            var heap = new Mesh();
            heap.CombineMeshes(from.ToArray(), true, true);
            heap.colors = heap.vertices.Select(v => new Color(Mathf.Lerp(0.9f, 2.1f, Mathf.PerlinNoise(v.x * 5, v.z * 5)), 0, 0.05f, 0)).ToArray();
            var o = new GameObject(called, typeof(MeshFilter), typeof(MeshRenderer));
            o.transform.SetParent(stones.transform);
            o.GetComponent<MeshFilter>().sharedMesh = Kept(heap, called);
            o.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(World + "hearth_rock_moss_set_02.mat"); // Soot made it: without moss
            Debug.Log($"STONES {from.Count} as {called}, {heap.triangles.Length / 3} triangles");
            return o.GetComponent<MeshRenderer>();
        }
        Renderer whole = Heap(laid, name), far = Heap(rough, name + "_far");
        far.shadowCastingMode = ShadowCastingMode.Off;
        stones.SetLODs(new[] { new LOD(0.5f, new[] { whole }), new LOD(0.1f, new[] { far }) });
        stones.RecalculateBounds(); // the object itself stands at the middle of the world
        // The rough look without a shadow from 15 m, nothing from 30 m, where a stone is five pixels: the share of the picture's height the whole heap takes there at 65 degrees.
        float At(float metres) => stones.size / (2 * metres * Mathf.Tan(32.5f * Mathf.Deg2Rad));
        stones.SetLODs(new[] { new LOD(At(15), new[] { whole }), new LOD(At(30), new[] { far }) });
    }

    /// A stone for afar: all points within a quarter of its size become one.
    static Mesh Coarse(Mesh fine)
    {
        float cell = fine.bounds.size.magnitude / 5;
        var (at, first) = (fine.vertices, new Dictionary<Vector3Int, int>());
        var to = at.Select((p, i) => first.TryGetValue(Vector3Int.RoundToInt(p / cell), out int j) ? j : first[Vector3Int.RoundToInt(p / cell)] = i).ToArray();
        var kept = first.Values.OrderBy(i => i).ToList();
        var place = kept.Select((old, now) => (old, now)).ToDictionary(p => p.old, p => p.now);
        var tri = fine.triangles.Select(i => place[to[i]]).ToArray();
        T[] Of<T>(T[] all) => all.Length == 0 ? all : kept.Select(i => all[i]).ToArray();
        return new Mesh
        {
            vertices = Of(at), normals = Of(fine.normals), tangents = Of(fine.tangents), uv = Of(fine.uv),
            triangles = Enumerable.Range(0, tri.Length / 3).Where(k => tri[3 * k] != tri[3 * k + 1] && tri[3 * k + 1] != tri[3 * k + 2] && tri[3 * k] != tri[3 * k + 2]).SelectMany(k => new[] { tri[3 * k], tri[3 * k + 1], tri[3 * k + 2] }).ToArray(),
        };
    }

    /// Into the file that is there: made anew it would leave whatever already shows it without a mesh.
    static Mesh Kept(Mesh mesh, string name)
    {
        mesh.name = name;
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(World + name + ".asset");
        if (old) { EditorUtility.CopySerialized(mesh, old); old.colors = mesh.colors; } else AssetDatabase.CreateAsset(mesh, World + name + ".asset"); // the colours once more: a mesh that is on the screen already kept its old ones there
        return old ? old : mesh;
    }

    /// The light the flames and coals throw on the near side of a fish held in them: small, warm, without shadows, on only while it roasts (Camper).
    internal static Light CookLight(Transform root)
    {
        var go = new GameObject("Cook's light");
        go.transform.SetParent(root, false);
        var data = go.AddHDLight(LightType.Point);
        data.SetRange(1.6f);
        data.shapeRadius = 0.15f;
        var light = go.GetComponent<Light>();
        (light.shadows, light.useColorTemperature, light.colorTemperature, light.lightUnit, light.enabled) = (LightShadows.None, true, 1900, LightUnit.Candela, false);
        return light;
    }

    internal static ParticleSystem Particles(string name, Transform parent, float life, float rise, float from, float to, float wide, bool spark = false)
    {
        var ps = new GameObject(name).AddComponent<ParticleSystem>();
        ps.transform.SetParent(parent, false);
        ps.transform.localPosition = Vector3.up * 0.3f;
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
        main.startSpeed = 0;
        main.startSize = new ParticleSystem.MinMaxCurve(Mathf.Max(from, to) * 0.75f, Mathf.Max(from, to));
        main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 250;
        main.gravityModifier = 0;
        main.startColor = Color.white;
        var rate = ps.emission;
        rate.rateOverTime = 0;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = wide;
        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        // Rising air slows as it cools.
        var push = ps.forceOverLifetime;
        push.enabled = true;
        push.space = ParticleSystemSimulationSpace.World;
        push.y = new ParticleSystem.MinMaxCurve(rise * 2.2f, new AnimationCurve(new Keyframe(0, 1), new Keyframe(0.18f, 0.1f), new Keyframe(1, 0)));
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, spark ? AnimationCurve.Linear(0, 1, 1, 0.5f) : new AnimationCurve(new Keyframe(0, from / to), new Keyframe(0.4f, 0.55f), new Keyframe(1, 1)));
        var curl = ps.noise;
        curl.enabled = true;
        curl.strength = spark ? 0.9f : 0.22f;
        curl.frequency = spark ? 1.6f : 0.5f;
        curl.scrollSpeed = 0.5f;
        var colour = ps.colorOverLifetime;
        colour.enabled = true;
        var fade = new Gradient();
        if (spark) fade.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(0.35f, 0.35f, 0.35f), 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.6f), new GradientAlphaKey(0, 1) });
        else fade.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.12f), new GradientAlphaKey(0.45f, 0.5f), new GradientAlphaKey(0, 1) });
        colour.color = fade;
        var look = ps.GetComponent<ParticleSystemRenderer>();
        look.sharedMaterial = Asset(spark ? "spark" : "smoke", "WildCamping/Smoke");
        look.sharedMaterial.SetFloat("_Spark", spark ? 1 : 0);
        look.shadowCastingMode = ShadowCastingMode.Off;
        look.maxParticleSize = 3;
        if (spark) { look.renderMode = ParticleSystemRenderMode.Stretch; look.velocityScale = 0.006f; look.lengthScale = 1; }
        return ps;
    }

    // --- things

    static void Seat(Transform what, Vector3 top)
    {
        var spot = what.gameObject.AddComponent<CampSpot>();
        spot.kind = CampSpot.Kind.Seat;
        spot.top = top;
    }

    /// On the wick, whose end is at 8.3 cm (the glass goes from 6 to 13). At 13.5 cm the flame was hidden in the collar of the chimney.
    /// The match's flame, broader: a ball of 6000 nit was a white lump by night that hid glass, cage and paint. Its light on the ground is the lights' own.
    internal static void Alight(Transform flame)
    {
        flame.localPosition = Vector3.up * 0.096f;
        var tongue = flame.GetChild(0);
        (tongue.GetComponent<MeshFilter>().sharedMesh, tongue.GetComponent<MeshRenderer>().sharedMaterial) = CampLifeBuilder.Tongue();
        (tongue.localPosition, tongue.localScale) = (Vector3.down * 0.0145f, new Vector3(0.03f, 0.03f, 1));
    }

    static void Lantern(Transform lantern)
    {
        lantern.gameObject.AddComponent<CampSpot>().kind = CampSpot.Kind.Lantern;
        var go = new GameObject("Lantern light");
        go.transform.SetParent(lantern, false);
        var more = go.AddHDLight(LightType.Point);
        more.SetRange(7);
        more.shapeRadius = 0.015f;
        var light = go.GetComponent<Light>();
        light.lightUnit = LightUnit.Candela;
        light.intensity = 14;
        light.useColorTemperature = true;
        light.colorTemperature = global::Lantern.Kelvin;
        light.enabled = false;
        var wick = new GameObject("Wick flame", typeof(MeshFilter), typeof(MeshRenderer));
        wick.transform.SetParent(go.transform, false);
        Alight(go.transform);
        wick.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        wick.SetActive(false);
    }

    static Transform Woodpile()
    {
        var at = OnGround(hearth + Quaternion.Euler(0, 62, 0) * Vector3.right * 2.1f);
        var pile = new GameObject("Woodpile").transform;
        pile.SetParent(camp);
        pile.SetPositionAndRotation(at, Tilt(at, 25, 1));
        pile.gameObject.AddComponent<CampSpot>().kind = CampSpot.Kind.Wood;
        var rng = new System.Random(5);
        for (int row = 0; row < 4; row++)
            for (int i = 0; i < 6 - row; i++)
            {
                float R(float a) => ((float)rng.NextDouble() * 2 - 1) * a;
                var log = ((GameObject)PrefabUtility.InstantiatePrefab(Model("split_" + rng.Next(3)))).transform;
                log.SetParent(pile, false);
                // Wedges lie bark down, every other one turned over into the gap.
                log.localPosition = new Vector3((i - (5 - row) * 0.5f) * 0.135f + R(0.006f), 0.06f + row * 0.107f, R(0.025f));
                log.localRotation = Quaternion.Euler(R(1.5f), (rng.Next(2) * 180) + R(3), (i + row) % 2 * 180 + 90 + R(12));
            }
        return pile;
    }

    /// A red blanket airs by the tent, its broad side to the lake: canvas, logs and beach have one colour, and from the boat nobody could tell the camp by day.
    internal static void Airer() => Prop("airer", 7.6f, -62, 180, 0, 0.6f); // between the two paths, out of the sparks

    /// The hatchet stands in the block where the firewood was split.
    internal static void Chopping()
    {
        var block = Prop("block", 2.7f, -30, 40, 0, 0.5f);
        block.name = "Chopping block";
        block.gameObject.AddComponent<CampSpot>().kind = CampSpot.Kind.Block;
        Model("chips", false); // nobody trips over them
        var chips = Prop("chips", 2.7f, -30, 0, -0.012f); // the shingle stands a little above the ground's own height
        // Pieces lie where they fell, each on its broadest face, and can be taken like those of the stack.
        foreach (var (shape, x, z, yaw) in new[] { (0, -0.62f, 0.12f, 25), (2, -0.42f, 0.5f, 118), (1, 0.12f, 0.66f, -20) })
        {
            var piece = ((GameObject)PrefabUtility.InstantiatePrefab(Model("split_" + shape))).transform;
            piece.gameObject.AddComponent<CampSpot>().kind = CampSpot.Kind.Wood;
            var mesh = piece.GetComponentInChildren<MeshFilter>();
            var points = mesh.sharedMesh.vertices.Select(mesh.transform.TransformPoint).ToArray();
            float Rests(float roll) => points.Average(p => (Quaternion.Euler(0, 0, roll) * p).y) - points.Min(p => (Quaternion.Euler(0, 0, roll) * p).y);
            var at = OnGround(chips.position + new Vector3(x, 0, z));
            var lies = Tilt(at, yaw, 1) * Quaternion.Euler(0, 0, Enumerable.Range(0, 36).Select(k => k * 10f).OrderBy(Rests).First());
            piece.SetPositionAndRotation(at + Vector3.up * (0.006f - points.Min(p => (lies * p).y)), lies);
            piece.SetParent(chips, true);
        }
        var hatchet = ((GameObject)PrefabUtility.InstantiatePrefab(Model("hatchet"))).transform;
        hatchet.SetParent(camp);
        hatchet.localScale = Vector3.one * 1.35f; // the scan is of a very small one
        hatchet.gameObject.AddComponent<CampSpot>().kind = CampSpot.Kind.Block;
        Strike(hatchet, block);
        Physics.SyncTransforms();
    }

    internal static void Strike(Transform hatchet, Transform block)
    {
        hatchet.rotation = Quaternion.Euler(0, 60, 0) * Quaternion.Euler(106, 0, 0);
        var edge = Edge(hatchet);
        hatchet.position += block.TransformPoint(Vector3.up * 0.374f) + Vector3.down * 0.018f - edge; // the middle of the sawn face; the collider bridges its rim, 2 cm higher
    }

    /// Lowest point of a placed model.
    static Vector3 Edge(Transform t)
    {
        var mesh = t.GetComponentInChildren<MeshFilter>();
        return mesh.sharedMesh.vertices.Select(mesh.transform.TransformPoint).OrderBy(v => v.y).First();
    }

    // --- assets

    /// The coals in the middle of the hearth, and those to be raked out of it.
    internal static void Coals(Campfire fire)
    {
        var hearth = fire.transform.position;
        if (fire.bed is { Length: > 0 } old) Object.DestroyImmediate((old[0].transform.parent == fire.transform ? old[0].transform : old[0].transform.parent).gameObject);
        var bed = ((GameObject)PrefabUtility.InstantiatePrefab(Model("coals"))).transform;
        bed.SetParent(fire.transform);
        bed.SetPositionAndRotation(hearth, Tilt(hearth, 0, 1));
        // As wide as the wood that lies on it: on photographs of a fire in use embers and ash fill the ring; ours was a hand's breadth on clean shingle.
        bed.localScale = new Vector3(1.4f, 1, 1.4f);
        if (fire.transform.Find("camp_ash") is { } ash) ash.position = hearth + Vector3.up * 0.012f; // else the shingle, drawn a little above the ground's own height, hid all but its middle
        fire.bed = bed.GetComponentsInChildren<Renderer>();
        Object.DestroyImmediate(bed.GetComponent<Collider>());
        fire.rakedShape = Model("coals_raked", false);
        fire.charred = Picture("char.png", false, false);
        fire.crisp = Picture("crisp_skin.png", false, false);
    }

    /// Makes every prefab and material again when it is next asked for.
    internal static void Afresh() => skins.Clear();

    internal static GameObject Model(string name, bool solid = true)
    {
        string path = World + name + ".prefab";
        if (skins.ContainsKey(path)) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Art + name + ".fbx"));
        var looks = model.GetComponentsInChildren<MeshRenderer>();
        var lods = new LOD[looks.Length];
        // What is looked for on the forest floor has to be seen before one stands on it.
        bool wild = name.StartsWith("porcini") || name.StartsWith("garlic_") || name.StartsWith("bilberr");
        float[] until = wild ? new[] { 0.16f, 0.05f, 0.006f } : new[] { 0.3f, 0.08f, name is "tarp" or "crane" ? 0.004f : 0.012f };
        Mesh hull = null;
        foreach (var r in looks)
        {
            int level = looks.Length == 1 ? 0 : r.name[^1] - '0'; // a lone mesh is named after its file
            r.sharedMaterials = r.sharedMaterials.Select(m => Dress(name is "garlic_bunch" or "garlic_loose" && m.name.StartsWith("garlic") ? "cut" : name == "bilberries" ? "wildberry" : name == "bundle" && m.name.StartsWith("branch") ? "kindling" : name == "rodfork" && m.name.StartsWith("split") ? "peeled" : m.name)).ToArray();
            if (name is "ash" or "chips") r.shadowCastingMode = ShadowCastingMode.Off; // it lies on the ground
            lods[level] = new LOD(level == looks.Length - 1 ? until[2] : until[level], new Renderer[] { r });
            if (level == looks.Length - 1) hull = r.GetComponent<MeshFilter>().sharedMesh;
        }
        if (!model.TryGetComponent<LODGroup>(out var group)) group = model.AddComponent<LODGroup>();
        group.SetLODs(lods);
        group.fadeMode = LODFadeMode.CrossFade;
        group.RecalculateBounds();
        if (solid)
        {
            var shell = model.AddComponent<MeshCollider>();
            shell.sharedMesh = hull;
            shell.convex = name is not ("tarp" or "airer");
        }
        var prefab = PrefabUtility.SaveAsPrefabAsset(model, path);
        Object.DestroyImmediate(model);
        skins[path] = null;
        return prefab;
    }

    static Material Dress(string name)
    {
        // Blender may append a number, and Unity "(Instance)".
        name = name.Split('.', ' ')[0];
        var white = Color.white;
        return name switch
        {
            "log" => Skin(name, name, white, 1, heat: "_CHARRED"),
            // Split and sawn pine from photographs is three times as bright as its bark: evening and firelight made lamps of it. Half of that is what the eye allows: the evening's exposure draws an albedo of 0.06 at 0.28 (measured; the mirror on rough wood is a tenth of it).
            "split" or "rings" => Skin(name, name, new Color(0.72f, 0.72f, 0.73f), 1, heat: "_CHARRED"),
            "peeled" => Peeled(),
            "block" or "stool" => Skin(name, name, new Color(0.82f, 0.82f, 0.83f), 1),
            "coal" => Skin(name, name, white, 1, heat: "_CHARRED"),
            "branch" => Skin(name, "branch", white, 1, heat: "_CHARRED"),
            "stick" => Skin(name, name, white, 1),
            "matches" => Skin(name, name, white, 1),
            "cord" or "rope" => Skin(name, "cord", white, 1),
            "ash" => Skin(name, name, white, 0.05f), // dry as dust
            "tarp" => Skin(name, name, white, 1, cloth: true, weave: new Vector2(66, 52)),
            "blanket" => Blanket(),
            "bag" or "pillow" => Skin(name, "bag", white, 1, weave: new Vector2(43, 43)),
            "mat" => Skin(name, null, new Color(0.09f, 0.115f, 0.125f), 0.22f, weave: new Vector2(9, 9)), // closed foam: the grain of its skin
            "glass" => Glass(),
            "steel" => Skin(name, null, new Color(0.56f, 0.55f, 0.52f), 0.66f, metal: 1),
            "enamel" => Skin(name, null, new Color(0.76f, 0.73f, 0.64f), 0.72f), // the inside and the rim of the cup
            "porcini" => Skin(name, name, white, 0.35f),
            "bolete" => Skin(name, name, white, 0.5f),
            "flesh" => Skin(name, null, new Color(0.72f, 0.6f, 0.42f), 0.5f),
            "capskin" => Skin(name, null, new Color(0.2f, 0.085f, 0.03f), 0.6f),
            "steak" => Skin(name, name, white, 0.35f),
            "berry" => Skin(name, null, new Color(0.03f, 0.042f, 0.12f), 0.3f),
            "cut" => Skin(name, "garlic", new Color(0.8f, 0.74f, 0.6f), 0.4f, cloth: true),
            "linen" => Skin(name, "cloth", new Color(0.62f, 0.55f, 0.43f), 0.1f, cloth: true),
            "linen_old" => Skin(name, "cloth", new Color(0.34f, 0.33f, 0.29f), 0.1f, cloth: true), // the strip sewn to the pouch's cloth
            "broth" => Skin(name, null, white, 0.9f, heat: "_BROTH"),
            "bilberry" => Plant(name, "bilberry_d.png", "bilberry_n.jpg", new Color(0.5f, 0.52f, 0.36f)),
            "garlic" => Plant(name, "garlic_d.jpg", "garlic_n.jpg", new Color(0.72f, 0.72f, 0.55f)),
            "stalk" => Plant(name, null, null, new Color(0.2f, 0.34f, 0.09f)),
            "petal" => Plant(name, null, null, new Color(0.85f, 0.86f, 0.82f)),
            "wildberry" => Plant(name, null, null, new Color(0.04f, 0.055f, 0.16f)),
            "bowl" => Matt(Skin(name, name, white, 1), 0.3f), // carved birch, oiled by use, not varnish (Tools/make_birch_bowl.py)
            "pole" => Pole(),
            "kindling" => Matt(Skin(name, "branch", new Color(0.84f, 0.77f, 0.67f), 1), 0.3f), // the bundle in the hand: as brown and dull as what lies on the needles, or the sky made pale splinters of it
            _ => Skin(name, name, white, 1),
        };
    }

    /// Felted: its threads hardly show. It hangs out in wind and rain: read once RainBuilder has given it the Wet shader.
    static Material Blanket() { var m = Skin("blanket", "blanket", Color.white, 1, cloth: true, weave: new Vector2(60, 45)); m.EnableKeyword("_SWAY"); m.SetFloat("_TransmissionMask", 0.3f); return m; } // 5 mm of fulled wool: hardly any light comes through

    /// The crane over the fire is blackened: its points' red says what the smoke left of the colour (Tools/make_firewood.py). Read once RainBuilder has given it the Wet shader.
    static Material Pole() { var m = Skin("pole", "pole", new Color(0.82f, 0.82f, 0.83f), 1); m.EnableKeyword("_SOOT"); m.DisableKeyword("_TWIGS"); m.SetFloat("_Thickness", 5); return m; } // old bare wood, for Wet.hlsl

    /// The split wood of one's own rod rest, which stands beside the lantern: Heat.hlsl knows it by its thickness (Lamp.hlsl).
    static Material Peeled() { var m = Skin("peeled", "split", new Color(0.72f, 0.72f, 0.73f), 1, heat: "_CHARRED"); m.SetFloat("_Thickness", 0.55f); return m; }

    internal static Material Matt(Material m, float most) { m.SetFloat("_SmoothnessRemapMax", most); return m; }

    /// Sways in the wind and bends away from the feet, as the grass does.
    static Material Plant(string name, string picture, string normal, Color tint)
    {
        if (skins.TryGetValue(name, out var made)) return made;
        var m = Forest.Surface("camp_" + name, picture, normal, true, Art);
        m.SetColor("_BaseColor", tint);
        m.SetFloat("_Thickness", 0.7f); // as Forest.Soft
        m.EnableKeyword("_SOFT_PLANT");
        return skins[name] = m;
    }

    /// A look on the stick for every kind that can be kept, after the first one that stands for any other.
    internal static Camper.OnStick[] Roasts() => new[] { new Camper.OnStick { skin = Skin("fish", null, Color.white, 0.6f, heat: "_ROASTED") }, new Camper.OnStick { kind = Angler.Catfish, skin = Skin("catfish", null, Color.white, 0.6f, heat: "_ROASTED") } }
        .Concat(Species.All.Skip(1).Where(s => !s.spared && s.name != Angler.Catfish).Select(s => new Camper.OnStick { kind = s.name, skin = Skin(s.model, null, Color.white, 0.6f, heat: "_ROASTED") })).ToArray();

    internal static Material Asset(string name, string shader)
    {
        string path = World + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find(shader)), path);
        m.shader = Shader.Find(shader);
        EditorUtility.SetDirty(m);
        return m;
    }

    internal static Material Skin(string name, string picture, Color tint, float smoothness, string heat = null, bool cloth = false, float metal = 0, Vector2 weave = default)
    {
        if (skins.TryGetValue(name, out var made)) return made;
        var m = Asset(name, "HDRP/Lit");
        bool cut = picture is "lantern" or "ash";
        m.SetColor("_BaseColor", tint);
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Metallic", metal);
        if (picture != null)
        {
            m.SetTexture("_BaseColorMap", Picture(picture + (cut ? "_d.png" : "_d.jpg"), false, true));
            m.SetTexture("_NormalMap", Picture(picture + "_n.jpg", true, false));
            m.SetTexture("_MaskMap", Picture(picture + "_m.png", false, false));
        }
        if (picture == "ash") { m.SetFloat("_NormalScale", 0.55f); m.SetFloat("_Thickness", 2); } // at 1 its flakes glittered like foil by the lantern; Wet.hlsl knows it by its thickness
        if (picture == "bag" || name == "mat") { m.shader = Shader.Find("WildCamping/Wet"); m.SetFloat("_Thickness", 7); } // stays dry, but takes no more of the evening's sky than what lies round it (Wet.hlsl)
        if (picture is "seat" or "stool") m.SetFloat("_Thickness", 5); // old bare wood like the poles: it drinks the rain, and after sunset it is no paler than the gravel
        if (picture == "lantern") m.SetFloat("_Thickness", 3); // and this one, which its own flame lights from a hand's breadth
        if (cut) { m.SetFloat("_AlphaCutoffEnable", 1); m.SetFloat("_AlphaCutoff", 0.5f); }
        if (cloth)
        {
            // Low sun and lantern light shine through the canvas.
            m.SetFloat("_DoubleSidedEnable", 1);
            m.SetFloat("_DoubleSidedNormalMode", 1);
            m.SetFloat("_MaterialID", 5);
            m.SetFloat("_Thickness", 0.35f);
            HDMaterial.SetDiffusionProfile(m, Forest.Leaves);
            if (Picture(picture + "_t.png", false, false) is { } thickness) { m.SetTexture("_ThicknessMap", thickness); m.SetVector("_ThicknessRemap", new Vector4(0, 1)); }
        }
        if (weave != default)
        {
            // The threads of the canvas, seen from near.
            m.SetTexture("_DetailMap", Picture("weave.png", false, false));
            m.SetTextureScale("_DetailMap", weave);
            m.SetFloat("_LinkDetailsWithBase", 0);
        }
        HDMaterial.ValidateMaterial(m);
        if (heat != null)
        {
            m.shader = Shader.Find("WildCamping/Heat");
            m.EnableKeyword(heat);
            if (heat == "_BROTH") SeeThrough(m);
        }
        return skins[name] = m;
    }

    // A liquid one sees into: blended over the pot floor and the pieces under its line, its mirror kept whole, no screen-space reflection
    // (that one painted ghosts of the pieces standing in front of the water).
    internal static void SeeThrough(Material m)
    {
        var heat = m.shader;
        var own = m.shaderKeywords.Where(k => k is "_CHARRED" or "_ROASTED" or "_BROTH").ToArray(); // Lit's validation clears keywords it does not know
        m.shader = Shader.Find("HDRP/Lit");
        m.SetFloat("_SurfaceType", 1);
        m.SetFloat("_BlendMode", 0);
        m.SetFloat("_EnableBlendModePreserveSpecularLighting", 1);
        m.SetFloat("_ReceivesSSRTransparent", 0);
        m.SetFloat("_TransparentSortPriority", -20); // before the steam, the smoke and the flames
        HDMaterial.ValidateMaterial(m);
        int queue = m.renderQueue;
        m.shader = heat;
        m.renderQueue = queue;
        foreach (var k in own) m.EnableKeyword(k);
    }

    static Material Glass()
    {
        if (skins.TryGetValue("glass", out var made)) return made;
        var m = Asset("glass", "HDRP/Lit");
        m.SetColor("_BaseColor", new Color(0.03f, 0.03f, 0.03f, 0.06f)); // clear: it only mirrors. Pale, it was a milky veil at dusk and a white lump round the flame
        m.SetFloat("_Smoothness", 0.93f);
        HDMaterial.SetSurfaceType(m, true);
        HDMaterial.ValidateMaterial(m);
        return skins["glass"] = m;
    }

    /// The fried skin pattern for scenes older than its builder (GrillCheck, LandingCheck).
    internal static Texture2D Crisp() => Picture("crisp_skin.png", false, false);

    static Texture2D Picture(string file, bool normal, bool colour)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(Art + file);
        if (!importer) return null;
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = colour;
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(Art + file);
    }

    /// Cloud noise that repeats without a seam, spread evenly over 0..1.
    static Texture3D Noise()
    {
        const int n = 64;
        const string path = World + "grain.asset";
        var found = AssetDatabase.LoadAssetAtPath<Texture3D>(path);
        if (found) return found;
        var rng = new System.Random(8);
        var sum = new float[n * n * n];
        for (int cells = 8, octave = 0; octave < 3; octave++, cells *= 2)
        {
            var grid = new float[cells * cells * cells];
            for (int i = 0; i < grid.Length; i++) grid[i] = (float)rng.NextDouble();
            float At(int x, int y, int z) => grid[x % cells + cells * (y % cells + cells * (z % cells))];
            for (int i = 0; i < sum.Length; i++)
            {
                float x = i % n * (float)cells / n, y = i / n % n * (float)cells / n, z = i / n / n * (float)cells / n;
                int a = (int)x, b = (int)y, c = (int)z;
                float u = Mathf.SmoothStep(0, 1, x - a), v = Mathf.SmoothStep(0, 1, y - b), w = Mathf.SmoothStep(0, 1, z - c);
                float Row(int bb, int cc) => Mathf.Lerp(At(a, bb, cc), At(a + 1, bb, cc), u);
                sum[i] += Mathf.Lerp(Mathf.Lerp(Row(b, c), Row(b + 1, c), v), Mathf.Lerp(Row(b, c + 1), Row(b + 1, c + 1), v), w) / (1 << octave);
            }
        }
        // Stretch so that thresholds in the shaders mean shares of the volume.
        var order = Enumerable.Range(0, sum.Length).OrderBy(i => sum[i]).ToArray();
        var bytes = new byte[sum.Length];
        for (int i = 0; i < order.Length; i++) bytes[order[i]] = (byte)(i * 255L / (order.Length - 1));
        var tex = new Texture3D(n, n, n, TextureFormat.R8, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
        tex.SetPixelData(bytes, 0);
        tex.Apply(false, true);
        AssetDatabase.CreateAsset(tex, path);
        return tex;
    }
}
