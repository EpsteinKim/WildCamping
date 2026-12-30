using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

/// Puts the rods of Tools/make_rods.py together as prefabs: Assets/Art/Rods/rod_float, rod_lure and rod_fly, each with a RodModel.
public static class RodBuilder
{
    const string Art = "Assets/Art/Rods/";
    public static readonly string[] Ways = { "float", "lure", "fly" };

    [Serializable] class Part { public string name, parent; public Vector3 at; public bool mesh; }
    [Serializable] class Plan { public float length, free; public Part[] parts; public Vector3[] guides; public float[] radii; }

    /// Float, lure, fly.
    public static RodModel[] Make()
    {
        var rods = Ways.Select(Make).ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("RODS MADE");
        return rods;
    }
    public static void Only() => Make();

    static RodModel Make(string way)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath($"{Art}rod_{way}.fbx");
        (importer.importAnimation, importer.bakeAxisConversion, importer.isReadable, importer.materialImportMode, importer.importNormals, importer.importTangents)
            = (false, false, true, ModelImporterMaterialImportMode.ImportViaMaterialDescription, ModelImporterNormals.Import, ModelImporterTangents.CalculateMikk);
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{Art}rod_{way}.fbx").transform;
        var plan = JsonUtility.FromJson<Plan>(File.ReadAllText($"{Art}rod_{way}.json"));
        var looks = Looks(way);
        var root = new GameObject("rod_" + way);
        var rod = root.AddComponent<RodModel>();
        (rod.length, rod.free) = (plan.length, plan.free);

        rod.places = Enumerable.Range(0, RodModel.Bones).Select(i => RodModel.Place(i, plan.free, plan.length)).ToArray();
        // The plan has the blank's radius at even steps from `free` to the tip.
        rod.radii = rod.places.Select(z => { float at = Mathf.InverseLerp(plan.free, plan.length, z) * (plan.radii.Length - 1); int i = Mathf.Min((int)at, plan.radii.Length - 2); return Mathf.Lerp(plan.radii[i], plan.radii[i + 1], at - i); }).ToArray();
        Transform New(string name, Transform parent, Vector3 at) { var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = at; return t; }
        rod.bones = rod.places.Select((z, i) => New($"bone_{i:00}", root.transform, new Vector3(0, 0, z))).ToArray();
        rod.fat = rod.bones.Select(b => New("fat", b, default)).ToArray();
        rod.rings = plan.guides;
        rod.guides = plan.guides.Select((g, i) => New($"guide_{i:00}", root.transform, g)).ToArray();

