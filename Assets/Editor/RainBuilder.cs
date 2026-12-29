using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

/// Rain and everything it wets. Call it last, after DayBuilder and SoundBuilder: it needs the sky, the camp, the hut and the trails.
public static class RainBuilder
{
    const string World = "Assets/World/rain_", Audio = "Assets/Audio/Rain/";

    public static void Add(GameObject player, Terrain ground)
    {
        HighCloud();
        Soakable();
        foreach (var name in new[] { "Lake", "Mirror pond" })
            if (GameObject.Find(name) is { } water) water.GetComponent<WaterSurface>().customMaterial = Skin("lake", AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/RainLake.shadergraph"));

        var root = new GameObject("Rain");
        var rain = root.AddComponent<Rain>();
        rain.ground = ground;
        rain.drops = Skin("drops", Shader.Find("WildCamping/Rain"));
        rain.veil = Skin("veil", Shader.Find("WildCamping/Veil"));
        rain.puddle = Mud();
        rain.puddles = Puddles(rain.puddle); // filled by Settle
        rain.puddles.transform.SetParent(root.transform);

        var sounds = root.AddComponent<RainSounds>();
        sounds.ground = ground;
        sounds.open = Clip("open"); sounds.leaves = Clip("leaves"); sounds.stone = Clip("stone"); sounds.water = Clip("water");
        sounds.tarp = Clip("tarp"); sounds.roof = Clip("roof"); sounds.drip = Clip("drip"); sounds.drops = SoundBuilder.Takes("Rain/drop");
        sounds.runnel = SoundBuilder.Clip("Stream/trickle");
        sounds.plinks = SoundBuilder.Takes("Rain/plink");
        sounds.thunder = Enumerable.Range(0, 5).Select(i => Clip("thunder_" + i)).ToArray();
        sounds.tent = GameObject.Find("camp_tarp").transform;
        if (GameObject.Find("Hut") is { } hut) sounds.hut = hut.transform;
        Debug.Log("RAIN ADDED");
    }

    static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Audio + name + ".wav") ?? throw new FileNotFoundException(Audio + name);

