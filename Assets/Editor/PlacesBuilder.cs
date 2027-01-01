using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Dresses the places to find. WorldBuilder must have run Sites.Shape on the heights before making the terrain.
public static class PlacesBuilder
{
    const string Art = "Assets/Art/Places/", World = "Assets/World/";
    const int Grass = 0, Litter = 1, Rock = 2, Pebble = 3;

    static Terrain ground;
    static Transform root;
    static float[,,] paint;
    static List<TreeInstance> trees;
    static System.Random rng;

    static float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
    static float Y(float x, float z) => ground.SampleHeight(new Vector3(x, 0, z)) + ground.transform.position.y;
    static Vector3 On(Vector2 p, float up = 0) => new(p.x, Y(p.x, p.y) + up, p.y);

    public static void Add(GameObject player, Terrain terrain)
    {
        ground = terrain;
        rng = new System.Random(17);
        root = new GameObject("Places").transform;
        var data = ground.terrainData;
        if (!Land.Small && Y(Sites.Pond.x, Sites.Pond.y) > Sites.PondLevel - 2) throw new System.Exception("Sites.Shape was not applied to the heights");
        paint = data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight);
        trees = data.treeInstances.ToList();

        var camp = new Vector2(player.transform.position.x, player.transform.position.z);
        var sheets = new Renderer[8];
        for (int i = 0; i < 8; i++)
        {
            var skin = Skin("page_" + i, $"page_{i}_d.jpg", null, 0.12f);
            skin.SetFloat("_DoubleSidedEnable", 1);
            skin.SetTexture("_EmissiveColorMap", skin.GetTexture("_BaseColorMap"));
            skin.SetFloat("_EmissiveExposureWeight", 0);
            HDMaterial.ValidateMaterial(skin);
            skin.EnableKeyword("_EMISSIVE_COLOR_MAP");
            Outdoors(skin); // last: ValidateMaterial knows only HDRP's own
            var sheet = Model("page", (_, _) => skin);
            sheet.name = "Page " + (i + 1);
            sheets[i] = sheet.GetComponentInChildren<Renderer>();
            // The renderer itself is what Journal moves, so it must be the object.
            sheets[i].transform.SetParent(root, true);
            if (sheet != sheets[i].gameObject) Object.DestroyImmediate(sheet);
        }
        sheets[7].gameObject.SetActive(false);
        void Page(Place place, Vector3 at, float yaw, Vector3 up) =>
            sheets[(int)place].transform.SetPositionAndRotation(at + up * 0.006f, Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, yaw, 0));

        var log = Trails(camp);
        Camp(camp, Page);
        Bay(Page);
        if (Land.Small) foreach (var page in sheets.Skip(2)) page.gameObject.SetActive(false);
        else
        {
            Pass(Page);
            Hut(Page, camp);
            Pond(Page);
            Foot(Page);
            Summit(Page);
        }

        data.SetAlphamaps(0, 0, paint);
        var before = data.treeInstances;
        data.SetTreeInstances(trees.ToArray(), true);
        FloorBuilder.Regrow(data, before);

        var places = root.gameObject.AddComponent<Places>();
        places.player = player.transform;
        if (!Land.Small) places.pond = player.GetComponent<Angler>().pond = GameObject.Find("Mirror pond").GetComponent<UnityEngine.Rendering.HighDefinition.WaterSurface>();
        var hutWake = On(Sites.Hut + (camp - Sites.Hut).normalized * 3.4f, 0.1f);
        Places.Spot Spot(Place p, Vector3 at, float reach, bool rest = false, Vector3 wake = default) => new()
        {
            place = p, at = at, reach = reach, camp = rest, wake = new Pose(wake, Quaternion.LookRotation(new Vector3(Land.Lake.x - wake.x, 0, Land.Lake.y - wake.z))), // facing the lake
        };
        places.spots = new[]
        {
            Spot(Place.Camp, On(camp), 25, true, player.transform.position), Spot(Place.Bay, On(Sites.Bay), 62),
            Spot(Place.Pass, On(Sites.Pass), 34, true, On(Sites.Pass + new Vector2(0.6f, -0.8f), 0.1f)), Spot(Place.Pond, On(Sites.Pond, 3), 32),
            Spot(Place.Shelter, On(Sites.Hut), 16, true, hutWake), Spot(Place.Wall, On(Sites.Foot), 24), Spot(Place.Summit, On(Sites.Summit), 14),
        };
        if (Land.Small) places.spots = places.spots[..2];
        var journal = player.AddComponent<Journal>();
        journal.pages = sheets;
        var last = player.AddComponent<LastPage>();
        last.paper = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Places/page_7_d.jpg");
        last.hand = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Places/NanumPen.ttf");
        last.panel = FrameBuilder.Panel();
        Notes(player);
        Debug.Log("PLACES ADDED " + log);
    }

    /// Where the ink of each drawing begins and ends, top to bottom, as shares of its height. The notebook lays its ruler and notes by these.
    public static (float[] top, float[] bottom) Ink(string[] names)
    {
        var top = new float[names.Length];
        var bottom = new float[names.Length];
        for (int n = 0; n < names.Length; n++)
        {
            var t = new Texture2D(2, 2);
            t.LoadImage(System.IO.File.ReadAllBytes($"Assets/Art/Fish/drawing_{names[n]}.png"));
            var px = t.GetPixels32();
            int lo = t.height, hi = -1;
            for (int y = 0; y < t.height; y++)
                for (int x = 0; x < t.width; x += 2)
                    if (px[y * t.width + x].a > 80) { lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); break; }
            // Rows count from the bottom in the picture.
            (top[n], bottom[n]) = hi < 0 ? (0.15f, 0.85f) : (1 - (hi + 1f) / t.height, 1 - (float)lo / t.height);
            Object.DestroyImmediate(t);
        }
        return (top, bottom);
    }

    /// The drawing of each kind, its empty outline, and where its ink lies.
    public static void Drawings(Notebook book)
    {
        Texture2D Drawing(string name)
        {
            string path = $"Assets/Art/Fish/drawing_{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            (importer.alphaIsTransparency, importer.mipmapEnabled, importer.npotScale, importer.wrapMode) = (true, true, TextureImporterNPOTScale.None, TextureWrapMode.Clamp);
            if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        var names = Notebook.Kinds.Select(k => k == Species.Old ? "old_char" : Species.Of(k).model).ToArray();
        book.drawings = names.Select(Drawing).ToArray();
        book.outlines = names.Select(n => Drawing(n + "_outline")).ToArray();
        (book.flies, book.fliesOutlined) = (FlyBox.All.Select(f => Drawing(f.drawing)).ToArray(), FlyBox.All.Select(f => Drawing(f.drawing + "_outline")).ToArray());
        (book.inkTop, book.inkBottom) = Ink(names);
    }

    static void Notes(GameObject player)
    {
        var book = player.AddComponent<Notebook>();
        Drawings(book);
        book.leaf = AssetDatabase.LoadAssetAtPath<Material>(World + "page_7.mat");
        book.cover = Plain("notebook_cover", new Color(0.32f, 0.18f, 0.095f), 0.35f);
        book.cover.SetFloat("_DoubleSidedEnable", 1);
        HDMaterial.ValidateMaterial(book.cover);
    }

    // ---------------------------------------------------------------- the places

    delegate void PutPage(Place place, Vector3 at, float yaw, Vector3 up);

    static void Camp(Vector2 camp, PutPage page)
    {
        // A flat rock beside the fire, the first sheet under a pebble. It stands well clear of the white pebbles, where the sheet alone was lost among them.
        var at = camp + new Vector2(1.0f, 4.7f);
        var seat = Stone("rock_9", at, 40, 0.85f);
        page(Place.Camp, Top(seat, at), 70, Vector3.up);
        Weight(Top(seat, at), 0.05f);
    }

    /// An old trunk beside a path, half way, to sit on with the lake before one.
    static void Bench(List<Vector2> way, Vector2 near, Vector2 view)
    {
        var by = way.OrderBy(p => (p - near).sqrMagnitude).First();
        Vector2 look = (view - by).normalized, at = by - look * 1.7f;
        Clear(at, 3.5f);
        Clear(at + look * 14, 12); // the view
        var log = Stone("dead_tree_trunk", at, 0, 1.65f); // as thick as a stool is high
        var box = log.GetComponentInChildren<MeshFilter>().sharedMesh.bounds;
        float turn = Mathf.Atan2(look.x, look.y) * Mathf.Rad2Deg;
        // Along the slope, a tenth of it in the turf.
        var data = ground.terrainData;
        var up = data.GetInterpolatedNormal((at.x - ground.transform.position.x) / data.size.x, (at.y - ground.transform.position.z) / data.size.z);
        log.transform.rotation = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, box.size.x > box.size.z ? turn : turn + 90, 0);
        log.transform.position += On(at, 0.4f * box.size.y * log.transform.localScale.y) - log.transform.TransformPoint(box.center);
        var seat = log.AddComponent<CampSpot>();
        seat.kind = CampSpot.Kind.Seat;
        seat.top = log.transform.InverseTransformPoint(Top(log, at));
        seat.facing = new GameObject("View from the trunk").transform;
        seat.facing.SetParent(root, false);
        seat.facing.position = new Vector3(view.x, 0.5f, view.y);
    }

    static void Bay(PutPage page)
    {
        Clear(Sites.Bay, 60, y => y < 3);
        // The drowned firs: seventeen, as the journal counts them.
        int stand = 0;
        var put = new List<Vector2>();
        while (stand < 17)
        {
            var p = Sites.Bay + (Land.Small ? new Vector2(R(-40, 34), R(-34, 44)) : new Vector2(R(-44, 40), R(-44, 14)));
            float y = Y(p.x, p.y);
            if (y > -0.9f || y < -5 || put.Any(q => (q - p).magnitude < 5.5f)) continue;
            put.Add(p);
            float tall = R(0.8f, 1.5f), girth = R(1.8f, 2.6f);
            var tree = Model("dead_fir_" + stand % 3, Bare);
            tree.transform.SetPositionAndRotation(new Vector3(p.x, y - 0.35f, p.y), Quaternion.Euler(R(-5, 5), R(0, 360), R(-5, 5)) * (stand % 6 == 5 ? Quaternion.Euler(17, 0, 0) : Quaternion.identity));
            tree.transform.localScale = new Vector3(girth, tall, girth);
            LiesBuilder.Shaded(tree, tree.GetComponentsInChildren<MeshRenderer>().OrderBy(r => r.name).ToArray(), new[] { 0.5f, 0.2f, 0.004f });
            var trunk = tree.AddComponent<CapsuleCollider>();
            trunk.radius = 0.16f; trunk.height = 10; trunk.center = Vector3.up * 5;
            stand++;
        }
        // Trunks that came down: in the shallows, and one washed ashore.
        foreach (var (x, z, yaw, roll, up) in Land.Small ? new[] { (1005f, 134f, 25f, 0f, 0.08f), (1016f, 158f, -50f, 0f, 0.05f), (1027f, 178f, 80f, 0f, 0.05f), (1014f, 143f, 70f, 0f, 0.1f) } : new[] { (1004f, 378f, 25f, 4f, 0.35f), (966f, 381f, -50f, -6f, 0.3f), (1019f, 352f, 80f, 8f, 0.3f), (1001f, 388.5f, 70f, 0f, 0.3f) })
        {
            var snag = Model("snag", (n, _) => { var m = Skin("snag", "snag_d.jpg", "snag_n.jpg", 0.25f); m.SetFloat("_Thickness", 0.42f); return m; }); // Wet.hlsl knows it by this
            snag.transform.SetPositionAndRotation(new Vector3(x, Mathf.Max(-0.25f, Y(x, z)) + up, z), Quaternion.Euler(0, yaw, roll));
            snag.transform.localScale = Vector3.one * R(1.1f, 1.6f);
            if (Land.Small)
            {
                // Along the slope it lies on, or half awash where the water is deeper: level, its outer end hung over the lake.
                var box = snag.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.size;
                var way = Quaternion.Euler(0, yaw, 0) * Vector3.right * (0.4f * snag.transform.localScale.x * Mathf.Max(box.x, box.y, box.z));
                float High(float side) => Mathf.Max(-0.25f, Y(x + way.x * side, z + way.z * side)) + up;
                way.y = (High(1) - High(-1)) / 2;
                var front = Vector3.Cross(way, Vector3.up);
                snag.transform.SetPositionAndRotation(new Vector3(x, (High(1) + High(-1)) / 2, z), Quaternion.LookRotation(front, Vector3.Cross(front, way)));
            }
            Lods(snag, 0.4f, 0.12f, 0.008f);
            snag.AddComponent<MeshCollider>().sharedMesh = Part(snag, "LOD1");
        }
        var at = Land.Small ? new Vector2(1021, 138) : new Vector2(1010, 392);
        var seat = Stone("rock_2", at, 20, 0.5f);
        page(Place.Bay, Top(seat, at), 200, Vector3.up);
        Weight(Top(seat, at), 0.045f);
    }

    static void Pass(PutPage page)
    {
        Clear(Sites.BentTree, 48);
        OpenView();
        Clear(Sites.Pass, 20);
        var tree = Model("bent_tree", (n, _) =>
        {
            // Lighter bark and needles, so that it stands out against the dark wall behind.
            if (n != "twig") return Forest.BentBark();
            var needles = Forest.Surface("bent_twig", "Trees/twig_d.png", "Trees/twig_n.jpg", true, "Assets/Art/");
            needles.SetColor("_BaseColor", new Color(1, 0.98f, 0.8f));
            return needles;
        });
        tree.transform.SetPositionAndRotation(On(Sites.BentTree, -0.25f), Quaternion.Euler(0, 180 - Wind.Heading, 0)); // leans with the wind
        tree.transform.localScale = Vector3.one * 1.8f;
        Lods(tree, 0.45f, 0.18f, 0.004f);
        var trunk = tree.AddComponent<CapsuleCollider>();
        trunk.radius = 0.3f; trunk.height = 4; trunk.center = Vector3.up * 1.8f;

        var wall = Model("windbreak", Stones);
        wall.transform.SetPositionAndRotation(On(Sites.Pass, -0.04f), Quaternion.Euler(0, 180 - Wind.Heading, 0)); // open on the side away from the wind
        Lods(wall, 0.5f, 0.15f, 0.015f);
        wall.AddComponent<MeshCollider>().sharedMesh = Part(wall, "LOD1");
        Tint(Sites.Pass, 1.9f, Litter, 0.85f);
        var fire = Sites.Pass + new Vector2(2.9f, 0.5f);
        var ring = Model("firering", Stones);
        ring.transform.SetPositionAndRotation(On(fire, 0.01f), Lie(ground, fire));
        Lods(ring, 0.3f, 0.1f, 0.02f);
        Tint(fire, 1.4f, Pebble, 0.8f);
        Stone("dead_tree_trunk", fire + new Vector2(0.3f, 1.7f), 8, 0.85f);
        // The sheet lies inside the wall, out of the wind.
        var at = Sites.Pass + new Vector2(-0.9f, 0.5f);
        var seat = Stone("rock_9", at, 70, 0.3f);
        page(Place.Pass, Top(seat, at), 110, Vector3.up);
        Weight(Top(seat, at), 0.05f);
        for (int i = 0; i < 9; i++)
        {
            float a = R(0, 6.28f), d = R(7, 24);
            Scatter("rock_" + rng.Next(13), Sites.Pass + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d, R(0, 360), R(0.3f, 1.1f));
        }
    }

    /// Takes out the firs that would hide the water from the knoll.
    static void OpenView()
    {
        var eye = On(Sites.BentTree, 1.65f);
        var way = (Land.Lake - Sites.BentTree).normalized;
        trees.RemoveAll(t =>
        {
            var p = At(t); var from = Flat(p) - Sites.BentTree; float away = from.magnitude;
            return away < 260 && Vector2.Dot(from / away, way) > 0.55f && p.y + 15 * t.heightScale > eye.y * (1 - away / 620);
        });
    }

    /// What the hut and the things in it are made of, by the names in hut.fbx.
    internal static Material Household(string n)
    {
        var made = n switch
        {
            "planks_grey" => Skin("planks_grey", "planks_grey_d.jpg", "planks_grey_n.jpg", 0.2f), "planks_warm" => Skin("planks_warm", "planks_warm_d.jpg", "planks_warm_n.jpg", 0.22f),
            "bark" => Skin("firewood_bark", "Trees/bark_d.jpg", "Trees/bark_n.jpg", 0.15f), "rope" => Skin("rope", "rope_d.png", null, 0.1f),
            "blanket" => Skin("blanket", "blanket_d.jpg", "Camp/cloth_n.jpg", 0.05f), "iron" => Plain("iron", new Color(0.05f, 0.042f, 0.038f), 0.35f),
            _ => Skin(n, n + "_d.jpg", n + "_n.jpg", 0.3f),
        };
        if (n == "blanket") made.SetColor("_BaseColor", Color.white); // it was a plain dark red
        if (n == "barrel_stove") made.SetColor("_BaseColor", new Color(0.56f, 0.5f, 0.47f)); // rust that has been through many fires, not a barrel left in the rain
        return made;
    }

    static GameObject Hut(PutPage page, Vector2 camp)
    {
        Clear(Sites.Hut, 11);
        // Nothing may stand between the lamp and the eastern shore.
        var way = (camp - Sites.Hut).normalized;
        float lampHeight = Y(Sites.Hut.x, Sites.Hut.y) + 2.6f, drop = lampHeight / (camp - Sites.Hut).magnitude;
        trees.RemoveAll(t =>
        {
            var p = At(t); var from = new Vector2(p.x, p.z) - Sites.Hut;
            float along = Vector2.Dot(from, way), aside = Mathf.Abs(Vector2.Dot(from, new Vector2(-way.y, way.x)));
            return along > 0 && along < 500 && aside < 4 + along * 0.03f && p.y + 18 * t.heightScale > lampHeight - along * drop - 1.5f;
        });

        var hut = Model("hut", (n, _) => Household(n));
        hut.name = "Hut";
        hut.transform.SetPositionAndRotation(On(Sites.Hut), Quaternion.LookRotation(new Vector3(way.x, 0, way.y)));
        var solid = hut.GetComponentsInChildren<MeshFilter>().First(f => f.name == "hut_COL");
        solid.gameObject.AddComponent<MeshCollider>().sharedMesh = solid.sharedMesh;
        Object.DestroyImmediate(solid.GetComponent<MeshRenderer>());
        var shell = hut.GetComponentsInChildren<MeshRenderer>().First(r => r.name == "hut");
        var things = hut.GetComponentsInChildren<MeshRenderer>().First(r => r.name == "hut_things");
        var group = things.gameObject.AddComponent<LODGroup>();
        group.SetLODs(new[] { new LOD(0.035f, new Renderer[] { things }) });
        group.RecalculateBounds();
        Tint(Sites.Hut, 2.2f, Litter, 1, true);
        Tint(Sites.Hut + way * 3.4f, 2.2f, Litter, 0.8f);

        // Underpinning and roof stones.
        for (int i = 0; i < 7; i++) Stone("rock_" + (6 + i), Flat(hut.transform.TransformPoint(R(-1.9f, 1.9f), 0, i < 4 ? -1.5f : 1.45f)), R(0, 360), R(0.16f, 0.26f));
        foreach (var (x, z) in new[] { (-1.1f, -1.2f), (-1.5f, 0.3f), (1.2f, 0.9f), (1.45f, -0.6f) })
        {
            var s = Stone("rock_" + (6 + rng.Next(7)), Sites.Hut, R(0, 360), 0.17f);
            s.transform.position = hut.transform.TransformPoint(x, 3.07f - Mathf.Abs(x) * 0.571f, z);
            s.transform.rotation = hut.transform.rotation * Quaternion.Euler(0, 0, -Mathf.Sign(x) * 29.7f) * Quaternion.Euler(0, R(0, 360), 0);
        }
        // The page lies on the table, beside the empty tin.
        page(Place.Shelter, hut.transform.TransformPoint(1.2f, 0.945f, 1.1f), hut.transform.eulerAngles.y + 172, Vector3.up);

        var lantern = Model("lantern", (_, _) =>
        {
            var m = Skin("lantern", "lantern_d.png", "lantern_n.jpg", 0.45f);
            m.SetFloat("_Metallic", 0.7f); m.SetFloat("_AlphaCutoffEnable", 1); m.SetFloat("_AlphaCutoff", 0.5f); m.SetFloat("_DoubleSidedEnable", 1);
            HDMaterial.ValidateMaterial(m);
            return m;
        });
        lantern.transform.SetParent(hut.transform, false);
        lantern.transform.localPosition = new Vector3(0, 2.42f, 2.08f);
        lantern.transform.localScale = Vector3.one * 1.25f;
        var hook = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(hook.GetComponent<Collider>());
        hook.name = "Wire"; hook.GetComponent<MeshRenderer>().sharedMaterial = Plain("iron", default, 0);
        hook.transform.SetParent(hut.transform, false);
        hook.transform.localPosition = new Vector3(0, 2.63f, 2.08f); hook.transform.localScale = new Vector3(0.006f, 0.22f, 0.006f);

        var burn = lantern.AddComponent<Lamp>();
        burn.sun = GameObject.Find("Sun").GetComponent<Light>();
        var light = new GameObject("Flame");
        light.transform.SetParent(lantern.transform, false);
        light.transform.localPosition = new Vector3(0, -0.19f, 0);
        var hd = light.AddHDLight(LightType.Point);
        burn.flame = light.GetComponent<Light>();
        burn.flame.lightUnit = LightUnit.Candela;
        burn.flame.intensity = 69; // of white: the lux that 90 gave at 2000 K, as in Lantern.cs
        burn.flame.range = 14;
        burn.flame.useColorTemperature = true;
        burn.flame.colorTemperature = global::Lantern.Kelvin;
        burn.flame.shadows = LightShadows.Soft;
        hd.SetShadowResolutionOverride(true);
        hd.SetShadowResolution(256);
        hd.shadowUpdateMode = ShadowUpdateMode.OnEnable; // nothing around it moves
        hd.fadeDistance = 220;
        hd.shadowFadeDistance = 45;
        hd.shadowNearPlane = 0.13f; // beyond its own cage
        burn.wick = Shape(PrimitiveType.Sphere, light.transform, new Vector3(0.011f, 0.028f, 0.011f), Plain("flame", Color.black, 0));
        burn.halo = Shape(PrimitiveType.Quad, light.transform, Vector3.one, Glow());
        burn.halo.transform.SetParent(hut.transform, true);
        burn.wick.enabled = burn.halo.enabled = burn.flame.enabled = false;
        shell.name = "Shell";
        return lantern;
    }

    static Material Glow()
    {
        var glow = AssetDatabase.LoadAssetAtPath<Material>(World + "glow.mat");
        if (!glow) AssetDatabase.CreateAsset(glow = new Material(Shader.Find("HDRP/Unlit")), World + "glow.mat");
        glow.SetTexture("_UnlitColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "glow_d.png"));
        glow.SetFloat("_SurfaceType", 1);
        glow.SetFloat("_BlendMode", 1);
        glow.SetFloat("_EnableFogOnTransparent", 0);
        HDMaterial.ValidateMaterial(glow);
        return glow;
    }

    static void Pond(PutPage page)
    {
        Clear(Sites.Pond, 34);
        Clear(Sites.Pond + new Vector2(-60, -15), 48); // the spill is seen from below
        for (int z = -18; z <= 18; z += 2)
            for (int x = -32; x <= 30; x += 2)
                if (new Vector2(x / (Sites.PondLong + 2), z / (Sites.PondWide + 2)).magnitude < 1) Tint(Sites.Pond + new Vector2(x, z), 1.5f, z > 2 ? Rock : Pebble, 0.9f);

        var water = new GameObject("Mirror pond").AddComponent<WaterSurface>();
        water.transform.SetParent(root, false);
        water.transform.position = new Vector3(Sites.Pond.x - 2, Sites.PondLevel, Sites.Pond.y);
        water.transform.localScale = new Vector3(Sites.PondLong * 2 + 9, 1, Sites.PondWide * 2 + 5);
        water.surfaceType = WaterSurfaceType.Pool;
        water.geometryType = WaterGeometryType.Quad;
        water.scriptInteractions = true;
        water.ripplesWindSpeed = 0.6f; // sheltered: it keeps the wall upside down
        water.ripplesChaos = 1;
        water.refractionColor = new Color(0.2f, 0.5f, 0.45f).linear;
        water.scatteringColor = new Color(0.01f, 0.09f, 0.09f).linear;
        water.maxRefractionDistance = 0.4f;
        water.absorptionDistance = 12; // so that a dark fish 15 cm down and 4 m off shows (ShoreCheck.Boxes)
        water.caustics = false;

        // Rocks crowd the rim and frame the cleft; some stand in the water.
        for (int i = 0; i < 46; i++)
        {
            float a = i * 0.1366f * 1.0f + R(-0.05f, 0.05f), out_ = R(1.0f, 1.28f);
            var p = Sites.Pond + new Vector2(Mathf.Cos(a) * Sites.PondLong, Mathf.Sin(a) * Sites.PondWide) * out_;
            if ((p - Sites.Sill).magnitude < 4) continue; // the spill stays open
            bool front = p.y < Sites.Pond.y && p.x < Sites.Pond.x;
            Scatter("rock_" + rng.Next(13), p, R(0, 360), front ? R(0.25f, 0.7f) : R(0.5f, 1.9f));
        }
        foreach (var (x, z, s) in new[] { (13f, 4f, 1.1f), (17f, -2f, 0.7f), (-8f, 7.5f, 0.9f) }) Scatter("rock_" + rng.Next(6), Sites.Pond + new Vector2(x, z), R(0, 360), s);
        var at = Sites.Pond + new Vector2(-17, -9.8f);
        var seat = Stone("rock_4", at, 20, 0.55f);
        page(Place.Pond, Top(seat, at), 15, Vector3.up);
        Weight(Top(seat, at), 0.05f);
        Spill();
    }

    /// The overflow: a thin wet ribbon that follows the steepest way down. From below it is the glint that gives the pond away.
    static void Spill()
    {
        var p = Sites.Sill;
        var line = new List<Vector2>();
        var way = Sites.SpillWay;
        for (int i = 0; i < 150; i++)
        {
            if (i > 20 && Y(p.x, p.y) > Y(line[^1].x, line[^1].y) + 0.15f) break; // water does not climb
            line.Add(p);
            if (i % 2 == 0) Tint(p, 1.4f, Rock, 0.9f);
            var fall = new Vector2(Y(p.x - 1.5f, p.y) - Y(p.x + 1.5f, p.y), Y(p.x, p.y - 1.5f) - Y(p.x, p.y + 1.5f));
            way = (way * 0.75f + fall.normalized * 0.25f + new Vector2(0, Mathf.PerlinNoise(i * 0.13f, 3) - 0.5f) * 0.12f).normalized;
            p += way * 0.6f;
        }
        const int wide = 5;
        var verts = new List<Vector3>(); var uv = new List<Vector2>(); var tris = new List<int>();
        for (int i = 0; i < line.Count; i++)
        {
            var d = (line[Mathf.Min(i + 1, line.Count - 1)] - line[Mathf.Max(i - 1, 0)]).normalized;
            float half = Mathf.Lerp(0.3f, 0.75f, Mathf.Min(1, i / 40f)) * (0.5f + 1.1f * Mathf.PerlinNoise(i * 0.17f, 9)) * Mathf.Min(1, (line.Count - i) / 25f);
            for (int s = 0; s < wide; s++)
            {
                float t = s / (wide - 1f) * 2 - 1;
                var q = line[i] + new Vector2(-d.y, d.x) * t * half;
                float y = Y(q.x, q.y) + 0.02f + 0.02f * (1 - t * t);
                verts.Add(new Vector3(q.x, i < 7 ? Mathf.Max(y, Mathf.Min(Sites.PondLevel - 0.02f, y + 0.1f)) : y, q.y));
                uv.Add(new Vector2(t / 2 + 0.5f, -i * 0.45f));
                if (i == 0 || s == 0) continue;
                int a = i * wide + s;
                tris.AddRange(new[] { a, a - 1, a - wide, a - 1, a - wide - 1, a - wide });
            }
        }
        var mesh = new Mesh { name = "Spill", vertices = verts.ToArray(), uv = uv.ToArray(), triangles = tris.ToArray() };
        mesh.RecalculateNormals();
        if (mesh.normals[verts.Count / 2].y < 0) { mesh.triangles = mesh.triangles.Reverse().ToArray(); mesh.RecalculateNormals(); }
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, World + "Spill.asset");
        var wet = Skin("spill", null, "Ground/rock_n.jpg", 0.94f);
        wet.SetColor("_BaseColor", new Color(0.02f, 0.025f, 0.025f, 0.8f));
        wet.SetFloat("_NormalScale", 0.9f);
        wet.SetFloat("_SurfaceType", 1);
        // It thins out to both sides. Where it dived into the ground instead, the corners of both cut it off like broken glass.
        var thin = new Texture2D(64, 4, TextureFormat.RGBA32, true, false) { wrapModeU = TextureWrapMode.Clamp };
        thin.SetPixels(Enumerable.Range(0, 256).Select(i => new Color(1, 1, 1, Mathf.SmoothStep(0, 1, (1 - Mathf.Abs(i % 64 / 31.5f - 1)) * 1.8f))).ToArray());
        thin.Apply();
        AssetDatabase.CreateAsset(thin, World + "Spill edge.asset");
        wet.SetTexture("_BaseColorMap", thin);
        wet.SetFloat("_EnableBlendModePreserveSpecularLighting", 0); // else the sky lies blue on what is thinned out as well
        HDMaterial.ValidateMaterial(wet);
        var go = new GameObject("Spill", typeof(MeshFilter), typeof(MeshRenderer), typeof(Trickle));
        go.transform.SetParent(root, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = wet;
        go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        for (int i = 4; i < line.Count; i += 5)
        {
            var d = (line[i] - line[i - 1]).normalized; float side = i % 2 == 0 ? 1 : -1;
            Scatter("rock_" + rng.Next(13), line[i] + new Vector2(-d.y, d.x) * side * R(0.6f, 2.2f), R(0, 360), R(0.2f, 0.9f));
        }
        var trickle = go.GetComponent<Trickle>();
        trickle.sun = GameObject.Find("Sun").GetComponent<Light>();
        trickle.sparks = new Renderer[8];
        for (int i = 0; i < 8; i++)
        {
            trickle.sparks[i] = Shape(PrimitiveType.Quad, go.transform, Vector3.one, Glow());
            trickle.sparks[i].name = "Spark";
            trickle.sparks[i].transform.position = On(line[3 + i * Mathf.Min(7, (line.Count - 4) / 8)], 1.1f);
            trickle.sparks[i].enabled = false;
        }
    }

    static void Foot(PutPage page)
    {
        Clear(Sites.Foot, 16);
        // Blocks that fell from the wall, the largest with a dry place to sit.
        foreach (var (x, z, s) in new[] { (-5f, 3.5f, 3.6f), (5.5f, 5f, 2.8f), (-9f, -4f, 1.9f), (9f, -2f, 1.5f), (2.5f, 7.5f, 2.2f), (-2f, 9f, 4.2f), (13f, 6f, 3.2f), (-14f, 5f, 2.6f) })
            Scatter("rock_" + rng.Next(6), Sites.Foot + new Vector2(x, z), R(0, 360), s * 1.5f);
        for (int i = 0; i < 40; i++) Scatter("rock_" + rng.Next(13), Sites.Foot + new Vector2(R(-17, 17), R(-7, 13)), R(0, 360), 0.15f + Mathf.Pow(R(0, 1), 3) * 0.9f);
        var at = Sites.Foot + new Vector2(-1.2f, 1.3f);
        var seat = Stone("rock_5", at, 30, 0.45f);
        page(Place.Wall, Top(seat, at), 350, Vector3.up);
        Weight(Top(seat, at), 0.055f);
        Tint(Sites.Foot, 2.5f, Pebble, 0.6f);
    }

    static void Summit(PutPage page)
    {
        var cairn = Model("cairn", Stones);
        cairn.transform.SetPositionAndRotation(On(Sites.Summit, -0.15f), Quaternion.Euler(0, 30, 0));
                Lods(cairn, 0.4f, 0.1f, 0.0015f);
        cairn.AddComponent<MeshCollider>().sharedMesh = Part(cairn, "LOD1");
        var at = Sites.Summit + new Vector2(0.5f, -2.3f);
        var seat = Stone("rock_8", at, 10, 0.3f);
        page(Place.Summit, Top(seat, at), 5, Vector3.up);
        Weight(Top(seat, at), 0.06f);
        var tin = Model("can", (n, _) => Skin("can_rusted", "can_rusted_d.jpg", "can_rusted_n.jpg", 0.3f));
        tin.transform.SetPositionAndRotation(On(at + new Vector2(0.45f, 0.1f)), Quaternion.Euler(0, 50, 0));
        onTop.Clear();
        foreach (Transform t in root)
            if ((Flat(t.position) - at).magnitude < 0.8f) { var under = t == tin.transform ? Flat(t.position) : at; onTop.Add((t, under, t.position.y - Y(under.x, under.y))); }
    }

    static readonly List<(Transform thing, Vector2 under, float up)> onTop = new();

    /// The builders of the climb and the tarn take half a metre of ground away beside the summit's cairn: the page there, its stone and the can come down with it.
    internal static void Follow(Terrain terrain)
    {
        ground = terrain;
        foreach (var (thing, under, up) in onTop) if (thing) thing.position = new Vector3(thing.position.x, Y(under.x, under.y) + up, thing.position.z);
    }

    // ---------------------------------------------------------------- building blocks

    static Material Bare(string name, Material _)
    {
        var m = Skin("deadwood", "deadwood_d.jpg", "Trees/bark_n.jpg", 0.1f);
        m.EnableKeyword("_TWIGS"); // read once RainBuilder has given it the Wet shader
        return m;
    }
    /// Looks of what others left (Tools/make_rest.py), kept as stone, ash and rest.mat, where the island's and the tarn's rings find them.
    internal static Material Stones(string name, Material _)
    {
        if (name == "rest") return Skin("rest", "rest_d.jpg", "rest_n.jpg", 0.15f);
        if (name != "ash")
        {
            var stone = Skin("stone", "Cover/rock_moss_set_02_d.jpg", "Cover/rock_moss_set_02_n.jpg", 0.2f);
            Forest.Boulder(stone);
            return stone;
        }
        // The camp's ash after some rains: matted down.
        var ash = Plain("ash", new Color(1.0f, 0.97f, 0.93f), 0.05f);
        ash.shader = Shader.Find("HDRP/Lit"); // RainBuilder's own does not know what validation has to set
        foreach (var (map, file) in new[] { ("_BaseColorMap", "ash_d.png"), ("_NormalMap", "ash_n.jpg"), ("_MaskMap", "ash_m.png") }) ash.SetTexture(map, AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Camp/" + file));
        ash.SetFloat("_NormalScale", 0.4f);
        ash.SetFloat("_AlphaCutoffEnable", 1);
        ash.SetFloat("_AlphaCutoff", 0.5f);
        HDMaterial.ValidateMaterial(ash);
        return ash;
    }

    /// Turned as the ground lies there.
    internal static Quaternion Lie(Terrain land, Vector2 at)
    {
        var q = land.transform.InverseTransformPoint(new Vector3(at.x, 0, at.y)) / land.terrainData.size.x;
        return Quaternion.FromToRotation(Vector3.up, land.terrainData.GetInterpolatedNormal(q.x, q.z));
    }

    /// Paper that lies out takes no more of the raised evening sky than the bedding (Wet.hlsl: 7): it was the brightest thing in the camp.
    internal static void Outdoors(Material paper) { paper.shader = Shader.Find("WildCamping/Wet"); paper.SetFloat("_Thickness", 7); }

    static Material Skin(string name, string colour, string normal, float smoothness)
    {
        // Pictures are in this feature's folder unless the name starts in another one.
        string From(string file) => file == null ? null : file.Contains('/') ? file : "Places/" + file;
        var m = colour == null ? Plain(name, Color.white, smoothness) : Forest.Surface(name, From(colour), From(normal), false, "Assets/Art/", "HDRP/Lit");
        if (colour == null) m.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/" + From(normal)));
        m.SetFloat("_Smoothness", smoothness);
        HDMaterial.ValidateMaterial(m);
        return m;
    }

    /// A rod rest that others left: the grown, crooked stick of one's own rests (Tools/make_rodfork.py), weathered. One mesh without coarser ones; Rests finds it by its name.
    internal static void Fork(Transform root, Vector3 crotch, Quaternion turn)
    {
        var all = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Camp/rodfork.fbx"));
        var rest = all.GetComponentsInChildren<MeshRenderer>().First(r => r.name.EndsWith("1"));
        rest.transform.SetParent(root, true);
        Object.DestroyImmediate(all);
        rest.name = "Forked stick";
        rest.transform.SetPositionAndRotation(crotch, turn);
        rest.transform.localScale = new Vector3(1.25f, 1, 1.25f);
        rest.sharedMaterials = rest.sharedMaterials.Select(_ => Twig()).ToArray();
    }

    /// Old grey wood: these rests and the stake of the trap's cord.
    internal static Material Twig()
    {
        var m = Skin("grey_twig", "Camp/pole_d.jpg", "Camp/pole_n.jpg", 0.15f);
        m.shader = Shader.Find("WildCamping/Wet");
        m.SetColor("_BaseColor", new Color(0.5f, 0.49f, 0.48f)); // at its own the thin sticks shone like bones by dusk and dawn
        m.SetFloat("_Thickness", 0.55f); // Wet.hlsl knows them by this: the lantern beside them burnt them white
        return m;
    }

    static Material Plain(string name, Color colour, float smoothness)
    {
        string path = World + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("HDRP/Lit")), path);
        else if (colour == default) return m;
        m.SetColor("_BaseColor", colour);
        m.SetFloat("_Smoothness", smoothness);
        HDMaterial.ValidateMaterial(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Model(string name, System.Func<string, Material, Material> skin)
    {
        var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Art + name + ".fbx"), root);
        go.name = name;
        // Unity adds LODs by itself for names ending in _LODn; ours are set in Lods.
        if (go.TryGetComponent<LODGroup>(out var auto)) Object.DestroyImmediate(auto);
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => skin(m.name.Split('.')[0].Replace(" (Instance)", ""), m)).ToArray();
        return go;
    }

    static void Lods(GameObject go, params float[] until)
    {
        var parts = go.GetComponentsInChildren<MeshRenderer>().OrderBy(r => r.name).ToArray();
        var group = go.AddComponent<LODGroup>();
        group.SetLODs(parts.Select((r, i) => new LOD(until[i], new Renderer[] { r })).ToArray());
        group.fadeMode = LODFadeMode.CrossFade;
        group.RecalculateBounds();
    }

    static Mesh Part(GameObject go, string end) => go.GetComponentsInChildren<MeshFilter>().First(f => f.name.EndsWith(end)).sharedMesh;

    static Renderer Shape(PrimitiveType type, Transform parent, Vector3 size, Material skin)
    {
        var go = GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localScale = size;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = skin;
        r.shadowCastingMode = ShadowCastingMode.Off;
        return r;
    }

    /// One of the forest's rocks or dead wood, set on the ground and tilted with it.
    /// A stone that lies there by nature: none where it would roll away, and on a slope half sunk into it.
    static void Scatter(string name, Vector2 at, float yaw, float size)
    {
        var data = ground.terrainData;
        float steep = 0;
        foreach (var (x, z) in new[] { (0, 0), (1, 0), (-1, 0), (0, 1), (0, -1) })
            steep = Mathf.Max(steep, data.GetSteepness((at.x + x * size - ground.transform.position.x) / data.size.x, (at.y + z * size - ground.transform.position.z) / data.size.z));
        if (steep > GroundBuilder.StonesUpTo) return;
        Stone(name, at, yaw, size);
    }

    static GameObject Stone(string name, Vector2 at, float yaw, float size)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(World + name + "_look.prefab"), root);
        var data = ground.terrainData;
        var up = data.GetInterpolatedNormal((at.x - ground.transform.position.x) / data.size.x, (at.y - ground.transform.position.z) / data.size.z);
        go.transform.SetPositionAndRotation(On(at), Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, up), 0.7f) * Quaternion.Euler(0, yaw, 0));
        go.transform.localScale = Vector3.one * size;
        StoneBed.LetDown(go, ground); // before a page is laid on it
        return go;
    }

    /// The highest point of a stone above a spot on the map.
    static Vector3 Top(GameObject stone, Vector2 at)
    {
        Physics.SyncTransforms();
        var from = On(at, 20);
        var top = On(at, 0.1f);
        // Highest under any part of the sheet, so that no corner sinks into the stone.
        for (int i = 0; i < 25; i++)
            if (stone.GetComponent<Collider>().Raycast(new Ray(from + new Vector3(i % 5 - 2, 0, i / 5 - 2) * 0.05f, Vector3.down), out var hit, 40)) top.y = Mathf.Max(top.y, hit.point.y);
        return top;
    }

    /// A pebble that keeps a page from blowing away, near its upper edge.
    static void Weight(Vector3 page, float size)
    {
        var pebble = Stone("rock_" + (6 + rng.Next(7)), Flat(page), R(0, 360), size);
        pebble.transform.position = page + new Vector3(0.035f, 0.012f, 0.05f);
        Object.DestroyImmediate(pebble.GetComponent<Collider>());
    }

    static Vector2 Flat(Vector3 p) => new(p.x, p.z);
    static Vector3 At(TreeInstance t) => Vector3.Scale(t.position, ground.terrainData.size) + ground.transform.position;

    static void Clear(Vector2 at, float reach, System.Func<float, bool> where = null) =>
        trees.RemoveAll(t => { var p = At(t); return (Flat(p) - at).sqrMagnitude < reach * reach && (where == null || where(p.y)); });

    /// Blends a ground layer in; `bare` also takes the grass away entirely.
    static void Tint(Vector2 at, float reach, int layer, float strength, bool bare = false)
    {
        int res = paint.GetLength(0), layers = paint.GetLength(2);
        float cell = Landscape.Size / res, half = Landscape.Size / 2;
        for (int z = Mathf.FloorToInt((at.y - reach + half) / cell); z <= (at.y + reach + half) / cell; z++)
            for (int x = Mathf.FloorToInt((at.x - reach + half) / cell); x <= (at.x + reach + half) / cell; x++)
            {
                var d = new Vector2((x + 0.5f) * cell - half, (z + 0.5f) * cell - half) - at;
                float k = strength * Mathf.Clamp01(1.4f - d.magnitude / reach);
                if (k <= paint[z, x, layer]) continue;
                float keep = (1 - k) / Mathf.Max(1e-4f, 1 - paint[z, x, layer]);
                for (int l = 0; l < layers; l++) paint[z, x, l] = l == layer ? k : paint[z, x, l] * keep;
                if (bare && k > 0.5f) for (int l = 0; l < layers; l++) paint[z, x, l] = l == Pebble ? 1 : 0;
            }
    }

    // ---------------------------------------------------------------- walking

    /// Cheapest ways from one point over ground a walker can climb. Returns, per height sample, the sample before it (-1: not reached).
    internal static int[] Ways(float[,] h, Vector2 start, float limit, out float[] slope)
    {
        int n = h.GetLength(0);
        float cell = Landscape.Size / (n - 1), up = Landscape.Height;
        var steep = slope = new float[n * n];
        var shun = new bool[n * n]; // feet stay dry where they can, and go round the hut to its open side
        System.Threading.Tasks.Parallel.For(1, n - 1, z =>
        {
            for (int x = 1; x < n - 1; x++)
            {
                steep[z * n + x] = Mathf.Atan(new Vector2(h[z, x + 1] - h[z, x - 1], h[z + 1, x] - h[z - 1, x]).magnitude * up / (2 * cell)) * Mathf.Rad2Deg;
                var p = new Vector2(x * cell - Landscape.Size / 2, z * cell - Landscape.Size / 2);
                shun[z * n + x] = h[z, x] * up + Landscape.Bottom < 0.4f || (p - Sites.Hut).sqrMagnitude < 16 || Brook.Near(p) && Brook.Bed(p, out _);
            }
        });
        var cost = new float[n * n]; var before = new int[n * n];
        System.Array.Fill(cost, float.MaxValue); System.Array.Fill(before, -1);
        var open = new SortedSet<(float cost, int at)>();
        int s = Sample(start, n);
        cost[s] = 0; before[s] = s; open.Add((0, s));
        int edge = Mathf.CeilToInt(30 / cell);
        float wade = (-0.5f - Landscape.Bottom) / up;
        while (open.Count > 0)
        {
            var first = open.Min; open.Remove(first);
            int at = first.at, z0 = at / n, x0 = at % n;
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int x = x0 + dx, z = z0 + dz, to = z * n + x;
                    if (to == at || x < edge || z < edge || x >= n - edge || z >= n - edge || steep[to] > limit || h[z, x] < wade) continue;
                    float step = cell * (dx != 0 && dz != 0 ? 1.4142f : 1), grade = Mathf.Abs(h[z, x] - h[z0, x0]) * up / step, tilt = steep[to] / 34;
                    float softer = 0.75f + 0.8f * Mathf.PerlinNoise(x * cell / 31 + 60, z * cell / 31 + 20); // level ground is not the same everywhere: without it a path runs by the ruler
                    float c = first.cost + step * (softer + 14 * grade * grade + tilt * tilt * tilt + (shun[to] ? 10 : 0));
                    if (c >= cost[to]) continue;
                    if (cost[to] < float.MaxValue) open.Remove((cost[to], to));
                    cost[to] = c; before[to] = at; open.Add((c, to));
                }
        }
        return before;
    }

    static int Sample(Vector2 p, int n)
    {
        float cell = Landscape.Size / (n - 1), half = Landscape.Size / 2;
        return Mathf.RoundToInt((p.y + half) / cell) * n + Mathf.RoundToInt((p.x + half) / cell);
    }

    internal static List<Vector2> Trace(int[] before, Vector2 to, int n)
    {
        var line = new List<Vector2>();
        float cell = Landscape.Size / (n - 1), half = Landscape.Size / 2;
        for (int at = Sample(to, n); before[at] >= 0; at = before[at])
        {
            line.Add(new Vector2(at % n * cell - half, at / n * cell - half));
            if (before[at] == at) break;
        }
        return line;
    }

    /// Where paths lead from the camp.
    internal static (string name, Vector2 at, Color colour)[] Goals(Vector2 camp) => Land.Small ? new[]
    {
        ("boat", camp + new Vector2(-1, -6.5f), new Color(0.7f, 1, 0.7f)), ("bay", new Vector2(1020, 143), new Color(0.3f, 0.9f, 1)),
        ("brook", Bank(Brook.Down[Low], camp), new Color(0.2f, 0.5f, 1)), ("falls", Brook.Place(18, 17), Color.white), ("cliff", Flat(ClimbBuilder.Before(ground, camp)), new Color(0.9f, 0.9f, 0.4f)),
    } : new[]
    {
        ("boat", camp + new Vector2(-1, -6.5f), new Color(0.7f, 1, 0.7f)), ("bay", new Vector2(1008, 396), new Color(0.3f, 0.9f, 1)),
        ("brook", Bank(Brook.Down[Low], camp), new Color(0.2f, 0.5f, 1)), ("falls", Brook.Place(18, 17), Color.white),
        ("spring", Basins.Centre + new Vector2(-9, 3), new Color(1, 0.6f, 0.6f)), ("pass", Sites.Pass + new Vector2(3.5f, -2), new Color(1, 0.85f, 0.2f)),
        ("hut", Sites.Hut + (camp - Sites.Hut).normalized * 5.5f, new Color(1, 0.5f, 0.15f)), ("pond", Sites.Pond + new Vector2(-19, -13), new Color(0.5f, 0.6f, 1)),
        ("foot of the wall", Sites.Foot, new Color(1, 0.3f, 0.8f)), ("cliff", Flat(ClimbBuilder.Before(ground, camp)), new Color(0.9f, 0.9f, 0.4f)),
    };

    /// The node of the brook that the path leads to: near its mouth, on the small land its last pool, for the mouth lies more than a minute off.
    static int Low => Land.Small ? Brook.Last : Brook.Down.Length - 32;

    internal static Vector2 Log, Slab;
    /// Where one stands to fish the brook on the small land.
    internal static Vector2[] Casts => casts ??= ByTheBrook(Flat(GameObject.Find("Player").transform.position)).Select(s => s.at).ToArray(); // asked for too when the brook alone is laid anew (StreamBuilder.Again)
    static Vector2[] casts;
    internal static float LogTurn;

    /// Dry ground beside the brook, on the camp's side.
    static Vector2 Bank(in Brook.Node k, Vector2 camp, float dry = 6)
    {
        var side = new Vector2(-k.along.y, k.along.x);
        return k.at + side * ((k.half + dry) * Mathf.Sign(Vector2.Dot(side, camp - k.at)));
    }

    /// Where one stands to fish, the water before one's feet, and the path that leads by: the shore below the tent (Guide.Bank finds the same), the first deep still pool of the brook, and the pool under the fall, beside where it runs out.
    static (string name, Vector2 at, Vector2 water, string from)[] Stands(Vector2 camp)
    {
        // The same shore Guide.Bank marks, looked for in the same order and by the same rule: from there a cast of about a second lands where fish come. Here too with no tree before it, and along the middle of the ways that will do.
        (Vector2 at, Vector2 over)? lake = null;
        for (float r = 0; r < 160 && lake == null; r += 2)
            for (int i = 0; i < 32 && lake == null; i++)
            {
                var p = camp + Way(i * 11.25f) * r;
                if (Y(p.x, p.y) is < 0.03f or > 0.8f) continue; // dry feet; a step back from a wet place would bring the cast into water too shallow
                bool Good(float turn) => Y(p.x + Way(turn).x * 4, p.y + Way(turn).y * 4) < -0.1f
                    && new[] { -20, 0, 20 }.All(t => new[] { 23, 27, 31 }.All(far => Species.Bites(new global::Spot { waters = Waters.Lake, depth = -Y(p.x + Way(turn + t).x * far, p.y + Way(turn + t).y * far), hour = 12 })))
                    && !trees.Any(t => Flat(At(t)) - p is var o && Vector2.Dot(o, Way(turn)) is > -2 and < 16 && Mathf.Abs(o.x * Way(turn).y - o.y * Way(turn).x) < 4);
                var good = Enumerable.Range(0, 16).Select(k => k * 22.5f).Where(Good).ToArray();
                if (good.Length > 0) lake = (p, Way(good[good.Length / 2]));
            }
        static Vector2 Way(float turn) => new(Mathf.Sin(turn * Mathf.Deg2Rad), Mathf.Cos(turn * Mathf.Deg2Rad));
        if (lake is not { } shore) throw new System.Exception("no shore to fish from near the tent");
        var still = Brook.Down.Last(k => k.deep > 0.7f);
        if (Land.Small)
        {
            var brook = ByTheBrook(camp);
            casts = brook.Select(s => s.at).ToArray();
            return brook.Prepend(("lake stand", shore.at, shore.at + shore.over * 5, "brook")).ToArray();
        }
        return new[] { ("lake stand", shore.at, shore.at + shore.over * 5, "brook"), ("brook stand", Bank(still, camp, 1.1f), still.at, "falls"), ("pool stand", Brook.Place(6.5f, 17.8f), Brook.Place(0, 9), "falls") };
    }

    static (string name, Vector2 at, Vector2 water, string from)[] ByTheBrook(Vector2 camp)
    {
        (string, Vector2, Vector2, string) By(string name, int node, float off = 1.1f) => (name, Bank(Brook.Down[node], camp, off), Brook.Down[node].at, "falls");
        return new[] { By("brook stand", Brook.Last), By("run stand", Brook.Quick, 1.9f), By("bend stand", Brook.Bend), ("pool stand", Brook.Place(6.5f, 17.8f), Brook.Place(0, 9), "falls") };
    }

    /// Paths along the cheapest ways on foot, and a map of them in Logs/places-map.png.
    static string Trails(Vector2 camp)
    {
        var data = ground.terrainData;
        int n = data.heightmapResolution;
        var h = data.GetHeights(0, 0, n, n);
        var before = Ways(h, camp, 50, out var slope);
        var goals = Goals(camp);
        var map = new Color[n * n];
        for (int i = 0; i < map.Length; i++)
        {
            int z = Mathf.Clamp(i / n, 1, n - 2), x = Mathf.Clamp(i % n, 1, n - 2);
            float y = h[z, x] * Landscape.Height + Landscape.Bottom, gx = (h[z, x + 1] - h[z, x - 1]) * Landscape.Height / 4, gz = (h[z + 1, x] - h[z - 1, x]) * Landscape.Height / 4;
            float lit = Mathf.Clamp01((gx * 0.55f - gz * 0.55f + 0.65f) / Mathf.Sqrt(gx * gx + gz * gz + 1));
            var c = y < 0 ? new Color(0.2f, 0.36f, 0.48f) : (before[i] < 0 ? new Color(0.5f, 0.3f, 0.26f) : new Color(0.52f, 0.6f, 0.4f)) * (0.35f + lit);
            map[i] = new Color(c.r, c.g, c.b, 1);
        }
        void Dot(Vector2 p, int r, Color c)
        {
            int at = Sample(p, n);
            for (int z = -r; z <= r; z++) for (int x = -r; x <= r; x++) if (x * x + z * z <= r * r) map[Mathf.Clamp(at + z * n + x, 0, map.Length - 1)] = c;
        }
        var log = new StringWriter();
        var worn = new HashSet<Vector2>();
        var bare = new HashSet<Vector2Int>();
        var laid = new HashSet<Vector2>();
        var cairns = new List<Vector2>();
        var dirt = Dirt();
        var ways = new Dictionary<string, List<Vector2>>();
        void Wear(List<Vector2> line)
        {
            for (int i = 0; i < line.Count; i++)
            {
                if (!worn.Add(line[i])) continue;
                var p = Vector2.zero; int k = 0;
                for (int j = Mathf.Max(0, i - 4); j <= Mathf.Min(line.Count - 1, i + 4); j++, k++) p += line[j];
                p /= k;
                float use = Mathf.PerlinNoise(p.x / 37 + 80, p.y / 37 + 20);
                Tint(p, 1.5f, Litter, Mathf.Lerp(0.2f, 0.4f, use));
                Clear(p, 3);
            }
        }
        foreach (var (name, at, colour) in goals)
        {
            var line = Trace(before, at, n);
            float length = 0;
            for (int i = 1; i < line.Count; i++) length += (line[i] - line[i - 1]).magnitude;
            log.Write(line.Count > 1 ? $"| {name} {length:0} m, steepest {line.Max(p => slope[Sample(p, n)]):0} deg " : $"| {name} not on foot ");
            if (line.Count < 2) throw new System.Exception(name + " cannot be reached on foot");
            foreach (var p in line) Dot(p, 3, colour);
            // From the camp one walks to the brook first and then up along its bank: there the fall's path leaves the shortest way.
            if (name == "falls")
            {
                int side = 0, from = Low, to = from;
                float least = float.MaxValue;
                for (int i = from; i > 0; i -= 2) { float d = line.Min(p => (p - Brook.Down[i].at).sqrMagnitude); if (d < least) (to, least) = (i, d); }
                var bank = Trace(before, goals.First(g => g.name == "brook").at, n).Take(7).Reverse().ToList(); // runs on from the brook's path without a gap
                for (int i = from; i >= to; i -= 2)
                {
                    var k = Brook.Down[i];
                    var right = new Vector2(k.along.y, -k.along.x);
                    if (side == 0) side = (int)Mathf.Sign(Vector2.Dot(right, camp - k.at));
                    bank.Add(k.at + right * (side * (k.half + 6)));
                }
                bank.Reverse(); // like the others from the goal to the camp
                int joins = Enumerable.Range(0, line.Count).OrderBy(i => (line[i] - bank[0]).sqrMagnitude).First();
                line = line.Take(joins).Concat(bank).ToList();
            }
            // Trodden to bare earth, narrow, as a mesh: the ground's paint has cells of 2 m. Up the mountain too, all the way: where it broke off after 65 m nobody knew where to go.
            var way = Enumerable.Range(0, line.Count).Select(i => { var p = Vector2.zero; int k = 0; for (int j = Mathf.Max(0, i - 4); j <= Mathf.Min(line.Count - 1, i + 4); j++, k++) p += line[j]; return p / k; }).ToList();
            way.Reverse();
            // The mean above draws the ends in: the first steps, from the fire's own gravel on, are put back.
            // Not the fall's path, which begins at the brook.
            if ((way[0] - camp).magnitude < 8) for (var first = way[0]; (way[0] - camp).magnitude > 1;) way.Insert(0, way[0] + (camp - first).normalized);
            // Behind a hump of the bank, and of the gravel before the brook, the path is lost from sight, so one more cairn stands on top.
            void Top(float x, float z) => cairns.Add(way.OrderBy(p => (p - new Vector2(x, z)).sqrMagnitude).First() + new Vector2(-1.2f, -0.9f));
            if (name == "falls" && !Land.Small) Top(932, -182);
            if (name == "brook" && !Land.Small) Top(950, -70);
            if (name == "cliff") way.RemoveAll(p => (p - camp).magnitude < 11); // or it runs through the fire's crane and under the tarp
            ways[name] = way;
            if (Land.Small && name == "brook") Bench(way, new Vector2(1038, -2.5f), new Vector2(1002, 24)); // along the path, not across it, with the cairn four metres off
            if (Land.Small && name == "bay") Bench(way, new Vector2(1034, 100), new Vector2(975, 150));
            if (name != "boat") Lay(name, way, dirt, laid, bare, cairns);
            Wear(line);
        }
        // Straight over the meadow to the fall, off the brook's path where that turns to the shore: by the brook it is nearly twice as far, and the mark over the fall led through grass where no way was seen.
        int leaves = 0, meets = 0;
        if (Land.Small)
        {
            var (shore, bank) = (ways["brook"], ways["falls"]);
            float walked = 0, least = float.MaxValue;
            for (int i = 1; i < shore.Count; i++)
            {
                walked += (shore[i] - shore[i - 1]).magnitude;
                float left = 0;
                for (int k = bank.Count - 2; k > 6; k--)
                {
                    left += (bank[k + 1] - bank[k]).magnitude;
                    // What is trodden costs less than what has to be trodden.
                    if (walked + left + (shore[i] - bank[k]).magnitude * 1.25f is var all && all < least) (least, leaves, meets) = (all, i, k);
                }
            }
            Vector2 from = shore[leaves], to = bank[meets], aside = Vector2.Perpendicular(to - from) * 0.05f;
            int steps = Mathf.CeilToInt((to - from).magnitude);
            var way = Enumerable.Range(0, steps + 1).Select(i => Vector2.Lerp(from, to, i / (float)steps) + aside * Mathf.Sin(i * 2 * Mathf.PI / steps)).ToList();
            ways["meadow"] = way;
            Lay("meadow", way, dirt, laid, bare, cairns);
            Wear(way);
            log.Write($"| meadow {from} to {to}, {steps} m, to the fall {least:0} m ");
        }
        // Trodden by those who fish, from the water to the path, widest where they stand; there a forked stick is left in the ground for the rod.
        // Where the way up the brook bends most, some have cut the corner.
        var bends = ways["falls"];
        float Off(int i) { var (a, b) = (bends[i - 7], bends[i + 7]); return Mathf.Abs(Vector2.Dot(bends[i] - a, Vector2.Perpendicular((b - a).normalized))); }
        bool Meadow(Vector2 p) { int res = paint.GetLength(0); return paint[(int)((p.y / Landscape.Size + 0.5f) * res), (int)((p.x / Landscape.Size + 0.5f) * res), 0] > 0.5f; } // over gravel nothing would be seen of it
        if (!Land.Small)
        {
        int bend = Enumerable.Range(10, bends.Count - 20).Where(i => Off(i) < 3 && Meadow((bends[i - 7] + bends[i + 7]) / 2)).OrderByDescending(Off).First();
        var chord = (from: bends[bend - 7], to: bends[bend + 7]);
        int strides = Mathf.CeilToInt((chord.to - chord.from).magnitude);
        Lay("cut", Enumerable.Range(0, strides + 1).Select(i => Vector2.Lerp(chord.from, chord.to, i / (float)strides)).ToList(), dirt, new(), bare, null);
        log.Write($"| cut {bends[bend]} by {Off(bend):0.0} m ");
        }
        foreach (var (name, at, water, from) in Stands(camp))
        {
            var joins = ways[from].OrderBy(p => (p - at).sqrMagnitude).First();
            if (name == "lake stand") joins = camp;
            int steps = Mathf.CeilToInt((joins - at).magnitude);
            var aside = new Vector2(at.y - joins.y, joins.x - at.x) * 0.06f;
            var way = Enumerable.Range(0, steps + 1).Select(i => Vector2.Lerp(at, joins, i / (float)steps) + aside * Mathf.Sin(i * Mathf.PI / steps)).ToList();
            Lay(name, way, dirt, laid, bare, null);
            log.Write($"| {name} {at} towards {(water - at).normalized} ");
            // Where it leaves the path a cairn stands: from thirty metres off the turning itself is not seen.
            var fork = joins + (at - joins).normalized * 1.6f + aside.normalized * 1.2f;
            if (name != "lake stand" && !cairns.Exists(c => (c - fork).sqrMagnitude < 36)) cairns.Add(fork);
            foreach (var p in way) { Tint(p, 1.5f, Litter, 0.3f); Clear(p, 2.5f); }
            // Whoever turns round from the water sees the path go on to both sides: tall grass before it hid all but the few steps to where it is met.
            if (name != "lake stand") foreach (var p in ways[from].Where(p => (p - joins).magnitude < 8)) for (int i = 0; i < 25; i++) bare.Add(Vector2Int.FloorToInt((p + new Vector2(i % 5 - 2, i / 5 - 2) * 0.5f) * 2));
            if (Land.Small && name != "lake stand") Clear(at + (at - water).normalized * 8, 8); // room for the line behind
            // Here bait lies for certain (Forage), beside the way where one sees it while walking: whoever has the marks turned off would otherwise find none.
            if (name == "brook stand") Slab = at;
            if (name == "lake stand")
            {
                // An old trunk lies on the pale shingle a step out of the grass, torn open towards the lake: in the grass, on dark earth, it was a black lump at dusk and nobody found it.
                float Soil(Vector2 p) { int x = (int)((p.x / Landscape.Size + 0.5f) * paint.GetLength(1)), z = (int)((p.y / Landscape.Size + 0.5f) * paint.GetLength(0)); return paint[z, x, Grass] + paint[z, x, Litter]; }
                Vector2 Aside(int i) => Vector2.Perpendicular((way[i] - way[i - 1]).normalized);
                int step = Enumerable.Range(2, steps - 2).Last(i => (way[i] - camp).magnitude > 5 && Soil(way[i] + Aside(i) * 1.7f) < 0.2f) - 1;
                Vector2 back = Aside(step), lake = (way[step - 1] - way[step]).normalized;
                Log = way[step] + back * 1.7f;
                float look = Mathf.Atan2(lake.x, lake.y) * Mathf.Rad2Deg;
                // The piece and the trunk lie in one line, a hand apart: side by side the piece was a slab that leant on a log. It is half a metre long (Forage), the trunk 3.8 m; both as thick.
                const float Askew = -12;
                LogTurn = look + Askew - 84;
                float along_ = (look + Askew + 90) * Mathf.Deg2Rad;
                Stone("dead_tree_trunk", Log + new Vector2(Mathf.Sin(along_), Mathf.Cos(along_)) * 2.25f, look + Askew, 1.25f);
                // What was torn off it lies about on the stones, pale and red-brown.
                var bark = AssetDatabase.LoadAssetAtPath<Material>(World + "dead_tree_trunk.mat");
                var heart = Skin("rotten_heart", "Cover/rotten_heart_d.jpg", "Cover/rotten_heart_n.jpg", 0.12f);
                var mulch = Skin("rotten_mulch", "Cover/mulch_d.jpg", "Cover/mulch_n.jpg", 0.1f);
                heart.SetColor("_BaseColor", new Color(0.86f, 0.83f, 0.78f)); // damp: white it was plaster, any redder and it was fresh pine, or a pumpkin
                GameObject Piece(string model, float big, Vector2 at, float up_, Quaternion turn)
                {
                    var piece = Model(model, (name_, _) => name_ == "split" ? heart : name_ == "mulch" ? mulch : bark);
                    piece.name = "Torn off the old trunk";
                    Lods(piece, 0.06f, 0.02f, 0.004f);
                    piece.transform.localScale *= big;
                    piece.transform.SetPositionAndRotation(On(at, up_), Lie(ground, at) * Quaternion.Euler(0, look, 0) * turn);
                    return piece;
                }
                foreach (var (near, big, turn) in new[] { (0.4f, 1.6f, 80), (0.27f, 1.1f, 200) }) // thicker under the wound
                    foreach (var r in Piece("crumbs", big, Log + lake * near - back * 0.1f, 0.02f, Quaternion.Euler(0, turn, 0)).GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
                // Along the trunk, distance towards the lake, height, how far it is tipped towards who looks, turn, size.
                foreach (var (along, near, up_, tip, turn, big, piece) in new[] { (0.3f, 0.3f, 0.12f, 35f, 80f, 2.1f, 0), (-0.25f, 0.55f, 0.04f, 8f, 50f, 1.9f, 1), (0.15f, 0.75f, 0.035f, 6f, 115f, 1.7f, 2), (-0.5f, 0.2f, 0.04f, 10f, 20f, 1.4f, 1), (0.55f, 0.5f, 0.035f, 8f, 160f, 1.2f, 2) })
                    Piece($"sliver_{piece}", big, Log + lake * near + back * along, up_, Quaternion.Euler(tip, 0, 0) * Quaternion.Euler(0, turn, 0)); // its bark lies down
                for (int i = 0; i < 49; i++) if (new Vector2(i % 7 - 3, i / 7 - 3).magnitude < 3.3f) bare.Add(Vector2Int.FloorToInt((Log + new Vector2(i % 7 - 3, i / 7 - 3) * 0.4f) * 2));
                // Whoever fetches bait there has trodden down what stood between it and the fire: tall grass hid it from the tent.
                for (float m = 1; m < 4.5f; m += 0.4f) for (int i = -2; i <= 2; i++) { var on = (camp - Log).normalized; bare.Add(Vector2Int.FloorToInt((Log + on * m + new Vector2(on.y, -on.x) * (i * 0.4f * (1 - m / 9))) * 2)); }
                log.Write($"| bait {Log} ");
            }
            Vector2 to = (water - at).normalized, stick = at + to * 0.5f + new Vector2(to.y, -to.x) * 0.45f;
            Fork(root, On(stick, 0.6f), Quaternion.LookRotation(new Vector3(to.x, 0, to.y)) * Quaternion.Euler(4, 25, -5));
        }
        cairns.RemoveAll(c => ways.Values.Any(way => way.Exists(p => (p - c).sqrMagnitude < 1.1f * 1.1f))); // on a way that was laid later
        // Their foot is a metre and more across: where a way passes closer than that they move aside, or one walks over the stones.
        for (int pass = 0; pass < 3; pass++)
            for (int i = 0; i < cairns.Count; i++)
            {
                var c = cairns[i];
                var near = ways.Values.SelectMany(w => w.Zip(w.Skip(1), (a, b) => Vector2.Lerp(a, b, Mathf.Clamp01(Vector2.Dot(c - a, b - a) / Mathf.Max(0.01f, (b - a).sqrMagnitude))))).OrderBy(p => (p - c).sqrMagnitude).First();
                if ((near - c).magnitude < 1.45f) cairns[i] = near + (c - near).normalized * 1.5f;
            }
        Heaps(cairns);
        for (int i = 0; i < 80; i++) R(0, 1); // what forty heaps once drew: the hut and all else that follows lies as it did
        log.Write($"| cairns {cairns.Count} ");
        // Where to? By the fire where the ways leave, and wherever they part.
        Vector2 Out(string name, float metres) => ways[name].First(p => (p - camp).magnitude >= metres);
        Vector2 By(string name, float metres, float aside) { Vector2 p = Out(name, metres), on = (Out(name, metres + 3) - p).normalized; return p + new Vector2(on.y, -on.x) * aside; }
        Sign(By("brook", 7.5f, -1.5f), new[] { camp }, ("개울", Out("brook", 24)), ("폭포", Out("brook", 24)));
        if (Land.Small) Sign(By("bay", 7.5f, 1.5f), new[] { camp }, ("잠긴 나무", Out("bay", 24)));
        else
        {
        Sign(By("bay", 7.5f, 1.5f), new[] { camp }, ("잠긴 나무", Out("bay", 24)), ("산속 온천", Out("spring", 24)));
        log.Write(Fork(ways["pass"], "바람 고개", ways["bay"], "잠긴 나무"));
        // The way to the pond leaves that to the wall seven metres after the one to the hut does: one post for the three.
        var (pond, hut) = (ways["pond"], ways["hut"]);
        int parts = Enumerable.Range(0, pond.Count).Last(i => ways["foot of the wall"].Exists(p => (p - pond[i]).magnitude < 1.5f));
        log.Write(Fork(hut, "대피소", ways["foot of the wall"], "북벽", ("거울 못", pond[Mathf.Min(pond.Count - 1, parts + 10)])));
        }
        var (up, down) = (ways["falls"], ways["brook"]);
        if (Land.Small)
        {
            var (shore, meadow) = (ways["brook"], ways["meadow"]);
            // The place some metres along a way from `k`, on or back: from there one reads what stands at the fork.
            Vector2 Along(List<Vector2> way, int k, float metres) { int step = metres > 0 ? 1 : -1; float gone = 0; while (gone < Mathf.Abs(metres) && k + step >= 0 && k + step < way.Count) { gone += (way[k + step] - way[k]).magnitude; k += step; } return way[k]; }
            // Between two ways, as soon as there is room for a post: by the side of both, and before the eyes of who comes to the fork.
            Vector2 Between(IEnumerable<Vector2> a, List<Vector2> b) => a.Select(p => (p, near: b.OrderBy(q => (q - p).sqrMagnitude).First())).First(t => (t.p - t.near).magnitude > 2.5f) is var f ? (f.p + f.near) / 2 : default;
            // At the brook: across from where the anglers' path comes in, so that the cairn beside that is not before it. Read from the camp, from the water and from the fall.
            int comes = Enumerable.Range(0, up.Count).OrderBy(i => (up[i] - (Casts[0] + (up[i] - Casts[0]).normalized * 3)).sqrMagnitude).First();
            Sign(up[comes] + (up[comes] - Casts[0]).normalized * 1.4f, new[] { Along(up, comes, -6.5f), Casts[0], Along(up, comes, 7.5f) }, ("폭포", Along(up, comes, 7)), ("야영지", Along(up, comes, -7)));
            // Where the way over the meadow leaves the brook's, and where it comes to the fall's.
            Sign(Between(meadow, shore), new[] { Along(shore, leaves, -6), Along(shore, leaves, 9), Along(meadow, 0, 9) }, ("폭포", meadow[12]), ("개울", shore[leaves + 12]));
            Sign(Between(Enumerable.Reverse(meadow), up), new[] { Along(up, meets, 2), Along(up, meets, -11), Along(meadow, meadow.Count - 1, -12) }, ("야영지", meadow[^12]), ("개울", up[meets - 12]));
        }
        else
        {
        var bank_ = (up[7] - up[5]).normalized;
        Sign(up[6] + new Vector2(bank_.y, -bank_.x) * (Vector2.Dot(new Vector2(bank_.y, -bank_.x), Brook.Down[Low].at - up[6]) > 0 ? -1.5f : 1.5f), new[] { down[^8] }, ("폭포", up[18]), ("야영지", down[^14]));
        }
        // Those who read it have trodden the grass away round its foot.
        int spurs = 0;
        foreach (var post in root.Cast<Transform>().Where(t => t.name.StartsWith("Signpost ")).ToArray())
        {
            Vector2 foot = Flat(post.position), join = laid.OrderBy(p => (p - foot).sqrMagnitude).First(), on = (foot - join).normalized;
            Lay("spur " + spurs++, Enumerable.Range(0, 1 + Mathf.CeilToInt(((foot - join).magnitude + 1) / 0.3f)).Select(i => join + on * (i * 0.3f)).ToList(), dirt, new(), bare, null);
        }
        Object.FindAnyObjectByType<GroundCover>().trodden = bare.ToArray();
        foreach (var g in goals) { Dot(g.at, 11, Color.black); Dot(g.at, 8, g.colour); }
        Dot(camp, 11, Color.black); Dot(camp, 8, Color.white);
        var image = new Texture2D(n, n);
        image.SetPixels(map);
        Directory.CreateDirectory("Logs");
        File.WriteAllBytes("Logs/places-map.png", image.EncodeToPNG());
        Object.DestroyImmediate(image);
        return log.ToString();
    }

    /// Cones of flat stones, knee-high to hip-high, with a small pale one on top: from afar the shape tells the way, nothing in nature has it (Tools/make_cairns.py).
    static List<GameObject> Heaps(List<Vector2> cairns, float tall = 1)
    {
        var data = ground.terrainData;
        var skin = Skin("waymark", "Places/waymark_heap_d.jpg", "Places/waymark_heap_n.jpg", 0.2f);
        skin.SetFloat("_Thickness", 0); // the mark for Wet.hlsl: less of the raised night sky
        skin.shader = Shader.Find("WildCamping/Wet"); // the tarn's are laid after RainBuilder has given it to all others, and Skin takes it away again
        int next = 0;
        var put = new List<GameObject>();
        var dice = new System.Random(29); // its own, or all that is laid later would move with their number
        float Any(float a, float b) => a + (b - a) * (float)dice.NextDouble();
        foreach (var c in cairns)
        {
            var cairn = Model($"waymark_{next++ % 4}", (_, _) => skin);
            cairn.name = "cairn"; // Walker and others know it by this
            float high = Any(0.85f, 1.05f) * tall;
            cairn.transform.SetPositionAndRotation(On(c, -0.09f - 0.45f * Mathf.Tan(Mathf.Deg2Rad * Mathf.Min(45, data.GetSteepness(c.x / Landscape.Size + 0.5f, c.y / Landscape.Size + 0.5f)))), Quaternion.Euler(0, Any(0, 360), 0));
            cairn.transform.localScale *= high / Part(cairn, "LOD0").bounds.size.y; // metres high: lower ones are lost among the pebbles
            Lods(cairn, 0.12f, 0.03f, 0.003f);
            cairn.GetComponentsInChildren<MeshRenderer>().First(r => r.name.EndsWith("LOD2")).shadowCastingMode = ShadowCastingMode.Off;
            cairn.AddComponent<MeshCollider>().sharedMesh = Part(cairn, "LOD1");
            put.Add(cairn);
        }
        return put;
    }

    /// A weathered pole wedged into the side of each, with a band near its top that throws the lantern's light back: by lamp alone a pale stone was one more patch of snow. Tools/make_waypole.py.
    static List<GameObject> Poles(List<Vector2> cairns)
    {
        var skin = Skin("waypole", "Camp/pole_d.jpg", "Camp/pole_n.jpg", 0.12f);
        skin.SetFloat("_Thickness", 0.05f); // Wet.hlsl knows it by this
        skin.shader = Shader.Find("WildCamping/Wet");
        skin.EnableKeyword("_TWIGS"); // the vertex colours
        // Its rag hangs across the way: from the cairn before one sees it broadside.
        float Across(int i) { var on = cairns[Mathf.Max(1, i)] - cairns[Mathf.Max(1, i) - 1]; return Mathf.Atan2(on.x, on.y) * Mathf.Rad2Deg + (i % 2 == 0 ? 15 : -20); }
        return cairns.Select((c, i) =>
        {
            var pole = Model($"waypole_{i % 4}", (_, _) => skin);
            float turn = R(0, 360);
            pole.transform.SetPositionAndRotation(On(c + new Vector2(Mathf.Sin(turn * Mathf.Deg2Rad), Mathf.Cos(turn * Mathf.Deg2Rad)) * 0.2f, 0), Quaternion.Euler(0, turn, 0) * Quaternion.Euler(R(2, 9), 0, R(-4, 4)) * Quaternion.Euler(0, Across(i) - turn, 0));
            return pole;
        }).ToList();
    }

    /// The cells of Places/sign_d, in the order of Tools/make_sign_pictures.py.
    static readonly string[] Boards = { "개울", "폭포", "잠긴 나무", "산속 온천", "바람 고개", "대피소", "북벽", "거울 못", "야영지", "산정 호수", "연습 절벽" };

    /// A weathered post with a board for every way that leaves here, its end cut to an arrow (Tools/make_signs.py). `eyes`: where those stop who look for the way, on each way in; `to`: a place some steps along it.
    internal static void Sign(Vector2 at, Vector2[] eyes, params (string name, Vector2 to)[] boards)
    {
        var skin = Skin("sign", "Places/sign_d.jpg", "Places/sign_n.jpg", 0.15f);
        skin.shader = Shader.Find("WildCamping/Wet"); // the tarn's is put up after RainBuilder has given it to all others
        skin.SetFloat("_Thickness", 0.38f); // Wet.hlsl knows it by this
        var dice = new System.Random(Boards.ToList().IndexOf(boards[0].name) + 31); // its own, or all that is laid after it would lie elsewhere
        float Any(float a, float b) => a + (b - a) * (float)dice.NextDouble();
        var sign = new GameObject("Signpost " + boards[0].name).transform;
        sign.SetParent(root, false);
        sign.SetPositionAndRotation(On(at), Quaternion.Euler(Any(-2.5f, 2.5f), 0, Any(-2.5f, 2.5f)));
        float girth = Any(0, 360);
        var parts = new List<(MeshRenderer[] looks, Matrix4x4 lies, Vector2 cell)>();
        var models = new List<GameObject>();
        MeshRenderer[] Part(string name) { models.Add(Model(name, (_, m) => m)); return models[^1].GetComponentsInChildren<MeshRenderer>().OrderBy(r => r.name).ToArray(); }
        parts.Add((Part("signpost"), Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, Any(0, 360), 0), new Vector3(1, 1.2f, 1)), default));
        var told = new List<string>();
        for (int i = 0; i < boards.Length; i++)
        {
            int cell = System.Array.IndexOf(Boards, boards[i].name);
            var looks = Part(boards[i].name.Length > 2 ? "signboard_long" : "signboard_short");
            // It shows the way, but turned from it by as little as lets all read it who come from elsewhere: along one's sight the letters are lost. Letters are on both faces.
            Vector2 true_ = (boards[i].to - at).normalized;
            var sights = eyes.Where(e => Vector2.Angle(e - at, true_) > 45).Select(e => (at - e).normalized).ToArray();
            Vector2 Off(float turn) => Quaternion.Euler(0, 0, turn) * true_;
            float Read(Vector2 w) => sights.Select(e => Mathf.Abs(w.x * e.y - w.y * e.x)).DefaultIfEmpty(1).Min();
            // Who comes from where it points sees it end on, coming at them; turned further it would send them off to the side.
            int most = sights.Length < eyes.Length ? 12 : 60;
            float off = Enumerable.Range(-most, 2 * most + 1).OrderByDescending(t => Mathf.Min(0.78f, Read(Off(t))) - Mathf.Abs(t) / 300f).First();
            Vector2 way = Off(off);
            Vector2 sight = sights.OrderBy(e => Mathf.Abs(way.x * e.y - way.y * e.x)).DefaultIfEmpty(true_).First();
            told.Add($"{boards[i].name} {off:0} degrees off, {Read(way):0.00} of its width seen");
            bool right = looks[0].bounds.center.x > root.position.x; // which way the model's arrow points
            var stands = Quaternion.Euler(0, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg + (right ? -90 : 90), 0);
            var out_ = stands * Vector3.forward;
            float side = Mathf.Sign(-(out_.x * sight.x + out_.z * sight.y)); // bolted on the side where it is read most aslant: from there the post would hide its first letter
            parts.Add((looks, Matrix4x4.TRS(Vector3.up * (1.54f - 0.25f * i) + out_ * (side * 0.071f) + new Vector3(way.x, 0, way.y) * 0.05f, stands * Quaternion.Euler(0, 0, Any(-1.5f, 1.5f)), new Vector3(Any(1.42f, 1.52f), Any(1.42f, 1.5f), 1.1f)), new Vector2(cell % 3 * 682 / 2048f, -(cell / 3) * 160 / 1024f)));
        }
        Renderer[] Look(int level)
        {
            var mesh = new Mesh { name = $"sign_{System.Array.IndexOf(Boards, boards[0].name)}_{(int)at.y}_{level}" };
            mesh.CombineMeshes(parts.Select(p =>
            {
                var own = Object.Instantiate(p.looks[level].GetComponent<MeshFilter>().sharedMesh);
                own.uv = own.uv.Select(q => q.x < 682 / 2048f && q.y > 1 - 160 / 1024f ? q + p.cell : q).ToArray(); // the boards carry the first name
                return new CombineInstance { mesh = own, transform = p.lies * p.looks[level].localToWorldMatrix };
            }).ToArray());
            AssetDatabase.CreateAsset(mesh, World + mesh.name + ".asset");
            return new[] { StreamBuilder.Put(sign, "signpost", mesh, skin, level < 2) };
        }
        StreamBuilder.Levels(sign, (0.25f, Look(0)), (0.08f, Look(1)), (0.01f, Look(2)));
        // Wedged with three stones as large as a fist or two, half of each in the earth, as in ground too stony to dig deep. Chips of slate stood on edge there or hung in the air.
        for (int i = 0; i < 3; i++)
        {
            float turn = (girth + i * 120 + Any(-25, 25)) * Mathf.Deg2Rad, wide = Any(0.16f, 0.25f);
            var stone = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(World + $"rock_{(int)Any(0, 12.99f)}_look.prefab"), sign);
            var bounds = stone.GetComponentInChildren<MeshRenderer>().bounds.size;
            stone.transform.localScale *= wide / Mathf.Max(bounds.x, bounds.z);
            stone.transform.SetPositionAndRotation(On(at + new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * (0.05f + wide / 2)), Quaternion.Euler(Any(-12, 12), Any(0, 360), Any(-12, 12)));
            bounds = stone.GetComponentInChildren<MeshRenderer>().bounds.size;
            stone.transform.position += Vector3.up * (On(at).y + 0.025f + 0.55f * bounds.y - stone.GetComponentInChildren<MeshRenderer>().bounds.max.y);
            // Of 8,000 faces close by nothing is seen on a stone of 20 cm, and its shadow falls on its own bed.
            stone.GetComponentsInChildren<MeshFilter>().First(f => f.name.EndsWith("LOD0")).sharedMesh = PlacesBuilder.Part(stone, "LOD1"); // Part here is the sign's own
            foreach (var r in stone.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            foreach (var c in stone.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        }
        foreach (var m in models) Object.DestroyImmediate(m);
        var trunk = sign.gameObject.AddComponent<CapsuleCollider>();
        (trunk.center, trunk.radius, trunk.height) = (new Vector3(0, 0.85f, 0), 0.07f, 1.8f);
        Debug.Log($"SIGN {string.Join(", ", boards.Select(b => b.name))} at {at}, read from {string.Join(" ", eyes)}: {string.Join(", ", told)}");
    }

    /// Where the paths part: behind the fork between the two, seen by one who comes from the camp. The names of `a` and `b` are where they lead.
    static string Fork(List<Vector2> a, string toA, List<Vector2> b, string toB, params (string name, Vector2 to)[] more)
    {
        int Near(Vector2 p) => Enumerable.Range(0, b.Count).OrderBy(i => (b[i] - p).sqrMagnitude).First();
        int last = Enumerable.Range(0, a.Count).Last(i => (a[Mathf.Min(i, a.Count - 1)] - b[Near(a[i])]).magnitude < 1.5f), k = last;
        while (k < a.Count - 1 && (a[k] - b[Near(a[k])]).magnitude < 3.4f) k++;
        int other = Near(a[k]);
        var at = (a[k] + b[other]) / 2;
        Sign(at, new[] { a[Mathf.Max(0, last - 6)] }, more.Prepend((toB, b[Mathf.Min(b.Count - 1, other + 8)])).Prepend((toA, a[Mathf.Min(a.Count - 1, k + 8)])).ToArray());
        return $"| {toA} parts from {toB} at {at} ";
    }

    /// Draws four neighbours at a time as one; all in one would be drawn as finely as the nearest of them.
    static void Join(List<GameObject> heaps, List<GameObject> poles)
    {
        for (int n = 0; n < heaps.Count; n += 4)
        {
            MeshRenderer[][] Four(List<GameObject> of) => of.Skip(n).Take(4).Select(h => h.GetComponentsInChildren<MeshRenderer>().OrderBy(r => r.name).ToArray()).ToArray();
            MeshRenderer[][] stones = Four(heaps), wood = Four(poles);
            var part = new GameObject("Cairns").transform;
            part.SetParent(root, false);
            Renderer[] Look(int level)
            {
                Mesh One(MeshRenderer[][] of)
                {
                    var one = new Mesh();
                    one.CombineMeshes(of.Select(h => new CombineInstance { mesh = h[level].GetComponent<MeshFilter>().sharedMesh, transform = h[level].localToWorldMatrix }).ToArray());
                    return one;
                }
                var mesh = new Mesh { name = $"cairns_{n / 4}_{level}" };
                mesh.CombineMeshes(new[] { One(stones), One(wood) }.Select(m => new CombineInstance { mesh = m }).ToArray(), false, false);
                mesh.SetUVs(1, new Vector2[mesh.vertexCount]); // left out, Twigs.hlsl reads the first picture's there as a branch's thickness, and the poles burst
                AssetDatabase.CreateAsset(mesh, World + mesh.name + ".asset");
                var look = StreamBuilder.Put(part, "cairns", mesh, stones[0][0].sharedMaterial, level < 2);
                look.sharedMaterials = new[] { stones[0][0].sharedMaterial, wood[0][0].sharedMaterial };
                return new[] { look };
            }
            StreamBuilder.Levels(part, (0.9f, Look(0)), (0.3f, Look(1)), (0.04f, Look(2)));
            foreach (var h in heaps.Skip(n).Take(4)) { Object.DestroyImmediate(h.GetComponent<LODGroup>()); foreach (var r in h.GetComponentsInChildren<MeshRenderer>()) Object.DestroyImmediate(r); }
            foreach (var p in poles.Skip(n).Take(4)) Object.DestroyImmediate(p);
        }
    }

    /// The paths' material. The ground's own pebbles run on through it, see Path.hlsl.
    static Material Dirt()
    {
        var m = StreamBuilder.Make("path", "WildCamping/Path");
        foreach (var f in StreamBuilder.finish) f();
        StreamBuilder.finish.Clear();
        const string art = "Assets/Art/Ground/";
        foreach (var (slot, file) in new[] { ("_BaseColorMap", "path_d"), ("_NormalMap", "path_n"), ("_PebbleD", "pebble_d"), ("_PebbleN", "pebble_n"), ("_PebbleM", "pebble_m"), ("_GrassD", "grass_d"), ("_GrassM", "grass_m"), ("_NeedleD", "forest_d"), ("_NeedleN", "forest_n"), ("_NeedleM", "forest_m") })
            m.SetTexture(slot, StreamBuilder.Picture(art + file + ".jpg"));
        m.EnableKeyword("_NORMALMAP");
        m.EnableKeyword("_NORMALMAP_TANGENT_SPACE");
        m.SetTexture("_GroundNoise", ground.materialTemplate.GetTexture("_GroundNoise"));
        return m;
    }

    /// The stream's builder digs its bed once more and strews gravel after the paths were laid: they come to lie on the ground as it is then, and learn what it is made of.
    internal static void Settle(Terrain terrain)
    {
        ground = terrain;
        Seat("");
        Edge();
        Fringe();
        Roots(ground.terrainData.treeInstances.Where(t => t.prototypeIndex < 2).Select(t => Flat(At(t))).ToArray());
    }

    /// A path for a place whose ground is only made later, with its cairns.
    internal static void Track(Terrain terrain, string name, List<Vector2> way, List<Vector2> cairns)
    {
        (ground, root) = (terrain, GameObject.Find("Places").transform);
        rng ??= new System.Random(17);
        var bare = new HashSet<Vector2Int>();
        Lay(name, way, AssetDatabase.LoadAssetAtPath<Material>(World + "stream_path.mat"), new(), bare, null);
        Seat(name + " ");
        Join(Heaps(cairns, 1.15f), Poles(cairns)); // on a slope they stand deep in the ground, and there is nothing else to go by
        var cover = Object.FindAnyObjectByType<GroundCover>();
        cover.trodden = cover.trodden.Concat(bare).ToArray();
    }

    /// Once the others have put down their stones and dug their basins: nothing one would stick at lies in the paths, and no step in them is too steep to stand on.
    internal static void Walkable(Terrain terrain)
    {
        ground = terrain;
        var data = ground.terrainData;
        var paths = Object.FindObjectsByType<MeshFilter>().Where(f => f.name is "path" or "far path" && f.transform.parent.name.StartsWith("Path ")).ToArray();
        var line = paths.Where(f => f.name == "path").SelectMany(f => f.sharedMesh.vertices.Where((_, i) => i % 7 == 3)).ToList();
        Vector3 Slope(Vector3 p) => data.GetInterpolatedNormal(p.x / Landscape.Size + 0.5f, p.z / Landscape.Size + 0.5f);
        var before = paths.Select(f => f.sharedMesh.vertices.Select(v => (On(Flat(v)).y, Slope(v))).ToArray()).ToArray();
        const int R = 6, wide = 2 * R + 1;
        int res = data.heightmapResolution, graded = 0;
        for (int pass = 0; pass < 6; pass++)
            foreach (var p in line)
            {
                if (Vector3.Angle(Slope(p), Vector3.up) < 43) continue;
                int x = Mathf.RoundToInt((p.x / Landscape.Size + 0.5f) * (res - 1)), z = Mathf.RoundToInt((p.z / Landscape.Size + 0.5f) * (res - 1));
                var h = data.GetHeights(x - 2 * R, z - 2 * R, 4 * R + 1, 4 * R + 1);
                var to = new float[wide, wide];
                for (int j = 0; j < wide; j++)
                    for (int i = 0; i < wide; i++)
                    {
                        float sum = 0, all = 0;
                        for (int b = -R; b <= R; b++) for (int a = -R; a <= R; a++) { float w = Mathf.Exp(-(a * a + b * b) / 8f); sum += h[j + R + b, i + R + a] * w; all += w; }
                        to[j, i] = Mathf.Lerp(sum / all, h[j + R, i + R], Mathf.SmoothStep(0, 1, new Vector2(i - R, j - R).magnitude / R));
                    }
                data.SetHeights(x - R, z - R, to);
                graded++;
            }
        foreach (var (f, was) in paths.Zip(before, (f, was) => (f, was)))
        {
            var mesh = f.sharedMesh;
            var at = mesh.vertices;
            var now = at.Select(v => (On(Flat(v)).y, Slope(v))).ToArray();
            if (now.Zip(was, (a, b) => Mathf.Abs(a.y - b.y)).Max() < 0.001f) continue;
            mesh.normals = mesh.normals.Select((n, i) => (n + now[i].Item2 - was[i].Item2).normalized).ToArray();
            mesh.vertices = at.Select((v, i) => v + Vector3.up * (now[i].y - was[i].y)).ToArray();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
        }
        // The pond's overflow was laid on the ground as it was before Refine.
        if (GameObject.Find("Spill") is { } over)
        {
            var spill = over.GetComponent<MeshFilter>().sharedMesh;
            spill.vertices = spill.vertices.Select((v, i) => i < 7 * 5 ? v : On(Flat(v), 0.02f + 0.01f * (2 - Mathf.Abs(i % 5 - 2)))).ToArray();
            spill.RecalculateNormals();
            EditorUtility.SetDirty(spill);
        }
        Physics.SyncTransforms();
        var gone = new HashSet<GameObject>();
        for (int i = 1; i < line.Count; i++)
            for (float t = 0; t < 1 && (line[i] - line[i - 1]).magnitude < 4; t += 0.25f)
            {
                var p = On(Flat(Vector3.Lerp(line[i - 1], line[i], t)));
                foreach (var c in Physics.OverlapCapsule(p + Vector3.up * 0.65f, p + Vector3.up * 1.5f, 0.3f)) if (c.name.StartsWith("rock_")) gone.Add(c.gameObject);
            }
        foreach (var g in gone) Object.DestroyImmediate(g);
        Debug.Log($"PATHS {graded} steep places graded, {gone.Count} stones out of the way, steepest {line.Max(p => Vector3.Angle(Slope(p), Vector3.up)):0}");
    }

    /// 0 on the hearth, 1 where the rows of a strip, a metre apart, no longer reach into its ring of stones: every way begins at the fire, 5 cm over the ground, and its gravel came up through the ashes.
    internal static float OffFire(Vector2 p) => Object.FindAnyObjectByType<Campfire>() is { } fire ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.8f, 1.6f, (Flat(fire.transform.position) - p).magnitude)) : 1;

    /// A strip lies 5 cm over the ground: the camp's small things sank into it, the pot had gravel for a floor. None of it where they stand.
    internal static void Aside(Mesh mesh)
    {
        var (at, tint, faces) = (mesh.vertices, mesh.colors, mesh.triangles);
        foreach (string name in new[] { "camp_pot", "camp_lid", "camp_lantern", "camp_thermos" })
        {
            if (GameObject.Find(name) is not { } thing) continue;
            var foot = Flat(thing.transform.position);
            float over = float.MinValue;
            for (int f = 0; f < faces.Length; f += 3)
            {
                var (a, b, c) = (faces[f], faces[f + 1], faces[f + 2]);
                if (Mathf.Min(HandleUtility.DistancePointToLineSegment(foot, Flat(at[a]), Flat(at[b])), HandleUtility.DistancePointToLineSegment(foot, Flat(at[b]), Flat(at[c])), HandleUtility.DistancePointToLineSegment(foot, Flat(at[c]), Flat(at[a]))) > 0.2f) continue;
                over = Mathf.Max(over, (at[a].y + at[b].y + at[c].y) / 3 - thing.transform.position.y);
                foreach (int i in new[] { a, b, c }) tint[i].r = 0;
            }
            if (over > float.MinValue) Debug.Log($"PATHS leave {name} free, the strip lay {over * 100:0.0} cm over its foot");
        }
        mesh.colors = tint;
    }

    static void Seat(string only)
    {
        var data = ground.terrainData;
        var now = data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight);
        float Share(Vector3 p, params int[] of)
        {
            float x = (p.x / Landscape.Size + 0.5f) * data.alphamapWidth - 0.5f, z = (p.z / Landscape.Size + 0.5f) * data.alphamapHeight - 0.5f, sum = 0;
            for (int j = 0; j < 2; j++) for (int i = 0; i < 2; i++)
                foreach (int l in of) sum += now[(int)z + j, (int)x + i, l] * (j == 0 ? 1 - z % 1 : z % 1) * (i == 0 ? 1 - x % 1 : x % 1);
            return sum;
        }
        // Where the pond runs over there is no path, or its strip and the water cut each other into shreds. On bare rock feet leave little: only some grit, with gaps.
        var spill = Land.Small ? new[] { Vector2.one * 1e6f } : GameObject.Find("Spill").GetComponent<MeshFilter>().sharedMesh.vertices.Where((_, i) => i % 5 == 2).Select(Flat).ToArray();
        float Trod(Vector3 p) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.7f, 1.5f, spill.Min(s => (s - Flat(p)).magnitude))) * (1 - 0.4f * Share(p, 2, 5)) * OffFire(Flat(p));
        var firs = data.treeInstances.Where(t => t.prototypeIndex < 3).Select(t => (at: Flat(At(t)), reach: GroundCover.Needles(t))).ToArray();
        foreach (var path in Object.FindObjectsByType<MeshFilter>().Where(f => f.name is "path" or "far path" && f.transform.parent.name.StartsWith("Path " + only)))
        {
            // Blue is snow.
            var mesh = path.sharedMesh;
            var over = firs.Where(f => mesh.bounds.SqrDistance(new Vector3(f.at.x, mesh.bounds.center.y, f.at.y)) < f.reach * f.reach).ToArray();
            // Needles also lie between the firs: there the path was a meadow's, pale as sand and torn off at the rim like paper.
            float Shade(Vector3 p) => Mathf.Max(over.Select(f => GroundCover.Shade((f.at - Flat(p)).magnitude, f.reach)).DefaultIfEmpty(0).Max(), Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.4f, 0.75f, Share(p, 1) / Mathf.Max(0.1f, Share(p, 0, 1)))));
            mesh.colors = mesh.vertices.Zip(mesh.colors, (v, c) => { float g = Share(v, Pebble, 2, 5, 4); return new Color(c.r * Trod(v), g, Share(v, 4), Shade(v)); }).ToArray();
            mesh.vertices = mesh.vertices.Zip(mesh.colors, (v, c) => (v, c)).Select((p, i) => On(Flat(p.v), path.name != "path" ? 0.12f : 0.05f + Rim[i % 7] * (1 - p.c.g))).ToArray();
            Aside(mesh);
            if (path.name == "path") mesh.vertices = Clear(mesh.vertices, mesh.colors, mesh.triangles);
            Lit(mesh, data);
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
        }
    }

    /// Trodden hollow, deepest under firs, least over gravel. Mostly in how the light falls on it: a rim as high as it seems would show the strip's own triangles against the ground.
    /// Where the strip ends it is lit as the ground is: tilted there, it was cut out of the floor along a dark line when the sun stood low.
    internal static void Lit(Mesh mesh, TerrainData data)
    {
        var (at, tint) = (mesh.vertices, mesh.colors);
        mesh.normals = at.Select((p, i) => (data.GetInterpolatedNormal(p.x / Landscape.Size + 0.5f, p.z / Landscape.Size + 0.5f) - (at[i / 7 * 7 + 6] - at[i / 7 * 7]).normalized * (Fall[i % 7] * (1 - 0.5f * tint[i].g) * (0.5f + 0.5f * tint[i].a))).normalized).ToArray();
    }

    /// Lifts the trodden middle where a hump of the ground came through between its corners: dark splinters lay on the path.
    static Vector3[] Clear(Vector3[] at, Color[] tint, int[] faces)
    {
        for (int n = 0; n < 2; n++)
            for (int f = 0; f < faces.Length; f += 3)
            {
                int a = faces[f], b = faces[f + 1], c = faces[f + 2];
                if (tint[a].r + tint[b].r + tint[c].r < 1) continue;
                float under = 0.015f;
                foreach (var p in new[] { (at[a] + at[b]) / 2, (at[b] + at[c]) / 2, (at[c] + at[a]) / 2, (at[a] + at[b] + at[c]) / 3 }) under = Mathf.Max(under, Y(p.x, p.z) + 0.03f - p.y);
                if (under > 0.015f) foreach (int i in new[] { a, b, c }) at[i].y += Mathf.Min(under, 0.2f);
            }
        return at;
    }

    /// Across a path, from rim to rim: metres it rises, and the slope it is lit with.
    static readonly float[] Rim = { -0.02f, 0.02f, 0.01f, -0.01f, 0.01f, 0.02f, -0.02f }, Fall = { 0, 0.1f, -0.45f, 0, 0.45f, -0.1f, 0 };

    /// Where a way passes close by the trunk of a fir the back of a root shows across it, in three places at most and 12 m apart. Both ends go down into the earth (Tools/make_roots.py).
    static void Roots(Vector2[] trunks)
    {
        var shapes = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "roots.fbx").GetComponentsInChildren<MeshFilter>().OrderBy(f => f.name).ToArray();
        var skin = Skin("roots", "Places/roots_d.jpg", "Places/roots_n.jpg", 0.25f);
        skin.SetColor("_BaseColor", new Color(0.96f, 1, 1.1f)); // the scan is reddish brown and lay in the moonlight like clay; much greyer, and by day it looked like concrete
        var needles = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Cover/litter_1.fbx").GetComponentsInChildren<MeshFilter>().OrderBy(f => f.name).First();
        var floor = AssetDatabase.LoadAssetAtPath<Material>(World + "floor.mat");
        var own = new System.Random(31);
        var log = new StringWriter();
        foreach (var way in Object.FindObjectsByType<MeshFilter>().Where(f => f.name == "path" && f.transform.parent.name.StartsWith("Path ")).GroupBy(f => f.transform.parent.name[5..f.transform.parent.name.LastIndexOf(' ')]).OrderBy(g => g.Key, System.StringComparer.Ordinal))
        {
            var rows = way.SelectMany(f => { var (v, c) = (f.sharedMesh.vertices, f.sharedMesh.colors); return Enumerable.Range(1, v.Length / 7 - 2).Select(r => (part: f.transform.parent, at: Flat(v[r * 7 + 3]), along: Flat(v[r * 7 + 10] - v[r * 7 - 4]).normalized, shade: c[r * 7 + 3].a, gravel: c[r * 7 + 3].g, half: Flat(v[r * 7 + 6] - v[r * 7]).magnitude / 2)); });
            var put = new List<Vector2>();
            foreach (var (row, trunk) in rows.Where(r => r.shade > 0.4f && r.gravel < 0.1f).Select(r => (r, trunk: trunks.OrderBy(t => (t - r.at).sqrMagnitude).First())).Where(r => (r.trunk - r.r.at).magnitude is > 1 and < 4.5f).OrderBy(r => (r.trunk - r.r.at).sqrMagnitude))
            {
                if (put.Count == 8) break;
                if (put.Any(p => (p - row.at).sqrMagnitude < 36)) continue;
                put.Add(row.at);
                // From the trunk outwards, across the way rather than along it.
                Vector2 off = (row.at - trunk).normalized, over = new(-row.along.y, row.along.x);
                if (Vector2.Dot(off, over) < 0) over = -over;
                off = (off + over).normalized;
                var turn = Matrix4x4.TRS(new Vector3(row.at.x, 0, row.at.y), Quaternion.LookRotation(new Vector3(-off.y, 0, off.x)), new Vector3(1, 1, put.Count % 2 * 2 - 1) * (0.95f + 0.25f * (float)own.NextDouble()));
                var part = new GameObject("Roots").transform;
                part.SetParent(row.part, false);
                Renderer Lay(string name, MeshFilter model, Matrix4x4 at, Material skin)
                {
                    var (shape, lay) = (model.sharedMesh, at * model.transform.localToWorldMatrix);
                    var mesh = Object.Instantiate(shape);
                    mesh.name = $"roots_{way.Key.Replace(' ', '_')}_{put.Count}_{name}";
                    mesh.vertices = shape.vertices.Select(v => lay.MultiplyPoint3x4(v)).Select(v => On(Flat(v), v.y + 0.05f * Mathf.InverseLerp(row.half + 0.1f, row.half - 0.15f, Mathf.Abs(Vector2.Dot(Flat(v) - row.at, over))))).ToArray(); // they follow every hump, and beside the path they lie as much lower as it does
                    if (lay.determinant < 0) mesh.triangles = mesh.triangles.Reverse().ToArray();
                    mesh.RecalculateNormals();
                    mesh.normals = mesh.normals.Select(n => (n + Vector3.up).normalized).ToArray(); // no light comes back from the ground here: the side away from the sun was black
                    mesh.RecalculateTangents(); mesh.RecalculateBounds();
                    AssetDatabase.CreateAsset(mesh, World + mesh.name + ".asset");
                    return StreamBuilder.Put(part, "roots", mesh, skin, false);
                }
                // What is washed down the path lies heaped against its upper side.
                Vector2 up = new(-off.y, off.x);
                if (Y(row.at.x + up.x, row.at.y + up.y) < Y(row.at.x - up.x, row.at.y - up.y)) up = -up;
                var drift = Matrix4x4.TRS(On(row.at + up * 0.17f, 0.008f) - Vector3.up * Y(row.at.x + up.x * 0.17f, row.at.y + up.y * 0.17f), Quaternion.LookRotation(new Vector3(up.x, 0, up.y)), new Vector3(1.25f, 2, 0.45f));
                StreamBuilder.Levels(part, (0.2f, new[] { Lay("0", shapes[0], turn, skin), Lay("needles", needles, drift, floor) }), (0.04f, new[] { Lay("1", shapes[1], turn, skin) }));
            }
            if (put.Count > 0) log.Write($" {way.Key} {string.Join(" ", put.Select(p => p.ToString("0")))}");
        }
        Debug.Log("PLACES roots" + log);
    }

    /// Where the fans run out into the turf, within 56 m of a way: the paint ended there as if cut with scissors. Handfuls of stones lie over its edge, thinning out into the grass: four of them, always the same
    /// meshes, for as meshes of their own 32 000 stones took 600 MB.
    static void Fringe()
    {
        var middles = Object.FindObjectsByType<MeshFilter>().Where(f => f.name == "path" && f.transform.parent.name.StartsWith("Path ")).SelectMany(f => f.sharedMesh.vertices.Where((_, i) => i % 7 == 3)).Where(v => v.y is > 12 and < 700).Select(Flat).ToArray();
        var dice = new System.Random(59);
        float Any(float a, float b) => a + (b - a) * (float)dice.NextDouble();
        var shapes = Enumerable.Range(0, 4).Select(i => AssetDatabase.LoadAssetAtPath<GameObject>(Art + $"chip_{i}.fbx").GetComponentsInChildren<MeshFilter>().OrderBy(f => f.name).ToArray()).ToArray();
        var skin = AssetDatabase.LoadAssetAtPath<Material>(World + "fallen.mat"); // the cairns' own, but a little darker, and after sunset not paler than the scree it lies on (Wet.hlsl, 0.25)
        if (!skin) AssetDatabase.CreateAsset(skin = new Material(Shader.Find("WildCamping/Wet")), World + "fallen.mat");
        var cairn = AssetDatabase.LoadAssetAtPath<Material>(World + "waymark.mat");
        skin.shader = cairn.shader;
        skin.CopyPropertiesFromMaterial(cairn);
        skin.SetFloat("_Thickness", 0.25f); // not 0.2: the moths have that
        skin.SetColor("_BaseColor", cairn.GetColor("_BaseColor") * new Color(0.95f, 0.91f, 0.84f));
        var root = new GameObject("Stones at the fans' edges").transform;
        var handfuls = Enumerable.Range(0, 4).Select(n =>
        {
            var put = Enumerable.Range(0, 26).Select(_ =>
            {
                float size = 0.12f + 0.45f * Mathf.Pow(Any(0, 1), 3), way = Any(0, Mathf.PI * 2), off = 1.7f * Mathf.Sqrt(Any(0, 1));
                return (kind: dice.Next(4), at: Matrix4x4.TRS(new Vector3(Mathf.Cos(way) * off, 0.05f * size, Mathf.Sin(way) * off * 0.7f), Quaternion.Euler(Any(-14, 14), Any(0, 360), Any(-14, 14)), Vector3.one * size));
            }).ToArray();
            var part = new GameObject("Handful").transform;
            Renderer[] Look(int level)
            {
                var mesh = new Mesh { name = $"handful_{n}_{level}" };
                mesh.CombineMeshes(put.Select(s => new CombineInstance { mesh = shapes[s.kind][level].sharedMesh, transform = s.at * shapes[s.kind][level].transform.localToWorldMatrix }).ToArray());
                AssetDatabase.CreateAsset(mesh, World + mesh.name + ".asset");
                return new[] { StreamBuilder.Put(part, "stones", mesh, skin, level == 0) };
            }
            StreamBuilder.Levels(part, (0.35f, Look(0)), (0.12f, Look(1)), (0.04f, Look(2)));
            var made = PrefabUtility.SaveAsPrefabAsset(part.gameObject, World + $"handful_{n}.prefab"); // written out one by one they made the scene file 50 MB larger
            Object.DestroyImmediate(part.gameObject);
            return made;
        }).ToArray();
        int res = paint.GetLength(0), count = 0;
        foreach (var cell in middles.SelectMany(m => Enumerable.Range(0, 225).Select(i => Vector2Int.FloorToInt(m / 8) + new Vector2Int(i % 15 - 7, i / 15 - 7))).Distinct().OrderBy(c => c.x).ThenBy(c => c.y).ToArray())
            for (int i = 0; i < 7; i++)
            {
                var p = (cell + new Vector2(Any(0, 1), Any(0, 1))) * 8;
                float keep = Any(0, 1), turn = Any(0, 360), size = Any(0.8f, 1.3f);
                float share = paint[Mathf.Clamp(Mathf.RoundToInt((p.y / Landscape.Size + 0.5f) * (res - 1)), 0, res - 1), Mathf.Clamp(Mathf.RoundToInt((p.x / Landscape.Size + 0.5f) * (res - 1)), 0, res - 1), Pebble];
                if (keep > Mathf.Clamp01(share * 3) * Mathf.Clamp01((1.1f - share) * 3) || Y(p.x, p.y) is < 12 or > 700 || middles.Any(m => (m - p).sqrMagnitude < 7)) continue;
                var up = ground.terrainData.GetInterpolatedNormal(p.x / Landscape.Size + 0.5f, p.y / Landscape.Size + 0.5f);
                if (up.y < 0.72f) continue;
                var one = ((GameObject)PrefabUtility.InstantiatePrefab(handfuls[count++ % 4], root)).transform;
                one.SetPositionAndRotation(On(p), Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, turn, 0));
                one.localScale = Vector3.one * size;
            }
        Debug.Log($"PLACES {count} handfuls of stones at the fans' edges");
    }

    /// Pale stones along both edges of the ways to the fishing places and the spring, as people lay them to find the way back by night: they catch the moon and the lantern. Close together over gravel, where the path itself is lost.
    static void Edge()
    {
        var paths = Object.FindObjectsByType<MeshFilter>().Where(f => f.name == "path" && f.transform.parent.name.StartsWith("Path ")).OrderBy(f => f.transform.parent.name, System.StringComparer.Ordinal).ToArray();
        string Way(MeshFilter f) => f.transform.parent.name[5..f.transform.parent.name.LastIndexOf(' ')];
        var middles = paths.SelectMany(f => f.sharedMesh.vertices.Where((_, i) => i % 7 == 3).Select(v => (way: Way(f), at: Flat(v)))).ToArray();
        var shapes = Enumerable.Range(0, 3).Select(i => AssetDatabase.LoadAssetAtPath<GameObject>(Art + $"wayside_{i}.fbx").GetComponentsInChildren<MeshFilter>().OrderBy(f => f.name).ToArray()).ToArray();
        var skin = Skin("pale_stone", "Places/waymark_d.jpg", "Places/waymark_n.jpg", 0.2f);
        Forest.Boulder(skin); // lichen, moss, earth at the foot
        var own = new System.Random(23);
        float Any(float a, float b) => a + (b - a) * (float)own.NextDouble();
        int sum = 0;
        foreach (var path in paths.Where(f => Way(f) is "brook" or "falls" or "bay" or "spring" || Way(f).EndsWith("stand")))
        {
            var (points, colours) = (path.sharedMesh.vertices, path.sharedMesh.colors);
            var put = new List<(int row, int kind, Matrix4x4 at)>();
            for (int row = 2, wait = 0, side = 0; row < points.Length / 7 - 1; row++)
            {
                if (--wait > 0) continue;
                (wait, side) = (Way(path).EndsWith("stand") ? 2 : colours[row * 7 + 3].g > 0.2f ? 1 : 3, 6 - side); // rows are 1 m apart at the stands, 2 m and more elsewhere
                Vector3 rim = points[row * 7 + side], middle = points[row * 7 + 3];
                var p = Flat(rim) + Flat(rim - middle).normalized * Any(-0.1f, 0.15f);
                if (Y(p.x, p.y) < 0.35f || middles.Any(m => m.way != Way(path) && (m.at - p).sqrMagnitude < 1)) continue;
                put.Add((row, own.Next(3), Matrix4x4.TRS(On(p, -0.065f), Quaternion.Euler(Any(-9, 9), Any(0, 360), Any(-9, 9)), Vector3.one * Any(0.8f, 1.25f))));
            }
            sum += put.Count;
            // In pieces of some 30 m, or a whole path would be drawn as finely as its nearest stone.
            foreach (var piece in put.GroupBy(s => s.row / 14))
            {
                var part = new GameObject("Pale stones").transform;
                part.SetParent(path.transform.parent, false);
                Renderer[] Look(int level)
                {
                    var mesh = new Mesh { name = $"{path.sharedMesh.name}_stones_{piece.Key}_{level}" };
                    mesh.CombineMeshes(piece.Select(s => new CombineInstance { mesh = shapes[s.kind][level].sharedMesh, transform = s.at * shapes[s.kind][level].transform.localToWorldMatrix }).ToArray());
                    mesh.colors = Enumerable.Repeat(new Color(0.55f, 0.25f, 0, 0.35f), mesh.vertexCount).ToArray(); // see Boulder.hlsl
                    AssetDatabase.CreateAsset(mesh, World + mesh.name + ".asset");
                    return new[] { StreamBuilder.Put(part, "pale stones", mesh, skin, level == 0) };
                }
                StreamBuilder.Levels(part, (0.9f, Look(0)), (0.35f, Look(1)), (0.08f, Look(2)));
            }
        }
        Debug.Log($"PLACES pale stones {sum}");
    }

    /// A trodden strip, 0.4 to 1 m wide and frayed beyond (Path.hlsl), along a way whose points lie a metre or so apart, in pieces of 40 m. Where another path lies already it adds none.

    static void Lay(string name, List<Vector2> way, Material dirt, HashSet<Vector2> laid, HashSet<Vector2Int> bare, List<Vector2> cairns)
    {
        const int across = 7, piece = 40;
        float Stony(Vector2 p) => paint[(int)((p.y / Landscape.Size + 0.5f) * paint.GetLength(0)), (int)((p.x / Landscape.Size + 0.5f) * paint.GetLength(1)), Pebble];
        // Ways part at a sharp angle: they run in one strip until they are a metre and a half apart.
        bool Free(Vector2 p) => !laid.Any(q => (q - p).sqrMagnitude < 1.5f * 1.5f);
        int start = way.FindIndex(p => Free(p));
        if (start < 0) return;
        way = way.Skip(Mathf.Max(0, start - 4)).ToList(); // a little over the other, or its faded end leaves grass between
        int parts = 0;
        for (int from = 0; from < way.Count - 1; from += piece)
        {
            int to = Mathf.Min(from + piece, way.Count - 1);
            if (way.Count - 1 - to < 8) to = way.Count - 1;
            var part = new GameObject($"{(name.StartsWith("spur ") ? "Spur" : "Path")} {name} {parts}").transform; // guide, edge stones and puddles go by "Path"
            part.SetParent(root, false);
            Mesh Strip(int every, float up, bool wear)
            {
                var s = new StreamBuilder.Shape();
                int rows = 0;
                for (int i = from; ; i = Mathf.Min(i + every, to))
                {
                    Vector2 p = way[i], along = (way[Mathf.Min(i + 1, way.Count - 1)] - way[Mathf.Max(i - 1, 0)]).normalized, right = new(along.y, -along.x);
                    float half = 0.08f + 0.6f * Mathf.PerlinNoise(p.x / 4.7f + 11, p.y / 4.7f + 47); // twice as wide in one place as in another
                    // Widest where it leaves the fire: there one has to see it. And where people stand to fish.
                    if (name == "cut") half = 0.15f; else half = Mathf.Max(half, name.EndsWith("stand") ? Mathf.Lerp(1.1f, 0.3f, i / 5f) : Mathf.Lerp(0.6f, 0.2f, i / 25f));
                    if (name == "tarn") half = 0.24f + 0.1f * Mathf.PerlinNoise(p.x / 4.7f + 11, p.y / 4.7f + 47); // one even band: frayed and winding it was lost among the stones
                    else if (Stony(p) > 0.5f) half = Mathf.Max(half, 0.35f + 0.35f * Mathf.PerlinNoise(p.x / 3.1f + 5, p.y / 3.1f + 5)); // stones show it less than grass does
                    float here = Mathf.Clamp01((name.EndsWith("stand") && name != "lake stand" ? i : Mathf.Min(i, way.Count - 1 - i)) / 3f); // begins and ends in the grass, not with a cut; but from where one fishes it runs into the path, or a green patch lay between
                    for (int a = 0; a < across; a++)
                    {
                        float off = (a / (across - 1f) * 2 - 1) * (half + 0.45f), edge = Mathf.Abs(off) - half;
                        var q = p + right * (off + 0.35f * (Mathf.PerlinNoise(p.x / 9 + 71, p.y / 9 + 13) - 0.5f));
                        s.points.Add(On(q, up));
                        s.uvs.Add(q / 1.8f);
                        s.colours.Add(new Color(Mathf.Clamp01(0.5f - edge / 0.9f) * here, 0, 0, 0));
                        if (wear && edge < 0.1f) for (int k = 0; k < 6; k++) bare.Add(Vector2Int.FloorToInt((q + (way[Mathf.Min(i + 1, to)] - p) * k / 6f) * 2)); // up to the next row, 3 m off at most
                    }
                    rows++;
                    if (i == to) break;
                }
                s.Weave(0, rows, across);
                return s.Save($"path_{name.Replace(' ', '_')}_{parts}_{every}");
            }
            // From afar the ground is drawn coarser than it is; there the strip lies higher so as not to drown in it.
            StreamBuilder.Levels(part, (0.35f, new[] { StreamBuilder.Put(part, "path", Strip(1, 0.05f, true), dirt, false) }), (0.03f, new[] { StreamBuilder.Put(part, "far path", Strip(3, 0.12f, false), dirt, false) }));
            parts++;
            if (to == way.Count - 1) break;
        }
        foreach (var p in way) laid.Add(p);
        if (cairns == null) return;
        // The next cairn is always in sight: 8 to 26 m on, where one looks for it, at a bend, on a crest, where grass turns to gravel.
        var gone = new float[way.Count];
        for (int i = 1; i < way.Count; i++) gone[i] = gone[i - 1] + (way[i] - way[i - 1]).magnitude;
        bool Hidden(Vector2 a, Vector2 b) => Enumerable.Range(1, 9).Any(t => { var q = Vector2.Lerp(a, b, t / 10f); return Y(q.x, q.y) > Mathf.Lerp(Y(a.x, a.y) + 1.6f, Y(b.x, b.y) + 0.4f, t / 10f); });
        float Tips(Vector2 p) => Mathf.Floor(ground.terrainData.GetSteepness(p.x / Landscape.Size + 0.5f, p.y / Landscape.Size + 0.5f) / 12);
        // On the side where the slope would not tip it over, else the higher one: along the lake the other lies in the waves.
        Vector2 Beside(int k)
        {
            var along = (way[k + 1] - way[k - 1]).normalized;
            return new[] { 1.5f, -1.5f }.Select(side => way[k] + new Vector2(along.y, -along.x) * side).OrderBy(p => laid.Concat(way).Any(q => (q - p).sqrMagnitude < 1.3f * 1.3f)).ThenBy(Tips).ThenByDescending(p => Y(p.x, p.y)).First();
        }
        float Tells(int from, int k)
        {
            var (a, p, b) = (way[k - 4], way[k], way[k + 4]);
            return Vector2.Angle(p - a, b - p) / 45 + Y(p.x, p.y) - (Y(a.x, a.y) + Y(b.x, b.y)) / 2 + 0.7f * Mathf.Abs(Stony(a) - Stony(b)) + (gone[k] - gone[from]) / 26 - 0.3f * Tips(Beside(k)) - (Hidden(way[from], Beside(k)) ? 10 : 0);
        }
        int Next(int from) => Enumerable.Range(from + 1, way.Count - from - 1).Where(k => k > 4 && k < way.Count - 5 && gone[k] - gone[from] is > 8 and < 26).OrderByDescending(k => Tells(from, k)).FirstOrDefault();
        for (int i = Next(0); i > 0; i = Next(i))
        {
            var c = Beside(i);
            if (!cairns.Exists(o => (o - c).sqrMagnitude < 64)) cairns.Add(c);
        }
    }

    // ---------------------------------------------------------------- trying it out

    /// Builds the world and these places the way WorldBuilder will once it calls Sites.Shape and Add itself.
    public static void Try()
    {
        WorldBuilder.Build();
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        var data = ground.terrainData;
        var h = data.GetHeights(0, 0, data.heightmapResolution, data.heightmapResolution);
        Sites.Shape(h);
        data.SetHeights(0, 0, h);
        var brush = typeof(WorldBuilder).GetMethod("Paint", BindingFlags.NonPublic | BindingFlags.Static);
        data.SetAlphamaps(0, 0, (float[,,])brush.Invoke(null, new object[] { h, Landscape.Size, data.alphamapResolution, data.alphamapLayers }));
        Object.DestroyImmediate(GameObject.Find("Forest"));
        Object.DestroyImmediate(GameObject.Find("Ground cover"));
        var player = GameObject.Find("Player");
        Forest.Plant(ground, player.transform.position);
        Add(player, ground);
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("PLACES TRIED");
    }

    /// Renders every place from eye height and from where it is first seen, to Logs/places.
    public static void Shoot()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        Object.FindAnyObjectByType<Trees>().Spawn();
        var cam = Camera.main;
        var cover = Object.FindAnyObjectByType<GroundCover>();
        const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        typeof(GroundCover).GetMethod("Start", hidden).Invoke(cover, null);
        var grow = typeof(GroundCover).GetMethod("LateUpdate", hidden);
        var sun = GameObject.Find("Sun");
        var lamp = Object.FindAnyObjectByType<Lamp>();
        var trickle = Object.FindAnyObjectByType<Trickle>();
        Directory.CreateDirectory("Logs/places");
        var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        var camp = GameObject.Find("Player").transform.position;
        float night = 0;
        void Shot(string name, Vector3 from, Vector3 to, float lens = 65)
        {
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            cam.fieldOfView = lens;
            for (int i = 0; i < 32; i++)
            {
                lamp.Show(night, from, i * 0.02f);
                trickle.Sparkle(from, 2 + i * 0.02f);
                grow.Invoke(cover, null);
                cam.Render();
            }
            RenderTexture.active = rt;
            image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            File.WriteAllBytes("Logs/places/" + name + ".png", image.EncodeToPNG());
        }
        Vector3 Eye(float x, float z) => On(new Vector2(x, z), 1.65f);
        var hut = GameObject.Find("Hut").transform;
        Vector3 Sheet(int i) => GameObject.Find("Page " + (i + 1)).transform.position;

        Shot("0-camp-page", Sheet(0) + new Vector3(0.9f, 1.1f, -1.1f), Sheet(0));
        Shot("1-bay-far", Eye(camp.x + 2, camp.z + 40), On(Sites.Bay, 5));
        Shot("1-bay", Eye(1013, 394), new Vector3(975, 2, 345));
        Shot("1-bay-low", Eye(1034, 345), new Vector3(960, 3, 362));
        Shot("2-pass-far", Eye(Sites.Pass.x - 90, Sites.Pass.y - 150), On(Sites.BentTree, 5));
        Shot("2-pass-from-shore", Eye(camp.x + 45, camp.z + 190), On(Sites.BentTree, 5), 30);
        Shot("2-pass-camp", On(Sites.Pass + new Vector2(8, 5), 1.65f), On(Sites.Pass + new Vector2(0, -2), 0.6f));
        Shot("2-pass-view", On(Sites.BentTree + new Vector2(-1, -3), 1.65f), new Vector3(Land.Lake.x, 0, Land.Lake.y));
        Shot("2-pass-tree", On(Sites.BentTree + new Vector2(14, -20), 1.65f), On(Sites.BentTree, 9));
        Shot("3-pond-far", Eye(122 + Land.North.x, 1332 + Land.North.y), On(Sites.Pond + new Vector2(-40, -20)), 40);
        Shot("3-pond", On(Sites.Pond + new Vector2(-25, -5), 1.9f), On(Sites.Pond + new Vector2(12, 4), 5));
        Shot("3-pond-spill", Eye(448 + Land.North.x, 1446 + Land.North.y), On(Sites.Pond + new Vector2(-26, 0)));
        Shot("3-pond-above", On(Sites.Pond + new Vector2(22, 26), 1.65f), On(Sites.Pond + new Vector2(-8, -3)));
        Shot("4-hut-far", Eye(154 + Land.North.x, 1296 + Land.North.y), hut.position + Vector3.up);
        Shot("4-hut", hut.TransformPoint(3.6f, 1.75f, 7.5f), hut.TransformPoint(0, 1.5f, 0));
        Shot("4-hut-inside", hut.TransformPoint(-0.5f, 1.8f, 1.1f), hut.TransformPoint(0.7f, 0.75f, -0.9f));
        Shot("4-hut-table", hut.TransformPoint(0.2f, 1.8f, 0.1f), Sheet(4));
        Shot("5-foot-far", Eye(150 + Land.North.x, 1330 + Land.North.y), On(Sites.Foot, 60));
        Shot("5-foot", On(Sites.Foot + new Vector2(1, -5), 1.65f), On(Sites.Foot, 12));
        Shot("6-summit", On(Sites.Summit + new Vector2(2.5f, 4.2f), 1.65f), On(Sites.Summit, 1.2f));
        Shot("6-summit-page", Sheet(6) + new Vector3(0.6f, 1.2f, -0.9f), Sheet(6));
        Shot("6-summit-far", Eye(500, 700), On(Sites.Summit), 30);
        // A page in the hand.
        var held = GameObject.Find("Page 5").transform;
        var (at, turn) = (held.position, held.rotation);
        var eye = hut.TransformPoint(0.2f, 1.8f, -0.1f);
        cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(hut.TransformPoint(0.9f, 1.1f, 2) - eye));
        held.SetPositionAndRotation(cam.transform.TransformPoint(0, -0.012f, 0.27f), cam.transform.rotation * Quaternion.Euler(-90, 0, 0) * Quaternion.Euler(0, 180, 0));
        Shot("7-reading", eye, hut.TransformPoint(0.9f, 1.1f, 2));
        held.SetPositionAndRotation(at, turn);
        // After sunset.
        night = 1;
        sun.transform.rotation = Quaternion.Euler(-9, 98, 0);
        Shot("8-night-hut", hut.TransformPoint(3.6f, 1.75f, 7.5f), hut.TransformPoint(0, 1.5f, 0));
        Shot("8-night-from-camp", camp + new Vector3(0, 1.65f, 0), hut.position);
        Shot("8-night-from-camp-zoom", camp + new Vector3(0, 1.65f, 0), hut.position, 12);
        Debug.Log("PLACES SHOT");
    }

    /// Walks the saved scene's player to every place and picks up every page, without play mode.
    public static void Check()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        void Call(object on, string method) => on.GetType().GetMethod(method, hidden).Invoke(on, null);
        void Must(bool ok, string what) { if (!ok) throw new System.Exception("CHECK FAILED: " + what); }
        var places = Object.FindAnyObjectByType<Places>();
        var journal = Object.FindAnyObjectByType<Journal>();
        var found = new List<Place>();
        Places.Found += found.Add;
        Call(places, "Awake");
        Call(journal, "Start");
        var home = Places.LastCamp.position;
        for (int round = 0; round < 2; round++)
            foreach (var s in places.spots)
            {
                places.player.position = s.at;
                Call(places, "Update");
                Must(Places.Has(s.place) && (!s.camp || Places.LastCamp.position == s.wake.position), s.place + " not remembered");
            }
        Must(found.Count == 7 && found.Distinct().Count() == 7, "each place is found once");
        Must((Places.LastCamp.position - home).magnitude > 500, "the last camp moved");
        foreach (var s in places.spots)
            Must((journal.pages[(int)s.place].bounds.center - s.at).magnitude < s.reach, $"page of {s.place} lies at its place");
        for (int i = 0; i < 7; i++)
        {
            Must(!Journal.Complete, "complete too early");
            journal.Take(i);
            Must(Journal.Has((Place)i) && journal.pages[i].gameObject.activeSelf, "page " + i + " in hand");
            Call(journal, "Turn");
            Must(!journal.pages[i].gameObject.activeSelf && journal.pages[7].gameObject.activeSelf == (i == 6), "page " + i + " put away, the empty one only after the last");
        }
        Call(journal, "Turn");
        Must(Journal.Complete && !journal.pages[7].gameObject.activeSelf, "the empty page is put away");
        Debug.Log("PLACES CHECKED");
    }
}
