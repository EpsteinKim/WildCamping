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
        skin.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Ground/rock_d.jpg"));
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
        stone.fillets = new[] { 1, 0.64f, 0.32f }.Select((left, i) => Keep(Fillet(left), "fillet_" + i)).ToArray();
        Material Meat(string name, bool white)
        {
            var skin = CampBuilder.Skin(name, null, Color.white, 0.5f, heat: "_ROASTED");
            skin.SetTexture("_BaseColorMap", Flesh(white));
            return skin;
        }
        (stone.fillet, stone.whiteFillet) = (Meat("fillet", false), Meat("fillet_white", true));
        var sounds = new GameObject("Stone sounds").AddComponent<StoneSounds>();
        (sounds.stone, sounds.camper) = (stone, player.GetComponent<Camper>());
        (sounds.wet, sounds.fat, sounds.dance, sounds.rain) = (SoundBuilder.Clip("Camp/fry_wet"), SoundBuilder.Clip("Camp/fry_fat"), SoundBuilder.Clip("Camp/dance"), SoundBuilder.Clip("Rain/stone"));
        (sounds.peels, sounds.pops) = (SoundBuilder.Takes("Camp/peel"), SoundBuilder.Takes("Camp/pop"));
        stone.thuds = SoundBuilder.Takes("Steps/rock");
        stone.scrapes = SoundBuilder.Takes("Steps/cliff");
        stone.pats = SoundBuilder.Takes("Camp/lay");
        stone.bites = SoundBuilder.Takes("Camp/bite");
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

    /// A fillet of 15 cm in the manner of the fish meshes: along z with the tail end at -z, the flanks to both sides of x. The skin is on the right one. `left` is the share that is not eaten yet.
    static Mesh Fillet(float left)
    {
        const int along = 26, across = 9;
        const float length = 0.15f;
        var points = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        float Half(float z)
        {
            float u = z / length + 0.5f; // 0 tail, 1 head
            return Mathf.Max(0.0005f, 0.031f * Mathf.Pow(Mathf.Clamp01(Mathf.Min(u / 0.07f, (1 - u) / 0.09f)), 0.45f) * Mathf.Lerp(0.66f, 1, Mathf.SmoothStep(0, 1, u * 1.5f)));
        }
        float End(float y) => left == 1 ? length / 2 : length * (left - 0.5f) - 0.006f * Mathf.Abs(Mathf.Sin(y * 190)) + 0.005f * Noise(y * 90, 3) - y * y * 5;
        Vector3 At(int i, int j, int side)
        {
            float v = j / (across - 1f) * 2 - 1, z = -length / 2, y = 0;
            for (int k = 0; k < 2; k++) { z = Mathf.Lerp(-length / 2, End(y), i / (float)along); y = v * Half(z); }
            float dome = Mathf.Pow(Mathf.Max(0, 1 - v * v), 0.4f) * Mathf.Min(1, Half(z) / 0.018f);
            // Thicker along the back; the flakes lift a little.
            return new Vector3(side < 0 ? -0.0125f * dome * (1 + 0.18f * v) - 0.0005f * Mathf.Sin(z * 520 + Mathf.Abs(v) * 5) * dome : 0.0055f * dome, y, z);
        }
        foreach (int side in new[] { -1, 1 })
        {
            int first = points.Count;
            for (int i = 0; i <= along; i++)
                for (int j = 0; j < across; j++)
                {
                    var p = At(i, j, side);
                    points.Add(p);
                    uvs.Add(new Vector2(p.z / length + 0.5f, Mathf.Lerp(0.02f, 0.48f, p.y / 0.064f + 0.5f) + (side > 0 ? 0.5f : 0)));
                }
            for (int i = 0; i < along; i++)
                for (int j = 0; j < across - 1; j++)
                {
                    int k = first + i * across + j;
                    tris.AddRange(side < 0 ? new[] { k, k + across, k + 1, k + 1, k + across, k + across + 1 } : new[] { k, k + 1, k + across, k + 1, k + across + 1, k + across });
                }
        }
        // The bitten end shows flesh.
        if (left < 1)
            for (int j = 0; j < across; j++)
                foreach (int side in new[] { -1, 1 })
                {
                    points.Add(At(along, j, side));
                    uvs.Add(new Vector2(left, Mathf.Lerp(0.02f, 0.48f, j / (across - 1f))));
                    if (j > 0 && side > 0) { int k = points.Count - 4; tris.AddRange(new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3 }); }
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

    /// Below the flesh of a trout with its flakes, above the skin.
    static Texture2D Flesh(bool white)
    {
        const int w = 512, h = 256;
        var picture = new Texture2D(w, h, TextureFormat.RGBA32, true);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w, v = (y % (h / 2)) / (h / 2f) * 2 - 1, grain = Noise(x * 0.21f, y * 0.21f);
                Color c;
                if (y < h / 2)
                {
                    float flake = Mathf.Abs(Mathf.Repeat(u * 17 - Mathf.Abs(v) * 1.6f + 0.5f * Noise(u * 9, v * 2), 1) - 0.5f) * 2;
                    c = Color.Lerp(white ? new Color(0.84f, 0.76f, 0.68f) : new Color(0.86f, 0.5f, 0.36f), white ? new Color(0.95f, 0.9f, 0.85f) : new Color(0.96f, 0.76f, 0.63f), Mathf.SmoothStep(0, 1, (flake - 0.82f) / 0.18f) * 0.75f + Mathf.Exp(-v * v * 900) * 0.5f);
                    c *= 1 + 0.16f * grain;
                }
                else
                {
                    c = Color.Lerp(new Color(0.72f, 0.71f, 0.66f), new Color(0.3f, 0.31f, 0.24f), Mathf.SmoothStep(0, 1, (v + 0.2f) / 0.9f));
                    if (v > -0.2f && Noise(x * 0.16f, y * 0.16f + 30) > 0.23f) c *= 0.45f;
                    c *= 1 + 0.25f * grain;
                }
                c.a = 1;
                picture.SetPixel(x, y, c);
            }
        picture.Apply();
        picture.anisoLevel = 4;
        return Keep(picture, white ? "flesh_white" : "flesh");
    }
}
