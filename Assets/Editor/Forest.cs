using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

/// Imports the trees made by Tools/make_wood.py and plants them on the terrain.
public static class Forest
{
    const int Rocks = 13;
    const string Art = "Assets/Art/Trees/", CoverArt = "Assets/Art/Cover/", World = "Assets/World/";

    public static DiffusionProfileSettings Leaves => AssetDatabase.LoadAssetAtPath<DiffusionProfileSettings>(
        "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipelineResources/FoliageDiffusionProfile.asset");

    /// The light in needles: as Leaves, but without the four parts in a hundred that any leaf mirrors. Needles are darker than that shine, and a bough in the sun stood there as a grey rag.
    public static DiffusionProfileSettings Needles()
    {
        const string path = Art + "needles.asset";
        var profile = AssetDatabase.LoadAssetAtPath<DiffusionProfileSettings>(path);
        if (!profile)
        {
            AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(Leaves), path);
            profile = AssetDatabase.LoadAssetAtPath<DiffusionProfileSettings>(path);
            profile.indexOfRefraction = 1;
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssetIfDirty(profile);
        }
        return profile;
    }

    /// A profile works only when the scene's volume lists it.
    public static void ListNeedles()
    {
        var profile = Needles();
        foreach (var volume in Object.FindObjectsByType<UnityEngine.Rendering.Volume>())
            if (volume.sharedProfile && volume.sharedProfile.TryGet<DiffusionProfileList>(out var list) && System.Array.IndexOf(list.diffusionProfiles.value, profile) < 0)
            {
                var all = new System.Collections.Generic.List<DiffusionProfileSettings>(list.diffusionProfiles.value) { profile };
                list.diffusionProfiles.Override(all.ToArray());
                EditorUtility.SetDirty(list);
            }
    }

    /// 0..1, metres from the map's corner: a wood stands from 0.42 on.
    public static float Wood(float x, float z) => Mathf.PerlinNoise(x / 190 + 40, z / 190 + 40) * 0.7f + Mathf.PerlinNoise(x / 45 + 90, z / 45 + 90) * 0.3f;

    /// Deep in a wood stand tall firs, dead below; towards its edge, where light comes in, full ones with boughs to the ground, and young ones everywhere between. `dice`: 0..99.
    public static int Kind(float wood, int dice) => dice < 22 ? 2 : dice < 22 + 78 * Mathf.Clamp01((wood - 0.48f) / 0.08f) ? 1 : 0;

    /// The wood as the light shapes it, when the last firs are felled. One with open ground beside it keeps its boughs down to the grass on that side, further in stand tall ones with dead twigs below; of the young near the light half are still 1.6 to 4 m high; thin and thick trunks stand side by side. No tree is added or moved.
    public static void Shape(TerrainData data)
    {
        const float near = 14; // metres within which a neighbour takes the light
        const byte shaped = 1; // told by a colour nothing draws: the brook may be laid twice
        var trees = data.treeInstances;
        if (System.Array.Exists(trees, t => t.lightmapColor.a == shaped)) return;
        var at = System.Array.ConvertAll(trees, t => new Vector2(t.position.x * data.size.x, t.position.z * data.size.z));
        var cells = Enumerable.Range(0, trees.Length).Where(i => trees[i].prototypeIndex < 3).ToLookup(i => Vector2Int.FloorToInt(at[i] / near));
        // The way of the low boughs in the model itself.
        var low = AssetDatabase.LoadAssetAtPath<GameObject>(World + "fir_a_look.prefab").GetComponentsInChildren<MeshFilter>()[0].sharedMesh;
        var side = low.vertices.Where(v => v.y > 1.5f && v.y < 6).Aggregate(Vector3.zero, (sum, v) => sum + v);
        float front = Mathf.Atan2(side.x, side.z);
        var rng = new System.Random(7);
        float R() => (float)rng.NextDouble();
        var count = new int[5];
        foreach (var cell in cells)
            foreach (int i in cell)
            {
                var ways = new List<float>();
                for (int k = 0; k < 9; k++)
                    foreach (int j in cells[cell.Key + new Vector2Int(k % 3 - 1, k / 3 - 1)])
                        if (j != i && (at[j] - at[i]).sqrMagnitude < near * near) ways.Add(Mathf.Atan2(at[j].x - at[i].x, at[j].y - at[i].y));
                ways.Sort();
                float gap = ways.Count == 0 ? 2 * Mathf.PI : 0, open = R() * 2 * Mathf.PI;
                for (int k = 0; k < ways.Count; k++)
                {
                    float next = k + 1 < ways.Count ? ways[k + 1] : ways[0] + 2 * Mathf.PI;
                    if (next - ways[k] > gap) (gap, open) = (next - ways[k], (next + ways[k]) / 2);
                }
                var t = trees[i];
                if (t.prototypeIndex == 2)
                {
                    if (gap > 1.5f && R() < 0.5f) { t.heightScale = (1.6f + 2.4f * R()) / 9.5f; t.widthScale = t.heightScale * (1.1f + 0.4f * R()); count[3]++; }
                }
                else if (gap > 1.9f) { float old = 0.62f + 0.58f * R(); (t.prototypeIndex, t.rotation) = (0, open - front + R() - 0.5f); t.heightScale *= old; t.widthScale *= old * (0.8f + 0.48f * R()); } // as high as one another they stood like a fence
                else { t.prototypeIndex = 1; float thick = R(); t.widthScale *= 0.76f + 0.72f * thick * thick; }
                // In the open on nearly all sides a spruce keeps its boughs all round, hanging to the grass, and hides its trunk: the young model, grown up. Turned to one side, a lone one stood there with a bare trunk.
                // So does every other one at an edge: seen from the meadow the row was all bare trunks.
                if (t.prototypeIndex == 0 && (gap > 4 || R() < 0.5f)) (t.prototypeIndex, t.heightScale, t.widthScale) = (2, t.heightScale * 1.6f, t.widthScale * 1.55f);
                count[t.prototypeIndex]++;
                t.lightmapColor.a = ways.Count < 2 ? GroundCover.Lone : shaped;
                trees[i] = t;
            }
        data.SetTreeInstances(trees, false);
        Debug.Log($"FOREST SHAPED: {count[0]} at an edge, {count[1]} within, {count[2]} young, {count[3]} of them small; low boughs at {front * Mathf.Rad2Deg:0} degrees of the model");
    }

    /// Stumps of trees felled or broken long ago, one to five together within the wood, now and then a trunk left lying; brushwood gathers round them (GroundCover). Once the ways are trodden, which they keep clear of.
    public static void Stumps(TerrainData data, Vector2Int[] trodden)
    {
        const float stand = 38, near = 9;
        const byte felled = 3; // told by a colour nothing draws, as in Shape
        var trees = data.treeInstances.ToList();
        if (trodden.Length == 0 || trees.Exists(t => t.lightmapColor.a == felled)) return;
        Vector2 At(TreeInstance t) => new(t.position.x * data.size.x - Landscape.Size / 2, t.position.z * data.size.z - Landscape.Size / 2);
        var firs = trees.Where(t => t.prototypeIndex < 3).Select(At).ToLookup(p => Vector2Int.FloorToInt(p / near));
        var ways = trodden.ToHashSet();
        var dice = new System.Random(11);
        float R() => (float)dice.NextDouble();
        var log = new List<string>();
        for (float z = 60 - Landscape.Size / 2; z < Landscape.Size / 2 - 60; z += stand)
            for (float x = 60 - Landscape.Size / 2; x < Landscape.Size / 2 - 60; x += stand)
            {
                var middle = new Vector2(x + (R() - 0.5f) * stand, z + (R() - 0.5f) * stand);
                for (int n = 1 + dice.Next(5); n > 0; n--)
                {
                    var p = middle + new Vector2(R() - 0.5f, R() - 0.5f) * 20;
                    float u = p.x / Landscape.Size + 0.5f, v = p.y / Landscape.Size + 0.5f, big = 0.95f + 0.55f * R();
                    var one = new TreeInstance { position = new Vector3(u, 0, v), prototypeIndex = R() < 0.2f ? 3 : 4, rotation = R() * Mathf.PI * 2, heightScale = big * (0.8f + 0.5f * R()), widthScale = big, color = Color.white, lightmapColor = new Color32(255, 255, 255, felled) };
                    var cell = Vector2Int.FloorToInt(p / near);
                    var about = Enumerable.Range(0, 9).SelectMany(i => firs[cell + new Vector2Int(i % 3 - 1, i / 3 - 1)]).Select(f => (f - p).sqrMagnitude).Where(d => d < near * near).ToArray();
                    if (about.Length < 4 || about.Min() < 2.2f * 2.2f || data.GetSteepness(u, v) > 20 || data.GetInterpolatedHeight(u, v) + Landscape.Bottom < 3.5f || Brook.Near(p) && Brook.Bed(p, out _)) continue;
                    var foot = Vector2Int.FloorToInt(p * 2);
                    if (Enumerable.Range(0, 81).Any(i => ways.Contains(foot + new Vector2Int(i % 9 - 4, i / 9 - 4)))) continue;
                    trees.Add(one);
                    log.Add($"{one.prototypeIndex} {p.x:0.0} {p.y:0.0} {big:0.00} {data.GetSteepness(u, v):0}");
                }
            }
        System.IO.File.WriteAllLines("Logs/stumps.txt", log);
        Debug.Log($"FOREST {log.Count} stumps and fallen trunks");
        data.SetTreeInstances(trees.ToArray(), true);
        Bushes(data, ways);
    }

    const int Alders = 18; // as shrubs at the edge round the camp

    /// The wood's edge round the camp. Kept off by a circle its firs stood in a row, all grown up. Now it runs in and out by some twenty metres, stands in clumps, and before it come young ones and low broad ones.
    /// What must make room goes into the wood right behind and closes it: the slope beyond shone through between the trunks. For those and for the alders (Bushes) as many are felled out of sight, 110 to 190 m off: there are never more trees than before. Dice of its own: the rest of the wood stays as it was.
    static void Fray(List<TreeInstance> trees, TerrainData data, Vector3 camp)
    {
        const float reach = 100;
        var middle = new Vector2(camp.x, camp.z);
        var dice = new System.Random(5);
        float R() => (float)dice.NextDouble();
        Vector2 From(TreeInstance t) => (new Vector2(t.position.x, t.position.z) - Vector2.one / 2) * Landscape.Size - middle;
        int all = 0, back = 0, young = 0;
        for (int i = 0; i < trees.Count; i++)
        {
            var t = trees[i];
            var p = From(t);
            float away = p.magnitude;
            if (t.prototypeIndex > 2 || away > reach) continue;
            all++;
            float edge = 46 + 26 * Mathf.Clamp01(Mathf.PerlinNoise(p.x / 15 + 200, p.y / 15 + 200) * 1.8f - 0.4f);
            bool gap = away < edge + 14 && Mathf.PerlinNoise(p.x / 8 + 300, p.y / 8 + 300) < 0.34f;
            if (away > edge && !gap) p += new Vector2(R() - 0.5f, R() - 0.5f) * 5;
            else if (R() < 0.5f)
            {
                p *= (edge + 8 + 24 * R()) / away;
                t.heightScale *= 1.15f;
                back++;
            }
            else
            {
                if (p.y > -10) p *= Mathf.Lerp(Mathf.Min(1, 36 / away), 1, R()); // out into the meadow, but not before the brook
                float tall = (1 + 4.5f * R() * R()) / 9.5f; // the model stands 9.5 m high
                (t.prototypeIndex, t.heightScale, t.widthScale) = (2, tall, tall * (1.1f + 0.7f * R()));
                young++;
            }
            var at = (p + middle) / Landscape.Size + Vector2.one / 2;
            if (data.GetInterpolatedHeight(at.x, at.y) + Landscape.Bottom < 2.6f || data.GetSteepness(at.x, at.y) > 34) at = new Vector2(t.position.x, t.position.z);
            t.position = new Vector3(at.x, 0, at.y);
            trees[i] = t;
        }
        var hidden = Enumerable.Range(0, trees.Count).Where(i => trees[i].prototypeIndex < 2 && From(trees[i]).magnitude is > 110 and < 190).OrderBy(_ => dice.Next()).Take(35 + Alders).OrderByDescending(i => i).ToArray(); // 35: as many as were felled at the edge at first
        foreach (int i in hidden) trees.RemoveAt(i);
        Debug.Log($"FOREST FRAYED: of {all} firs within {reach} m of the camp {back} moved into the wood, {young} young; {hidden.Length} felled behind");
    }

    /// Low alders in clumps of two to four where the wood by the camp ends: beside its outer firs, on the side of the light, clear of the ways.
    static void Bushes(TerrainData data, HashSet<Vector2Int> ways)
    {
        var camp = new Vector2(1036, 52); // Land.Camp
        var firs = data.treeInstances.Where(t => t.prototypeIndex < 3 && t.heightScale > 0.5f).Select(t => new Vector2(t.position.x - 0.5f, t.position.z - 0.5f) * Landscape.Size).Where(p => (p - camp).magnitude < 120).ToArray();
        var kinds = "abc".Select(c => Tree("alder_" + c)).ToArray();
        var root = new GameObject("Alders at the wood's edge").transform;
        var dice = new System.Random(23);
        float R() => (float)dice.NextDouble();
        var stand = new List<Vector2>();
        for (int tries = 0; stand.Count < Alders && tries < 3000; tries++)
        {
            float turn = R() * 2 * Mathf.PI;
            var heart = camp + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * (38 + 36 * R());
            float next = firs.Min(f => (f - heart).magnitude);
            // Two metres nearer the camp it is open, two further the trees begin.
            if (next is < 2 or > 5 || heart.y < 20 || firs.Count(f => (f - heart).magnitude < 9) > 4 || stand.Exists(s => (s - heart).magnitude < 11)) continue;
            for (int n = 2 + dice.Next(3); n > 0 && stand.Count < Alders; n--)
            {
                var p = heart + new Vector2(R() - 0.5f, R() - 0.5f) * 4;
                float u = p.x / Landscape.Size + 0.5f, v = p.y / Landscape.Size + 0.5f, y = data.GetInterpolatedHeight(u, v) + Landscape.Bottom;
                var foot = Vector2Int.FloorToInt(p * 2);
                if (y < 2.6f || data.GetSteepness(u, v) > 25 || Enumerable.Range(0, 121).Any(i => ways.Contains(foot + new Vector2Int(i % 11 - 5, i / 11 - 5)))) continue;
                var bush = (GameObject)PrefabUtility.InstantiatePrefab(kinds[dice.Next(3)], root);
                bush.name = "Alder shrub";
                bush.transform.SetPositionAndRotation(new Vector3(p.x, y - 0.05f, p.y), Quaternion.Euler(0, R() * 360, 0));
                bush.transform.localScale = Vector3.one * (0.26f + 0.24f * R());
                Object.DestroyImmediate(bush.GetComponent<CapsuleCollider>()); // one pushes through
                stand.Add(p);
            }
        }
        Debug.Log($"FOREST {stand.Count} alder shrubs: " + string.Join(" ", stand.Select(p => $"({p.x:0},{p.y:0})")));
    }

    public static void Plant(Terrain ground, Vector3 camp)
    {
        var kinds = new List<TreePrototype>();
        foreach (var name in new[] { "fir_a", "fir_b", "fir_c" })
            kinds.Add(new TreePrototype { prefab = Tree(name) });

        kinds.Add(new TreePrototype { prefab = Rock("dead_tree_trunk", "dead_tree_trunk") });
        kinds.Add(new TreePrototype { prefab = Stone("stump_0", new[] { 0.15f, 0.04f, 0.012f }, Stump()) }); // Tools/make_stump.py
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
                float wood = Wood(px, pz);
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
                float free = Mathf.Lerp(1.3f, 1, (wood - 0.4f) / 0.08f); // a tree that stands alone grows broad
                Add(Kind(wood, rng.Next(100)), size * free * (0.9f + R() * 0.2f), size);

                void Add(int kind, float wide, float high) => trees.Add(new TreeInstance
                {
                    position = new Vector3(u, 0, v), prototypeIndex = kind, rotation = R() * Mathf.PI * 2,
                    heightScale = high, widthScale = wide, color = Color.white, lightmapColor = Color.white,
                });
            }
        Fray(trees, data, camp);
        data.SetTreeInstances(trees.ToArray(), true);
        ground.drawTreesAndFoliage = false;
        var forest = new GameObject("Forest").AddComponent<Trees>();
        forest.ground = ground;
        forest.looks = kinds.ConvertAll(k => AssetDatabase.LoadAssetAtPath<GameObject>(World + k.prefab.name + "_look.prefab")).ToArray();
        var firs = new[] { "fir_a", "fir_b", "fir_c" };
        forest.cards = System.Array.ConvertAll(firs, f => AssetDatabase.LoadAssetAtPath<Mesh>(World + f + "_card.asset"));
        forest.farSkins = System.Array.ConvertAll(firs, f => Card(f).far);
        ListNeedles();
        Debug.Log("TREES " + trees.Count);

        var cover = new GameObject("Ground cover").AddComponent<GroundCover>();
        cover.ground = ground;
        cover.plants = Plants();
    }

    /// What GroundCover grows before the flowers: short turf, taller grass with last year's stalks, thin grass for borders and woods, two ferns.
    public static GroundCover.Plant[] Plants()
    {
        var blades = new[] { Soft("turf") };
        blades[0].SetColor("_BaseColor", new Color(0.82f, 0.81f, 0.79f));
        FloorBuilder.NoBack(blades[0]);
        HDMaterial.SetDiffusionProfile(blades[0], Needles()); // the usual 4 % of mirrored light turned the meadow mint in the sun and teal after it
        var fern = new[] { Soft("fern_02") };
        fern[0].SetFloat("_Smoothness", 0); // any shine turned them mint in the sun
        fern[0].SetColor("_BaseColor", new Color(0.84f, 0.8f, 0.84f)); // the scan is a fern in full light; those of the wood shone on its dark floor
        fern[0].SetFloat("_Thickness", 0.715f); // IN_THE_WOOD, as FloorBuilder's plants
        return new[] { Plant("grass_0", blades), Plant("grass_1", blades), Plant("grass_2", blades), Plant("fern_0", fern), Plant("fern_1", fern) };
    }

    /// The far picture of a fir: with wind for the single trees, without for the merged cells.
    public static (Material near, Material far) Card(string fir)
    {
        var near = Surface(fir + "_card", fir + "_card.png", null, true);
        if (!fir.StartsWith("alder")) return (near, Surface(fir + "_far", fir + "_card.png", null, true));
        // Broad leaves let light through on the cards too: at the hour the game begins the sun stands behind the brook, and the line of light trees is what leads there.
        near.shader = Shader.Find("HDRP/Lit");
        near.SetFloat("_MaterialID", 5);
        Thin(near);
        HDMaterial.ValidateMaterial(near);
        near.shader = Shader.Find("WildCamping/Foliage");
        near.EnableKeyword("_CARD");
        return (near, null); // none stands beyond the reach of single trees
    }

    /// Alder leaves, near and on the card: thinner than a bough of needles, but only the sun shines through a crown. With all of the sky's light from behind they glowed after sunset (LeafLight.hlsl).
    static void Thin(Material m)
    {
        m.SetFloat("_Thickness", 0.4f);
        m.SetFloat("_ATDistance", 0.15f);
    }

    /// Bark and leaves of a tree, as its model names them.
    static Material Skin(string name)
    {
        bool leaf = name.EndsWith("_leaf");
        string picture = leaf ? name[..^5] : name;
        var m = Surface(name, picture + (leaf ? "_d.png" : "_d.jpg"), picture + "_n.jpg", leaf);
        // Scans of leaves come out lime in the sun; Tools/make_fir_cards.py gives the far cards the same tint.
        if (leaf) m.SetColor("_BaseColor", picture == "leafy" ? new Color(0.87f, 0.84f, 0.90f) : new Color(0.86f, 0.84f, 0.95f));
        else
        {
            m.SetFloat("_NormalScale", name == "alder_bark" ? 0.7f : 1.3f); // young alder bark is smooth
            m.SetColor("_BaseColor", name == "alder_bark" ? new Color(0.76f, 0.75f, 0.76f) : Color.white); // the scan is a pale bark: after sunset stems stood whitish
        }
        if (name == "alder_bark") m.SetFloat("_Thickness", 0.98f); // bark, but no spruce's (Wind.hlsl)
        if (name == "spruce_bark") m.SetTextureScale("_BaseColorMap", new Vector2(2, 2.4f)); // 60 cm a picture, for scales of 1.5 to 2 cm; it goes round the trunk in whole turns
        if (picture == "leafy") Thin(m);
        if (name == "spruce_leaf") HDMaterial.SetDiffusionProfile(m, Needles());
        if (leaf) m.SetFloat("_Smoothness", 0); // any shine is stronger than the dark green itself and turns the sunny side grey
        return m;
    }

    /// The bark of the trees bent by the wind (Tools/make_bent_tree.py): the firs' own, a little bleached by sun and wind.
    public static Material BentBark()
    {
        var m = Surface("bent_bark", "spruce_bark_d.jpg", "spruce_bark_n.jpg", false);
        m.SetFloat("_NormalScale", 1.3f);
        m.SetColor("_BaseColor", new Color(1.12f, 1.12f, 1.14f));
        m.SetFloat("_Thickness", 0.95f); // draws plates and furrows (Pine.hlsl)
        return m;
    }

    public static Material Soft(string name, string picture = null)
    {
        picture ??= CoverArt + name;
        var m = Surface(name, picture + "_d.png", picture + "_n.jpg", true, "");
        m.SetFloat("_ATDistance", 0.4f); // little of the sky shines through from below (LeafLight.hlsl): by the moon ferns glowed on the dark floor
        m.SetFloat("_Thickness", 0.7f); // how a pixel knows it from a bough (SkyShare.hlsl)
        m.EnableKeyword("_SOFT_PLANT");
        return m;
    }

    public static GroundCover.Plant Plant(string name, Material[] surfaces)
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

    /// A loose stone takes its grain from pictures the ground has loaded anyway.
    public static void Boulder(Material m)
    {
        m.shader = Shader.Find("WildCamping/Boulder");
        m.SetTexture("_GroundNoise", AssetDatabase.LoadAssetAtPath<Texture2D>(World + "Ground noise.asset"));
        const string grain = CoverArt + "boulder_grain.jpg";
        var importer = (TextureImporter)AssetImporter.GetAtPath(grain);
        (importer.sRGBTexture, importer.maxTextureSize, importer.anisoLevel, importer.textureCompression) = (false, 1024, 4, TextureImporterCompression.CompressedHQ);
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        m.SetTexture("_RockN", AssetDatabase.LoadAssetAtPath<Texture2D>(grain));
        foreach (var other in new[] { "_RockD", "_RockM", "_CliffD", "_CliffN", "_CliffM" }) m.SetTexture(other, null);
    }

    internal static GameObject Rock(string name, string skin)
    {
        var stone = Surface(skin, skin + "_d.jpg", skin + "_n.jpg", false, CoverArt, "HDRP/Lit");
        if (name.StartsWith("rock_")) Boulder(stone);
        return Stone(name, new[] { 0.35f, 0.1f, 0.012f }, stone);
    }

    /// Rotten wood, moss and needles in one picture, lit as the litter it stands in (Wind.hlsl).
    static Material Stump()
    {
        var m = Surface("stump_bark", "stump_d.jpg", "stump_n.jpg", false, CoverArt);
        m.SetFloat("_Thickness", 0.85f);
        return m;
    }

    static GameObject Stone(string name, float[] until, params Material[] skins)
    {
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CoverArt + name + ".fbx"));
        var lods = new LOD[3];
        foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
        {
            r.sharedMaterials = skins;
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
            m.SetFloat("_MaterialID", 5); // translucent: the low sun glows through, and only so does it get the light of Wind.hlsl. The far reeds had none of it and stood along the shore in mint by day and by night like a white wall
            m.SetFloat("_Thickness", 0.6f);
            HDMaterial.SetDiffusionProfile(m, Leaves);
        }
        if (name.EndsWith("_bark"))
        {
            // Dry bark is dull. HDRP mirrors the sky at grazing angles however rough a thing is, and after sunset the trunks stood white.
            m.SetFloat("_MaterialID", 4);
            m.SetColor("_SpecularColor", Color.black);
        }
        // HDRP only derives keywords for its own shaders, so set up as Lit and then swap.
        // The card pictures are toned by Tools/make_fir_cards.py to look like the near trees.
        if (name.EndsWith("_card") || name.EndsWith("_far"))
        {
            m.SetColor("_BaseColor", Color.white);
            // No shine: the flat card faces up and is seen edge-on, where any surface mirrors the sky and the sun and the green turns grey.
            m.SetFloat("_MaterialID", 4);
            m.SetColor("_SpecularColor", Color.black);
        }
        HDMaterial.ValidateMaterial(m);
        m.shader = Shader.Find(shader);
        if (name.EndsWith("_card")) m.SetFloat("_Thickness", 0.61f); // how a pixel knows a card (Wind.hlsl); the alders set their own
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
        if (cutout) importer.anisoLevel = 4; // sprays seen edge-on ran into streaks
        importer.mipMapsPreserveCoverage = false; // Sift.hlsl shows as much of a leaf as its alpha says: with coverage kept, far needles ran together into plates with holes
        importer.wrapMode = cutout || file.Contains("_card") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        if (cutout) (importer.mipmapFilter, importer.mipMapBias) = (TextureImporterMipFilter.KaiserFilter, file.EndsWith("_card.png") ? -0.5f : -0.9f); // the picture is drawn smaller than the screen and pieced together over frames: needles finer than its pixels still show
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(file);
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

    /// A tree from Tools/make_wood.py (fir_a, fir_b, fir_c, alder_a, alder_b, alder_c) as a prefab with a trunk to walk into. It stands with its foot at the ground, may be turned and scaled, and draws itself light with the distance.
    /// The same without the trunk's collider is saved as World/<name>_look.
    public static GameObject Tree(string name)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(Art + name + ".fbx");
        if (!importer.isReadable) { importer.isReadable = true; importer.SaveAndReimport(); }
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Art + name + ".fbx"));
        var lods = new LOD[4];
        float[] until = name.StartsWith("alder") ? new[] { 0.76f, 0.292f, 0.025f, 0.002f } : new[] { 1.185f, 0.4375f, 0.17f, 0.002f }; // alders are half as high and seen from nearer; there are few of them, and side by side against dark firs their crossed cards look folded down the middle, so the 1200 triangles of the third model reach to the camp
        MeshRenderer shade = null;
        foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
        {
            r.sharedMaterials = System.Array.ConvertAll(r.sharedMaterials, m => m.name.Contains("card") ? Card(name).near : Skin(m.name));
            if (r.name.EndsWith("_shadow")) { shade = r; continue; }
            int level = r.name[^1] - '0';
            lods[level] = new LOD(until[level], new Renderer[] { r });
        }
        var flat = lods[3].renderers[0].GetComponent<MeshFilter>();
        flat.sharedMesh = Snug(name, flat.sharedMesh);
        // One light mesh casts the shadow at all three near levels: every tree is drawn again in each of the four shadow maps.
        shade.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        for (int i = 0; i < 3; i++)
        {
            lods[i].renderers[0].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lods[i].renderers = new[] { lods[i].renderers[0], shade };
        }
        // Without a width the levels switch in one frame: at 16 m whole boughs jumped. Now each melts over the last eighth of its distance. Both are drawn there, which the two nearer changes above pay for.
        // The engine counts the first level's width from a height of 1, and a fir's ends above that: half the size with half the heights gives the same distances and leaves room.
        for (int i = 0; i < 4; i++) lods[i].screenRelativeTransitionHeight /= 2;
        for (int i = 0; i < 2; i++)
        {
            float here = lods[i].screenRelativeTransitionHeight, last = i > 0 ? lods[i - 1].screenRelativeTransitionHeight : 1;
            lods[i].fadeTransitionWidth = here * 0.136f / (last - here); // 0.136: 1 / (1 - 0.12) - 1
        }
        lods[2].fadeTransitionWidth = CardFade;
        if (!model.TryGetComponent<LODGroup>(out var group)) group = model.AddComponent<LODGroup>();
        group.SetLODs(lods);
        group.fadeMode = LODFadeMode.CrossFade;
        group.RecalculateBounds();
        group.size /= 2;
        PrefabUtility.SaveAsPrefabAsset(model, World + name + "_look.prefab");
        var trunk = model.AddComponent<CapsuleCollider>();
        trunk.radius = name.StartsWith("alder") ? 0.35f : 0.22f; // several stems from one root
        trunk.height = 12;
        trunk.center = Vector3.up * trunk.height / 2;
        var prefab = PrefabUtility.SaveAsPrefabAsset(model, World + name + ".prefab");
        Object.DestroyImmediate(model);
        return prefab;
    }
}
