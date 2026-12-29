using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

/// Puts the practice cliff into the hillside behind the camp and gives the player hands to climb it.
/// Call after Forest.Plant: it clears the trees where the cliff stands.
public static class ClimbBuilder
{
    const string Art = "Assets/Art/Climb/";
    const float Top = 10.6f;

    public static void Add(GameObject player, Terrain ground)
    {
        var (foot, uphill) = Site(player.transform.position, ground);
        var cliff = Cliff(ground, foot, uphill);
        Dig(ground, foot, uphill, cliff);
        Boulders(ground, foot, uphill, cliff);
        ChalkBuilder.Add(cliff);

        player.AddComponent<Falls>();
        var climber = player.AddComponent<Climber>();
        climber.rope = Rope();
        climber.piton = Gear("piton");
        climber.carabiner = Gear("carabiner");
        Dress(player.AddComponent<StandInLegs>());
        Debug.Log($"CLIFF at {foot}, uphill {uphill}, {Vector3.Distance(foot, player.transform.position):0} m from the camp");
    }

    /// Its woven sheath, Tools/make_rope.py.
    internal static Material Rope()
    {
        var m = Pictured("rope");
        m.shader = Shader.Find("WildCamping/Wet");
        m.SetFloat("_AORemapMin", 0);
        m.SetFloat("_Thickness", 0); // takes less of the raised sky by night (Wet.hlsl)
        HDMaterial.ValidateMaterial(m);
        return m;
    }

    /// For a look at it (RockScan.Look): cliff, ground and blocks anew in the open world, on a copy of the ground.
    internal static void Again(Terrain ground)
    {
        var old = GameObject.Find("Practice cliff").transform;
        Vector3 foot = old.position + Vector3.up * 0.25f, uphill = -old.forward;
        Object.DestroyImmediate(old.gameObject);
        ground.GetComponent<TerrainCollider>().terrainData = ground.terrainData = Object.Instantiate(ground.terrainData);
        var cliff = Cliff(ground, foot, uphill);
        Dig(ground, foot, uphill, cliff);
        Boulders(ground, foot, uphill, cliff);
        ChalkBuilder.Add(cliff);
    }

    /// A slope rising away from the camp, off to the side away from the lake.
    /// Where one stands to look up at it, whether it is there already or not.
    internal static Vector3 Before(Terrain ground, Vector2 camp)
    {
        if (GameObject.Find("Practice cliff") is { } cliff) return cliff.transform.position + cliff.transform.forward * 3.5f;
        var (foot, uphill) = Site(new Vector3(camp.x, ground.SampleHeight(new Vector3(camp.x, 0, camp.y)) + ground.transform.position.y, camp.y), ground);
        return foot - uphill * 3.5f;
    }

    static (Vector3 foot, Vector3 uphill) Site(Vector3 camp, Terrain ground)
    {
        float Height(float x, float z) => ground.SampleHeight(new Vector3(x, 0, z)) + ground.transform.position.y;
        var best = camp;
        float top = float.MinValue;
        for (float x = camp.x + 50; x < camp.x + 260; x += 4)
            for (float z = camp.z - 220; z < camp.z + 220; z += 4)
            {
                float y = Height(x, z), up = Height(x + 12, z) - Height(x - 2, z), side = Mathf.Abs(Height(x, z + 10) - Height(x, z - 10)), away = Vector2.Distance(new Vector2(x, z), new Vector2(camp.x, camp.z));
                if (y < camp.y + 2 || Land.Small && (new Vector2(x, z) - Brook.Foot).magnitude < 85) continue; // not beside the fall
                float score = -Mathf.Abs(up - 6.5f) - side * 0.7f - away * 0.025f - Mathf.Abs(Height(x - 8, z) - y + 2) * 0.4f;
                if (score > top) { top = score; best = new Vector3(x, y, z); }
            }
        return (best, Vector3.right);
    }

