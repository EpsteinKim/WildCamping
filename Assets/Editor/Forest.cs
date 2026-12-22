using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

/// Imports the fir models made by Tools/make_trees.py and plants them on the terrain.
public static class Forest
{
    const int Rocks = 13;
    const string Art = "Assets/Art/Trees/", CoverArt = "Assets/Art/Cover/", World = "Assets/World/";

    public static DiffusionProfileSettings Leaves => AssetDatabase.LoadAssetAtPath<DiffusionProfileSettings>(
        "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipelineResources/FoliageDiffusionProfile.asset");

    public static void Plant(Terrain ground, Vector3 camp)
    {
        var bark = Surface("bark", "bark_d.jpg", "bark_n.jpg", false);
        var twig = Surface("twig", "twig_d.png", "twig_n.jpg", true);
        twig.SetColor("_BaseColor", new Color(0.72f, 0.74f, 0.72f)); // the scan is too lime in backlight
        var kinds = new List<TreePrototype>();
        foreach (var name in new[] { "fir_a", "fir_b", "fir_c" })
            kinds.Add(new TreePrototype { prefab = Tree(name, bark, twig, Card(name).near) });

        foreach (var name in new[] { "dead_tree_trunk", "tree_stump_01" }) kinds.Add(new TreePrototype { prefab = Rock(name, name) });
        for (int i = 0; i < Rocks; i++) kinds.Add(new TreePrototype { prefab = Rock("rock_" + i, i < 6 ? "rock_moss_set_01" : "rock_moss_set_02") });

        var data = ground.terrainData;
        data.treePrototypes = kinds.ToArray();
        var rng = new System.Random(3);
        var trees = new List<TreeInstance>();
        const float step = 5.5f;
        for (float z = 4; z < Landscape.Size - 4; z += step)
            for (float x = 4; x < Landscape.Size - 4; x += step)
            {
                float R() => (float)rng.NextDouble();
                float px = x + (R() - 0.5f) * step, pz = z + (R() - 0.5f) * step, u = px / Landscape.Size, v = pz / Landscape.Size;
                float y = data.GetInterpolatedHeight(u, v) + Landscape.Bottom, roll = R();
                float wood = Mathf.PerlinNoise(px / 190 + 40, pz / 190 + 40) * 0.7f + Mathf.PerlinNoise(px / 45 + 90, pz / 45 + 90) * 0.3f;
                float treeLine = Mathf.Clamp01((430 + wood * 120 - y) / 160);
                float density = Mathf.Clamp01((wood - 0.4f) / 0.18f) * 0.8f * treeLine + 0.012f * treeLine;
                float steep = data.GetSteepness(u, v), fromCamp = new Vector2(px - Landscape.Size / 2 - camp.x, pz - Landscape.Size / 2 - camp.z).magnitude;
                if (y < 2.6f || roll > density || steep > 34 || fromCamp < 45)
                {
                    // Rocks gather along the shore and under steep ground; dead wood lies among the trees.
                    float rocky = y < -1.5f ? 0 : y < 2.6f ? 0.05f : steep > 24 && steep < 44 ? 0.035f : 0.006f, pick = R();
                    bool deadwood = y > 2.6f && steep < 20 && wood > 0.45f && pick > rocky && pick < rocky + 0.012f;
                    if (!(pick < rocky || deadwood) || fromCamp < 7) continue;
                    float big = deadwood ? 0.9f + R() * 0.6f : 0.25f + Mathf.Pow(R(), 3) * 1.6f;
                    Add(deadwood ? 3 + rng.Next(2) : 5 + rng.Next(Rocks), big, big * (0.8f + R() * 0.4f));
                    continue;
                }
                // Shorter towards the tree line and at the edge of a wood.
                float size = Mathf.Lerp(0.55f, 1.25f, R() * 0.5f + Mathf.Clamp01((wood - 0.42f) * 3) * 0.5f) * Mathf.Lerp(0.5f, 1, treeLine);
                Add(rng.Next(3), size * (0.9f + R() * 0.2f), size);

                void Add(int kind, float wide, float high) => trees.Add(new TreeInstance
                {
                    position = new Vector3(u, 0, v), prototypeIndex = kind, rotation = R() * Mathf.PI * 2,
                    heightScale = high, widthScale = wide, color = Color.white, lightmapColor = Color.white,
                });
            }
        data.SetTreeInstances(trees.ToArray(), true);
        ground.drawTreesAndFoliage = false;
        var forest = new GameObject("Forest").AddComponent<Trees>();
        forest.ground = ground;
        forest.looks = kinds.ConvertAll(k => AssetDatabase.LoadAssetAtPath<GameObject>(World + k.prefab.name + "_look.prefab")).ToArray();
        var firs = new[] { "fir_a", "fir_b", "fir_c" };
        forest.cards = System.Array.ConvertAll(firs, f => AssetDatabase.LoadAssetAtPath<Mesh>(World + f + "_card.asset"));
        forest.farSkins = System.Array.ConvertAll(firs, f => Card(f).far);
        Debug.Log("TREES " + trees.Count);

        var cover = new GameObject("Ground cover").AddComponent<GroundCover>();
        cover.ground = ground;
        var blades = new[] { Soft("grass_medium_01"), Soft("grass_medium_02") };
        var fern = new[] { Soft("fern_02") };
        cover.plants = new[] { Plant("grass_0", blades), Plant("grass_1", blades), Plant("grass_2", blades), Plant("fern_0", fern), Plant("fern_1", fern) };
    }

