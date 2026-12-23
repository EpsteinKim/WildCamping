using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// The three rods in the game's light at the lake, without play mode, in a new folder Logs/rods/NN. The scene is not saved.
/// Tools/unity.sh RodCheck.Eye "RODS SEEN": as the player holds them. RodCheck.Close: the reel 40 cm from the eye. RodCheck.Rings: a guide, the far blank bent.
public static class RodCheck
{
    static string folder;
    static Camera cam;
    static Terrain ground;

    public static void Eye() => Run(rod => { Bend(rod, 0.35f); Shot(rod.name + "_eye", 2560, 1440, 60, 14); });
    public static void Close() => Run(rod =>
    {
        Bend(rod, 0.1f);
        var at = rod.foot.position + rod.transform.TransformVector(new Vector3(0, -0.045f, 0.03f));
        Aim(rod.name + "_close", at + cam.transform.TransformDirection(new Vector3(-0.3f, 0.22f, -0.16f)), at, 32);
    });
    public static void Rings() => Run(rod =>
    {
        Bend(rod, 1);
        var g = rod.guides[1].position;
        Aim(rod.name + "_ring", g + cam.transform.TransformDirection(new Vector3(-0.22f, 0.08f, -0.24f)), g, 24);
        if (rod.name == "rod_float") Aim(rod.name + "_bent", rod.transform.position + cam.transform.TransformDirection(new Vector3(-3.2f, 0.5f, 0.8f)), rod.transform.TransformPoint(0, 0, rod.length * 0.45f), 55);
    });

    static void Run(System.Action<RodModel> look)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var rods = RodBuilder.Make(); // after the scene: opening one unloads them
        var player = GameObject.Find("Player");
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        Object.FindAnyObjectByType<Day>().Show(11);
        cam = Camera.main;
        float Y(Vector3 q) => ground.SampleHeight(q) + ground.transform.position.y;
        var p = player.transform.position;
        while (Y(p) > -0.1f) p.x -= 0.2f;
        p.y = Y(p);
        player.transform.SetPositionAndRotation(p, Quaternion.Euler(0, -90, 0));
        cam.transform.localRotation = Quaternion.Euler(8, 0, 0);
        int n = 1;
        while (Directory.Exists(folder = $"Logs/rods/{n:00}")) n++;
        Directory.CreateDirectory(folder);
        foreach (var prefab in rods)
        {
            var rod = Object.Instantiate(prefab, cam.transform);
            rod.name = prefab.name;
            rod.transform.SetLocalPositionAndRotation(new Vector3(0.18f, -0.27f, 0.4f), Quaternion.Euler(-32, -5, 0)); // Angler.PoseRod
            look(rod);
            Object.DestroyImmediate(rod.gameObject);
        }
        Debug.Log($"RODS SEEN {Path.GetFullPath(folder)}");
    }

    /// Bent as under a steady pull of the tip down, `how` 1 for much. The curve grows with the cube of the way out, and the blank keeps its length.
    static void Bend(RodModel rod, float how)
    {
        const int N = 200;
        var p = new Vector3[N + 1];
        float angle = 0, step = (rod.length - rod.free) / N;
        p[0] = new Vector3(0, 0, rod.free);
        for (int i = 1; i <= N; i++) { float t = (float)i / N; angle += how * 2.6f * t * t * (1 - t) * 6 / N; p[i] = p[i - 1] + new Vector3(0, -Mathf.Sin(angle), Mathf.Cos(angle)) * step; }
        Vector3 Curve(float z) { if (z <= rod.free) return new Vector3(0, 0, z); float at = (z - rod.free) / step; int i = Mathf.Min(N - 1, (int)at); return Vector3.LerpUnclamped(p[i], p[i + 1], at - i); }
        rod.Lay(Curve, cam);
        // The skin must follow the curve and have no step or corner, above all where the blank leaves the grip.
        float off = 0, step2 = 0; var last = rod.Bent(new Vector3(0, 0, rod.free - 0.05f), out _); var ahead = Vector3.forward; float corner = 0;
        for (float z = rod.free - 0.049f; z < rod.length; z += 0.001f)
        {
            var q = rod.Bent(new Vector3(0, 0, z), out _);
            off = Mathf.Max(off, Vector3.Distance(q, Curve(z)));
            step2 = Mathf.Max(step2, Mathf.Abs(Vector3.Distance(q, last) - 0.001f));
            corner = Mathf.Max(corner, Vector3.Angle(q - last, ahead));
            (ahead, last) = (q - last, q);
        }
        string told = $"{rod.name} bent {how}: skin {off * 1000:0.0} mm off the curve, longest step {step2 * 1000:0.00} mm, sharpest corner {corner:0.0} degrees a mm";
        if (off > 0.012f || step2 > 0.0003f || corner > 1.5f) Debug.LogError("ROD WRONG " + told); else Debug.Log("ROD BEND " + told);
    }

    static void Aim(string name, Vector3 eye, Vector3 at, float lens)
    {
        var (was, turn) = (cam.transform.position, cam.transform.rotation);
        var held = cam.transform.Cast<Transform>().ToArray();
        foreach (var t in held) t.SetParent(null, true);
        cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
        Shot(name, 1920, 1080, lens);
        cam.transform.SetPositionAndRotation(was, turn);
        foreach (var t in held) t.SetParent(cam.transform, true);
    }

    static void Shot(string name, int wide, int high, float lens, int frames = 12)
    {
        var rt = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var (was, near) = (cam.fieldOfView, cam.nearClipPlane);
        (cam.targetTexture, cam.fieldOfView, cam.nearClipPlane) = (rt, lens, Mathf.Min(near, 0.05f));
        BodyCheck.Render(cam, frames);
        RenderTexture.active = rt;
        var picture = new Texture2D(wide, high, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
        File.WriteAllBytes($"{folder}/{name}.png", picture.EncodeToPNG());
        RenderTexture.active = null;
        (cam.targetTexture, cam.fieldOfView, cam.nearClipPlane) = (null, was, near);
        Object.DestroyImmediate(picture); rt.Release();
    }
}
