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
            GameObject.Find(name).GetComponent<WaterSurface>().customMaterial = Skin("lake", AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/RainLake.shadergraph"));

        var root = new GameObject("Rain");
        var rain = root.AddComponent<Rain>();
        rain.ground = ground;
        rain.drops = Skin("drops", Shader.Find("WildCamping/Rain"));
        rain.veil = Skin("veil", Shader.Find("WildCamping/Veil"));
        rain.puddle = Mud();
        rain.puddles = Puddles(ground, rain.puddle, player.transform.position);
        rain.puddles.transform.SetParent(root.transform);

        var sounds = root.AddComponent<RainSounds>();
        sounds.ground = ground;
        sounds.open = Clip("open"); sounds.leaves = Clip("leaves"); sounds.stone = Clip("stone"); sounds.water = Clip("water");
        sounds.tarp = Clip("tarp"); sounds.roof = Clip("roof"); sounds.drip = Clip("drip"); sounds.drops = SoundBuilder.Takes("Rain/drop");
        sounds.runnel = SoundBuilder.Clip("Stream/trickle");
        sounds.plinks = SoundBuilder.Takes("Rain/plink");
        sounds.thunder = Enumerable.Range(0, 5).Select(i => Clip("thunder_" + i)).ToArray();
        sounds.tent = GameObject.Find("camp_tarp").transform;
        sounds.hut = GameObject.Find("Hut").transform;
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
    static void Soakable()
    {
        var wet = Shader.Find("WildCamping/Wet");
        var dry = new[] { "far", "card", "twig", "page", "tackle", "wick", "flame", "glow", "glass", "spill", "blanket", "stove", "camp_bag", "camp_pillow", "camp_mat", "Ground", "Distant", "rain_" };
        int count = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/World" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m || m.shader.name is not ("HDRP/Lit" or "WildCamping/Wet") || m.GetFloat("_SurfaceType") != 0 || dry.Any(d => Path.GetFileName(path).Contains(d))) continue;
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
        m.SetTexture("_BaseColorMap", Blots());
        m.SetColor("_BaseColor", new Color(0.03f, 0.026f, 0.02f, 0.85f));
        m.SetFloat("_Smoothness", 0.97f);
        m.SetFloat("_ReceivesSSRTransparent", 1);
        m.SetFloat("_EnableBlendModePreserveSpecularLighting", 0); // no shine where there is no water
        HDMaterial.SetSurfaceType(m, true);
        HDMaterial.ValidateMaterial(m);
        return m;
    }

    /// Four puddle shapes on one sheet; alpha is where the water stands.
    static Texture2D Blots()
    {
        const string path = World + "blots.png";
        if (!File.Exists(path))
        {
            const int n = 512, half = n / 2;
            var sheet = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int which = x / half + y / half * 2;
                    float u = (x % half + 0.5f) / half * 2 - 1, v = (y % half + 0.5f) / half * 2 - 1;
                    float deep = 0.62f - Mathf.Sqrt(u * u + v * v * 1.3f);
                    deep += (Mathf.PerlinNoise(u * 1.9f + which * 9.3f + 20, v * 1.9f + 20) - 0.5f) * 0.75f + (Mathf.PerlinNoise(u * 6 + which * 5.1f + 50, v * 6 + 50) - 0.5f) * 0.22f;
                    deep *= Mathf.Clamp01((1 - Mathf.Max(Mathf.Abs(u), Mathf.Abs(v))) * 8);
                    sheet.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, deep / 0.14f)));
                }
            File.WriteAllBytes(path, sheet.EncodeToPNG());
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// The puddles lay on the ground as it was before GroundBuilder.Refine and before the brook was cut: one hung 40 cm over the way to the falls.
    /// Call last. What is no level place any more goes under the ground.
    public static void Settle(Terrain ground)
    {
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(World + "puddles.asset");
        var points = mesh.vertices;
        int gone = 0, smaller = 0;
        for (int first = 0; first < points.Length; first += Wide * Wide)
        {
            // Water stands level: where the ground falls more than a hand's breadth across it, only a smaller one stays, or none.
            var lies = points.Skip(first).Take(Wide * Wide).ToArray();
            var middle = lies[Wide * Wide / 2];
            float low = 0, top = 1, share = 1;
            for (; top - low > 0.07f && share > 0.35f; share *= 0.8f)
            {
                (low, top) = (float.MaxValue, float.MinValue);
                for (int i = 0; i < lies.Length; i++)
                {
                    var p = Vector3.Lerp(middle, lies[i], share);
                    p.y = ground.SampleHeight(p) + ground.transform.position.y + 0.02f;
                    points[first + i] = p;
                    (low, top) = (Mathf.Min(low, p.y), Mathf.Max(top, p.y));
                }
            }
            if (top - low <= 0.07f) { if (share < 0.8f) smaller++; continue; }
            gone++;
            for (int i = first; i < first + Wide * Wide; i++) points[i].y = low - 1;
        }
        mesh.vertices = points;
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        var left = Enumerable.Range(0, points.Length / (Wide * Wide)).Select(k => points[k * Wide * Wide + Wide * Wide / 2]).Where(p => p.y > ground.SampleHeight(p) + ground.transform.position.y - 0.5f).ToArray();
        Debug.Log($"RAIN settled {left.Length} puddles, {smaller} of them made smaller, {gone} gone: {string.Join(" ", left.Select(p => $"{p.x:0},{p.z:0}"))}");
    }

    const int Wide = 5; // points along each side of a puddle

    /// In hollows of the trodden ground: where the trails are painted, nearly level, and lower than a few steps around.
    static Renderer Puddles(Terrain ground, Material skin, Vector3 camp)
    {
        var data = ground.terrainData;
        var origin = ground.transform.position;
        int res = data.alphamapResolution;
        var paint = data.GetAlphamaps(0, 0, res, res);
        float cell = data.size.x / res;
        var found = new List<(float deep, Vector3 at)>();
        for (int z = 4; z < res - 4; z++)
            for (int x = 4; x < res - 4; x++)
            {
                if (paint[z, x, 3] < 0.3f) continue;
                float u = (x + 0.5f) / res, v = (z + 0.5f) / res, y = data.GetInterpolatedHeight(u, v) + origin.y;
                var at = new Vector3(origin.x + u * data.size.x, y, origin.z + v * data.size.z);
                if (y < 1.7f || data.GetSteepness(u, v) > 8 || new Vector2(at.x - Sites.Pond.x, at.z - Sites.Pond.y).magnitude < 45) continue;
                float around = 0;
                for (int i = 0; i < 8; i++)
                {
                    var off = Quaternion.Euler(0, i * 45, 0) * Vector3.forward * 3.5f;
                    around += (data.GetInterpolatedHeight(u + off.x / data.size.x, v + off.z / data.size.z) + origin.y) / 8;
                }
                found.Add((around - y, at));
            }
        var rng = new System.Random(31);
        var put = new List<Vector3>();
        foreach (var (deep, at) in found.OrderByDescending(f => f.deep))
        {
            if (put.Count == 260 || deep < 0.002f) break;
            if (put.Any(p => (p - at).sqrMagnitude < 7 * 7)) continue;
            put.Add(at);
        }
        // One mesh for all: sheets that lie on the ground but mirror like level water.
        var points = new List<Vector3>(); var uvs = new List<Vector2>(); var faces = new List<int>();
        foreach (var at in put)
        {
            float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
            float size = R(1.1f, 2), narrow = size * R(0.65f, 1);
            var turn = Quaternion.Euler(0, R(0, 360), 0);
            var sheet = new Vector2(rng.Next(2), rng.Next(2)) * 0.5f;
            int first = points.Count;
            for (int j = 0; j < Wide; j++)
                for (int i = 0; i < Wide; i++)
                {
                    float s = i / (Wide - 1f), t = j / (Wide - 1f);
                    var p = at + turn * new Vector3((s * 2 - 1) * size, 0, (t * 2 - 1) * narrow);
                    p.y = ground.SampleHeight(p) + origin.y + 0.02f;
                    points.Add(p);
                    uvs.Add(sheet + new Vector2(s, t) * 0.5f);
                    if (i == 0 || j == 0) continue;
                    int k = first + j * Wide + i;
                    faces.AddRange(new[] { k - Wide - 1, k - 1, k, k - Wide - 1, k, k - Wide });
                }
        }
        var mesh = new Mesh { name = "Puddles" };
        mesh.SetVertices(points);
        mesh.SetNormals(Enumerable.Repeat(Vector3.up, points.Count).ToList());
        mesh.SetTangents(Enumerable.Repeat(new Vector4(1, 0, 0, -1), points.Count).ToList());
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(faces, 0);
        AssetDatabase.CreateAsset(mesh, World + "puddles.asset");
        var root = new GameObject("Puddles", typeof(MeshFilter), typeof(MeshRenderer));
        root.GetComponent<MeshFilter>().sharedMesh = mesh;
        var r = root.GetComponent<MeshRenderer>();
        r.sharedMaterial = skin;
        r.shadowCastingMode = ShadowCastingMode.Off;
        Debug.Log($"RAIN fills {put.Count} puddles");
        return r;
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
