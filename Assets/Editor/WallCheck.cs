using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class WallCheck
{
    static Camera cam; static RenderTexture rt; static Terrain ground;
    static float Y(float x, float z) => ground.SampleHeight(new Vector3(x, 0, z)) + ground.transform.position.y;
    static Vector3 On(float x, float z, float up = 1.65f) => new(x, Y(x, z) + up, z);

    /// The saved world with the climb put in, if it is not there yet. Nothing is saved.
    static void Open(bool wall = true)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        if (wall && !GameObject.Find("North wall")) WallBuilder.Add(GameObject.Find("Player"), ground);
        cam = Camera.main;
        rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Directory.CreateDirectory("Logs/wall");
    }

    public static void Dump()
    {
        Open();
        var data = ground.terrainData;
        int n = data.heightmapResolution;
        var h = data.GetHeights(0, 0, n, n);
        using var w = new BinaryWriter(File.Create("Logs/wall/h.raw"));
        foreach (var v in h) w.Write(v * data.size.y + ground.transform.position.y);
        Debug.Log($"DUMPED {n}");
    }

    static void Shot(string name, Vector3 from, Vector3 to, float lens = 65, int frames = 30)
    {
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
        cam.fieldOfView = lens;
        cam.targetTexture = rt;
        Object.FindAnyObjectByType<Trees>().Spawn();
        for (int i = 0; i < frames; i++) cam.Render();
        RenderTexture.active = rt;
        var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        File.WriteAllBytes($"Logs/wall/{name}.jpg", image.EncodeToJPG(88));
        Object.DestroyImmediate(image);
    }

    public static void Far()
    {
        Open();
        Object.FindAnyObjectByType<Day>().Show(10);
        Shot("far-low", new Vector3(75, 520, 1560), new Vector3(70, 500, 1650), 70);
        Shot("far-cone", new Vector3(60, 1080, 1960), new Vector3(-70, 1060, 1850), 60);
        Shot("far-ledge", new Vector3(95, 466, 1625.5f), new Vector3(60, 443, 1620), 70);
        Shot("far-below", WallBuilder.Find("p02").At(1, 1.65f, 2.6f), WallBuilder.Find("p02").At(0, 10, 0), 70);
        Shot("far-air", new Vector3(60, 700, 1150), On(-80, 1720, 0), 60);
        Debug.Log("FAR SHOT");
    }

    /// Climbs the pitches named in Logs/wall/climb.txt ("20 p01 p02"; all without names), each with that many different plain climbers.
    public static void Climb()
    {
        Open();
        Physics.SyncTransforms();
        var crags = Object.FindAnyObjectByType<Crags>();
        var only = File.ReadAllText("Logs/wall/climb.txt").Split(' ', System.StringSplitOptions.RemoveEmptyEntries).ToList();
        int runs = int.Parse(only[0]);
        only.RemoveAt(0);
        foreach (var p in WallBuilder.Pitches)
        {
            if (only.Count > 0 && !only.Contains(p.name)) continue;
            crags.Wake(p.foot);
            Physics.SyncTransforms();
            var watch = System.Diagnostics.Stopwatch.StartNew();
            int up = 0;
            float sum = 0;
            for (int seed = 0; seed < runs; seed++)
            {
                var bot = new WallBot(seed * 31 + System.Array.IndexOf(WallBuilder.Pitches, p) * 7);
                bool done = bot.Climb(p);
                if (done) { up++; sum += bot.time; }
                Debug.Log($"WALLRUN {p.name} {(done ? "up" : "NOT")} {bot.time:0} s, {bot.moves} moves, {bot.slips} slips, {bot.falls} falls, {bot.pitons} pitons, weakest {bot.weakest:0.00}{bot.log}");
            }
            Debug.Log($"WALLRUN {p.name} {p.high:0} m: {up} of {runs}, {sum / Mathf.Max(1, up):0} s each, took {watch.Elapsed.TotalSeconds:0} s");
        }
        Debug.Log("WALL CLIMBED");
    }
}
