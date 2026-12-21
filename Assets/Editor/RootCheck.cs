using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Pictures of the torn-up root plates of the fallen firs by the camp: end on from the shore, and from the side.
/// Tools/unity.sh RootCheck.See "ROOTS SEEN", pictures in a new Logs/roots/NN.
public static class RootCheck
{
    public static void See()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var player = GameObject.Find("Player");
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        Object.DestroyImmediate(GameObject.Find("Lies"));
        LiesBuilder.Add(player, ground);
        Object.FindAnyObjectByType<Day>().Show(33.5);
        // The wood of the fallen firs uses the rain's globals, which Rain.Awake sets in play.
        var rain = Object.FindAnyObjectByType<Rain>();
        if (rain) typeof(Rain).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(rain, null);
        var cam = Camera.main;
        cam.transform.SetParent(null, true);
        var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        int n = 1; string folder;
        while (Directory.Exists(folder = $"Logs/roots/{n:00}")) n++;
        Directory.CreateDirectory(folder);
        var plates = GameObject.Find("Lies").GetComponentsInChildren<LODGroup>().Where(g => g.name == "Root plate").ToArray();
        var firs = GameObject.Find("Lies").GetComponentsInChildren<LODGroup>().Where(g => g.name.StartsWith("dead_fir")).ToArray();
        int shot = 0;
        foreach (var plate in plates.Take(2))
        {
            var at = plate.transform.position;
            var trunk = plate.transform.up; // from the butt to the crown
            var flat = Vector3.ProjectOnPlane(trunk, Vector3.up).normalized;
            var side = Vector3.Cross(Vector3.up, flat);
            // From the shore at eye height, from the water (as from the boat), and for the first one from high above the bank.
            var views = new System.Collections.Generic.List<(Vector3 at, float eye)> { (at - flat * 3.5f + side * 3.5f, 1.6f), (at + flat * 7 + side * 3, 0.9f) };
            if (shot == 0) views.Add((at - flat * 6 + side * 6 + Vector3.up * 6, 1.6f));
            foreach (var (from, high) in views)
            {
                var eye = from; eye.y = Mathf.Max(ground.SampleHeight(eye) + ground.transform.position.y, 0) + high + Mathf.Max(0, from.y - at.y);
                cam.transform.position = eye;
                cam.transform.LookAt(at + flat * 2 + Vector3.up * 0.2f);
                cam.targetTexture = rt; cam.fieldOfView = 50;
                // From above, without the lake's surface: what lies under the water.
                var surfaces = false ? Object.FindObjectsByType<Renderer>().Where(r => r.enabled && r.sharedMaterial && (r.sharedMaterial.shader.name.Contains("Lake") || r.sharedMaterial.shader.name.Contains("Water"))).ToArray() : new Renderer[0];
                foreach (var r in surfaces) r.enabled = false;
                BodyCheck.Render(cam, 20);
                foreach (var r in surfaces) r.enabled = true;
                RenderTexture.active = rt;
                var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                File.WriteAllBytes($"{folder}/plate-{++shot}.jpg", image.EncodeToJPG(90));
                Object.DestroyImmediate(image);
                RenderTexture.active = null;
            }
        }
        Debug.Log($"ROOTS SEEN {plates.Length} plates, {Path.GetFullPath(folder)}");
    }
}