    /// The far picture of a fir: with wind for the single trees, without for the merged cells.
    public static (Material near, Material far) Card(string fir) => (Surface(fir + "_card", fir + "_card.png", null, true), Surface(fir + "_far", fir + "_card.png", null, true));

    static Material Soft(string name)
    {
        var m = Surface(name, name + "_d.png", name + "_n.jpg", true, CoverArt);
        m.EnableKeyword("_SOFT_PLANT");
        return m;
    }

    static GroundCover.Plant Plant(string name, Material[] surfaces)
    {
        var plant = new GroundCover.Plant { lods = new Mesh[3] };
        foreach (var f in AssetDatabase.LoadAssetAtPath<GameObject>(CoverArt + name + ".fbx").GetComponentsInChildren<MeshFilter>())
        {
            plant.lods[f.name[^1] - '0'] = f.sharedMesh;
            // Every LOD of a patch may use fewer materials, so match each one by name.
            plant.surfaces.Add(new GroundCover.Surfaces { lod = f.name[^1] - '0', list = System.Array.ConvertAll(f.GetComponent<MeshRenderer>().sharedMaterials,
                m => System.Array.Find(surfaces, s => m.name.StartsWith(s.name))) });
        }
        plant.surfaces.Sort((a, b) => a.lod - b.lod);
        return plant;
    }

