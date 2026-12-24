using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

/// What is cooked on the hot stone, made by code: a side of fish, slices of mushroom, leaves of wild garlic. Each mesh has one blend shape, "cooked":
/// it shrinks and curls, and the flakes of the fish part. Fish and mushroom have their flanks to both sides of x, as the fish meshes have, so that Heat.hlsl browns each by itself.
/// In the pictures alpha is not cover but how far in from the edge a place lies: there it browns first.
public static class FoodBuilder
{
    const string World = "Assets/World/food_";
    public const float FilletLong = 0.165f;

    public static void Add(HotStone stone, Pot pot)
    {
        // A fish too long for a row goes on the stone in two chunks cut across with the skin on (Tools/make_chunks.py), not as fillets: their
        // skin is the fish's own and roasts as on the stick; only the round cut end shows flesh (the pot's steak pictures, raw and cooked).
        Mesh Chunk(string name) => AssetDatabase.LoadAllAssetsAtPath($"Assets/Art/Camp/{name}.fbx").OfType<Mesh>().OrderBy(m => m.name.EndsWith("_LOD0") ? 0 : 1).First();
        stone.chunks = new[] { Chunk("chunk_trout_stone_front"), Chunk("chunk_trout_stone_back") };
        stone.whiteChunks = new[] { Chunk("chunk_crucian_stone_front"), Chunk("chunk_crucian_stone_back") };
        Texture2D Picture(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Camp/{name}.jpg");
        (stone.cutRaw, stone.cutCooked, stone.whiteCutRaw, stone.whiteCutCooked) = (Picture("steak_d"), Picture("steak_cooked_d"), Picture("steak_white_d"), Picture("steak_white_cooked_d"));
        stone.cut = CampBuilder.Asset("stone_cut", "HDRP/Lit");
        stone.cut.SetTexture("_BaseColorMap", stone.cutRaw);
        stone.cut.SetFloat("_Smoothness", 0.55f); // wet flesh
        stone.slices = new[] { Keep(Slice(0), "slice_0"), Keep(Slice(1), "slice_1"), Keep(Slice(2), "slice_2") };
        var cap = Cap();
        stone.slice = Skin("slice", cap, 0.3f);
        stone.slice.SetFloat("_CoatMask", 0); // raw mushroom is dry and matte; Heat.hlsl wets it as it cooks
        stone.leaves = Keep(Leaves(), "leaves");
        var leaf = Leaf();
        stone.leaf = Skin("leaf", leaf, 0.5f, false);
        if (!pot) return;
        // The stew shows the same mushroom and garlic, boiled: grey-brown and limp, wet all over.
        var boiledCap = Skin("slice_boiled", cap, 0.8f, false);
        boiledCap.SetColor("_BaseColor", new Color(0.9f, 0.82f, 0.72f)); // raw; Pot.Cook darkens it as it boils
        var boiledLeaf = Skin("leaf_boiled", leaf, 0.75f, false);
        boiledLeaf.SetColor("_BaseColor", new Color(0.62f, 0.62f, 0.38f));
        pot.bits[(int)Food.Mushroom] = Bit("mushroom", Keep(Boiled(stone.slices[1]), "slice_boiled"), boiledCap, Quaternion.Euler(0, 0, 90), 1.1f);
        // Not one cut-out four times over: a slice with its stem, half a cap, a piece of stem, a thin crooked slice.
        Mesh middle = Keep(Boiled(stone.slices[1]), "slice_boiled"), halfCap = Keep(Boiled(Slice(2, 0.0015f, 0.0205f, -1, 0.08f, 1, 0, 24, 20)), "slice_half"),
            stem = Keep(Boiled(Slice(1, -0.0225f, 0.002f, -1, 1, 2.2f, 0, 12, 16)), "slice_stem"), crooked = Keep(Boiled(Slice(0, float.NaN, 0.0205f, -1, 1, 0.55f, 0.0018f, 30, 30)), "slice_crooked");
        pot.mushrooms = new[]
        {
            Bit("mushroom_0", middle, boiledCap, Quaternion.Euler(0, 0, 90), 1.1f, new Vector3(1, 0.55f, 1)),
            Bit("mushroom_1", halfCap, boiledCap, Quaternion.Euler(0, 30, 90), 1.05f, new Vector3(1, 0.6f, 1)),
            Bit("mushroom_2", stem, boiledCap, Quaternion.Euler(0, -40, 90), 0.95f),
            Bit("mushroom_3", crooked, boiledCap, Quaternion.Euler(14, -10, 80), 0.95f, new Vector3(1, 0.6f, 1)),
        };
        pot.bits[(int)Food.Garlic] = Bit("garlic", Keep(Boiled(stone.leaves), "leaves_boiled"), boiledLeaf, Quaternion.identity, 0.75f);
    }

    /// The mesh as its blend shape has it when fully cooked.
    static Mesh Boiled(Mesh raw)
    {
        var points = raw.vertices;
        var move = new Vector3[points.Length];
        raw.GetBlendShapeFrameVertices(0, 0, move, null, null);
        for (int i = 0; i < points.Length; i++) points[i] += move[i];
        var m = new Mesh { vertices = points, uv = raw.uv, triangles = raw.triangles };
        m.RecalculateNormals();
        m.RecalculateTangents();
        m.RecalculateBounds();
        return m;
    }

    static GameObject Bit(string name, Mesh mesh, Material skin, Quaternion turn, float size, Vector3? squash = null)
    {
        var root = new GameObject("stew_" + name);
        root.transform.localScale = squash ?? Vector3.one;
        var body = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        body.transform.SetParent(root.transform, false);
        body.transform.localRotation = turn;
        body.transform.localScale = Vector3.one * size;
        body.GetComponent<MeshFilter>().sharedMesh = mesh;
        body.GetComponent<MeshRenderer>().sharedMaterial = skin;
        var made = PrefabUtility.SaveAsPrefabAsset(root, $"Assets/World/stew_{name}.prefab");
        UnityEngine.Object.DestroyImmediate(root);
        return made;
    }

    static Material Skin(string name, (Texture2D colour, Texture2D normal) look, float smoothness, bool heat = true)
    {
        var m = CampBuilder.Skin("stone_" + name, null, Color.white, smoothness, heat: heat ? "_ROASTED" : null);
        // HDRP sets the keywords of its own shaders only.
        var own = m.shader;
        m.shader = Shader.Find("HDRP/Lit");
        m.SetTexture("_BaseColorMap", look.colour);
        m.SetTexture("_NormalMap", look.normal);
        m.SetFloat("_NormalScale", 1);
        m.SetFloat("_CoatMask", heat ? 0.35f : 0); // moist
        HDMaterial.ValidateMaterial(m);
        m.shader = own;
        if (heat) m.EnableKeyword("_ROASTED");
        EditorUtility.SetDirty(m);
        return m;
    }

    static T Keep<T>(T thing, string name) where T : UnityEngine.Object
    {
        string path = World + name + ".asset";
        var old = AssetDatabase.LoadAssetAtPath<T>(path);
        thing.name = "food_" + name;
        if (!old) { AssetDatabase.CreateAsset(thing, path); return thing; }
        EditorUtility.CopySerialized(thing, old);
        UnityEngine.Object.DestroyImmediate(thing);
        return old;
    }

    static float Noise(float x, float y) => Mathf.PerlinNoise(x + 50.3f, y + 81.7f) - 0.5f;
    static float Ease(float from, float to, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, x));

