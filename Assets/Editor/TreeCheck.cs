using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// The far trees beside the near ones, without play mode: Logs/trees/NN. `mesh` draws the same trees with the third model instead of the card, which is what the card has to look like.
/// Tools/unity.sh TreeCheck.Cause "TREES SEEN"
public static class TreeCheck
{
    static Camera cam;
    static Trees trees;
    static GameObject[] looks;
    static Terrain ground;
    static string folder;
    static RenderTexture rt;

    /// What makes the cards pale and striped: one thing changed at a time.
    public static void Cause()
    {
        Open();
        Stand("brook", 17);
        Shot("brook-17-asis");
        Trees_(l => l[3].renderers[0].shadowCastingMode = ShadowCastingMode.Off);
        Shot("brook-17-no-card-shadow");
        Trees_(l => l[3].renderers[0].sharedMaterial = Dull(l[3].renderers[0].sharedMaterial));
        Shot("brook-17-no-shine");
        Trees_(Third);
        Shot("brook-17-mesh");
        Debug.Log("TREES SEEN " + Path.GetFullPath(folder));
    }

    /// The three places at noon, in the evening and under a full moon. Two runs, because pictures pile up in memory.
    public static void Views() => Look(("brook", 12), ("brook", 17), ("brook", Moonlit), ("camp", 17));
    public static void MoreViews() => Look(("meadow", 12), ("meadow", 17), ("meadow", Moonlit), ("camp", 12), ("camp", Moonlit));
    /// The same with the third model in place of every card: what the pictures above should look like.
    public static void Goal() => Look(Third, ("brook", 12), ("brook", Moonlit), ("meadow", 12), ("meadow", 17), ("camp", 17));
    static void Third(LOD[] l) => (l[2].screenRelativeTransitionHeight, l[3].screenRelativeTransitionHeight) = (0.003f, 0.002f);
    const double Moonlit = 8 * 24 + 23;

    static void Look(params (string place, double hours)[] views) => Look(null, views);
    static void Look(System.Action<LOD[]> change, params (string place, double hours)[] views)
    {
        Open();
        if (change != null) Trees_(change);
        foreach (var (place, hours) in views)
        {
            Stand(place, hours);
            Shot($"{place}-{hours % 24:0}{(change == null ? "" : "-goal")}");
        }
        Debug.Log("TREES SEEN " + Path.GetFullPath(folder));
    }