    static GameObject Rock(string name, string skin)
    {
        var stone = Surface(skin, skin + "_d.jpg", skin + "_n.jpg", false, CoverArt, "HDRP/Lit");
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CoverArt + name + ".fbx"));
        var lods = new LOD[3];
        float[] until = { 0.35f, 0.1f, 0.012f };
        foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
        {
            r.sharedMaterial = stone;
            int level = r.name[^1] - '0';
            lods[level] = new LOD(until[level], new Renderer[] { r });
            if (level == 1) model.AddComponent<MeshCollider>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
        }
        if (!model.TryGetComponent<LODGroup>(out var group)) group = model.AddComponent<LODGroup>();
        group.SetLODs(lods);
        group.fadeMode = LODFadeMode.CrossFade;
        group.RecalculateBounds();
        var prefab = PrefabUtility.SaveAsPrefabAsset(model, World + name + "_look.prefab");
        // The terrain only needs a stand-in for placement.
        Object.DestroyImmediate(model.GetComponent<MeshCollider>());
        prefab = PrefabUtility.SaveAsPrefabAsset(model, World + name + ".prefab");
        Object.DestroyImmediate(model);
        return prefab;
    }

    public static Material Surface(string name, string colour, string normal, bool leaf, string art = Art, string shader = "WildCamping/Foliage")
    {
        string path = World + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("HDRP/Lit")), path);
        m.shader = Shader.Find("HDRP/Lit");
        if (colour != null) m.SetTexture("_BaseColorMap", Picture(art + colour, false, leaf));
        if (normal != null) m.SetTexture("_NormalMap", Picture(art + normal, true, false));
        m.SetFloat("_Smoothness", normal == null ? 0 : 0.2f);
        m.enableInstancing = true;
        if (leaf)
        {
            m.SetFloat("_AlphaCutoffEnable", 1);
            m.SetFloat("_AlphaCutoff", 0.4f);
            m.SetFloat("_DoubleSidedEnable", 1);
            m.SetFloat("_DoubleSidedNormalMode", normal == null ? 2 : 1);
            m.SetFloat("_MaterialID", normal == null ? 1 : 5); // near needles are translucent: the low sun glows through
            m.SetFloat("_Thickness", 0.6f);
            HDMaterial.SetDiffusionProfile(m, Leaves);
        }
        // HDRP only derives keywords for its own shaders, so set up as Lit and then swap.
        // The card pictures hold the bare scan colour, the near needles are toned down: match them, or far woods glow lime at noon.
        if (name.EndsWith("_card") || name.EndsWith("_far"))
        {
            m.SetColor("_BaseColor", new Color(0.6f, 0.64f, 0.62f));
            // No shine: the flat card faces up and is seen edge-on, where any surface mirrors the sky and the sun and the green turns grey.
            m.SetFloat("_MaterialID", 4);
            m.SetColor("_SpecularColor", Color.black);
        }
        HDMaterial.ValidateMaterial(m);
        m.shader = Shader.Find(shader);
        if (name.EndsWith("_card") || name.EndsWith("_far")) m.EnableKeyword("_CARD");
        if (name.EndsWith("_far")) m.EnableKeyword("_STILL");
        EditorUtility.SetDirty(m);
        return m;
    }

    static Texture2D Picture(string file, bool normal, bool cutout)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(file);
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.alphaIsTransparency = cutout;
        importer.mipMapsPreserveCoverage = cutout;
        importer.alphaTestReferenceValue = 0.4f;
        importer.wrapMode = cutout || file.Contains("_card") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        if (file.Contains("fir_") && file.EndsWith("_card.png")) (importer.mipmapFilter, importer.mipMapBias) = (TextureImporterMipFilter.KaiserFilter, -0.5f); // far crowns keep their boughs
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(file);
    }

    /// For the shadow: every other twig, enlarged to shade as much as everything did, a plain tube for the trunk, and the few longest branches: the others lie in the shade of the twigs, and were most of the triangles.
    static Mesh Shade(string name, Mesh full, int twigs)
    {
        var mesh = Object.Instantiate(full);
        mesh.name = name + "_shadow";
        var points = mesh.vertices;
        for (int part = 0; part < mesh.subMeshCount; part++)
        {
            var faces = mesh.GetTriangles(part);
            if (part != twigs && faces.Length > 900 && faces.Min(i => points[i].y) < 0.5f)
            {
                // The trunk: a plain tube through its middle.
                const int Rings = 24, Sides = 6;
                var up = faces.Distinct().Select(i => points[i]).OrderBy(p => p.y).ToArray();
                int first = points.Length;
                points = points.Concat(Enumerable.Range(0, Rings).SelectMany(k =>
                {
                    var slice = up[(up.Length * k / Rings)..(up.Length * (k + 1) / Rings)];
                    var mid = slice.Aggregate((a, b) => a + b) / slice.Length;
                    float thick = slice.Average(p => new Vector2(p.x - mid.x, p.z - mid.z).magnitude);
                    mid.y = k == 0 ? up[0].y : k == Rings - 1 ? up[^1].y : mid.y;
                    return Enumerable.Range(0, Sides).Select(s => mid + Quaternion.Euler(0, s * 360f / Sides, 0) * Vector3.forward * thick);
                })).ToArray();
                mesh.vertices = points;
                mesh.SetTriangles(Enumerable.Range(0, (Rings - 1) * Sides).SelectMany(q =>
                {
                    int a = first + q, b = first + q / Sides * Sides + (q + 1) % Sides;
                    return new[] { a, a + Sides, b, b, a + Sides, b + Sides };
                }).ToArray(), part);
                continue;
            }
            // Pieces that hang together, seams in the picture aside.
            var root = Enumerable.Range(0, points.Length).ToArray();
            int Root(int i) { while (root[i] != i) i = root[i] = root[root[i]]; return i; }
            for (int i = 0; i < faces.Length; i += 3) { root[Root(faces[i])] = Root(faces[i + 1]); root[Root(faces[i + 1])] = Root(faces[i + 2]); }
            if (part != twigs)
            {
                var first = new Dictionary<Vector3, int>();
                foreach (int i in faces) if (!first.TryAdd(points[i], i)) root[Root(i)] = Root(first[points[i]]);
            }
            var pieces = faces.Distinct().GroupBy(Root).Select(g =>
            {
                var box = new Bounds(points[g.First()], Vector3.zero);
                foreach (int i in g) box.Encapsulate(points[i]);
                return (key: g.Key, all: g.ToArray(), box);
            }).ToArray();
            pieces = part == twigs ? pieces.Where((_, n) => n % 2 == 0).ToArray() : pieces.OrderByDescending(p => p.box.size.magnitude).Take((pieces.Length + 39) / 40).ToArray();
            if (part == twigs) foreach (var p in pieces) foreach (int i in p.all) points[i] = p.box.center + (points[i] - p.box.center) * 1.55f;
            var kept = pieces.Select(p => p.key).ToHashSet();
            mesh.SetTriangles(faces.Where((_, at) => kept.Contains(Root(faces[at / 3 * 3]))).ToArray(), part);
        }
        mesh.vertices = points;
        mesh.Optimize();
        mesh.RecalculateBounds();
        Debug.Log($"SHADOW {name}: {full.triangles.Length / 3} to {mesh.triangles.Length / 3} triangles");
        AssetDatabase.CreateAsset(mesh, World + name + "_shadow.asset");
        return mesh;
    }

    /// The same card cut close to the tree in its picture: the empty corners cost as much to draw as needles do.
    static Mesh Snug(string name, Mesh card)
    {
        var picture = new Texture2D(2, 2);
        picture.LoadImage(System.IO.File.ReadAllBytes(Art + name + "_card.png"));
        var pixels = picture.GetPixels32();
        int w = picture.width, h = picture.height;
        // For each side the slanted line with the least area that keeps every needle inside, and a little more for the small mips.
        float low = 1, high = 0;
        var left = new List<Vector2>();
        var right = new List<Vector2>();
        for (int j = 0; j < h; j++)
        {
            int from = System.Array.FindIndex(pixels, j * w, w, p => p.a > 25), to = System.Array.FindLastIndex(pixels, j * w + w - 1, w, p => p.a > 25);
            if (from < 0) continue;
            float v = (j + 0.5f) / h;
            low = Mathf.Min(low, v); high = Mathf.Max(high, v);
            left.Add(new Vector2(0.5f - (from - j * w) / (float)w, v));
            right.Add(new Vector2((to + 1 - j * w) / (float)w - 0.5f, v));
        }
        Object.DestroyImmediate(picture);
        low = Mathf.Max(0, low - 0.02f); high = Mathf.Min(1, high + 0.02f);
        (float bottom, float top) Line(List<Vector2> side)
        {
            (float, float) best = (0.5f, 0.5f);
            for (float m = -1; m < 2; m += 0.01f)
            {
                float b = side.Max(p => p.x + m * p.y) + 0.02f, bottom = Mathf.Min(0.5f, b - m * low), top = b - m * high;
                if (top >= 0 && bottom + top < best.Item1 + best.Item2 && b - m * low <= 0.5f) best = (bottom, top);
            }
            return best;
        }
        var l = Line(left);
        var r = Line(right);
        var mesh = Object.Instantiate(card);
        mesh.name = name + "_card";
        Vector3[] points = mesh.vertices, normals = mesh.normals;
        var uvs = mesh.uv;
        var faces = mesh.triangles;
        // Every card is two triangles of its own four corners.
        for (int f = 0; f < faces.Length; f += 6)
        {
            var four = faces.Skip(f).Take(6).Distinct().ToArray();
            int Corner(int u, int v) => System.Array.Find(four, i => uvs[i].x > 0.5f == (u == 1) && uvs[i].y > 0.5f == (v == 1));
            int a = Corner(0, 0), b = Corner(1, 0), c = Corner(0, 1), d = Corner(1, 1);
            Debug.Assert(four.Length == 4 && new[] { a, b, c, d }.Distinct().Count() == 4, name + " card is not made of quads");
            Vector3 pa = points[a], across = points[b] - pa, up = points[c] - pa, na = normals[a], nx = normals[b] - na, ny = normals[c] - na;
            foreach (var (i, u, v) in new[] { (a, 0.5f - l.bottom, low), (b, 0.5f + r.bottom, low), (c, 0.5f - l.top, high), (d, 0.5f + r.top, high) })
                (points[i], normals[i], uvs[i]) = (pa + across * u + up * v, (na + nx * u + ny * v).normalized, new Vector2(u, v));
        }
        (mesh.vertices, mesh.normals, mesh.uv) = (points, normals, uvs);
        mesh.RecalculateBounds();
        Debug.Log($"CARD {name}: {(l.bottom + l.top + r.bottom + r.top) / 2 * (high - low):0.00} of the picture");
        AssetDatabase.CreateAsset(mesh, World + name + "_card.asset");
        return mesh;
    }

    /// The model melts into the card over the last 15 % of its distance (about 10 m): both are drawn there, so no wider. The GPU resident drawer knows no fading over time.
    public const float CardFade = 0.12f;

    static GameObject Tree(string name, Material bark, Material twig, Material card)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(Art + name + ".fbx");
        if (!importer.isReadable) { importer.isReadable = true; importer.SaveAndReimport(); }
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Art + name + ".fbx"));
        var lods = new LOD[4];
        float[] until = { 1.1f, 0.42f, 0.17f, 0.002f };
        foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                mats[i] = mats[i].name.Contains("card") ? card : mats[i].name.Contains("twig") ? twig : bark;
            r.sharedMaterials = mats;
            int level = r.name[^1] - '0';
            lods[level] = new LOD(until[level], new Renderer[] { r });
        }
        var flat = lods[3].renderers[0].GetComponent<MeshFilter>();
        flat.sharedMesh = Snug(name, flat.sharedMesh);
        // One light mesh casts the shadow at all three near levels: every tree is drawn again in each of the four shadow maps.
        var caster = new GameObject("shadow", typeof(MeshFilter), typeof(MeshRenderer));
        caster.transform.SetParent(lods[2].renderers[0].transform, false);
        caster.transform.SetParent(model.transform, true);
        var shade = caster.GetComponent<MeshRenderer>();
        shade.sharedMaterials = lods[2].renderers[0].sharedMaterials;
        shade.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        caster.GetComponent<MeshFilter>().sharedMesh = Shade(name, lods[2].renderers[0].GetComponent<MeshFilter>().sharedMesh, System.Array.IndexOf(shade.sharedMaterials, twig));
        for (int i = 0; i < 3; i++)
        {
            lods[i].renderers[0].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lods[i].renderers = new[] { lods[i].renderers[0], shade };
        }
        lods[2].fadeTransitionWidth = CardFade;
        if (!model.TryGetComponent<LODGroup>(out var group)) group = model.AddComponent<LODGroup>();
        group.SetLODs(lods);
        group.fadeMode = LODFadeMode.CrossFade;
        group.RecalculateBounds();
        PrefabUtility.SaveAsPrefabAsset(model, World + name + "_look.prefab");
        var trunk = model.AddComponent<CapsuleCollider>();
        trunk.radius = 0.22f;
        trunk.height = 12;
        trunk.center = Vector3.up * 6;
        var prefab = PrefabUtility.SaveAsPrefabAsset(model, World + name + ".prefab");
        Object.DestroyImmediate(model);
        return prefab;
    }
}
