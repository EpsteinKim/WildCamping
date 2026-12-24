using System;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;

/// The lower brook from where one stands to fish, without play mode, at 1440p, in a new folder Logs/brook/NN-<name>. Stones and water are made anew in the saved scene, which is not saved.
/// Tools/unity.sh BrookCheck.Noon "BROOK SEEN", and the same with Dusk: five pictures a run.
public static class BrookCheck
{
    static Terrain ground;

    static Vector3 On(Vector2 p)
    {
        float y = ground.SampleHeight(new Vector3(p.x, 0, p.y)) + ground.transform.position.y;
        if (Physics.Raycast(new Vector3(p.x, y + 2, p.y), Vector3.down, out var hit, 4) && hit.collider is not CharacterController) y = Mathf.Max(y, hit.point.y);
        return new Vector3(p.x, y + 1.65f, p.y);
    }

    /// What is drawn runs as fast as what drifts on it, and its ripples are nowhere pressed together.
    static void Agrees()
    {
        float worst = 0, least = 9, most = 0;
        for (int i = 1; i < Brook.Down.Length; i++)
        {
            float share = (Brook.Down[i].laid - Brook.Down[i - 1].laid) / (Brook.Down[i].s - Brook.Down[i - 1].s);
            (least, most) = (Mathf.Min(least, share), Mathf.Max(most, share));
        }
        foreach (var water in GameObject.Find("Stream").GetComponentsInChildren<MeshFilter>().Where(m => m.name == "water" && m.transform.parent.name.StartsWith("Lower")))
        {
            var mesh = water.sharedMesh;
            var (points, colours) = (mesh.vertices, mesh.colors);
            for (int i = 0; i < points.Length; i++)
            {
                var drift = Brook.Drift(points[i]);
                if (drift == Vector3.zero) continue; // the sheet reaches a little over the bank
                worst = Mathf.Max(worst, Mathf.Abs(drift.magnitude / Stream.Flow - colours[i].r * 5));
            }
        }
        Debug.Log($"BROOK pattern on a metre {least:0.00} to {most:0.00}, drawn and drifting differ by at most {worst:0.00} m/s");
        if (least < 0.5f || most > 1.05f || worst > 0.4f) throw new Exception("the surface and what drifts on it do not agree");
    }

    /// From a bank `s` metres down the brook to its water `ahead` metres further up. `later`: seconds on.
    static void Look(string name, double hour, params (string name, float s, float side, float ahead, float later)[] places)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        StreamBuilder.Again(ground);
        Agrees();
        UnityEngine.Object.FindAnyObjectByType<Trees>().Spawn();
        UnityEngine.Object.FindAnyObjectByType<Day>().Show(hour);
        Physics.SyncTransforms();
        var cam = Camera.main;
        foreach (Transform child in cam.transform.Cast<Transform>().ToArray()) child.gameObject.SetActive(false);
        var rt = cam.targetTexture = new RenderTexture(2560, 1440, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.fieldOfView = 65;
        string folder;
        int n = 1;
        while (Directory.Exists(folder = $"Logs/brook/{n:00}-{name}")) n++;
        Directory.CreateDirectory(folder);
        foreach (var (title, s, side, ahead, later) in places)
        {
            var rock = StreamBuilder.Blocks[StreamBuilder.Blocks.Count / 2];
            float from = title == "rock" ? Brook.Down.OrderBy(d => (d.at - rock).sqrMagnitude).First().s + 4 : s, on = title == "rock" ? 3 : ahead;
            var k = Brook.Down.First(d => d.s >= from);
            var to = Brook.Down.First(d => d.s >= Mathf.Max(0, from - on));
            var at = On(k.at + new Vector2(k.along.y, -k.along.x) * (side * (k.half + 0.4f)));
            if (title.StartsWith("knees")) at.y -= 0.65f;
            cam.transform.root.position = at - Vector3.up * 1.65f;
            cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(new Vector3(to.at.x, to.level, to.at.y) - at));
            for (int i = 0; i < 26; i++)
            {
                float time = 37 + later + i / 60f;
                Shader.SetGlobalVector("_Brook", new Vector4(0.85f, time, time * 0.85f, 0));
                cam.Render();
            }
            RenderTexture.active = rt;
            var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes($"{folder}/{title}.jpg", image.EncodeToJPG(92));
            UnityEngine.Object.DestroyImmediate(image);
            Debug.Log($"BROOK {title}: {k.deep:0.00} m deep, surface {to.pace:0.00} m/s, {Brook.Pace(Brook.Down, to, 0, to.at):0.00} in the middle");
        }
        Debug.Log($"BROOK SEEN {Path.GetFullPath(folder)}");
    }

    /// Kneeling at the brook: the water an arm's length off.
    public static void Knees() => Look("knees", 12.3, ("knees-glide", 369, 1, 1.5f, 0), ("knees-riffle", 410, -1, 1.5f, 0), ("knees-mouth", 438, 1, 1.5f, 0), ("glide", 369, 1, 12, 0));
    public static void Noon() => Look("noon", 12.3, ("glide", 369, 1, 12, 0), ("riffle", 410, -1, 9, 0), ("pool", 300, 1, 9, 0), ("mouth", 438, 1, 5, 0), ("rock", 0, 1, 0, 0));
    public static void Dusk() => Look("dusk", 18.3, ("glide", 369, 1, 12, 0), ("riffle", 410, -1, 9, 0), ("pool", 300, 1, 9, 0), ("mouth", 438, 1, 5, 0), ("down", 340, -1, -14, 0));
}
