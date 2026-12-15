using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.UIElements;

/// Title, pause, settings, saving and the player's camera. Call it last, when everything else is on the player.
public static class FrameBuilder
{
    const string Art = "Assets/Art/Frame/";

    public static void Add(GameObject player, Terrain ground)
    {
        PlayerSettings.resizableWindow = true;
        foreach (var name in new[] { "paper", "stroke" })
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Art + name + ".png");
            if (importer.alphaIsTransparency) continue;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        var holder = new GameObject("Frame");
        UIDocument Screen(string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(holder.transform, false);
            go.SetActive(false);
            var page = go.AddComponent<UIDocument>();
            page.panelSettings = Panel();
            page.sortingOrder = order;
            return page;
        }
        var prints = player.AddComponent<Prints>();
        prints.paper = Skin("print_paper", new Color(0.9f, 0.88f, 0.83f), 0.1f, Texture2D.whiteTexture);
        prints.picture = Skin("print_picture", new Color(0.82f, 0.82f, 0.82f), 0.32f, AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "paper.png"));
        player.AddComponent<PhotoCamera>().finder = Screen("Viewfinder", 0);
        var frame = holder.AddComponent<Frame>();
        frame.player = player;
        frame.ground = ground;
        frame.trees = Object.FindAnyObjectByType<Trees>();
        frame.sheet = Screen("Sheet", 1);
        Debug.Log("FRAME ADDED");
    }

    public static PanelSettings Panel()
    {
        const string path = Art + "panel.asset";
        var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
        if (!panel) AssetDatabase.CreateAsset(panel = ScriptableObject.CreateInstance<PanelSettings>(), path);
        panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Art + "frame.tss");
        panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        panel.referenceResolution = new Vector2Int(1920, 1080);
        panel.match = 1; // by height
        EditorUtility.SetDirty(panel);
        return panel;
    }

    /// Glows a little by itself, so that a print can be looked at by night.
    static Material Skin(string name, Color colour, float smoothness, Texture glow)
    {
        string path = Art + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("HDRP/Lit")), path);
        m.SetColor("_BaseColor", colour);
        m.SetFloat("_Smoothness", smoothness);
        m.SetTexture("_EmissiveColorMap", glow);
        m.SetColor("_EmissiveColor", colour * 0.75f);
        m.SetFloat("_EmissiveExposureWeight", 0);
        HDMaterial.ValidateMaterial(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    const string Trial = "Assets/Scenes/FrameTrial.unity";

    /// Builds a player of the saved lake with the frame added, for FrameCheck. The lake itself is not changed.
    public static void Try()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        if (!Object.FindAnyObjectByType<Frame>()) Add(GameObject.Find("Player"), GameObject.Find("Ground").GetComponent<Terrain>());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Trial);
        AssetDatabase.SaveAssets();
        PlayerSettings.enableFrameTimingStats = true;
        var result = BuildPipeline.BuildPlayer(new[] { Trial }, "Builds/Frame.app", BuildTarget.StandaloneOSX, BuildOptions.None).summary;
        AssetDatabase.DeleteAsset(Trial);
        Debug.Log(result.result == BuildResult.Succeeded ? "FRAME PLAYER BUILT" : "FRAME PLAYER FAILED");
    }

    /// The save tests, without a test window.
    public static void Test()
    {
        int failed = 0, run = 0;
        var type = System.Type.GetType("SaveTests, WildCamping.Tests");
        foreach (var m in type.GetMethods())
            foreach (var a in m.GetCustomAttributes(false))
            {
                var arguments = a.GetType().Name == "TestCaseAttribute" ? (object[])a.GetType().GetProperty("Arguments").GetValue(a) : a.GetType().Name == "TestAttribute" ? new object[0] : null;
                if (arguments == null) continue;
                var tests = System.Activator.CreateInstance(type);
                run++;
                type.GetMethod("SetUp").Invoke(tests, null);
                try { m.Invoke(tests, arguments); Debug.Log("SAVETEST ok " + m.Name); }
                catch (System.Exception e) { failed++; Debug.Log("SAVETEST FAIL " + m.Name + " " + e.InnerException); }
                finally { type.GetMethod("TearDown").Invoke(tests, null); }
            }
        Debug.Log($"SAVETESTS {run - failed} of {run}");
    }
}