    static GameObject Cliff(Terrain ground, Vector3 foot, Vector3 uphill)
    {
        var cliff = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Art + "cliff.fbx"));
        cliff.name = "Practice cliff";
        // The model looks along its own +z.
        cliff.transform.SetPositionAndRotation(foot + Vector3.down * 0.25f, Quaternion.LookRotation(-uphill));
        var lods = new LOD[3];
        float[] until = { 0.45f, 0.14f, 0.004f };
        foreach (var r in cliff.GetComponentsInChildren<MeshRenderer>())
        {
            r.sharedMaterials = Array.ConvertAll(r.sharedMaterials, m => Rock(m.name.Split('.')[0], ground));
            int level = r.name[^1] - '0';
            lods[level] = new LOD(until[level], new Renderer[] { r });
            // Hands touch the same triangles that are seen up close.
            if (level == 0) r.gameObject.AddComponent<MeshCollider>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
        }
        if (!cliff.TryGetComponent<LODGroup>(out var group)) group = cliff.AddComponent<LODGroup>();
        group.SetLODs(lods);
        group.fadeMode = LODFadeMode.CrossFade;
        group.RecalculateBounds();
        return cliff;
    }

    /// How high the rock stands within `reach` of there.
    static float RockTop(GameObject cliff, Vector3 at, float reach)
    {
        var rock = cliff.GetComponentInChildren<MeshCollider>();
        float top = float.MinValue;
        for (float x = -reach; x <= reach; x += 0.5f)
            for (float z = -reach; z <= reach; z += 0.5f)
                if (rock.Raycast(new Ray(new Vector3(at.x + x, cliff.transform.position.y + 20, at.z + z), Vector3.down), out var hit, 40)) top = Mathf.Max(top, hit.point.y);
        return top;
    }

    /// Level ground at the foot, the slope hidden behind the rock, and a terrace on top that runs out into the hillside.
    static void Dig(Terrain ground, Vector3 foot, Vector3 uphill, GameObject cliff)
    {
        Physics.SyncTransforms();
        var data = ground.terrainData;
        var origin = ground.transform.position;
        var right = Vector3.Cross(Vector3.up, uphill);
        int n = data.heightmapResolution;
        float cell = data.size.x / (n - 1);
        int span = Mathf.RoundToInt(52 / cell);
        int cx = Mathf.RoundToInt((foot.x - origin.x) / cell), cz = Mathf.RoundToInt((foot.z - origin.z) / cell);
        var h = data.GetHeights(cx - span, cz - span, span * 2 + 1, span * 2 + 1);
        for (int j = 0; j <= span * 2; j++)
            for (int i = 0; i <= span * 2; i++)
            {
                var p = new Vector3((cx - span + i) * cell + origin.x, 0, (cz - span + j) * cell + origin.z) - foot;
                float into = Vector3.Dot(p, uphill), side = Mathf.Abs(Vector3.Dot(p, right)), old = h[j, i] * data.size.y + origin.y;
                float ledge = Mathf.InverseLerp(2, 4, into) * 4.1f + Mathf.InverseLerp(4.2f, 7.2f, into) * (Top - 4.1f - 0.35f) + Mathf.InverseLerp(7.2f, 10, into) * 0.3f;
                // Lower and further back behind the two flanks, which are not as high as the middle.
                if (side > 3.5f) { float back = into - 2.5f * Mathf.InverseLerp(3.5f, 6, side); ledge = Mathf.InverseLerp(2, 4, back) * 4.1f + Mathf.InverseLerp(4.2f, 7.2f, back) * (Top - 4.45f - 1.7f * Mathf.InverseLerp(3.5f, 6, side)); }
                float shape = foot.y + (into < 2 ? Mathf.Max(0, -into - 5) * -0.12f : ledge);
                // Behind the rim earth lies on the rock: the scan laid flat there was a bare dune with thin edges.
                // In its hollows it comes a metre further forward, but never to the lip that is climbed.
                float deep = into > 5 && into < 9 && side < 11 ? into + Mathf.InverseLerp(5, 6, into) * Mathf.Clamp01(RockTop(cliff, p + foot, 2) - RockTop(cliff, p + foot, 0)) : into;
                float earth = Mathf.InverseLerp(4.6f, 6, deep) * Mathf.InverseLerp(11, 8, side);
                if (earth > 0 && into < 14) shape = Mathf.Lerp(shape, Mathf.Max(shape, RockTop(cliff, p + foot, 1) + Mathf.Lerp(-0.5f, 0.25f, Mathf.InverseLerp(6, 9, deep))), earth);
                // On the flanks it lies in heaps and hollows: a smooth slope met the rock in a line as if cut with a knife.
                shape += 0.9f * (Mathf.PerlinNoise(p.x / 1.7f + 60, p.z / 1.7f + 60) - 0.5f) * Mathf.InverseLerp(2.6f, 4, side) * Mathf.InverseLerp(12, 9, side) * Mathf.InverseLerp(2, 4, into) * Mathf.InverseLerp(12, 9, into);
                // Behind the climb's own top it creeps over the scan's cut edge in tongues, low enough to walk on.
                shape += 0.6f * (Mathf.PerlinNoise(p.x / 1.3f + 80, p.z / 1.3f + 80) - 0.3f) * Mathf.InverseLerp(4, 2.6f, side) * Mathf.InverseLerp(5, 6.2f, into) * Mathf.InverseLerp(11, 8, into);
                // Between two points of the ground a slope runs straight, and where the rock falls away under it a thin brown sheet stuck out over the lip.
                // No more than a foot and a half, or the hollows under the scan's edges gape.
                if (into > 4 && into < 8 && side < 11)
                {
                    float least = shape - 0.45f;
                    foreach (float ahead in new[] { 0.35f, 0.7f, 1 })
                        if (RockTop(cliff, p + foot - uphill * (ahead * cell), 0) is var lip && lip > foot.y) shape = Mathf.Max(least, Mathf.Min(shape, lip + 0.2f));
                }
                float keep = Mathf.Max(Mathf.SmoothStep(0, 1, (side - 11) / 12), into < 0 ? Mathf.SmoothStep(0, 1, (-into - 4) / 9) : Mathf.SmoothStep(0, 1, (into - 14) / 22));
                h[j, i] = (Mathf.Lerp(shape, old, keep) - origin.y) / data.size.y;
            }
        data.SetHeights(cx - span, cz - span, h);

        // Bare rock where it is now steep, earth and pebbles at the foot.
        int res = data.alphamapResolution, wide = 52;
        int ax = Mathf.RoundToInt((foot.x - origin.x) / data.size.x * res), az = Mathf.RoundToInt((foot.z - origin.z) / data.size.z * res);
        var paint = data.GetAlphamaps(ax - wide / 2, az - wide / 2, wide, wide);
        for (int j = 0; j < wide; j++)
            for (int i = 0; i < wide; i++)
            {
                float u = (ax - wide / 2 + i + 0.5f) / res, v = (az - wide / 2 + j + 0.5f) / res;
                var p = new Vector3(u * data.size.x, 0, v * data.size.z) + origin - foot;
                float into = Vector3.Dot(p, uphill), side = Mathf.Abs(Vector3.Dot(p, right));
                // On top earth and moss reach the rock's rim: the step below it, which the rim hides, made a cell of bare stone there.
                float topped = Mathf.InverseLerp(4.5f, 5.5f, into) * Mathf.InverseLerp(5, 3, side), steep = Mathf.InverseLerp(34, 44, data.GetSteepness(u, v)) * (1 - topped);
                float trodden = Mathf.Clamp01(1 - new Vector2(side / 13, (into + 0.5f) / 4.5f).magnitude) * 1.5f, left = 1;
                float rock = steep, earth = Mathf.Clamp01(trodden) * (1 - rock);
                float crown = Mathf.InverseLerp(4.5f, 5.5f, into) * Mathf.InverseLerp(18, 13, into) * Mathf.InverseLerp(13, 9, side) * (1 - rock), turf = Mathf.InverseLerp(0.2f, 0.75f, Mathf.PerlinNoise(p.x / 6.3f + 40, p.z / 6.3f + 40)); // wide and below 0.7 (GroundCover), so that it thins out: a closed meadow ended there in a straight line
                left -= rock + earth + crown;
                for (int k = 0; k < paint.GetLength(2); k++) paint[j, i, k] *= left;
                paint[j, i, 2] += rock * 0.5f;
                paint[j, i, 5] += rock * 0.5f;
                paint[j, i, 0] += crown * 0.69f * turf;
                paint[j, i, 1] += earth * 0.65f + crown * (0.85f - 0.69f * turf);
                paint[j, i, 3] += earth * 0.35f + crown * 0.15f;
            }
        data.SetAlphamaps(ax - wide / 2, az - wide / 2, paint);

        var stay = data.treeInstances.Where(t =>
        {
            var p = Vector3.Scale(t.position, data.size) + origin - foot;
            float into = Vector3.Dot(p, uphill), side = Mathf.Abs(Vector3.Dot(p, right));
            return side > 14 || into < -12 || into > 13;
        }).ToArray();
        data.SetTreeInstances(stay, true);
    }

    /// Fallen blocks hide the seams at both ends, at the foot and along the rim, clear of the climb itself.
    static void Boulders(Terrain ground, Vector3 foot, Vector3 uphill, GameObject cliff)
    {
        var right = Vector3.Cross(Vector3.up, uphill);
        var rng = new System.Random(5);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
        var bits = new System.Random(7);
        var data = ground.terrainData;
        var trees = new System.Collections.Generic.List<TreeInstance>(data.treeInstances);
        foreach (var (side, into, size) in new[] { (-9f, 0.2f, 1.5f), (-6.6f, -1.2f, 0.8f), (-12f, 2.5f, 2.2f), (-4.1f, 0.5f, 1.2f), (5.2f, -0.6f, 0.9f), (8.4f, 0.4f, 1.6f), (11.6f, 2.6f, 2.3f), (4.1f, 0.7f, 1.1f), (-4.5f, 5.2f, 1.6f), (4.1f, 5, 1.6f), (-7.6f, 6.2f, 1.2f), (7.2f, 6.4f, 1.1f) })
        {
            var look = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/World/rock_{rng.Next(13)}_look.prefab");
            var stone = (GameObject)PrefabUtility.InstantiatePrefab(look, cliff.transform);
            var at = foot + right * side + uphill * into;
            at.y = ground.SampleHeight(at) + ground.transform.position.y - 0.22f * size; // a third of it in the ground
            if (into > 4) at.y = Mathf.Max(at.y, RockTop(cliff, at, 0) - 0.4f * size); // on the rim, over its thin edges
            stone.transform.SetPositionAndRotation(at, Quaternion.Euler(R(-8, 8), R(0, 360), R(-8, 8)));
            stone.transform.localScale = Vector3.one * size;
            if (into > 4) foreach (var r in stone.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = Rock("block_" + r.sharedMaterial.name, ground, r.sharedMaterial); // lit as the rock they lie on: as loose boulders they shone white from it at dusk
            // What broke off it lies round its foot, or it stood in the meadow with a clean cut edge.
            for (int i = 0; i < 12; i++)
            {
                float way = 360 * (float)bits.NextDouble(), small = size * (0.05f + 0.17f * Mathf.Pow((float)bits.NextDouble(), 3));
                var chip = at + Quaternion.Euler(0, way, 0) * Vector3.forward * size * (0.75f + 0.5f * (float)bits.NextDouble());
                var p = chip - ground.transform.position;
                trees.Add(new TreeInstance { position = new Vector3(p.x / data.size.x, 0, p.z / data.size.z), prototypeIndex = 5 + i % 13, rotation = way, widthScale = small, heightScale = small, color = Color.white, lightmapColor = Color.white });
            }
        }
        // Half sunk along the line where the earth of the shoulders meets the rock.
        var own = new System.Random(11);
        float O(float a, float b) => Mathf.Lerp(a, b, (float)own.NextDouble());
        for (int i = 0; i < 34; i++)
        {
            // The last ones lie behind the climb's own top, no higher than a hand: one steps over them.
            bool middle = i >= 22;
            var at = foot + right * (middle ? Mathf.Lerp(-3.1f, 3.1f, (i - 22 + O(0, 1)) / 12) : (i % 2 * 2 - 1) * Mathf.Lerp(3.1f, 9.5f, (i / 2 + O(0, 1)) / 11));
            float into = middle ? 4.5f : 2.5f, small = O(0, 1), size = middle ? 0.09f + 0.12f * small : 0.35f + 0.6f * small * small;
            float Earth(Vector3 p) => ground.SampleHeight(p) + ground.transform.position.y;
            while (into < 10 && Earth(at + uphill * into) < RockTop(cliff, at + uphill * into, 0)) into += 0.2f;
            if (into is < 2.6f or >= 10 || middle && into < 4.6f) continue;
            at += uphill * (into + O(-0.1f, 0.3f));
            var look = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/World/rock_{own.Next(13)}_look.prefab");
            var stone = (GameObject)PrefabUtility.InstantiatePrefab(look, cliff.transform);
            at.y = Earth(at) - (middle ? 0.2f : 0.3f) * size;
            stone.transform.SetPositionAndRotation(at, Quaternion.Euler(O(-14, 14), O(0, 360), O(-14, 14)));
            stone.transform.localScale = Vector3.one * size;
            foreach (var r in stone.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = Rock("block_" + r.sharedMaterial.name, ground, r.sharedMaterial);
        }
        for (int i = 0; i < 50; i++) // what weathers out of the earth on top, most of it along the rock
        {
            var p = foot + right * Mathf.Lerp(-8, 8, (float)bits.NextDouble()) + uphill * (i < 30 ? Mathf.Lerp(6.8f, 15, (float)bits.NextDouble()) : Mathf.Lerp(5.6f, 7.4f, (float)bits.NextDouble())) - ground.transform.position;
            float small = 0.05f + 0.25f * Mathf.Pow((float)bits.NextDouble(), 3);
            trees.Add(new TreeInstance { position = new Vector3(p.x / data.size.x, 0, p.z / data.size.z), prototypeIndex = 5 + i % 13, rotation = 360 * (float)bits.NextDouble(), widthScale = small, heightScale = small, color = Color.white, lightmapColor = Color.white });
        }
        data.SetTreeInstances(trees.ToArray(), true);
    }

    static Material Rock(string name, Terrain ground, Material scan = null)
    {
        var m = Plain(name, Color.white, 0.22f);
        // The mountain's own stone, as WallBuilder.Rock: with the scans' brown it stood in the wood like brick.
        m.shader = Shader.Find("WildCamping/Rock");
        foreach (var map in new[] { "_GroundNoise", "_GroundShape", "_GroundCrag" }) m.SetTexture(map, ground.materialTemplate.GetTexture(map));
        foreach (var layer in new[] { "Rock", "Cliff" })
            foreach (var map in new[] { "D", "N", "M" }) m.SetTexture($"_{layer}{map}", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Ground/{layer.ToLower()}_{map.ToLower()}.jpg"));
        foreach (var map in new[] { "D", "N", "M" }) m.SetTexture("_Hold" + map, AssetDatabase.LoadAssetAtPath<Texture2D>($"{Art}hold_{map.ToLower()}.jpg")); // within reach
        m.SetTexture("_BaseColorMap", scan ? scan.GetTexture("_BaseColorMap") : Picture(name + "_d.jpg", false));
        m.SetTexture("_NormalMap", scan ? scan.GetTexture("_NormalMap") : Picture(name + "_n.jpg", true));
        m.SetFloat("_DoubleSidedEnable", 1); // the scans are open shells
        HDMaterial.ValidateMaterial(m);
        return m;
    }

    static Texture2D Picture(string name, bool normal)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(Art + name);
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.maxTextureSize = 4096;
        importer.anisoLevel = 8;
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(Art + name);
    }

    static Material Plain(string name, Color colour, float smoothness, float metal = 0)
    {
        string path = Art + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("HDRP/Lit")), path);
        m.SetColor("_BaseColor", colour);
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Metallic", metal);
        HDMaterial.ValidateMaterial(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// The legs from Tools/make_trousers.py.
    internal static void Dress(StandInLegs body)
    {
        static GameObject Leg(string name)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(Art + name + ".fbx");
            (importer.materialImportMode, importer.importAnimation, importer.animationType, importer.avatarSetup) = (ModelImporterMaterialImportMode.None, false, ModelImporterAnimationType.Generic, ModelImporterAvatarSetup.NoAvatar);
            (importer.importBlendShapes, importer.importBlendShapeNormals, importer.normalSmoothingAngle) = (true, ModelImporterNormals.Calculate, 180);
            if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<GameObject>(Art + name + ".fbx");
        }
        (body.left, body.right, body.trunk, body.shoulders, body.boot) = (Leg("leg_L"), Leg("leg_R"), Leg("trunk"), Leg("shoulders"), Leg("shoe"));
        // The arms' own cloth, flatter: on the wide front low sun turned its creases into a leopard's spots.
        body.jacket = Plain("jacket", Color.white, 1);
        body.jacket.CopyPropertiesFromMaterial(AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Hands/sleeve.mat"));
        body.jacket.SetFloat("_NormalScale", 0.2f);
        body.coat = Pictured("shoulders");
        body.coat.SetColor("_BaseColor", body.jacket.GetColor("_BaseColor"));
        body.belt = Plain("belt", new Color(0.03f, 0.03f, 0.035f), 0.35f);
        body.shoe = Pictured("shoe");
        body.trousers = Pictured("trousers");
        // As the sleeve's cloth (BodyBuilder.ArmPrefab): however rough, HDRP mirrors the sky along the edges, and a thin white line ran round the dark body before the rock.
        foreach (var m in new[] { body.coat, body.belt, body.shoe, body.trousers })
        {
            m.SetFloat("_MaterialID", 4);
            m.SetColor("_SpecularColor", Color.black);
            HDMaterial.ValidateMaterial(m);
        }
    }

    static Texture2D Picture(string file, TextureImporterType type, bool colour = false)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(Art + file);
        (importer.textureType, importer.sRGBTexture, importer.anisoLevel) = (type, colour, 8);
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(Art + file);
    }

    static Material Pictured(string name)
    {
        var m = Plain(name, Color.white, 1);
        m.SetTexture("_BaseColorMap", Picture(name + "_d.jpg", TextureImporterType.Default, true));
        m.SetTexture("_NormalMap", Picture(name + "_n.jpg", TextureImporterType.NormalMap));
        if (File.Exists(Art + name + "_m.png")) m.SetTexture("_MaskMap", Picture(name + "_m.png", TextureImporterType.Default));
        m.SetFloat("_AORemapMin", 0.5f);
        HDMaterial.ValidateMaterial(m);
        return m;
    }

    /// Forged iron or a carabiner's alloy (Tools/make_irons.py), laid on from three sides, 6 cm a tile.
    static Material Irons(string name, Color colour)
    {
        var m = Plain(name, colour, 1, 1);
        if (File.Exists(Art + name + "_d.jpg")) m.SetTexture("_BaseColorMap", Picture(name + "_d.jpg", TextureImporterType.Default, true));
        m.SetTexture("_MaskMap", Picture(name + "_m.png", TextureImporterType.Default));
        m.SetFloat("_UVBase", 5);
        m.SetFloat("_ObjectSpaceUVMapping", 1);
        m.SetFloat("_TexWorldScale", 1 / 0.06f);
        HDMaterial.ValidateMaterial(m);
        return m;
    }

    internal static GameObject Gear(string name)
    {
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Art + name + ".fbx"));
        foreach (var r in model.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = name == "piton" ? Irons("iron", Color.white) : Irons("alloy", new Color(0.42f, 0.41f, 0.4f));
        var prefab = PrefabUtility.SaveAsPrefabAsset(model, Art + name + ".prefab");
        Object.DestroyImmediate(model);
        return prefab;
    }

    // ---- check: Tools/unity.sh ClimbBuilder.Check "CLIMB CHECKED" ----

    /// Climbs the cliff by script in the saved world, without saving anything, and takes pictures into Logs/climb.
    public static void Check()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var player = GameObject.Find("Player");
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        // Add digs at the foot of the cliff and BodyBuilder saves: on the world's own ground each check would dig deeper.
        ground.GetComponent<TerrainCollider>().terrainData = ground.terrainData = Object.Instantiate(ground.terrainData);
        foreach (var old in new Object[] { player.GetComponent<Climber>(), player.GetComponent<Falls>(), player.GetComponent<StandInLegs>(), GameObject.Find("Practice cliff") }) if (old) Object.DestroyImmediate(old); // the saved world may have them
        Add(player, ground);
        BodyBuilder.Add(player, ground);
        Object.FindAnyObjectByType<Trees>().Spawn();
        Physics.SyncTransforms();
        new ClimbCheck(player, ground).Run();
        Debug.Log("CLIMB CHECKED");
    }
}
