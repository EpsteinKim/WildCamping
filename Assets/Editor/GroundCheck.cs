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

    /// The same noon under the air and exposure proposed for the day cycle.
    public static void AirNoon() => Run("air-noon", High, false, true);
    public static void AirFarNoon() => Run("air-noon", High, true, true);

    static void Run(string time, Quaternion sun, bool far, bool air = false)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        GameObject.Find("Sun").transform.rotation = sun;
        var profile = Object.FindAnyObjectByType<Wind>().GetComponent<Volume>().profile;
        profile.TryGet(out Exposure exposure);
        if (air)
        {
            profile.TryGet(out Fog fog);
            exposure.compensation.Override(1.1f);
            fog.meanFreePath.Override(9000);
            fog.maximumHeight.Override(900);
            fog.albedo.Override(new Color(0.72f, 0.84f, 1));
        }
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
            float tallest = float.MinValue;
            for (float z = -2040; z <= 2040; z += 2)
                for (float x = -2040; x <= 2040; x += 2)
                    if ((new Vector2(x, z) - Sites.Summit).magnitude > 60) tallest = Mathf.Max(tallest, Y(x, z));
            Debug.Log($"GROUND HEIGHTS summit {Y(Sites.Summit.x, Sites.Summit.y)}, next {tallest}");
            return;
        }

        Shot("shore", camp.x, camp.z, 1.65f, -4, 60);
        Shot("forest-edge", camp.x + 60, camp.z + 20, 1.65f, -2, 75);
        Shot("overlook", 1300, 900, 40, 3, 237);

        // 5 m from the foot of the tallest wall that can be reached on foot.
        var up = new Vector3(-0.55f, 0, 0.84f);
        var wall = new Vector3(1163.64f, 0, 1705.45f) - up * 5;
        float yaw = Mathf.Atan2(up.x, up.z) * Mathf.Rad2Deg;
        Shot("wall", wall.x, wall.z, 1.65f, -32, yaw + 15);
        Shot("wall-60m", wall.x - up.x * 55, wall.z - up.z * 55, 3, -15, yaw);
    }
}
