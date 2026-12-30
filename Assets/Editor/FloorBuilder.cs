using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

/// The floor of the wood: needles painted under every fir, and what GroundCover lays on them, made by Tools/make_floor.py. MeadowBuilder calls it once the trees stand.
public static class FloorBuilder
{
    const int Grass = 0, Litter = 1;
    const string Moss = "Assets/Art/Ground/moss.png";

    public static void Add(Terrain ground, GroundCover cover)
    {
        Paint(ground.terrainData);
        var bed = (TextureImporter)AssetImporter.GetAtPath(Moss);
        (bed.sRGBTexture, bed.anisoLevel, bed.maxTextureSize, bed.textureCompression) = (false, 4, 1024, TextureImporterCompression.CompressedHQ); // four measures, no colour
        if (EditorUtility.IsDirty(bed)) bed.SaveAndReimport();
        ground.materialTemplate.SetTexture("_GroundMoss", AssetDatabase.LoadAssetAtPath<Texture2D>(Moss));
        EditorUtility.SetDirty(ground.materialTemplate);
        var floor = Forest.Soft("floor");
        floor.shader = Shader.Find("HDRP/Lit");
        floor.SetColor("_BaseColor", new Color(0.55f, 0.475f, 0.42f)); // as dark and red as the needles it lies on
        Lie(floor);
        // Cushions of moss (Tools/make_cushions.py), lit as the carpets round them.
        var cushion = Forest.Surface("cushion", "cushion_d.jpg", "cushion_n.jpg", false, "Assets/Art/Cover/");
        Lie(cushion);
        cushion.SetColor("_BaseColor", new Color(0.674f, 0.64f, 0.70f)); // as dark as the carpets
        cushion.SetFloat("_Thickness", 0.865f); // Wind.hlsl: dark and frayed at the rim
        var needles = Forest.Soft("seedling", "Assets/Art/Trees/spruce");
        needles.SetFloat("_Smoothness", 0); // the sky's shine turned them mint green
        needles.SetColor("_BaseColor", new Color(0.58f, 0.51f, 0.33f)); // young firs in the shade are no brighter than the boughs above, and no bluer: under cloud they were teal
        var shrub = Forest.Soft("shrub", "Assets/Art/Trees/spruce");
        shrub.SetFloat("_Smoothness", 0);
        shrub.SetColor("_BaseColor", new Color(0.58f, 0.43f, 0.42f));
        var sprigs = Forest.Soft("shrub_near", "Assets/Art/Camp/bilberry"); // within 10 m bilberry stands in single sprigs, further off in strips of thicket
        sprigs.SetFloat("_Smoothness", 0);
        sprigs.SetColor("_BaseColor", shrub.GetColor("_BaseColor"));
        foreach (var m in new[] { needles, shrub, sprigs }) NoBack(m);
        // The meadow's thin grass, a fifth of a stop darker than there: as bright, single tufts shone on the wood's floor by night; much darker, they stood black beside the meadow's at the wood's edge.
        var tufts = Forest.Soft("turf_wood", "Assets/Art/Cover/turf");
        tufts.SetColor("_BaseColor", new Color(0.7f, 0.69f, 0.65f));
        NoBack(tufts);
        foreach (var m in cover.plants.Take(3).SelectMany(p => p.surfaces).SelectMany(s => s.list).Distinct()) NoBack(m); // the meadow's too: every other tuft stood there black beside its neighbour
        foreach (var m in new[] { needles, shrub, sprigs, tufts }) HDMaterial.SetDiffusionProfile(m, Forest.Needles()); // without the usual 4 % of mirrored light, which turned them grey in the sun and young firs teal under cloud
        cover.plants = cover.plants.Take(GroundCover.Floor).Concat(new[] { "foot_0", "litter_0", "litter_1", "litter_2", "branch_0", "branch_1" }.Select(n => Forest.Plant(n, new[] { floor })))
            .Append(Forest.Plant("seedling_0", new[] { needles })).Append(Forest.Plant("shrub_0", new[] { sprigs, shrub }))
            .Concat(new[] { "fern_2", "fern_3", "fern_4" }.Select(n => Forest.Plant(n, cover.plants[3].surfaces[0].list))) // the picture of the two scanned ferns
            .Append(new GroundCover.Plant { lods = cover.plants[2].lods, surfaces = cover.plants[2].surfaces.ConvertAll(s => new GroundCover.Surfaces { lod = s.lod, list = new[] { tufts } }) })
            .Concat(new[] { "cushion_0", "cushion_1", "cushion_2" }.Select(n => Forest.Plant(n, new[] { cushion }))).ToArray();
        // Under firs plants get the light the sunlit needles throw back, as the floor does (IN_THE_WOOD in SkyShare.hlsl): without it they stood in the shade as black bushes.
        foreach (var m in new[] { needles, shrub, sprigs }) m.SetFloat("_Thickness", 0.715f);
        tufts.SetFloat("_Thickness", 0.718f); // and this one has dead blades at its foot (Wind.hlsl)
        EditorUtility.SetDirty(cover);
    }