    /// Two skins over the same grid, joined at their rims; `at` gives the raw and the cooked place of grid point (i, j) on side -1 or 1.
    static Mesh Shell(int along, int across, Func<int, int, int, (Vector3 raw, Vector3 cooked, Vector2 uv)> at, bool open)
    {
        var raw = new List<Vector3>(); var cooked = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
        int Put((Vector3 raw, Vector3 cooked, Vector2 uv) p) { raw.Add(p.raw); cooked.Add(p.cooked); uvs.Add(p.uv); return raw.Count - 1; }
        foreach (int side in new[] { -1, 1 })
        {
            int first = raw.Count;
            for (int i = 0; i <= along; i++) for (int j = 0; j <= across; j++) Put(at(i, j, side));
            for (int i = 0; i < along; i++)
                for (int j = 0; j < across; j++)
                {
                    int k = first + i * (across + 1) + j, n = k + across + 1;
                    tris.AddRange(side < 0 ? new[] { k, n, k + 1, k + 1, n, n + 1 } : new[] { k, k + 1, n, k + 1, n + 1, n });
                }
        }
        // Where it was bitten off there is flesh to be seen.
        if (open)
            for (int j = 0; j < across; j++)
            {
                (Vector3, Vector3, Vector2) Inner(int jj, int side) { var p = at(along, jj, side); p.uv = at(along, jj, -1).uv; return p; }
                int a = Put(Inner(j, -1)), b = Put(Inner(j, 1)), c = Put(Inner(j + 1, -1)), d = Put(Inner(j + 1, 1));
                tris.AddRange(new[] { a, b, c, c, b, d });
            }
        return Finish(raw, cooked, uvs, tris);
    }

    static Mesh Finish(List<Vector3> raw, List<Vector3> cooked, List<Vector2> uvs, List<int> tris)
    {
        Mesh Made(List<Vector3> points)
        {
            var m = new Mesh();
            m.SetVertices(points);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }
        Mesh mesh = Made(raw), after = Made(cooked);
        Vector3[] a = mesh.vertices, b = after.vertices, na = mesh.normals, nb = after.normals, move = new Vector3[a.Length], turn = new Vector3[a.Length];
        for (int i = 0; i < a.Length; i++) (move[i], turn[i]) = (b[i] - a[i], nb[i] - na[i]);
        mesh.AddBlendShapeFrame("cooked", 100, move, turn, null);
        UnityEngine.Object.DestroyImmediate(after);
        return mesh;
    }

    // ---- fish

    /// The lines between the flakes run in a V over the side. 1 on a line.
    static float Seam(float u, float v) => Seam(u, v, out _);
    /// The same lines, wider, for where the flesh parts when cooked: the mesh has only a few points across one.
    static float Split(float u, float v) => Seam(u, v, out _, 0.18f);