        var made = new Dictionary<string, Transform> { [""] = root.transform };
        var near = new List<Renderer>(); var far = new List<Renderer>();
        var skins = new List<Renderer>(); var farSkins = new List<Renderer>(); var shadows = new List<Renderer>();
        Material[] Dressed(Renderer r) => r.sharedMaterials.Select(m => looks[m.name]).ToArray();
        foreach (var p in plan.parts.OrderBy(p => Depth(p)))
        {
            var t = made[p.name] = New(p.name, made[p.parent], p.at);
            if (!p.mesh) continue;
            var from = model.Find(p.name);
            if (p.name is "blank" or "guides")
            {
                foreach (string name in p.name == "blank" ? new[] { "blank", "blank_far", "blank_shadow_far" } : new[] { "guides", "guides_far" })
                {
                    bool shadow = name == "blank_shadow_far";
                    var source = model.Find(shadow ? "blank_far" : name);
                    var skin = (name == p.name ? t : New(name, t, default)).gameObject.AddComponent<SkinnedMeshRenderer>();
                    var dressed = Dressed(source.GetComponent<Renderer>());
                    // The float and the spinning rod with a pale tip, as many real ones have it, to find the rod in its rest on dark stones and see it nod,
                    // and to follow the bend to its end before dark water; the fly rod's line does that for it.
                    int painted = way != "fly" && p.name == "blank" && !shadow ? System.Array.FindIndex(dressed, m => m.name.StartsWith("blank")) : -1;
                    skin.sharedMesh = Skinned(source.GetComponent<MeshFilter>().sharedMesh, plan, $"{Art}rod_{way}_{source.name}.asset", rod.places, painted, plan.length - (way == "float" ? 0.55f : 0.25f)); // the float rod's 55 cm, as night and bottom rods have it (was 30)
                    if (painted >= 0) dressed = dressed.Append(looks["tip"]).ToArray();
                    (skin.bones, skin.rootBone, skin.sharedMaterials) = (p.name == "blank" ? rod.fat : rod.bones, root.transform, dressed);
                    skin.localBounds = new Bounds(new Vector3(0, 0, plan.length / 2), Vector3.one * plan.length * 1.6f);
                    (skin.quality, skin.updateWhenOffscreen) = (SkinQuality.Bone4, false);
                    // Near, a light copy casts the shadow; the guides, wires of half a millimetre, cast none.
                    skin.shadowCastingMode = shadow ? ShadowCastingMode.ShadowsOnly : name == "blank_far" ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    (shadow ? shadows : name == p.name ? skins : farSkins).Add(skin);
                }
                continue;
            }
            Renderer Draw(Transform on, Transform source, ShadowCastingMode shadow)
            {
                on.gameObject.AddComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
                var r = on.gameObject.AddComponent<MeshRenderer>();
                (r.sharedMaterials, r.shadowCastingMode) = (Dressed(source.GetComponent<Renderer>()), shadow);
                return r;
            }
            var light = model.Find(p.name + "_far");
            near.Add(Draw(t, from, ShadowCastingMode.Off));
            far.Add(Draw(New(p.name + "_far", t, default), light, ShadowCastingMode.On));
            shadows.Add(Draw(New(p.name + "_shadow_far", t, default), light, ShadowCastingMode.ShadowsOnly));
        }
        int Depth(Part p) => p.parent == "" ? 0 : 1 + Depth(plan.parts.First(q => q.name == p.parent));
        Transform At(string name) => made.GetValueOrDefault(name);
        (rod.hold, rod.foot, rod.crank, rod.knob, rod.rotor, rod.bail, rod.spool, rod.roller, rod.keeper) = (At("hold"), At("foot"), At("crank"), At("knob"), At("rotor"), At("bail"), At("spool") ?? At("crank"), At("roller"), At("keeper"));
        (rod.left, rod.tail, rod.fork) = (At("left"), At("tail"), At("fork"));
        rod.wound = At("wound");

