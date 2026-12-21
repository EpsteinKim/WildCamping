using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

[Serializable]
public struct Photo
{
    public string file;
    public double hours; // in-game, since the first midnight
    /// A fish held up to the camera: its kind and weight. Empty for any other picture.
    public string kind;
    public float kg;
}

/// The photos of this journey, oldest first. The pictures are files in the save folder; the list is part of the save.
public static class Photos
{
    public static List<Photo> All { get; private set; } = new();

    static string Folder => Path.Combine(Save.Folder, "photos");

    public static void Register() => Save.Part("photos", () => All, list => All = list ?? new());

    /// Writes the picture on another thread. Pixels are rows from the bottom up.
    public static void Keep(Color32[] pixels, int width, int height, string kind = null, float kg = 0)
    {
        var photo = new Photo { file = $"{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}.jpg", hours = Save.Clock(), kind = kind, kg = kg };
        All.Add(photo);
        string folder = Folder;
        Task.Run(() =>
        {
            try
            {
                int step = Mathf.Max(1, height / 1000), w = width / step, h = height / step;
                var small = new byte[w * h * 3];
                for (int y = 0, n = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int r = 0, g = 0, b = 0;
                        for (int j = 0; j < step; j++)
                            for (int i = 0; i < step; i++)
                            {
                                var c = pixels[(y * step + j) * width + x * step + i];
                                r += c.r; g += c.g; b += c.b;
                            }
                        small[n++] = (byte)(r / (step * step)); small[n++] = (byte)(g / (step * step)); small[n++] = (byte)(b / (step * step));
                    }
                var jpg = ImageConversion.EncodeArrayToJPG(small, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8_SRGB, (uint)w, (uint)h, 0, 92);
                Directory.CreateDirectory(folder);
                string path = Path.Combine(folder, photo.file);
                File.WriteAllBytes(path + ".tmp", jpg);
                File.Move(path + ".tmp", path);
            }
            catch (Exception e) { Debug.LogException(e); }
        });
    }

    /// The picture, or null when its file is gone or damaged. The caller destroys it.
    public static Texture2D Load(Photo photo)
    {
        // The name comes from a file anyone can edit; it must not lead out of the folder.
        string path = Path.Combine(Folder, Path.GetFileName(photo.file ?? ""));
        if (!File.Exists(path)) return null;
        var picture = new Texture2D(2, 2, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
        if (picture.LoadImage(File.ReadAllBytes(path), true)) return picture;
        UnityEngine.Object.Destroy(picture);
        return null;
    }

    /// The picture of the biggest fish of a kind that was held up to the camera, if any.
    public static Photo? Best(string kind)
    {
        Photo? best = null;
        foreach (var p in All) if (p.kind == kind && (best == null || p.kg > best.Value.kg)) best = p;
        return best;
    }

    public static string When(double hours) => $"{(int)(hours / 24) + 1}일째 {(int)(hours % 24)}시 {(int)(hours * 60 % 60):00}분";
}