    /// The flakes (myomeres) are bands a couple of centimetres wide that point along the body: each line runs forward from the middle line, back again
    /// towards the back and the belly (a W), and they lie closer towards the tail. `own` is a shade of its own for the band the point lies in.
    static float Seam(float u, float v, out float own, float sharp = 1)
    {
        // As a fillet shows them: arcs from the side line that curve back towards the tail as they go up to the back and down to the belly, close
        // together and uneven (not a W across it, which read as printed cloth).
        float w = Mathf.Abs(v + 0.05f);
        // Many thin slanting lines, a shallow V pointing forward at the side line (photograph of a raw trout fillet): fourteen wide arcs read as tree rings.
        // Uneven: bands of different widths and lines that waver, or it read as wood grain and leaf veins.
        float a = u * 30 + 4 * Noise(u * 1.3f, 0.5f) + (6 + 1.5f * Noise(u * 4, 1.7f)) * w + 1.2f * w * w + 0.9f * Noise(u * 3, v * 0.7f) + 0.35f * Noise(u * 12, v * 3), row = Mathf.Floor(a); // slanting about 50 degrees (with 1.6 they stood upright as a barcode)
        own = Mathf.Repeat(Mathf.Sin(row * 12.9898f) * 43758.5f, 1);
        // A thin white line of fat between the bands, not an even ridge.
        // Thin, uneven, and fading out towards the belly, where the flesh is thin and the lines lie under it.
        return Mathf.Pow(Mathf.Abs(Mathf.Repeat(a, 1) - 0.5f) * 2, Mathf.Lerp(40, 70, own) * sharp) * (0.45f + 0.5f * own) * (0.4f + 0.9f * Mathf.PerlinNoise(u * 9 + 3, v * 5 + 7)) * Ease(-1, -0.25f, v);
    }