    /// Lit from above on either side: the backs of upright cards were black.
    internal static void NoBack(Material m)
    {
        m.SetFloat("_DoubleSidedNormalMode", 2);
        m.SetVector("_DoubleSidedConstants", new Vector4(1, 1, 1, 0));
    }

    static void Lie(Material m)
    {
        m.shader = Shader.Find("HDRP/Lit");
        m.SetFloat("_MaterialID", 4); // it lies on the ground: no light comes through
        m.SetColor("_SpecularColor", new Color(0.19f, 0.19f, 0.19f)); // 0.03, about what the ground has: with none it lay there as dark green discs, with more its rims mirrored the sky
        m.SetFloat("_Thickness", 0.85f); // no wind moves it, and it is no bark (Wind.hlsl)
        m.SetFloat("_Smoothness", 0);
        HDMaterial.ValidateMaterial(m);
        m.shader = Shader.Find("WildCamping/Foliage");
        m.EnableKeyword("_SOFT_PLANT");
    }

    /// Lays the floor in the built scene, saves it, and counts what GroundCover then draws round a place in the wood. Take the pictures in a run of their own: far trees lose their crowns in a scene opened twice.
    public static void Lay()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var cover = Object.FindAnyObjectByType<GroundCover>();
        const System.Reflection.BindingFlags hidden = (System.Reflection.BindingFlags)36;
        if (cover.plants.Length <= GroundCover.Floor) // a world built without this floor
        {
            var reach = GroundCover.Boughs.ToArray();
            for (int i = 0; i < 3; i++) GroundCover.Boughs[i] = 0;
            Count("OLD");
            reach.CopyTo(GroundCover.Boughs, 0);
        }
        Add(cover.ground, cover);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        typeof(GroundCover).GetMethod("Start", hidden).Invoke(cover, null);
        Count("NEW");
        Debug.Log("FLOOR LAID");

