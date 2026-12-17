using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Looks at the shallows in edit mode. Pictures and measurements go to Logs/shallows.
public static class ShallowsCheck
{
    const string Scene = "Assets/Scenes/ShallowsTry.unity";
    static Terrain Ground => GameObject.Find("Ground").GetComponent<Terrain>();
    static float Y(float x, float z) => Ground.SampleHeight(new Vector3(x, 0, z)) + Landscape.Bottom;

    /// The world without the shallows, and its heights and stones as plain numbers.
    public static void World()
    {
        WorldBuilder.Build();
        Directory.CreateDirectory("Logs/shallows");
        var data = Ground.terrainData;
        int n = data.heightmapResolution;
        var h = data.GetHeights(0, 0, n, n);
        using (var f = new BinaryWriter(File.Create("Logs/shallows/heights.f32")))
            foreach (float y in h) f.Write(y * Landscape.Height + Landscape.Bottom);
        File.WriteAllLines("Logs/shallows/trees.txt", data.treeInstances.Select(t => $"{t.prototypeIndex} {t.position.x * data.size.x - Landscape.Size / 2:0.0} {t.position.z * data.size.z - Landscape.Size / 2:0.0} {t.widthScale:0.00}"));
        Debug.Log("SURVEYED");
    }

    /// Everything from nothing, as WorldBuilder.Build will do it, with a copy of the bare world for Try to start from.
    public static void Whole()
    {
        World();
        Directory.CreateDirectory("Logs/shallows/base");
        foreach (var file in new[] { "Assets/World/Ground.asset", "Assets/Scenes/Lake.unity" }) File.Copy(file, "Logs/shallows/base/" + Path.GetFileName(file), true);
        Try();
    }

