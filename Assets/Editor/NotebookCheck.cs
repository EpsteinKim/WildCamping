using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;

/// The fish spreads of the notebook as flat pictures, from a made-up season of catches, without play mode: Logs/notebook/NN/spread-K.png.
/// Tools/unity.sh NotebookCheck.Pages "NOTEBOOK SEEN"
public static class NotebookCheck
{
    public static void Pages()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var book = Object.FindAnyObjectByType<Notebook>();
        var paper = book.GetComponent<LastPage>();
        (book.inkTop, book.inkBottom) = PlacesBuilder.Ink(System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(Notebook.Kinds, k => k == Species.Old ? "old_char" : Species.Of(k).model)));
        double day = 24;
        Angler.Catches.Clear();
        void Caught(string kind, float kg, double hours, string where, bool free = false) => Angler.Catches.Add(new Catch { kind = kind, kg = kg, hours = hours, where = where, released = free });
        Caught("무지개송어", 0.42f, day + 6.5, "야영지 앞");
        Caught("무지개송어", 1.35f, 2 * day + 18.2, "쓰러진 전나무 끝");
        Caught("무지개송어", 0.6f, 3 * day + 7.1, "야영지 앞", true);
        Caught("곤들매기", 0.8f, 2 * day + 5.4, "섬 앞");
        Caught("피라미", 0.03f, day + 13, "개울 어귀", true);
        Caught("붕어", 0.35f, 4 * day + 5.2, "갈대밭");
        Caught("붕어", 0.52f, 4 * day + 6.0, "갈대밭");
        Caught("잉어", 4.6f, 5 * day + 14.5, "물에 잠긴 나무 사이");
        Caught("빙어", 0.015f, 3 * day + 6.2, "섬 앞");
        Caught("빙어", 0.021f, 3 * day + 6.3, "섬 앞");
        Caught("쏘가리", 0.7f, 6 * day + 19.4, "큰 바위 곁");
        Caught("산천어", 0.22f, 2 * day + 10, "개울 웅덩이");
        Caught("열목어", 1.6f, 5 * day + 7.5, "폭포 밑", true);
        Save.Clock = () => 7 * day;
        // Fish held up to the camera: pictures from earlier checks stand in for the player's.
        Save.Folder = Path.GetFullPath("Logs/notebook/save");
        Directory.CreateDirectory(Path.Combine(Save.Folder, "photos"));
        Photos.All.Clear();
        foreach (var (kind, kg, picture) in new[] { ("잉어", 4.6f, "Logs/landing/16/1-carp.jpg"), ("무지개송어", 0.6f, "Logs/landing/22/dry-1-wet.jpg"), ("무지개송어", 1.35f, "Logs/landing/16/4-taimen-boat.jpg"), ("열목어", 1.6f, "Logs/landing/16/3-lenok-held-in-water.jpg") })
        {
            string file = Path.GetFileName(picture).Replace(".jpg", "") + "-" + kind.GetHashCode().ToString("x") + ".jpg";
            File.Copy(picture, Path.Combine(Save.Folder, "photos", file), true);
            Photos.All.Add(new Photo { file = file, hours = 3 * day, kind = kind, kg = kg });
        }
        Debug.Log($"NOTEBOOK best trout print {Photos.Best("무지개송어")?.file} (should be the 1.35 kg one), carp {Photos.Best("잉어")?.file}, char {Photos.Best("곤들매기")?.file ?? "none"}");
        Flavour.Tasted.Clear();
        foreach (var k in new[] { "무지개송어", "잉어", "쏘가리", "빙어" }) Flavour.Ate(k); // eaten, done right
        int n = 1; string folder;
        while (Directory.Exists(folder = $"Logs/notebook/{n:00}")) n++;
        Directory.CreateDirectory(folder);
        var draw = typeof(Notebook).GetMethod("Draw", BindingFlags.Instance | BindingFlags.NonPublic);
        var runtime = System.Type.GetType("UnityEngine.UIElements.UIElementsRuntimeUtility, UnityEngine.UIElementsModule");
        for (int at = 0; at < 2; at++)
        {
            var spread = LastPage.Blank(LastPage.Wide * 2);
            int page = at;
            var print = paper.Print(spread, root => draw.Invoke(book, new object[] { root, page }));
            // Outside play mode nothing updates the panel: do it between the steps of the printing.
            for (int step = 0; step < 6 && Step(print); step++)
            {
                runtime.GetMethod("UpdatePanels", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(null, null);
                foreach (var m in runtime.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                    if (m.Name == "RepaintPanels" && m.GetParameters().Length == 1) m.Invoke(null, new object[] { false });
                runtime.GetMethod("RenderOffscreenPanels", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(null, null);
            }
            RenderTexture.active = spread;
            var image = new Texture2D(spread.width, spread.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, spread.width, spread.height), 0, 0);
            File.WriteAllBytes($"{folder}/spread-{at + 1}.jpg", image.EncodeToJPG(88));
            RenderTexture.active = null;
        }
        Debug.Log("NOTEBOOK SEEN " + Path.GetFullPath(folder));
    }

    static bool Step(IEnumerator e) { try { return e.MoveNext(); } catch (System.Exception x) { Debug.Log("NOTEBOOK step " + x.Message); return false; } }
}
