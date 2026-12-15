using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Renders the same views of the terrain at noon and in the evening into Logs/ground.
public static class GroundCheck
{
    static readonly Quaternion High = Quaternion.Euler(62.5f, 0, 0), Low = Quaternion.Euler(13, 98, 0);

    public static void Noon() => Run("noon", High, false);
    public static void Evening() => Run("evening", Low, false);
    public static void FarNoon() => Run("noon", High, true);
    public static void FarEvening() => Run("evening", Low, true);

    /// Rebuilds the world with this look and saves it.
    public static void Build()
    {
        WorldBuilder.Build();
        GroundBuilder.Add(GameObject.Find("Player"), GameObject.Find("Ground").GetComponent<Terrain>());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("GROUND BUILT");
    }

    static void Run(string time, Quaternion sun, bool far)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        GameObject.Find("Sun").transform.rotation = sun;
        Object.FindAnyObjectByType<Wind>().GetComponent<Volume>().profile.TryGet(out Exposure exposure);
        exposure.adaptationMode.Override(AdaptationMode.Fixed);
        Views(ground, time, far);
        Debug.Log("GROUND SHOTS DONE");
    }

    static void Views(Terrain ground, string time, bool far)
    {
        var cam = Camera.main;
        var camp = GameObject.Find("Player").transform.position;
        var trees = Object.FindAnyObjectByType<Trees>();
        float Y(float x, float z) => ground.SampleHeight(new Vector3(x, 0, z)) + Landscape.Bottom;
        Directory.CreateDirectory("Logs/ground");
        var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        void Shot(string name, float x, float z, float up, float pitch, float yaw)
        {
            cam.transform.SetPositionAndRotation(new Vector3(x, Y(x, z) + up, z), Quaternion.Euler(pitch, yaw, 0));
            trees.Spawn();
            for (int i = 0; i < 30; i++) cam.Render();
            RenderTexture.active = rt;
            image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            File.WriteAllBytes($"Logs/ground/{time}-{name}.jpg", image.EncodeToJPG(92));
        }

        if (far)
        {
            // Fixed points, so that pictures from before and after a change of shape line up.
            Shot("summit-north", -96, 1792, 40, 6, 20);
            Shot("summit-lake", -96, 1792, 40, 14, 170);
            Shot("edge-east", 1500, 300, 120, 2, 80);
            Shot("walls", 500, 900, 20, -8, 350);
            return;
        }

        Shot("shore", camp.x, camp.z, 1.65f, -4, 60);
        Shot("forest-edge", camp.x + 60, camp.z + 20, 1.65f, -2, 75);
        Shot("overlook", 1300, 900, 40, 3, 237);

        // The foot of the tallest wall that can be reached on foot, 5 m away from it.
        Vector3 wall = default, up = default;
        float steepest = 0;
        for (float z = -1800; z < 1800; z += 8)
            for (float x = -1800; x < 1800; x += 8)
            {
                float y = Y(x, z);
                if (y < 60 || y > 330) continue;
                var rise = new Vector3(Y(x + 8, z) - Y(x - 8, z), 0, Y(x, z + 8) - Y(x, z - 8));
                if (rise.magnitude > steepest) { steepest = rise.magnitude; wall = new Vector3(x, 0, z); up = rise.normalized; }
            }
        while (Y(wall.x, wall.z) - Y(wall.x - up.x * 3, wall.z - up.z * 3) > 2.4f) wall -= up;
        Debug.Log($"GROUND VIEWS wall foot {wall} at {Y(wall.x, wall.z)} m, uphill {up}, {steepest} m up in 16 m");
        wall -= up * 5;
        float yaw = Mathf.Atan2(up.x, up.z) * Mathf.Rad2Deg;
        Shot("wall", wall.x, wall.z, 1.65f, -12, yaw + 15);
        Shot("wall-60m", wall.x - up.x * 55, wall.z - up.z * 55, 3, -15, yaw);
    }
}