    /// Into the saved world, which must not have them yet: restore Assets/World/Ground.asset first. Then the first pictures.
    public static void Try()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        ShallowsBuilder.Add(GameObject.Find("Player"), Ground);
        Ask();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Scene, true);
        AssetDatabase.SaveAssets();
        Shoot(("ledge", 12), ("lip", 12), ("weed", 12), ("hull", 17.7f), ("bay", 17.7f));
    }

    /// The question gives cover where it was put and none before the camp.
    static void Ask()
    {
        void Must(bool good, string what) => Debug.Log((good ? "SHALLOWS ok " : "SHALLOWS WRONG ") + what);
        var s = Object.FindAnyObjectByType<Shallows>();
        s.Sow();
        foreach (var kind in new[] { Shallows.Holds.Timber, Shallows.Holds.Stones, Shallows.Holds.Edge })
        {
            var all = s.haunts.Where(h => h.kind == kind).ToArray();
            Must(all.Length > 0 && all.All(h => { var c = Shallows.At(new Vector3(h.from.x, 0, h.from.y)); return (kind == Shallows.Holds.Timber ? c.timber : kind == Shallows.Holds.Stones ? c.stones : c.edge) > 0.99f; }), $"{kind}: {all.Length}");
        }
        var thick = s.stands.First(t => s.plants[t.plant].kind == Shallows.Kind.Reed).at;
        Must(Shallows.At(thick).weeds > 0.2f, $"weeds {Shallows.At(thick).weeds} at {thick}");
        Must(Shallows.At(GameObject.Find("Player").transform.position + Vector3.left * 14).Any == 0, "open water before the camp");
        Must(Shallows.Nearness(Vector2.zero, Vector2.left, Vector2.right, 1) == 1 && Mathf.Approximately(Shallows.Nearness(new(0, 3), Vector2.left, Vector2.right, 1), 0.5f), "nearness");
    }

    public static void First() => Shoot(("start", 17.7f), ("cove", 17.7f), ("boat", 17.7f), ("ledge", 12), ("hollow", 12));
    public static void Second() => Shoot(("lilies", 17.7f), ("bay", 17.7f), ("boat", 12), ("lip", 12), ("start", 9));

    /// `drawn` is `cove` again, but drawn in batches by the game's own code: both must look alike.
    public static void Third() => Shoot(("cove", 17.7f), ("drawn", 17.7f), ("hollow", 12));

    static void Shoot(params (string name, float hour)[] which)
    {
        if (!Object.FindAnyObjectByType<Shallows>()) EditorSceneManager.OpenScene(Scene);
        var day = Object.FindAnyObjectByType<Day>();
        if (Object.FindAnyObjectByType<Wind>().GetComponent<Volume>().profile.TryGet(out Exposure exposure)) exposure.adaptationMode.Override(AdaptationMode.Fixed);
        var s = Object.FindAnyObjectByType<Shallows>();
        var cam = Camera.main;
        var trees = Object.FindAnyObjectByType<Trees>();
        string folder = "Logs/shallows/" + System.DateTime.Now.ToString("MMdd-HHmm");
        Directory.CreateDirectory(folder);
        var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        Shader.SetGlobalVector("_Walker", new Vector4(1e6f, 0, 1e6f, 55));
        Shader.SetGlobalVector("_ShallowsHull", new Vector4(1e6f, 1e6f, 0, 1));

        // Densest stand of a kind near a place, so that the pictures follow the planting.
        Vector3 Best(Shallows.Kind kind, float x, float z)
        {
            var near = s.stands.Where(t => s.plants[t.plant].kind == kind && new Vector2(t.at.x - x, t.at.z - z).magnitude < 45).ToArray();
            return near.Length == 0 ? new Vector3(x, 0, z) : near.OrderByDescending(a => near.Count(b => (a.at - b.at).sqrMagnitude < 9)).First().at;
        }
        // Out to the lake from a place.
        Vector3 Out(Vector3 p) => new Vector3(Y(p.x - 3, p.z) - Y(p.x + 3, p.z), 0, Y(p.x, p.z - 3) - Y(p.x, p.z + 3)).normalized;
        Vector3 Ashore(Vector3 p) { for (int i = 0; i < 300 && Y(p.x, p.z) < 0.25f; i++) p -= Out(p) * 0.2f; return new Vector3(p.x, Y(p.x, p.z) + 1.65f, p.z); }

        foreach (var (name, hour) in which)
        {
            day.Show(hour);
            Vector3 from, at;
            float fov = 65;
            if (name == "start") { from = GameObject.Find("Player").transform.position + Vector3.up * 1.65f; at = new Vector3(1005, 0, -10); }
            else if (name is "cove" or "drawn") { at = Best(Shallows.Kind.Reed, 1020, -12); from = Ashore(at) + Vector3.Cross(Out(at), Vector3.up) * 7; from.y = Mathf.Max(Y(from.x, from.z), -0.6f) + 1.65f; at.y = 0.6f; }
            else if (name == "boat") { at = Best(Shallows.Kind.Reed, 1020, -12); for (from = at; s.stands.Any(t => t.at.y < 0.1f && (t.at - from).sqrMagnitude < 40);) from += Out(from) * 0.5f; from.y = 1.05f; at.y = 0.7f; }
            else if (name == "lilies") { at = Best(Shallows.Kind.Lily, 957, 382); from = at + Out(at) * 3.5f; from.y = 1.05f; at.y = 0; }
            else if (name == "ledge") { at = new Vector3(1017, -1, 215); from = Ashore(new Vector3(1040, 0, 215)); }
            else if (name == "weed") { at = Best(Shallows.Kind.Weed, 1020, -12); from = at + new Vector3(2, 0, 1); from.y = 1.35f; }
            else if (name == "hull")
            {
                // The boat among the lilies; what it touches has to give way.
                at = Best(Shallows.Kind.Lily, 957, 382); at.y = 0;
                var ahead = Vector3.Cross(Out(at), Vector3.up);
                GameObject.Find("Boat").transform.SetPositionAndRotation(at, Quaternion.LookRotation(ahead));
                Shader.SetGlobalVector("_ShallowsHull", new Vector4(at.x, at.z, ahead.x, ahead.z));
                from = at + Out(at) * 4 + ahead * 2 + Vector3.up * 2;
            }
            else if (name == "lip") { at = new Vector3(974, -1, -10); from = new Vector3(985, 1.35f, -16); }
            else if (name == "bay") { at = new Vector3(957, 0, 380); from = new Vector3(985, 1.05f, 352); }
            else { var h = s.haunts.First(t => t.kind == Shallows.Holds.Stones); var mid = (h.from + h.to) / 2; at = new Vector3(mid.x, 0.2f, mid.y); var o = Out(at); from = at + o * 7 + Vector3.Cross(o, Vector3.up) * 5; from.y = 1.05f; at -= o * 3; }
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            cam.fieldOfView = fov;
            trees.Spawn();
            bool drawn = name == "drawn";
            var root = drawn ? new GameObject() : Plant(s, from);
            if (drawn) s.Sow();
            for (int i = 0; i < 28; i++) { if (drawn) s.Draw(cam); cam.Render(); }
            RenderTexture.active = rt;
            image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            File.WriteAllBytes($"{folder}/{name}-{hour:0}.jpg", image.EncodeToJPG(92));
            Object.DestroyImmediate(root);
            Debug.Log($"SHALLOWS SHOT {folder}/{name} from {from} at {at}");
        }
        Debug.Log("SHALLOWS SEEN");
    }

    /// In the game they are drawn in batches each frame; outside it those would pile up, so still objects stand in for them.
    static GameObject Plant(Shallows s, Vector3 eye)
    {
        var root = new GameObject("Still plants");
        foreach (var t in s.stands)
        {
            var plant = s.plants[t.plant];
            float away = (t.at - eye).magnitude;
            if (away > plant.until[2]) continue;
            int level = away < plant.until[0] ? 0 : away < plant.until[1] ? 1 : 2;
            void One(int lod, ShadowCastingMode shadows)
            {
                var go = new GameObject("Plant", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root.transform, false);
                go.transform.SetPositionAndRotation(t.at, Quaternion.Euler(0, t.yaw, 0));
                go.transform.localScale = new Vector3(t.wide, t.high, t.wide);
                go.GetComponent<MeshFilter>().sharedMesh = plant.lods[lod];
                var r = go.GetComponent<MeshRenderer>();
                (r.sharedMaterial, r.shadowCastingMode) = (lod == 2 ? plant.far : plant.near, shadows);
            }
            One(level, ShadowCastingMode.Off);
            if (plant.kind == Shallows.Kind.Reed && away < 38) One(2, ShadowCastingMode.ShadowsOnly);
        }
        return root;
    }
}