        void Count(string name)
        {
            var from = new Vector2(1110, 130);
            var number = new int[cover.plants.Length, 3];
            var fills = new float[cover.plants.Length, 3]; // square metres of card, as the eye sees them, over the square of the way to it: covered or not, the card costs that
            for (int z = -8; z <= 8; z++)
                for (int x = -8; x <= 8; x++)
                {
                    var patch = typeof(GroundCover).GetMethod("Grow", hidden).Invoke(cover, new object[] { new Vector2Int((int)from.x / 8 + x, (int)from.y / 8 + z) });
                    if (patch == null) continue;
                    var at = (Matrix4x4[][])patch.GetType().GetField("at").GetValue(patch);
                    for (int k = 0; k < at.Length; k++)
                        foreach (var m in at[k])
                        {
                            float away = Vector2.Distance(from, new Vector2(m.m03, m.m23));
                            if (away >= GroundCover.Reach) continue;
                            int level = GroundCover.Level(k, away);
                            if (level == 3) continue;
                            number[k, level]++;
                            if (k != 2 && k != GroundCover.Floor + 7 && k != GroundCover.Floor + 11) continue;
                            var mesh = cover.plants[k].lods[level];
                            var corners = System.Array.ConvertAll(mesh.vertices, v => m.MultiplyVector(v));
                            var faces = mesh.triangles;
                            var eye = new Vector3(from.x - m.m03, 1.65f, from.y - m.m23).normalized;
                            for (int i = 0; i < faces.Length; i += 3) fills[k, level] += Mathf.Abs(Vector3.Dot(Vector3.Cross(corners[faces[i + 1]] - corners[faces[i]], corners[faces[i + 2]] - corners[faces[i]]), eye)) / 2 / (away * away + 2.7f);
                        }
                }
            Debug.Log($"FLOOR {name} CARDS, how much of the eye they fill, by level: " + string.Join(", ", new[] { 2, GroundCover.Floor + 7, GroundCover.Floor + 11 }.Where(k => k < cover.plants.Length).Select(k => $"{cover.plants[k].surfaces[0].list[0].name} {fills[k, 0]:0.0} {fills[k, 1]:0.0} {fills[k, 2]:0.0} = {fills[k, 0] + fills[k, 1] + fills[k, 2]:0.0}")));
            long all = 0;
            for (int k = 0; k < cover.plants.Length; k++)
            {
                var faces = cover.plants[k].lods.Select(m => (int)(m.triangles.Length / 3)).ToArray();
                long sum = Enumerable.Range(0, 3).Sum(l => (long)number[k, l] * faces[l]);
                all += sum;
                Debug.Log($"FLOOR {name} {cover.plants[k].lods[0].name}: {number[k, 0]} {number[k, 1]} {number[k, 2]} of {string.Join("/", faces)} = {sum}");
            }
            Debug.Log($"FLOOR {name} TRIANGLES {all}");
        }
    }

    /// Turf gives way to needles as far as the boughs of a fir reach, and between firs that stand close. Where none stands the soil is only poor, a third of needles, so that GroundCover lets single tufts grow there: brown patches lay in the open meadow. Paths, stones and rock keep their share.
    static void Paint(TerrainData data)
    {
        float[,] shade = Under(data, data.treeInstances, 0.6f), near = Under(data, data.treeInstances, 1.1f, true); // the boughs of a fir that stands alone end at half its reach
        Share(data, (j, i, litter, soil) => Mathf.Max(Mathf.Min(litter, Mathf.Lerp(0.32f, 1, near[j, i]) * soil), shade[j, i] * soil));
    }

    /// Turf again where firs were felled after Paint and no other reaches: else brown discs lie in the open meadow with no tree to them.
    public static void Regrow(TerrainData data, TreeInstance[] before)
    {
        float[,] was = Under(data, before), now = Under(data, data.treeInstances);
        Share(data, (j, i, litter, soil) => was[j, i] > now[j, i] ? Mathf.Min(litter, now[j, i] * soil) : litter);
        Close(data);
        var old = data.treeInstances;
        Forest.Shape(data); // after: where a crown is only made narrower the needles stay
        // But not round a fir alone in the meadow: it stood in the middle of a brown disc twice as wide as its boughs.
        float[,] all = Under(data, old), less = Under(data, old.Zip(data.treeInstances, (a, b) => b.lightmapColor.a == GroundCover.Lone ? b : a).ToArray());
        Share(data, (j, i, litter, soil) => all[j, i] > less[j, i] ? Mathf.Min(litter, less[j, i] * soil) : litter);
        Melt(data);
        Forest.Stumps(data, Object.FindAnyObjectByType<GroundCover>().trodden);
    }

    /// Meadow and needles met in one hard line. Now the needles reach out between and before the outer firs in tongues, three to eight metres, and the grass comes in as far, in both ways never a whole share: tufts, moss and bilberry stand there. Doing it twice changes nothing.
    static void Melt(TerrainData data)
    {
        int res = data.alphamapResolution;
        float cell = data.size.x / res;
        float[,] far = Under(data, data.treeInstances.Where(t => t.lightmapColor.a != GroundCover.Lone).ToArray(), 1.5f), full = Under(data, data.treeInstances, 0.8f), within = Under(data, data.treeInstances, 1.1f, true);
        Share(data, (j, i, litter, soil) =>
        {
            if (soil < 0.05f || far[j, i] <= 0) return litter;
            float tongue = Mathf.PerlinNoise(i * cell / 6.5f + 60, j * cell / 6.5f + 60) * 0.7f + Mathf.PerlinNoise(i * cell / 2.7f + 20, j * cell / 2.7f + 20) * 0.3f;
            float most = Mathf.Lerp(0.62f, 1, Mathf.Clamp01(full[j, i] * 1.6f + within[j, i] * 3 + (tongue - 0.45f) * 1.5f)); // under the boughs all needles
            return Mathf.Clamp(litter / soil, 0.75f * far[j, i] * Mathf.InverseLerp(0.42f, 0.6f, tongue), most) * soil;
        });
    }

    /// Turf less than some ten metres wide among the firs becomes needles too: scraps of it lay on the brown floor like cut matting.
    static void Close(TerrainData data)
    {
        const int half = 2;
        int res = data.alphamapResolution;
        var paint = data.GetAlphamaps(0, 0, res, res);
        var near = Under(data, data.treeInstances, 1.7f);
        var turf = new float[res, res];
        for (int j = 0; j < res; j++) for (int i = 0; i < res; i++) { float soil = paint[j, i, Grass] + paint[j, i, Litter]; turf[j, i] = soil > 0.05f ? paint[j, i, Grass] / soil : 1; }
        float[,] Spread(float[,] from, bool least)
        {
            for (int way = 0; way < 2; way++)
            {
                var to = new float[res, res]; var was = from;
                Parallel.For(0, res, j => { for (int i = 0; i < res; i++) { float best = was[j, i]; for (int n = -half; n <= half; n++) { float v = way == 0 ? was[j, Mathf.Clamp(i + n, 0, res - 1)] : was[Mathf.Clamp(j + n, 0, res - 1), i]; best = least ? Mathf.Min(best, v) : Mathf.Max(best, v); } to[j, i] = best; } });
                from = to;
            }
            return from;
        }
        var wide = Spread(Spread(turf, true), false);
        Share(data, (j, i, litter, soil) => near[j, i] > 0 ? Mathf.Max(litter, (1 - wide[j, i]) * soil) : litter);
        Debug.Log($"FLOOR CLOSED: {Enumerable.Range(0, res).Sum(j => Enumerable.Range(0, res).Count(i => near[j, i] > 0 && turf[j, i] - wide[j, i] > 0.3f))} cells of {data.size.x / res:0.00} m");
    }

    /// Divides anew what a cell has of turf and needles together.
    static void Share(TerrainData data, System.Func<int, int, float, float, float> litter)
    {
        int res = data.alphamapResolution;
        var paint = data.GetAlphamaps(0, 0, res, res);
        Parallel.For(0, res, j =>
        {
            for (int i = 0; i < res; i++)
            {
                float soil = paint[j, i, Grass] + paint[j, i, Litter];
                paint[j, i, Litter] = litter(j, i, paint[j, i, Litter], soil);
                paint[j, i, Grass] = soil - paint[j, i, Litter];
            }
        });
        data.SetAlphamaps(0, 0, paint);
    }

    /// How deep each cell of the paint lies under these firs, or, asked for `pairs`, under the second nearest of them: between two the needles of both come together.
    static float[,] Under(TerrainData data, TreeInstance[] trees, float wider = 1, bool pairs = false)
    {
        int res = data.alphamapResolution;
        float cell = data.size.x / res;
        float[,] shade = new float[res, res], second = pairs ? new float[res, res] : null;
        foreach (var t in trees)
        {
            if (t.prototypeIndex >= 3) continue;
            float reach = GroundCover.Needles(t) * wider, x = t.position.x * res, z = t.position.z * res;
            int far = Mathf.CeilToInt(reach / cell);
            for (int j = Mathf.Max(0, (int)z - far); j <= Mathf.Min(res - 1, (int)z + far); j++)
                for (int i = Mathf.Max(0, (int)x - far); i <= Mathf.Min(res - 1, (int)x + far); i++)
                {
                    float k = GroundCover.Shade(new Vector2(i + 0.5f - x, j + 0.5f - z).magnitude * cell, reach), most = shade[j, i];
                    shade[j, i] = Mathf.Max(most, k);
                    if (pairs) second[j, i] = Mathf.Max(second[j, i], Mathf.Min(most, k));
                }
        }
        return pairs ? second : shade;
    }
}
