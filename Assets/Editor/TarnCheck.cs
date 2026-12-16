using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Looks at the tarn without playing.
public static class TarnCheck
{
    /// A shaded map with contours every 20 m around the summit and the raw heights, to Logs/tarn.
    public static void Map()
    {
        var data = AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/World/Ground.asset");
        Directory.CreateDirectory("Logs/tarn");
        const int x0 = -1100, z0 = 1300, w = 1500, d = 748;
        float Y(float x, float z) => data.GetInterpolatedHeight(x / Landscape.Size + 0.5f, z / Landscape.Size + 0.5f) + Landscape.Bottom;
        var image = new Texture2D(w, d);
        var raw = new StringWriter();
        for (int z = 0; z < d; z++)
            for (int x = 0; x < w; x++)
            {
                float y = Y(x0 + x, z0 + z), gx = Y(x0 + x + 1, z0 + z) - y, gz = Y(x0 + x, z0 + z + 1) - y, steep = Mathf.Sqrt(gx * gx + gz * gz);
                float lit = Mathf.Clamp01((gx * 0.55f - gz * 0.55f + 0.65f) / Mathf.Sqrt(steep * steep + 1)) + 0.2f;
                var c = (steep < 0.45f ? new Color(0.5f, 0.75f, 0.4f) : steep < 1.1f ? new Color(0.75f, 0.7f, 0.5f) : new Color(0.75f, 0.45f, 0.4f)) * lit;
                if (Mathf.Floor(y / 100) != Mathf.Floor((y - steep) / 100)) c = Color.black; else if (Mathf.Floor(y / 20) != Mathf.Floor((y - steep) / 20)) c *= 0.6f;
                if ((x0 + x) % 100 == 0 || (z0 + z) % 100 == 0) c = Color.Lerp(c, Color.white, 0.35f);
                if ((new Vector2(x0 + x, z0 + z) - Sites.Summit).magnitude < 5) c = Color.red;
                c.a = 1;
                image.SetPixel(x, z, c);
                if (x % 20 == 0 && z % 20 == 0) raw.Write($"{y:0} {(x + 20 >= w ? "\n" : "")}");
            }
        File.WriteAllBytes("Logs/tarn/map.png", image.EncodeToPNG());
        File.WriteAllText("Logs/tarn/heights.txt", raw.ToString());
        Debug.Log("TARN MAPPED");
    }

    // At most five pictures in one run, for memory is only freed between runs.
    public static void ShootFar() => Shoot("summit", "above", "path", "below", "west");
    public static void ShootNear() => Shoot("camp", "shore", "headwall", "resting", "note");

    static void Shoot(params string[] names)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        Vector3 On(float x, float z, float up = 1.65f) => new(x, ground.SampleHeight(new Vector3(x, 0, z)) + ground.transform.position.y + up, z);
        Vector3 Over(float x, float z, float up) => new(Tarn.Centre.x + x, Tarn.Level + up, Tarn.Centre.y + z);
        Object.FindAnyObjectByType<Trees>().Spawn();
        Object.FindAnyObjectByType<Tarn>().water.enabled = true; // it does that itself when the game runs
        const System.Reflection.BindingFlags hidden = (System.Reflection.BindingFlags)36;
        var cover = Object.FindAnyObjectByType<GroundCover>();
        typeof(GroundCover).GetMethod("Start", hidden).Invoke(cover, null);
        var grow = typeof(GroundCover).GetMethod("LateUpdate", hidden);
        var cam = Camera.main;
        var rt = cam.targetTexture = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        Directory.CreateDirectory("Logs/tarn");
        var camp = TarnBuilder.Camp;
        foreach (var name in names)
        {
            var (from, to, lens) = name switch
            {
                "summit" => (On(-116.2f, 1809), Over(0, 0, 0), 60f),
                "above" => (Over(95, -75, 70), Over(0, 0, 0), 60),
                "path" => (On(-236, 1814), Over(10, 0, 0), 70),
                "below" => (On(-340, 1500), Over(0, -25, 0), 50),
                "west" => (Over(-110, -60, 40), Over(20, 0, 5), 60),
                "camp" => (On(camp.x, camp.y), Over(-12, 8, -1), 70),
                "shore" => (On(Tarn.Centre.x + 28, Tarn.Centre.y - 20), Over(8, -6, -1.5f), 65),
                "headwall" => (On(Tarn.Centre.x + 6, Tarn.Centre.y - 27), Over(0, 40, 22), 75),
                "resting" => (On(Tarn.Centre.x + 20, Tarn.Centre.y - 18, 2.6f), On(camp.x, camp.y, 0.5f), 65),
                _ => (GameObject.Find("Tarn note").transform.position + new Vector3(-0.5f, 1.2f, 0.6f), GameObject.Find("Tarn note").transform.position, 50),
            };
            from.y = Mathf.Max(from.y, Tarn.Out(new Vector2(from.x, from.z)) < 0 ? Tarn.Level + 1.2f : from.y);
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            cam.fieldOfView = lens;
            for (int i = 0; i < 28; i++) { grow.Invoke(cover, null); cam.Render(); }
            RenderTexture.active = rt;
            image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            File.WriteAllBytes($"Logs/tarn/{name}.png", image.EncodeToPNG());
        }
        Debug.Log("TARN SHOT");
    }
}