        // A rod in its rest some steps away needs neither screws nor knurls.
        var lod = root.AddComponent<LODGroup>();
        lod.SetLODs(new[] { new LOD(0.16f, near.ToArray()), new LOD(0.004f, far.ToArray()) });
        lod.RecalculateBounds(); // by the grip and the reel; the blank goes with them
        lod.SetLODs(new[] { new LOD(0.16f, near.Concat(skins).Concat(shadows).ToArray()), new LOD(0.004f, far.Concat(farSkins).ToArray()) });
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Art}rod_{way}.prefab").GetComponent<RodModel>();
        int Count(List<Renderer> stiff, List<Renderer> bent) => (stiff.Sum(r => r.GetComponent<MeshFilter>().sharedMesh.triangles.Length) + bent.Sum(r => ((SkinnedMeshRenderer)r).sharedMesh.triangles.Length)) / 3;
        Debug.Log($"ROD {way}: {Count(near, skins)} triangles near, {Count(far, farSkins)} far");
        Object.DestroyImmediate(root);
        return prefab;
    }

    /// The straight mesh hung on the bones. Its second uv is the z each vertex is carried by: a guide goes as one piece.
    /// With `painted` a submesh's index, its triangles from `tipFrom` metres on go into a submesh of their own, at the end, for the pale tip.
    static Mesh Skinned(Mesh from, Plan plan, string path, float[] places, int painted = -1, float tipFrom = 0)
    {
        var mesh = Object.Instantiate(from);
        var by = new List<Vector2>();
        from.GetUVs(1, by);
        if (painted >= 0)
        {
            var all = mesh.GetTriangles(painted);
            var (keep, tip) = (new List<int>(), new List<int>());
            for (int i = 0; i < all.Length; i += 3) (by[all[i]].x + by[all[i + 1]].x + by[all[i + 2]].x > 3 * tipFrom ? tip : keep).AddRange(new[] { all[i], all[i + 1], all[i + 2] });
            mesh.subMeshCount += 1;
            mesh.SetTriangles(keep, painted);
            mesh.SetTriangles(tip, mesh.subMeshCount - 1);
        }
        mesh.boneWeights = by.Select(u =>
        {
            var (i, w) = RodModel.Carried(u.x, plan.free, plan.length);
            return new BoneWeight { boneIndex0 = i, boneIndex1 = i + 1, boneIndex2 = i + 2, boneIndex3 = i + 3, weight0 = w.x, weight1 = w.y, weight2 = w.z, weight3 = w.w };
        }).ToArray();
        mesh.bindposes = places.Select(z => Matrix4x4.Translate(new Vector3(0, 0, -z))).ToArray();
        mesh.uv2 = null;
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!old) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
        EditorUtility.CopySerialized(mesh, old);
        Object.DestroyImmediate(mesh);
        return old;
    }

    static Dictionary<string, Material> Looks(string way)
    {
        Material Lit(string name, Color colour, float metal, float smooth, float coat = 0, string d = null, string n = null, string m = null, float bump = 1)
        {
            string path = $"{Art}{name}.mat";
            var x = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!x) AssetDatabase.CreateAsset(x = new Material(Shader.Find("HDRP/Lit")), path);
            x.SetColor("_BaseColor", colour);
            x.SetFloat("_Metallic", metal); x.SetFloat("_Smoothness", smooth); x.SetFloat("_CoatMask", coat);
            if (d != null) x.SetTexture("_BaseColorMap", Picture(d, false, true));
            if (n != null) { x.SetTexture("_NormalMap", Picture(n, true, false)); x.SetFloat("_NormalScale", bump); }
            if (m != null) { x.SetTexture("_MaskMap", Picture(m, false, false)); x.SetFloat("_MetallicRemapMax", 1); x.SetFloat("_SmoothnessRemapMax", 1); x.SetFloat("_AORemapMin", 0.15f); }
            MirrorBuilder.AfterWater(x);
            return x;
        }
        // Each rod's own thread and bands, as whipped: bottle green and gold, black and copper, chestnut and silver. A shade lighter than the
        // blank, as filmed, so that a wrap marks every guide down to the tip over dark water and stones.
        var (thread, trim) = way switch { "float" => (new Color(0.18f, 0.38f, 0.27f), new Color(0.86f, 0.62f, 0.28f)), "lure" => (new Color(0.32f, 0.32f, 0.34f), new Color(0.75f, 0.36f, 0.2f)), _ => (new Color(0.62f, 0.36f, 0.15f), new Color(0.8f, 0.8f, 0.78f)) };
        var blank = way switch { "float" => new Color(0.75f, 0.85f, 0.82f), "lure" => Color.white, _ => new Color(1, 0.6f, 0.32f) };
        return new()
        {
            ["reel"] = Lit("reel_" + way, Color.white, 1, 1, 0, $"reel_{way}_d", $"reel_{way}_n", $"reel_{way}_m"), ["cork"] = Lit("cork", new Color(0.92f, 0.92f, 0.93f), 0, 1, 0, "cork_d", "cork_n", "cork_m"),
            // Under clear lacquer: the dark tube keeps one thin line of sky along its whole length, which is what shows it to its tip (at 0.62 it was lost over dark stones).
            ["blank"] = Lit("blank_" + way, blank, 0, 0.82f, 1, "carbon_d", "carbon_n"),
            // Off-white on the float rod, pale orange on the spinning rod, under the same lacquer; no texture, no light of its own.
            // The float rod's matt, to take the lantern's light from all sides rather than give back one streak of it (2026-12-30).
            ["tip"] = Lit("tip_" + way, way == "float" ? new Color(0.8f, 0.78f, 0.72f) : new Color(0.9f, 0.5f, 0.22f), 0, way == "float" ? 0.3f : 0.82f, way == "float" ? 0 : 1), ["thread"] = Lit("thread_" + way, thread, 0, 0.55f, 1, "thread_d", "thread_n", null, 0.5f), ["trim"] = Lit("trim_" + way, trim, 1, 0.8f, 1),
            // Polished stainless: the guides glint.
            ["frame"] = Lit("frame", new Color(0.56f, 0.56f, 0.58f), 1, 0.9f), ["insert"] = Lit("insert", new Color(0.18f, 0.18f, 0.2f), 0, 0.94f),
        };
    }

    static Texture2D Picture(string name, bool normal, bool colour)
    {
        string path = $"{Art}{name}.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        (importer.textureType, importer.sRGBTexture, importer.maxTextureSize, importer.anisoLevel, importer.alphaIsTransparency, importer.textureCompression)
            = (normal ? TextureImporterType.NormalMap : TextureImporterType.Default, colour, 4096, 8, false, TextureImporterCompression.CompressedHQ);
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
