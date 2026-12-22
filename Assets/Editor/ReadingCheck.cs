using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Reading the water from the bank: what a player scanning the lake sees of feeding fish at 10, 25 and 50 m, at dawn, noon and dusk.
/// Tools/unity.sh ReadingCheck.Dawn "READING SEEN" (and Noon, Dusk): pictures in Logs/reading/NN. The scene is not saved.
public static class ReadingCheck
{
    static Camera cam;
    static Wildlife w;
    static RenderTexture rt;
    static string folder;

    public static void Dawn() => Run(5.6);
    public static void Noon() => Run(12.5);
    public static void Dusk() => Run(19.3);
    /// The same in a drizzle and in steady rain (Weather: 0.25 and 1), in the afternoon: can a rise be told from the drops?
    public static void LightRain() => Run(15, 0.25f);
    public static void HeavyRain() => Run(15, 1);

    /// The moon through its month at 23:00: its face (MoonSky, the disc close with a long lens) and its light on the lake from the bank (MoonWater).
    public static void MoonSky() => MoonShots(true);
    public static void MoonWater() => MoonShots(false);

    static void MoonShots(bool sky)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var player = GameObject.Find("Player");
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        BodyBuilder.Add(player, ground);
        Object.FindAnyObjectByType<Trees>().Spawn();
        var p = player.transform.position;
        while (ground.SampleHeight(p) + ground.transform.position.y > 0.05f) p.x -= 0.25f;
        p.x += 1; p.y = ground.SampleHeight(p) + ground.transform.position.y;
        player.transform.position = p;
        cam = Camera.main;
        rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = rt;
        int n = 1;
        while (Directory.Exists(folder = $"Logs/reading/moon-{n:00}")) n++;
        Directory.CreateDirectory(folder);
        var day = Object.FindAnyObjectByType<Day>();
        DayBuilder.Phases(day.moon); // the scene may be older than DayBuilder
        if (File.Exists("Logs/reading/moon-test"))
        {
            // Which way round HDRP's phase runs, and how bright the shaded disc is.
            var more = day.moon.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
            day.Show(25 * 24 + 23);
            cam.fieldOfView = 4; cam.transform.rotation = Quaternion.LookRotation(-day.moon.transform.forward);
            foreach (float ph in new[] { 0f, 0.25f, 0.5f })
            {
                more.moonPhase = ph;
                for (int i = 0; i < 30; i++) cam.Render();
                RenderTexture.active = rt; var im = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); im.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); File.WriteAllBytes($"{folder}/test-phase-{ph:0.00}.jpg", im.EncodeToJPG(92)); Object.DestroyImmediate(im); RenderTexture.active = null;
            }
            Debug.Log("READING SEEN " + Path.GetFullPath(folder));
            return;
        }
        // Nights in the first two months nearest to each share lit, dry ones.
        var wanted = sky ? new[] { 0f, 0.25f, 0.5f, 0.75f, 1f } : new[] { 0f, 0.5f, 1f };
        foreach (float want in wanted)
        {
            double clock = Enumerable.Range(1, 59).Select(d => d * 24 + 23.0).Where(c => Weather.At(c).Cloud < 0.2f).OrderBy(c => System.Math.Abs(Moon.Lit(c) - want)).First();
            day.Show(clock);
            var toMoon = -day.moon.transform.forward;
            if (sky) { cam.fieldOfView = 4; cam.transform.rotation = Quaternion.LookRotation(toMoon); }
            else { cam.fieldOfView = 60; var flat = new Vector3(toMoon.x, 0, toMoon.z).normalized; cam.transform.rotation = Quaternion.LookRotation(flat + Vector3.down * 0.12f); }
            for (int i = 0; i < 40; i++) cam.Render();
            BodyCheck.Render(cam, 1);
            RenderTexture.active = rt; var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); File.WriteAllBytes($"{folder}/lit-{Moon.Lit(clock):0.00}-day-{(int)(clock / 24)}.jpg", image.EncodeToJPG(92)); Object.DestroyImmediate(image); RenderTexture.active = null;
            Debug.Log($"READING moon on day {(int)(clock / 24)}: lit {Moon.Lit(clock):0.00}, light {day.moon.intensity:0.000} lux, high {Mathf.Asin(toMoon.y) * Mathf.Rad2Deg:0} degrees");
        }
        Debug.Log("READING SEEN " + Path.GetFullPath(folder));
    }

    /// The ring a released fish leaves (Angler.Ripple at full vigour: reach 1.7, force 0.99), seen kneeling at the water's edge a metre and a half off, at 0.3 and 0.8 s.
    public static void RingNear()
    {
        Run(15, 0, close: true);
    }

    static Rain rain; // set by Raining, null when dry
    /// Rain as it falls in play: the weather set, and Rain's drawing done once for each frame rendered.
    public static void Raining(float how)
    {
        Weather.Now = new Weather.Sky { Rain = how, Cloud = 0.6f + 0.4f * how, Wet = 1, Wind = 1 };
        rain = Object.FindAnyObjectByType<Rain>();
        typeof(Rain).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(rain, null);
    }
    public static void RainFrame() { if (rain) typeof(Rain).GetMethod("Update", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(rain, null); }

    static void Run(double hour, float wet = 0, bool close = false)
    {
        rain = null;
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var player = GameObject.Find("Player");
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        BodyBuilder.Add(player, ground);
        Object.FindAnyObjectByType<Trees>().Spawn();
        Object.FindAnyObjectByType<Day>().Show(hour);
        Wildlife.Hour = () => (float)(hour % 24);
        w = Object.FindAnyObjectByType<Wildlife>();
        cam = Camera.main;
        w.water.decalRegionAnchor = cam.transform; // only play mode follows the camera by itself
        foreach (var s in Object.FindObjectsByType<UnityEngine.Rendering.HighDefinition.WaterSurface>()) s.decalRegionAnchor = cam.transform;
        // On the usual bank, looking out over the lake.
        var p = player.transform.position;
        while (ground.SampleHeight(p) + ground.transform.position.y > 0.05f) p.x -= 0.25f;
        p.x += 1; p.y = ground.SampleHeight(p) + ground.transform.position.y;
        player.transform.SetPositionAndRotation(p, Quaternion.Euler(0, -90, 0));
        cam.transform.localRotation = Quaternion.Euler(4, 0, 0);
        Physics.SyncTransforms();
        w.water.deformationRes = WildlifeBuilder.LakeRings;
        GameObject.Find("Lake").GetComponent<UnityEngine.Rendering.HighDefinition.WaterSurface>().absorptionDistance = 12; // as WorldBuilder now builds it; the saved scene may be older
        if (wet > 0) Raining(wet); // the scene may be older than the builder
        Debug.Log($"READING deformation {w.water.deformationRes} over {w.water.decalRegionSize}");
        w.Begin();
        var rings = w.Get<Rings>();
        typeof(Rings).GetField("wait", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(rings, 1e9f);
        rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = rt;
        cam.fieldOfView = 50;
        int n = 1;
        while (Directory.Exists(folder = $"Logs/reading/{n:00}")) n++;
        Directory.CreateDirectory(folder);

        var eye = cam.transform.position;
        var ahead = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
        Vector3 At(float far, float angle) { var q = eye + Quaternion.Euler(0, angle, 0) * ahead * far; q.y = Wildlife.Still(q); return q; }
        var spots = new[] { At(10, -14), At(25, 4), At(50, 12) };
        cam.transform.LookAt(At(25, 0));
        for (int i = 0; i < 30; i++) { RainFrame(); cam.Render(); } // let the exposure settle
        void Tick(float seconds) { for (float t = 0; t < seconds; t += 1 / 60f) w.Tick(1 / 60f); }
        void Shot(string name) { for (int i = 0; i < 23; i++) { RainFrame(); cam.Render(); } RainFrame(); BodyCheck.Render(cam, 1); RenderTexture.active = rt; var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); File.WriteAllBytes($"{folder}/{name}.jpg", image.EncodeToJPG(92)); Object.DestroyImmediate(image); RenderTexture.active = null; }

        if (System.IO.File.Exists("Logs/reading/test"))
        {
            var near = At(6, 0);
            rings.Drop(near, 3, 1.3f);
            Tick(0.4f);
            var d = w.GetComponentsInChildren<UnityEngine.Rendering.HighDefinition.WaterDecal>(true).Where(x => x.gameObject.activeSelf).ToArray();
            Debug.Log($"READING water {w.water.name} deformation {w.water.deformation} region {w.water.decalRegionSize} anchor {w.water.decalRegionAnchor}, decals on {d.Length}: {string.Join(" ", d.Select(x => $"{x.transform.position} {x.regionSize} amp {x.amplitude:0.000} mat {x.material?.name}"))}");
            cam.transform.LookAt(near); Shot("0-test-near-ring");
            cam.transform.LookAt(At(25, 0));
        }
        if (close)
        {
            var ring = eye + ahead * 1.5f; ring.y = Wildlife.Still(ring);
            cam.transform.position = new Vector3(eye.x, ring.y + 0.85f, eye.z); // kneeling
            cam.transform.LookAt(ring);
            foreach (float since in new[] { 0.8f })
            {
                for (int i = 0; i < 4 * 60; i++) w.Tick(1 / 60f); // the last ring gone
                rings.Drop(ring, 1.7f, 0.99f);
                Tick(since); Shot($"near-release-ring-{since:0.0}s");
            }
            // As Angler lets one go: the small ring where the fish first touches the water, then, a moment on, the kick's; seen late, when the kick's ring is wide.
            var hands = ring; // in the water, under the kneeling player's hands
            cam.transform.position = hands - ahead * 0.75f + Vector3.up * 0.85f;
            cam.transform.LookAt(hands + ahead * 0.7f);
            cam.fieldOfView = 70;
            foreach (float since in new[] { 1.3f, 2.0f })
            {
                for (int i = 0; i < 5 * 60; i++) w.Tick(1 / 60f);
                rings.Drop(hands, 0.9f, 0.4f); Tick(0.9f);
                rings.Drop(hands, 1.7f, 0.99f);
                Tick(since); Shot($"release-two-rings-{since:0.0}s");
            }
            Debug.Log("READING SEEN " + Path.GetFullPath(folder));
            return;
        }
        // A sip at each distance (Risers: a small trout taking a fly), seen half a second on.
        foreach (var s in spots) rings.Drop(s, 0.9f, 0.4f);
        Tick(0.8f); Shot("1-sips-10-25-50m");
        Tick(4);
        // A splashy rise of a trout of a kilo, as Risers draws it with its rings, a third of a second after it breaks the surface.
        var trout = Species.Of("무지개송어");
        float after = spots.Max(s => w.Get<Risers>().Show(s, trout, 1));
        Tick(after + 0.35f); Shot("2-rises-of-a-1kg-trout");
        if (wet > 0) { Debug.Log("READING SEEN " + Path.GetFullPath(folder)); return; } // in rain the sips and the rises are the question
        Tick(4);
        // Small fry bursting apart (Signs: by a boulder), then a crucian's feeding dimples, as Signs lays them out.
        foreach (var s in spots)
            for (int k = 0; k < 9; k++) rings.Drop(s + Quaternion.Euler(0, Random.Range(-50f, 50f), 0) * Vector3.forward * (1.2f + k * 0.16f), Random.Range(0.25f, 0.5f), 0.4f);
        Tick(0.35f); Shot("3-fry-bursting");
        Tick(4);
        foreach (var s in spots)
            for (int k = 0; k < 4; k++) rings.Drop(s + new Vector3(Random.Range(-0.3f, 0.3f), 0, k * 0.06f), 0.28f, 0.22f);
        Tick(0.4f); Shot("4-dimples");
        Debug.Log($"READING on screen {string.Join(" ", spots.Select(s => (Vector2)cam.WorldToViewportPoint(s)))}, risers {w.Get<Risers>() != null}");
        Debug.Log($"READING at {hour}: spots {string.Join(" ", spots.Select(s => $"{Vector3.Distance(eye, s):0}m"))}");
        Debug.Log("READING SEEN " + Path.GetFullPath(folder));
    }
}
