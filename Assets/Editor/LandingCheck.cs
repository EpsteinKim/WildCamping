using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// Fish in the hands without play mode, in a new folder Logs/landing/NN. The scene is not saved, and may be older than the code.
/// Tools/unity.sh LandingCheck.Hold "LANDING SEEN": big ones on the bank and in the boat, letting go, the smelt. LandingCheck.Water: what the lake mirrors when the hour leaps.
public static class LandingCheck
{
    const BindingFlags Own = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static Camera cam;
    static RenderTexture rt;
    static Angler angler;
    static Hands hands;
    static GameObject player;
    static Terrain ground;
    static string folder;

    static float Ground(Vector3 p) => ground.SampleHeight(p) + ground.transform.position.y;
    static void Set(object on, string field, object to) => on.GetType().GetField(field, Own).SetValue(on, to);
    static T Of<T>(object on, string field) => (T)on.GetType().GetField(field, Own).GetValue(on);

    static void Open(double hour)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        player = GameObject.Find("Player");
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        foreach (var old in new Component[] { player.GetComponent<Baiting>(), player.GetComponent<Rods>(), player.GetComponent<Hands>() }) if (old) Object.DestroyImmediate(old);
        BodyBuilder.Add(player, ground);
        TackleBuilder.Add(player, ground);
        Object.FindAnyObjectByType<Trees>().Spawn();
        Object.FindAnyObjectByType<Day>().Show(hour);
        Physics.SyncTransforms();
        cam = Camera.main;
        rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        int n = 1;
        while (Directory.Exists(folder = $"Logs/landing/{n:00}")) n++;
        Directory.CreateDirectory(folder);
        angler = player.GetComponent<Angler>();
        hands = player.GetComponent<Hands>();
        angler.bot = true;
        typeof(Angler).GetMethod("Start", Own).Invoke(angler, null);
        hands.Setup();
        var p = player.transform.position;
        while (Ground(p) > -0.1f) p.x -= 0.2f;
        p.y = Ground(p);
        player.transform.SetPositionAndRotation(p, Quaternion.Euler(0, -60, 0));
        cam.transform.localRotation = Quaternion.Euler(6, 0, 0);
        Step(1);
    }

    static void Step(float seconds) { for (float t = 0; t < seconds; t += 1 / 60f) { angler.Tick(1 / 60f); hands.Draw(1 / 60f); } }

    static void Shot(string name, int frames = 24)
    {
        cam.targetTexture = rt;
        cam.fieldOfView = 60;
        BodyCheck.Render(cam, frames);
        RenderTexture.active = rt;
        var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        File.WriteAllBytes($"{folder}/{name}.jpg", image.EncodeToJPG(92));
        Object.DestroyImmediate(image);
        RenderTexture.active = null;
    }

    /// As if it had just been drawn to the feet.
    static void Land(string kind, float kg, float wait)
    {
        typeof(Angler).GetMethod("NewRig", Own).Invoke(angler, null);
        var who = Species.Of(kind);
        Set(angler, "kind", kind);
        Set(angler, "kg", kg);
        Of<Fish>(angler, "fish").gameObject.SetActive(false);
        Set(angler, "fish", Of<Fish[]>(angler, "shoal")[System.Array.IndexOf(Species.Models, who.model)]);
        Set(angler, "over", 1e9f);
        Angler.Catches.Add(new Catch { kind = kind, kg = kg, released = who.spared });
        typeof(FishingSim).GetProperty("Fish").SetValue(angler.Sim, FishState.Landed);
        Step(wait);
        var fish = Of<Fish>(angler, "fish");
        Debug.Log($"LANDED {kind} {kg} kg, {fish.Length:0.00} m, big {angler.Big}, carried {angler.Carried:0.0}, stem {cam.transform.InverseTransformPoint(angler.Stem.position)}, belly {cam.transform.InverseTransformPoint(angler.Cradle)}");
    }

    static void Release()
    {
        angler.Reel = true; Step(1 / 60f); angler.Reel = false;
        Debug.Log($"LANDED kneels {angler.Kneeling}");
    }

    public static void Hold()
    {
        Open(33.5);
        Land("잉어", 4.5f, 3); Shot("1-carp");
        Land("빙어", 0.018f, 3); Shot("2-smelt");
        Land("열목어", 1.9f, 3); Release(); Step(4); Shot("3-lenok-held-in-water");
        Step(12);
        var boat = Object.FindAnyObjectByType<Boat>();
        boat.Lay(new Pose(new Vector3(800, 0, 40), Quaternion.Euler(0, -90, 0)));
        typeof(Rower).GetProperty("Under", Own).SetValue(null, boat);
        var seat = boat.transform.TransformPoint((Vector3)typeof(Rower).GetField("Seat", Own).GetValue(null));
        player.GetComponent<Walker>().Seated = true;
        cam.transform.localPosition = Vector3.up;
        player.transform.SetPositionAndRotation(seat + Vector3.down, Quaternion.Euler(0, -90, 0));
        Step(1);
        Land(Species.Taimen, 6.6f, 3); Shot("4-taimen-boat");
        Release(); Step(5); Shot("5-taimen-let-go");
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }

    /// The picture that the water mirrors is taken at night, then again by day; each time the lake is looked at by day.
    public static void Water()
    {
        Open(46);
        foreach (var part in Object.FindObjectsByType<Mirror>()) Debug.Log("LANDED mirror of " + part.water.name);
        var mirror = Object.FindObjectsByType<Mirror>().First(m => m.water == angler.water);
        var probe = mirror.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalReflectionData>();
        player.transform.rotation = Quaternion.Euler(0, -90, 0);
        Step(0.5f);
        float high = cam.transform.position.y;
        mirror.transform.position = cam.transform.position + Vector3.down * 2 * high;
        probe.influenceVolume.boxSize = new Vector3(probe.influenceVolume.boxSize.x, 2 * (high + Mirror.Above), probe.influenceVolume.boxSize.z);
        probe.settingsRaw.timeSlicing = false;
        probe.enabled = true;
        var day = Object.FindAnyObjectByType<Day>();
        cam.targetTexture = rt;
        foreach (var (name, hour) in new[] { ("night", 46.0), ("day", 33.5) })
        {
            day.Show(hour);
            for (int i = 0; i < 6; i++) cam.Render();
            probe.RequestRenderNextUpdate();
            for (int i = 0; i < 6; i++) cam.Render();
            day.Show(33.5);
            Shot($"mirror-of-the-{name}", 40);
        }
        Debug.Log("LANDING SEEN " + Path.GetFullPath(folder));
    }
}
