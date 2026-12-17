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
}