    static Material Skin(string name, Shader shader)
    {
        string path = World + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(shader), path);
        m.shader = shader;
        EditorUtility.SetDirty(m);
        return m;
    }

    /// A thin layer far above the heavy clouds, seen before and after them.
    static void HighCloud()
    {
        var profile = Object.FindAnyObjectByType<Wind>().GetComponent<Volume>().sharedProfile;
        profile.TryGet(out VisualEnvironment sky);
        sky.cloudType.Override(CloudSettings.GetUniqueID<CloudLayer>());
        if (!profile.TryGet(out CloudLayer layer))
        {
            layer = profile.Add<CloudLayer>();
            AssetDatabase.AddObjectToAsset(layer, profile);
        }
        layer.opacity.Override(0);
        layer.layerA.opacityR.Override(0);
        layer.layerA.opacityB.Override(1);
        layer.layerA.opacityA.Override(0.35f);
        layer.layerA.altitude.Override(8000);
        layer.layerA.thickness.Override(0.1f);
        layer.layerA.exposure.Override(0.7f);
        profile.TryGet(out ColorAdjustments colours);
        colours.colorFilter.overrideState = true;
        EditorUtility.SetDirty(colours);
        EditorUtility.SetDirty(layer);
        profile.TryGet(out VolumetricClouds clouds);
        clouds.densityMultiplier.overrideState = true;
        EditorUtility.SetDirty(clouds);
        EditorUtility.SetDirty(profile);
    }

    /// Rock, dead wood, the cliff, the hut and what stands around the camp darken and shine. The terrain reads _Wetness itself.
    internal static void Soakable()
    {
        var wet = Shader.Find("WildCamping/Wet");
        var dry = new[] { "far", "card", "twig", "page", "tackle", "wick", "flame", "glow", "glass", "spill", "blanket", "stove", "camp_bag", "camp_pillow", "camp_mat", "Ground", "Distant", "rain_" };
        int count = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/World" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m || m.shader.name is not ("HDRP/Lit" or "WildCamping/Wet") || m.GetFloat("_SurfaceType") != 0 || dry.Any(d => Path.GetFileName(path).Contains(d)) && !path.EndsWith("camp_blanket.mat")) continue; // the hut's blanket is dry, the one on the line is not
            m.shader = wet;
            EditorUtility.SetDirty(m);
            count++;
        }
        Debug.Log($"RAIN wets {count} materials");
    }

    // ---- puddles

    static Material Mud()
    {
        var m = Skin("puddle", Shader.Find("HDRP/Lit"));
        var (colour, mask) = Blots();
        m.SetTexture("_BaseColorMap", colour);
        m.SetTexture("_MaskMap", mask);
        m.SetColor("_BaseColor", new Color(0.12f, 0.095f, 0.058f, 0.8f)); // water brown with clay: at 0.02 it and its wet rim were black holes in the path once the sun came out
        m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", 1);
        m.SetFloat("_ReceivesSSRTransparent", 1);
        m.SetFloat("_EnableBlendModePreserveSpecularLighting", 0); // no shine where there is no water
        HDMaterial.SetSurfaceType(m, true);
        HDMaterial.ValidateMaterial(m);
        return m;
    }

    /// Three puddles and the print of a boot on one sheet. Alpha is 1 where water stands and half on the soaked earth round it; the mask holds how much sky it mirrors (green) and how smooth it lies (alpha).
    static (Texture2D, Texture2D) Blots()
    {
        const int n = 512, half = n / 2;
        Texture2D Sheet(string name, bool colour, Func<float, float, Color> of)
        {
            string path = World + name + ".png";
            if (!File.Exists(path))
            {
                var sheet = new Texture2D(n, n, TextureFormat.RGBA32, false);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        int which = x / half + y / half * 2;
                        float u = (x % half + 0.5f) / half * 2 - 1, v = (y % half + 0.5f) / half * 2 - 1, fine = Mathf.PerlinNoise(u * 6 + which * 5.1f + 50, v * 6 + 50) - 0.5f;
                        float deep = 0.62f - Mathf.Sqrt(u * u + v * v) + (Mathf.PerlinNoise(u * 1.9f + which * 9.3f + 20, v * 1.9f + 20) - 0.5f) * 0.55f;
                        if (which == 3) deep = 0.3f * Mathf.Max(1 - new Vector2(u / 0.3f, (v - 0.24f) / 0.46f).magnitude, 1 - new Vector2(u / 0.23f, (v + 0.52f) / 0.25f).magnitude); // sole and heel
                        deep += fine * 0.22f;
                        float rim = Mathf.Clamp01((1 - Mathf.Max(Mathf.Abs(u), Mathf.Abs(v))) * 6), water = Mathf.SmoothStep(0, 1, deep / 0.07f) * rim;
                        sheet.SetPixel(x, y, of(water, Mathf.SmoothStep(0, 1, (deep + 0.24f) / 0.22f) * rim));
                    }
                File.WriteAllBytes(path, sheet.EncodeToPNG());
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                (importer.wrapMode, importer.sRGBTexture, importer.alphaIsTransparency) = (TextureWrapMode.Clamp, colour, colour);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        return (Sheet("puddles_d", true, (water, damp) => new Color(1, 1, 1, Mathf.Max(water, 0.5f * damp))), Sheet("puddles_m", false, (water, _) => new Color(0, Mathf.Lerp(0.3f, 0.7f, water), 0, Mathf.Lerp(0.3f, 0.97f, water))));
    }

    static Renderer Puddles(Material skin)
    {
        var r = new GameObject("Puddles", typeof(MeshFilter), typeof(MeshRenderer)).GetComponent<MeshRenderer>();
        r.sharedMaterial = skin;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.enabled = false; // Rain.Pool fills them: left on, pictures taken without playing showed them on dry days
        return r;
    }

    /// Water stands where feet have worn soil hollow: in the lowest places of the ways, from which it can run off to no side, and in the prints before and behind them. Shingle drains.
    /// After hours of rain it stands in the ruts too, wherever the way is level, in puddles some hand's breadths wide.
    /// Call last: builders after this one still move the ground and the ways.
    public static void Settle(Terrain ground)
    {
        var rng = new System.Random(31);
        float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
        var ways = Object.FindObjectsByType<MeshFilter>().Where(f => f.name == "path" && f.transform.parent.name.StartsWith("Path ")).ToArray();
        var solid = ways.Select(f => { var c = f.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = f.sharedMesh; return c; }).ToArray();
        Physics.SyncTransforms();
        float Top(Vector3 p)
        {
            p.y = ground.SampleHeight(p) + ground.transform.position.y;
            foreach (var c in solid)
                if (c.bounds.min.x < p.x && c.bounds.max.x > p.x && c.bounds.min.z < p.z && c.bounds.max.z > p.z && c.Raycast(new Ray(p + Vector3.up, Vector3.down), out var hit, 1.2f)) p.y = Mathf.Max(p.y, hit.point.y);
            return p.y;
        }
        var found = new List<(float deep, Vector3 at, Vector3 along)>();
        foreach (var f in ways)
        {
            var (v, c) = (f.sharedMesh.vertices, f.sharedMesh.colors);
            for (int i = 10; i < v.Length - 7; i += 7)
            {
                if (c[i].g > 0.25f || v[i].y < 1.7f || c[i].b > 0.1f) continue;
                Vector3 along = Vector3.ProjectOnPlane(v[i + 7] - v[i - 7], Vector3.up).normalized, side = new(along.z, 0, -along.x);
                var at = new[] { -0.3f, 0, 0.3f }.Select(o => v[i] + side * o).Select(p => new Vector3(p.x, Top(p), p.z)).OrderBy(p => p.y).First();
                float Rise(Vector3 way) => new[] { 0.5f, 0.9f, 1.4f, 2, 3 }.Max(m => Top(at + way * m)) - at.y;
                float deep = Mathf.Min(Mathf.Min(Rise(along), Rise(-along)), Mathf.Min(Rise(side), Rise(-side)));
                if (deep > 0.008f) found.Add((deep, at, along));
                else if (new[] { along * 0.8f, along * -0.8f, side * 0.45f, side * -0.45f }.All(o => Mathf.Abs(Top(at + o) - at.y) < 0.03f)) found.Add((R(0, 0.004f), at, along)); // a rut
            }
        }
        var points = new List<Vector3>(); var uvs = new List<Vector2>(); var faces = new List<int>();
        // Level where water stands, and beyond on the ground.
        void Lay(Vector3 at, Vector3 along, float half, float wide, int cell, float level, int n)
        {
            int first = points.Count;
            var side = new Vector3(along.z, 0, -along.x);
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float s = i / (n - 1f), t = j / (n - 1f);
                    var p = at + side * ((s * 2 - 1) * wide) + along * ((t * 2 - 1) * half);
                    p.y = Mathf.Max(Top(p) + 0.012f, level);
                    points.Add(p);
                    uvs.Add((new Vector2(cell % 2, cell / 2) + new Vector2(s, t)) * 0.5f);
                    if (i == 0 || j == 0) continue;
                    int k = first + j * n + i;
                    faces.AddRange(new[] { k - n - 1, k - 1, k, k - n - 1, k, k - n });
                }
        }
        var put = new List<Vector3>();
        int prints = 0;
        foreach (var (deep, at, along) in found.OrderByDescending(f => f.deep))
        {
            bool rut = deep < 0.008f;
            if (put.Count == 140) break;
            if (put.Any(p => (p - at).sqrMagnitude < (rut ? 4 * 4 : 8 * 8))) continue;
            var side = new Vector3(along.z, 0, -along.x);
            float level = at.y + 0.012f + Mathf.Min(deep * 0.9f, 0.05f);
            float Reach(Vector3 way) { float m = 0.1f; while (m < 1.3f && Top(at + way * m) + 0.012f < level) m += 0.1f; return m; }
            float ahead = Reach(along), back = Reach(-along), right = Reach(side), left = Reach(-side), half = (ahead + back) / 2, wide = (right + left) / 2;
            if (rut)
            {
                float large = R(0.25f, 0.6f);
                put.Add(at);
                Lay(at + side * R(-0.15f, 0.15f), along, large * 1.5f, large * R(0.45f, 0.75f) * 1.5f, rng.Next(3), at.y + 0.015f, 7);
                continue;
            }
            if (half + wide < 0.5f) continue;
            put.Add(at);
            Lay(at + along * ((ahead - back) / 2) + side * ((right - left) / 2), along, half * 1.5f, wide * 1.5f, rng.Next(3), level, 9); // the blot fills two thirds of its cell
            foreach (int way in new[] { -1, 1 })
                for (int k = rng.Next(2, 6); k > 0; k--)
                {
                    var p = at + along * (way * ((way > 0 ? ahead : back) + 0.68f * k + R(-0.06f, 0.06f))) + side * ((k % 2 * 2 - 1) * 0.13f + R(-0.04f, 0.04f));
                    if (Mathf.Abs(Top(p + along * 0.5f) - Top(p - along * 0.5f)) > 0.08f) continue; // on a slope it runs out of them
                    Lay(p, Quaternion.Euler(0, R(-9, 9) + (k % 2 * 2 - 1) * 6, 0) * along * (R(0, 1) < 0.7f ? 1 : -1), 0.17f, 0.17f, 3, 0, 3);
                    prints++;
                }
        }
        foreach (var c in solid) Object.DestroyImmediate(c);
        var mesh = new Mesh { name = "Puddles" };
        mesh.SetVertices(points);
        mesh.SetNormals(Enumerable.Repeat(Vector3.up, points.Count).ToList());
        mesh.SetTangents(Enumerable.Repeat(new Vector4(1, 0, 0, -1), points.Count).ToList());
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(faces, 0);
        AssetDatabase.CreateAsset(mesh, World + "puddles.asset");
        Object.FindAnyObjectByType<Rain>().puddles.GetComponent<MeshFilter>().sharedMesh = mesh;
        Debug.Log($"RAIN fills {put.Count} of {found.Count} hollows and ruts and {prints} prints, {faces.Count / 3} faces: {string.Join(" ", put.Select(p => $"{p.x:0},{p.z:0}"))}");
    }

    // ---- trying it out

    static void Test()
    {
        foreach (var type in AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "WildCamping.Tests").GetTypes().Where(t => t.Name is "WeatherTests" or "CookingTests"))
            foreach (var m in type.GetMethods().Where(m => m.GetCustomAttributes().Any(a => a.GetType().Name == "TestAttribute")))
                try { m.Invoke(Activator.CreateInstance(type), null); Debug.Log("RAINTEST ok " + m.Name); }
                catch (Exception e) { Debug.Log($"RAINTEST FAIL {m.Name} {e.InnerException?.Message.Replace('\n', ' ')}"); }
    }

    /// A player with rain in it for Tools/check_rain.sh. The lake scene itself is not changed.
    public static void BuildCheck()
    {
        Test();
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        if (!GameObject.Find("Mirror pond") || !Object.FindAnyObjectByType<Day>()) WorldBuilder.Build(); // the saved scene is older than its builders
        Add(GameObject.Find("Player"), GameObject.Find("Ground").GetComponent<Terrain>());
        Settle(GameObject.Find("Ground").GetComponent<Terrain>());
        const string scene = "Assets/Scenes/RainCheck.unity";
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), scene, true);
        AssetDatabase.SaveAssets();
        PlayerSettings.runInBackground = true;
        PlayerSettings.enableFrameTimingStats = true;
        var result = BuildPipeline.BuildPlayer(new[] { scene }, "Builds/RainCheck.app", BuildTarget.StandaloneOSX, BuildOptions.None).summary;
        AssetDatabase.DeleteAsset(scene);
        Debug.Log(result.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? "RAIN PLAYER BUILT" : "PLAYER FAILED");
    }
}
