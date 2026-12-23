using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

/// The flat stone for cooking at the camp's fire. Call it after CampLifeBuilder and BodyBuilder.
public static class StoneBuilder
{
    const string World = "Assets/World/stone_";
    const float Bearing = 250, Away = 0.45f; // between the ends of the crossed logs, clear of the pot's crane and the seat
    const float Aside = 205, Lean = 33;      // where it waits, its edge up on the ring

    public static void Add(GameObject player, Terrain ground)
    {
        var camp = CampBuilder.camp = GameObject.Find("Camp").transform;
        CampBuilder.land = ground;
        var hearth = CampBuilder.hearth = camp.position;
        var fire = camp.GetComponentInChildren<Campfire>();
        var ring = fire.GetComponentsInChildren<MeshFilter>().Where(m => Named(m.transform, "rock_", fire.transform))
            .SelectMany(m => m.sharedMesh.vertices.Select(m.transform.TransformPoint)).ToArray();

        var slab = new GameObject("Flat stone").transform;
        slab.SetParent(camp);
        var skin = CampBuilder.Asset("slab", "HDRP/Lit");
        // A river stone that has stood by the fire and had fish on it: sooted, darkest on the edge the flames lick (+z, towards the hearth, leaning
        // or laid), greased brown where the fish lies; not the pale rock of the ground (it stood like chalk). Over the same UV, offset half a tile.
        skin.SetTexture("_BaseColorMap", Sooted(AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Ground/rock_d.jpg")));
        skin.SetTextureOffset("_BaseColorMap", new Vector2(0.5f, 0.5f));
        skin.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Ground/rock_n.jpg"));
        skin.SetFloat("_NormalScale", 0.7f);
        HDMaterial.ValidateMaterial(skin);
        var lods = new List<LOD>();
        foreach (var (around, rings, until) in new[] { (72, 12, 0.12f), (24, 3, 0.012f) })
        {
            var look = new GameObject("Look " + around, typeof(MeshFilter), typeof(MeshRenderer));
            look.transform.SetParent(slab, false);
            look.GetComponent<MeshFilter>().sharedMesh = Keep(Slab(around, rings), "slab_" + around);
            look.GetComponent<MeshRenderer>().sharedMaterial = skin;
            lods.Add(new LOD(until, new Renderer[] { look.GetComponent<MeshRenderer>() }));
        }
        slab.gameObject.AddComponent<LODGroup>().SetLODs(lods.ToArray());
        var solid = slab.gameObject.AddComponent<BoxCollider>();
        (solid.center, solid.size) = (Vector3.down * HotStone.Thick / 2, new Vector3(HotStone.Wide * 0.94f, HotStone.Thick, HotStone.Deep * 0.94f));

        // Level over the ring: on its highest stone there, and on two smaller ones set into the ashes at the same height.
        var way = Quaternion.Euler(0, Bearing, 0) * Vector3.forward;
        var level = Quaternion.LookRotation(-way);
        var at = hearth + way * Away;
        float top = ring.Where(v => Over(v, at, level)).Max(v => v.y);
        var laid = new Pose(new Vector3(at.x, top + HotStone.Thick - 0.002f, at.z), level);
        foreach (int side in new[] { -1, 1 })
        {
            var rock = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/World/rock_{(side < 0 ? 9 : 2)}_look.prefab"))).transform;
            rock.SetParent(camp);
            rock.name = "Stone in the ashes";
            var foot = CampBuilder.OnGround(at + level * new Vector3(side * 0.185f, 0, 0.1f));
            var mesh = rock.GetComponentInChildren<MeshFilter>();
            var size = mesh.sharedMesh.bounds.size;
            float flat = 0.13f / Mathf.Max(size.x, size.z);
            rock.localScale = new Vector3(flat, (top - foot.y + 0.04f) / size.y, flat);
            rock.SetPositionAndRotation(foot, Quaternion.Euler(0, 70 * side, 0));
            rock.position += Vector3.up * (top - mesh.sharedMesh.vertices.Max(v => mesh.transform.TransformPoint(v).y));
        }

        // Until then it leans on the outside of the ring: the near edge on the ground, as close as the ring lets it.
        way = Quaternion.Euler(0, Aside, 0) * Vector3.forward;
        var leaning = Quaternion.LookRotation(-way) * Quaternion.Euler(-Lean, 0, 0);
        var lies = Vector3.zero;
        float away = 0.6f;
        for (; away < 1.1f; away += 0.01f)
        {
            lies = hearth + way * away;
            // The lowest edge touches the ground.
            float rise = float.MinValue;
            for (int i = -2; i <= 2; i++) { var edge = lies + leaning * new Vector3(i * 0.11f, -HotStone.Thick, -HotStone.Deep / 2 + 0.02f); rise = Mathf.Max(rise, CampBuilder.OnGround(edge).y - edge.y); }
            lies.y += rise - 0.006f;
            if (!ring.Any(v => { var p = Quaternion.Inverse(leaning) * (v - lies); return Mathf.Abs(p.x) < HotStone.Wide / 2 && Mathf.Abs(p.z) < HotStone.Deep / 2 && p.y > -HotStone.Thick + 0.003f; })) break;
        }
        slab.SetPositionAndRotation(lies, leaning);

        // Coals raked under it.
        var embers = ((GameObject)PrefabUtility.InstantiatePrefab(CampBuilder.Model("coals"))).transform;
        embers.SetParent(camp);
        embers.name = "Coals under the stone";
        Object.DestroyImmediate(embers.GetComponent<Collider>());
        var heap = embers.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.size;
        var under = CampBuilder.OnGround(at + level * new Vector3(0, 0, 0.1f));
        embers.localScale = new Vector3(0.34f / heap.x, 0.8f, 0.3f / heap.z);
        embers.SetPositionAndRotation(under + Vector3.up * 0.004f, CampBuilder.Tilt(under, 40, 1));
        fire.bed = fire.bed.Concat(embers.GetComponentsInChildren<Renderer>()).ToArray();
        embers.gameObject.SetActive(false);

        var stone = player.AddComponent<HotStone>();
        (stone.slab, stone.laid, stone.embers) = (slab, laid, embers.gameObject);
        stone.steam = CampBuilder.Particles("Stone steam", camp, 1.9f, 0.5f, 0.05f, 0.3f, 0.09f);
        FoodBuilder.Add(stone, player.GetComponent<Kettle>() ? player.GetComponent<Kettle>().pot : null);
        var sounds = new GameObject("Stone sounds").AddComponent<StoneSounds>();
        (sounds.stone, sounds.camper) = (stone, player.GetComponent<Camper>());
        (sounds.wet, sounds.fat, sounds.dance, sounds.rain) = (SoundBuilder.Clip("Camp/fry_wet"), SoundBuilder.Clip("Camp/fry_fat"), SoundBuilder.Clip("Camp/dance"), SoundBuilder.Clip("Rain/stone"));
        (sounds.peels, sounds.pops) = (SoundBuilder.Takes("Camp/peel"), SoundBuilder.Takes("Camp/pop"));
        stone.thuds = SoundBuilder.Takes("Steps/rock");
        stone.scrapes = SoundBuilder.Takes("Steps/cliff");
        stone.pats = SoundBuilder.Takes("Camp/lay");
        stone.bites = SoundBuilder.Takes("Camp/bite");
        CampBuilder.Soot(); // the ring is measured above as it was laid
        AssetDatabase.SaveAssets();
        Debug.Log($"STONE ADDED {top - CampBuilder.OnGround(at).y:0.000} m over the ground, coals {heap}, waits {away:0.00} m away");
    }

    static bool Named(Transform t, string start, Transform until)
    {
        for (; t && t != until; t = t.parent) if (t.name.StartsWith(start)) return true;
        return false;
    }

    static bool Over(Vector3 v, Vector3 at, Quaternion level)
    {
        var p = Quaternion.Inverse(level) * (v - at);
        return Mathf.Abs(p.x) < HotStone.Wide * 0.42f && Mathf.Abs(p.z) < HotStone.Deep * 0.42f;
    }

    static Texture2D Sooted(Texture2D rock)
    {
        const int size = 512;
        var rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(rock, rt, Vector2.one, new Vector2(0.5f, 0.5f)); // the tile as the UV saw it, shifted half a tile so that the slab sits in [0, 1]
        var read = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
        RenderTexture.active = rt; read.ReadPixels(new Rect(0, 0, size, size), 0, 0); RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(rt);
        var px = read.GetPixels();
        Object.DestroyImmediate(read);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float lx = ((x + 0.5f) / size - 0.5f) / 1.6f, lz = ((y + 0.5f) / size - 0.5f) / 1.6f; // metres on the slab (its UV is 1.6 a metre)
                float n = Mathf.PerlinNoise(lx * 18 + 3.1f, lz * 18 + 7.7f), fine = Mathf.PerlinNoise(lx * 70, lz * 70);
                float soot = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-0.02f, 0.17f, lz + 0.05f * (n - 0.5f))) * (0.75f + 0.25f * fine);
                float grease = Mathf.SmoothStep(0, 1, 1 - Mathf.Clamp01(Mathf.Pow(lx / 0.21f, 2) + Mathf.Pow(lz / 0.14f, 2))) * (0.6f + 0.4f * n);
                var c = px[y * size + x] * 0.72f;
                c *= Color.Lerp(Color.white, new Color(0.30f, 0.28f, 0.27f), soot * 0.85f);
                c *= Color.Lerp(Color.white, new Color(0.72f, 0.64f, 0.54f), grease);
                c.a = 1;
                px[y * size + x] = c;
            }
        var made = new Texture2D(size, size, TextureFormat.RGBA32, true, false) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
        made.SetPixels(px);
        made.Apply();
        EditorUtility.CompressTexture(made, TextureFormat.DXT1, TextureCompressionQuality.Best);
        return Keep(made, "slab_sooted");
    }

    static T Keep<T>(T made, string name) where T : Object
    {
        string path = World + name + ".asset";
        var old = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!old) { AssetDatabase.CreateAsset(made, path); return made; }
        EditorUtility.CopySerialized(made, old);
        old.name = name;
        return old;
    }

    static float Noise(float x, float y) => Mathf.PerlinNoise(x + 50.3f, y + 81.7f) - 0.5f;

    /// Split slate from the shore: an uneven outline, a top that is flat to a millimetre, broken edges.
    static Mesh Slab(int around, int rings)
    {
        var points = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        // From the middle of the top to its rim, down the side, and in again to the middle of the bottom.
        var profile = new List<(float out_, float y)>();
        for (int i = 0; i <= rings; i++) profile.Add((0.95f * i / rings, 0));
        profile.AddRange(new[] { (0.985f, -0.005f), (1f, -0.014f), (0.99f, -0.027f), (1.005f, -0.037f), (0.96f, -HotStone.Thick), (0.5f, -HotStone.Thick), (0f, -HotStone.Thick) });
        for (int j = 0; j < profile.Count; j++)
            for (int i = 0; i <= around; i++)
            {
                float a = i % around * Mathf.PI * 2 / around, c = Mathf.Cos(a), s = Mathf.Sin(a);
                float box = 1 / Mathf.Pow(Mathf.Pow(Mathf.Abs(c), 3.6f) + Mathf.Pow(Mathf.Abs(s), 3.6f), 1 / 3.6f);
                float rim = box * (1 + 0.1f * Noise(c * 1.9f, s * 1.9f) + 0.05f * Noise(c * 6, s * 6) - 0.03f);
                var (far, y) = profile[j];
                float x = c * rim * far * HotStone.Wide / 2, z = s * rim * far * HotStone.Deep / 2;
                bool side = j > rings && j < profile.Count - 3;
                if (side) { float chip = 1 + 0.035f * Noise(a * 4 + j * 3, j * 1.7f); x *= chip; z *= chip; }
                y += side ? 0.004f * Noise(a * 5, j) : j <= rings ? 0.0012f * Noise(x * 22, z * 22) - 0.003f * Mathf.Pow(far / 0.95f, 8) : 0;
                points.Add(new Vector3(x, y, z));
                uvs.Add(new Vector2(x + (side ? y * c : 0), z + (side ? y * s : 0)) * 1.6f);
            }
        int row = around + 1;
        for (int j = 0; j + 1 < profile.Count; j++)
            for (int i = 0; i < around; i++)
            {
                int k = j * row + i;
                tris.AddRange(new[] { k, k + row + 1, k + row, k, k + 1, k + row + 1 });
            }
        return Finish(points, uvs, tris);
    }

    static Mesh Finish(List<Vector3> points, List<Vector2> uvs, List<int> tris)
    {
        var mesh = new Mesh();
        mesh.SetVertices(points);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }
}