    /// One side of a fish without its bones: thick along the back, thin at the belly, narrow to the tail. The flesh looks to -x, the skin to +x, the head end is at +z. `left` is the share that is not eaten yet.
    static Mesh Fillet(float left) => Shell(60, 22, (i, j, side) =>
    {
        float v = Mathf.Sin((j / 22f * 2 - 1) * Mathf.PI / 2), u = Mathf.Min(1, i / 60f * (left < 1 ? left + 0.018f * Noise(v * 4, left * 9) - 0.012f * Mathf.Abs(Mathf.Sin(v * 5)) : 1));
        float wide = Mathf.Lerp(0.017f, 0.066f, Mathf.Pow(Ease(-0.12f, 0.8f, u), 0.9f)) * Mathf.Sqrt(Mathf.Clamp01(0.3f + u / 0.05f));
        if (left == 1) wide *= 1 - 0.12f * Mathf.Pow(Mathf.InverseLerp(0.88f, 1, u), 2.5f); // cut square behind the head
        float ends = Mathf.Sqrt(Mathf.Clamp01(Mathf.Min(u / 0.05f, left < 1 ? 1 : (1 - u) / 0.035f)));
        float y = v * wide / 2 * (v < 0 ? 1 + 0.14f * Mathf.Sin(u * Mathf.PI) : 1) + (0.004f * Noise(u * 7, v > 0 ? 3 : 9) + 0.0016f * Noise(u * 31, v > 0 ? 5 : 1)) * v * v;
        // The cut behind the head slants.
        float z = FilletLong * (u - 0.5f) - 0.016f * v * Ease(0.7f, 1, u);
        // Flat, thickest along the back, thinning to the belly flap and to the tail; not a puffed oval.
        float rim = Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs(v), 2.2f)), 0.75f) * ends;
        float thick = Mathf.Lerp(0.0045f, 0.0135f, Ease(0, 0.6f, u)) * Mathf.Lerp(0.3f, 1, Ease(-0.95f, 0.25f, v)) * rim;
        float seam = Seam(u, v) * rim, groove = Mathf.Exp(-Mathf.Pow((v + 0.05f) / 0.07f, 2)) * rim;
        float x = side > 0 ? 0.0014f * rim : -thick + 0.0002f * seam + 0.0012f * groove + 0.0016f * Noise(u * 9, v * 4) * rim;
        // The skin draws together and pulls the ends up on the side of the flesh, which swells, and its flakes part.
        float l = u * 2 - 1;
        var cooked = new Vector3(side > 0 ? x : x * 1.14f + 0.0022f * Split(u, v) * rim, y * 0.92f, z * 0.89f) + Vector3.left * (0.0065f * l * l + 0.0022f * v * v + 0.0012f * Noise(u * 6, v * 2));
        return (new Vector3(x, y, z), cooked, new Vector2(u, 0.25f + 0.235f * v + (side > 0 ? 0.5f : 0)));
    }, left < 1);

    /// The fillets of one fish, whole and after two and four bites from the head end, turned into the frame Fillet() makes (flesh to -x, skin to +x,
    /// back to +y, head to +z, centred), as large as a drawn one, with its cooked shape: it shrinks, the ends curl up on the flesh side, the flakes part.
    static Mesh[] CutFillets(string kind)
    {
        string path = $"Assets/Art/Camp/fillet_{kind}.fbx";
        if (AssetImporter.GetAtPath(path) is not ModelImporter import) return null;
        if (!import.isReadable || import.importNormals != ModelImporterNormals.Calculate)
        {
            (import.isReadable, import.importNormals, import.normalSmoothingAngle, import.materialImportMode, import.importAnimation) = (true, ModelImporterNormals.Calculate, 60, ModelImporterMaterialImportMode.None, false);
            import.SaveAndReimport();
        }
        var cuts = new Dictionary<string, Mesh>();
        foreach (var m in AssetDatabase.LoadAllAssetsAtPath(path)) if (m is Mesh mesh) cuts[mesh.name] = mesh;
        var whole = cuts[$"fillet_{kind}_100"];
        Vector3[] at = whole.vertices; Vector2[] uv = whole.uv;
        // Which way is which, all by the flesh's UV (u runs from tail to head, its v from belly to back): a crucian's fillet is about as tall as it is long,
        // and by its size alone it was turned on its side. The skin's UV says which side is the skin.
        var size = whole.bounds.size;
        Vector3 mid = whole.bounds.center, alongU = Vector3.zero, alongV = Vector3.zero;
        for (int i = 0; i < at.Length; i++)
            if (uv[i].y < 0.5f) { var d = at[i] - mid; alongU += d * (uv[i].x - 0.5f); alongV += d * (uv[i].y - 0.25f); }
        int Most(Vector3 v, int not) { int best = -1; for (int k = 0; k < 3; k++) if (k != not && (best < 0 || Mathf.Abs(v[k]) > Mathf.Abs(v[best]))) best = k; return best; }
        int len = Most(alongU, -1), tall = Most(alongV, len), thin = 3 - len - tall;
        float skinSide = 0, headWay = 0, backWay = 0;
        for (int i = 0; i < at.Length; i++)
        {
            var d = at[i] - mid;
            if (uv[i].y < 0.5f) { headWay += d[len] * (uv[i].x - 0.5f); backWay += d[tall] * (uv[i].y - 0.25f); }
            // The flesh is the flat cut along one side: count its points on either face (the deep ends of a crucian, flesh too, outweighed it by the mean).
            if (uv[i].y < 0.5f && Mathf.Abs(Mathf.Abs(d[thin]) - size[thin] / 2) < size[thin] * 0.03f) skinSide -= Mathf.Sign(d[thin]);
        }
        var turn = new Matrix4x4();
        turn[0, thin] = Mathf.Sign(skinSide); turn[1, tall] = Mathf.Sign(backWay); turn[2, len] = Mathf.Sign(headWay); turn[3, 3] = 1;
        // As much skin as the drawn fillet had (16.5 by 6.6 cm): a deep crucian's is shorter and taller.
        float scale = Mathf.Sqrt(FilletLong * 0.066f / (size[len] * size[tall]));
        var lo = turn.MultiplyVector(whole.bounds.min - mid) * scale; var hi = turn.MultiplyVector(whole.bounds.max - mid) * scale;
        Vector3 low = Vector3.Min(lo, hi), high = Vector3.Max(lo, hi);
        // The cut fish gives only its outline, its thickness along it and the skin's picture; the body is laid anew as one closed smooth sheet
        // over that outline (Shell): cut and decimated, it had saw teeth at the belly, a loose plate by a crucian's tail, and was thin as card.
        var frame = new Vector3[at.Length];
        for (int i = 0; i < at.Length; i++) { var p = turn.MultiplyVector(at[i] - mid) * scale; p.y -= (low.y + high.y) / 2; p.z -= (low.z + high.z) / 2; frame[i] = p; }
        int[] wt = whole.triangles;
        var skins = new List<int>();
        for (int i = 0; i < wt.Length; i += 3) if (uv[wt[i]].y >= 0.5f && uv[wt[i + 1]].y >= 0.5f && uv[wt[i + 2]].y >= 0.5f) skins.Add(i);
        Vector2 Flat(int k) => new(frame[wt[k]].z, frame[wt[k]].y);
        // The skin's picture where (z, y) lies, from the cut skin seen from above; outside it, from the nearest of its triangles.
        Vector2 SkinUV(float z, float y)
        {
            var q = new Vector2(z, y);
            float best = float.MinValue; Vector2 found = new(0.5f, 0.75f);
            foreach (int i in skins)
            {
                Vector2 a = Flat(i), b = Flat(i + 1), c = Flat(i + 2);
                float d = (b.y - c.y) * (a.x - c.x) + (c.x - b.x) * (a.y - c.y);
                if (Mathf.Abs(d) < 1e-12f) continue;
                float l1 = ((b.y - c.y) * (q.x - c.x) + (c.x - b.x) * (q.y - c.y)) / d, l2 = ((c.y - a.y) * (q.x - c.x) + (a.x - c.x) * (q.y - c.y)) / d, l3 = 1 - l1 - l2;
                float worst = Mathf.Min(l1, Mathf.Min(l2, l3));
                if (worst <= best) continue;
                best = worst;
                (l1, l2, l3) = (Mathf.Max(l1, 0), Mathf.Max(l2, 0), Mathf.Max(l3, 0));
                float all = l1 + l2 + l3;
                found = (uv[wt[i]] * l1 + uv[wt[i + 1]] * l2 + uv[wt[i + 2]] * l3) / all;
                if (best >= 0) break;
            }
            return found;
        }
        // Outline and thickness slice by slice along the length, smoothed: the fish's own shape without the teeth of its triangles.
        const int Slices = 28;
        float zlo = float.MaxValue, zhi = float.MinValue;
        foreach (var f in frame) { zlo = Mathf.Min(zlo, f.z); zhi = Mathf.Max(zhi, f.z); }
        float[] ylo = new float[Slices + 1], yhi = new float[Slices + 1], deep = new float[Slices + 1];
        for (int k = 0; k <= Slices; k++)
        {
            float zc = Mathf.Lerp(zlo, zhi, k / (float)Slices), reachZ = (zhi - zlo) / Slices * 0.9f;
            float a0 = float.MaxValue, a1 = float.MinValue, x0 = float.MaxValue, x1 = float.MinValue;
            foreach (var f in frame) if (Mathf.Abs(f.z - zc) < reachZ) { a0 = Mathf.Min(a0, f.y); a1 = Mathf.Max(a1, f.y); x0 = Mathf.Min(x0, f.x); x1 = Mathf.Max(x1, f.x); }
            (ylo[k], yhi[k], deep[k]) = a0 <= a1 ? (a0, a1, x1 - x0) : (float.NaN, float.NaN, float.NaN);
        }
        for (int k = 0; k <= Slices; k++) if (float.IsNaN(ylo[k])) { int n = k > 0 ? k - 1 : k + 1; (ylo[k], yhi[k], deep[k]) = (ylo[n], yhi[n], deep[n]); }
        for (int pass = 0; pass < 3; pass++)
            foreach (var row in new[] { ylo, yhi, deep })
            {
                var was = (float[])row.Clone();
                for (int k = 1; k < Slices; k++) row[k] = 0.25f * was[k - 1] + 0.5f * was[k] + 0.25f * was[k + 1];
            }
        float most = 0; foreach (var d in deep) most = Mathf.Max(most, d);
        float At(float[] row, float u) { float x = u * Slices; int k = Mathf.Min((int)x, Slices - 1); return Mathf.Lerp(row[k], row[k + 1], x - k); }
        Mesh Made(float left) => Shell(28, 10, (i, j, side) =>
        {
            float u = i / 28f * left, v = Mathf.Sin((j / 10f * 2 - 1) * Mathf.PI / 2), l = u * 2 - 1;
            float z = Mathf.Lerp(zlo, zhi, u), y = Mathf.Lerp(At(ylo, u), At(yhi, u), (v + 1) / 2);
            // 2.5 cm along the back, down to 4 mm at the belly flap, following the fish's own thickness along it; the edge one rounded ring, the
            // tail tapering (and a bitten end left open for Shell to close with flesh). Thinner, it lay as a flat plank from the cook's eye.
            float thick = 0.025f * At(deep, u) / most * Mathf.Lerp(0.3f, 1, Ease(-1, 0.45f, v)) * (1 - 0.2f * Ease(0.6f, 1, v));
            float ends = Mathf.Sqrt(Mathf.Clamp01(Mathf.Min(u / 0.06f, left < 1 ? 1 : (1 - u) / 0.03f)));
            float rim = Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs(v), 2f)), 0.9f) * ends; // a rounded edge, not a wall cut square like a brick
            float x = side > 0 ? 0.4f * thick * rim : -0.6f * thick * rim + 0.0008f * Noise(u * 9, v * 4) * rim;
            var raw = new Vector3(x, y, z);
            // Cooked it shrinks, its ends rise on the flesh side and the flakes part on the cut face.
            var cooked = new Vector3(side > 0 ? x : x * 1.14f + 0.0022f * Split(u, v) * rim, y * 0.92f, z * 0.89f) + Vector3.left * (0.0065f * l * l + 0.0022f * v * v + 0.0012f * Noise(u * 6, v * 2));
            return (raw, cooked, side > 0 ? SkinUV(z, y) : new Vector2(u, 0.25f + 0.235f * v));
        }, left < 1);
        return Array.ConvertAll(new[] { 1, 0.64f, 0.34f }, left => Keep(Made(left), $"fillet_{kind}_{Mathf.RoundToInt(left * 100)}"));
    }

    /// The picture of a cut fillet, 512 x 512: below the middle the flesh as Flesh draws it, above it the fish's own skin (Tools/make_fillets.py);
    /// alpha from that tool, how far in from the edge. Compressed: a fifth of the drawn one's memory.
    static (Texture2D, Texture2D) Atlas(string kind, bool white)
    {
        Texture2D Load(string name) { var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true); t.LoadImage(System.IO.File.ReadAllBytes($"Assets/Art/Camp/{name}.png")); return t; }
        var skin = Load($"fillet_{kind}_atlas"); var bumps = Load($"fillet_{kind}_atlas_n");
        int w = skin.width, h = skin.height;
        Color[] own = skin.GetPixels(), ownN = bumps.GetPixels(), colours = new Color[w * h], normals = new Color[w * h];
        var highs = new float[w * h];
        var flesh = FleshAt(white);
        // The flesh from a photograph of a raw trout fillet (Tools/make_fillet_flesh.py, CC BY 2.5): its own flakes, fibres and fat specks, in
        // the colour of our fish (a white fish's pale and grey); drawn ones read as tree rings and wood grain beside the photographs.
        var photo = System.IO.File.Exists("Assets/Art/Camp/fillet_flesh_photo.png") ? Load("fillet_flesh_photo") : null;
        float mean = 0;
        if (photo) { foreach (var p in photo.GetPixels()) mean += p.grayscale; mean /= photo.width * photo.height; }
        Color meat = white ? new Color(0.80f, 0.735f, 0.645f) : new Color(0.80f, 0.42f, 0.285f);
        (Color, float) Photo(float u, float t)
        {
            float v = Mathf.Clamp01((t - 0.25f) / 0.47f + 0.5f), l = photo.GetPixelBilinear(u, v).grayscale / mean;
            var c = meat * Mathf.Lerp(1, l, white ? 0.6f : 0.9f);
            c.a = 1;
            return (c, (l - 1) * 0.6f);
        }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                float t = (y + 0.5f) / h;
                var (c, high) = t < 0.5f ? photo ? Photo((x + 0.5f) / w, t) : flesh((x + 0.5f) / w, t) : (own[i], 0);
                c.a = own[i].a;
                (colours[i], highs[i]) = (c, high);
            }
        float High(int x, int y) => highs[Mathf.Clamp(y, 0, h / 2 - 1) * w + Mathf.Clamp(x, 0, w - 1)];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var n = new Vector3((High(x - 1, y) - High(x + 1, y)) * 2.2f * 0.5f, (High(x, y - 1) - High(x, y + 1)) * 2.2f * 0.5f, 1).normalized;
                normals[y * w + x] = y < h / 2 ? new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1) : ownN[y * w + x];
            }
        UnityEngine.Object.DestroyImmediate(skin); UnityEngine.Object.DestroyImmediate(bumps); if (photo) UnityEngine.Object.DestroyImmediate(photo);
        Texture2D Made(Color[] pixels, bool linear, TextureFormat packed, string what)
        {
            var picture = new Texture2D(w, h, TextureFormat.RGBA32, true, linear) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            picture.SetPixels(pixels);
            picture.Apply();
            EditorUtility.CompressTexture(picture, packed, TextureCompressionQuality.Best);
            return Keep(picture, what);
        }
        return (Made(colours, false, TextureFormat.DXT5, $"fillet_{kind}_d"), Made(normals, true, TextureFormat.BC5, $"fillet_{kind}_n"));
    }

    /// Below the flesh, above the skin.
    static (Texture2D, Texture2D) Flesh(bool white) => Paint(white ? "flesh_white" : "flesh", 1024, 512, FleshAt(white), 2.2f);

    static Func<float, float, (Color, float)> FleshAt(bool white) => (s, t) =>
    {
        float u = s, v = (Mathf.Repeat(t, 0.5f) - 0.25f) / 0.235f, fine = Noise(s * 160, t * 70), soft = Noise(s * 11, t * 9);
        float edge = Mathf.Max(Ease(0.45f, 1.05f, Mathf.Abs(v) + 0.3f * soft), Mathf.Max(Ease(0.12f, -0.02f, u + 0.05f * soft), Ease(0.88f, 1.02f, u + 0.05f * soft)));
        Color c;
        float high;
        if (t < 0.5f)
        {
            float seam = Seam(u, v, out float own), fibre = Noise(s * 46 + Mathf.Abs(v) * 9, v * 34);
            Color meat = white ? new Color(0.80f, 0.735f, 0.645f) : new Color(0.80f, 0.42f, 0.285f), line = white ? new Color(0.93f, 0.895f, 0.84f) : new Color(0.90f, 0.66f, 0.54f), dark = white ? new Color(0.60f, 0.42f, 0.345f) : new Color(0.60f, 0.25f, 0.17f);
            c = Color.Lerp(meat, line, seam * (white ? 0.12f : 0.5f) + 0.3f * Ease(-0.35f, -0.95f, v)); // a white fish's fat lines are hardly seen
            c *= 0.93f + 0.12f * own; // each band a shade of its own
            // The dark muscle under the side line.
            c = Color.Lerp(c, dark, 0.5f * Mathf.Exp(-Mathf.Pow((v + 0.05f + 0.03f * soft) / 0.055f, 2)) * Ease(1, 0.2f, u * 0.8f));
            c *= 1 + 0.04f * fibre + 0.25f * soft + 0.03f * fine;
            high = 0.08f * seam + 0.03f * fibre + 0.5f * soft + 0.25f * own; // the fat lines lie flush: white, not grooves
        }
        else
        {
            // Rows of scales, dark on the back and silver below.
            float a = s * 62, b = v * 15, row = Mathf.Floor(b), across = Mathf.Repeat(a + (Mathf.Repeat(row, 2) < 0.5f ? 0.5f : 0), 1) - 0.5f, down = b - row, scale = Mathf.Sqrt(across * across + down * down);
            c = Color.Lerp(white ? new Color(0.70f, 0.69f, 0.60f) : new Color(0.74f, 0.73f, 0.70f), white ? new Color(0.25f, 0.255f, 0.17f) : new Color(0.24f, 0.28f, 0.22f), Ease(-0.25f, 0.8f, v + 0.2f * soft));
            if (!white) c = Color.Lerp(c, new Color(0.72f, 0.42f, 0.40f), 0.45f * Mathf.Exp(-Mathf.Pow((v - 0.02f) / 0.16f, 2)));
            // A white-fleshed fish's skin is mottled, darker blotches over the back and the flank, as the mandarin fish and the char are; not a plain wash.
            if (white) c = Color.Lerp(c, new Color(0.16f, 0.15f, 0.09f), 0.65f * Ease(0.05f, 0.2f, Noise(s * 18, t * 10) + 0.6f * Noise(s * 6, t * 4) - 0.25f * v));
            float spot = Noise(s * 44, t * 24);
            if (!white && v > -0.15f) c = Color.Lerp(c, new Color(0.06f, 0.06f, 0.05f), Ease(0.2f, 0.27f, spot));
            c *= 0.9f + 0.12f * scale + 0.05f * fine; // scales too small to stand out as lines
            c *= 1 + 0.3f * soft;
            high = 0.06f * scale + 0.5f * soft;
        }
        c.a = 1 - edge;
        return (c, high);
    };

    // ---- mushroom

    const float SliceWide = 0.056f;

    /// Half the width of a slice at height `y` over the middle, metres: a round cap, its rim turned in, on a stem that widens to the foot.
    static float Half(float y, int kind)
    {
        float foot = kind == 1 ? -0.0225f : kind == 0 ? -0.019f : -0.0105f, top = 0.0205f, brim = 0.002f;
        if (y >= brim + 0.0045f) { float k = (y - brim - 0.0045f) / (top - brim - 0.0045f); return 0.0255f * Mathf.Pow(Mathf.Max(0, 1 - k * k), 0.55f); }
        float stem = Mathf.Lerp(0.0098f, 0.0066f, Ease(foot, brim, y)) * Mathf.Pow(Mathf.Clamp01((y - foot) / 0.003f), 0.5f);
        return Mathf.Lerp(stem, 0.0255f, Mathf.Pow(Ease(brim - 0.001f, brim + 0.0045f, y), 0.8f));
    }

    /// 1 where the cut runs through the gills: under the cap, beside the stem.
    static float Gills(float z, float y, float noise = 0)
    {
        float roof = 0.0105f + 0.0035f * Mathf.Cos(z / 0.0255f * 1.5f) + noise;
        return Ease(0.0062f, 0.0085f, Mathf.Abs(z)) * Ease(roof, roof - 0.0016f, y) * Ease(0.0005f, 0.002f, y);
    }

    /// A slice through a mushroom; for the pot also part of one: `y0`..`y1` of its height (below the cap a piece of stem), `s0`..`s1` of its width
    /// (half a cap), `thin` of its thickness and `bend` across it (a thin crooked slice).
    static Mesh Slice(int kind, float y0 = float.NaN, float y1 = 0.0205f, float s0 = -1, float s1 = 1, float thin = 1, float bend = 0, int columns = 44, int rows = 46)
    {
        float foot = float.IsNaN(y0) ? kind == 1 ? -0.0225f : kind == 0 ? -0.019f : -0.0105f : y0;
        return Shell(columns, rows, (i, j, side) =>
        {
            float y = Mathf.Lerp(foot, y1, j / (float)rows), round = Mathf.Sin((i / (float)columns * 2 - 1) * Mathf.PI / 2), s = Mathf.Lerp(s0, s1, (round + 1) / 2), half = Half(y, kind);
            float z = s * half + 0.0016f * (kind - 1) * Mathf.Sin(y * 90) + 0.0007f * Noise(y * 260, kind * 7 + s) + bend * Mathf.Sin(y * 70 + 0.6f);
            float rim = Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs(round), 6)), 0.5f) * Mathf.Sqrt(Mathf.Clamp01(Mathf.Min((y - foot) / 0.0012f, (y1 - y) / 0.0008f)));
            // The gills are thin leaves with air between: there the slice is thinner and ragged.
            float gill = Gills(z, y), x = side * thin * (0.0026f + 0.0003f * Noise(y * 300, z * 300 + kind)) * rim * (1 - 0.45f * gill * (0.7f + 0.6f * Noise(z * 900, y * 60))), r = new Vector2(z, y).magnitude / 0.026f, turn = Mathf.Atan2(y, z);
            // It gives off its water: smaller, thinner, wrinkled, and the rim of the cap curls up in waves.
            float wrinkle = side > 0 ? 0.00045f * Noise(y * 420 + kind, z * 380) : 0, curl = 0.0042f * Mathf.Pow(r, 3) * (0.6f + 0.4f * Mathf.Sin(turn * 3 + kind * 2.1f)) * Ease(-0.002f, 0.006f, y);
            var cooked = new Vector3(x * 0.72f + wrinkle + curl + 0.0008f * r * r, y * 0.8f, z * 0.78f); // only upwards: below it would sink into the stone
            return (new Vector3(x, y, z), cooked, new Vector2(z / SliceWide + 0.5f, y / SliceWide + 0.5f));
        }, false);
    }

    static (Texture2D, Texture2D) Cap() => Paint("mushroom", 1024, 1024, (s, t) =>
    {
        float z = (s - 0.5f) * SliceWide, y = (t - 0.5f) * SliceWide, half = Half(y, 1), soft = Noise(s * 14, t * 14), fine = Noise(s * 90, t * 90), grain = Noise(s * 260, t * 230);
        // How far it is to the outline, roughly.
        float near = half - Mathf.Abs(z);
        for (int k = 1; k < 7; k++) near = Mathf.Min(near, Half(y + k * 0.0006f, 1) < Mathf.Abs(z) ? k * 0.0006f : 1);
        // Firm white flesh, a little cottony, warmer deep in the cap.
        var flesh = Color.Lerp(new Color(0.90f, 0.85f, 0.74f), new Color(0.84f, 0.75f, 0.60f), Ease(0.004f, 0.016f, y) * 0.5f + 0.25f * soft) * (1 + 0.06f * fine + 0.05f * grain);
        float high = 0.25f * fine + 0.12f * grain;
        // The gills, cut across: thin brown leaves side by side, each its own shade, ragged at the lower edge, dark in the gaps.
        float gill = Gills(z, y, 0.0008f * Noise(s * 40, 3));
        float a = z * 1700 + 2.2f * Noise(s * 25, t * 4) + 0.5f * Noise(s * 160, t * 50), lamella = Mathf.Repeat(a, 1), which = Mathf.Repeat(Mathf.Sin(Mathf.Floor(a) * 78.233f) * 43758.5f, 1);
        float leafEdge = Ease(0.75f, 0.3f, Mathf.Abs(lamella - 0.5f) * 2);
        var leafColour = Color.Lerp(new Color(0.62f, 0.47f, 0.37f), new Color(0.78f, 0.64f, 0.52f), which) * (0.85f + 0.3f * Ease(0.0005f, 0.006f, y));
        var gills = Color.Lerp(leafColour * 0.62f, leafColour, leafEdge);
        flesh = Color.Lerp(flesh, gills, gill);
        high += gill * (leafEdge * 0.9f - 0.8f);
        // Fibres along the stem.
        float stem = Ease(0.004f, -0.001f, y), thread = Noise(s * 140 + 3 * Noise(s * 9, t * 3), t * 9);
        flesh *= 1 - stem * (0.08f - 0.2f * thread);
        high += stem * thread * 0.6f;
        // The brown skin of the cap, thin and uneven, and a little of it where the stem meets the cap.
        float band = 0.0012f + 0.0006f * Noise(s * 30, t * 30);
        float skin = y > 0.003f ? Ease(band, band * 0.4f, near) : 0; // the foot of the stem was cut: flesh there
        flesh = Color.Lerp(flesh, new Color(0.36f, 0.21f, 0.11f) * (1 + 0.35f * soft + 0.2f * fine), skin);
        high += skin * 0.4f;
        flesh.a = 1 - Ease(0.005f, 0, near);
        return (flesh, high);
    }, 2.4f);

    // ---- wild garlic

    /// Three broad leaves laid over each other, flat on y.
    static Mesh Leaves()
    {
        var raw = new List<Vector3>(); var cooked = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
        for (int n = 0; n < 3; n++)
        {
            var turn = Quaternion.Euler(0, new[] { -7, 10, 186 }[n], 0);
            var off = new Vector3(new[] { -0.008f, 0.012f, 0 }[n], 0.0016f * n, new[] { -0.017f, 0.004f, 0.019f }[n]);
            const int along = 26, across = 8;
            float size = 1 - 0.08f * n;
            foreach (int side in new[] { -1, 1 })
            {
                int first = raw.Count;
                for (int i = 0; i <= along; i++)
                    for (int j = 0; j <= across; j++)
                    {
                        float u = i / (float)along, v = j / (float)across * 2 - 1;
                        // A thin stalk, then broad, then a point.
                        float half = Mathf.Max(0.0016f * (1 - u) + 0.0004f, 0.0165f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.InverseLerp(0.16f, 1, u), 0.72f))), 0.8f)) * size;
                        float ripple = Noise(u * 9 + n * 5, v * 2), x = (u - 0.5f) * 0.118f * size;
                        float y = 0.0008f + 0.0026f * Mathf.Abs(v) * half / 0.0165f + 0.0035f * Mathf.Sin(u * Mathf.PI) * (0.5f + ripple) + side * 0.0002f;
                        raw.Add(off + turn * new Vector3(x, y, v * half));
                        // Wilted: narrow, folded along the middle, crumpled.
                        float crumple = Noise(u * 21 + n * 3, v * 3 + n);
                        cooked.Add(off + turn * new Vector3(x * 0.82f + 0.003f * crumple, 0.001f + 0.0042f * Mathf.Abs(v) * half / 0.0165f + 0.006f * Mathf.Max(0, crumple) + side * 0.0002f, v * half * 0.52f + 0.0045f * Noise(u * 6, n * 9)));
                        uvs.Add(new Vector2(u, v * 0.48f + 0.5f));
                    }
                for (int i = 0; i < along; i++)
                    for (int j = 0; j < across; j++)
                    {
                        int k = first + i * (across + 1) + j, m = k + across + 1;
                        tris.AddRange(side > 0 ? new[] { k, k + 1, m, k + 1, m + 1, m } : new[] { k, m, k + 1, k + 1, m, m + 1 });
                    }
            }
        }
        return Finish(raw, cooked, uvs, tris);
    }

    static (Texture2D, Texture2D) Leaf() => Paint("leaf", 512, 256, (s, t) =>
    {
        float v = t * 2 - 1, soft = Noise(s * 8, t * 6), fine = Noise(s * 70, t * 60);
        // The veins run side by side from the stalk to the point.
        float vein = Mathf.Pow(Mathf.Abs(Mathf.Repeat(v * 9, 1) - 0.5f) * 2, 5), rib = Mathf.Exp(-v * v * 420);
        var c = Color.Lerp(new Color(0.075f, 0.185f, 0.04f), new Color(0.15f, 0.31f, 0.075f), 0.5f + soft + 0.25f * Mathf.Abs(v));
        c = Color.Lerp(c, new Color(0.33f, 0.47f, 0.2f), vein * 0.28f + rib * 0.7f);
        c = Color.Lerp(c, new Color(0.42f, 0.16f, 0.2f), Ease(0.2f, 0.05f, s) * 0.8f);
        c *= 1 + 0.18f * fine;
        c.a = 1;
        return (c, -0.22f * vein - 1.2f * rib + 0.5f * soft);
    }, 1.5f);

    // ---- pictures

    /// `at` gives colour and height for a place in the picture; the normals come from the heights.
    static (Texture2D, Texture2D) Paint(string name, int w, int h, Func<float, float, (Color, float)> at, float depth)
    {
        var colours = new Color[w * h];
        var highs = new float[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var (c, high) = at((x + 0.5f) / w, (y + 0.5f) / h);
                (colours[y * w + x], highs[y * w + x]) = (new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), Mathf.Clamp01(c.a)), high);
            }
        float High(int x, int y) => highs[Mathf.Clamp(y, 0, h - 1) * w + Mathf.Clamp(x, 0, w - 1)];
        var normals = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var n = new Vector3((High(x - 1, y) - High(x + 1, y)) * depth, (High(x, y - 1) - High(x, y + 1)) * depth, 1).normalized;
                normals[y * w + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1);
            }
        Texture2D Made(Color[] pixels, bool linear, string what)
        {
            var picture = new Texture2D(w, h, TextureFormat.RGBA32, true, linear) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            picture.SetPixels(pixels);
            picture.Apply();
            return Keep(picture, what);
        }
        return (Made(colours, false, name + "_d"), Made(normals, true, name + "_n"));
    }
}
