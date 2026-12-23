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

    public static void Eye() => Run(Held);
    public static void Evening() => Run(Held, 19);
    /// The lantern on the ground beside the feet.
    public static void Night() => Run(Held, 22.5f, true);

    static void Held(RodModel rod)
    {
        Bend(rod, 0.35f);
        var line = Line(rod);
        Shot(rod.name + "_eye", 2560, 1440, 60, 14);
        Object.DestroyImmediate(line);
    }

    /// Laid on the bank by the camp, late in the day, near and then as it is drawn from far.
    public static void Rest() => Run(Laid, 17);

    /// From the reel through every ring and out to the water.
    static GameObject Line(RodModel rod)
    {
        var go = new GameObject("line", typeof(LineRenderer));
        var line = go.GetComponent<LineRenderer>();
        var out_ = cam.transform.position + Quaternion.Euler(0, cam.transform.eulerAngles.y, 0) * new Vector3(0, 0, 9);
        out_.y = 0;
        var way = new Vector3[rod.guides.Length + 2];
        rod.Thread(way);
        var points = way.Concat(Enumerable.Range(1, 30).Select(i => Vector3.Lerp(rod.guides[^1].position, out_, i / 30f) + Vector3.down * (0.5f * Mathf.Sin(Mathf.PI * i / 30f)))).ToArray();
        (line.sharedMaterial, line.widthMultiplier, line.positionCount, line.shadowCastingMode) = (cam.GetComponentInParent<Angler>().lineSkin, 0.0012f, points.Length, UnityEngine.Rendering.ShadowCastingMode.Off);
        line.SetPositions(points);
        return go;
    }

    /// The butt on the bank, the blank in the rest 45 cm up, seen from where the angler stands beside it: a step off, and three.
    static void Laid(RodModel rod)
    {
        cam.transform.position = home + Vector3.up * 1.65f;
        Bend(rod, 0.05f);
        rod.transform.SetParent(null, true);
        var level = Quaternion.Euler(0, cam.transform.eulerAngles.y, 0);
        var butt = cam.transform.position + level * new Vector3(0.5f, 0, 0.7f);
        butt.y = Y(butt) + 0.02f;
        var way = level * new Vector3(-0.35f, 0, 1).normalized;
        float reach = rod.fork.localPosition.z - rod.tail.localPosition.z;
        var fork = butt + way * Mathf.Sqrt(reach * reach - 0.45f * 0.45f) + Vector3.up * 0.45f;
        rod.transform.rotation = Quaternion.LookRotation(fork - butt);
        rod.transform.position += butt - rod.tail.position;
        var rest = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Tackle/tackle.fbx").transform.Find("rest").gameObject);
        rest.transform.SetPositionAndRotation(rod.fork.position + Vector3.down * 0.008f, Quaternion.LookRotation(way));
        rest.transform.localScale = new Vector3(1, rod.fork.position.y - Y(rod.fork.position) + 0.1f, 1); // as Angler.LayDown
        var steel = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Rods/frame.mat");
        rest.GetComponent<Renderer>().sharedMaterials = rest.GetComponent<Renderer>().sharedMaterials.Select(_ => steel).ToArray();
        var line = Line(rod);
        Aim(rod.name + "_laid", cam.transform.position, rod.transform.TransformPoint(0, 0, 0.5f), 50);
        if (rod.name == "rod_float") { Far(rod, true); Aim(rod.name + "_far", butt - way * 4.7f + Vector3.up * 1.65f, rod.transform.TransformPoint(0, 0, 1.4f), 60); }
        Object.DestroyImmediate(line); Object.DestroyImmediate(rest);
    }
    /// Every skin would be drawn at once here, near and far (BodyCheck.Render).
    static void Far(RodModel rod, bool far) { foreach (var s in rod.GetComponentsInChildren<SkinnedMeshRenderer>()) s.enabled = s.name.EndsWith("_far") == far; }
    static Vector3 home;
    static float Y(Vector3 q) => ground.SampleHeight(q) + ground.transform.position.y;
    public static void Close() => Run(rod =>
    {
        Bend(rod, 0.1f);
        var line = Line(rod);
        var at = rod.foot.position + rod.transform.TransformVector(new Vector3(0, -0.045f, 0.03f));
        Aim(rod.name + "_close", at + cam.transform.TransformDirection(new Vector3(-0.3f, 0.22f, -0.16f)), at, 32);
        Object.DestroyImmediate(line);
    });
    /// Where the line leaves the reel, from the side away from the crank, and where it leaves the tip.
    public static void Ends() => Run(rod =>
    {
        Bend(rod, 0.35f);
        var line = Line(rod);
        Vector3 at = rod.wound.position, tip = rod.guides[^1].position;
        Aim(rod.name + "_wound", at + rod.transform.TransformDirection(rod.name == "rod_fly" ? new Vector3(0.12f, -0.16f, 0.2f) : new Vector3(0.24f, 0.02f, 0.12f)), at, 22);
        if (rod.name != "rod_lure") Aim(rod.name + "_tip", tip + cam.transform.TransformDirection(new Vector3(-0.2f, 0.02f, -0.12f)), tip, 16);
        Object.DestroyImmediate(line);
    });
    public static void Rings() => Run(rod =>
    {
        Bend(rod, 1);
        var g = rod.guides[1].position;
        Aim(rod.name + "_ring", g + cam.transform.TransformDirection(new Vector3(-0.22f, 0.08f, -0.24f)), g, 24);
        if (rod.name == "rod_float") Aim(rod.name + "_bent", rod.transform.position + cam.transform.TransformDirection(new Vector3(-3.2f, 0.5f, 0.8f)), rod.transform.TransformPoint(0, 0, rod.length * 0.45f), 55);
    });

    static void Run(System.Action<RodModel> look, float hour = 11, bool lantern = false)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var rods = RodBuilder.Make(); // after the scene: opening one unloads them
        var player = GameObject.Find("Player");
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        Object.FindAnyObjectByType<Day>().Show(hour);
        cam = Camera.main;
        var p = player.transform.position;
        home = p; home.y = Y(p);
        while (Y(p) > -0.1f) p.x -= 0.2f;
        p.y = Y(p);
        player.transform.SetPositionAndRotation(p, Quaternion.Euler(0, -90, 0));
        cam.transform.localRotation = Quaternion.Euler(8, 0, 0);
        if (lantern)
        {
            var lamp = Object.FindAnyObjectByType<Lantern>();
            var on = p + new Vector3(-0.5f, 0, -0.7f);
            lamp.lantern.position = new Vector3(on.x, Mathf.Max(Y(on), 0) + 0.02f, on.z);
            lamp.flame.enabled = true;
            foreach (Transform c in lamp.flame.transform) c.gameObject.SetActive(true);
            lamp.flame.intensity = Mathf.Max(lamp.flame.intensity, 2);
        }
        int n = 1;
        while (Directory.Exists(folder = $"Logs/rods/{n:00}")) n++;
        Directory.CreateDirectory(folder);
        foreach (var prefab in rods)
        {
            var rod = Object.Instantiate(prefab, cam.transform);
            rod.name = prefab.name;
            rod.transform.SetLocalPositionAndRotation(new Vector3(0.18f, -0.27f, 0.4f), Quaternion.Euler(-32, -5, 0)); // Angler.PoseRod
            Far(rod, false);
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