    /// The drowned firs from where the crucian is landed, while walking along, in a small window where they broke up worst: without Twigs.hlsl and with it, two frames of each.
    public static void Twigs()
    {
        Open();
        var wood = new[] { "deadwood", "lies_wood_wet", "lies_wood_dry" }.Select(n => UnityEditor.AssetDatabase.LoadAssetAtPath<Material>($"Assets/World/{n}.mat")).ToArray();
        cam.targetTexture = rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Settings.Fit(rt.width, rt.height);
        Object.FindAnyObjectByType<Day>().Show(9.5);
        var firs = Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(g => g.name.StartsWith("dead_fir") && (new Vector2(g.transform.position.x, g.transform.position.z) - Sites.Bay).magnitude < 65).ToArray();
        var from = new Vector2(1033, 319);
        var way = Sites.Bay + new Vector2(0, -8) - from;
        void Put(float aside) => cam.transform.SetPositionAndRotation(new Vector3(from.x + aside, Mathf.Max(0, ground.SampleHeight(new Vector3(from.x, 0, from.y)) + Landscape.Bottom) + 1.65f, from.y), Quaternion.Euler(-3, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg, 0));
        Put(0);
        trees.Spawn();
        foreach (var g in firs)
        {
            float away = (g.transform.position - cam.transform.position).magnitude, tall = g.size * g.transform.lossyScale.y / (2 * away * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2)) * QualitySettings.lodBias;
            var lods = g.GetLODs();
            int level = System.Array.FindIndex(lods, l => tall > l.screenRelativeTransitionHeight);
            Debug.Log($"TREES {g.name} {away:0} m, level {level}, {lods[Mathf.Max(0, level)].renderers[0].GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3} triangles, a pixel is {away * 2 * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2) / 720 * 100:0.0} cm");
        }
        foreach (bool whole in new[] { false, true })
        {
            foreach (var m in wood) if (whole) m.EnableKeyword("_TWIGS"); else m.DisableKeyword("_TWIGS");
            for (int i = 0; i < 16; i++) { Put(i * 0.03f); cam.Render(); }
            Shot(whole ? "twigs-kept" : "twigs-bare", 1);
            Put(0.51f);
            Shot(whole ? "twigs-kept-step" : "twigs-bare-step", 1);
        }
        Debug.Log("TREES SEEN " + Path.GetFullPath(folder));
    }

    static Material Dull(Material m)
    {
        var shader = m.shader;
        m = new Material(m) { shader = Shader.Find("HDRP/Lit") };
        m.SetFloat("_MaterialID", 4);
        m.SetColor("_SpecularColor", Color.black);
        HDMaterial.ValidateMaterial(m);
        m.shader = shader;
        return m;
    }

    static void Open()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        if (Object.FindAnyObjectByType<Wind>().GetComponent<Volume>().profile.TryGet(out Exposure exposure)) exposure.adaptationMode.Override(AdaptationMode.Fixed);
        UnityEditor.ShaderUtil.allowAsyncCompilation = false;
        Shader.SetGlobalVector("_Walker", new Vector4(1e6f, 0, 1e6f, 55));
        Shader.SetGlobalVector("_ShallowsHull", new Vector4(1e6f, 1e6f, 0, 1));
        cam = Camera.main;
        foreach (var r in cam.transform.root.GetComponentsInChildren<Renderer>()) r.enabled = false;
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        trees = Object.FindAnyObjectByType<Trees>();
        looks = trees.looks;
        foreach (var fir in new[] { "fir_a", "fir_b", "fir_c" }) Forest.Card(fir); // as they are now, also in a world built before
        cam.targetTexture = rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        int n = 1;
        while (Directory.Exists(folder = $"Logs/trees/{n:00}")) n++;
        Directory.CreateDirectory(folder);
    }

    static void Stand(string place, double hours)
    {
        Object.FindAnyObjectByType<Day>().Show(hours);
        var camp = GameObject.Find("Player").transform.position;
        var brook = Brook.Down.OrderBy(n => Mathf.Abs((n.at - Brook.Foot).magnitude - 260)).First();
        var (at, yaw, pitch) = place switch
        {
            "brook" => (brook.at, Mathf.Atan2((Brook.Foot - brook.at).x, (Brook.Foot - brook.at).y) * Mathf.Rad2Deg, 0f),
            "meadow" => (new Vector2(camp.x + 32, camp.z + 14), 35f, 2f),
            _ => (new Vector2(camp.x, camp.z), 60f, 0f),
        };
        cam.transform.SetPositionAndRotation(new Vector3(at.x, Mathf.Max(0, ground.SampleHeight(new Vector3(at.x, 0, at.y)) + Landscape.Bottom) + 1.65f, at.y), Quaternion.Euler(pitch, yaw, 0));
        trees.Spawn();
    }

    /// The trees anew, each fir with its levels changed.
    static void Trees_(System.Action<LOD[]> change)
    {
        var old = trees;
        var fresh = new GameObject("Forest").AddComponent<Trees>();
        (fresh.ground, fresh.cards, fresh.farSkins) = (old.ground, old.cards, old.farSkins);
        fresh.looks = looks.Select((look, i) =>
        {
            if (i > 2) return look;
            var copy = Object.Instantiate(look, Vector3.down * 5000, Quaternion.identity);
            var group = copy.GetComponent<LODGroup>();
            var lods = group.GetLODs();
            change(lods);
            group.SetLODs(lods);
            return copy;
        }).ToArray();
        Object.DestroyImmediate(old.gameObject);
        trees = fresh;
        trees.Spawn();
    }

    static void Shot(string name, int frames = 16)
    {
        for (int i = 0; i < frames; i++)
        {
            if (i % 10 == 0) ((HDRenderPipeline)RenderPipelineManager.currentPipeline)?.RequestSkyEnvironmentUpdate();
            cam.Render();
        }
        RenderTexture.active = rt;
        var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        RenderTexture.active = null;
        File.WriteAllBytes($"{folder}/{name}.jpg", image.EncodeToJPG(93));
        // The band the wood stands in, over the whole width.
        var band = image.GetPixels(0, (int)(rt.height * 0.52f), rt.width, (int)(rt.height * 0.16f));
        Debug.Log($"TREES {name}: band {band.Average(c => c.r) * 255:0} {band.Average(c => c.g) * 255:0} {band.Average(c => c.b) * 255:0}");
        Object.DestroyImmediate(image);
    }
}
