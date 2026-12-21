using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;

/// The swallows over the lake below the camp, in fair weather (high) and with rain coming (low over the water). Logs/swallows/NN.
/// Tools/unity.sh SwallowCheck.See "SWALLOWS SEEN"
public static class SwallowCheck
{
    public static void See()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var player = GameObject.Find("Player");
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        WildlifeBuilder.Add(player, ground);
        var w = Object.FindAnyObjectByType<Wildlife>();
        Object.DestroyImmediate(player.GetComponent<Angler>());
        var cam = Camera.main;
        w.water.decalRegionAnchor = cam.transform;
        Wildlife.Hour = () => 15;
        int day = 1;
        while (Tomorrow.Rain(day * 24 + 15)) day++; // a fair day with a fair one after it
        Save.Clock = () => day * 24 + 15;
        Object.FindAnyObjectByType<Day>().Show(day * 24 + 15);
        w.Begin();
        int n = 1; string folder;
        while (Directory.Exists(folder = $"Logs/swallows/{n:00}")) n++;
        Directory.CreateDirectory(folder);
        var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        var shore = player.transform.position;
        while (ground.SampleHeight(shore) + ground.transform.position.y > -0.05f) shore.x -= 0.3f;
        var swallows = w.Get<Swallows>();
        foreach (var (name, cloud) in new[] { ("1-fair-high", 0f), ("2-rain-coming-low", 0.8f) })
        {
            Weather.Now = new Weather.Sky { Cloud = cloud, Wind = 1 };
            typeof(Swallows).GetProperty("Height").SetValue(swallows, cloud > 0 ? 1.2f : 22f);
            swallows.Come(new Vector3(shore.x - 30, 0, shore.z));
            for (float t = 0; t < 6; t += 1 / 60f) swallows.Tick(1 / 60f);
            var middle = swallows.Places.Aggregate(Vector3.zero, (a, p) => a + p) / swallows.Places.Count();
            cam.transform.position = new Vector3(shore.x + 3, Mathf.Max(ground.SampleHeight(shore) + ground.transform.position.y, 0) + 1.7f, shore.z);
            cam.transform.LookAt(middle);
            cam.fieldOfView = 45;
            cam.targetTexture = rt;
            BodyCheck.Render(cam, 20);
            RenderTexture.active = rt;
            image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            File.WriteAllBytes($"{folder}/{name}.jpg", image.EncodeToJPG(90));
            RenderTexture.active = null;
            Debug.Log($"SWALLOWS {name}: height {swallows.Height:0.0} m, birds at {string.Join(" ", swallows.Places.Select(p => p.y.ToString("0.0")))}");
            if (cloud > 0)
            {
                // One close by, from the side, to see the shape.
                var one = swallows.Places.First();
                cam.transform.position = one + new Vector3(0.2f, 0.15f, 1.6f);
                cam.transform.LookAt(one);
                cam.fieldOfView = 35;
                BodyCheck.Render(cam, 12);
                RenderTexture.active = rt;
                image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                File.WriteAllBytes($"{folder}/3-close.jpg", image.EncodeToJPG(90));
                RenderTexture.active = null;
            }
            // Away before the next weather.
            Wildlife.Hour = () => 23; swallows.Tick(0.02f); Wildlife.Hour = () => 15;
        }
        Debug.Log("SWALLOWS SEEN " + Path.GetFullPath(folder));
    }
}
