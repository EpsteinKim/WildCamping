using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// Runs the tests of the map's knowledge and draws its pages from the saved lake without play mode, to Logs/map. Words show as boxes there; the stage "map" of Tools/check_polish.sh shows the real pages.
/// Tools/unity.sh MapCheck.Run "MAP CHECKED"
public static class MapCheck
{
    /// Calls every [Test] of the given classes of the test assembly; `sign` goes before each line of the log.
    public static bool Tests(string sign, params string[] classes)
    {
        bool good = true;
        foreach (var type in AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "WildCamping.Tests").GetTypes().Where(t => classes.Contains(t.Name)))
            foreach (var test in type.GetMethods().Where(m => m.GetCustomAttributes().Any(a => a.GetType().Name == "TestAttribute")))
            {
                var on = Activator.CreateInstance(type);
                void Each(string attribute) { foreach (var m in type.GetMethods().Where(m => m.GetCustomAttributes().Any(a => a.GetType().Name == attribute))) m.Invoke(on, null); }
                try { Each("SetUpAttribute"); test.Invoke(on, null); Debug.Log($"{sign} ok {test.Name}"); }
                catch (Exception e) { good = false; Debug.Log($"{sign} FAIL {test.Name} {(e.InnerException ?? e).Message.Replace('\n', ' ')}"); }
                finally { Each("TearDownAttribute"); }
            }
        return good;
    }

    /// A player of the saved lake with the map and the hot stone, Builds/Trial.app, for `APP=Trial Tools/check_polish.sh`. The lake scene itself is not changed.
    public static void Trial()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var player = GameObject.Find("Player");
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        if (!player.GetComponent<SketchMap>()) MapBuilder.Add(player, ground);
        if (!player.GetComponent<HotStone>()) StoneBuilder.Add(player, ground);
        const string scene = "Assets/Scenes/Trial.unity";
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), scene, true);
        PlayerSettings.runInBackground = true;
        var result = BuildPipeline.BuildPlayer(new[] { scene }, "Builds/Trial.app", BuildTarget.StandaloneOSX, BuildOptions.None).summary;
        AssetDatabase.DeleteAsset(scene);
        Debug.Log(result.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? "TRIAL BUILT" : "TRIAL FAILED");
    }

    /// Every test of the cooking, the save and the map, without a scene.
    public static void Logic() => Debug.Log(Tests("LOGIC", "ChartTests", "SaveTests", "CookingTests", "StewTests", "StoneTests") ? "LOGIC CHECKED" : "LOGIC FAILED");

    public static void Run()
    {
        bool good = Tests("MAP", "ChartTests", "SaveTests");
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var player = GameObject.Find("Player");
        if (!player.GetComponent<SketchMap>()) MapBuilder.Add(player, GameObject.Find("Ground").GetComponent<Terrain>());
        var map = player.GetComponent<SketchMap>();
        map.Begin();
        Directory.CreateDirectory("Logs/map");
        var clock = System.Diagnostics.Stopwatch.StartNew();
        void Page(string name)
        {
            clock.Restart();
            var words = map.Compose();
            Debug.Log($"MAP {name}: {map.Chart.Land.Count()} squares, drawn in {clock.ElapsedMilliseconds} ms, {JsonUtility.ToJson(map.Chart.Keep()).Length} letters in the save");
            var ink = (Texture2D)typeof(SketchMap).GetField("shown", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(map);
            var a = ink.GetRawTextureData();
            var paper = new Color32[a.Length];
            for (int i = 0; i < a.Length; i++) paper[i] = Color.Lerp(new Color(0.86f, 0.82f, 0.73f), new Color(0.13f, 0.125f, 0.13f), a[i] / 255f);
            foreach (var (_, _, at) in words)
                for (int y = (int)at.yMin; y < at.yMax; y++) for (int x = (int)at.xMin; x < at.xMax; x++) if (y * ink.width + x is var k && k >= 0 && k < paper.Length) paper[k] = Color32.Lerp(paper[k], Color.red, 0.15f);
            var picture = new Texture2D(ink.width, ink.height);
            picture.SetPixels32(paper);
            File.WriteAllBytes($"Logs/map/{name}.png", picture.EncodeToPNG());
        }
        void Walk(params Vector2[] way)
        {
            for (int i = 1; i < way.Length; i++)
                for (float t = 0, far = (way[i] - way[i - 1]).magnitude; t < far; t += 10)
                {
                    var p = Vector2.Lerp(way[i - 1], way[i], t / far);
                    player.transform.position = new Vector3(p.x, Mathf.Max(0, map.ground.SampleHeight(new Vector3(p.x, 0, p.y)) + Landscape.Bottom), p.y);
                    map.Glance();
                }
        }
        var home = new Vector2(player.transform.position.x, player.transform.position.z);
        map.Glance();
        Page("1-empty");
        Walk(home, home + new Vector2(60, 150), Sites.Bay, new Vector2(1010, 800), Sites.Pass);
        Page("2-first-day");
        Walk(Sites.Pass, Sites.Pond, Sites.Hut, Sites.Foot, Sites.Summit, Sites.Hut, home, Brook.Mouth, new Vector2(Brook.Pool.x, Brook.Pool.z), Brook.Mouth, Island.Centre, new Vector2(-900, 0), new Vector2(-300, -500), home);
        Page("3-everywhere");
        foreach (var name in new[] { "야영지", "잠긴 나무", "바람 고개", "거울 못", "대피소", "북벽", "정상", "폭포", "섬" })
            if (!map.Chart.Visited(name)) { good = false; Debug.Log("MAP FAIL not visited: " + name); }
        Debug.Log(good ? "MAP CHECKED" : "MAP FAILED");
    }
}
