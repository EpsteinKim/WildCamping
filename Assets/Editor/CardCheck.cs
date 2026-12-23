using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Grey cards (18 %) on the beach: how much light a surface gets in the sun, behind a trunk, turned from the sun and facing down, in cd/m2 before exposure; and the forest's edge at the same hours. Logs/cards.
/// Tools/unity.sh CardCheck.Run "CARDS SEEN"; Bare: without waiting for the sky's light, as the picture tools drew before SkyWait.
public static class CardCheck
{
    public static void Bare() { SkyWait.Off = true; Run(); }

    /// Full moon, new moon, half moon and closed cloud.
    public static void Night() { night = true; Run(); }
    static bool night;

    public static void Run()
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        string folder = SkyWait.Off ? "Logs/cards/bare" : "Logs/cards/waited";
        Directory.CreateDirectory(folder);
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        ShaderUtil.allowAsyncCompilation = false;
        var profile = Object.FindAnyObjectByType<Wind>().GetComponent<Volume>().profile;
        if (profile.TryGet(out Exposure eye)) eye.adaptationMode.Override(AdaptationMode.Fixed);
        var (cam, day, ground) = (Camera.main, Object.FindAnyObjectByType<Day>(), GameObject.Find("Ground").GetComponent<Terrain>());
        float Up(float x, float z) => ground.SampleHeight(new Vector3(x, 0, z)) + Landscape.Bottom;
        var beach = GameObject.Find("Player").transform.position;
        while (Up(beach.x, beach.z) > 0.25f) beach.x -= 0.2f;
        beach.y = Up(beach.x, beach.z);
        foreach (var r in cam.transform.root.GetComponentsInChildren<Renderer>()) r.enabled = false;
        cam.transform.SetParent(null);
        Object.FindAnyObjectByType<Trees>().Spawn();

        var grey = new Material(Shader.Find("HDRP/Lit"));
        grey.SetColor("_BaseColor", new Color(0.18f, 0.18f, 0.18f).gamma); grey.SetFloat("_Smoothness", 0);
        var card = GameObject.CreatePrimitive(PrimitiveType.Cube); card.transform.localScale = new Vector3(0.2f, 0.2f, 0.004f); // faces along its z
        var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder); trunk.transform.localScale = new Vector3(0.5f, 4, 0.5f);
        foreach (var o in new[] { card, trunk }) o.GetComponent<Renderer>().sharedMaterial = grey;

        // For the cards: the light as it is, times one known exposure, with nothing done to it afterwards.
        var plain = new GameObject("plain").AddComponent<Volume>(); (plain.isGlobal, plain.priority) = (true, 1e5f);
        var flat = plain.profile;
        foreach (var t in new[] { typeof(Tonemapping), typeof(ColorAdjustments), typeof(WhiteBalance), typeof(LiftGammaGain), typeof(ShadowsMidtonesHighlights), typeof(SplitToning), typeof(ColorCurves), typeof(ChannelMixer), typeof(Bloom), typeof(Vignette), typeof(FilmGrain) }) flat.Add(t, true);
        var set = flat.Add<Exposure>(true); set.mode.value = ExposureMode.Fixed; set.compensation.value = 0;

        foreach (var (name, hour, ev, least, most, cloud) in night
            ? new[] { ("2400-full", 24f, 0f, 0.93f, 1f, false), ("2400-new", 24f, 0f, 0f, 0.05f, false), ("2130-half", 21.5f, 0f, 0.4f, 0.6f, false), ("2130-cloud", 21.5f, 0f, 0f, 1f, true) }
            : new[] { ("1200", 12f, 14f, 0f, 1f, false), ("1742", 17.7f, 12f, 0f, 1f, false), ("2130", 21.5f, 0f, 0.4f, 0.75f, false) })
        {
            double clock = Enumerable.Range(2, 400).Select(d => d * 24 + (double)hour).First(c => Weather.At(c) is var w && (cloud ? w.Cloud > 0.7f : w.Cloud + w.High + w.Wet < 0.05f) && Moon.Lit(c) >= least && Moon.Lit(c) <= most);
            day.Show(clock);
            var light = day.sun.shadows == LightShadows.None ? day.moon : day.sun;
            Vector3 toLight = -light.transform.forward, along = Vector3.ProjectOnPlane(toLight, Vector3.up).normalized;

            plain.enabled = false; card.SetActive(false); trunk.SetActive(false);
            cam.fieldOfView = 65;
            cam.transform.SetPositionAndRotation(new Vector3(1110, Up(1110, 130) + 1.65f, 130), Quaternion.Euler(-2, 45, 0));
            Draw(cam, 1600, 900, 16, RenderTextureFormat.ARGB32, $"{folder}/edge-{name}.jpg");

            plain.enabled = true; set.fixedExposure.value = ev; card.SetActive(true);
            var at = beach + Vector3.up * 0.6f;
            string said = "";
            foreach (var (what, way, shaded) in new[] { ("sun", Vector3.up, false), ("behind a trunk", Vector3.up, true), ("turned away", -along, false), ("down", Vector3.down, false) })
            {
                trunk.SetActive(shaded); trunk.transform.position = beach + along * 0.8f + Vector3.up * 3.5f;
                card.transform.SetPositionAndRotation(at, Quaternion.LookRotation(way, Mathf.Abs(way.y) > 0.5f ? along : Vector3.up));
                // From the side, low over the card, so that the camera's own place does not matter.
                var side = Vector3.Cross(along, Vector3.up);
                cam.fieldOfView = 12;
                cam.transform.position = at + (way + side * 0.6f).normalized * 0.45f;
                cam.transform.LookAt(at + way * 0.002f, Mathf.Abs(way.y) > 0.5f ? along : Vector3.up);
                var c = Draw(cam, 640, 360, 10, RenderTextureFormat.ARGBFloat, null) * 1.2f * Mathf.Pow(2, ev);
                said += $", {what} {c.r:0.#####} {c.g:0.#####} {c.b:0.#####}";
            }
            Debug.Log($"CARDS {(SkyWait.Off ? "bare" : "waited")} {name}, light {Mathf.Asin(toLight.y) * Mathf.Rad2Deg:0} deg up{said}");
        }
        Debug.Log($"CARDS SEEN {folder} {watch.Elapsed.TotalSeconds:0.0} s");
    }

    static Color Draw(Camera cam, int wide, int high, int frames, RenderTextureFormat format, string file)
    {
        var rt = new RenderTexture(wide, high, 24, format, file == null ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB);
        (cam.targetTexture, cam.nearClipPlane) = (rt, 0.03f);
        for (int i = 0; i < frames; i++) { MirrorBuilder.Fresh(); cam.Render(); }
        RenderTexture.active = rt;
        var picture = new Texture2D(wide, high, file == null ? TextureFormat.RGBAFloat : TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
        RenderTexture.active = null;
        if (file != null) File.WriteAllBytes(file, picture.EncodeToJPG(93));
        var middle = picture.GetPixels(wide / 2 - 20, high / 2 - 20, 40, 40);
        var mean = new Color(middle.Average(c => c.r), middle.Average(c => c.g), middle.Average(c => c.b));
        cam.targetTexture = null; Object.DestroyImmediate(picture); rt.Release();
        return mean;
    }
}
